using Godot;
using System.Linq;

public partial class DungeonMap : Node2D
{
    public Exploration Run { get; init; } = null!;
    public Player Player { get; init; } = null!;
    private double _delay;

    public override void _Process(double delta)
    {
        _delay -= delta;
        if (_delay > 0) return;
        _delay = .1;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var rooms = Run.Map.Rooms.Where(r => Run.Revealed || Run.Seen.Contains(r.Index)).ToArray();
        if (rooms.Length == 0) return;
        int minX = rooms.Min(r => r.Cell.X), minY = rooms.Min(r => r.Cell.Y);
        var span = new Vector2(rooms.Max(r => r.Cell.X) - minX, rooms.Max(r => r.Cell.Y) - minY);
        float scale = Mathf.Min(40, Mathf.Min(172 / Mathf.Max(1, span.X), 104 / Mathf.Max(1, span.Y)));
        Vector2 At(Vector2 cell) => (cell - new Vector2(minX,minY) - span / 2) * scale;
        DrawRect(new Rect2(-120,-82,240,164), new Color("0c101de0"));
        DrawRect(new Rect2(-120,-82,240,164), new Color("886843"),false,2);
        foreach (var r in rooms)
        {
            if (r.Parent < 0) continue;
            var parent = Run.Map.Rooms[r.Parent];
            if (Run.Revealed || Run.Seen.Contains(parent.Index))
                DrawLine(At(r.Cell), At(parent.Cell), Colors.SlateGray, 4);
        }
        foreach (var r in rooms)
        {
            var p = At(r.Cell);
            DrawCircle(p, 12, Run.Cleared.Contains(r.Index) ? new Color("215857") : new Color("534037"));
            string tag = r.Template.Kind switch
            {
                RoomKind.Extraction => "X", RoomKind.Elite => "E", RoomKind.Final => "F",
                RoomKind.Treasure => "S", RoomKind.Entrance => "A", _ => "C"
            };
            DrawString(ThemeDB.FallbackFont, p + new Vector2(-10,5), tag, HorizontalAlignment.Center, 20, 14,
                tag == "X" ? Colors.Aquamarine : Colors.White);
        }
        var here = At(Player.Position / new Vector2(768,576));
        DrawArc(here, 14, 0, Mathf.Tau, 24, Colors.Gold, 3);
    }
}
