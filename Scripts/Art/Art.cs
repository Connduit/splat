using Godot;

public static class Art
{
    public static readonly Texture2D Halo = LoadSheet("res://Art/halo.png");
    public static readonly Texture2D Actors = LoadSheet("res://Art/procession.png");
    public static readonly Texture2D Tiles = LoadSheet("res://Art/slate.png");
    private static readonly Texture2D Atlas = LoadSheet("res://Art/relics.png");
    private static readonly ShaderMaterial Flicker = new() { Shader = GD.Load<Shader>("res://Art/ember.gdshader") };
    private static readonly AtlasTexture?[] Icons = new AtlasTexture[24];

    private static Texture2D LoadSheet(string path)
    {
        // A direct launch after dotnet build can have .import metadata but no generated textures.
        // Exports package the imported resources instead of the source PNG files.
        if (!OS.HasFeature("editor")) return GD.Load<Texture2D>(path);

        using var image = new Image();
        var error = image.LoadPngFromBuffer(FileAccess.GetFileAsBytes(path));
        if (error != Error.Ok)
            throw new System.InvalidOperationException($"Cannot decode {path} ({error})");
        return ImageTexture.CreateFromImage(image);
    }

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
        button.MouseDefaultCursorShape = button.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
        button.AddThemeColorOverride("font_color",new Color(selected ? Ui.Brass : Ui.Paper));
        button.AddThemeColorOverride("font_disabled_color",new Color(selected ? Ui.Jade : "88919f"));
        button.AddThemeStyleboxOverride("focus",Frame("00000000",Ui.Brass));
        button.AddThemeStyleboxOverride("normal", Frame(selected ? "493723" : Ui.Slate, selected ? Ui.Brass : "39434c"));
        button.AddThemeStyleboxOverride("hover", Frame("304048", "edba74"));
        button.AddThemeStyleboxOverride("pressed", Frame("49302e", "ffd481"));
        button.AddThemeStyleboxOverride("disabled", Frame(selected ? "18332f" : "121925", selected ? "588578" : "35323a"));
        button.AddThemeColorOverride("font_hover_color", new("ffdfaa"));
    }
}
