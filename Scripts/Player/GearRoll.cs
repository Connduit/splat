using System;
using System.Collections.Generic;
using System.Linq;

public enum GearStat { Damage, Armor, Speed, Fire, Lightning, Cold, Chaos }

public readonly record struct GearRoll(GearStat Stat, int Value, int Minimum, int Maximum, int Tier)
{
    public static GearRoll Fixed(GearStat stat, int value) => new(stat, value, value, value, 0);

    public static GearRoll[] FixedStats(Bonus b)
    {
        int[] values = [b.Power, b.Guard, b.Haste, b.Fire, b.Lightning, b.Cold, b.Chaos];
        return Enum.GetValues<GearStat>().Where(s => values[(int)s] > 0)
            .Select(s => Fixed(s, values[(int)s])).ToArray();
    }

    public static Bonus Total(IReadOnlyList<GearRoll> rolls)
    {
        int Sum(GearStat stat) => rolls.Where(r => r.Stat == stat).Sum(r => r.Value);
        return new(Sum(GearStat.Damage), Sum(GearStat.Armor), Sum(GearStat.Speed),
            Sum(GearStat.Fire), Sum(GearStat.Lightning), Sum(GearStat.Cold), Sum(GearStat.Chaos));
    }

    public override string ToString()
    {
        string unit = Stat >= GearStat.Speed ? "%" : "";
        string name = Stat >= GearStat.Fire ? $"{Stat} resistance" : Stat.ToString();
        string range = Minimum == Maximum ? "Fixed" : $"T{Tier}   ·   {Minimum}–{Maximum}{unit}";
        return $"{name}   +{Value}{unit}     ({range})";
    }
}
