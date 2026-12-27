using System.Collections.Generic;
using System.Linq;

[System.Flags]
public enum WorldBuff { Might = 1, Shelter = 2, Swiftness = 4 }

public enum GearSlot
{
    Weapon, Armor, Charm, Offhand, Helmet, Gloves, Boots, Belt, Ring, Flask,
    Ring2, Flask2, Flask3, Flask4, Flask5, Trinket, Trinket2
}
public enum WeaponType { Sword, Axe, Bow, Claw, Dagger, Mace, Sceptre, Staff, Wand }

public static class Weapons
{
    public static readonly WeaponType[] OneHand = [WeaponType.Sword, WeaponType.Axe, WeaponType.Claw,
        WeaponType.Dagger, WeaponType.Mace, WeaponType.Sceptre, WeaponType.Wand];
    public static readonly WeaponType[] TwoHands = [WeaponType.Sword, WeaponType.Axe, WeaponType.Bow,
        WeaponType.Mace, WeaponType.Staff];

    public static bool Caster(WeaponType? type) => type is WeaponType.Wand or WeaponType.Sceptre or WeaponType.Staff;

    public static WeaponType[] For(bool twoHanded) => twoHanded ? TwoHands : OneHand;

    public static WeaponType? Validate(GearSlot slot, bool twoHanded, WeaponType? weapon)
    {
        if (slot != GearSlot.Weapon) return null;
        var type = weapon ?? WeaponType.Sword;
        if (!For(twoHanded).Contains(type)) throw new System.ArgumentException("Invalid weapon handedness.");
        return type;
    }
}

public enum FlaskKind { Life, Mana, Hybrid }
public enum IncomingDamage { Physical, Fire, Lightning, Cold, Chaos }

public sealed record Bonus(int PhysicalDamage = 0, int Guard = 0, int MoveSpeed = 0,
    int Fire = 0, int Lightning = 0, int Cold = 0, int Chaos = 0, int Evasion = 0, int Shield = 0,
    int SpellDamage = 0, int AttackSpeed = 0, int CastSpeed = 0,
    int LifeOnKill = 0, int ManaOnKill = 0, int ShieldOnKill = 0)
{
    public string Description => Describe("  ");
    public string Describe(string separator) => string.Join(separator, new[]
    {
        PhysicalDamage == 0 ? "" : $"+{PhysicalDamage} physical damage",
        SpellDamage == 0 ? "" : $"+{SpellDamage} spell damage",
        Guard == 0 ? "" : $"+{Guard} armor",
        Evasion == 0 ? "" : $"+{Evasion} evasion",
        Shield == 0 ? "" : $"+{Shield} energy shield",
        MoveSpeed == 0 ? "" : $"+{MoveSpeed}% move speed",
        AttackSpeed == 0 ? "" : $"+{AttackSpeed}% attack speed",
        CastSpeed == 0 ? "" : $"+{CastSpeed}% cast speed",
        Fire == 0 ? "" : $"+{Fire}% fire res",
        Lightning == 0 ? "" : $"+{Lightning}% lightning res",
        Cold == 0 ? "" : $"+{Cold}% cold res",
        LifeOnKill == 0 ? "" : $"+{LifeOnKill} life on kill",
        ManaOnKill == 0 ? "" : $"+{ManaOnKill} mana on kill",
        ShieldOnKill == 0 ? "" : $"+{ShieldOnKill} energy shield on kill",
        Chaos == 0 ? "" : $"+{Chaos}% chaos res"
    }.Where(text => text.Length > 0));
}

public enum GearAttribute { Str, Dex, Int }

public sealed class Gear(string name, GearSlot slot, Bonus bonus, Quality quality = Quality.Common, int requiredLevel = 1, bool twoHanded = false, GearAttribute attribute = GearAttribute.Str, WeaponType? weapon = null, IReadOnlyList<GearRoll>? rolls = null)
{
    public const int EvasionPerPoint = 20;
    public const int ShieldPerPoint = 5;
    public static Gear FromRolls(string name, GearSlot slot, Quality quality, int level, IReadOnlyList<GearRoll> rolls, bool twoHanded = false, GearAttribute attribute = GearAttribute.Str, WeaponType? weapon = null) =>
        new(name, slot, new Bonus(), quality, level, twoHanded, attribute, weapon, rolls);

    public IReadOnlyList<GearRoll> Rolls { get; } = GearRoll.ForBase(rolls ?? GearRoll.FromBonus(bonus), slot, attribute, requiredLevel);
    public string Modifiers(bool showRanges = false)
    {
        if (!Identified) return "Unidentified";

        // Keep individual rolls separate even when the same stat occurs in both groups.
        var sections = new List<string>();
        foreach (var group in Rolls.OrderBy(r => r.Kind).GroupBy(r => r.Kind == Affix.Implicit))
        {
            string heading = group.Key ? "Implicit" : "Explicit";
            var lines = group.Select(roll => showRanges ? roll.ToString() : roll.Description);
            sections.Add($"── {heading} ──\n" + string.Join("\n", lines));
        }
        if (ActiveTrinket) sections.Insert(0, UseText);
        if (Dawnforged) sections.Insert(0, SetText);
        return string.Join("\n\n", sections);
    }

    public bool ActiveTrinket { get; internal set; }
    public string UseText => "Use · " + (Attribute switch
    {
        GearAttribute.Str => "40% less damage taken",
        GearAttribute.Dex => "+18 physical damage",
        _ => "+18 spell damage"
    }) + " for 6s (30s cooldown)";
    public bool Dawnforged { get; internal set; }
    public const string SetText = "Dawnforged · 2 pieces: +5 armor\n3 pieces: +10 physical and spell damage";
    public string Ranges => Modifiers(showRanges: true);
    public string Name { get; } = name;
    public GearSlot Slot { get; internal set; } = slot;
    public int RequiredLevel { get; } = requiredLevel;
    public FlaskKind Flask { get; internal set; } = FlaskKind.Hybrid;
    public const int MaxCharges = 9;
    public const int ChargeCost = 3;
    public int Charges { get; internal set; } = MaxCharges;
    public string FlaskEffect => Flask switch
    {
        FlaskKind.Life => "Restore 35 HP",
        FlaskKind.Mana => "Restore 25 mana",
        _ => "Restore 20 HP and 15 mana"
    };
    public bool Identified { get; internal set; } = true;
    public WeaponType? Weapon { get; } = Weapons.Validate(slot, twoHanded, weapon);
    public bool TwoHanded { get; } = slot == GearSlot.Weapon && twoHanded;
    public static bool Scales(GearSlot slot) => Crafting.Base(slot) is not (GearSlot.Flask or GearSlot.Weapon);
    public GearAttribute? Requirement => Weapon switch
    {
        WeaponType.Wand or WeaponType.Sceptre or WeaponType.Staff => GearAttribute.Int,
        WeaponType.Bow or WeaponType.Dagger or WeaponType.Claw => GearAttribute.Dex,
        WeaponType.Sword or WeaponType.Axe or WeaponType.Mace => GearAttribute.Str,
        _ => Slot == GearSlot.Offhand ? GearAttribute.Str : null
    };
    public int RequiredPoints => Requirement == null ? 0 : RequiredLevel + 9;
    public string Requirements => $"Lv {RequiredLevel}" + (Requirement is GearAttribute stat
        ? $" · {RequiredPoints} {stat.ToString().ToUpperInvariant()}" : "");
    public bool MeetsAttribute(Attributes stats) => Requirement == null || stats.Points(Requirement.Value) >= RequiredPoints;
    public GearAttribute? Attribute { get; } = Scales(slot) ? attribute : null;
    public string TypeLabel
    {
        get
        {
            string type = Weapon != null ? $"{(TwoHanded ? "2H" : "1H")} {Weapon}" : Slot == GearSlot.Offhand ? "Shield" : Crafting.Label(Slot);
            return Attribute is GearAttribute stat ? $"{stat.ToString().ToUpperInvariant()} {type}" : type;
        }
    }

    public Bonus EffectiveBonus(Attributes stats)
    {
        if (Attribute is not GearAttribute stat) return Bonus;
        int steps = stats.Points(stat) / 10;
        if (steps == 0) return Bonus;
        return Attribute switch
        {
            GearAttribute.Dex => Bonus with { Evasion = Bonus.Evasion + steps * EvasionPerPoint },
            GearAttribute.Int => Bonus with { Shield = Bonus.Shield + steps * ShieldPerPoint },
            _ => Bonus with { Guard = Bonus.Guard + steps }
        };
    }
    public string Summary => $"{Name} · {TypeLabel} · {Requirements}";
    public string Details => $"{Summary}\n{Modifiers()}";
    private Bonus? _bonus;
    public Bonus Bonus => _bonus ??= GearRoll.Total(Rolls);
    public Quality Quality { get; } = quality;
    internal Gem?[] Sockets { get; } = new Gem?[Crafting.Base(slot) switch
    {
        GearSlot.Weapon => twoHanded ? 6 : 3,
        GearSlot.Armor => 6,
        GearSlot.Offhand => 3,
        GearSlot.Flask or GearSlot.Charm or GearSlot.Ring or GearSlot.Belt or GearSlot.Trinket => 0,
        _ => 4
    }];
    public int SocketCount => Sockets.Length;
    public bool HasGems => Sockets.Any(g => g != null);
}


public sealed partial class CharacterBuild
{
    public const int Capacity = 16;
    internal const int MaxPack = 36;
    internal int PackUpgrades { get; private set; }
    internal bool FieldKit { get; private set; }
    internal int PendingGear { get; set; }
    internal int PackSize => ExpeditionMode ? 24 + 6 * PackUpgrades : Capacity;
    internal int UpgradePrice => PackUpgrades == 0 ? 100 : 350;
    internal bool ExpandPack()
    {
        if (!ExpeditionMode || PackSize >= MaxPack || !SpendGold(UpgradePrice)) return false;
        PackUpgrades++;
        return true;
    }

    internal bool BuyFieldKit()
    {
        if (!ExpeditionMode || FieldKit || Level < 20 || !_expeditionBuffs ||
            !Spend((Currency.Gold, 1500), (Currency.Iron, 50), (Currency.Dust, 25), (Currency.Chaos, 3))) return false;
        FieldKit = true;
        return true;
    }
    public IReadOnlyList<Gear> Items => _items;
    private static GearRoll StarterRoll(GearStat stat, int min, int max) =>
        GearRoll.Roll(System.Random.Shared, stat, min, max);

    private static Gear StarterWeapon(string name, WeaponType type, bool swift)
    {
        var damage = Weapons.Caster(type) ? GearStat.SpellDamage : GearStat.PhysicalDamage;
        return Gear.FromRolls(name, GearSlot.Weapon, Quality.Common, 1,
            swift ? [StarterRoll(damage, 1, 2), StarterRoll(GearStat.MoveSpeed, 8, 10)]
                  : [StarterRoll(damage, 2, 4)], weapon: type);
    }

    private readonly List<Gear> _items = new(Capacity)
    {
        StarterWeapon("Iron cleaver", WeaponType.Axe, false),
        StarterWeapon("Duelist blade", WeaponType.Sword, true),
        Gear.FromRolls("Ring mail", GearSlot.Armor, Quality.Common, 1, [StarterRoll(GearStat.Armor, 1, 3)]),
        Gear.FromRolls("Scout cloak", GearSlot.Armor, Quality.Common, 1,
            [StarterRoll(GearStat.MoveSpeed, 10, 14), StarterRoll(GearStat.Evasion, 20, 40)], attribute: GearAttribute.Dex),
        Gear.FromRolls("Wolf tooth", GearSlot.Charm, Quality.Common, 1,
            [StarterRoll(GearStat.PhysicalDamage, 1, 3), StarterRoll(GearStat.Armor, 1, 2)]),
        Gear.FromRolls("Bone ward", GearSlot.Charm, Quality.Common, 1, [StarterRoll(GearStat.Armor, 1, 2)])
    };

    internal void ChooseStartingWeapons(Archetype role)
    {
        if (role == Archetype.Warrior) return;
        bool caster = role == Archetype.Mage;
        _items[0] = StarterWeapon(caster ? "Ash wand" : "Hunting dagger", caster ? WeaponType.Wand : WeaponType.Dagger, false);
        _items[1] = StarterWeapon(caster ? "Dawn sceptre" : "Swift claw", caster ? WeaponType.Sceptre : WeaponType.Claw, true);
    }

    public static IReadOnlyList<Passive> Tree => Passive.Nodes;
    public PassiveEffects Effects => Skills.Effects;
    public event System.Action? StatsChanged;
    public event System.Action? LeveledUp;
    public bool HasKeystone => _learned.Any(i => i < Tree.Count && Node(i).Keystone);

    private readonly Dictionary<GearSlot, Gear> _equipped = new();
    private readonly HashSet<int> _learned = new();
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public const int MaxLevel = 100;
    public bool AtMaxLevel => Level >= MaxLevel;
    internal static int RequiredXP(int level) => 100 + 50 * (level - 1) + (level - 1) * (level - 1);
    public int NextLevel => AtMaxLevel ? 0 : ExpeditionMode ? 30 : RequiredXP(Level);
    public string Progress => AtMaxLevel ? $"Level {Level} · MAX" : $"Level {Level}   ·   {Experience} / {NextLevel} XP";
    public int Gold { get; private set; }
    public int Points => Level + 2 - TalentCost - _learned.Count(i => i < Tree.Count);
    public int ClearedMilestones { get; private set; }
    internal void UpdateWaveProgress(int clearedWaves, bool announce = true)
    {
        int earned = System.Math.Min(clearedWaves, AtlasTree.Limit);
        bool gained = earned > AtlasEarned;
        if (gained) AtlasEarned = earned;
        int milestones = clearedWaves / ClassPassives.PointInterval;
        if (milestones <= ClearedMilestones)
        {
            if (announce && gained) Rewarded?.Invoke("+1 Atlas point");
            return;
        }
        ClearedMilestones = milestones;
        if (announce) Rewarded?.Invoke(gained ? "+1 Class Tree point   +1 Atlas point" : "+1 Class Tree point");
    }

    public int ClassPoints => ExpeditionMode ? 0 : ClearedMilestones - _learned.Count(i => i >= Tree.Count);
    public bool PathLocked(int index) => index >= Tree.Count && _learned.Any(i =>
        i >= Tree.Count && ClassPassives.Path(i) != ClassPassives.Path(index));
    public int ResetCost => _learned.Count;
    public event System.Action<string>? Rewarded;
    public static readonly GearSlot[] FlaskSlots =
        [GearSlot.Flask, GearSlot.Flask2, GearSlot.Flask3, GearSlot.Flask4, GearSlot.Flask5];
    public event System.Action? FlasksChanged;
    private IEnumerable<Gear> Flasks => _equipped.Values.Where(item => Crafting.Base(item.Slot) == GearSlot.Flask);
    public bool CanRefill => Flasks.Any(f => f.Charges < Gear.MaxCharges);
    public int PhysicalDamage { get; private set; } = 10;
    public int SpellDamage { get; private set; } = 10;
    public int Damage => Origin == Archetype.Mage ? SpellDamage : PhysicalDamage;
    public int DamageFor(Skill skill) => SkillBook.IsSpell(skill) ? SpellDamage : PhysicalDamage;
    public int Armor { get; private set; }
    public int SpeedPercent { get; private set; } = 100;

    internal Attributes? ExpeditionStats { get; private set; }
    internal bool ExpeditionMode => ExpeditionStats.HasValue;
    public Attributes Stats => Effects.Apply(ExpeditionStats ?? Attributes.For(Origin));
    public int Evasion { get; private set; }
    public double EvadeChance => (double)Evasion / (1000 + Evasion);
    public int ShieldTenths { get; private set; }
    public int AttackRate => Skills.AttackRate;
    public int CastRate => Skills.CastRate;
    public int LifeOnKill { get; private set; }
    public int ManaOnKill { get; private set; }
    public int ShieldOnKill { get; private set; }

    public WorldBuff Buffs { get; private set; }
    public const int BlessingCost = 500;
    public bool WorldBuffsUnlocked => _expeditionBuffs || ClearedMilestones * ClassPassives.PointInterval >= Crypt.EndlessThreshold;
    public bool BuyBuff(WorldBuff buff)
    {
        if (!WorldBuffsUnlocked || !System.Enum.IsDefined(buff) || Buffs.HasFlag(buff) || !SpendGold(BlessingCost)) return false;
        Buffs |= buff;
        Recalculate();
        return true;
    }

    public static readonly GearSlot[] SetSlots = [GearSlot.Helmet, GearSlot.Armor, GearSlot.Boots];
    public static readonly Materials SetCost = new(20, 10);
    public int SetCount => _equipped.Values.Count(g => g.Dawnforged);

    private static Gear SetItem(GearSlot slot, GearAttribute attribute, int level)
    {
        var item = Crafting.Roll(slot, Quality.Rare, System.Random.Shared, level, attribute: attribute);
        var piece = Gear.FromRolls("Dawnforged " + item.Name, slot, Quality.Rare, level, item.Rolls, attribute: attribute);
        piece.Dawnforged = true;
        return piece;
    }

    public Gear GuardianDrop(int level)
    {
        var random = System.Random.Shared;
        var missing = SetSlots.Where(s => Bank?.Unlocked(s) != true).ToArray();
        var pool = missing.Length > 0 ? missing : SetSlots;
        var slot = pool[random.Next(pool.Length)];
        if (Bank != null && !Bank.Unlocked(slot))
        {
            bool saved = Bank.Unlock(slot);
            Rewarded?.Invoke(saved ? $"Bram unlocked Dawnforged {slot}" : "Could not save set recipe");
        }
        var piece = SetItem(slot, (GearAttribute)random.Next(3), System.Math.Clamp(level, 1, MaxLevel));
        Discover(piece);
        return piece;
    }

    public bool SetKnown(GearSlot slot, GearAttribute attribute) => Bank?.Unlocked(slot) == true &&
        (!ExpeditionMode || _knownBases.Contains("Set:" + new Stock(slot, attribute).Id));

    public bool CraftSet(GearSlot slot, GearAttribute attribute)
    {
        if (!SetSlots.Contains(slot) || !SetKnown(slot, attribute) || BagFull || !SpendMaterials(SetCost)) return false;
        _items.Add(SetItem(slot, attribute, Level));
        return true;
    }

    public int TotalMana => Effects.MaxMana(Stats);
    public int UsableMana => TotalMana * (100 - Skills.Reservation) / 100;

    // Cooldowns follow the effect so swapping copies cannot reset them.
    private readonly double[] _trinketTimers = new double[3];
    public double TrinketTime(GearAttribute stat) => _trinketTimers[(int)stat];
    private bool Active(GearAttribute stat) => TrinketTime(stat) > 24 &&
        _equipped.Values.Any(g => g.ActiveTrinket && g.Attribute == stat);

    public bool UseTrinket(int index)
    {
        if ((uint)index >= 2 || Worn(GearSlot.Trinket + index) is not { ActiveTrinket: true, Attribute: GearAttribute stat }
            || TrinketTime(stat) > 0) return false;
        _trinketTimers[(int)stat] = 30;
        Recalculate();
        return true;
    }

    internal void TickTrinkets(double delta)
    {
        bool expired = false;
        for (int i = 0; i < _trinketTimers.Length; i++)
        {
            double before = _trinketTimers[i];
            if (before <= 0) continue;
            _trinketTimers[i] = System.Math.Max(0, before - delta);
            expired |= before > 24 && _trinketTimers[i] <= 24;
        }
        if (expired) Recalculate();
    }

    private void Recalculate()
    {
        FlasksChanged?.Invoke();
        var stats = Stats;
        var bonuses = _equipped.Values.Select(item => item.EffectiveBonus(stats)).ToArray();
        LifeOnKill = Effects[Trait.HealthOnKill] + bonuses.Sum(b => b.LifeOnKill);
        ManaOnKill = Effects[Trait.ManaOnKill] + bonuses.Sum(b => b.ManaOnKill);
        ShieldOnKill = Effects[Trait.ShieldOnKill] + bonuses.Sum(b => b.ShieldOnKill);
        Skills.SetRates(SkillBook.BaseRate + Effects[Trait.AttackRate] + stats.ActionSpeed + bonuses.Sum(b => b.AttackSpeed),
            SkillBook.BaseRate + Effects[Trait.CastRate] + stats.ActionSpeed + bonuses.Sum(b => b.CastSpeed));
        int Aura(Skill skill, int amount)
        {
            int level = Skills.AuraLevel(skill);
            return level > 0 ? amount + level - 1 : 0;
        }
        int power = (Buffs.HasFlag(WorldBuff.Might) ? 8 : 0) + (SetCount >= 3 ? 10 : 0);
        SpellDamage = 10 + (Active(GearAttribute.Int) ? 18 : 0) + power + Aura(Skill.Mindfire, 4) + Effects[Trait.SpellDamage] + bonuses.Sum(b => b.SpellDamage);
        PhysicalDamage = 10 + (Active(GearAttribute.Dex) ? 18 : 0) + power + bonuses.Sum(b => b.PhysicalDamage) + Effects[Trait.Damage];
        Armor = Aura(Skill.IronWard, 3) + (Buffs.HasFlag(WorldBuff.Shelter) ? 5 : 0) + (SetCount >= 2 ? 5 : 0)
            + bonuses.Sum(b => b.Guard) + Effects[Trait.Armor] + 5 * Effects[Trait.Bastion];
        Armor += Effects[Trait.Juggernaut] * (stats.Strength / 5);
        if (Effects[Trait.Nightfall] > 0) Armor = 0;
        PhysicalDamage += Effects[Trait.Warlord] * Armor;
        SpellDamage += Effects[Trait.Arcanist] * (Effects.MaxMana(stats) / 8);
        SpeedPercent = 100 + Effects[Trait.Scout] * stats.Dexterity + Aura(Skill.Windstep, 15) + (Buffs.HasFlag(WorldBuff.Swiftness) ? 20 : 0)
            + bonuses.Sum(b => b.MoveSpeed) + Effects[Trait.Speed] - 25 * Effects[Trait.Bastion];
        Evasion = stats.Evasion(bonuses.Sum(b => b.Evasion) + Effects[Trait.Evasion]
            + Effects[Trait.Windrunner] * 8 * System.Math.Max(0, SpeedPercent - 100));
        ShieldTenths = Effects.ShieldTenths(stats, bonuses.Sum(b => b.Shield));
        StatsChanged?.Invoke();
    }

    public bool Equipped(Gear item) => _equipped.ContainsValue(item);

    public IEnumerable<Gear> ForgeItems => _equipped.OrderBy(pair => pair.Key).Select(pair => pair.Value).Concat(_items);

    public bool MeetsRequirements(Gear item) => Level >= item.RequiredLevel && item.MeetsAttribute(Stats);

    private static int ReturnSlots(Gear? gear) => gear == null ? 0 : 1;

    public bool CanEquip(Gear item, GearSlot slot)
    {
        if (!item.Identified || !_items.Contains(item) || !MeetsRequirements(item)) return false;
        int returned = ReturnSlots(Worn(slot)) + (item.TwoHanded ? ReturnSlots(Worn(GearSlot.Offhand)) : 0);
        if (UsedSlots - 1 + returned > PackSize && returned > 0) return false;
        if (slot == GearSlot.Offhand)
            return !HandsFull && (item.Slot == GearSlot.Offhand || item.Slot == GearSlot.Weapon && !item.TwoHanded);
        return Crafting.Base(item.Slot) == Crafting.Base(slot);
    }

    public bool CanUnequip(Gear item) => Equipped(item) && UsedSlots + ReturnSlots(item) <= PackSize;

    public bool Toggle(Gear item, GearSlot? destination = null)
    {
        int index = _items.IndexOf(item);
        var slot = destination ?? Target(item);
        if (index >= 0 && !CanEquip(item, slot)) return false;
        // A second weapon keeps its weapon base for crafting and storage.
        if (index >= 0 && item.Slot != GearSlot.Weapon) item.Slot = slot;
        var previous = Worn(slot);
        if (item == previous)
        {
            if (!CanUnequip(item)) return false;
            _equipped.Remove(slot);
            _items.Add(item);
        }
        else
        {
            if (index < 0) return false;
            var displaced = item.TwoHanded ? Worn(GearSlot.Offhand) : null;
            if (previous == null) _items.RemoveAt(index);
            else _items[index] = previous;
            if (displaced != null)
            {
                _equipped.Remove(GearSlot.Offhand);
                _items.Add(displaced);
            }
            _equipped[slot] = item;
        }
        Skills.EquipmentChanged();
        Recalculate();
        return true;
    }

    public bool Learned(int index) => _learned.Contains(index);
    private Archetype _origin;
    public Archetype Origin
    {
        get => _origin;
        internal set
        {
            if (_origin != value) _learned.Clear();
            _origin = value;
            ApplyPassives();
        }
    }
    public int FirstPath => Origin switch { Archetype.Warrior => 0, Archetype.Mage => 1, _ => 2 };
    public Passive Node(int index) => index < Tree.Count ? Tree[index] : ClassPassives.For(Origin)[index - Tree.Count];
    public bool Root(int index) => index < Tree.Count ? index == FirstPath * Passive.BranchSize :
        (index - Tree.Count) % ClassPassives.PathSize == 0;

    public bool Available(int index) => !ExpeditionMode && !PathLocked(index) && (index < Tree.Count ? Points : ClassPoints) > 0 && !Learned(index) &&
        (Root(index) || ClassPassives.Neighbors(index).Any(Learned));

    // Walk back to the nearest allocated node without forcing a keystone choice.
    public IReadOnlyList<int> RouteTo(int target)
    {
        if (PathLocked(target) || Learned(target)) return [];
        var pending = new Queue<int>();
        var towardTarget = new Dictionary<int,int> { [target] = -1 };
        pending.Enqueue(target);
        while (pending.TryDequeue(out int node))
        {
            if (Learned(node) || Root(node))
            {
                var route = new List<int>();
                for (int i = Learned(node) ? towardTarget[node] : node; i >= 0; i = towardTarget[i])
                    route.Add(i);
                return route;
            }
            foreach (int next in ClassPassives.Neighbors(node))
            {
                if (next < Tree.Count && Node(next).Keystone && !Learned(next)) continue;
                if (towardTarget.TryAdd(next, node)) pending.Enqueue(next);
            }
        }
        return [];
    }

    public bool CanRefund(int index)
    {
        if (Funds < 1 || !Learned(index)) return false;
        var reached = ConnectedPassives(index);
        return reached.Count == _learned.Count - 1 && SupportsEquipment(reached);
    }

    private HashSet<int> ConnectedPassives(int index = -1)
    {
        var pending = new Queue<int>(_learned.Where(Root));
        var reached = new HashSet<int>();
        while (pending.TryDequeue(out int current))
        {
            if (current == index || !reached.Add(current)) continue;
            foreach (int next in ClassPassives.Neighbors(current))
                if (Learned(next)) pending.Enqueue(next);
        }
        return reached;
    }

    public void Learn(int index)
    {
        if (!Available(index)) return;
        _learned.Add(index);
        ApplyPassives();
    }

    public void Refund(int index)
    {
        if (!CanRefund(index) || !SpendGold(1)) return;
        _learned.Remove(index);
        ApplyPassives();
    }

    private bool SupportsEquipment(IEnumerable<int> learned)
    {
        var stats = new PassiveEffects(learned, Origin).Apply(ExpeditionStats ?? Attributes.For(Origin));
        return _equipped.Values.All(item => item.MeetsAttribute(stats));
    }

    public bool CanReset => Funds >= ResetCost && SupportsEquipment([]);
    public void Reset()
    {
        if (!CanReset || !SpendGold(ResetCost)) return;
        _learned.Clear();
        ApplyPassives();
    }

    private void ApplyPassives()
    {
        Skills.Effects = new PassiveEffects(_learned, Origin);
        Recalculate();
    }

    public Orb? RewardKill(int tier, MonsterRank rank = MonsterRank.Common, bool guardian = false)
    {
        var atlas = ActiveAtlas;
        int bonus = atlas.Bonus(Atlas.Lore, 10) + atlas.Bonus(Atlas.Study, 15) + atlas.Bonus(Atlas.Oath, 40);
        if (guardian || rank != MonsterRank.Common) bonus += atlas.Bonus(Atlas.Hunt, 20);
        int xp = Loot.Experience(tier) * (100 + bonus) / 100;
        int leveled = Skills.AwardExperience(xp);
        if (leveled > 0) Rewarded?.Invoke(leveled == 1 ? "Gem leveled up" : $"{leveled} gems leveled up");
        int previous = Level;
        if (!AtMaxLevel) Experience += xp;
        while (!AtMaxLevel && Experience >= NextLevel)
        {
            Experience -= NextLevel;
            Level++;
        }
        if (AtMaxLevel) Experience = 0;
        if (Level > previous)
        {
            _sold.Clear();
            LeveledUp?.Invoke();
        }
        ChargeFlasks();
        Orb? overflow = null;
        int chance = 15 + 7 * tier + atlas.Bonus(Atlas.Tribute, 5) + atlas.Bonus(Atlas.Crown, 15);
        if ((guardian && atlas.Has(Atlas.Regicide)) || System.Random.Shared.Next(100) < chance)
        {
            var orb = (Orb)System.Random.Shared.Next(_orbs.Length);
            if (!CollectOrb(orb)) overflow = orb;
        }
        if (previous == MaxLevel) return overflow;
        string reward = $"+{xp} XP";
        if (Level > previous) reward += $"   Level {Level}  +1 Skill Tree point";
        Rewarded?.Invoke(reward);
        return overflow;
    }

    public void CollectGold(int amount)
    {
        Gold += amount;
        Rewarded?.Invoke($"+{amount} gold");
    }

    public bool AutoFlask(Gear item) => Crafting.Base(item.Slot) == GearSlot.Flask &&
        MeetsRequirements(item) && Worn(Target(item)) == null;

    public bool Pickup(Gear item)
    {
        if (Equipped(item) || _items.Contains(item) || _stash.Contains(item)) return false;
        if (!AutoFlask(item))
        {
            if (!Store(item)) return false;
            if (ActiveAtlas.Has(Atlas.Insight)) item.Identified = true;
            Discover(item);
            return true;
        }
        item.Identified = true;
        Discover(item);
        item.Slot = Target(item);
        _equipped.Add(item.Slot, item);
        Recalculate();
        Rewarded?.Invoke($"Equipped {item.Name}");
        return true;
    }

    public bool Store(Gear item)
    {
        if (BagFull || Equipped(item) || _items.Contains(item) || _stash.Contains(item) || _reserve.ContainsValue(item)) return false;
        _items.Add(item);
        Rewarded?.Invoke(item.Name);
        return true;
    }

    public SkillBook Skills { get; }
    public CharacterBuild()
    {
        Skills = new SkillBook(_equipped, _items, _reserve.Values.Concat(_stash));
        Skills.AuraChanged += Recalculate;
        Recalculate();
    }
    public Gear? Worn(GearSlot slot) => _equipped.GetValueOrDefault(slot);

    public bool BuySkill(Skill skill)
    {
        int cost = SkillBook.Info(skill).Price;
        if (Skills.Known(skill) || BagFull || !SpendGold(cost)) return false;
        Skills.Learn(skill);
        Rewarded?.Invoke($"Bought {SkillBook.Info(skill).Name}  −{cost} gold");
        return true;
    }

    public bool BuySupport(Support support)
    {
        if (support == Support.None || !System.Enum.IsDefined(support)) return false;
        int cost = SkillBook.Price(support);
        if (BagFull || !SpendGold(cost)) return false;
        Skills.AddSupport(support);
        Rewarded?.Invoke($"Bought {support}  −{cost} gold");
        return true;
    }

    public const int RefreshPrice = 5;
    private readonly HashSet<string> _sold = new();
    private readonly HashSet<string> _knownBases = new();

    internal void Discover(Gear item)
    {
        if (!item.Identified) return;
        var stock = Stock.FromGear(item);
        _knownBases.Add((item.Dawnforged ? "Set:" : "") + stock.Id);
    }

    public bool KnownBase(Stock stock) => !ExpeditionMode || _knownBases.Contains(stock.Id);

    private FlaskKind[] KnownFlasks() => System.Enum.GetValues<FlaskKind>()
        .Where(kind => KnownBase(new Stock(GearSlot.Flask, Flask: kind))).ToArray();

    public bool RecipeKnown(GearSlot slot, GearAttribute attribute, bool twoHanded, WeaponType? weapon) =>
        Crafting.Base(slot) switch
        {
            GearSlot.Weapon => KnownBase(new Stock(GearSlot.Weapon, Weapon: weapon ?? WeaponType.Sword, TwoHanded: twoHanded)),
            GearSlot.Flask => KnownFlasks().Length > 0,
            var kind => KnownBase(new Stock(kind, attribute))
        };

    public bool HasSoldBases => _sold.Count > 0;
    public bool Available(Stock stock) => !_sold.Contains(stock.Id) &&
        Trade.Catalog.Values.Any(group => group.Contains(stock));

    public bool RefreshStock()
    {
        if (_sold.Count == 0 || !SpendGold(RefreshPrice)) return false;
        _sold.Clear();
        Rewarded?.Invoke($"Stock refreshed  −{RefreshPrice} gold");
        return true;
    }

    public const int RefillPrice = 3;
    public bool Refill()
    {
        if (!CanRefill || !SpendGold(RefillPrice)) return false;
        foreach (var flask in Flasks) flask.Charges = Gear.MaxCharges;
        FlasksChanged?.Invoke();
        Rewarded?.Invoke($"Refilled flasks  −{RefillPrice} gold");
        return true;
    }

    public bool Buy(Stock stock)
    {
        if (!KnownBase(stock) || !Available(stock) || BagFull || !SpendGold(stock.Price)) return false;
        var item = stock.Roll(Level, System.Random.Shared);
        _sold.Add(stock.Id);
        _items.Add(item);
        Rewarded?.Invoke($"Bought {item.Name}  −{stock.Price} gold");
        return true;
    }

    public (int Count, int Gold) SalePreview()
    {
        var eligible = _items.Where(item => !item.HasGems);
        return (eligible.Count(), eligible.Sum(Trade.Value));
    }

    public int SellAll()
    {
        var sale = SalePreview();
        if (sale.Count == 0) return 0;
        _items.RemoveAll(item => !item.HasGems);
        CollectGold(sale.Gold);
        return sale.Gold;
    }

    public bool Sell(Gear item)
    {
        if (item.HasGems || Equipped(item) || !_items.Remove(item)) return false;
        CollectGold(Trade.Value(item));
        return true;
    }

    public const int ScrollPrice = 2;
    public bool BuyScroll()
    {
        if (!CanCarry(Currency.Scroll) || !SpendGold(ScrollPrice)) return false;
        Scrolls++;
        return true;
    }

    public int Scrolls { get; private set; }
    public static readonly Materials ScrollCost = new(2, 0);

    public bool MakeScroll()
    {
        if (!CanCarry(Currency.Scroll) || !SpendMaterials(ScrollCost)) return false;
        Scrolls++;
        return true;
    }

    public int IdentifyAllAtForge()
    {
        int count = 0;
        foreach (var item in _items)
        {
            if (item.Identified) continue;
            item.Identified = true;
            Discover(item);
            count++;
        }
        return count;
    }

    public bool Identify(Gear item)
    {
        if (item.Identified || Scrolls == 0 || !_items.Contains(item)) return false;
        item.Identified = true;
        Discover(item);
        Scrolls--;
        return true;
    }

    public Materials Materials { get; private set; }

    public SalvageYield RecyclePreview() => _items.Where(item => !item.HasGems).Aggregate(default(SalvageYield),
        (total, item) => total + Crafting.Salvage(item.Quality));

    public SalvageYield RecycleAll()
    {
        var recovered = RecyclePreview();
        _items.RemoveAll(item => !item.HasGems);
        Recover(recovered);
        return recovered;
    }

    private void Recover(SalvageYield yield)
    {
        Materials += new Materials(yield.Iron, 0);
        ChangeCurrency(Currency.AlterationShard, yield.Alteration);
        ChangeCurrency(Currency.ChaosShard, yield.Chaos);
    }

    public static readonly Materials DustCost = new(2, 0);
    public bool RefineDust()
    {
        if (!SpendMaterials(DustCost)) return false;
        ChangeCurrency(Currency.Dust, 1);
        return true;
    }

    public bool Recycle(Gear item)
    {
        if (item.HasGems || Equipped(item) || !_items.Remove(item)) return false;
        Recover(Crafting.Salvage(item.Quality));
        return true;
    }

    public Gear? Craft(GearSlot slot, Quality quality, bool twoHanded = false, GearAttribute attribute = GearAttribute.Str, WeaponType? weapon = null)
    {
        var cost = Crafting.Cost(quality);
        if (!RecipeKnown(slot, attribute, twoHanded, weapon) || BagFull || !SpendMaterials(cost)) return null;
        FlaskKind? flask = null;
        if (Crafting.Base(slot) == GearSlot.Flask)
        {
            var pool = KnownFlasks();
            flask = pool[System.Random.Shared.Next(pool.Length)];
        }
        var item = Crafting.Roll(slot, quality, System.Random.Shared, Level, twoHanded, attribute, weapon ?? WeaponType.Sword, flask);
        _items.Add(item);
        return item;
    }

    private void Replace(Gear item, Gear improved, int index)
    {
        improved.ActiveTrinket = item.ActiveTrinket;
        improved.Dawnforged = item.Dawnforged;
        improved.Flask = item.Flask;
        improved.Charges = item.Charges;
        item.Sockets.CopyTo(improved.Sockets, 0);
        System.Array.Clear(item.Sockets);
        if (index >= 0) _items[index] = improved;
        else _equipped[Target(item)] = improved;
        Recalculate();
    }

    internal void ChargeFlasks()
    {
        foreach (var flask in Flasks) flask.Charges = System.Math.Min(Gear.MaxCharges, flask.Charges + 1);
        FlasksChanged?.Invoke();
    }

    public bool UseFlask(int index, ResourcePool health, ResourcePool mana)
    {
        if ((uint)index >= FlaskSlots.Length || health.Current == 0 ||
            Worn(FlaskSlots[index]) is not Gear flask || flask.Charges < Gear.ChargeCost) return false;
        int life = flask.Flask switch { FlaskKind.Life => 35, FlaskKind.Hybrid => 20, _ => 0 };
        int magic = flask.Flask switch { FlaskKind.Mana => 25, FlaskKind.Hybrid => 15, _ => 0 };
        if ((life == 0 || health.Current == health.Maximum) && (magic == 0 || mana.Current == mana.Maximum)) return false;
        flask.Charges -= Gear.ChargeCost;
        health.SetCurrent(health.Current + life);
        mana.SetCurrent(mana.Current + magic);
        FlasksChanged?.Invoke();
        return true;
    }
}

public sealed partial class CharacterBuild
{
    private bool _expeditionBuffs;
    internal void SyncExpedition(int level, int xp, int mastery, bool maps, Attributes stats)
    {
        Skills.UseSecondaryBar = true;
        ExpeditionStats = stats;
        Recalculate();
        _expeditionBuffs = maps;
        if (level > Level) _sold.Clear();
        Level = System.Math.Clamp(level, 1, MaxLevel);
        Experience = AtMaxLevel ? 0 : xp % 30;
        UpdateWaveProgress(mastery, false);
    }

    internal void LoseBlessings()
    {
        Buffs = 0;
        Recalculate();
    }
}
