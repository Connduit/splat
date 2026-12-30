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
        if (IsPillar) Art.Glow(this, new(0, -100), GetParent() is Haven ? new("ff9343") : new("ff904b"), 205);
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
            if (Position.Y<0 && ((int)Position.X/64)%3==0)
                Art.ProvinceProp(this,GetParent<Crypt>().Zone,new(0,4),94);
            return;
        }

        Block(42, 0, 12, slate);
        Block(33, 12, 21, new Color("96734e"));
        Block(26, 21, 76, slate);
        Block(34, 76, 84, new Color("96734e"));
        Block(38, 84, 95, slate);
        for (int i = 0; i < 3; i++)
            DrawLine(new(-25, -32 - i * 15), new(0, -19 - i * 15), new Color("232238"), 2);
        Art.ProvinceProp(this,GetParent<Crypt>().Zone,new(-21,-4),64);
        DrawTextureRect(Art.Icon(23), new(-11, -52, 22, 22), false);
        DrawTextureRect(Art.Icon(19), new(-21, -134, 42, 42), false);
    }
}
