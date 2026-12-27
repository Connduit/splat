using Godot;

public partial class DungeonFloor : StaticBody2D
{
    public DungeonLayout Layout { get; init; } = null!;
    public override void _Ready()
    {
        var shape = new RectangleShape2D { Size = Vector2.One * DungeonLayout.Tile };
        foreach (var wall in Layout.Walls)
            AddChild(new CollisionShape2D { Shape = shape, Position = (Vector2)wall * DungeonLayout.Tile });
    }

    public override void _Draw()
    {
        const int tile = DungeonLayout.Tile;
        var half = Vector2.One * (tile / 2);
        foreach (var cell in Layout.Floor)
        {
            var p = (Vector2)cell * tile;
            DrawRect(new Rect2(p - half, half * 2), new Color("202432"));
            DrawRect(new Rect2(p - half, half * 2 - Vector2.One), new Color((cell.X + cell.Y) % 2 == 0 ? "353a4b" : "313646"));
            if (cell.X % 4 == 0 && cell.Y % 3 == 0)
                DrawPolyline([p + Vector2.Up * 9, p + Vector2.Right * 9, p + Vector2.Down * 9,
                    p + Vector2.Left * 9, p + Vector2.Up * 9], new Color("70604e"), 2);
        }
        foreach (var wall in Layout.Walls)
        {
            var p = (Vector2)wall * tile - half;
            DrawRect(new Rect2(p, half * 2), new Color("1b1d2b"));
            DrawRect(new Rect2(p + Vector2.One, new Vector2(46,35)), new Color("535469"));
            DrawLine(p + new Vector2(1,2), p + new Vector2(47,2), new Color("77788b"), 3);
        }
        foreach (var room in Layout.Rooms)
        {
            var color = room.Template.Kind switch
            {
                RoomKind.Extraction => Colors.Aquamarine, RoomKind.Treasure => Colors.Gold,
                RoomKind.Final => Colors.OrangeRed, _ => Colors.LightSteelBlue
            };
            DrawArc(room.Center, 76, 0, Mathf.Tau, 48, color, 3);
            DrawString(ThemeDB.FallbackFont, room.Center - new Vector2(120, 86),
                room.Template.Tag, HorizontalAlignment.Center, 240, 19, color);
        }
    }
}
