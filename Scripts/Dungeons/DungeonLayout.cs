using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public enum DungeonType { Survival, Exploration, Delve, Hunt, Siege, Expedition }
public enum RoomKind { Entrance, Combat, Treasure, Extraction, Elite, Final }
public enum Goal { ReachGate, ClearCombat, CollectSeal, DefeatElite, ClearFinal }
public sealed record Encounter(int Count, int Runners, EnemyRank Leader, int Reinforcements, bool Reward);
public sealed record RoomTemplate(string Tag, RoomKind Kind, int Weight, Vector2I HalfSize,
    IReadOnlyList<Vector2I> Doors, IReadOnlyList<Vector2I> Obstacles,
    IReadOnlyList<Vector2I> Spawns, Vector2I Loot, int Squad = -1, bool Trapped = false);
public sealed record Generation(int Count, bool Branch, IReadOnlyList<RoomTemplate> Templates);
public sealed record ExitRules(float Seconds, int SecureSlots, bool Early, bool Completion);
public sealed record PressureRules(int Seconds, int Rooms, int Cap);
public sealed record DungeonDefinition(string Id, string Name, DungeonType Type, string Environment,
    Generation? Layout, IReadOnlyDictionary<EnemyRank, EnemyDefinition> Pool,
    IReadOnlyDictionary<RoomKind, Encounter> Encounters, IReadOnlyList<Goal> Goals,
    float Difficulty, LootTable Rewards, ExitRules Exit, PressureRules Pressure)
{
    public Contract? Contract { get; init; }
    public Province Region { get; init; } = Province.Crypt;
    public int LandingInterval { get; init; } = 2;
    public bool ShortSurvival { get; init; }

    private static RoomTemplate Room(string tag, RoomKind kind, int weight, params Vector2I[] pillars) =>
        new(tag, kind, weight, new(6, 4), DungeonLayout.Directions, Array.AsReadOnly(pillars),
            Array.AsReadOnly<Vector2I>([new(-4,-2), new(4,2), new(-4,2), new(4,-2)]), new(0, 1));

    private static readonly Generation Rooms = new(8, true, Array.AsReadOnly<RoomTemplate>([
        Room("Landing", RoomKind.Entrance, 1),
        Room("Gallery", RoomKind.Combat, 3, new(-2,-1), new(2,1)),
        Room("Cloister", RoomKind.Combat, 2, new(-3,2), new(3,-2), new(-3,-2), new(3,2)),
        Room("Reliquary", RoomKind.Treasure, 1, new(-2,0), new(2,0)),
        Room("Waygate", RoomKind.Extraction, 1),
        Room("Watch", RoomKind.Elite, 1, new(0,-2), new(0,2)),
        Room("Sanctum", RoomKind.Final, 1, new(-3,0), new(3,0)),
        Room("Procession",RoomKind.Entrance,1,new(-3,-2),new(3,-2)),
        Room("Shelter",RoomKind.Entrance,1,new(-3,1),new(-3,-1)),
        Room("East stair",RoomKind.Entrance,1,new(3,1),new(3,-1)),
        Room("Buttress",RoomKind.Entrance,1,new(-2,2),new(2,2)),
        Room("Needles",RoomKind.Combat,2,new(0,-2),new(-2,1),new(2,1)),
        Room("Crossfire",RoomKind.Combat,2,new(-3,0),new(3,0),new(0,-2),new(0,2)),
        Room("Split nave",RoomKind.Combat,2,new(-1,-2),new(-1,-1),new(1,1),new(1,2)),
        Room("Bounty",RoomKind.Treasure,1,new(-2,1),new(2,1)),
        Room("Scrip",RoomKind.Treasure,1,new(-1,-1),new(1,-1)),
        Room("Offering",RoomKind.Treasure,1,new(-2,2),new(2,-2)),
        Room("Offering court",RoomKind.Treasure,1,new(-2,-2),new(2,-2),new(0,2)),
        Room("Crossing",RoomKind.Extraction,1,new(-3,2),new(3,2)),
        Room("Ferry",RoomKind.Extraction,1,new(-3,-2),new(3,-2)),
        Room("Last light",RoomKind.Extraction,1,new(-3,0),new(3,0)),
        Room("Refuge",RoomKind.Extraction,1,new(-2,-2),new(2,2)),
        Room("Bastion",RoomKind.Elite,1,new(-2,-1),new(-2,1),new(2,0)),
        Room("Outpost",RoomKind.Elite,1,new(-3,-2),new(3,2),new(0,-2)),
        Room("Flank",RoomKind.Elite,1,new(2,-2),new(-2,2),new(-2,0)),
        Room("Barracks",RoomKind.Elite,1,new(-2,-2),new(2,-2),new(0,2)),
        Room("High court",RoomKind.Final,1,new(-3,-2),new(3,2)),
        Room("Tribunal",RoomKind.Final,1,new(-3,2),new(3,-2)),
        Room("Throne",RoomKind.Final,1,new(-3,-2),new(3,-2),new(0,2)),
        Room("Crown",RoomKind.Final,1,new(-3,-2),new(3,-2),new(-3,2),new(3,2))
    ]));

    public static DungeonDefinition Create(EnemyDefinition common, DungeonType type)
    {
        var pool = new Dictionary<EnemyRank, EnemyDefinition>
        {
            [EnemyRank.Common] = common,
            [EnemyRank.Runner] = new("Scout", 148, 22, 4, Rank: EnemyRank.Runner),
            [EnemyRank.Elite] = new("Warden", 95, 220, 12, 75, .5f, Role: Role.Heavy, Experience: 40, Rank: EnemyRank.Elite),
            [EnemyRank.Guardian] = new("Keeper", 80, 780, 16, 400, Experience: 100, Rank: EnemyRank.Guardian, Boss: BossPlan.Keeper)
        }.AsReadOnly();
        var encounters = new Dictionary<RoomKind, Encounter>
        {
            [RoomKind.Combat] = new(6, 2, EnemyRank.Common, 2, true),
            [RoomKind.Elite] = new(7, 3, EnemyRank.Elite, 4, true),
            [RoomKind.Final] = new(10, 3, EnemyRank.Guardian, 6, true)
        }.AsReadOnly();
        if (type is DungeonType.Survival or DungeonType.Siege or DungeonType.Delve)
            return new(type==DungeonType.Survival ? "crypt" : type.ToString().ToLowerInvariant(), RouteCard.Get(type).Name, type, "Crypt", null, pool, encounters, [], 1,
                new(.025f, .28f, .06f), new(0, 1, false, false), new(0, 0, 0));
        if (type==DungeonType.Hunt)
            return new("hunt","Royal Hunt",type,"Slate",Rooms with { Count=6, Branch=false },pool,
                new Dictionary<RoomKind,Encounter>
                {
                    [RoomKind.Combat]=new(3,1,EnemyRank.Common,0,false),
                    [RoomKind.Elite]=new(2,1,EnemyRank.Elite,0,true),
                    [RoomKind.Final]=new(1,0,EnemyRank.Guardian,0,false)
                }.AsReadOnly(),[Goal.CollectSeal,Goal.DefeatElite,Goal.ClearFinal],1,
                new(.09f,.4f,.1f),new(1,1,false,true),new(90,6,0));
        if (type==DungeonType.Expedition)
            return new("expedition","Black Reliquary",type,"Slate",Rooms with { Count=11 },pool,encounters,
                [Goal.CollectSeal,Goal.DefeatElite,Goal.ClearFinal],1,new(.22f,.6f,.25f,2,2),
                new(3,1,true,true),new(90,4,7));
        return new("vault", "Sunken Vault", type, "Slate", Rooms, pool, encounters,
            Array.AsReadOnly(Enum.GetValues<Goal>()), 1, new(.14f, .55f, .2f),
            new(2, 1, true, true), new(45, 3, 5));
    }
}

public sealed record Room(int Index, Vector2I Cell, RoomTemplate Template, int Parent)
{
    public Vector2I Origin => Cell * new Vector2I(16, 12);
    public Vector2 Center => (Vector2)Origin * DungeonLayout.Tile;
    public Vector2 Cache => Center + (Vector2)Template.Loot * DungeonLayout.Tile;
    public bool Inside(Vector2 point)
    {
        var offset = (DungeonLayout.CellOf(point) - Origin).Abs();
        return offset.X <= Template.HalfSize.X && offset.Y <= Template.HalfSize.Y;
    }
}

public sealed class DungeonLayout
{
    internal bool StrongboxOpened { get; private set; }
    internal event Action? StrongboxChanged;
    internal void OpenStrongbox()
    {
        StrongboxOpened=true;
        StrongboxChanged?.Invoke();
    }
    public const int Tile = 48;
    private static readonly Vector2I[] Steps = [Vector2I.Right, Vector2I.Down, Vector2I.Left, Vector2I.Up];
    public static readonly IReadOnlyList<Vector2I> Directions = Array.AsReadOnly(Steps);
    public static Vector2I CellOf(Vector2 p) => (Vector2I)(p / Tile).Round();
    public readonly List<Room> Rooms = new();
    public readonly HashSet<Vector2I> Floor = new();
    public readonly HashSet<Vector2I> Walls = new();
    private readonly Dictionary<Vector2I, Vector2I> _next = new();
    private readonly Queue<Vector2I> _queue = new();
    private Vector2I? _target;

    public static DungeonLayout Generate(Generation config, int seed)
    {
        var random = new Random(seed);
        for (int attempt = 0; attempt < 10; attempt++)
        {
            var layout = new DungeonLayout();
            if (layout.Build(config, random, false)) return layout;
        }
        var fallback = new DungeonLayout();
        if (!fallback.Build(config, random, true)) throw new ArgumentException("Invalid room templates");
        return fallback;
    }

    private bool Build(Generation config, Random random, bool straight)
    {
        int count = Math.Clamp(config.Count, 6, 24);
        int path = count - (config.Branch && count > 6 ? 1 : 0);
        var occupied = new HashSet<Vector2I>();
        for (int i = 0; i < count; i++)
        {
            var kind = i switch
            {
                0 => RoomKind.Entrance, 1 => RoomKind.Combat, 2 => RoomKind.Extraction,
                3 => RoomKind.Treasure, _ when i == path - 1 => RoomKind.Final,
                _ when i == path - 2 => RoomKind.Elite, _ => RoomKind.Combat
            };
            var options = config.Templates.Where(t => t.Kind == kind && t.Weight > 0).ToArray();
            if (options.Length == 0) return false;
            var fresh = options.Where(o => Rooms.All(r => r.Template.Tag != o.Tag)).ToArray();
            if (fresh.Length > 0) options = fresh;
            int roll = random.Next(options.Sum(t => t.Weight));
            var t = options.First(o => (roll -= o.Weight) < 0);
            if (t.HalfSize.X is < 2 or > 6 || t.HalfSize.Y is < 2 or > 4 || t.Spawns.Count == 0) return false;
            int parent = i == path ? 2 : i - 1;
            var cell = Vector2I.Zero;
            if (parent >= 0)
            {
                var previous = Rooms[parent];
                var choices = Directions.Where(d => !occupied.Contains(previous.Cell + d) &&
                    previous.Template.Doors.Contains(d) && t.Doors.Contains(-d)).ToArray();
                if (choices.Length == 0) return false;
                cell = previous.Cell + choices[straight ? 0 : random.Next(choices.Length)];
            }
            occupied.Add(cell);
            var room = new Room(i, cell, t, parent);
            Rooms.Add(room);
            var half = t.HalfSize;
            for (int x = -half.X; x <= half.X; x++)
            for (int y = -half.Y; y <= half.Y; y++)
                Floor.Add(room.Origin + new Vector2I(x, y));
            if (parent < 0) continue;
            var start = Rooms[parent].Origin;
            var step = (room.Origin - start).Sign();
            for (var p = start; p != room.Origin; p += step)
                for (int j = -1; j <= 1; j++) Floor.Add(p + new Vector2I(step.Y, step.X) * j);
        }
        foreach (var room in Rooms)
            foreach (var block in room.Template.Obstacles)
                if (!Floor.Remove(room.Origin + block)) return false;
        foreach (var cell in Floor)
            foreach (var direction in Directions)
                if (!Floor.Contains(cell + direction)) Walls.Add(cell + direction);
        Route(Vector2.Zero);
        return _next.Count == Floor.Count && Rooms.All(r => _next.ContainsKey(r.Origin) &&
            _next.ContainsKey(r.Origin + r.Template.Loot) && r.Template.Spawns.All(s => _next.ContainsKey(r.Origin + s)));
    }

    // One reverse flood per player cell. Every pursuing actor reads the same next step.
    public void Route(Vector2 player)
    {
        var target = CellOf(player);
        if (target == _target || !Floor.Contains(target)) return;
        _target = target;
        _next.Clear();
        _next[target] = target;
        _queue.Enqueue(target);
        while (_queue.TryDequeue(out var p))
            foreach (var d in Steps)
                if (Floor.Contains(p + d) && _next.TryAdd(p + d, p)) _queue.Enqueue(p + d);
    }

    public Vector2 Aim(Vector2 point, Vector2 player)
    {
        var cell = CellOf(point);
        if (!_next.TryGetValue(cell, out var next) || next == _target) return player;
        return (Vector2)next * Tile;
    }

    public Vector2 Resolve(Vector2 point)
    {
        var cell = CellOf(point);
        if (!Floor.Contains(cell)) return (Vector2)NearestFloor(cell) * Tile;
        var center = (Vector2)cell * Tile;
        foreach (var d in Steps)
            if ((point - center).Dot(d) > 12 && !Floor.Contains(cell + d))
                point -= (Vector2)d * ((point - center).Dot(d) - 12);
        return point;
    }

    private Vector2I NearestFloor(Vector2I cell)
    {
        foreach (var d in Steps)
            if (Floor.Contains(cell + d)) return cell + d;
        return Vector2I.Zero;
    }

    public float Trace(Vector2 from, Vector2 to)
    {
        // Traverse tile boundaries in order, including short projectile segments.
        var cell = CellOf(from);
        var delta = to - from;
        var step = delta.Sign();
        var edge = ((Vector2)cell + step * .5f) * Tile - from;
        float x = delta.X == 0 ? float.PositiveInfinity : edge.X / delta.X;
        float y = delta.Y == 0 ? float.PositiveInfinity : edge.Y / delta.Y;
        while (Math.Min(x, y) < 1)
        {
            float t = Math.Min(x, y);
            if (x <= t) { cell.X += (int)step.X; x += Tile / Math.Abs(delta.X); }
            if (y <= t) { cell.Y += (int)step.Y; y += Tile / Math.Abs(delta.Y); }
            if (!Floor.Contains(cell)) return t;
        }
        return 1;
    }
}
