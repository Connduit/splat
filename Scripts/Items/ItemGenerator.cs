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
        IReadOnlyList<int>? weights = null, Contract? challenge=null,bool major=false)
    {
        var bases = ItemCatalog.Items.Where(d => d.Drops && d.RequiredLevel <= level &&
            (categories & d.Category) != 0).ToArray();
        if (bases.Length == 0) return null;
        var definition = bases[_random.Next(bases.Length)];
        var rarity = quality ?? Pick(Enum.GetValues<Quality>(),
            q => weights?[(int)q] ?? ItemCatalog.Qualities[(int)q].Weight);
        Inscription? target=null;
        GearStat? rune=null;
        if (challenge!=null)
        {
            if (rarity<Quality.Mythic && _random.Next(100)<challenge.Bonus/3+(challenge.Has("fine") ? 8 : 0)) rarity++;
            string? prize=challenge.Target!=null && major && _random.Next(100)<20+challenge.Tier ? challenge.Target :
                major && challenge.Trial!=null && _random.Next(100)<35 ? challenge.Trial.Prize : null;
            if (prize!=null)
            {
                var focus=LootFocus.All.Single(i=>i.Id==prize);
                if (focus.Rune!=null) rune=focus.Rune;
                else if (focus.Category!=0)
                {
                    var options=ItemCatalog.Items.Where(d=>d.Drops && d.Category==focus.Category && d.RequiredLevel<=level).ToArray();
                    if (options.Length>0) definition=options[_random.Next(options.Length)];
                }
                else
                {
                    target=Inscription.All.Single(i=>i.Id==prize);
                    definition=ItemCatalog.Items.Single(d=>d.Id==target.BaseId);
                }
                level=Math.Max(level,definition.RequiredLevel);
                if (rarity<Quality.Rare) rarity=Quality.Rare;
            }
        }
        var rule = ItemCatalog.Qualities[(int)rarity];
        var pool = ItemCatalog.Affixes.Where(a => (a.Categories & definition.Category) != 0 &&
            (a.Kind & definition.Allowed) != 0 && a.Level <= level).ToList();
        var rolls = new List<GearRoll>();
        int best = Smithing.Best(level,rarity);
        while (rolls.Count < rule.Count && pool.Count > 0)
        {
            var affix = Pick(pool, a => a.Weight);
            int tier = Smithing.PickTier(best,_random);
            rolls.Add(Smithing.Roll(affix,tier,_random));
            pool.RemoveAll(a => a.Family == affix.Family);
        }
        var rolled = definition.Base with { Value = definition.Base.Value + _random.Next(1 + Math.Min(8, level / 2)) };
        Inscription? mark = null;
        if (level>=3 && rarity>=Quality.Uncommon && _random.Next(100)<(rarity>=Quality.Epic ? 55 : 22))
        {
            var eligible = Inscription.All.Where(m=>m.BaseId==definition.Id).ToArray();
            if (eligible.Length>0) mark = eligible[_random.Next(eligible.Length)];
        }
        return new(definition, level, rarity, rolled, rolls.ToArray()) { Mark=target ?? mark, Sockets=rune!=null || rarity>=Quality.Rare && _random.Next(4)==0 ? 1 : 0, Runes=rune is {} stat ? [stat] : [] };
    }
}
