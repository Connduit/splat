using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Save only the vault, never the transient run or its equipment references.
public sealed class SharedChest
{
    private sealed record Save(SavedGear[] Items, SavedGem[] Gems, Dictionary<Currency,int> Funds, SavedGem?[][]? Sockets = null, GearSlot[]? Recipes = null);
    private readonly HashSet<GearSlot> _recipes = new();
    public bool Unlocked(GearSlot slot) => _recipes.Contains(slot);
    internal bool Unlock(GearSlot slot)
    {
        if (!Available) return false;
        if (!_recipes.Add(slot) || Commit()) return true;
        _recipes.Remove(slot);
        return false;
    }
    private readonly string _path;
    private readonly Crypt? _crypt;
    private readonly CharacterBuild _build;
    private readonly List<Gear> _items = new();
    private readonly List<Gem> _gems = new();
    private readonly Dictionary<Currency,int> _funds = new();
    public IReadOnlyList<Gear> Items => _items;
    public IReadOnlyList<Gem> Gems => _gems;
    public int Count(Currency currency) => _funds.GetValueOrDefault(currency);
    internal bool GauntletOpen { get; private set; }
    internal void OpenGauntlet(Expedition.Journey run)
    {
        GauntletOpen = run is { Route: Expedition.Route.Gauntlet, Secured: true, Dead: false };
    }
    internal void CloseGauntlet() => GauntletOpen = false;
    public bool CanDeposit => (_crypt?.BossCleared ?? GauntletOpen) && Available;
    public bool Available { get; } = true;
    public string Error { get; private set; } = "";

    public SharedChest(Crypt? crypt, CharacterBuild build, string path, string? embedded = null)
    {
        _crypt = crypt;
        _build = build;
        _path = path;
        if (embedded == null && !File.Exists(path)) return;
        try
        {
            var data = JsonSerializer.Deserialize<Save>(embedded ?? File.ReadAllText(path));
            if (data?.Items == null || data.Gems == null || data.Funds == null) throw new InvalidDataException();
            _recipes.UnionWith(data.Recipes ?? []);
            static Gem RestoreGem(SavedGem row)
            {
                if (row == null || row.Level is < 1 or > Gem.MaxLevel || row.Experience < 0 || row.Experience >= 100 * row.Level ||
                    (row.Active is Skill skill ? !Enum.IsDefined(skill) || row.Modifier != Support.None :
                        !Enum.IsDefined(row.Modifier) || row.Modifier == Support.None)) throw new InvalidDataException();
                return Gem.Restore(row.Active, row.Modifier, row.Level, row.Experience);
            }
            if (data.Sockets != null && data.Sockets.Length != data.Items.Length) throw new InvalidDataException();
            foreach (var row in data.Items)
            {
                var item = (row ?? throw new InvalidDataException()).Restore();
                if (data.Sockets?[_items.Count] is { } sockets)
                {
                    if (sockets.Length > item.SocketCount) throw new InvalidDataException();
                    for (int i = 0; i < sockets.Length; i++)
                        if (sockets[i] is { } gem) item.Sockets[i] = RestoreGem(gem);
                }
                _items.Add(item);
            }
            _gems.AddRange(data.Gems.Select(RestoreGem));
            _funds = data.Funds;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            Available = false;
            Error = "Shared save unreadable. Transfers disabled to protect it.";
        }
    }

    // Persist the proposed vault contents before changing the player's inventory.
    internal string Snapshot()
    {
        var data = new Save(_items.Select(SavedGear.From).ToArray(),
            _gems.Select(SavedGem.From).ToArray(), _funds,
            _items.Select(item => item.Sockets.Select(g => g == null ? null : SavedGem.From(g)).ToArray()).ToArray(), _recipes.ToArray());
        return JsonSerializer.Serialize(data);
    }

    private bool Commit()
    {
        // In the Refuge both sides of a transfer are stored in the same profile.
        if (_crypt == null) return true;
        try
        {
            File.WriteAllText(_path + ".tmp", Snapshot());
            File.Move(_path + ".tmp", _path, true);
            Error = "";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Error = "Could not save. Nothing was transferred.";
            return false;
        }
    }

    private bool Transfer<T>(List<T> vault, T item, bool deposit) where T : class
    {
        if (!Available || (deposit && !CanDeposit)) return false;
        int index = vault.IndexOf(item);
        if (deposit)
        {
            if (index >= 0) return false;
            vault.Add(item);
        }
        else
        {
            if (index < 0) return false;
            vault.RemoveAt(index);
        }
        if (Commit()) return true;
        if (deposit) vault.Remove(item);
        else vault.Insert(index, item);
        return false;
    }

    public bool CanBankChest => _crypt != null && CanDeposit && ((_items.Count < CharacterBuild.StashCapacity && _build.Stash.Count > 0)
        || _build.StoredGems.Count > 0 || Enum.GetValues<Currency>().Any(c => _build.Amount(c, true) > 0));

    public bool BankChest()
    {
        if (!CanBankChest) return false;
        int gearCount = Math.Min(_build.Stash.Count, CharacterBuild.StashCapacity - _items.Count);
        int gemCount = _build.StoredGems.Count;
        var deposits = Enum.GetValues<Currency>().ToDictionary(c => c, c => _build.Amount(c, true));
        if (deposits.Any(p => p.Value > int.MaxValue - Count(p.Key)))
        {
            Error = "Bank currency limit reached. Nothing moved.";
            return false;
        }
        _items.AddRange(_build.Stash.Take(gearCount));
        _gems.AddRange(_build.StoredGems);
        foreach (var (kind, amount) in deposits) _funds[kind] = Count(kind) + amount;
        if (!Commit())
        {
            _items.RemoveRange(_items.Count - gearCount, gearCount);
            _gems.RemoveRange(_gems.Count - gemCount, gemCount);
            foreach (var (kind, amount) in deposits) _funds[kind] -= amount;
            return false;
        }
        _build.FinishBankTransfer(gearCount);
        return true;
    }

    public bool MoveGear(Gear item, bool deposit)
    {
        if (deposit ? !_build.Items.Contains(item) || _items.Count >= CharacterBuild.StashCapacity :
            _build.BagFull) return false;
        if (!deposit && item.Sockets.Any(g => g?.Active is Skill skill && _build.Skills.Known(skill))) return false;
        if (!Transfer(_items, item, deposit)) return false;
        foreach (var gem in item.Sockets.OfType<Gem>()) _build.Skills.TransferSharedGem(gem, deposit);
        _build.TransferSharedGear(item, deposit);
        return true;
    }

    public bool MoveGem(Gem gem, bool deposit)
    {
        var book = _build.Skills;
        if (deposit ? !book.Owned.Contains(gem) || book.Socketed(gem) :
            _build.BagFull || gem.Active is Skill s && book.Known(s)) return false;
        if (!Transfer(_gems, gem, deposit)) return false;
        book.TransferSharedGem(gem, deposit);
        return true;
    }

    internal bool Pay(Dictionary<Currency,int> costs)
    {
        if (!Available || costs.Any(p => p.Value <= 0 || Count(p.Key) < p.Value)) return false;
        foreach (var (kind, cost) in costs) _funds[kind] -= cost;
        if (Commit()) return true;
        foreach (var (kind, cost) in costs) _funds[kind] += cost;
        return false;
    }

    public bool MoveFunds(Currency currency, bool deposit, int limit)
    {
        if (!Available || (deposit && !CanDeposit)) return false;
        int stored = Count(currency);
        int amount = Math.Min(limit, deposit ? _build.Amount(currency) : stored);
        if (amount <= 0 || (!deposit && !_build.CanCarry(currency, amount))) return false;
        int change = deposit ? amount : -amount;
        _funds[currency] = stored + change;
        if (Commit())
        {
            _build.ChangeCurrency(currency, -change);
            return true;
        }
        _funds[currency] = stored;
        return false;
    }
}
