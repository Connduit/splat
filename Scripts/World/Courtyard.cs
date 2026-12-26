using Godot;

public partial class Courtyard : Node2D
{
    private const int Radius = 10;
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    public override void _Ready() => Populate(this);

    internal static void Populate(Node2D world, bool bakeNavigation = false, Vector2[]? pillars = null)
    {
        var obstacles = bakeNavigation ? new NavigationMeshSourceGeometryData2D() : null;
        // Y-sort actors and masonry only. Ground must stay below negative-Y positions too.
        var floor = new Node2D { Name = "Floor", ZIndex = -1 };
        floor.Draw += () => DrawFloor(floor);
        world.AddChild(floor);

        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            if (Mathf.Abs(x) == Radius || Mathf.Abs(y) == Radius)
                AddBlock(Tile(x, y), false);
        }

        foreach (var point in pillars ?? new Vector2[] { new(0,0), new(-256,-128), new(256,-128),
                     new(256,192), new(-256,192), new(0,320), new(0,-320) })
            AddBlock(point, true);

        void AddBlock(Vector2 position, bool pillar)
        {
            var block = new Masonry { Position = position, IsPillar = pillar };
            world.AddChild(block);
            var footprint = block.Footprint;
            obstacles?.AddObstructionOutline(System.Array.ConvertAll(footprint, point => point + position));
        }

        if (obstacles == null) return;
        // Bake once from the same footprints used for physics, with clearance for the feet.
        var feet = world.GetNode<CollisionShape2D>("Player/Feet");
        var mesh = new NavigationPolygon { AgentRadius = ((CircleShape2D)feet.Shape).Radius + 2 };
        mesh.AddOutline([Tile(-Radius,-Radius), Tile(Radius,-Radius),
            Tile(Radius,Radius), Tile(-Radius,Radius)]);
        NavigationServer2D.BakeFromSourceGeometryData(mesh, obstacles);
        world.AddChild(new NavigationRegion2D { NavigationPolygon = mesh });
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
