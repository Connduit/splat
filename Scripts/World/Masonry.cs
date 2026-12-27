using Godot;

public partial class Masonry : StaticBody2D
{
    public const int WallWidth = 64, PillarWidth = 42;
    public bool IsPillar { get; init; }

    private static Vector2[] Diamond(float width, float height) =>
        [new(-width, -height), new(0, -height - width / 2),
         new(width, -height), new(0, -height + width / 2)];

    public Vector2[] Footprint => Diamond(IsPillar ? PillarWidth : WallWidth, 0);

    public override void _Ready()
    {
        AddChild(new CollisionPolygon2D { Polygon = Footprint });
    }

    private void Block(float width, float bottom, float top, Color color)
    {
        var lower = Diamond(width, bottom);
        var upper = Diamond(width, top);
        DrawColoredPolygon([lower[0], lower[3], upper[3], upper[0]], color.Darkened(.4f));
        DrawColoredPolygon([lower[3], lower[2], upper[2], upper[3]], color.Darkened(.64f));
        DrawColoredPolygon(upper, color);
    }

    public override void _Draw()
    {
        var slate = new Color("595465");
        if (!IsPillar)
        {
            Block(64, 0, 42, slate);
            Block(63, 42, 50, slate.Lightened(.12f));
            return;
        }

        Block(42, 0, 12, slate);
        Block(33, 12, 21, new Color("96734e"));
        Block(26, 21, 76, slate);
        Block(34, 76, 84, new Color("96734e"));
        Block(38, 84, 95, slate);
        for (int radius = 64; radius > 0; radius -= 4)
            DrawCircle(new(0, -104), radius, new Color(1, .37f, .08f, .035f));
        DrawColoredPolygon([new(-10, -98), new(-4, -112), new(0, -108), new(5, -126),
            new(11, -100), new(0, -91)], new Color("ff9439"));
        DrawCircle(new(0, -99), 6, new Color("fff2ad"));
    }
}
