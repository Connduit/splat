using Godot;

public partial class Crypt : Node2D
{
    private const int Radius = 10;
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    public override void _Ready()
    {
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            if (Mathf.Abs(x) == Radius || Mathf.Abs(y) == Radius)
                AddChild(new Masonry { Position = Tile(x, y) });
        }

        foreach (var cell in new Vector2I[] { new(0, 0), new(-4, 0), new(0, -4),
                     new(5, 1), new(1, 5), new(5, 5), new(-5, -5) })
            AddChild(new Masonry { Position = Tile(cell.X, cell.Y), IsPillar = true });
    }

    public override void _Draw()
    {
        var random = new RandomNumberGenerator { Seed = 42 };
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            Vector2 center = Tile(x, y);
            DrawSetTransform(center);
            var stone = new Color("30303d").Lightened(random.RandfRange(0, .055f));
            DrawColoredPolygon([new(-62, 0), new(0, -31), new(62, 0), new(0, 31)], stone);
            DrawLine(new(-61, 0), new(0, -30), new Color("555461"));
            if ((x + y) % 4 == 0 && (x - y) % 4 == 0)
                DrawPolyline([new(-18, 0), new(0, -9), new(18, 0), new(0, 9), new(-18, 0)],
                    new Color("827054"), 2, true);
        }
    }
}
