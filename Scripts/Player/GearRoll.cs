using System;
using System.Collections.Generic;
using System.Linq;

public enum GearStat { Damage, Armor, Speed, Fire, Lightning, Cold, Chaos, Evasion, Shield }

public readonly record struct GearRoll(GearStat Stat, int Value, int Minimum, int Maximum, int Tier)
{
    public static GearRoll Fixed(GearStat stat, int value) => new(stat, value, value, value, 0);

    public static GearRoll[] FixedStats(Bonus b)
    {
        int[] values = [b.Power, b.Guard, b.Haste, b.Fire, b.Lightning, b.Cold, b.Chaos, b.Evasion, b.Shield];
        return Enum.GetValues<GearStat>().Where(s => values[(int)s] > 0)
            .Select(s => Fixed(s, values[(int)s])).ToArray();
    }

    public static Bonus Total(IReadOnlyList<GearRoll> rolls)
    {
        int Sum(GearStat stat) => rolls.Where(r => r.Stat == stat).Sum(r => r.Value);
        return new(Sum(GearStat.Damage), Sum(GearStat.Armor), Sum(GearStat.Speed),
            Sum(GearStat.Fire), Sum(GearStat.Lightning), Sum(GearStat.Cold), Sum(GearStat.Chaos), Sum(GearStat.Evasion), Sum(GearStat.Shield));
    }

    // Convert old armor rolls, including their tier bounds, once when constructing the item.
    public static GearRoll[] ForBase(IReadOnlyList<GearRoll> rolls, GearSlot slot, GearAttribute attribute)
    {
        if (!Gear.Scales(slot)) return rolls.ToArray();
        var result = new List<GearRoll>();
        foreach (var roll in rolls)
        {
            if (roll.Stat != GearStat.Armor || attribute == GearAttribute.Str) result.Add(roll);
            else
            {
                int factor = attribute == GearAttribute.Dex ? Gear.EvasionPerPoint : Gear.ShieldPerPoint;
                result.Add(new(attribute == GearAttribute.Dex ? GearStat.Evasion : GearStat.Shield,
                    roll.Value * factor, roll.Minimum * factor, roll.Maximum * factor, roll.Tier));
            }
        }
        if (!result.Any(r => r.Stat is GearStat.Armor or GearStat.Shield or GearStat.Evasion))
            result.Add(attribute switch
            {
                GearAttribute.Dex => Fixed(GearStat.Evasion, Gear.EvasionPerPoint),
                GearAttribute.Int => Fixed(GearStat.Shield, Gear.ShieldPerPoint),
                _ => Fixed(GearStat.Armor, 1)
            });
        return result.ToArray();
    }

    public override string ToString()
    {
        string unit = Stat is >= GearStat.Speed and <= GearStat.Chaos ? "%" : "";
        string name = Stat is >= GearStat.Fire and <= GearStat.Chaos ? $"{Stat} resistance" : Stat == GearStat.Shield ? "Energy shield" : Stat.ToString();
        string range = Minimum == Maximum ? "Fixed" : $"T{Tier}   ·   {Minimum}–{Maximum}{unit}";
        return $"{name}   +{Value}{unit}     ({range})";
    }
}
