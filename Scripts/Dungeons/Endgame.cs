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
        Region == "crypt" ? Pinnacle.Hollow : Region == "depths" ? Pinnacle.Ash : null : null;
    public bool Endless { get; init; }
    public bool Allowed(Hero hero, WorldRecord world, Province region, DungeonType format) =>
        (!Endless || Format == DungeonType.Survival && Tier == Endgame.Last) && Compatible() && Region == region.Id && Format == format && Endgame.Eligible(hero, world, region) &&
        Tier >= 1 && Tier <= hero.Journey.Open(format);
}

public sealed class Journey
{
    public Dictionary<DungeonType, int> Completed { get; init; } = new();
    public HashSet<string> Trials { get; init; } = new();
    public int Depth { get; set; }
    public int Seconds { get; set; }
    public int Sequence { get; set; }
    public Contract? Plan { get; set; }
    public int Open(DungeonType type) => Math.Min(Endgame.Last, Completed.GetValueOrDefault(type) + 1);
    public bool Valid() => Depth >= 0 && Seconds >= 0 && Trials != null && Completed != null && Completed.All(p => Enum.IsDefined(p.Key) && p.Value >= 1 && p.Value <= Endgame.Last) &&
        (Plan == null || Plan.Compatible() && Plan.Risk > 0 && Province.All.Any(r => r.Id == Plan.Region) && Enum.IsDefined(Plan.Format) && Plan.Tier >= 1 && Plan.Tier <= Open(Plan.Format));

    public void Record(SurvivalRun run, ExitReason reason)
    {
        if (run.Definition.Contract is not { } plan || plan.Tier > Open(plan.Format)) return;
        if (plan.Format == DungeonType.Delve) Depth = Math.Max(Depth, run.FloorsCleared);
        if (plan.Format == DungeonType.Survival) Seconds = Math.Max(Seconds, (int)(run.PreviousTime + run.Director.Elapsed));
        if (!Endgame.Cleared(plan.Format, reason, run.FloorsCleared) && !(plan.Endless && reason == ExitReason.Extracted)) return;
        if (plan.Trial != null) Trials.Add(plan.Trial.Id);
        Completed[plan.Format] = Math.Max(Completed.GetValueOrDefault(plan.Format), plan.Tier);
    }
}

public sealed partial class Hero
{
    public Mastery Mastery { get; init; } = new();
    public Journey Journey { get; init; } = new();
}
