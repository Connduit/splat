using System;
using System.Collections.Generic;
using System.Linq;

public sealed class ItemGenerator(int seed)
{
    private readonly Random _random = new(seed);

    private T Pick<T>(IReadOnlyList<T> entries, Func<T, int> weight)
    {
        int total = entries.Sum(weight);
        if (total <= 0) throw new ArgumentException("No eligible weighted entries");
        int roll = _random.Next(total);
        foreach (var entry in entries)
        {
            roll -= weight(entry);
            if (roll < 0) return entry;
        }
        throw new InvalidOperationException();
    }

    public static Item Fixed(ItemDefinition definition, bool starter = false) =>
        new(definition, definition.RequiredLevel, Quality.Common, starter ? default : definition.Base, [], starter);

    public Item? Generate(int level, ItemCategory categories = ItemCategory.Equipment, Quality? quality = null,
        IReadOnlyList<int>? weights = null)
    {
        var bases = ItemCatalog.Items.Where(d => d.Drops && d.RequiredLevel <= level &&
            (categories & d.Category) != 0).ToArray();
        if (bases.Length == 0) return null;
        var definition = bases[_random.Next(bases.Length)];
        var rarity = quality ?? Pick(Enum.GetValues<Quality>(),
            q => weights?[(int)q] ?? ItemCatalog.Qualities[(int)q].Weight);
        var rule = ItemCatalog.Qualities[(int)rarity];
        var pool = ItemCatalog.Affixes.Where(a => (a.Categories & definition.Category) != 0 &&
            (a.Kind & definition.Allowed) != 0 && a.Level <= level).ToList();
        var rolls = new List<GearRoll>();
        int best = Math.Max(rule.BestTier, Math.Clamp(4 - (level - 1) / 4, 1, 4));
        while (rolls.Count < rule.Count && pool.Count > 0)
        {
            var affix = Pick(pool, a => a.Weight);
            int tier = _random.Next(best, 5);
            int min = affix.Min * (5 - tier), max = affix.Max * (5 - tier);
            rolls.Add(new(affix, tier, min, max, _random.Next(min, max + 1)));
            pool.RemoveAll(a => a.Family == affix.Family);
        }
        var rolled = definition.Base with { Value = definition.Base.Value + _random.Next(1 + Math.Min(8, level / 2)) };
        Inscription? mark = null;
        if (level>=3 && rarity>=Quality.Uncommon && _random.Next(100)<(rarity>=Quality.Epic ? 55 : 22))
        {
            var eligible = Inscription.All.Where(m=>m.BaseId==definition.Id).ToArray();
            if (eligible.Length>0) mark = eligible[_random.Next(eligible.Length)];
        }
        return new(definition, level, rarity, rolled, rolls.ToArray()) { Mark=mark };
    }
}
