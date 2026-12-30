using Godot;

public partial class DungeonFloor : StaticBody2D
{
    public DungeonLayout Layout { get; init; } = null!;
    private static readonly Vector2[] Sconces=[new(-240,-192),new(240,-192),new(-240,192),new(240,192)];
    private void Threshold()
    {
        DrawTextureRectRegion(Art.Threshold,new(-192,-144,384,288),new(0,0,192,144));
        foreach (var p in Sconces)
            DrawTextureRectRegion(Art.Threshold,new(p-new Vector2(32,42),new(64,96)),new(192,0,32,48));
    }

    private void Strongbox(Vector2 center)
    {
        bool open=Layout.StrongboxOpened;
        var brass=new Color("e5b75e");
        var wood=new Color("87472a");
        void Panel(int y,int height,Color fill)
        {
            var rect=new Rect2(center+new Vector2(-26,y),new Vector2(52,height));
            DrawRect(rect,fill);
            DrawRect(rect,brass,false,2);
        }
        Panel(open ? -34 : -19,open ? 24 : 14,open ? new Color("482b20") : wood);
        Panel(-5,24,wood);
        foreach (int x in new[]{-17,17})
            DrawLine(center+new Vector2(x,-5),center+new Vector2(x,18),brass,4);
        if (open) Panel(-10,13,new Color("180f10"));
        else DrawRect(new(center+new Vector2(-5,-10),new Vector2(10,12)),Colors.Gold);
    }

    public override void _ExitTree() => Layout.StrongboxChanged-=QueueRedraw;

    public override void _Ready()
    {
        Layout.StrongboxChanged+=QueueRedraw;
        foreach (var room in Layout.Rooms)
        {
            var tint = room.Template.Kind switch
            {
                RoomKind.Extraction => "42ffe2",
                RoomKind.Final => "fc5547",
                RoomKind.Treasure => "f7bf52",
                _ => "519bbc"
            };
            Art.Glow(this, room.Center, new Color(new Color(tint), .38f), 320);
            foreach (var obstacle in room.Template.Obstacles)
                Art.Glow(this, room.Center + (Vector2)obstacle * DungeonLayout.Tile, new Color(new Color(GetParent<Crypt>().Region.Tint),.48f), 156);
        }
        if (GetParent<Crypt>().Region==Province.Crypt)
            foreach (var p in Sconces) Art.Glow(this,p+Vector2.Up*10,new Color("54fbe9a0"),156);
        var shape = new RectangleShape2D { Size = Vector2.One * DungeonLayout.Tile };
        foreach (var wall in Layout.Walls)
            AddChild(new CollisionShape2D { Shape = shape, Position = (Vector2)wall * DungeonLayout.Tile });
    }

    public override void _Draw()
    {
        var world=GetParent<Crypt>();
        var region=world.Region;
        int zone=world.Zone;
        int salt=world.DecorSeed%997;
        const int tile = DungeonLayout.Tile;
        var half = Vector2.One * (tile / 2);
        foreach (var cell in Layout.Floor)
        {
            var p = (Vector2)cell * tile;
            int hash = Mathf.Abs(cell.X * 131 + cell.Y * 47 + cell.X * cell.Y + salt);
            int variant = (int)(((uint)hash * 397u ^ (uint)hash >> 3) % 3);
            DrawTextureRectRegion(Art.Provinces, new(p - half, half * 2),new(variant*24,zone*64,24,24));
        }
        if (Layout.Rooms[^1].Parent==2)
        {
            var start=Layout.Rooms[2].Center;
            var axis=start.DirectionTo(Layout.Rooms[^1].Center);
            foreach (int sign in new[]{-1,1})
            {
                var light=start+axis*165+axis.Orthogonal()*sign*30;
                DrawCircle(light,10,new Color(new Color(region.Tint),.32f));
                DrawCircle(light,4,Colors.Wheat);
            }
        }
        foreach (var wall in Layout.Walls)
        {
            var p = (Vector2)wall * tile;
            DrawTextureRectRegion(Art.Provinces, new(p - half, half * 2),new(72,zone*64,24,24));
            if ((wall.X * 13 + wall.Y * 17 + salt) % 7 == 0)
                Art.ProvinceProp(this,zone,p+Vector2.Down*19,64,(wall.X+wall.Y)&1);
        }
        if (region==Province.Crypt) Threshold();
        foreach (var room in Layout.Rooms)
        {
            var color = room.Template.Kind switch
            {
                RoomKind.Extraction => Colors.Aquamarine,
                RoomKind.Treasure => Colors.Gold,
                RoomKind.Final => Colors.OrangeRed,
                _ => Colors.LightSteelBlue
            };
            foreach (var block in room.Template.Obstacles)
            {
                var p = room.Center + (Vector2)block * tile;
                Poses.Shadow(this,p+new Vector2(0,17),26);
                Art.ProvinceProp(this,zone,p+new Vector2(0,22),64,(block.X+salt)&1);
            }
            foreach (var dir in room.Template.Doors)
            {
                var door = room.Origin + dir * room.Template.HalfSize;
                if (!Layout.Floor.Contains(door + dir)) continue;
                var across = new Vector2(dir.Y, dir.X) * tile * 1.5f;
                var center = (Vector2)door * tile + (Vector2)dir * tile / 2;
                if (room.Index==2 && Layout.Rooms[^1].Parent==2 && Layout.Rooms[^1].Cell-room.Cell==dir)
                    DrawString(ThemeDB.FallbackFont,center-(Vector2)dir*60,"✦",HorizontalAlignment.Center,20,24,Colors.Gold);
                DrawLine(center - across, center + across, new Color("997049"), 3);
                foreach (int sign in new[] { -1, 1 })
                {
                    var candle = center + sign * across;
                    DrawTextureRectRegion(Art.Provinces,new(candle-new Vector2(16,35),new(32,48)),new(480,zone*64,32,48));
                }
            }
            for (int i = 0; i < 4; i++)
                DrawArc(room.Center, 76, i * Mathf.Pi / 2 + .12f, (i + 1) * Mathf.Pi / 2 - .12f, 18, color, 2);
            if (room.Template.Kind==RoomKind.Extraction)
                Art.Prop(this,3,room.Center+new Vector2(0,24),84);
            else if (room.Template.Kind==RoomKind.Treasure) Strongbox(room.Center);
            else if (room.Template.Kind==RoomKind.Final)
                DrawTextureRect(Art.Icon(23),
                    new(room.Center - new Vector2(24, 24), new Vector2(48, 48)), false, color);
            DrawString(ThemeDB.FallbackFont, room.Center - new Vector2(120, 86),
                room.Template.Kind==RoomKind.Treasure ? Layout.StrongboxOpened ? "Opened strongbox" : "Strongbox" : room.Template.Tag, HorizontalAlignment.Center, 240, 19, color);
        }
    }
}
