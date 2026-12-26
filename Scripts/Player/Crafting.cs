using System;
using System.Linq;
using System.Collections.Generic;

public enum Orb { Transmutation, Alteration, Alchemy, Regal, Chaos }

public readonly record struct Materials(int Iron, int Dust)
{
    public bool Covers(Materials cost) => Iron >= cost.Iron && Dust >= cost.Dust;
    public static Materials operator +(Materials a, Materials b) => new(a.Iron + b.Iron, a.Dust + b.Dust);
    public static Materials operator -(Materials a, Materials b) => new(a.Iron - b.Iron, a.Dust - b.Dust);
    public override string ToString() => $"{Iron} iron   ·   {Dust} dust";
}

public readonly record struct SalvageYield(int Iron, int Alteration, int Chaos)
{
    public static SalvageYield operator +(SalvageYield a, SalvageYield b) =>
        new(a.Iron + b.Iron, a.Alteration + b.Alteration, a.Chaos + b.Chaos);

    public override string ToString()
    {
        var parts = new List<string>();
        if (Iron > 0) parts.Add($"{Iron} iron");
        if (Alteration > 0) parts.Add($"{Alteration} Alteration shards");
        if (Chaos > 0) parts.Add($"{Chaos} Chaos shard{(Chaos == 1 ? "" : "s")}");
        return string.Join(" · ", parts);
    }
}

public static class Crafting
{
    public static SalvageYield Salvage(Quality quality) => quality switch
    {
        Quality.Common => new(1,0,0),
        Quality.Magic => new(0,2,0),
        Quality.Rare => new(0,0,1),
        _ => throw new ArgumentOutOfRangeException(nameof(quality))
    };

    public static Materials Cost(Quality quality) => quality switch
    {
        Quality.Common => new(2,0),
        Quality.Magic => new(3,1),
        Quality.Rare => new(5,3),
        _ => throw new ArgumentOutOfRangeException(nameof(quality))
    };

    public static readonly GearSlot[] Bases = Enum.GetValues<GearSlot>().Where(s => Base(s) == s).ToArray();

    public static GearSlot Base(GearSlot slot) => slot switch
    {
        GearSlot.Ring2 => GearSlot.Ring,
        >= GearSlot.Flask2 and <= GearSlot.Flask5 => GearSlot.Flask,
        GearSlot.Trinket2 => GearSlot.Trinket,
        _ => slot
    };

    public static string Label(GearSlot slot) => slot switch
    {
        GearSlot.Charm => "Amulet",
        GearSlot.Weapon => "Main hand",
        GearSlot.Armor => "Body",
        _ => Base(slot).ToString()
    };

    public static string Name(GearSlot slot, GearAttribute attribute = GearAttribute.Str) => Base(slot) switch
    {
        GearSlot.Weapon => "Ember blade",
        GearSlot.Armor => attribute switch { GearAttribute.Dex => "Vault leather", GearAttribute.Int => "Vault cloth", _ => "Vault plate" },
        GearSlot.Charm => "Dawn seal",
        GearSlot.Offhand => "Iron shield",
        GearSlot.Helmet => "Ash helm",
        GearSlot.Gloves => "Wolf grips",
        GearSlot.Boots => "Wind boots",
        GearSlot.Belt => "Hide belt",
        GearSlot.Ring => "Rune ring",
        GearSlot.Trinket => attribute switch
        {
            GearAttribute.Str => "Bloodstone Idol",
            GearAttribute.Dex => "Falcon Feather",
            _ => "Star Prism"
        },
        GearSlot.Flask => "Random flask",
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public static string OrbEffect(Orb orb) => orb switch
    {
        Orb.Transmutation => "Upgrade Common to Magic",
        Orb.Alchemy => "Upgrade Common to Rare",
        Orb.Regal => "Magic → Rare · adds resistance",
        _ => $"Reroll {Requires(orb)} modifiers"
    };

    public static Quality Requires(Orb orb) => orb switch
    {
        Orb.Transmutation or Orb.Alchemy => Quality.Common,
        Orb.Alteration or Orb.Regal => Quality.Magic,
        Orb.Chaos => Quality.Rare,
        _ => throw new ArgumentOutOfRangeException(nameof(orb))
    };

    public static bool CanApply(Gear item, Orb orb) => item.Identified && item.Quality == Requires(orb) &&
        (orb != Orb.Regal || item.Rolls.Count(r => r.Kind == Affix.Suffix) < 3);

    public static Gear Reforge(Gear item, Orb orb, Random random)
    {
        var quality = orb is Orb.Transmutation or Orb.Alteration ? Quality.Magic : Quality.Rare;
        if (orb == Orb.Regal)
        {
            int tier = GearRoll.RollTier(random, item.RequiredLevel);
            var resistance = GearRoll.Roll(random, Resistance(random), 19 - tier, 25 - tier, tier);
            return Gear.FromRolls(item.Name, item.Slot, quality, item.RequiredLevel,
                [.. item.Rolls, resistance], item.TwoHanded, item.Attribute ?? GearAttribute.Str, item.Weapon);
        }
        Gear rolled;
        do rolled = Roll(item.Slot, quality, random, item.RequiredLevel, item.TwoHanded, item.Attribute ?? GearAttribute.Str, item.Weapon, activeTrinket: item.ActiveTrinket);
        while (rolled.Bonus == item.Bonus);
        return Gear.FromRolls(item.Name, item.Slot, quality, item.RequiredLevel, rolled.Rolls, item.TwoHanded, item.Attribute ?? GearAttribute.Str, item.Weapon);
    }

    private static GearStat Resistance(Random random) => GearStat.Fire + random.Next(4);

    public static string WeaponName(WeaponType type, bool twoHanded) => (type, twoHanded) switch
    {
        (WeaponType.Sword, true) => "Ember greatsword",
        (WeaponType.Sword, false) => Name(GearSlot.Weapon),
        (WeaponType.Axe, true) => "Ember greataxe",
        (WeaponType.Mace, true) => "Ember maul",
        _ => $"Ember {type.ToString().ToLowerInvariant()}"
    };

    public static string RelicName(GearAttribute stat) => stat switch
    {
        GearAttribute.Str => "Granite Heart",
        GearAttribute.Dex => "Hawkeye Fang",
        _ => "Astral Lens"
    };

    public static Gear Roll(GearSlot slot, Quality quality, Random random, int level = 1, bool twoHanded = false, GearAttribute? attribute = null, WeaponType? weapon = null, FlaskKind? flaskKind = null, bool activeTrinket = false)
    {
        int rarity = (int)quality;
        var kind = Base(slot);
        var rolls = new List<GearRoll>();
        void Add(GearStat stat, int min, int max, int multiplier = 1)
        {
            int tier = GearRoll.RollTier(random, level);
            int bonus = 4 - tier;
            rolls.Add(GearRoll.Roll(random, stat, (min + bonus) * multiplier, (max + bonus) * multiplier, tier));
        }

        int offset = rarity * 2;
        switch (kind)
        {
            case GearSlot.Weapon:
                int multiplier = twoHanded ? 2 : 1;
                Add(GearStat.PhysicalDamage, 3 + offset, 5 + offset, multiplier);
                break;
            case GearSlot.Armor:
                Add(GearStat.Armor, 1 + rarity, 2 + rarity);
                break;
            case GearSlot.Charm or GearSlot.Boots:
                Add(GearStat.MoveSpeed, 6 + rarity * 4, 10 + rarity * 4);
                break;
            case GearSlot.Gloves:
                Add(GearStat.PhysicalDamage, 1 + rarity, 2 + rarity);
                break;
            case GearSlot.Offhand or GearSlot.Helmet or GearSlot.Belt:
                Add(GearStat.Armor, 1 + rarity, 2 + rarity);
                break;
        }
        if (kind is GearSlot.Weapon or GearSlot.Armor or GearSlot.Charm)
        {
            var primary = rolls[0].Stat;
            var extra = (GearStat)(((int)primary + random.Next(1,3)) % 3);
            bool Include(GearStat stat) => stat != primary && (rarity == 2 || rarity == 1 && stat == extra);
            if (Include(GearStat.PhysicalDamage)) Add(GearStat.PhysicalDamage, 1, 3);
            if (Include(GearStat.Armor))
            {
                if (kind == GearSlot.Weapon) Add(Resistance(random), 7, 14);
                else Add(GearStat.Armor, 1, 2);
            }
            if (Include(GearStat.MoveSpeed)) Add(GearStat.MoveSpeed, 3, 8);
        }
        else
        {
            int count = rarity + (kind is GearSlot.Ring or GearSlot.Flask ? 1 : 0);
            for (int i = 0; i < count; i++)
                Add(Resistance(random), 7, 14);
        }
        // Resolve the generic roll bands to the base's combat type before storing the item.
        void Specialize(bool caster)
        {
            for (int i = 0; i < rolls.Count; i++)
            {
                var stat = rolls[i].Stat;
                if (stat == GearStat.PhysicalDamage && caster) stat = GearStat.SpellDamage;
                if (stat == GearStat.MoveSpeed && kind == GearSlot.Weapon)
                    stat = caster ? GearStat.CastSpeed : GearStat.AttackSpeed;
                rolls[i] = rolls[i] with { Stat = stat };
            }
        }
        if (kind == GearSlot.Weapon)
        {
            var types = Weapons.For(twoHanded);
            var weaponType = weapon ?? types[random.Next(types.Length)];
            Specialize(Weapons.Caster(weaponType));
            return Gear.FromRolls(WeaponName(weaponType, twoHanded), slot, quality, level, rolls, twoHanded, weapon: weaponType);
        }
        if (Gear.Scales(kind))
        {
            var stat = attribute ?? (GearAttribute)random.Next(3);
            if (!rolls.Any(r => r.Stat == GearStat.Armor))
                Add(GearStat.Armor, 1, 2);
            if (kind == GearSlot.Trinket)
            {
                if (activeTrinket)
                {
                    if (stat == GearAttribute.Str)
                    {
                        rolls.RemoveAll(r => r.Stat == GearStat.Armor);
                        Add(GearStat.Armor, 3, 5);
                    }
                    else Add(stat == GearAttribute.Int ? GearStat.SpellDamage : GearStat.PhysicalDamage, 4, 7);
                    rolls[^1] = rolls[^1] with { Kind = Affix.Implicit };
                    var relic = Gear.FromRolls(RelicName(stat), slot, quality, level, rolls, attribute: stat);
                    relic.ActiveTrinket = true;
                    return relic;
                }
                var effect = stat switch
                {
                    GearAttribute.Str => GearStat.LifeOnKill,
                    GearAttribute.Dex => GearStat.ManaOnKill,
                    _ => GearStat.ShieldOnKill
                };
                Add(effect, 1, 2);
                rolls[^1] = rolls[^1] with { Kind = Affix.Implicit };
            }
            Specialize(stat == GearAttribute.Int);
            return Gear.FromRolls(Name(slot, stat), slot, quality, level, rolls, attribute: stat);
        }
        if (kind != GearSlot.Flask) return Gear.FromRolls(Name(slot), slot, quality, level, rolls);
        var type = flaskKind ?? (FlaskKind)random.Next(3);
        var flask = Gear.FromRolls($"{type} flask", slot, quality, level, rolls);
        flask.Flask = type;
        return flask;
    }
}
