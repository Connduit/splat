using System;
using System.Linq;

public enum Orb { Transmutation, Alteration, Alchemy, Regal, Chaos }

public readonly record struct Materials(int Iron, int Dust)
{
    public bool Covers(Materials cost) => Iron >= cost.Iron && Dust >= cost.Dust;
    public static Materials operator +(Materials a, Materials b) => new(a.Iron + b.Iron, a.Dust + b.Dust);
    public static Materials operator -(Materials a, Materials b) => new(a.Iron - b.Iron, a.Dust - b.Dust);
    public override string ToString() => $"{Iron} iron   ·   {Dust} dust";
}

public static class Crafting
{
    public static Materials Salvage(Quality quality) => quality switch
    {
        Quality.Common => new(1,0),
        Quality.Magic => new(2,1),
        Quality.Rare => new(3,3),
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
        >= GearSlot.Flask2 => GearSlot.Flask,
        _ => slot
    };

    public static string Label(GearSlot slot) => slot switch
    {
        GearSlot.Charm => "Amulet",
        GearSlot.Weapon => "Main hand",
        GearSlot.Armor => "Body",
        _ => Base(slot).ToString()
    };

    public static string Name(GearSlot slot) => Base(slot) switch
    {
        GearSlot.Weapon => "Ember blade",
        GearSlot.Armor => "Vault plate",
        GearSlot.Charm => "Dawn seal",
        GearSlot.Offhand => "Iron shield",
        GearSlot.Helmet => "Ash helm",
        GearSlot.Gloves => "Wolf grips",
        GearSlot.Boots => "Wind boots",
        GearSlot.Belt => "Hide belt",
        GearSlot.Ring => "Rune ring",
        GearSlot.Flask => "Ward flask",
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public static Materials Price(Orb orb) => orb switch
    {
        Orb.Transmutation => new(2,0),
        Orb.Alteration => new(1,0),
        Orb.Alchemy => new(4,3),
        Orb.Regal => new(2,2),
        Orb.Chaos => new(1,1),
        _ => throw new ArgumentOutOfRangeException(nameof(orb))
    };

    public static Quality Requires(Orb orb) => orb switch
    {
        Orb.Transmutation or Orb.Alchemy => Quality.Common,
        Orb.Alteration or Orb.Regal => Quality.Magic,
        Orb.Chaos => Quality.Rare,
        _ => throw new ArgumentOutOfRangeException(nameof(orb))
    };

    public static Gear Reforge(Gear item, Orb orb, Random random)
    {
        var quality = orb is Orb.Transmutation or Orb.Alteration ? Quality.Magic : Quality.Rare;
        Bonus bonus;
        if (orb == Orb.Regal) bonus = AddResistance(item.Bonus, random, 18);
        else
        {
            do bonus = Roll(item.Slot, quality, random, item.RequiredLevel).Bonus;
            while (bonus == item.Bonus);
        }
        return new(item.Name, item.Slot, bonus, quality, item.RequiredLevel);
    }

    private static Bonus AddResistance(Bonus b, Random random, int value) => random.Next(4) switch
    {
        0 => b with { Fire = b.Fire + value },
        1 => b with { Lightning = b.Lightning + value },
        2 => b with { Cold = b.Cold + value },
        _ => b with { Chaos = b.Chaos + value }
    };

    public static Gear Roll(GearSlot slot, Quality quality, Random random, int level = 1)
    {
        int tier = (int)quality;
        int scaling = (level - 1) / 4;
        var kind = Base(slot);
        var bonus = kind switch
        {
            GearSlot.Weapon => new Bonus(Power: random.Next(3,6) + tier * 2 + scaling),
            GearSlot.Armor => new Bonus(Guard: random.Next(1,3) + tier + scaling),
            GearSlot.Charm or GearSlot.Boots => new Bonus(Haste: random.Next(6,11) + tier * 4 + scaling),
            GearSlot.Gloves => new Bonus(Power: 1 + tier + scaling),
            GearSlot.Offhand or GearSlot.Helmet or GearSlot.Belt => new Bonus(Guard: 1 + tier),
            _ => new Bonus()
        };
        if (kind is GearSlot.Weapon or GearSlot.Armor or GearSlot.Charm)
        {
            int first = ((int)kind + random.Next(1,3)) % 3;
            if (tier > 0 && bonus.Power == 0 && (tier == 2 || first == 0)) bonus = bonus with { Power = random.Next(1,4) };
            if (tier > 0 && bonus.Guard == 0 && (tier == 2 || first == 1)) bonus = bonus with { Guard = 1 };
            if (tier > 0 && bonus.Haste == 0 && (tier == 2 || first == 2)) bonus = bonus with { Haste = random.Next(3,9) };
        }
        else
        {
            int rolls = tier + (kind is GearSlot.Ring or GearSlot.Flask ? 1 : 0);
            for (int i = 0; i < rolls; i++)
                bonus = AddResistance(bonus, random, random.Next(7,15) + scaling);
        }
        return new(Name(slot), slot, bonus, quality, level);
    }
}
