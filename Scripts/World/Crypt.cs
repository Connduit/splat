using Godot;

public partial class Crypt : Node2D
{
    public Province Region { get; set; } = Province.Crypt;
    public bool Siege { get; set; }
    private const int Radius = 10;
    public CryptBounds Bounds { get; } = new(Radius);
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    public override void _Ready()
    {
        if (Bounds.Layout is { } layout)
        {
            AddChild(new DungeonFloor { Layout = layout, ZIndex = -1 });
            return;
        }
        // Y-sort actors and masonry only. Ground must stay below negative-Y positions too.
        var floor = new Node2D { Name = "Floor", ZIndex = -1 };
        floor.Draw += () => DrawFloor(floor);
        AddChild(floor);

        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            if (Mathf.Abs(x) == Radius || Mathf.Abs(y) == Radius)
                AddBlock(Tile(x, y), false);
        }

        Vector2[] pillars = Siege ? [new(-440,-240),new(440,-240),new(440,240),new(-440,240)] :
            Region==Province.Woods ? [new(-320,0),new(320,0),new(-128,-192),new(128,-192),new(0,320)] :
            Region==Province.Depths ? [new(-320,128),new(320,128),new(0,-256),new(0,256)] :
            [new(0,0), new(-256,-128), new(256,-128), new(256,192), new(-256,192), new(0,320), new(0,-320)];
        foreach (var point in pillars)
            AddBlock(point, true);

        void AddBlock(Vector2 position, bool pillar)
        {
            if (pillar) Bounds.AddPillar(position);
            var block = new Masonry { Position = position, IsPillar = pillar };
            if (pillar && Region!=Province.Crypt)
                block.Draw+=()=>Landmark(block,new(0,-38),Region);
            AddChild(block);
        }
    }

    internal static void Landmark(Node2D canvas,Vector2 p,Province region)
    {
        bool wood=region==Province.Woods;
        canvas.DrawRect(new(p+new Vector2(-5,-16),new Vector2(10,34)),new Color("342329"));
        for (int i=-1;i<=1;i++)
        {
            var q=p+new Vector2(i*12,Mathf.Abs(i)*9-5);
            canvas.DrawColoredPolygon([q+new Vector2(-10,12),q+new Vector2(i*5,-23),q+new Vector2(10,12)],
                new Color(wood ? "1a5547" : "592a36"));
            canvas.DrawLine(q+new Vector2(i*5,-22),q+new Vector2(8,9),new Color(region.Tint),3);
        }
    }

    private void DrawFloor(Node2D floor)
    {
        var random = new RandomNumberGenerator { Seed = 42 };
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            Vector2 center = Tile(x, y);
            floor.DrawSetTransform(center);
            int variant = random.RandiRange(0, 2);
            if ((x + y) % 4 == 0 && (x - y) % 4 == 0) variant = 3;
            bool path = this is Haven && (Mathf.Abs(center.Y-64)<48 || (x==y && y>=0));
            floor.DrawTextureRectRegion(Art.Tiles, new(-64,-32,128,64), new(64*variant,0,64,32),
                path ? new Color(1.42f,1.12f,.88f) : this is Haven ? new Color("ffdfc2") : new Color(Region.Tint));
            if (path)
            {
                floor.DrawLine(new(-54,0),new(0,26),new Color("88654a"),2);
                floor.DrawLine(new(0,26),new(54,0),new Color("88654a"),2);
            }
            else if (this is not Haven && random.RandiRange(0,14)==0)
                Art.Prop(floor,6,new(0,11),42);
        }
    }
}
