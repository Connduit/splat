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
        Hint.Text = Arena.Loot.Notice;
        Hint.Visible=Hint.Text.Length>0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var loot = Arena.Loot;
        var font = ThemeDB.FallbackFont;
        var visible = (GetCanvasTransform().AffineInverse() * GetViewportRect()).Grow(170);
        int labels = 0;
        int nearest = loot.Nearest(Player.Position);
        for (int i=0;i<loot.Drops.Length;i++)
        {
            var drop = loot.Drops[i];
            var p = drop.Position;
            if (!visible.HasPoint(p)) continue;
            if (i==nearest)
            {
                bool full=drop.StockTier>0 ? !Player.Gear.FitsStack(drop.StockTier+2) : Player.Gear.Free<0 && !drop.Tome && !(drop.Gold>0 && Player.Gear.Gold>0 || drop.Iron>0 && Player.Gear.Iron>0);
                string prompt = full ? "Pack full" : GameShell.Binding("interact");
                var at = p + new Vector2(-80,30);
                DrawStringOutline(font,at,prompt,HorizontalAlignment.Center,160,15,4,Colors.Black);
                DrawString(font,at,prompt,HorizontalAlignment.Center,160,15,Colors.White);
            }
            if (drop.StockTier>0)
            {
                DrawTextureRect(Ui.CurrencyIcon(drop.StockTier+2),new Rect2(p-Vector2.One*12,Vector2.One*24),false);
                var at=p+new Vector2(-80,-16);
                DrawStringOutline(font,at,Loadout.Materials[drop.StockTier],HorizontalAlignment.Center,160,14,4,Colors.Black);
                DrawString(font,at,Loadout.Materials[drop.StockTier],HorizontalAlignment.Center,160,14,new Color(Ui.Brass));
                continue;
            }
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
            if (i!=nearest && (Player.Position.DistanceSquaredTo(p) > 360 * 360 || labels++ >= 8)) continue;
            if (item.Quality>=Quality.Rare)
                for (int mark=0;mark<=(int)item.Quality-(int)Quality.Rare;mark++)
                    DrawRect(new(p+new Vector2(8,5-4*mark),new(5,2)),color);
            var origin = p + new Vector2(-80, -14);
            DrawRect(new Rect2(origin - new Vector2(0, 16), new Vector2(160, 21)), new Color("101321cf"));
            DrawString(font, origin, item.Name, HorizontalAlignment.Center, 160, 15, color);
        }
    }
}
