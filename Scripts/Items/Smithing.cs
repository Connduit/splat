using System;
using System.Linq;
using System.Collections.Generic;

public sealed record Runeword(string Id,string Name,GearStat First,GearStat Second,ItemCategory Category,Bonus Effect)
{
    public bool Fits(Item item) => item.Definition.Category==Category && item.Sockets==2 &&
        item.Level>=9 && item.Quality>=Quality.Rare;
    public string Recipe => $"{Smithing.RuneName(First)} → {Smithing.RuneName(Second)}  •  Rare+ {Category} Lv 9+";
}

public enum Method { Add, Remove, Replace, Roll, Reforge, Preserve, Raise, Drill, Inlay, Extract, Enchant, Cleanse, Create, Bind, Reverse, Recut, Polish, Study, Ward, Infuse }
public sealed record PatternRecipe(Method Action,string Name,int Gold,int Iron,int Dust=0,int Level=1,int Catalyst=0)
{
    public string Cost => Smithing.Orb(Action) is {} orb ? "1 "+orb.Name : string.Join("   ·   ",new[]{
        Gold>0 ? $"{Gold} gold" : null, Iron>0 ? $"{Iron} iron" : null, Dust>0 ? $"{Dust} dust" : null,
        Catalyst>0 ? "1 "+Loadout.Materials[Catalyst] : null
    }.Where(c=>c!=null));
}

public sealed record ForgeOrb(Method Action,string Name,int Ingredient,int Amount,int DropWeight)
{
    public int Tier => Loadout.FirstOrb+Array.IndexOf(Smithing.Orbs,this);
    public string Price => $"{Amount} {(Ingredient==1 ? "dust" : "iron")}";
}

public static class Smithing
{
    public static readonly ForgeOrb[] Orbs = [
        new(Method.Roll,"Scrying Orb",1,1,40),
        new(Method.Add,"Growth Orb",2,4,12),
        new(Method.Reforge,"Flux Orb",2,6,25),
        new(Method.Remove,"Severance Orb",1,1,18),
        new(Method.Replace,"Alteration Orb",1,2,5)
    ];
    public static ForgeOrb? Orb(Method action) => Orbs.FirstOrDefault(o=>o.Action==action);
    public const int RaiseChance=35;
    public static readonly PatternRecipe[] Recipes = [
        new(Method.Add,"Add Random Affix",0,0),
        new(Method.Remove,"Erase Random Affix",0,0,0,3),
        new(Method.Replace,"Replace with Random Prefix / Suffix",0,0,0,4),
        new(Method.Roll,"Reroll Selected Value",0,0),
        new(Method.Reforge,"Reforge All Affixes",0,0,0,2),
        new(Method.Preserve,"Reforge Others • Keep Selected",0,0,4,7),
        new(Method.Raise,"Attempt Tier Upgrade",0,0,3,8),
        new(Method.Drill,"Open Socket",0,3),
        new(Method.Inlay,"Forge and Insert Rune",0,5,1,3),
        new(Method.Extract,"Destroy Last Rune",8,0,0,3),
        new(Method.Enchant,"Roll Random Enchantment",0,0,3,5),
        new(Method.Cleanse,"Erase Enchantment",12,0,0,5),
        new(Method.Create,"Forge Random Uncommon Gear",0,8,0,2),
        new(Method.Bind,"Inscribe Runeword",68,0,5,10),
        new(Method.Reverse,"Reverse Rune Order",0,0,2,5),
        new(Method.Recut,"Replace Last Rune",0,4,2,6),
        new(Method.Polish,"Lucky Roll • Best of Two",0,0,4,9),
        new(Method.Study,"Roll Skill Damage",0,0,3,8,6),
        new(Method.Ward,"Roll Defense",0,0,2,6,7),
        new(Method.Infuse,"Roll Damage Type",0,0,3,7,8)
    ];
    public static readonly Bonus[] Runes = [
        new(GearStat.PhysicalDamage,8),
        new(GearStat.ElementalDamage,8),
        new(GearStat.Armor,18),
        new(GearStat.ManaRegen,2),
        new(GearStat.Speed,4),
        new(GearStat.SummonDamage,12),
        new(GearStat.Health,24),
        new(GearStat.HolyDamage,9),
        new(GearStat.ShadowDamage,9),
        new(GearStat.ArcaneDamage,9),
        new(GearStat.AilmentDamage,10),
        new(GearStat.Duration,10),
        new(GearStat.StatusDuration,12),
        new(GearStat.ProjectileDamage,9),
        new(GearStat.MeleeDamage,9),
        new(GearStat.Mana,12),
        new(GearStat.BarrierBonus,10),
        new(GearStat.CritChance,3),
        new(GearStat.Cooldown,3),
        new(GearStat.Area,7),
        new(GearStat.ArmorPiercing,3),
        new(GearStat.BlockChance,3),
        new(GearStat.StackDamage,2),
        new(GearStat.KillHealFlat,2),
        new(GearStat.AttackSpeed,5),
        new(GearStat.Evasion,3),
    ];
    public static string RuneName(GearStat stat) => stat switch
    {
        GearStat.PhysicalDamage=>"Fell",
        GearStat.ElementalDamage=>"Glim",
        GearStat.Armor=>"Rook",
        GearStat.ManaRegen=>"Dew",
        GearStat.Speed=>"Rush",
        GearStat.SummonDamage=>"Brood",
        GearStat.Health=>"Cairn",
        GearStat.HolyDamage=>"Chime",
        GearStat.ShadowDamage=>"Veil",
        GearStat.ArcaneDamage=>"Spire",
        GearStat.AilmentDamage=>"Thorn",
        GearStat.Duration=>"Eon",
        GearStat.StatusDuration=>"Mire",
        GearStat.ProjectileDamage=>"Wing",
        GearStat.MeleeDamage=>"Fist",
        GearStat.Mana=>"Lake",
        GearStat.BarrierBonus=>"Briar",
        GearStat.CritChance=>"Eye",
        GearStat.Cooldown=>"Hush",
        GearStat.Area=>"Basin",
        GearStat.ArmorPiercing=>"Fang",
        GearStat.BlockChance=>"Shell",
        GearStat.StackDamage=>"Bell",
        GearStat.KillHealFlat=>"Leech",
        GearStat.AttackSpeed=>"Gale",
        GearStat.Evasion=>"Mist",
        _=>throw new ArgumentOutOfRangeException(nameof(stat))
    };
    public static readonly Runeword[] Words = [
        new("sundering","Sundering",GearStat.PhysicalDamage,GearStat.ArmorPiercing,ItemCategory.Weapon,new(GearStat.MeleeDamage,22)),
        new("low-tide","Low Tide",GearStat.Mana,GearStat.ManaRegen,ItemCategory.Offhand,new(GearStat.MagicAccess,1)),
        new("first-rain","First Rain",GearStat.ManaRegen,GearStat.Mana,ItemCategory.Armor,new(GearStat.Efficiency,2)),
        new("quiet-burial","Quiet Burial",GearStat.ShadowDamage,GearStat.SummonDamage,ItemCategory.Armor,new(GearStat.KillRestore,3)),
        new("spirit-host","Spirit Host",GearStat.SummonDamage,GearStat.ShadowDamage,ItemCategory.Offhand,new(GearStat.SummonDamage,27)),
        new("arrowfall","Arrowfall",GearStat.ProjectileDamage,GearStat.CritChance,ItemCategory.Weapon,new(GearStat.Shots,1)),
        new("watchfire","Watchfire",GearStat.Armor,GearStat.BlockChance,ItemCategory.Shield,new(GearStat.Riposte,30)),
        new("evening-star","Evening Star",GearStat.HolyDamage,GearStat.StackDamage,ItemCategory.Weapon,new(GearStat.HolyDamage,24)),
        new("night-bloom","Night Bloom",GearStat.AilmentDamage,GearStat.Duration,ItemCategory.Armor,new(GearStat.HexDamage,15)),
        new("storm-glass","Storm Glass",GearStat.ElementalDamage,GearStat.ArcaneDamage,ItemCategory.Weapon,new(GearStat.Chains,2)),
        new("hearthwall","Hearthwall",GearStat.BarrierBonus,GearStat.Health,ItemCategory.Shield,new(GearStat.BarrierBonus,36)),
        new("red-wake","Red Wake",GearStat.MeleeDamage,GearStat.KillHealFlat,ItemCategory.Weapon,new(GearStat.HitRestore,2)),
        new("mourning-wind","Mourning Wind",GearStat.AttackSpeed,GearStat.Speed,ItemCategory.Armor,new(GearStat.Blades,1)),
        new("chapel-fog","Chapel Fog",GearStat.Evasion,GearStat.Cooldown,ItemCategory.Armor,new(GearStat.Evasion,7)),
        new("far-bank","Far Bank",GearStat.Area,GearStat.StatusDuration,ItemCategory.Offhand,new(GearStat.Duration,22)),
        new("blood-script","Blood Script",GearStat.CritChance,GearStat.PhysicalDamage,ItemCategory.Offhand,new(GearStat.FuryAccess,1)),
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

    public static (int Min,int Max) Range(Affix a,int tier) =>
        (a.Min*Tiers[tier-1].Scale,a.Max*Tiers[tier-1].Scale);

    public static GearRoll Roll(Affix a,int tier,Random random)
    {
        var (min,max)=Range(a,tier);
        return new(a,tier,min,max,random.Next(min,max+1));
    }

    public static Affix[] Imprints(Method action) => ItemCatalog.Affixes.Where(a=>action switch {
        Method.Study=>a.SkillId!=null,
        Method.Ward=>a.Stat is GearStat.Armor or GearStat.BlockChance or GearStat.Evasion or GearStat.Resistance or GearStat.BarrierBonus,
        Method.Infuse=>a.Stat is GearStat.PhysicalDamage or GearStat.ElementalDamage or GearStat.HolyDamage or GearStat.ArcaneDamage or GearStat.ShadowDamage,
        _=>false }).OrderBy(a=>a.Name,StringComparer.Ordinal).ToArray();

    internal static Affix[] ImprintPool(Item item,Method action,int target) =>
        Imprints(action).Where(a=>a.Level<=item.Level && (a.Categories & item.Definition.Category)!=0 &&
            (a.Kind & item.Definition.Allowed)!=0 && a!=item.Rolls[target].Definition &&
            !item.Rolls.Where((_,i)=>i!=target).Any(r=>r.Definition.Family==a.Family)).ToArray();

    internal static string? Prepare(Item item,Method action,int target,int choice,Random? random,out ItemData result)
    {
        var data = ItemData.Capture(item);
        result = data;
        var rolls = item.Rolls.ToList();
        int best = Best(item.Level,item.Quality);
        bool selected = (uint)target<rolls.Count;
        int budget = ItemCatalog.Qualities[(int)item.Quality].Count;
        if (action is Method.Replace or Method.Roll or Method.Preserve or Method.Raise or Method.Polish or Method.Study or Method.Ward or Method.Infuse && !selected)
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
                    int pick=random?.Next(pool.Sum(entry=>entry.Weight)) ?? 0;
                    var a=pool.First(entry=>(pick-=entry.Weight)<0);
                    rolls.Add(random==null ? new(a,4,0,0,0) : Roll(a,PickTier(best,random),random));
                }
                break;
            case Method.Remove:
                if (rolls.Count==0) return "No affixes to remove.";
                if (random!=null) rolls.RemoveAt(random.Next(rolls.Count));
                break;
            case Method.Roll:
            case Method.Raise:
                var old=rolls[target];
                if (action==Method.Roll && old.Minimum==old.Maximum) return "This affix has a fixed value at its current tier.";
                int tier=old.Tier;
                if (action==Method.Raise && tier<=best) return "At the item level or rarity tier limit.";
                if (random!=null)
                {
                    if (action==Method.Raise && random.Next(100)<RaiseChance) tier--;
                    rolls[target]=tier==old.Tier
                        ? old with {Value=random.Next(old.Minimum,old.Maximum+1)}
                        : Roll(old.Definition,tier,random);
                }
                break;
            case Method.Study:
            case Method.Ward:
            case Method.Infuse:
                if (item.Quality<Quality.Rare || item.Level<5) return "Requires Rare+ gear of level 5+.";
                var options=ImprintPool(item,action,target);
                if (options.Length==0) return "No compatible replacement for this affix.";
                if (random!=null)
                {
                    int ticket=random.Next(options.Sum(a=>a.Weight));
                    var imprint=options.First(a=>(ticket-=a.Weight)<0);
                    rolls[target]=Roll(imprint,rolls[target].Tier,random);
                }
                break;
            case Method.Polish:
                var jewel=rolls[target];
                if (item.Level<9 || item.Quality<Quality.Rare || jewel.Value>=jewel.Maximum)
                    return "Requires a non-maximal roll on Lv 9+ Rare gear or better.";
                if (random!=null)
                {
                    int Draw()=>random.Next(jewel.Minimum,jewel.Maximum+1);
                    rolls[target]=jewel with {Value=Math.Max(Draw(),Draw())};
                }
                break;
            case Method.Bind:
                if ((uint)choice>=Words.Length || !Words[choice].Fits(item) || item.Runes.Length!=0)
                    return "Match the recipe on Lv 9+ Rare gear with two empty sockets.";
                result=data with { Runes=[Words[choice].First,Words[choice].Second] };
                return null;
            case Method.Reverse:
                if (item.Runes.Length!=2) return "Needs two installed runes.";
                result=data with { Runes=[item.Runes[1],item.Runes[0]] };
                return null;
            case Method.Recut:
                if (item.Runes.Length==0 || (uint)choice>=Runes.Length || item.Runes.Contains(Runes[choice].Stat))
                    return "Needs an installed rune and a different replacement.";
                result=data with { Runes=[..item.Runes[..^1],Runes[choice].Stat] };
                return null;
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
                var poolEnchants=Enchants.Where(e=>e.Stat!=item.Enchant).ToArray();
                if (random!=null) result=data with { Enchant=poolEnchants[random.Next(poolEnchants.Length)].Stat };
                return null;
            case Method.Cleanse:
                if (item.Enchant==null) return "No enchantment.";
                result=data with { Enchant=null };
                return null;
            default: return "Unknown recipe.";
        }
        if (random!=null) result=data with { Rolls=rolls.Select(r=>new RollData(r.Definition.Stat,r.Tier,r.Minimum,r.Maximum,r.Value,r.Definition.SkillId)).ToArray() };
        return null;
    }
}

public sealed partial class Loadout
{
    internal const int FirstOrb=13;
    internal static readonly string[] Materials = ["Iron","Tempered Iron","Enchanted Alloy","Rune Steel","Ancient Core","Primordial Shard",
        "Grave Salt","Briar Sap","Kiln Glass","Rime","Crown Wax","Void Ink","Star Ash",
        ..Smithing.Orbs.Select(o=>o.Name)];
    internal static int EssenceTier(Item item)
    {
        if (item.Mark?.Boss is not {} boss) return 0;
        foreach (var region in Province.All)
        {
            if (boss==Pinnacle.For(region.Id).Name) return 12;
            if (boss==region.Sovereign || boss==region.Rival) return 6+region.Index;
        }
        return 0;
    }
    private int[] _stock = new int[Materials.Length];
    internal void RecoverReagent(Province region) => _stock[6+region.Index]++;
    internal int MaterialCount(int tier) => tier==0 ? Iron : _stock[tier];
    internal static int YieldTier(Item item) => Math.Min((int)item.Quality,item.Level>=13 ? 5 : item.Level>=9 ? 4 : 3);
    internal (int Tier,int Count) Cost(Item? item, Method? method=null,int target=0)
    {
        if (item==null || method==Method.Create || method is {} action && Smithing.Orb(action)!=null) return default;
        int essence=EssenceTier(item);
        if (method==null && essence>0 && _stock[essence]>0) return (essence,1);
        int tier=(int)item.Quality;
        if (method==Method.Bind || method==Method.Inlay && item.Runes.Length==1 &&
            item.Level>=9 && item.Quality>=Quality.Rare) tier=Math.Max(3,tier);
        if (method==Method.Recut) tier=Math.Max(1,tier);
        if (method is Method.Polish or Method.Study or Method.Ward or Method.Infuse && (uint)target<item.Rolls.Count)
            tier=Math.Max(tier,6-item.Rolls[target].Tier);
        if (method==Method.Enchant) tier=Math.Max(2,tier);
        if (method==Method.Raise && (uint)target<item.Rolls.Count)
            tier=Math.Max(tier,6-item.Rolls[target].Tier);
        if (method==null && item.Upgrade>0) tier=Math.Max(tier,item.Upgrade);
        if (tier==0) return default;
        int count=1+(item.Level>=13 ? 1 : 0)+(item.Definition.Weapon?.TwoHanded==true ? 1 : 0)
            +(method is Method.Raise or Method.Preserve ? 1 : 0);
        if (method==null && essence>0 && _stock[tier]<count && ForgeStash?.Stock(essence)>0)
            return (essence,1);
        return (tier,count);
    }
    // Only the active Haven pack may charge the shared stash. Run copies have no profile link.
    internal Profile? ForgeProfile { private get; set; }
    private Loadout? ForgeStash => ForgeProfile is { Running:false, HasCharacters:true } p && p.Pack==this ? p.Stash : null;
    private bool ForgeAvailable => !_closed && !InDungeon && (ForgeProfile==null || ForgeStash!=null);
    private int Carried(int slot) => slot==2 ? Iron : Currency(slot);
    private long Available(int slot) => (long)Carried(slot)+(ForgeStash?.Currency(slot) ?? 0);

    private IEnumerable<(int Slot,int Amount)> ForgeCosts(Item? item,PatternRecipe? recipe,int target)
    {
        if (recipe!=null && Smithing.Orb(recipe.Action) is {} orb)
        {
            yield return (orb.Tier+2,1);
            yield break;
        }
        int gold=recipe?.Gold ?? Commerce.Temper.Gold;
        int iron=recipe?.Iron ?? Commerce.Temper.Iron;
        if (gold>0) yield return (0,gold);
        if (iron>0) yield return (2,iron);
        if (recipe is { Dust:>0 }) yield return (1,recipe.Dust);
        if (recipe is { Catalyst:>0 }) yield return (recipe.Catalyst+2,1);
        var (tier,count)=Cost(item,recipe?.Action,target);
        if (count>0) yield return (tier+2,count);
    }

    private static string ForgeCurrency(int slot) => slot switch { 0=>"Gold", 1=>"Dust", _=>Materials[slot-2] };

    internal string ForgePayment(Item? item,PatternRecipe? recipe=null,int target=0)
    {
        var lines=new List<string>();
        foreach (var (slot,amount) in ForgeCosts(item,recipe,target))
        {
            int pack=Math.Min(amount,Carried(slot));
            lines.Add($"{ForgeCurrency(slot)}    Pack {pack}    Stash {amount-pack}");
        }
        return string.Join("\n",lines);
    }

    private void Debit(int slot,int amount)
    {
        if (slot==0) Gold-=amount;
        else if (slot==1) Dust-=amount;
        else if (slot==2 && Character!=null) Iron-=amount;
        else _stock[slot-2]-=amount;
    }

    internal long OrbCount(ForgeOrb orb) => Available(orb.Tier+2);
    internal bool CanMint(ForgeOrb orb) => ForgeAvailable && ForgeStash is {} stash &&
        Smithing.Orbs.Contains(orb) && stash.Stock(orb.Tier)<100000000 && Available(orb.Ingredient)>=orb.Amount;

    internal bool Mint(ForgeOrb orb)
    {
        if (!CanMint(orb)) return false;
        Spend(orb.Ingredient,orb.Amount);
        ForgeStash!._stock[orb.Tier]++;
        return true;
    }

    private void Spend(int slot,int amount)
    {
        int pack=Math.Min(amount,Carried(slot));
        if (slot==2) Iron-=pack;
        else Debit(slot,pack);
        if (amount>pack) ForgeStash!.Debit(slot,amount-pack);
    }

    private void PayForge(Item? item,PatternRecipe? recipe=null,int target=0)
    {
        foreach (var (slot,amount) in ForgeCosts(item,recipe,target))
            Spend(slot,amount);
    }

    internal string Reagent(Item? item,Method? method=null,int target=0)
    {
        var (tier,count)=Cost(item,method,target);
        return count==0 ? "" : $"   {Materials[tier]}  {Available(tier+2)}/{count}";
    }
    internal bool Funded(Item item) => ForgeAvailable &&
        ForgeCosts(item,null,0).All(c=>Available(c.Slot)>=c.Amount);

    public int Dust { get; private set; }
    // Direct use chooses among legal targets. The bench exposes the same choices manually.
    internal string? ApplyOrb(ForgeOrb orb,Loadout bag,int index,Item item)
    {
        if (!Smithing.Orbs.Contains(orb) || !ForgeAvailable || ForgeStash==null ||
            (bag!=this && bag!=ForgeStash)) return "Use orbs on pack or stash gear in Haven.";
        var recipe=Smithing.Recipes.Single(r=>r.Action==orb.Action);
        int targets=orb.Action is Method.Roll or Method.Replace ? Math.Max(1,item.Rolls.Count) : 1;
        int groups=orb.Action is Method.Add or Method.Replace ? 2 : 1;
        var options=new List<(int Target,int Group)>();
        string? issue=null;
        for (int i=0;i<targets;i++)
            for (int group=0;group<groups;group++)
            {
                issue=CheckCraft(bag,index,item,recipe,i,group);
                if (issue==null) options.Add((i,group));
            }
        if (options.Count==0) return issue;
        var pick=options[Random.Shared.Next(options.Count)];
        return CompleteCraft(bag,index,item,recipe,pick.Target,pick.Group) ? null : "Unable to roll this item.";
    }

    public string? CraftIssue(int index,Item? item,PatternRecipe recipe,int target,int choice) =>
        CheckCraft(this,index,item,recipe,target,choice);

    private string? CheckCraft(Loadout bag,int index,Item? item,PatternRecipe recipe,int target,int choice)
    {
        if (!ForgeAvailable || !Smithing.Recipes.Contains(recipe)) return "Forge unavailable.";
        if (Level<recipe.Level) return $"Unlocks at character level {recipe.Level}.";
        if (recipe.Action==Method.Create)
        {
            if (Free<0) return "Pack full.";
        }
        else
        {
            if (item==null || bag.At(index)!=item || item.Owner!=bag || item.Starter || item.Locked || item.Salvaged)
                return "Select unlocked gear.";
            var issue=Smithing.Prepare(item,recipe.Action,target,choice,null,out _);
            if (issue!=null) return issue;
        }
        if (recipe.Catalyst>0 && Available(recipe.Catalyst+2)<1)
            return $"Salvage boss gear from {Province.All[recipe.Catalyst-6].Name} for {Materials[recipe.Catalyst]}.";
        foreach (var (slot,amount) in ForgeCosts(item,recipe,target))
            if (Available(slot)<amount)
                return $"Insufficient {ForgeCurrency(slot)} in pack and stash ({Available(slot)}/{amount}).";
        return null;
    }

    public bool Craft(int index,Item? item,PatternRecipe recipe,int target,int choice)
    {
        return CraftIssue(index,item,recipe,target,choice)==null && CompleteCraft(this,index,item,recipe,target,choice);
    }

    private bool CompleteCraft(Loadout bag,int index,Item? item,PatternRecipe recipe,int target,int choice)
    {
        if (recipe.Action==Method.Create)
        {
            var created=new ItemGenerator(Random.Shared.Next()).Generate(Level,quality:Quality.Uncommon);
            if (created==null || !Add(created)) return false;
        }
        else
        {
            if (Smithing.Prepare(item!,recipe.Action,target,choice,Random.Shared,out var result)!=null) return false;
            var updated=result.Restore(new());
            updated.Owner=bag;
            bag._bag[index]=updated;
            item!.Salvaged=true;
            item.Owner=null;
        }
        PayForge(item,recipe,target);
        Character?.Records.Add("Crafts");
        return true;
    }
}
