using System;
using System.Collections.Generic;
using static GearStat;

public sealed class GearBonuses
{
    public static readonly GearBonuses Empty = new([]);
    private readonly int[] _values = new int[Enum.GetValues<GearStat>().Length];
    private readonly Dictionary<string,Support> _gifts=new();
    public Support Gift(string skill) => _gifts.GetValueOrDefault(skill);
    private readonly Dictionary<string,int> _skills=new();
    public float SkillBonus(string id) => _skills.GetValueOrDefault(id)*.01f;
    public int this[GearStat stat] => _values[(int)stat];
    public float Percent(GearStat stat) => this[stat] * .01f;

    public GearBonuses(IEnumerable<Item> items, Hero? hero = null, IEnumerable<Bonus>? temporary = null)
    {
        HashSet<string>? seen = null;
        Dictionary<Collection,int>? sets = null;
        foreach (var item in items)
        {
            if (item.Mark is { Skill:{} skill } unique) _gifts[skill]=unique.Gift;
            if (item.Mark is { Set:{} set } mark && (seen ??= new()).Add(mark.Id))
            {
                sets ??= new();
                int count = sets[set] = sets.GetValueOrDefault(set)+1;
                if (count>=2)
                {
                    var effect = count==2 ? set.Pair : set.Trio;
                    _values[(int)effect.Stat] += effect.Value;
                }
            }
            foreach (var roll in item.Rolls)
                if (roll.Definition.SkillId is {} id) _skills[id]=_skills.GetValueOrDefault(id)+roll.Value;
            foreach (var bonus in item.Bonuses())
                if (bonus.Stat != WeaponDamage) _values[(int)bonus.Stat] += bonus.Value;
        }
        // Generic capacity and recovery apply to the primary pool. Mana-only gear
        // is applied here for native casters, or by ResourcePlan for secondary Mana.
        if (hero==null || hero.Resource.Name=="Mana")
        {
            _values[(int)Mana]+=this[ManaCapacity];
            _values[(int)ManaRegen]+=this[ManaRecovery];
            if (hero!=null) _values[(int)ManaCapacity]=_values[(int)ManaRecovery]=0;
        }
        if (hero == null) return;
        foreach (var bonus in hero.Bonuses()) _values[(int)bonus.Stat] += bonus.Value;
        if (temporary != null)
            foreach (var bonus in temporary) _values[(int)bonus.Stat] += bonus.Value;
        _values[(int)PhysicalDamage] += this[Strength];
        _values[(int)AttackSpeed] += this[Dexterity];
        _values[(int)ElementalDamage] += this[Intelligence];
        _values[(int)Health] += this[Vitality] * 5;
        // Class starting capacity already includes innate Wisdom.
        int innateWisdom = hero.Legacy ? 0 : hero.Class.Attributes[Array.IndexOf(Hero.Primary,Wisdom)];
        _values[(int)Mana] += (this[Wisdom]-innateWisdom) * 3;
        _values[(int)ManaRegen] += this[Willpower];
    }

    public float DamageBonus(DamageType type) => type switch
    {
        DamageType.Physical => Percent(PhysicalDamage),
        DamageType.Holy => Percent(ElementalDamage)+Percent(HolyDamage),
        DamageType.Shadow => Percent(ElementalDamage)+Percent(ShadowDamage),
        DamageType.Arcane => Percent(ElementalDamage)+Percent(ArcaneDamage),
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
