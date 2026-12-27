using System;
using System.Collections.Generic;
using static GearStat;

public sealed class GearBonuses
{
    public static readonly GearBonuses Empty = new([]);
    private readonly int[] _values = new int[Enum.GetValues<GearStat>().Length];
    public int this[GearStat stat] => _values[(int)stat];
    public float Percent(GearStat stat) => this[stat] * .01f;

    public GearBonuses(IEnumerable<Item> items)
    {
        foreach (var item in items)
            foreach (var bonus in item.Bonuses())
                if (bonus.Stat != WeaponDamage) _values[(int)bonus.Stat] += bonus.Value;
    }

    public float DamageBonus(DamageType type) => type switch
    {
        DamageType.Physical => Percent(PhysicalDamage),
        DamageType.Fire or DamageType.Cold or DamageType.Lightning => Percent(ElementalDamage),
        _ => 0
    };

    public CharacterStats Apply(CharacterStats stats)
    {
        var a = stats.Attributes;
        Stat Increase(Stat stat, GearStat key) => stat with { Added = stat.Added + Percent(key) };
        float resist = Percent(Resistance);
        return stats with
        {
            MaxHealth = stats.MaxHealth.Value + this[Health],
            MoveSpeed = Increase(stats.MoveSpeed, Speed),
            AttackSpeed = Increase(stats.AttackSpeed, AttackSpeed),
            CritChance = stats.CritChance.Value + Percent(CritChance),
            CritMultiplier = stats.CritMultiplier.Value + Percent(CritMultiplier),
            Armor = stats.Armor.Value + this[Armor],
            Fire = stats.Fire.Value + resist, Cold = stats.Cold.Value + resist, Lightning = stats.Lightning.Value + resist,
            Attributes = new(a.Strength + this[Strength], a.Dexterity + this[Dexterity],
                a.Intelligence + this[Intelligence], a.Vitality + this[Vitality],
                a.Wisdom + this[Wisdom], a.Willpower + this[Willpower])
        };
    }
}
