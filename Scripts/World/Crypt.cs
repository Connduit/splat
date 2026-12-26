using Godot;
using System.Linq;

public partial class Crypt : Node2D
{
    public LootFilter Filter { get; set; } = new();
    public Difficulty Difficulty { get; set; }
    private const int Radius = 10;
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    private (StringName Name, Vector2 Position, MonsterRank Rank)[] _spawns = [];
    public const int EndlessThreshold = 15;
    public bool Endless => Wave > EndlessThreshold || Wave == EndlessThreshold && BossCleared;
    public string Location => Endless ? $"Endless   ·   Wave {Wave}" : $"Sunless Crypt   ·   Wave {Wave} / {EndlessThreshold}";
    public bool BossCleared => GuardianName(Wave) != null && Remaining == 0 && _player.Health.Current > 0;
    public bool Finished => _player.Health.Current == 0;

    private void UpdateWaveProgress()
    {
        int cleared = Remaining == 0 && !Finished ? Wave : Wave - 1;
        _player.Build.UpdateWaveProgress(cleared);
    }
    private Player _player = null!;
    public static string? GuardianName(int wave) => (wave % EndlessThreshold) switch
    {
        5 => "Orra the Sexton",
        10 => "Neris of the Deep",
        0 when wave > 0 => "The Ash King",
        _ => null
    };
    public int Wave { get; private set; } = 1;
    private static readonly int[] FormationOffsets = [0, -50, 50, -100, 100];
    private const double ReinforcementDelay = 3.5;
    private int CurrentArrivals => Reinforcements(Wave) + _player.Build.ActiveAtlas.Arrivals();
    public int NextPack => Mathf.Min(Incoming, (CurrentArrivals + 1) / 2);
    private static int Reinforcements(int wave) => 2 + wave / 2;
    private int OpeningSize(int wave) => Mathf.Min(1 + 2 * wave, _spawns.Length * FormationOffsets.Length);
    public int NextWaveSize => OpeningSize(Wave + 1) + Reinforcements(Wave + 1) + _player.Build.PlannedAtlas.Arrivals();
    public int Incoming { get; private set; } = Reinforcements(1);
    public double ArrivalTime { get; private set; } = ReinforcementDelay;
    public int Remaining => Incoming + GetChildren().OfType<Hollow>().Count();

    public const int WaveDelay = 5;
    public bool AutoWaves { get; private set; } = true;
    public double WaveCountdown { get; private set; } = WaveDelay;
    private double _checkDelay;

    public void SetAutoWaves(bool enabled)
    {
        AutoWaves = enabled;
        WaveCountdown = WaveDelay;
        _checkDelay = 0;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Incoming > 0)
        {
            ArrivalTime -= delta;
            while (Incoming > 0 && ArrivalTime <= 1e-9)
            {
                SendReinforcements();
                ArrivalTime += ReinforcementDelay;
            }
            return;
        }
        if (_player.Build.AtlasEarned < Mathf.Min(Wave, AtlasTree.Limit) ||
            _player.Build.ClearedMilestones < Wave / ClassPassives.PointInterval) UpdateWaveProgress();
        if (!AutoWaves || GuardianName(Wave) != null) return;
        if (WaveCountdown == WaveDelay)
        {
            _checkDelay -= delta;
            if (_checkDelay > 0) return;
            _checkDelay = .2;
            if (Remaining != 0) return;
        }
        WaveCountdown -= delta;
        if (WaveCountdown <= 0) StartNextWave();
    }

    private void SendReinforcements()
    {
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        var active = GetChildren().OfType<Hollow>().ToArray();
        // Alternate sides and skip entrances occupied by the player or a moving pack.
        int count = NextPack;
        int[] lanes = [-175, 35, 175, -35, 105, -105];
        foreach (int distance in new[] { 560, 630, 700, 770 })
        for (int i = 0; i < lanes.Length * 2 && count > 0; i++)
        {
            int side = (i + Wave) % 2 == 0 ? 1 : -1;
            var point = new Vector2(side * distance, lanes[i / 2]);
            if (point.DistanceTo(_player.Position) < 180 ||
                active.Any(mob => mob.Position.DistanceTo(point) < 32)) continue;
            var enemy = scene.Instantiate<Hollow>();
            enemy.Position = point;
            enemy.Rank = _player.Build.ActiveAtlas.ArrivalRank(CurrentArrivals - Incoming);
            enemy.Special = HollowPacks.Specialist(Wave, OpeningSize(Wave) + CurrentArrivals - Incoming);
            AddChild(enemy);
            enemy.Hunt();
            Incoming--;
            count--;
        }
    }

    public bool StartNextWave()
    {
        if (_player.Health.Current == 0 || Remaining != 0 || _spawns.Length == 0) return false;
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        int count = OpeningSize(Wave + 1);
        _player.Build.BeginWave();
        Incoming = Reinforcements(Wave + 1) + _player.Build.ActiveAtlas.Arrivals();
        ArrivalTime = ReinforcementDelay;
        WaveCountdown = WaveDelay;
        Wave++;
        UpdateWaveProgress();
        int relocated = 0;
        // Fill each patrol once before widening the formations.
        for (int i = 0; i < count; i++)
        {
            var spawn = _spawns[i % _spawns.Length];
            int row = i / _spawns.Length;
            var mob = scene.Instantiate<Hollow>();
            mob.Name = row == 0 ? spawn.Name : $"{spawn.Name}_{row}";
            mob.Position = spawn.Position + Vector2.Right * FormationOffsets[row];
            mob.Rank = row == 0 ? spawn.Rank : MonsterRank.Common;
            if (row == 0 && spawn.Name == "North" && GuardianName(Wave) is string guardian)
            {
                mob.Guardian = guardian;
                mob.Special = (Wave % EndlessThreshold) switch
                {
                    5 => EnemyAbility.Bell,
                    10 => EnemyAbility.Surge,
                    _ => EnemyAbility.Pyre
                };
                mob.MaxHealth += 18 * Wave;
                mob.Damage += Wave / 2;
                mob.Speed += 25;
            }
            else mob.Special = HollowPacks.Specialist(Wave, i);
            // Keep a clear retreat around the player even when camping a spawn.
            if (mob.Position.DistanceTo(_player.Position) < 180)
                mob.Position = new Vector2(_player.Position.X > 0 ? -640 : 640, -144 + 32 * relocated++);
            AddChild(mob);
            mob.Hunt();
        }
        return true;
    }

    public override void _Ready()
    {
        _player = GetNode<Player>("Player");
        // Reuse the authored encounter before patrols move away from their posts.
        _spawns =
        [
            .. GetChildren().OfType<Hollow>().Select(m => (m.Name, m.Position, m.Rank)),
            ("SouthWest", new(-155, 365), MonsterRank.Elite),
            ("SouthEast", new(155, 365), MonsterRank.Elite)
        ];

        BuildMap();
    }

    internal void RestoreWave(RunSave run)
    {
        Wave = run.Wave;
        AutoWaves = run.Auto;
        WaveCountdown = run.Countdown;
        Incoming = run.Incoming;
        ArrivalTime = run.Arrival;
        foreach (var mob in GetChildren().OfType<Hollow>())
        {
            RemoveChild(mob);
            mob.QueueFree();
        }
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        foreach (var state in run.Enemies)
        {
            var mob = scene.Instantiate<Hollow>();
            mob.Name = state.Name;
            mob.Position = state.Position;
            mob.Rank = state.Rank;
            mob.Guardian = state.Guardian;
            mob.Special = state.Special;
            AddChild(mob);
            mob.Restore(state);
        }
        UpdateWaveProgress();
        foreach (var drop in run.Drops)
            AddChild(new LootDrop { Position = drop.Position, DroppedOrb = drop.Orb,
                Contents = new Loot(drop.Gold, drop.Item?.Restore()) });
    }

    public void StartHunt()
    {
        foreach (var enemy in GetChildren().OfType<Hollow>()) enemy.Hunt();
    }

    private void BuildMap()
    {
        // Y-sort actors and masonry only. Ground must stay below negative-Y positions too.
        var floor = new Node2D { Name = "Floor", ZIndex = -1 };
        floor.Draw += () => DrawFloor(floor);
        AddChild(floor);

        var obstacles = new NavigationMeshSourceGeometryData2D();
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            if (Mathf.Abs(x) == Radius || Mathf.Abs(y) == Radius)
                AddBlock(Tile(x, y), false);
        }

        foreach (var point in new Vector2[] { new(0,0), new(-256,-128), new(256,-128),
                     new(256,192), new(-256,192), new(0,320), new(0,-320) })
            AddBlock(point, true);

        void AddBlock(Vector2 position, bool pillar)
        {
            var block = new Masonry { Position = position, IsPillar = pillar };
            AddChild(block);
            var footprint = block.Footprint;
            obstacles.AddObstructionOutline(System.Array.ConvertAll(footprint, point => point + position));
        }

        // Bake once from the same footprints used for physics, with clearance for the feet.
        var feet = GetNode<CollisionShape2D>("Player/Feet");
        var mesh = new NavigationPolygon { AgentRadius = ((CircleShape2D)feet.Shape).Radius + 2 };
        mesh.AddOutline([Tile(-Radius,-Radius), Tile(Radius,-Radius),
            Tile(Radius,Radius), Tile(-Radius,Radius)]);
        NavigationServer2D.BakeFromSourceGeometryData(mesh, obstacles);
        AddChild(new NavigationRegion2D { NavigationPolygon = mesh });
    }

    private void DrawFloor(Node2D floor)
    {
        var random = new RandomNumberGenerator { Seed = 42 };
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            Vector2 center = Tile(x, y);
            floor.DrawSetTransform(center);
            var stone = new Color("30303d").Lightened(random.RandfRange(0, .055f));
            floor.DrawColoredPolygon([new(-62, 0), new(0, -31), new(62, 0), new(0, 31)], stone);
            floor.DrawLine(new(-61, 0), new(0, -30), new Color("555461"));
            if ((x + y) % 4 == 0 && (x - y) % 4 == 0)
                floor.DrawPolyline([new(-18, 0), new(0, -9), new(18, 0), new(0, 9), new(-18, 0)],
                    new Color("827054"), 2, true);
        }
    }
}
