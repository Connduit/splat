using System;
using System.Linq;
using System.Collections.Generic;

public sealed class LootFilter
{
    public string Name { get; set; } = "Show all";
    public Quality Minimum { get; set; }
    public ItemCategory Category { get; set; } = ItemCategory.Equipment;
    public int Level { get; set; } = 1;
    public string BaseId { get; set; } = "";
    public string Kind { get; set; } = "";
    public GearStat? Affix { get; set; }
    public int Tier { get; set; } = 4;
    public bool Socket { get; set; }
    public bool Highlight { get; set; }
    public bool Notify { get; set; }
    public bool Recycle { get; set; }

    public static readonly string[] Kinds = ["","Unique","Set","Relic","Curse","Rune","Runeword","Boss"];
    public bool Valid() => Name.Length is >0 and <=24 && Enum.IsDefined(Minimum) &&
        Enum.IsDefined(Category) && (Category & ItemCategory.Equipment)!=0 && Level is >=1 and <=100 &&
        (BaseId=="" || ItemCatalog.Items.Any(d=>d.Id==BaseId)) && Kinds.Contains(Kind) &&
        (Affix==null || ItemCatalog.Affixes.Any(a=>a.Stat==Affix)) && Tier is >=1 and <=4;

    public bool Matches(Item item)
    {
        if (item.Quality<Minimum || item.Level<Level || (Category & item.Definition.Category)==0 ||
            BaseId!="" && item.Definition.Id!=BaseId || (Kind switch {
                ""=>false,"Rune"=>item.Runes.Length==0,"Runeword"=>item.Word==null,
                "Boss"=>item.Mark?.Boss==null,_=>Kind!=item.Kind }) ||
            Socket && item.Sockets<=item.Runes.Length) return false;
        if (Affix==null && Tier==4) return true;
        foreach (var roll in item.Rolls)
            if (roll.Tier<=Tier && (Affix==null || Affix==roll.Definition.Stat)) return true;
        return false;
    }

    public bool Junk(Item item) => Recycle && item.Quality<=Quality.Uncommon && item.Kind=="" &&
        !item.Starter && !item.Favorite && !item.Locked && item.Upgrade==0 && item.Sockets==0 &&
        item.Enchant==null && !Matches(item);
}

public sealed partial class Hero
{
    public List<LootFilter> Filters { get; init; } = [new(),new(){Name="Hide common",Minimum=Quality.Uncommon},
        new(){Name="Rare and above",Minimum=Quality.Rare},new(){Name="Caster",Affix=GearStat.ElementalDamage,Highlight=true}];
    public int FilterIndex { get; set; }
    internal LootFilter Filter => Filters[FilterIndex];
}

public sealed partial class Loadout
{
    // Only fresh, extracted pack rewards may be recycled on a smith visit.
    public int RecycleRewards(LootFilter filter)
    {
        if (InDungeon || _closed) return 0;
        int count=0;
        for (int i=0;i<Capacity;i++)
        {
            if (At(i) is not { PendingRecycle:true } item) continue;
            item.PendingRecycle=false;
            if (filter.Junk(item) && Salvage(i,item)) count++;
        }
        return count;
    }
}
