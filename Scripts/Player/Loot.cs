using System;

public enum Difficulty { Normal, Hard, Nightmare }
public enum MonsterRank { Common, Elite, Rare }
public enum Quality { Common, Magic, Rare }

public readonly record struct Loot(int Gold, Gear? Item)
{
    public static int Tier(Difficulty difficulty, MonsterRank rank) => (int)difficulty + (int)rank;
    public static int Experience(int tier) => 30 + 10 * tier;

    // Independent rolls let an encounter drop neither, either, or both rewards.
    public static Loot Roll(int tier, Random random, int level = 1)
    {
        int gold = random.Next(100) < 60 + 9 * tier ? random.Next(4, 10) * (1 + tier) : 0;
        if (random.Next(100) >= 35 + 13 * tier) return new(gold, null);

        int roll = random.Next(100);
        Quality quality = roll < 5 + 8 * tier ? Quality.Rare :
            roll < 30 + 15 * tier ? Quality.Magic : Quality.Common;
        var slot = Crafting.Bases[random.Next(Crafting.Bases.Length)];
        int requirement = Math.Max(1, level + random.Next(-2, 2));
        var item = Crafting.Roll(slot, quality, random, requirement, slot == GearSlot.Weapon && random.Next(2) == 1);
        item.Identified = quality == Quality.Common;
        return new(gold, item);
    }
}
