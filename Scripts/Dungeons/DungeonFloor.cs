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

    public override void _Ready()
    {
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
                Art.Glow(this, room.Center + (Vector2)obstacle * DungeonLayout.Tile, new Color("ff914778"), 156);
        }
        if (GetParent<Crypt>().Region==Province.Crypt)
            foreach (var p in Sconces) Art.Glow(this,p+Vector2.Up*10,new Color("54fbe9a0"),156);
        var shape = new RectangleShape2D { Size = Vector2.One * DungeonLayout.Tile };
        foreach (var wall in Layout.Walls)
            AddChild(new CollisionShape2D { Shape = shape, Position = (Vector2)wall * DungeonLayout.Tile });
    }

    public override void _Draw()
    {
        var region=GetParent<Crypt>().Region;
        const int tile = DungeonLayout.Tile;
        var half = Vector2.One * (tile / 2);
        foreach (var cell in Layout.Floor)
        {
            var p = (Vector2)cell * tile;
            int hash = Mathf.Abs(cell.X * 131 + cell.Y * 47 + cell.X * cell.Y);
            int variant = hash % 11 == 0 ? 2 : hash % 5 == 0 ? 1 : 0;
            DrawTextureRectRegion(Art.Tiles, new(p - half, half * 2), Sheets.VaultTile(variant),new Color(region.Tint));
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
            DrawTextureRectRegion(Art.Tiles, new(p - half, half * 2), Sheets.VaultTile(3),new Color(region.Tint));
            if ((wall.X + wall.Y * 3) % 7 == 0)
            {
                if (region!=Province.Crypt) { Crypt.Landmark(this,p,region); continue; }
                DrawRect(new(p - new Vector2(10, 15), new Vector2(20, 29)), new Color("181a2c"));
                DrawRect(new(p - new Vector2(2, 11), new Vector2(4, 18)), Colors.SlateGray);
                DrawRect(new(p - new Vector2(7, 6), new Vector2(14, 4)), Colors.SlateGray);
            }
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
                Art.Prop(this,4+Mathf.Abs(block.X+block.Y)%2,p+new Vector2(0,22),58);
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
                    DrawRect(new(candle - new Vector2(3, 12), new Vector2(6, 14)), Colors.Wheat);
                    DrawTextureRect(Art.Icon(19), new(candle - new Vector2(13, 32), new Vector2(26, 26)), false);
                }
            }
            for (int i = 0; i < 4; i++)
                DrawArc(room.Center, 76, i * Mathf.Pi / 2 + .12f, (i + 1) * Mathf.Pi / 2 - .12f, 18, color, 2);
            if (room.Template.Kind==RoomKind.Extraction)
                Art.Prop(this,3,room.Center+new Vector2(0,24),84);
            else if (room.Template.Kind is RoomKind.Treasure or RoomKind.Final)
                DrawTextureRect(Art.Icon(room.Template.Kind == RoomKind.Treasure ? 21 : 23),
                    new(room.Center - new Vector2(24, 24), new Vector2(48, 48)), false, color);
            DrawString(ThemeDB.FallbackFont, room.Center - new Vector2(120, 86),
                room.Template.Tag, HorizontalAlignment.Center, 240, 19, color);
        }
    }
}
