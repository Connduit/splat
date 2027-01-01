using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Godot;

public enum TreeKind { Shared, Class, Path, Skill }
public enum NodeKind { Minor, Major, Notable, Keystone }

public sealed record Talent(string Id, string Tree, TreeKind Kind, string Branch, string Name,
    NodeKind Shape, int Icon, Vector2 Position, int MaxRank, int Cost, int Level, int Investment,
    string[] Routes, string? Exclusion, Bonus[] Stats, Perk[] Effects, bool Secondary)
{
    public string Describe(int rank) => rank == 0 ? "None" : string.Join(", ",
        Stats.Select(b => (b with { Value = b.Value * rank }).ToString())
            .Concat(Effects.Select(e => e.Describe(rank))));
}

public static partial class TalentGraph
{
    public static readonly IReadOnlyDictionary<string,Talent> Nodes = Build();
    internal static readonly IReadOnlyDictionary<string,Talent> SkillRoots = Nodes.Values
        .Where(n=>n.Kind==TreeKind.Skill).GroupBy(n=>n.Tree).ToDictionary(g=>g.Key,g=>g.First());

    // Each mutually exclusive set contributes one reachable node to the budget.
    internal static readonly IReadOnlyDictionary<string,int> MasteryCaps = Nodes.Values
        .Where(n=>n.Kind==TreeKind.Skill).GroupBy(n=>n.Tree)
        .ToDictionary(g=>g.Key,g=>g.Select(n=>n.Exclusion ?? n.Id).Distinct().Count());

    public static void Validate(IEnumerable<Talent> definitions)
    {
        var all = definitions.ToDictionary(n => n.Id);
        foreach (var n in all.Values)
        {
            if (n.Cost < 1 || n.MaxRank < 1 || n.Level > Hero.Rules.Cap || n.Level < 1 ||
                n.Stats.Length + n.Effects.Length == 0 || n.Investment < 0 ||
                n.Routes.Any(id => !all.TryGetValue(id,out var p) || p.Tree != n.Tree || p.Position.Y >= n.Position.Y))
                throw new ArgumentException("Invalid talent "+n.Id);
            // Reproduce a legal purchase order for every destination, excluding its rivals.
            var reachable = new HashSet<string>();
            int spent = 0;
            foreach (var p in all.Values.Where(p => p.Tree == n.Tree && p.Branch == n.Branch)
                .OrderBy(p => p.Position.Y))
            {
                if (p != n && n.Exclusion != null && n.Exclusion == p.Exclusion) continue;
                if (spent < p.Investment || p.Routes.Length > 0 && !p.Routes.Any(reachable.Contains)) continue;
                reachable.Add(p.Id);
                spent += p.Cost * p.MaxRank;
            }
            if (!reachable.Contains(n.Id)) throw new ArgumentException("Unreachable talent "+n.Id);
        }
    }
}

public sealed partial class Hero
{
    public const int SecondaryLimit = 4, PaidLevel = 30, PathInterval = 4;
    [JsonInclude] public Dictionary<string,int> Ranks { get; private set; } = new();
    public Dictionary<string,int> ExtraMastery { get; init; } = new();
    public string[] PreviousPaths { get; set; } = [];
    public int PathCredit { get; set; }
    [JsonIgnore] public int Points => Math.Max(PathCredit,Level < Class.PrimaryLevel ? 0 :
        1 + (Level-Class.PrimaryLevel)/PathInterval) + ExtraPoints - Spent(TreeKind.Path);
    public HashSet<string> GuardianKills { get; init; } = new();
    [JsonInclude] public int LegacyClassFloor { get; private set; }
    [JsonIgnore] public int ClassPoints => Math.Max(Level/3,LegacyClassFloor) + GuardianKills.Count - Spent(TreeKind.Class);

    internal void SplitTalentPools()
    {
        if (Ranks.Keys.Any(id=>!TalentGraph.Nodes.ContainsKey(id))) throw new System.IO.InvalidDataException("Unknown talent");
        int spent=Spent(TreeKind.Class);
        PassivePoints+=spent;
        // Preserve pre-split builds without stacking a second level allowance on top.
        if (spent>Level/3) LegacyClassFloor=spent;
    }

    [JsonIgnore] public int Price => Level < PaidLevel ? 0 : 2;
    public int PowerTotal(Power type) => Active.Where(n=>n.Kind!=TreeKind.Skill)
        .Sum(n=>n.Effects.Where(e=>e.Type==type).Sum(e=>e.Amount)*Rank(n.Id));
    public int Rank(string id) => Ranks.GetValueOrDefault(id);
    [JsonIgnore] public IEnumerable<Talent> Active => Ranks.Keys.Select(id => TalentGraph.Nodes[id]);
    public int Spent(TreeKind kind, string? tree = null) => Active.Where(n => n.Kind == kind &&
        (tree == null || n.Tree == tree)).Sum(n => n.Cost * Rank(n.Id));
    private int AvailableMastery(string id)
    {
        int spent=Spent(TreeKind.Skill,id);
        if (!Unlocked.Contains(id)) return -spent;
        int earned=SkillLevel(id)-1+ExtraMastery.GetValueOrDefault(id);
        // Existing allocations above the cap remain valid until refunded.
        return Math.Min(earned-spent,Math.Max(0,TalentGraph.MasteryCaps[id]-spent));
    }

    public int Available(Talent n) => n.Kind switch
    {
        TreeKind.Path => Points,
        TreeKind.Skill => AvailableMastery(n.Tree),
        TreeKind.Class => ClassPoints,
        _ => PassivePoints
    };

    private string? Blocked(Talent n, Dictionary<string,int> ranks)
    {
        if (Level < n.Level) return $"Requires level {n.Level}";
        if (n.Kind == TreeKind.Class && n.Tree != Class.Id) return "Different class";
        if (n.Kind == TreeKind.Skill && !Unlocked.Contains(n.Tree)) return "Unlock this skill first";
        if (n.Kind == TreeKind.Path && n.Tree != PathId && (n.Tree != SecondaryId || !n.Secondary))
            return n.Tree == SecondaryId ? "Primary only" : "Choose this path first";
        if (n.Routes.Length > 0 && !n.Routes.Any(ranks.ContainsKey)) return "Connect a prerequisite";
        int invested = 0;
        foreach (var (id,rank) in ranks)
        {
            if (id == n.Id) continue;
            var p = TalentGraph.Nodes[id];
            if (n.Exclusion != null && n.Exclusion == p.Exclusion) return "Conflicts with "+p.Name;
            if (p.Tree == n.Tree && p.Branch == n.Branch && p.Position.Y < n.Position.Y)
                invested += rank*p.Cost;
        }
        return invested < n.Investment ? $"Spend {n.Investment} earlier in branch" : null;
    }

    public string? Lock(Talent n)
    {
        if (Rank(n.Id) >= n.MaxRank) return "Fully allocated";
        if (Blocked(n,Ranks) is { } reason) return reason;
        if (n.Tree == SecondaryId && Spent(TreeKind.Path,n.Tree)+n.Cost > SecondaryLimit) return "Secondary limit";
        return Available(n) < n.Cost ? "Insufficient points" : null;
    }

    public bool Train(string id)
    {
        if (!TalentGraph.Nodes.TryGetValue(id,out var n) || Lock(n) != null) return false;
        if (n.Kind == TreeKind.Shared) PassivePoints -= n.Cost;
        Ranks[id] = Rank(id)+1;
        if (id == Class.Id+".training")
            Unlocked.Add(Class.Id switch
            {
                "warrior" => "cry", "mage" => "lance", "rogue" => "smoke",
                "ranger" => "volley", "necromancer" => "siphon", _ => "consecration"
            });
        return true;
    }

    // Validate the complete proposed state before charging or touching the live character.
    public bool RefundTalents(Loadout pack, string[] ids, bool oneRank = false, bool preview = false,
        bool clearPaths = false)
    {
        if (pack.Character != this || pack.InDungeon || ids.Length == 0 && !clearPaths) return false;
        var next = new Dictionary<string,int>(Ranks);
        int shared = 0, cost = clearPaths ? 5 : 0;
        foreach (string id in ids.Distinct())
        {
            if (!next.Remove(id,out int rank)) return false;
            var n = TalentGraph.Nodes[id];
            if (oneRank && rank > 1) next[id] = rank-1;
            int points = (oneRank ? 1 : rank)*n.Cost;
            cost += points;
            if (n.Kind == TreeKind.Shared) shared += points;
        }
        if (next.Keys.Select(id => TalentGraph.Nodes[id]).Any(n =>
            clearPaths && n.Kind == TreeKind.Path || Blocked(n,next) != null)) return false;
        if (pack.Gold < cost*Price) return false;
        if (preview) return true;
        pack.Collect(-cost*Price,0);
        Ranks = next;
        PassivePoints += shared;
        if (clearPaths) PathId = SecondaryId = null;
        return true;
    }

    internal bool ValidRanks() => LegacyClassFloor is >=0 and <=100 && GuardianKills!=null &&
        GuardianKills.All(Bestiary.Guardians.Contains) && Ranks.All(x => TalentGraph.Nodes.TryGetValue(x.Key,out var n)
        && x.Value > 0 && x.Value <= n.MaxRank) && ExtraMastery.All(pair =>
            SkillCatalog.All.Any(s => s.Id == pair.Key) && pair.Value is >= 0 and <= 10000) &&
        PathCredit is >= 0 and <= 100 && ExtraPoints is >= 0 and <= 10000 && Points >= 0 &&
        (SecondaryId == null || Spent(TreeKind.Path,SecondaryId) <= SecondaryLimit) &&
        Active.All(n => Available(n) >= 0 && Blocked(n,Ranks) == null);

    internal void MigrateTalents()
    {
        foreach (string id in Learned) Ranks.Add(id,1);
        Learned.Clear();
        if (Talents.Remove(Class.Id+".training")) { Ranks.Add(Class.Id+".training",1); }
        PreviousPaths = new[]{PathId,SecondaryId}.OfType<string>().Concat(Talents).ToArray();
        PathCredit = Math.Max(0,Level-1-(Rank(Class.Id+".training")));
        Talents.Clear();
        if (Level < Class.SecondaryLevel) SecondaryId = null;
        if (Level < Class.PrimaryLevel) PathId = null;
    }
}
