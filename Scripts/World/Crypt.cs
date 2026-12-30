using Godot;

public partial class Crypt : Node2D
{
    internal int DecorSeed;
    internal int Zone => this is Haven ? 6 : Region.Index;
    public Province Region { get; set; } = Province.Crypt;
    public bool Siege { get; set; }
    private const int Radius = 10;
    public CryptBounds Bounds { get; } = new(Radius);
    private static Vector2 Tile(int x, int y) => new((x - y) * 64, (x + y) * 32);

    public override void _Ready()
    {
        AddChild(new Atmosphere());
        if (Bounds.Layout is { } layout)
        {
            AddChild(new DungeonFloor { Layout = layout, ZIndex = Depth.Terrain });
            return;
        }
        // Y-sort actors and masonry only. Ground must stay below negative-Y positions too.
        var floor = new Node2D { Name = "Floor", ZIndex = Depth.Terrain };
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
        var ink=new Color(region.Tint);
        if (region==Province.Void)
        {
            canvas.DrawCircle(p,16,new Color("190e2b"));
            canvas.DrawArc(p,15,-2.7f,2.1f,24,ink,2);
            canvas.DrawArc(p,9,.3f,4.7f,20,Colors.MediumPurple,2);
            canvas.DrawCircle(p,3,Colors.White);
            return;
        }
        if (region==Province.Crown)
        {
            canvas.DrawLine(p+new Vector2(-10,18),p+new Vector2(-10,-32),ink,3);
            canvas.DrawColoredPolygon([p+new Vector2(-9,-29),p+new Vector2(14,-29),p+new Vector2(14,4),p+new Vector2(3,-6),p+new Vector2(-9,5)],new Color("982c3b"));
            canvas.DrawLine(p+new Vector2(2,-26),p+new Vector2(2,-10),ink,2);
            canvas.DrawLine(p+new Vector2(-4,-20),p+new Vector2(8,-20),ink,2);
            return;
        }
        bool wood=region==Province.Woods;
        canvas.DrawRect(new(p+new Vector2(-5,-16),new Vector2(10,34)),new Color("342329"));
        for (int i=-1;i<=1;i++)
        {
            var q=p+new Vector2(i*12,Mathf.Abs(i)*9-5);
            canvas.DrawColoredPolygon([q+new Vector2(-10,12),q+new Vector2(i*5,-23),q+new Vector2(10,12)],
                new Color(wood ? "1a5547" : region==Province.Ice ? "3876a0" : "592a36"));
            canvas.DrawLine(q+new Vector2(i*5,-22),q+new Vector2(8,9),new Color(region.Tint),3);
        }
    }

    private void DrawFloor(Node2D floor)
    {
        var random = new RandomNumberGenerator { Seed = (uint)DecorSeed+42UL };
        for (int x = -Radius; x <= Radius; x++)
        for (int y = -Radius; y <= Radius; y++)
        {
            Vector2 center = Tile(x, y);
            floor.DrawSetTransform(center);
            int variant = random.RandiRange(0, 2);
            if ((x + y) % 4 == 0 && (x - y) % 4 == 0) variant = 3;
            bool path = this is Haven && (Mathf.Abs(center.Y-64)<48 || (x==y && y>=0));
            floor.DrawTextureRectRegion(Art.Provinces, new(-64,-32,128,64), new(96+64*(variant%3),64*Zone,64,32),
                path ? new Color(1.42f,1.12f,.88f) : Colors.White);
            if (path)
            {
                floor.DrawLine(new(-54,0),new(0,26),new Color("88654a"),2);
                floor.DrawLine(new(0,26),new(54,0),new Color("88654a"),2);
            }
            else if (this is not Haven && random.RandiRange(0,14)==0)
                Art.ProvinceProp(floor,Zone,new(0,11),32,variant%2);
        }
    }
}
