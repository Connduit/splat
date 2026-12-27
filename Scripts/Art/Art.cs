using Godot;

public static class Art
{
    public static readonly Texture2D Halo = GD.Load<Texture2D>("res://Art/halo.png");
    public static readonly Texture2D Actors = GD.Load<Texture2D>("res://Art/procession.png");
    public static readonly Texture2D Tiles = GD.Load<Texture2D>("res://Art/slate.png");
    private static readonly Texture2D Atlas = GD.Load<Texture2D>("res://Art/relics.png");
    private static readonly ShaderMaterial Flicker = new() { Shader = GD.Load<Shader>("res://Art/ember.gdshader") };
    private static readonly AtlasTexture?[] Icons = new AtlasTexture[24];
    public static AtlasTexture Icon(int i) => Icons[i] ??= new AtlasTexture
    {
        Atlas = Atlas,
        Region = new(i % 8 * 24, i / 8 * 24, 24, 24),
        FilterClip = true
    };
    public static int Glyph(string id) => id switch
    {
        "sword" => 0,
        "bow" => 1,
        "staff" => 2,
        "dagger" => 3,
        "shield" => 4,
        "light" or "medium" or "heavy" => 5,
        "helm" => 6,
        "boots" => 7,
        "gloves" => 18,
        "fireball" => 10,
        "whirlwind" => 11,
        "lightning" => 12,
        "orbit" => 13,
        "nova" => 14,
        "aura" => 15,
        _ => 8
    };
    public static void Glow(Node2D parent, Vector2 at, Color color, float size)
    {
        if (!GameShell.Lighting) return;
        parent.AddChild(new Sprite2D
        {
            Position = at,
            Modulate = color,
            Scale = Vector2.One * (size / 64),
            Texture = Halo,
            Material = Flicker,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        });
    }

    public static StyleBoxFlat Frame(string fill, string edge = "746048")
    {
        var style = new StyleBoxFlat { BgColor = new(fill), BorderColor = new(edge) };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        style.SetContentMarginAll(5);
        return style;
    }

    public static void Dress(Button button, bool selected = false, Texture2D? icon = null)
    {
        button.Icon = icon;
        button.AddThemeStyleboxOverride("normal", Frame(selected ? "534037" : "192332", selected ? "ffcf88" : "62513f"));
        button.AddThemeStyleboxOverride("hover", Frame("304048", "edba74"));
        button.AddThemeStyleboxOverride("pressed", Frame("49302e", "ffd481"));
        button.AddThemeStyleboxOverride("disabled", Frame("121925", "35323a"));
        button.AddThemeColorOverride("font_hover_color", new("ffdfaa"));
    }
}
