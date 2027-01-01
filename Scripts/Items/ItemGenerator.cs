using System;
using System.Collections.Generic;
using System.Linq;

public sealed class ItemGenerator(int seed)
{
    private readonly Random _random = new(seed);

    // Cache static eligibility only. Each drop still rolls its own quality, families and values.
    private static readonly int LastBaseLevel=ItemCatalog.Items.Max(d=>d.RequiredLevel);
    private static readonly int LastAffixLevel=ItemCatalog.Affixes.Max(a=>a.Level);
    private readonly Dictionary<(int,ItemCategory),ItemDefinition[]> _bases=new();
    private readonly Dictionary<(int,ItemCategory,AffixKind),Affix[]> _affixes=new();
    private static readonly ILookup<string,Inscription> Ordinary=Inscription.All.Where(m=>m.Boss==null).ToLookup(m=>m.BaseId);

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
        IReadOnlyList<int>? weights = null, Contract? challenge=null,bool major=false,string? boss=null)
    {
        var baseKey=(Math.Clamp(level,0,LastBaseLevel),categories);
        if (!_bases.TryGetValue(baseKey,out var bases))
            _bases[baseKey]=bases=ItemCatalog.Items.Where(d=>d.Drops && d.RequiredLevel<=level &&
                (categories & d.Category)!=0).ToArray();
        if (bases.Length == 0) return null;
        var definition = bases[_random.Next(bases.Length)];
        var rarity = quality ?? Pick(Enum.GetValues<Quality>(),
            q => weights?[(int)q] ?? ItemCatalog.Qualities[(int)q].Weight);
        Inscription? target=null;
        GearStat? rune=null;
        bool focused=false;
        if (challenge!=null)
        {
            if (rarity<Quality.Mythic && _random.Next(100)<challenge.Bonus/3+(challenge.Has("fine") ? 8 : 0)) rarity++;
            string? prize=major && challenge.SingleCourt && challenge.Exclusive is {} chosen && boss!=null &&
                Inscription.All.Any(i=>i.Id==chosen && i.Boss==boss) ? chosen :
                challenge.Target!=null && major && _random.Next(100)<20+challenge.Tier ? challenge.Target :
                major && challenge.Trial!=null && _random.Next(100)<35 ? challenge.Trial.Prize : null;
            if (prize!=null)
            {
                focused=true;
                var focus=LootFocus.All.FirstOrDefault(i=>i.Id==prize) ?? new LootFocus(prize,prize,"Relic");
                if (focus.Rune!=null)
                {
                    if (Smithing.Limit(definition)==0)
                    {
                        var eligibleBases = bases.Where(d=>Smithing.Limit(d)>0).ToArray();
                        if (eligibleBases.Length==0)
                            eligibleBases = ItemCatalog.Items.Where(d=>d.Drops && d.RequiredLevel<=level && Smithing.Limit(d)>0).ToArray();
                        definition=eligibleBases[_random.Next(eligibleBases.Length)];
                    }
                    rune=focus.Rune;
                }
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
        // Preserve attunements and pinnacle prizes. Replace a drop rather than adding extra gear.
        if (major && boss!=null && !focused && _random.Next(100)<25)
        {
            var prizes=Inscription.All.Where(m=>m.Boss==boss && ItemCatalog.Items.Any(d=>d.Id==m.BaseId && d.RequiredLevel<=level)).ToArray();
            if (prizes.Length>0)
            {
                target=prizes[_random.Next(prizes.Length)];
                definition=ItemCatalog.Items.Single(d=>d.Id==target.BaseId);
                if (rarity<Quality.Rare) rarity=Quality.Rare;
            }
        }
        var rule = ItemCatalog.Qualities[(int)rarity];
        var key=(Math.Min(level,LastAffixLevel),definition.Category,definition.Allowed);
        if (!_affixes.TryGetValue(key,out var available))
            _affixes[key]=available=ItemCatalog.Affixes.Where(a=>(a.Categories & definition.Category)!=0 &&
                (a.Kind & definition.Allowed)!=0 && a.Level<=level).ToArray();
        var pool=rule.Count>0 ? new List<Affix>(available) : null;
        var rolls = new List<GearRoll>();
        int best = Smithing.Best(level,rarity);
        while (rolls.Count < rule.Count && pool is { Count:>0 })
        {
            var affix = Pick(pool, a => a.Weight);
            int tier = Smithing.PickTier(best,_random);
            rolls.Add(Smithing.Roll(affix,tier,_random));
            if (rolls.Count<rule.Count) pool.RemoveAll(a => a.Family == affix.Family);
        }
        var rolled = definition.Base with { Value = definition.Base.Value + _random.Next(1 + Math.Min(8, level / 2)) };
        Inscription? mark = null;
        if (target==null && level>=3 && rarity>=Quality.Uncommon && _random.Next(100)<(rarity>=Quality.Epic ? 55 : 22))
        {
            var eligible = Ordinary[definition.Id].Where(m=>m.Skill==null || rarity>=Quality.Rare).ToArray();
            if (eligible.Length>0) mark = eligible[_random.Next(eligible.Length)];
        }
        int sockets = rune!=null || rarity>=Quality.Rare && _random.Next(4)==0 ? 1 : 0;
        return new(definition, level, rarity, rolled, rolls.ToArray()) { Mark=target ?? mark,
            Sockets=Math.Min(sockets,Smithing.Limit(definition)), Runes=rune is {} stat ? [stat] : [] };
    }
}
