using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Save only the vault, never the transient run or its equipment references.
public sealed class SharedChest
{
    private sealed record SavedGear(string Name, GearSlot Slot, Quality Quality, int Level, bool Identified, GearRoll[] Rolls, FlaskKind Flask, int Charges, bool TwoHanded = false, GearAttribute? Attribute = null, WeaponType? Weapon = null);
    private sealed record SavedGem(Skill? Active, Support Modifier, int Level, int Experience);
    private sealed record Save(SavedGear[] Items, SavedGem[] Gems, Dictionary<Currency,int> Funds);
    private readonly string _path;
    private readonly Crypt _crypt;
    private readonly CharacterBuild _build;
    private readonly List<Gear> _items = new();
    private readonly List<Gem> _gems = new();
    private readonly Dictionary<Currency,int> _funds = new();
    public IReadOnlyList<Gear> Items => _items;
    public IReadOnlyList<Gem> Gems => _gems;
    public int Count(Currency currency) => _funds.GetValueOrDefault(currency);
    public bool CanDeposit => _crypt.BossCleared && Available;
    public bool Available { get; } = true;
    public string Error { get; private set; } = "";

    public SharedChest(Crypt crypt, CharacterBuild build, string path)
    {
        _crypt = crypt;
        _build = build;
        _path = path;
        if (!File.Exists(path)) return;
        try
        {
            var data = JsonSerializer.Deserialize<Save>(File.ReadAllText(path));
            if (data?.Items == null || data.Gems == null || data.Funds == null) throw new InvalidDataException();
            foreach (var row in data.Items)
            {
                if (row?.Rolls == null || !Enum.IsDefined(row.Slot) || !Enum.IsDefined(row.Quality) || row.Level < 1 || (row.Attribute is GearAttribute stat && !Enum.IsDefined(stat)) ||
                    (row.Weapon is WeaponType type && (row.Slot != GearSlot.Weapon || !Weapons.For(row.TwoHanded).Contains(type))))
                    throw new InvalidDataException();
                // Older weapons carried a fixed defensive base. Keep their other rolls and socket capacity.
                var rolls = row.Slot == GearSlot.Weapon && row.Attribute != null
                    ? row.Rolls.Where(r => r.Stat is not (GearStat.Armor or GearStat.Evasion or GearStat.Shield)).ToArray()
                    : row.Rolls;
                var gear = Gear.FromRolls(row.Name, row.Slot, row.Quality, row.Level, rolls, row.TwoHanded, row.Attribute ?? GearAttribute.Str,
                    row.Weapon ?? (row.Name == "Iron cleaver" ? WeaponType.Axe : null));
                gear.Identified = row.Identified;
                gear.Flask = row.Flask;
                gear.Charges = Math.Clamp(row.Charges, 0, Gear.MaxCharges);
                _items.Add(gear);
            }
            foreach (var row in data.Gems)
            {
                if (row == null || row.Level is < 1 or > Gem.MaxLevel || row.Experience < 0 || row.Experience >= 100 * row.Level ||
                    (row.Active is Skill skill ? !Enum.IsDefined(skill) || row.Modifier != Support.None :
                        !Enum.IsDefined(row.Modifier) || row.Modifier == Support.None)) throw new InvalidDataException();
                _gems.Add(Gem.Restore(row.Active, row.Modifier, row.Level, row.Experience));
            }
            _funds = data.Funds;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            Available = false;
            Error = "Shared save unreadable. Transfers disabled to protect it.";
        }
    }

    // Persist the proposed vault contents before changing the player's inventory.
    private bool Commit()
    {
        var data = new Save(_items.Select(g => new SavedGear(g.Name, g.Slot, g.Quality, g.RequiredLevel,
            g.Identified, g.Rolls.ToArray(), g.Flask, g.Charges, g.TwoHanded, g.Attribute, g.Weapon)).ToArray(),
            _gems.Select(g => new SavedGem(g.Active, g.Modifier, g.Level, g.Experience)).ToArray(), _funds);
        try
        {
            File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(data));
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

    public bool MoveGear(Gear item, bool deposit)
    {
        if (deposit ? !_build.Items.Contains(item) || _items.Count >= CharacterBuild.StashCapacity :
            _build.BagFull) return false;
        if (!Transfer(_items, item, deposit)) return false;
        _build.TransferSharedGear(item, deposit);
        return true;
    }

    public bool MoveGem(Gem gem, bool deposit)
    {
        var book = _build.Skills;
        if (deposit ? !book.Owned.Contains(gem) || book.Socketed(gem) :
            gem.Active is Skill s && book.Known(s)) return false;
        if (!Transfer(_gems, gem, deposit)) return false;
        book.TransferSharedGem(gem, deposit);
        return true;
    }

    public bool MoveFunds(Currency currency, bool deposit, int limit)
    {
        if (!Available || (deposit && !CanDeposit)) return false;
        if (!deposit && !_build.CanCarry(currency)) return false;
        int stored = Count(currency);
        int amount = Math.Min(limit, deposit ? _build.Amount(currency) : stored);
        if (amount <= 0) return false;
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
