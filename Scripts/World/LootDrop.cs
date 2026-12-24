using Godot;

public partial class LootDrop : Node2D
{
    public Loot Contents { get; init; }
    private Player _player = null!;
    private bool _full;
    private double _delay = .35;

    public override void _Ready()
    {
        _player = GetNode<Player>("../Player");
        ZIndex = 2;
    }

    public override void _PhysicsProcess(double delta)
    {
        _delay -= delta;
        if (_delay > 0) return;
        if (_full && _player.Build.Items.Count >= CharacterBuild.Capacity) return;
        if (GlobalPosition.DistanceTo(_player.GlobalPosition) > 54) return;
        if (!_full && Contents.Gold > 0) _player.Build.CollectGold(Contents.Gold);
        if (Contents.Item == null || _player.Build.Store(Contents.Item)) QueueFree();
        else
        {
            _full = true;
            QueueRedraw();
        }
    }

    public static Color Tint(Quality quality) => quality switch
    {
        Quality.Magic => new("87c6ff"),
        Quality.Rare => new("ffd15e"),
        _ => new("ede2d4")
    };

    public override void _Draw()
    {
        var item = Contents.Item;
        var color = item == null ? new Color("ffcb54") : Tint(item.Quality);
        string text = item == null ? "" : $"{item.Quality} {item.Name}";
        if (_full) text += "  (Full)";
        else if (Contents.Gold > 0) text += $"  {Contents.Gold} gold";
        DrawColoredPolygon([new(-7,0),new(0,-12),new(7,0),new(0,6)], color);
        float width = ThemeDB.FallbackFont.GetStringSize(text, fontSize: 14).X + 14;
        DrawRect(new Rect2(-width/2,-39,width,22), new Color("100d17ed"));
        DrawString(ThemeDB.FallbackFont, new(-width/2,-23), text, HorizontalAlignment.Center, width, 14, color);
    }
}
