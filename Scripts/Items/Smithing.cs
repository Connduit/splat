using System;
using System.Linq;
using System.Collections.Generic;

public enum Method { Add, Remove, Replace, Roll, Reforge, Preserve, Raise, Drill, Inlay, Extract, Enchant, Cleanse, Create }
public sealed record PatternRecipe(Method Action,string Name,int Gold,int Iron,int Dust=0)
{
    public string Cost => $"{Gold} gold   {Iron} iron   {Dust} dust";
}

public static class Smithing
{
    public static readonly PatternRecipe[] Recipes = [
        new(Method.Add,"Add Random Affix",12,3), new(Method.Remove,"Erase Selected Affix",8,1),
        new(Method.Replace,"Replace with Random Prefix / Suffix",16,3),
        new(Method.Roll,"Reroll Selected Value in Range",6,1),
        new(Method.Reforge,"Replace All Affixes Randomly",15,4),
        new(Method.Preserve,"Reforge Others • Keep Selected",24,5,1),
        new(Method.Raise,"Improve Tier • Random New Value",30,6,2),
        new(Method.Drill,"Open Socket",15,3), new(Method.Inlay,"Forge and Insert Rune",10,3),
        new(Method.Extract,"Destroy Last Rune",4,1),
        new(Method.Enchant,"Apply or Replace Enchantment",20,4,1),
        new(Method.Cleanse,"Erase Enchantment",5,1),
        new(Method.Create,"Forge Uncommon Gear • Random Base and Roll",12,4)
    ];
    public static readonly Bonus[] Runes = [
        new(GearStat.PhysicalDamage,8), new(GearStat.ElementalDamage,8), new(GearStat.Armor,18),
        new(GearStat.ManaRegen,2), new(GearStat.Speed,4), new(GearStat.SummonDamage,12)
    ];
    public static readonly Bonus[] Enchants = [
        new(GearStat.Efficiency,1), new(GearStat.StatusDuration,20), new(GearStat.KillHealFlat,2)
    ];
    public static int Limit(ItemDefinition d) => d.Category==ItemCategory.Accessory ? 1 : 2;
    // Tier numbers are stable in saves. Category restrictions come from the affix.
    private static readonly (int Level,int Scale,int Weight)[] Tiers =
        [(13,4,10),(9,3,20),(5,2,30),(1,1,40)];

    public static int Best(int level, Quality quality) =>
        Math.Max(ItemCatalog.Qualities[(int)quality].BestTier,Array.FindIndex(Tiers,t=>level>=t.Level)+1);

    public static int PickTier(int best,Random random)
    {
        int total=0;
        for (int i=best-1;i<Tiers.Length;i++) total+=Tiers[i].Weight;
        int roll=random.Next(total);
        for (int i=best-1;i<Tiers.Length;i++)
            if ((roll-=Tiers[i].Weight)<0) return i+1;
        throw new InvalidOperationException("Empty tier pool");
    }

    public static GearRoll Roll(Affix a,int tier,Random random)
    {
        int min=a.Min*Tiers[tier-1].Scale, max=a.Max*Tiers[tier-1].Scale;
        return new(a,tier,min,max,random.Next(min,max+1));
    }

    internal static string? Prepare(Item item,Method action,int target,int choice,Random? random,out ItemData result)
    {
        var data = ItemData.Capture(item);
        result = data;
        var rolls = item.Rolls.ToList();
        int best = Best(item.Level,item.Quality);
        bool selected = (uint)target<rolls.Count;
        int budget = ItemCatalog.Qualities[(int)item.Quality].Count;
        if (action is Method.Remove or Method.Replace or Method.Roll or Method.Preserve or Method.Raise && !selected)
            return "Choose an existing affix.";
        switch (action)
        {
            case Method.Add:
            case Method.Replace:
            case Method.Reforge:
            case Method.Preserve:
                int count = rolls.Count;
                GearStat? excluded = null;
                if (action==Method.Add)
                {
                    if (count>=budget) return "No empty affix slot. Erase a roll first.";
                    count++;
                }
                else if (action==Method.Replace)
                {
                    excluded=rolls[target].Definition.Stat;
                    rolls.RemoveAt(target);
                }
                else
                {
                    if (count<1 || action==Method.Preserve && count<2) return "Too few affixes.";
                    rolls=action==Method.Preserve ? [rolls[target]] : [];
                }
                while (rolls.Count<count)
                {
                    var pool=ItemCatalog.Affixes.Where(a=>a.Level<=item.Level && a.Stat!=excluded &&
                        (a.Categories & item.Definition.Category)!=0 && (a.Kind & item.Definition.Allowed)!=0 &&
                        (action is Method.Reforge or Method.Preserve || (int)a.Kind==choice+1) &&
                        !rolls.Any(r=>r.Definition.Family==a.Family)).ToArray();
                    if (pool.Length==0) return "No eligible affix in this group.";
                    var a=pool[random?.Next(pool.Length) ?? 0];
                    rolls.Add(random==null ? new(a,4,0,0,0) : Roll(a,PickTier(best,random),random));
                }
                break;
            case Method.Remove: rolls.RemoveAt(target); break;
            case Method.Roll:
            case Method.Raise:
                var old=rolls[target];
                int tier=old.Tier-(action==Method.Raise ? 1 : 0);
                if (tier<best) return "At the item level or rarity tier limit.";
                if (random!=null) rolls[target]=Roll(old.Definition,tier,random);
                break;
            case Method.Drill:
                if (item.Sockets>=Limit(item.Definition)) return "Socket limit reached.";
                result=data with { Sockets=item.Sockets+1 };
                return null;
            case Method.Inlay:
                if ((uint)choice>=Runes.Length || item.Runes.Length>=item.Sockets || item.Runes.Contains(Runes[choice].Stat))
                    return "Needs an empty socket and a different rune.";
                result=data with { Runes=[..item.Runes,Runes[choice].Stat] };
                return null;
            case Method.Extract:
                if (item.Runes.Length==0) return "No rune to destroy.";
                result=data with { Runes=item.Runes[..^1] };
                return null;
            case Method.Enchant:
                if ((uint)choice>=Enchants.Length || item.Enchant==Enchants[choice].Stat) return "Choose another enchantment.";
                result=data with { Enchant=Enchants[choice].Stat };
                return null;
            case Method.Cleanse:
                if (item.Enchant==null) return "No enchantment.";
                result=data with { Enchant=null };
                return null;
            default: return "Unknown recipe.";
        }
        if (random!=null) result=data with { Rolls=rolls.Select(r=>new RollData(r.Definition.Stat,r.Tier,r.Minimum,r.Maximum,r.Value)).ToArray() };
        return null;
    }
}

public sealed partial class Loadout
{
    internal static readonly string[] Materials = ["Iron","Tempered Iron","Enchanted Alloy","Rune Steel","Ancient Core","Primordial Shard"];
    private int[] _stock = new int[Materials.Length];
    internal string Stock => string.Join("   •   ",Materials.Skip(1).Select((name,i)=>$"{name} {_stock[i+1]}"));
    internal static int YieldTier(Item item) => Math.Min((int)item.Quality,item.Level>=13 ? 5 : item.Level>=9 ? 4 : 3);
    internal (int Tier,int Count) Cost(Item? item, Method? method=null,int target=0)
    {
        if (item==null || method==Method.Create) return default;
        int tier=(int)item.Quality;
        if (method==Method.Enchant) tier=Math.Max(2,tier);
        if (method==Method.Raise && (uint)target<item.Rolls.Count)
            tier=Math.Max(tier,6-item.Rolls[target].Tier);
        if (method==null && item.Upgrade>0) tier=Math.Max(tier,item.Upgrade);
        if (tier==0) return default;
        int count=1+(item.Level>=13 ? 1 : 0)+(item.Definition.Weapon?.TwoHanded==true ? 1 : 0)
            +(method is Method.Raise or Method.Preserve ? 1 : 0);
        return (tier,count);
    }
    internal string Reagent(Item? item,Method? method=null,int target=0)
    {
        var (tier,count)=Cost(item,method,target);
        return count==0 ? "" : $"   {Materials[tier]}  {_stock[tier]}/{count}";
    }
    internal bool Funded(Item? item,Method? method=null,int target=0)
    {
        var (tier,count)=Cost(item,method,target);
        return _stock[tier]>=count;
    }

    public int Dust { get; private set; }
    public string? CraftIssue(int index,Item? item,PatternRecipe recipe,int target,int choice)
    {
        if (_closed || InDungeon || !Smithing.Recipes.Contains(recipe)) return "Forge unavailable.";
        if (recipe.Action==Method.Create)
        {
            if (Free<0) return "Pack full.";
        }
        else
        {
            if (item==null || At(index)!=item || item.Owner!=this || item.Starter || item.Locked || item.Salvaged)
                return "Select unlocked gear in your pack.";
            var issue=Smithing.Prepare(item,recipe.Action,target,choice,null,out _);
            if (issue!=null) return issue;
        }
        if (!Funded(item,recipe.Action,target)) return "Salvage gear for"+Reagent(item,recipe.Action,target);
        return Gold<recipe.Gold || Iron<recipe.Iron || Dust<recipe.Dust ? "Insufficient materials." : null;
    }

    public bool Craft(int index,Item? item,PatternRecipe recipe,int target,int choice)
    {
        if (CraftIssue(index,item,recipe,target,choice)!=null) return false;
        if (recipe.Action==Method.Create)
        {
            var created=new ItemGenerator(Random.Shared.Next()).Generate(Level,quality:Quality.Uncommon);
            if (created==null || !Add(created)) return false;
        }
        else
        {
            if (Smithing.Prepare(item!,recipe.Action,target,choice,Random.Shared,out var result)!=null) return false;
            var updated=result.Restore(new());
            updated.Owner=this;
            _bag[index]=updated;
            item!.Salvaged=true;
            item.Owner=null;
        }
        var (tier,count)=Cost(item,recipe.Action,target);
        _stock[tier]-=count;
        Gold-=recipe.Gold;
        Iron-=recipe.Iron;
        Dust-=recipe.Dust;
        return true;
    }
}
