using System;
using System.Collections.Generic;
using System.Linq;

public sealed record Province(string Id, string Name, int Level, string Faction, string Sovereign, string Captain,
    string Tint, string Hazard, DamageType Element, ItemCategory Focus, string Story)
{
    public static readonly Province Crypt = new("crypt", "Ancient Crypt", 1, "Ossuary", "Hollow King", "Bell Knight",
        "b8d8ef", "Grave pulse", DamageType.Shadow, ItemCategory.Accessory,
        "The first bell sealed Haven. Its keeper still counts the names of those left outside.");
    public static readonly Province Woods = new("woods", "Withering Woods", 6, "Briar Host", "Rootbound Warden", "Thorncaller",
        "85deb0", "Spore bloom", DamageType.Poison, ItemCategory.Offhand,
        "Roots drink the bell's echoes. The foresters bound their hearts to a single tree.");
    public static readonly Province Depths = new("depths", "Ashen Depths", 13, "Kiln Guard", "Ashforged Colossus", "Cinder Giant",
        "ffa172", "Steam vent", DamageType.Fire, ItemCategory.Weapon,
        "Haven's bell was cast here. The furnaces are building a body to carry it home.");
    public static readonly Province Ice = new("ice","Frozen Citadel",22,"Frostbound","Frostbound Regent","Pale Castellan",
        "86e5ff","Rime wall",DamageType.Cold,ItemCategory.Armor,
        "The Regent froze the northern bell in mid-stroke. Its unfinished note holds the garrison awake.");
    public static readonly Province Crown = new("crown","Fallen Kingdom",33,"Fallen Order","Fallen Marshal","Red Standard",
        "efbf81","Siege barrage",DamageType.Physical,ItemCategory.Shield,
        "The Marshal ordered every bell rung at once. His ranks still advance through the ruins of the capital.");
    public static readonly Province Void = new("abyss","Abyss",46,"Abyssal Host","Rift Devourer","Fold Walker",
        "ca96ff","Rift spiral",DamageType.Arcane,ItemCategory.Accessory,
        "The bells opened a wound beneath the throne. From its far shore the Architect answers with Haven's own voice.");
    public int ExperiencePercent(int heroLevel,int bonus=0) =>
        Math.Clamp(100-10*Math.Max(0,heroLevel-Level-bonus-4),10,100);
    internal EnemyDefinition Scale(EnemyDefinition enemy) => enemy with {
        MaxHealth=Math.Max(1,(int)Math.Round(enemy.MaxHealth*(1+.04*(Level-1)))),
        Damage=(int)Math.Round(enemy.Damage*(1+.02*(Level-1)))
    };
    // Keep authored singleton encounters and empty reinforcement waves intact.
    internal int GroupSize(int count) => count<=1 ? count : count+(int)Math.Ceiling(count*.016*(Level-1));
    internal float SpawnDelay(float seconds) => seconds/(1+.012f*(Level-1));
    internal Encounter ScaleEncounter(Encounter wave) => wave with
    {
        Count=GroupSize(wave.Count),
        Reinforcements=GroupSize(wave.Reinforcements)
    };
    internal Phase ScalePhase(Phase phase) => phase with
    {
        Batch=GroupSize(phase.Batch),
        Limit=Math.Min(1000,GroupSize(phase.Limit)),
        Interval=SpawnDelay(phase.Interval),
        EliteInterval=phase.EliteInterval==0 ? 0 : Math.Max(6,(int)Math.Round(SpawnDelay(phase.EliteInterval)))
    };

    public int Index => All.IndexOf(this);
    public string Rival => Rivals[Index];
    public string Lieutenant => Seconds[Index];
    private static readonly string[] Rivals = ["Choir Widow","Mire Stag","Slag Oracle","Winter Maw","Crown Inquisitor","Null Apostle"];
    private static readonly string[] Seconds = ["Grave Cantor","Fen Huntress","Brass Smith","Rime Seer","Gatebreaker","Glass Twin"];
    public static readonly System.Collections.ObjectModel.ReadOnlyCollection<Province> All = Array.AsReadOnly(new[] { Crypt, Woods, Depths, Ice, Crown, Void });

}

public sealed record RouteCard(DungeonType Type, string Name, string Aim, string Exit)
{
    public static readonly RouteCard[] All = [
        new(DungeonType.Survival,"Survival","Endure the waves and slay the ruler.","Automatic victory after time and boss kill."),
        new(DungeonType.Exploration,"Exploration","Find the seal and defeat the captain and ruler.","Clear one battle for X or complete at F."),
        new(DungeonType.Delve,"Endless Delve","Survive 50s per floor. Remaining enemies keep fighting.","Use the descent portal. Extract every second floor."),
        new(DungeonType.Hunt,"Boss Hunt","Break the ward, defeat the captain and hunt the ruler.","No early gate. Complete at F."),
        new(DungeonType.Siege,"Siege","Defend the bell for three minutes and kill the ruler.","Both you and the bell must survive."),
        new(DungeonType.Expedition,"Expedition","Steal the seal. Extra caches raise pressure.","Escape at X with the seal or risk the final fight.")
    ];
    public static RouteCard Get(DungeonType type) => All.Single(r => r.Type == type);
}

public sealed class WorldRecord
{
    public int Renown { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public int BuildLimit=>2+Renown/300;
    public int Depth { get; set; }
    public HashSet<string> Regions { get; init; } = new();
    public void Unlock(int level)
    {
        foreach (var region in Province.All)
            if (Open(region, level)) Regions.Add(region.Id);
    }
    public HashSet<string> Victories { get; init; } = new();
    public HashSet<string> Fragments { get; init; } = new();
    public HashSet<string> Objectives { get; init; } = new();
    public Dictionary<string, int> Bosses { get; init; } = new();
    public Dictionary<string, int> BestKills { get; init; } = new();
    public int Mastered(Province zone) =>
        RouteCard.All.Count(c=>Victories.Contains(zone.Id+"/"+c.Type))+
        Ordeal.Pool.Count(t=>Objectives.Contains(zone.Id+"/ordeal/"+t.Id));

    public bool Open(Province region, int level) => Regions.Contains(region.Id) || level >= region.Level || region == Province.Woods && Victories.Count > 0 ||
        region == Province.Depths && Bosses.ContainsKey("woods");

    public void Record(SurvivalRun run, Exploration? trip, ExitReason reason)
    {
        var region = run.Definition.Region;
        string key = region.Id + "/" + run.Definition.Type;
        BestKills[key] = Math.Max(BestKills.GetValueOrDefault(key), run.Kills);
        Depth = Math.Max(Depth, run.FloorsCleared);
        if (run.RulersSlain > 0) Bosses[region.Id] = Bosses.GetValueOrDefault(region.Id) + run.RulersSlain;
        if (run.Definition.Type == DungeonType.Delve && run.FloorsCleared > 0) Objectives.Add(key + "/Floor");
        if (reason is not (ExitReason.Completed or ExitReason.Extracted)) return;
        Victories.Add(key);
        if (trip is { Conquered:true, Trial:{} trial })
            Objectives.Add(region.Id+"/ordeal/"+trial.Id);
        if (run.Definition.Contract is { Risk:>=Journey.HighRisk })
            Objectives.Add(key+"/high-risk");
        Objectives.Add(key + "/" + reason);
        Fragments.Add(region.Id);
        if (trip?.Resolved == true) Fragments.Add(region.Id + "/" + trip.Event!.Id);
        if (trip != null)
            foreach (var goal in trip.Done) Objectives.Add(key + "/" + goal);
    }
}
