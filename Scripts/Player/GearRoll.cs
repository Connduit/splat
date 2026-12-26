using System;
using System.Collections.Generic;
using System.Linq;

public enum GearStat { PhysicalDamage, Armor, MoveSpeed, Fire, Lightning, Cold, Chaos, Evasion, Shield, SpellDamage, AttackSpeed, CastSpeed, LifeOnKill, ManaOnKill, ShieldOnKill }

public enum Affix { Auto, Implicit, Prefix, Suffix }

public readonly record struct GearRoll(GearStat Stat, int Value, int Minimum, int Maximum, int Tier, Affix Kind = Affix.Auto)
{
    public static Affix ExplicitKind(GearStat stat) =>
        IsPercent(stat) ? Affix.Suffix : Affix.Prefix;

    public static bool IsPercent(GearStat stat) =>
        stat is >= GearStat.MoveSpeed and <= GearStat.Chaos or GearStat.AttackSpeed or GearStat.CastSpeed;

    public static string Label(GearStat stat) => stat switch
    {
        GearStat.PhysicalDamage => "Physical damage",
        GearStat.SpellDamage => "Spell damage",
        GearStat.MoveSpeed => "Move speed",
        GearStat.AttackSpeed => "Attack speed",
        GearStat.CastSpeed => "Cast speed",
        GearStat.Shield => "Energy shield",
        GearStat.LifeOnKill => "Life on kill",
        GearStat.ManaOnKill => "Mana on kill",
        GearStat.ShieldOnKill => "Energy shield on kill",
        >= GearStat.Fire and <= GearStat.Chaos => $"{stat} resistance",
        _ => stat.ToString()
    };

    public static int BestTier(int level) => Math.Clamp(4 - (level - 1) / 4, 1, 4);

    public static int RollTier(Random random, int level) => random.Next(BestTier(level), 5);

    public static GearRoll Roll(Random random, GearStat stat, int min, int max, int tier = 4) =>
        new(stat, random.Next(min, max + 1), min, max, tier);

    // Preserve an existing value when importing old items or converting a bonus.
    private GearRoll WithRange(int level)
    {
        int tier = Tier > 0 ? Math.Clamp(Tier, BestTier(level), 4) : BestTier(level);
        if (Minimum < Maximum) return this with { Tier = tier };
        int step = Stat switch
        {
            GearStat.Evasion => Gear.EvasionPerPoint,
            GearStat.Shield => Gear.ShieldPerPoint,
            _ => 1
        };
        return this with { Minimum = Math.Max(1, Value - step), Maximum = Value + step, Tier = tier };
    }

    public static GearRoll Existing(GearStat stat, int value) => new(stat, value, value, value, 0);

    public static GearRoll[] FromBonus(Bonus b)
    {
        int[] values = [b.PhysicalDamage, b.Guard, b.MoveSpeed, b.Fire, b.Lightning, b.Cold, b.Chaos, b.Evasion, b.Shield, b.SpellDamage, b.AttackSpeed, b.CastSpeed,
            b.LifeOnKill, b.ManaOnKill, b.ShieldOnKill];
        return Enum.GetValues<GearStat>().Where(s => values[(int)s] > 0)
            .Select(s => Existing(s, values[(int)s])).ToArray();
    }

    public static Bonus Total(IReadOnlyList<GearRoll> rolls)
    {
        int Sum(GearStat stat) => rolls.Where(r => r.Stat == stat).Sum(r => r.Value);
        return new(Sum(GearStat.PhysicalDamage), Sum(GearStat.Armor), Sum(GearStat.MoveSpeed),
            Sum(GearStat.Fire), Sum(GearStat.Lightning), Sum(GearStat.Cold), Sum(GearStat.Chaos), Sum(GearStat.Evasion), Sum(GearStat.Shield),
            Sum(GearStat.SpellDamage), Sum(GearStat.AttackSpeed), Sum(GearStat.CastSpeed),
            Sum(GearStat.LifeOnKill), Sum(GearStat.ManaOnKill), Sum(GearStat.ShieldOnKill));
    }

    // Convert old armor rolls, including their tier bounds, once when constructing the item.
    public static GearRoll[] ForBase(IReadOnlyList<GearRoll> rolls, GearSlot slot, GearAttribute attribute, int level)
    {
        bool scales = Gear.Scales(slot);
        var result = new List<GearRoll>();
        foreach (var roll in rolls)
        {
            if (!scales || roll.Stat != GearStat.Armor || attribute == GearAttribute.Str) result.Add(roll);
            else
            {
                int factor = attribute == GearAttribute.Dex ? Gear.EvasionPerPoint : Gear.ShieldPerPoint;
                result.Add(new(attribute == GearAttribute.Dex ? GearStat.Evasion : GearStat.Shield,
                    roll.Value * factor, roll.Minimum * factor, roll.Maximum * factor, roll.Tier, roll.Kind));
            }
        }
        var defense = attribute switch
        {
            GearAttribute.Dex => GearStat.Evasion,
            GearAttribute.Int => GearStat.Shield,
            _ => GearStat.Armor
        };
        if (scales && !result.Any(r => r.Stat == defense && r.Kind is Affix.Auto or Affix.Implicit))
            result.Add(attribute switch
            {
                GearAttribute.Dex => Existing(GearStat.Evasion, Gear.EvasionPerPoint),
                GearAttribute.Int => Existing(GearStat.Shield, Gear.ShieldPerPoint),
                _ => Existing(GearStat.Armor, 1)
            });
        // Old saves predate affix tags. Their first matching defense is the base.
        bool needsBase = scales && !result.Any(r => r.Kind == Affix.Implicit && r.Stat == defense);
        int prefixes = 0, suffixes = 0;
        var normalized = new List<GearRoll>();
        foreach (var roll in result)
        {
            var kind = roll.Kind;
            if (kind == Affix.Auto && needsBase && roll.Stat == defense)
            {
                needsBase = false;
                kind = Affix.Implicit;
            }
            if (kind == Affix.Auto)
                kind = ExplicitKind(roll.Stat);
            if (kind == Affix.Prefix && ++prefixes > 3 || kind == Affix.Suffix && ++suffixes > 3) continue;
            normalized.Add(roll.WithRange(level) with { Kind = kind });
        }
        return normalized.ToArray();
    }

    public string Description => $"+{Value}{(IsPercent(Stat) ? "%" : "")} {Label(Stat).ToLowerInvariant()}";

    public override string ToString()
    {
        string unit = IsPercent(Stat) ? "%" : "";
        string range = $"T{Tier}   ·   {Minimum}–{Maximum}{unit}";
        return $"{Kind} · {Label(Stat)}   +{Value}{unit}     ({range})";
    }
}
