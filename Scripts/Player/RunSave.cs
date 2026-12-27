using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

internal sealed record SavedGear(string Name, GearSlot Slot, Quality Quality, int Level, bool Identified, GearRoll[] Rolls, FlaskKind Flask, int Charges, bool TwoHanded = false, GearAttribute? Attribute = null, WeaponType? Weapon = null, bool TypedDamage = false, int[]? SocketIndices = null, bool BestTierFirst = false, bool Dawnforged = false, bool ActiveTrinket = false)
{
    public static SavedGear From(Gear g) => new(g.Name, g.Slot, g.Quality, g.RequiredLevel, g.Identified,
        g.Rolls.ToArray(), g.Flask, g.Charges, g.TwoHanded, g.Attribute, g.Weapon, true, BestTierFirst: true, Dawnforged: g.Dawnforged, ActiveTrinket: g.ActiveTrinket);

    public Gear Restore()
    {
        var row = this;
        if (row.Rolls == null || !Enum.IsDefined(row.Slot) || !Enum.IsDefined(row.Quality) || row.Level < 1 || (row.Attribute is GearAttribute stat && !Enum.IsDefined(stat)) ||
            (row.Weapon is WeaponType type && (row.Slot != GearSlot.Weapon || !Weapons.For(row.TwoHanded).Contains(type))))
            throw new InvalidDataException();
        // Older weapons carried a fixed defensive base. Keep their other rolls and socket capacity.
        var rolls = row.Slot == GearSlot.Weapon && row.Attribute != null
            ? row.Rolls.Where(r => r.Stat is not (GearStat.Armor or GearStat.Evasion or GearStat.Shield)).ToArray()
            : row.Rolls;
        // Old saves numbered tiers from weakest to strongest. Preserve values and ranges.
        if (!row.BestTierFirst)
            rolls = rolls.Select(r => r.Tier <= 0 ? r : r with { Tier = 5 - Math.Min(r.Tier, 4) }).ToArray();
        // Legacy damage used slot zero on every base, including caster weapons.
        if (!row.TypedDamage && (Weapons.Caster(row.Weapon) || Gear.Scales(row.Slot) && row.Attribute == GearAttribute.Int))
            rolls = rolls.Select(r => r.Stat == GearStat.PhysicalDamage ? r with { Stat = GearStat.SpellDamage } : r).ToArray();
        var gear = Gear.FromRolls(row.Name == "Vault plate" ? Crafting.Name(row.Slot, row.Attribute ?? GearAttribute.Str) : row.Name, row.Slot, row.Quality, row.Level, rolls, row.TwoHanded, row.Attribute ?? GearAttribute.Str,
            row.Weapon ?? (row.Name == "Iron cleaver" ? WeaponType.Axe : null));
        gear.ActiveTrinket = row.ActiveTrinket && Crafting.Base(row.Slot) == GearSlot.Trinket;
        gear.Dawnforged = row.Dawnforged;
        gear.Identified = row.Identified;
        gear.Flask = row.Flask;
        gear.Charges = Math.Clamp(row.Charges, 0, Gear.MaxCharges);
        return gear;
    }
}

internal sealed record SavedGem(Skill? Active, Support Modifier, int Level, int Experience)
{
    public static SavedGem From(Gem g) => new(g.Active, g.Modifier, g.Level, g.Experience);
}

internal sealed record PlayerSave(Vector2 Position, Vector2 Facing, int Health, int Mana, int Shield,
    double Cooldown, double ManaCredit, double MissCredit, double EvadeCredit, double Recharge, double ShieldCredit,
    int MeleeRemainder, int ShieldRemainder);
internal sealed record EnemySave(string Name, Vector2 Position, MonsterRank Rank, string? Guardian, EnemyAbility? Special,
    int Maximum, int Health, int Damage, float Speed, double Chill, double Melee, double Windup, double Cooldown,
    WarningZone[] Warnings, double WarningTime, double SpecialCooldown, int PulsesLeft = 0);
internal sealed record DropSave(Vector2 Position, int Gold, SavedGear? Item, Orb? Orb);
internal sealed record WornSave(SavedGear Gear, int[] Sockets);
internal sealed record BuildSave(int Level, int Experience, int[] Passives, SavedGear[] Bag, SavedGear[] Stash,
    Dictionary<GearSlot,WornSave> Equipped, Dictionary<GearSlot,SavedGear> Reserve, bool SecondSet,
    Dictionary<Currency,int> Funds, Dictionary<Currency,int> Stored,
    SavedGem[] Gems, Skill?[] Bar, Dictionary<Skill,double> Timers, SavedGem[]? StoredGems = null,
    Atlas PlannedAtlas = 0, Atlas ActiveAtlas = 0, string[]? SoldBases = null, WorldBuff Buffs = 0, double[]? TrinketTimers = null, Skill[]? EnabledAuras = null, string[]? KnownBases = null, int[]? SkillTalents = null, int PackUpgrades = 0, bool FieldKit = false);

public sealed partial class CharacterBuild
{
    internal BuildSave Capture()
    {
        var gems = Skills.Owned.ToArray();
        SavedGear Pack(Gear gear) => SavedGear.From(gear) with
        {
            SocketIndices = gear.HasGems ? gear.Sockets.Select(g => Array.IndexOf(gems, g)).ToArray() : null
        };
        return new(Level, Experience, _learned.ToArray(), _items.Select(Pack).ToArray(),
            _stash.Select(Pack).ToArray(), _equipped.ToDictionary(p => p.Key, p =>
                new WornSave(SavedGear.From(p.Value), p.Value.Sockets.Select(g => Array.IndexOf(gems, g)).ToArray())),
            _reserve.ToDictionary(p => p.Key, p => Pack(p.Value)), SecondSet,
            Enum.GetValues<Currency>().ToDictionary(c => c, c => Amount(c)), _stored,
            gems.Select(SavedGem.From).ToArray(), Enumerable.Range(0, SkillBook.SlotCount).Select(i => Skills[i]).ToArray(),
            Enum.GetValues<Skill>().Where(Skills.Known).ToDictionary(s => s, Skills.Remaining),
            _storedGems.Select(SavedGem.From).ToArray(), PlannedAtlas, ActiveAtlas, _sold.ToArray(), Buffs, _trinketTimers.ToArray(),
            SkillBook.SortedSkills.Where(Skills.AuraEnabled).ToArray(), _knownBases.ToArray(), ExpeditionMode ? [.. _ranks] : null, PackUpgrades, FieldKit);
    }

    // Called once on a freshly configured player before the HUD is bound.
    internal void Restore(BuildSave state, int clearedWaves = 0)
    {
        UpdateWaveProgress(clearedWaves, announce: false);
        PackUpgrades = Math.Clamp(state.PackUpgrades, 0, 2);
        FieldKit = state.FieldKit;
        Buffs = state.Buffs;
        if (state.TrinketTimers is { Length: 3 } timers) timers.CopyTo(_trinketTimers, 0);
        PlannedAtlas = state.PlannedAtlas;
        ActiveAtlas = state.ActiveAtlas;
        Level = Math.Clamp(state.Level, 1, MaxLevel);
        Experience = AtMaxLevel ? 0 : state.Experience;
        _learned.UnionWith(state.Passives);
        if (state.SkillTalents is { } ranks && ValidRanks(ranks) && ranks.Sum() <= Level + 2)
            _ranks = [.. ranks];
        Skills.SetTalents(_ranks);
        // Retire old shared and class bonuses. Unspent points follow character level.
        bool migrated = ExpeditionMode && _learned.Count > 0;
        if (migrated) _learned.Clear();
        // Let legacy characters choose again if their allocation no longer fits.
        bool resetPaths = ClassPoints < 0 || _learned.Any(PathLocked);
        if (resetPaths) _learned.RemoveWhere(i => i >= Tree.Count);
        // When a route changes, refund only disconnected nodes from older saves.
        var connected = ConnectedPassives();
        int refunded = _learned.RemoveWhere(i => !connected.Contains(i));
        _items.Clear();
        SecondSet = state.SecondSet;
        foreach (var (kind, count) in state.Funds) ChangeCurrency(kind, count);
        foreach (var (kind, count) in state.Stored) _stored[kind] = count;
        _sold.UnionWith(state.SoldBases ?? []);
        foreach (var g in state.StoredGems ?? []) _storedGems.Add(Gem.Restore(g.Active, g.Modifier, g.Level, g.Experience));
        foreach (var gem in state.Gems)
            Skills.TransferSharedGem(Gem.Restore(gem.Active, gem.Modifier, gem.Level, gem.Experience), false);
        Gear Unpack(SavedGear saved)
        {
            var gear = saved.Restore();
            if (saved.SocketIndices is not { } indices) return gear;
            for (int i = 0; i < Math.Min(indices.Length, gear.SocketCount); i++)
            {
                int index = indices[i];
                if (index == -1) continue;
                if ((uint)index >= Skills.Owned.Count || Skills.Socketed(Skills.Owned[index]) ||
                    gear.Sockets.Contains(Skills.Owned[index])) throw new InvalidDataException("Invalid stored gem");
                gear.Sockets[i] = Skills.Owned[index];
            }
            return gear;
        }
        foreach (var gear in state.Bag) _items.Add(Unpack(gear));
        foreach (var gear in state.Stash) _stash.Add(Unpack(gear));
        foreach (var (slot, gear) in state.Reserve) _reserve.Add(slot, Unpack(gear));
        foreach (var (slot, entry) in state.Equipped)
        {
            var item = entry.Gear.Restore();
            _equipped.Add(slot, item);
            for (int i = 0; i < Math.Min(item.SocketCount, entry.Sockets.Length); i++)
            {
                int index = entry.Sockets[i];
                if (index >= 0 && !Skills.Socket(item, i, Skills.Owned[index]))
                    throw new InvalidDataException("Invalid gem socket");
            }
        }
        if (resetPaths || refunded > 0 || migrated)
        {
            var stats = new PassiveEffects(_learned, Origin).Apply(ExpeditionStats ?? Attributes.For(Origin));
            foreach (var (slot, item) in _equipped.ToArray())
            {
                if (item.MeetsAttribute(stats)) continue;
                _equipped.Remove(slot);
                if (BagFull && _stash.Count < StashCapacity) _stash.Add(item);
                else _items.Add(item);
            }
        }
        _knownBases.Clear();
        if (state.KnownBases != null) _knownBases.UnionWith(state.KnownBases);
        else
        {
            // Legacy saves have no discovery history. Recognize identified catalog gear.
            foreach (var item in _items.Concat(_stash).Concat(_equipped.Values).Concat(_reserve.Values))
                if (item.Dawnforged || item.Name == Stock.FromGear(item).Preview(1).Name) Discover(item);
        }
        Skills.RestoreAuras(state.EnabledAuras ?? []);
        Skills.RestoreBar(state.Bar.Select(s => s.HasValue && Skills.Source(s.Value) == null ? null : s).ToArray(), state.Timers);
        // Old runs allowed unlimited loose gems and a fourth shield socket.
        // Keep overflow accessible without hiding it beyond the inventory grid.
        foreach (var gem in LooseGems.Skip(System.Math.Max(0, PackSize - PackedSlots)).ToArray())
            MoveGem(gem, true);
        ApplyPassives();
    }
}

internal sealed record RunSave(int Version, string Name, Archetype Class, string Mantle, Difficulty Difficulty,
    int Wave, bool Auto, double Countdown, int Incoming, double Arrival, PlayerSave Player, BuildSave Build,
    EnemySave[] Enemies, DropSave[] Drops)
{
    public int ClearedWaves => Incoming == 0 && Enemies.Length == 0 ? Wave : Wave - 1;

    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true };

    public static void Write(Crypt crypt, string directory)
    {
        var player = crypt.GetNode<Player>("Player");
        var hero = player.Character;
        var children = crypt.GetChildren().Where(n => !n.IsQueuedForDeletion());
        var run = new RunSave(1, hero.Name, hero.Class, hero.Mantle.ToHtml(), hero.Difficulty, crypt.Wave,
            crypt.AutoWaves, crypt.WaveCountdown, crypt.Incoming, crypt.ArrivalTime, player.Capture(), player.Build.Capture(),
            children.OfType<Hollow>().Where(m => m.Health.Current > 0).Select(m => m.Capture()).ToArray(),
            children.OfType<LootDrop>().Select(d => new DropSave(d.Position, d.UncollectedGold,
                d.Contents.Item == null ? null : SavedGear.From(d.Contents.Item), d.DroppedOrb)).ToArray());
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, $"{DateTime.UtcNow.Ticks}-{Guid.NewGuid():N}.json");
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(run, Options));
        File.Move(path + ".tmp", path);
    }

    public static RunSave Read(string path)
    {
        var run = JsonSerializer.Deserialize<RunSave>(File.ReadAllText(path), Options);
        if (run is not { Version: 1, Player.Health: > 0, Build.Level: > 0, Wave: >= 1 } ||
            !Enum.IsDefined(run.Class) || !Enum.IsDefined(run.Difficulty)) throw new InvalidDataException();
        return run;
    }
}
