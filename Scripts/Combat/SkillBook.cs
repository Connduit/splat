using System;
using System.Collections.Generic;
using System.Linq;

[Flags]
public enum Support { None = 0, Thrift = 1, Haste = 2, Empower = 4, Rime = 8, Drain = 16, Cull = 32, Focus = 64, Ambush = 128, Shatter = 256, Siphon = 512, Slayer = 1024, Fork = 2048, Chain = 4096, GreaterMultipleProjectiles = 8192,
    MeleePhysical = 16384, IronGrip = 32768, FasterAttacks = 65536, ViciousProjectiles = 131072,
    FasterCasting = 262144, SpellPower = 524288, AutoCast = 1048576 }
public sealed class Gem(Skill? active, Support modifier = Support.None)
{
    public GearAttribute Attribute => Active is Skill skill ? SkillBook.AttributeOf(skill) : SkillBook.AttributeOf(Modifier);
    public const int MaxLevel = 20;
    public Skill? Active { get; } = active;
    public Support Modifier { get; } = modifier;
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int NextLevel => 100 * Level;
    public string Progress => Level == MaxLevel ? "Lv 20 · MAX" : $"Lv {Level} · {Experience}/{NextLevel} XP";

    internal static Gem Restore(Skill? skill, Support support, int level, int experience) =>
        new(skill, support) { Level = level, Experience = experience };

    internal void Gain(int xp)
    {
        Experience += xp;
        while (Level < MaxLevel && Experience >= NextLevel)
        {
            Experience -= NextLevel;
            Level++;
        }
        if (Level == MaxLevel) Experience = 0;
    }

    public string Name => Active is Skill skill ? SkillBook.Info(skill).Name : SkillBook.SupportName(Modifier);
}
// Shared chests serialize numeric IDs. Inherit the two retired gems' progress.
public enum Skill { Frost = 0, Lance = 1, Frostbolt = 2, Rain = 3, Inferno = 4, Cleave = 5, Stab = 6, IronWard, Windstep, Mindfire }

public sealed record SkillInfo(string Name, string Description, int Price, int Mana, double Cooldown, string Color);

public sealed class SkillBook(IReadOnlyDictionary<GearSlot, Gear> equipment, IReadOnlyList<Gear> backpack, IEnumerable<Gear> stored)
{
    internal event Action? AuraChanged;
    public static bool IsAura(Skill skill) => skill is Skill.IronWard or Skill.Windstep or Skill.Mindfire;
    private readonly HashSet<Skill> _enabledAuras = [];
    public bool AuraEnabled(Skill skill) => _enabledAuras.Contains(skill);
    public int AuraLevel(Skill skill) => AuraEnabled(skill) ? ActiveGem(skill)!.Level : 0;
    public int Reservation => 25 * _enabledAuras.Count;

    public bool ToggleAura(Skill skill)
    {
        if (!IsAura(skill) || Source(skill) == null) return false;
        if (!_enabledAuras.Remove(skill)) _enabledAuras.Add(skill);
        Revision++;
        AuraChanged?.Invoke();
        return true;
    }

    internal void RestoreAuras(Skill[] enabled)
    {
        _enabledAuras.Clear();
        foreach (var skill in enabled)
            if (IsAura(skill) && Source(skill) != null) _enabledAuras.Add(skill);
    }

    public static bool IsSpell(Skill skill) => skill is Skill.Frost or Skill.Frostbolt or Skill.Inferno;
    public const int BaseRate = 80;
    public int AttackRate { get; private set; } = BaseRate;
    public int CastRate { get; private set; } = BaseRate;

    internal void SetRates(int attack, int cast)
    {
        if (AttackRate == attack && CastRate == cast) return;
        AttackRate = attack;
        CastRate = cast;
        Revision++;
    }
    public PassiveEffects Effects { get; internal set; } = new([]);
    public const string Keys = "QERF";
    public static SkillInfo Info(Skill skill) => skill switch
    {
        Skill.IronWard => new("Iron Ward", "+3 armor, +1 per extra level.", 30, 0, 0, "ff9966"),
        Skill.Windstep => new("Windstep", "+15% move speed, +1% per extra level.", 30, 0, 0, "aedf71"),
        Skill.Mindfire => new("Mindfire", "+4 spell damage, +1 per extra level.", 30, 0, 0, "83dfff"),
        Skill.Frost => new("Frost Nova", "Chill nearby foes for 2s.", 5, 12, 2, "83dfff"),
        Skill.Lance => new("Storm Lance", "Pierce foes in a line.", 6, 9, .8, "ffd468"),
        Skill.Frostbolt => new("Frostbolt", "Pierce and chill for 2s.", 8, 8, .7, "67baff"),
        Skill.Rain => new("Rain of Arrows", "Volley over the cursor area.", 10, 15, 1.6, "aedf71"),
        Skill.Cleave => new("Cleave", "Sweep a wide frontal arc.", 5, 7, .65, "ff9966"),
        Skill.Stab => new("Stab", "Thrust at the first foe.", 5, 3, .3, "62efc7"),
        Skill.Inferno => new("Inferno", "Blast the cursor area.", 12, 20, 2.5, "ff8056"),
        _ => throw new ArgumentOutOfRangeException(nameof(skill))
    };

    public static int SlotCount => Keys.Length * 2;
    internal bool UseSecondaryBar { get; set; }
    private readonly Skill?[] _slots = new Skill?[SlotCount];
    private readonly Dictionary<Skill,double> _timers = new();
    private static readonly Skill[] All = Enum.GetValues<Skill>();
    public Skill? this[int slot] => _slots[slot];
    public bool Known(Skill skill) => _timers.ContainsKey(skill);
    public int SlotOf(Skill skill) => Array.IndexOf(_slots, skill);
    public double Remaining(Skill skill) => _timers.GetValueOrDefault(skill);

    private readonly List<Gem> _owned = new();
    public IReadOnlyList<Gem> Owned => _owned;

    internal void TransferSharedGem(Gem gem, bool deposit)
    {
        if (deposit) _owned.Remove(gem);
        else _owned.Add(gem);
        if (gem.Active is Skill skill)
        {
            if (deposit) _timers.Remove(skill);
            else _timers.Add(skill, 0);
        }
        Revision++;
    }

    internal void RestoreBar(Skill?[] slots, Dictionary<Skill, double> timers)
    {
        Array.Clear(_slots);
        slots.CopyTo(_slots, 0);
        foreach (var (skill, time) in timers) _timers[skill] = time;
        Revision++;
    }

    public int Revision { get; private set; }
    private int[] _talents = [];
    internal void SetTalents(int[] ranks)
    {
        _talents = ranks;
        Revision++;
    }

    internal int TalentRank(Skill skill, int slot)
    {
        if (_talents.Length == 0 || IsAura(skill)) return 0;
        int index = Talent.Index(skill);
        return index < 0 ? 0 : _talents[index + slot];
    }
    public Gem? ActiveGem(Skill skill) => _owned.FirstOrDefault(g => g.Active == skill);
    public IEnumerable<Gem> Copies(Support support) => _owned.Where(g => g.Modifier == support && g.Active == null);
    public bool Socketed(Gem gem) => equipment.Values.Concat(backpack).Concat(stored).Any(item => item.Sockets.Contains(gem));
    public Gem? Stored(Support support) => Copies(support).Where(g => !Socketed(g))
        .OrderByDescending(g => g.Level).ThenByDescending(g => g.Experience).FirstOrDefault();

    public static string SupportName(Support support) => support switch
    {
        Support.GreaterMultipleProjectiles => "Greater Multiple Projectiles",
        Support.MeleePhysical => "Melee Physical Damage",
        Support.IronGrip => "Iron Grip",
        Support.FasterAttacks => "Faster Attacks",
        Support.ViciousProjectiles => "Vicious Projectiles",
        Support.FasterCasting => "Faster Casting",
        Support.SpellPower => "Spell Power",
        Support.AutoCast => "Auto Cast",
        _ => support.ToString()
    };

    public static int Price(Support support) => support switch
    {
        Support.MeleePhysical or Support.FasterAttacks or Support.FasterCasting => 4,
        Support.IronGrip or Support.ViciousProjectiles or Support.SpellPower => 6,
        Support.Fork => 8,
        Support.Chain or Support.AutoCast => 10,
        Support.GreaterMultipleProjectiles => 12,
        Support.Thrift or Support.Rime => 4,
        Support.Haste or Support.Drain or Support.Cull or Support.Siphon or Support.Ambush => 6,
        Support.Empower or Support.Focus or Support.Shatter or Support.Slayer => 8,
        _ => throw new ArgumentOutOfRangeException(nameof(support))
    };

    public static string Description(Support support, int level = 1) => support switch
    {
        Support.MeleePhysical => $"+{24 + level}% melee physical damage, +1 mana",
        Support.IronGrip => $"Add {29 + level}% of STR as physical attack damage before scaling, +2 mana",
        Support.FasterAttacks => $"+{19 + level}% attack frequency, +1 mana",
        Support.ViciousProjectiles => $"+{34 + level}% physical projectile damage, 10% longer cooldown, +2 mana",
        Support.FasterCasting => $"+{19 + level}% cast frequency, +1 mana",
        Support.AutoCast => $"Cast assigned skills at nearby visible enemies, +{21 - level}% cooldown",
        Support.SpellPower => $"+{24 + level}% spell damage, +2 mana",
        Support.Fork => $"Split in two on first hit, {21 - level}% less damage, +2 mana",
        Support.Chain => $"Jump to 2 nearby foes, {31 - level}% less damage, +3 mana",
        Support.GreaterMultipleProjectiles => $"Fire 4 extra projectiles, {36 - level}% less damage, +4 mana",
        Support.Ambush => $"+{47 + 3 * level}% damage at full enemy HP, +2 mana",
        Support.Shatter => $"+{33 + 2 * level}% damage against chilled foes, +2 mana",
        Support.Siphon => $"Recover {1 + (level - 1) / 5} mana per target hit",
        Support.Slayer => $"+{23 + 2 * level}% damage against guardians, +2 mana",
        Support.Thrift => $"{49 + level}% lower base mana cost, rounded up",
        Support.Haste => $"{24 + level}% shorter cooldown, +2 mana",
        Support.Empower => $"+{28 + 2 * level}% power, +4 mana",
        Support.Rime => $"Chill on hit for {1.9 + .1 * level:0.#}s, +2 mana",
        Support.Drain => $"Heal {2 + (level - 1) / 3} HP per target hit, +3 mana",
        Support.Cull => $"+{47 + 3 * level}% damage below half HP, +2 mana",
        Support.Focus => $"+{38 + 2 * level}% power, 35% longer cooldown",
        _ => ""
    };

    public int SupportLevel(Skill skill, Support support) => Compatible(skill, support)
        ? Source(skill)?.Sockets.FirstOrDefault(g => g?.Modifier == support)?.Level ?? 0 : 0;

    internal int AwardExperience(int xp)
    {
        int leveled = 0;
        foreach (var item in equipment.Values)
            foreach (var gem in item.Sockets)
            {
                if (gem == null) continue;
                int previous = gem.Level;
                gem.Gain(xp);
                if (gem.Level > previous) leveled++;
            }
        Revision++;
        if (leveled > 0 && Reservation > 0) AuraChanged?.Invoke();
        return leveled;
    }

    public static bool Compatible(Skill skill, Support support) => !IsAura(skill) && support switch
    {
        Support.MeleePhysical => skill is Skill.Cleave or Skill.Stab,
        Support.FasterAttacks or Support.IronGrip => !IsSpell(skill),
        Support.ViciousProjectiles => skill is Skill.Rain or Skill.Lance,
        Support.FasterCasting or Support.SpellPower => IsSpell(skill),
        Support.Fork or Support.Chain or Support.GreaterMultipleProjectiles => skill is Skill.Lance or Skill.Frostbolt,
        Support.Rime => skill is not (Skill.Frost or Skill.Frostbolt),
        _ => true
    };

    public Gear? Source(Skill skill) =>
        equipment.Values.FirstOrDefault(item => item.Sockets.Any(g => g?.Active == skill));

    public Support Linked(Skill skill)
    {
        var source = Source(skill);
        Support links = Support.None;
        if (source != null)
            foreach (var gem in source.Sockets)
                if (gem != null && Compatible(skill, gem.Modifier)) links |= gem.Modifier;
        return links;
    }

    public bool CanSocket(Gear item, int index, Gem gem)
    {
        if (!_owned.Contains(gem) || Socketed(gem) || (!equipment.Values.Contains(item) && !backpack.Contains(item)) ||
            (uint)index >= item.SocketCount || item.Sockets[index] != null) return false;
        if (gem.Active is Skill skill)
        {
            if (!Known(skill) || gem.Modifier != Support.None || Source(skill) != null) return false;
        }
        else if (gem.Modifier == Support.None || !Enum.IsDefined(gem.Modifier) ||
                 item.Sockets.Any(g => g?.Modifier == gem.Modifier)) return false;
        return true;
    }

    public bool Socket(Gear item, int index, Gem gem)
    {
        if (!CanSocket(item, index, gem)) return false;
        item.Sockets[index] = gem;
        if (gem.Active is Skill skill && equipment.Values.Contains(item))
        {
            int free = Array.IndexOf(_slots, null, 0, UseSecondaryBar ? SlotCount : Keys.Length);
            if (!IsAura(skill) && free >= 0) _slots[free] = skill;
        }
        Revision++;
        return true;
    }

    public void Remove(Gear item, int index)
    {
        if (item.Sockets[index]?.Active is Skill skill)
        {
            int key = SlotOf(skill);
            if (key >= 0) _slots[key] = null;
        }
        var removed = item.Sockets[index]?.Active;
        item.Sockets[index] = null;
        if (removed.HasValue && _enabledAuras.Remove(removed.Value)) AuraChanged?.Invoke();
        Revision++;
    }

    internal void EquipmentChanged()
    {
        _enabledAuras.RemoveWhere(skill => Source(skill) == null);
        for (int i = 0; i < _slots.Length; i++)
            if (_slots[i] is Skill skill && Source(skill) == null) _slots[i] = null;
        foreach (var gear in equipment.Values)
        foreach (var gem in gear.Sockets)
        {
            if (gem?.Active is not Skill active || IsAura(active) || SlotOf(active) >= 0) continue;
            int free = Array.IndexOf(_slots, null, 0, UseSecondaryBar ? SlotCount : Keys.Length);
            if (free < 0) break;
            _slots[free] = active;
        }
        Revision++;
    }

    public SkillInfo Effective(Skill skill)
    {
        var info = Info(skill);
        var links = Linked(skill);
        int mana = links.HasFlag(Support.Thrift)
            ? (info.Mana * (51 - SupportLevel(skill, Support.Thrift)) + 99) / 100 : info.Mana;
        double cooldown = info.Cooldown;
        if (links.HasFlag(Support.AutoCast)) cooldown *= (121 - SupportLevel(skill, Support.AutoCast)) / 100.0;
        var speed = IsSpell(skill) ? Support.FasterCasting : Support.FasterAttacks;
        if (links.HasFlag(speed)) { cooldown *= 100.0 / (119 + SupportLevel(skill, speed)); mana++; }
        if (links.HasFlag(Support.MeleePhysical)) mana++;
        if (links.HasFlag(Support.IronGrip)) mana += 2;
        if (links.HasFlag(Support.SpellPower)) mana += 2;
        if (links.HasFlag(Support.ViciousProjectiles)) { cooldown *= 1.1; mana += 2; }
        if (links.HasFlag(Support.Haste)) { cooldown *= (76 - SupportLevel(skill, Support.Haste)) / 100.0; mana += 2; }
        if (links.HasFlag(Support.Empower)) mana += 4;
        if (links.HasFlag(Support.Rime)) mana += 2;
        if (links.HasFlag(Support.Drain)) mana += 3;
        if (links.HasFlag(Support.Cull)) mana += 2;
        if (links.HasFlag(Support.Ambush)) mana += 2;
        if (links.HasFlag(Support.Shatter)) mana += 2;
        if (links.HasFlag(Support.Slayer)) mana += 2;
        if (links.HasFlag(Support.Fork)) mana += 2;
        if (links.HasFlag(Support.Chain)) mana += 3;
        if (links.HasFlag(Support.GreaterMultipleProjectiles)) mana += 4;
        if (links.HasFlag(Support.Focus)) cooldown *= 1.35;
        if (Effects[Trait.Starwell] > 0) mana = (mana * 5 + 3) / 4;
        mana += 5 * Effects[Trait.Conduit];
        if (IsSpell(skill) && Effects[Trait.Weaver] > 0) mana = (mana + 1) / 2;
        cooldown *= 1 - .05 * TalentRank(skill, 1);
        if (mana > 0) mana = Math.Max(1, mana * (10 - TalentRank(skill, 2)) / 10);
        return info with { Mana = mana,
            Cooldown = cooldown * Effects.Cooldown / (IsSpell(skill) ? CastRate : AttackRate) };
    }

    public static GearAttribute AttributeOf(Skill skill) => skill switch
    {
        Skill.IronWard or Skill.Cleave => GearAttribute.Str,
        Skill.Windstep or Skill.Lance or Skill.Rain or Skill.Stab => GearAttribute.Dex,
        _ => GearAttribute.Int
    };

    public static GearAttribute AttributeOf(Support support) => support switch
    {
        Support.Empower or Support.Drain or Support.Slayer or Support.MeleePhysical or Support.IronGrip => GearAttribute.Str,
        Support.Haste or Support.Cull or Support.Ambush or Support.Fork or Support.Chain or
            Support.GreaterMultipleProjectiles or Support.FasterAttacks or Support.ViciousProjectiles => GearAttribute.Dex,
        Support.Thrift or Support.Rime or Support.Focus or Support.Shatter or Support.Siphon or
            Support.FasterCasting or Support.SpellPower or Support.AutoCast => GearAttribute.Int,
        _ => throw new ArgumentOutOfRangeException(nameof(support))
    };

    public static readonly Skill[] SortedSkills = Enum.GetValues<Skill>().OrderBy(AttributeOf).ToArray();
    public static string Scaling(Skill skill) => AttributeOf(skill).ToString().ToUpperInvariant();

    public int Power(Skill skill, Attributes stats, int damage)
    {
        int grip = SupportLevel(skill, Support.IronGrip);
        if (grip > 0) damage += stats.Strength * (29 + grip) / 100;
        var (baseValue, points) = skill switch
        {
            Skill.Cleave => (damage * 2.2, stats.Strength),
            Skill.Stab => (damage * 1.4, stats.Dexterity),
            Skill.Rain => (damage * 2.4, stats.Dexterity),
            Skill.Frostbolt => (damage * 1.6, stats.Intelligence),
            Skill.Lance => (damage * 2, stats.Dexterity),
            Skill.Frost => (damage * 1.5, stats.Intelligence),
            Skill.Inferno => (damage * 3, stats.Intelligence),
            _ => throw new ArgumentOutOfRangeException(nameof(skill))
        };
        var links = Linked(skill);
        if (links.HasFlag(Support.MeleePhysical)) baseValue *= (124 + SupportLevel(skill, Support.MeleePhysical)) / 100.0;
        if (links.HasFlag(Support.SpellPower)) baseValue *= (124 + SupportLevel(skill, Support.SpellPower)) / 100.0;
        if (links.HasFlag(Support.ViciousProjectiles)) baseValue *= (134 + SupportLevel(skill, Support.ViciousProjectiles)) / 100.0;
        baseValue *= 1 + .08 * ((ActiveGem(skill)?.Level ?? 1) - 1);
        if (links.HasFlag(Support.Focus)) baseValue *= (138 + 2 * SupportLevel(skill, Support.Focus)) / 100.0;
        if (links.HasFlag(Support.Empower)) baseValue *= (128 + 2 * SupportLevel(skill, Support.Empower)) / 100.0;
        if (links.HasFlag(Support.Fork)) baseValue *= (79 + SupportLevel(skill, Support.Fork)) / 100.0;
        if (links.HasFlag(Support.Chain)) baseValue *= (69 + SupportLevel(skill, Support.Chain)) / 100.0;
        if (links.HasFlag(Support.GreaterMultipleProjectiles)) baseValue *= (64 + SupportLevel(skill, Support.GreaterMultipleProjectiles)) / 100.0;
        baseValue *= 1 + .08 * TalentRank(skill, 0);
        return (int)(baseValue * (100 + 2 * points) * Effects.SkillPower / 10000);
    }

    public string Preview(Skill skill, Attributes stats, int damage)
    {
        if (IsAura(skill)) return "Aura · Reserves 25% mana while enabled";
        return $"{Scaling(skill)}  ·  {Power(skill, stats, damage)} {(IsSpell(skill) ? "spell" : "physical")} damage";
    }

    internal void Learn(Skill skill)
    {
        _timers.Add(skill, 0);
        _owned.Add(new Gem(skill));
    }

    internal void AddSupport(Support support) => _owned.Add(new Gem(null, support));

    public void Equip(Skill skill, int slot)
    {
        if ((IsAura(skill) && !UseSecondaryBar) || Source(skill) == null) return;
        int old = SlotOf(skill);
        if (old >= 0) _slots[old] = _slots[slot];
        _slots[slot] = skill;
    }

    public void Tick(double delta)
    {
        foreach (var skill in All)
            if (Remaining(skill) > 0) _timers[skill] = Math.Max(0, _timers[skill] - delta);
    }

    public bool TrySpend(Skill skill, ResourcePool mana)
    {
        if (IsAura(skill) || SlotOf(skill) < 0 || Remaining(skill) > 1e-9) return false;
        var info = Effective(skill);
        if (mana.Current < info.Mana) return false;
        _timers[skill] = info.Cooldown;
        mana.SetCurrent(mana.Current - info.Mana);
        return true;
    }
}
