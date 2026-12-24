using Godot;
using System.Linq;

public partial class Crypt : Node2D
{
    public Difficulty Difficulty { get; set; }
    private const int Radius = 10;
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    private (StringName Name, Vector2 Position, MonsterRank Rank)[] _spawns = [];
    public int AreaIndex { get; private set; }
    public bool InPrologue => AreaIndex == 0;
    public CampaignArea Area => CampaignArea.Route[AreaIndex];
    public CampaignArea? NextArea => CampaignArea.Route.ElementAtOrDefault(AreaIndex + 1);
    public string Location => InPrologue ? $"Prologue   ·   {Area.Name}   ·   Wave {Wave}"
        : $"Act {(AreaIndex + 2) / 3}   ·   {(AreaIndex - 1) % 3 + 1}/3   ·   {Area.Name}";
    public bool Complete => NextArea == null && Remaining == 0;
    public int Wave { get; private set; } = 1;
    private static readonly int[] FormationOffsets = [0, -50, 50, -100, 100];
    public int NextWaveSize => Mathf.Min(3 + 2 * Wave, _spawns.Length * FormationOffsets.Length);
    public int Remaining => GetChildren().OfType<Hollow>().Count();

    public const int WaveDelay = 5;
    public bool AutoWaves { get; private set; }
    public double WaveCountdown { get; private set; } = WaveDelay;
    private double _checkDelay;

    public void SetAutoWaves(bool enabled)
    {
        AutoWaves = InPrologue && enabled;
        WaveCountdown = WaveDelay;
        _checkDelay = 0;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!AutoWaves) return;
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

    public bool StartNextWave()
    {
        if (!InPrologue || Remaining != 0 || _spawns.Length == 0) return false;
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        int count = NextWaveSize;
        WaveCountdown = WaveDelay;
        Wave++;
        // Fill each patrol once before widening the formations.
        for (int i = 0; i < count; i++)
        {
            var spawn = _spawns[i % _spawns.Length];
            int row = i / _spawns.Length;
            var mob = scene.Instantiate<Hollow>();
            mob.Name = row == 0 ? spawn.Name : $"{spawn.Name}_{row}";
            mob.Position = spawn.Position + Vector2.Right * FormationOffsets[row];
            mob.Rank = row == 0 ? spawn.Rank : MonsterRank.Common;
            AddChild(mob);
        }
        return true;
    }

    public override void _Ready()
    {
        // Reuse the authored encounter before patrols move away from their posts.
        _spawns =
        [
            .. GetChildren().OfType<Hollow>().Select(m => (m.Name, m.Position, m.Rank)),
            ("SouthWest", new(-155, 365), MonsterRank.Elite),
            ("SouthEast", new(155, 365), MonsterRank.Elite)
        ];

        BuildMap();
    }

    public bool Advance()
    {
        if (Remaining != 0 || NextArea == null) return false;
        foreach (var child in GetChildren())
        {
            if (child is not (Masonry or LootDrop) && child.Name != "Floor") continue;
            RemoveChild(child);
            child.QueueFree();
        }
        SetAutoWaves(false);
        AreaIndex++;
        GetNode<Player>("Player").EnterArea();
        GetNodeOrNull<Resident>("Caller")?.BecomeGuide();
        BuildMap();
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        for (int i = 0; i < Area.Patrols.Length; i++)
        {
            var rank = i % 3 == 1 ? MonsterRank.Elite : MonsterRank.Common;
            foreach (var point in Mirror(Area.Patrols[i]))
                AddChild(CreateEnemy(point, rank));
        }
        if (Area.Guardian != null)
        {
            var boss = CreateEnemy(new(0,-352), MonsterRank.Rare);
            boss.Guardian = Area.Guardian;
            boss.Special = AreaIndex switch
            {
                3 => GuardianAttack.Bell,
                6 => GuardianAttack.Surge,
                9 => GuardianAttack.Pyre,
                _ => throw new System.InvalidOperationException("Missing guardian attack")
            };
            boss.MaxHealth += 30 * AreaIndex;
            boss.Damage += AreaIndex;
            boss.Speed += 25;
            AddChild(boss);
        }
        return true;

        Hollow CreateEnemy(Vector2 position, MonsterRank rank)
        {
            var enemy = scene.Instantiate<Hollow>();
            enemy.Position = position;
            enemy.Rank = rank;
            return enemy;
        }
    }

    private static Vector2[] Mirror(Vector2 point) => [point, new(-point.X, point.Y)];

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

        foreach (var point in InPrologue ? Area.Pillars : Area.Pillars.SelectMany(Mirror))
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
        var region = GetNodeOrNull<NavigationRegion2D>("NavigationRegion");
        if (region == null) AddChild(new NavigationRegion2D { Name = "NavigationRegion", NavigationPolygon = mesh });
        else region.NavigationPolygon = mesh;
    }

    private void DrawFloor(Node2D floor)
    {
        var random = new RandomNumberGenerator { Seed = 42 };
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            Vector2 center = Tile(x, y);
            floor.DrawSetTransform(center);
            var stone = new Color(Area.Stone).Lightened(random.RandfRange(0, .055f));
            floor.DrawColoredPolygon([new(-62, 0), new(0, -31), new(62, 0), new(0, 31)], stone);
            floor.DrawLine(new(-61, 0), new(0, -30), new Color("555461"));
            if ((x + y) % 4 == 0 && (x - y) % 4 == 0)
                floor.DrawPolyline([new(-18, 0), new(0, -9), new(18, 0), new(0, 9), new(-18, 0)],
                    new Color("827054"), 2, true);
        }
    }
}
