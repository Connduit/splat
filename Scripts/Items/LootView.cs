using Godot;

public partial class LootView : Node2D
{
    public EnemyArena Arena { get; init; } = null!;
    public Player Player { get; init; } = null!;
    public Label Hint { get; init; } = null!;
    private double _delay;

    public static Color Tint(Item item) => new(ItemCatalog.Qualities[(int)item.Quality].Color);

    public override void _Process(double delta)
    {
        _delay -= delta;
        if (_delay > 0) return;
        _delay = .08;
        var loot = Arena.Loot;
        var gear = Player.Gear;
        int index = loot.Nearest(Player.Position);
        var interact = GameShell.Binding("interact");
        Hint.Text = loot.Notice;
        if (index>=0)
        {
            var drop = loot.Drops[index];
            Hint.Text = drop.Item!=null && gear.Free<0 ? "Pack full" :
                $"{interact}   {drop.Item?.Name ?? (drop.Tome ? "Skill Tome" : drop.Gold>0 ? "Gold" : "Iron")}";
        }
        Hint.Visible=Hint.Text.Length>0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var loot = Arena.Loot;
        var font = ThemeDB.FallbackFont;
        int labels = 0;
        foreach (var drop in loot.Drops)
        {
            var p = drop.Position;
            if (drop.Tome)
            {
                DrawTextureRect(Art.Icon(20),new Rect2(p-Vector2.One*12,Vector2.One*24),false);
                DrawString(font,p+new Vector2(-28,-17),"Skill tome",fontSize:14,modulate:Colors.Gold);
                continue;
            }
            if (drop.Item is not { } item)
            {
                DrawTextureRect(Art.Icon(drop.Gold > 0 ? 17 : 9), new Rect2(p - Vector2.One * 7, Vector2.One * 14), false);
                continue;
            }
            if (!loot.Visible(item)) continue;
            var color = loot.Filter is { Highlight:true } f && f.Matches(item) ? Colors.Gold : Tint(item);
            Art.Stamp(this,7,p,16,color);
            if (Player.Position.DistanceSquaredTo(p) > 360 * 360 || labels++ >= 8) continue;
            var origin = p + new Vector2(-80, -14);
            DrawRect(new Rect2(origin - new Vector2(0, 16), new Vector2(160, 21)), new Color("101321cf"));
            DrawString(font, origin, item.Name, HorizontalAlignment.Center, 160, 15, color);
        }
    }
}
