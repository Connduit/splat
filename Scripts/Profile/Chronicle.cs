using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public sealed class Ledger
{
    public Dictionary<string,long> Values { get; init; }=new();
    public double Seconds { get; set; }
    public string Activity { get; set; }="Haven";
    internal long Read(string key)=>Values.GetValueOrDefault(key);
    internal void Add(string key,long amount=1)=>Values[key]=Read(key)+amount;
    internal void Best(string key,long score)=>Values[key]=Math.Max(Read(key),score);
    internal void Merge(Ledger other)
    {
        Seconds+=other.Seconds;
        foreach (var (key,value) in other.Values)
            if (key.StartsWith("Best ",StringComparison.Ordinal)) Best(key,value);
            else Add(key,value);
    }
    internal void Validate()
    {
        if (Values==null || Values.Any(p=>p.Value<0 || p.Key.Length>100) || !double.IsFinite(Seconds) ||
            Seconds<0 || Activity==null || Activity.Length>100) throw new InvalidDataException("Invalid records");
    }
}

public sealed partial class Hero
{
    public bool Tonic { get; set; }
    public Ledger Records { get; init; }=new();
}

public sealed class Chronicle
{
    public Ledger Retired { get; init; }=new();
    public HashSet<string> Titles { get; init; }=new();
    public HashSet<string> Library { get; init; }=new();
    public Dictionary<string,int> Defeats { get; init; }=new();
    public Dictionary<string,int> Tiers { get; init; }=new();
    internal void Validate()
    {
        if (Retired==null || Titles==null || Library==null || Defeats==null || Tiers==null ||
            Defeats.Values.Any(v=>v<0) || Tiers.Values.Any(v=>v<0))
            throw new InvalidDataException("Invalid chronicle");
        Retired.Validate();
    }
}

internal sealed record Feat(string Id,string Group,string Title,string Goal,Func<Profile,Ledger,bool> Met)
{
    internal static readonly Feat[] All=[
        new("veteran","Progression","Veteran","Reach level 20",(p,l)=>p.Characters.Any(h=>h.Level>=20)),
        new("path","Specializations","Sworn","Choose a primary specialization",(p,l)=>p.Characters.Any(h=>h.Path!=null)),
        new("host","Combat","Host Breaker","Defeat 100 enemies",(p,l)=>l.Read("Kills")>=100),
        new("return","Dungeons","Homebound","Extract with at least one boss defeated across your career",(p,l)=>l.Read("Extractions")>0 && l.Read("Bosses")>0),
        new("ruler","Bosses","Kingslayer","Defeat a guardian",(p,l)=>l.Read("Bosses")>0),
        new("forge","Crafting","Artificer","Complete 10 forge recipes",(p,l)=>l.Read("Crafts")>=10),
        new("unique","Equipment","Curator","Discover a unique item",(p,l)=>p.Discoveries.ContainsKey("base/oath") ||
            Inscription.All.Any(m=>m.Kind=="Unique" && p.Discoveries.ContainsKey("mark/"+m.Id))),
        new("lore","Exploration","Story Keeper","Resolve a side event and return safely",(p,l)=>p.World.Fragments.Any(f=>f.Contains('/'))),
        new("depth","Endgame","Deepwalker","Clear five floors in one descent",(p,l)=>l.Read("Best depth")>=5),
        new("archive","Collections","Naturalist","Defeat ten different foes",(p,l)=>p.History.Defeats.Values.Count(v=>v>0)>=10)
    ];
}

public sealed partial class Profile
{
    public Chronicle History { get; private init; }=new();
    internal Loadout GearOf(Hero h)=>_packs[h.Id];
    internal Ledger Totals()
    {
        var sum=new Ledger();
        sum.Merge(History.Retired);
        foreach (var hero in Characters) sum.Merge(hero.Records);
        return sum;
    }
    internal IEnumerable<Item> OwnedItems()=>_packs.Values.SelectMany(p=>p.Items()).Concat(Stash.Items()).Concat(Overflow);

    internal void Recognize()
    {
        if (Running) return;
        foreach (var h in Characters)
        {
            foreach (var id in h.Unlocked) History.Library.Add("skill/"+id);
            foreach (var support in h.Supports.Values.SelectMany(v=>v)) History.Library.Add("support/"+support);
        }
        var totals=Totals();
        foreach (var feat in Feat.All)
            if (feat.Met(this,totals)) History.Titles.Add(feat.Id);
    }

    private void Settle(RewardResult result,SurvivalRun? run,bool hard,int kills)
    {
        if (run?.Assisted==true) return;
        var log=Hero.Records;
        log.Add("Kills",run?.Kills ?? Math.Max(0,kills));
        log.Best("Best kills",run?.Kills ?? Math.Max(0,kills));
        log.Add("Gold",result.Gold);
        log.Add("Iron",result.Iron);
        log.Add("Items",result.Extracted.Count+result.Protected.Count);
        log.Add(result.Reason switch { ExitReason.Completed=>"Completions",ExitReason.Extracted=>"Extractions",
            ExitReason.Death=>"Deaths",_=>"Abandoned" });
        log.Activity=$"{run?.Definition.Region.Name} · {result.Reason}";
        if (run==null) return;
        Hero.GuardianKills.UnionWith(run.GuardiansSlain);
        log.Merge(run.Tally);
        int tier=run.CurrentPlan?.Tier ?? (hard ? 2 : 1);
        if (result.Reason==ExitReason.Completed) log.Best("Best tier",tier);
        log.Best("Best depth",run.FloorsCleared);
        log.Best("Best duration",(long)(run.PreviousTime+run.Director.Elapsed));
        foreach (var (id,n) in run.Encounters)
        {
            History.Defeats[id]=History.Defeats.GetValueOrDefault(id)+n;
            if (n>0) History.Tiers[id]=Math.Max(tier,History.Tiers.GetValueOrDefault(id));
        }
    }
}
