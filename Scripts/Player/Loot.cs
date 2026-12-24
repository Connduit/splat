using System;

public enum Difficulty { Normal, Hard, Nightmare }
public enum MonsterRank { Common, Elite, Rare }
public enum Quality { Common, Magic, Rare }

public readonly record struct Loot(int Gold, Gear? Item)
{
    public static int Tier(Difficulty difficulty, MonsterRank rank) => (int)difficulty + (int)rank;
    public static int Experience(int tier) => 40 + 15 * tier;

    // Independent rolls let an encounter drop neither, either, or both rewards.
    public static Loot Roll(int tier, Random random)
    {
        int gold = random.Next(100) < 60 + 9 * tier ? random.Next(4, 10) * (1 + tier) : 0;
        if (random.Next(100) >= 35 + 13 * tier) return new(gold, null);

        int roll = random.Next(100);
        Quality quality = roll < 5 + 8 * tier ? Quality.Rare :
            roll < 30 + 15 * tier ? Quality.Magic : Quality.Common;
        int strength = (int)quality + 1;
        Gear item = random.Next(3) switch
        {
            0 => new("Crypt axe", GearSlot.Weapon, new(Power: 2 + strength * 2), quality),
            1 => new("Ash plate", GearSlot.Armor, new(Guard: 2 + strength), quality),
            _ => new("Moon seal", GearSlot.Charm, new(Haste: 5 * strength, Power: strength), quality)
        };
        return new(gold, item);
    }
}
