using System;
using System.Collections.Generic;
using System.Linq;

public sealed record TierBand(string Name, int Last, int Capacity, int Budget);

public static class Endgame
{
    public const int EntryLevel = 50;
    public static readonly TierBand[] Bands = [
        new("Veteran",5,2,5),new("Nightmare",10,3,8),
        new("Infernal",15,4,11),new("Cataclysm",20,5,14)];
    public static int Last => Bands[^1].Last;
    public static TierBand Band(int tier) => Bands.First(b => tier <= b.Last);
    public static bool Eligible(Hero hero, WorldRecord world, Province region) =>
        hero.Level >= EntryLevel && world.Open(region, hero.Level) &&
        world.Victories.Any(k => k.StartsWith(region.Id + "/", StringComparison.Ordinal)) &&
        world.Bosses.GetValueOrDefault(region.Id) > 0;

    public static bool Cleared(DungeonType type, ExitReason reason, int floors) => type switch
    {
        DungeonType.Delve => reason == ExitReason.Extracted && floors >= 2,
        DungeonType.Expedition => reason is ExitReason.Completed or ExitReason.Extracted,
        _ => reason == ExitReason.Completed
    };
}

public sealed partial record Contract(string Region, DungeonType Format, int Tier, int Seed)
{
    [System.Text.Json.Serialization.JsonIgnore] public string Label => $"{Endgame.Band(Tier).Name} T{Tier}";
    [System.Text.Json.Serialization.JsonIgnore]
    public Pinnacle? Trial => Format == DungeonType.Hunt && Tier >= 5 ?
        Pinnacle.For(Region) : null;
    // A seal is debited on entry and exists only on the live run.
    [System.Text.Json.Serialization.JsonIgnore] public string? Exclusive { get; init; }
    public string Ruler(Province zone) => Trial?.Name ?? (Format==DungeonType.Expedition ? zone.Rival : zone.Sovereign);
    public bool SingleCourt => Format is DungeonType.Hunt or DungeonType.Exploration or DungeonType.Expedition;
    public bool Endless { get; init; }
    public bool Allowed(Hero hero, WorldRecord world, Province region, DungeonType format) =>
        (!Endless || Format == DungeonType.Survival && Tier == Endgame.Last) && Compatible() && Region == region.Id && Format == format && Endgame.Eligible(hero, world, region) &&
        Tier >= 1 && Tier <= hero.Journey.Open(format);
}

public sealed class Journey
{
    public Dictionary<DungeonType, int> Completed { get; init; } = new();
    public const int SealCost=4, HighRisk=8;
    public Dictionary<string,int> Seals { get; init; } = new();
    public bool CanFocus(Contract plan,Province zone,string id) =>
        plan.SingleCourt && plan.Region==zone.Id && plan.Target==null &&
        Seals.GetValueOrDefault(plan.Ruler(zone))==SealCost &&
        Inscription.All.Any(i=>i.Id==id && i.Boss==plan.Ruler(zone));

    public HashSet<string> Trials { get; init; } = new();
    public int Depth { get; set; }
    public int Seconds { get; set; }
    public int Sequence { get; set; }
    public Contract? Plan { get; set; }
    public int Open(DungeonType type) => Math.Min(Endgame.Last, Completed.GetValueOrDefault(type) + 1);
    public bool Valid() => Seals!=null && Seals.All(p=>p.Value is >=0 and <=SealCost &&
        Inscription.All.Any(i=>i.Boss==p.Key)) && Depth >= 0 && Seconds >= 0 && Trials != null && Completed != null && Completed.All(p => Enum.IsDefined(p.Key) && p.Value >= 1 && p.Value <= Endgame.Last) &&
        (Plan == null || Plan.Compatible() && Plan.Risk > 0 && Province.All.Any(r => r.Id == Plan.Region) && Enum.IsDefined(Plan.Format) && Plan.Tier >= 1 && Plan.Tier <= Open(Plan.Format));

    public void Record(SurvivalRun run, ExitReason reason, bool ordeal=false)
    {
        if (run.Definition.Contract is not { } plan || plan.Tier > Open(plan.Format)) return;
        if (plan.Format == DungeonType.Delve) Depth = Math.Max(Depth, run.FloorsCleared);
        if (plan.Format == DungeonType.Survival) Seconds = Math.Max(Seconds, (int)(run.PreviousTime + run.Director.Elapsed));
        if (!Endgame.Cleared(plan.Format, reason, run.FloorsCleared) && !(plan.Endless && reason == ExitReason.Extracted)) return;
        if (run.RulersSlain>0)
        {
            string ruler=plan.Ruler(run.Definition.Region);
            int earned=1+(plan.Risk>=HighRisk ? 1 : 0)+(ordeal ? 1 : 0);
            Seals[ruler]=Math.Min(SealCost,Seals.GetValueOrDefault(ruler)+earned);
        }
        if (plan.Trial != null) Trials.Add(plan.Trial.Id);
        Completed[plan.Format] = Math.Max(Completed.GetValueOrDefault(plan.Format), plan.Tier);
    }
}

public sealed partial class Hero
{
    public Mastery Mastery { get; init; } = new();
    public Journey Journey { get; init; } = new();
}
