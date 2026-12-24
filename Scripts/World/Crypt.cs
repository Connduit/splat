using Godot;
using System.Linq;

public partial class Crypt : Node2D
{
    public Difficulty Difficulty { get; set; }
    private const int Radius = 10;
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    private (StringName Name, Vector2 Position, MonsterRank Rank)[] _spawns = [];
    public int Wave { get; private set; } = 1;
    private static readonly int[] FormationOffsets = [0, -50, 50, -100, 100];
    public int NextWaveSize => Mathf.Min(3 + 2 * Wave, _spawns.Length * FormationOffsets.Length);
    public int Remaining => GetChildren().OfType<Hollow>().Count();

    public bool StartNextWave()
    {
        if (Remaining != 0 || _spawns.Length == 0) return false;
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        int count = NextWaveSize;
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

        foreach (var cell in new Vector2I[] { new(0, 0), new(-4, 0), new(0, -4),
                     new(5, 1), new(1, 5), new(5, 5), new(-5, -5) })
            AddBlock(Tile(cell.X, cell.Y), true);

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

    private static void DrawFloor(Node2D floor)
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
