using System;

public enum Difficulty { Normal, Hard, Nightmare }
public enum MonsterRank { Common, Elite, Rare }
public enum Quality { Common, Magic, Rare }

public readonly record struct Loot(int Gold, Gear? Item)
{
    public static int Tier(Difficulty difficulty, MonsterRank rank) => (int)difficulty + (int)rank;
    public static int Experience(int tier) => 30 + 10 * tier;

    // Independent rolls let an encounter drop neither, either, or both rewards.
    public static Loot Roll(int tier, Random random, int level = 1, Atlas atlas = 0, bool guardian = false)
    {
        int gold = random.Next(100) < 60 + 9 * tier + atlas.Bonus(Atlas.Mint, 15) ? random.Next(4, 10) * (1 + tier) : 0;
        if (gold > 0)
        {
            gold += atlas.Bonus(Atlas.Toll, 2);
            if (atlas.Has(Atlas.Ransom)) gold *= 2;
            if (atlas.Has(Atlas.Crown)) gold /= 2;
        }
        bool bounty = guardian && atlas.Has(Atlas.Regicide);
        int chance = 35 + 13 * tier + atlas.Bonus(Atlas.Cache, 5) + atlas.Bonus(Atlas.Forge, 8)
            + atlas.Bonus(Atlas.Crucible, 20) - atlas.Bonus(Atlas.Vault, 10);
        if (!bounty && random.Next(100) >= chance) return new(gold, null);

        int roll = random.Next(100);
        Quality quality = bounty || roll < 5 + 8 * tier + atlas.Bonus(Atlas.Relics, 5) + atlas.Bonus(Atlas.Vault, 20) ? Quality.Rare :
            roll < 30 + 15 * tier ? Quality.Magic : Quality.Common;
        var slot = Crafting.Bases[random.Next(Crafting.Bases.Length)];
        int requirement = Math.Clamp(level, 1, CharacterBuild.MaxLevel);
        var item = Crafting.Roll(slot, quality, random, requirement, slot == GearSlot.Weapon && random.Next(2) == 1);
        item.Identified = quality == Quality.Common;
        return new(gold, item);
    }
}
