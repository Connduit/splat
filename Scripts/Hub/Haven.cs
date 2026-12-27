using Godot;

public partial class Haven : Crypt
{
    public Player Actor => GetNode<Player>("Player");
    public static readonly (string Name, Key Key, Vector2 Position)[] Stations =
    [
        ("Dungeon gate", Key.G, new(105, 175)),
        ("Stash", Key.B, new(-175, 85)),
        ("Merchant", Key.M, new(175, 85)),
        ("Forge", Key.K, new(345, 5)),
        ("Training", Key.C, new(-345, 5)),
        ("Skills", Key.J, new(-120, -107))
    ];

    public Key Nearest()
    {
        foreach (var station in Stations)
            if (Actor.Position.DistanceTo(station.Position) <= 105) return station.Key;
        return Key.None;
    }

    public override void _Ready()
    {
        base._Ready();
        foreach (var station in Stations)
        {
            var marker = new Node2D { Position = station.Position, ZIndex = 1 };
            int glyph = station.Key switch
            {
                Key.G => 23,
                Key.B => 21,
                Key.M => 17,
                Key.K => 22,
                Key.C => 0,
                _ => 20
            };
            Art.Glow(this, station.Position, new Color("ff98407a"), 210);
            marker.Draw += () =>
            {
                var color = station.Key == Key.G ? Colors.Aquamarine : Colors.Wheat;
                marker.DrawCircle(Vector2.Zero, 30, new Color("161c30"));
                marker.DrawArc(Vector2.Zero, 30, 0, Mathf.Tau, 36, color, 2);
                marker.DrawTextureRect(Art.Icon(glyph), new(-24, -24, 48, 48), false);
                marker.DrawArc(default, 34, -2.8f, -.35f, 18, color, 2);
                marker.DrawRect(new Rect2(-67, 34, 134, 26), new Color("101628ed"));
                marker.DrawString(ThemeDB.FallbackFont, new(-66, 53), (station.Key == Key.J ? GameShell.Binding("skills") : station.Key == Key.C ? GameShell.Binding("passives") : station.Key.ToString()) + "  " + station.Name,
                    HorizontalAlignment.Center, 132, 15, color);
            };
            AddChild(marker);
        }
    }
}
