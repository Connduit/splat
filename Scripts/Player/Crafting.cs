using System;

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

    public static string Name(GearSlot slot) => slot switch
    {
        GearSlot.Weapon => "Ember blade",
        GearSlot.Armor => "Vault plate",
        GearSlot.Charm => "Dawn seal",
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public static Gear Roll(GearSlot slot, Quality quality, Random random)
    {
        int tier = (int)quality;
        int power = slot == GearSlot.Weapon ? random.Next(3,6) + tier * 2 : 0;
        int guard = slot == GearSlot.Armor ? random.Next(1,3) + tier : 0;
        int haste = slot == GearSlot.Charm ? random.Next(6,11) + tier * 4 : 0;
        // Magic rolls one distinct secondary modifier. Rare rolls both.
        if (tier > 0)
        {
            int first = ((int)slot + random.Next(1,3)) % 3;
            if (power == 0 && (tier == 2 || first == 0)) power = random.Next(1,4);
            if (guard == 0 && (tier == 2 || first == 1)) guard = 1;
            if (haste == 0 && (tier == 2 || first == 2)) haste = random.Next(3,9);
        }
        return new(Name(slot), slot, new Bonus(power, guard, haste), quality);
    }
}
