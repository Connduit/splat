using Godot;

public partial class LootDrop : Node2D
{
    public Orb? DroppedOrb { get; init; }
    public Loot Contents { get; init; }
    private Player _player = null!;
    private LootFilter _filter = null!;
    private bool Included => Contents.Item is Gear gear && _filter.Includes(gear.Quality, gear.Slot);
    private bool GoldVisible => !_goldCollected && Contents.Gold > 0 && _filter.ShowGold;
    private bool _full;
    internal int UncollectedGold => _goldCollected ? 0 : Contents.Gold;
    private bool _goldCollected;
    private double _delay = .35;

    public override void _Ready()
    {
        _player = GetNode<Player>("../Player");
        ZIndex = 2;
        _filter = GetParent<Crypt>().Filter;
        _filter.Changed += RefreshVisibility;
        RefreshVisibility();
    }

    public override void _ExitTree() => _filter.Changed -= RefreshVisibility;

    private void RefreshVisibility()
    {
        Visible = !_filter.Hidden && (Included || GoldVisible || DroppedOrb != null);
        QueueRedraw();
    }

    public override void _PhysicsProcess(double delta)
    {
        _delay -= delta;
        if (_delay > 0) return;
        var build = _player.Build;
        bool full = DroppedOrb is Orb orb ? !build.CanCarry(orb) : Contents.Item != null && build.BagFull && !build.AutoFlask(Contents.Item);
        if (_full != full)
        {
            _full = full;
            QueueRedraw();
        }
        bool nearby = GlobalPosition.DistanceTo(_player.GlobalPosition) <= (build.ActiveAtlas.Has(Atlas.Reach) ? 108 : 54);
        if (!nearby && !build.ActiveAtlas.Has(Atlas.Collector)) return;
        if (!_goldCollected && Contents.Gold > 0)
        {
            _goldCollected = true;
            build.CollectGold(Contents.Gold);
            RefreshVisibility();
        }
        if (!nearby && (Contents.Item != null || DroppedOrb != null)) return;
        if (_full || (Contents.Item != null && _filter.SkipExcluded && !Included)) return;
        if (DroppedOrb is Orb drop ? build.CollectOrb(drop) : Contents.Item == null || build.Pickup(Contents.Item)) QueueFree();
    }

    public static Color Tint(Quality quality) => quality switch
    {
        Quality.Magic => new("87c6ff"),
        Quality.Rare => new("ffd15e"),
        _ => new("ede2d4")
    };

    public override void _Draw()
    {
        var item = Included ? Contents.Item : null;
        var color = item == null ? new Color("ffcb54") : Tint(item.Quality);
        string text = item == null ? "" : $"{item.Name} · {item.Requirements}{(item.Identified ? "" : " · ?")}";
        if (DroppedOrb is Orb orb) text = $"{orb} orb";
        if (GoldVisible) text += $"  {Contents.Gold} gold";
        if (_full && (item != null || DroppedOrb != null)) text += "  (Backpack full)";
        DrawLabel(this, text, color);
    }

    internal static void DrawLabel(CanvasItem canvas, string text, Color color)
    {
        canvas.DrawColoredPolygon([new(-7,0),new(0,-12),new(7,0),new(0,6)], color);
        float width = ThemeDB.FallbackFont.GetStringSize(text, fontSize: 14).X + 14;
        canvas.DrawRect(new Rect2(-width/2,-39,width,22), new Color("100d17ed"));
        canvas.DrawString(ThemeDB.FallbackFont, new(-width/2,-23), text, HorizontalAlignment.Center, width, 14, color);
    }
}
