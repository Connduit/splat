using Godot;

public static class Art
{
    // One shared theme keeps menus, overlays and gameplay windows visually consistent.
    public static readonly Theme InterfaceTheme = CreateInterfaceTheme();

    private static Theme CreateInterfaceTheme()
    {
        var theme = new Theme();
        var button = Frame("202a38", "66563f");
        button.SetCornerRadiusAll(4);
        button.ContentMarginLeft = 12;
        button.ContentMarginRight = 12;
        button.ContentMarginTop = 7;
        button.ContentMarginBottom = 7;
        var hover = Frame("303c49", "c69a60");
        var pressed = Frame("49372f", "e4b96f");
        var selected = Frame("403a35", "e5bd78");
        var disabled = Frame("151c28", "343b45");
        theme.SetStylebox("normal", "Button", button);
        theme.SetStylebox("hover", "Button", hover);
        theme.SetStylebox("pressed", "Button", pressed);
        theme.SetStylebox("focus", "Button", selected);
        theme.SetStylebox("disabled", "Button", disabled);
        theme.SetColor("font_color", "Button", new Color("e5e0d4"));
        theme.SetColor("font_hover_color", "Button", new Color("fff0cf"));
        theme.SetColor("font_pressed_color", "Button", new Color("ffe0a0"));
        theme.SetColor("font_disabled_color", "Button", new Color("737783"));
        theme.SetFontSize("font_size", "Button", 16);
        theme.SetStylebox("panel", "PanelContainer", Frame("111925f4", "66563f"));
        theme.SetStylebox("panel", "Panel", Frame("111925f4", "66563f"));
        theme.SetStylebox("normal", "LineEdit", Frame("0d1420", "66563f"));
        theme.SetStylebox("focus", "LineEdit", Frame("172333", "c69a60"));
        theme.SetColor("font_color", "LineEdit", new Color("eee8dc"));
        theme.SetColor("font_placeholder_color", "LineEdit", new Color("9296a0"));
        theme.SetFontSize("font_size", "LineEdit", 17);
        theme.SetStylebox("background", "ProgressBar", Frame("0b111b", "514b46"));
        theme.SetStylebox("fill", "ProgressBar", Frame("b77b45", "e2b66e"));
        theme.SetColor("font_color", "Label", new Color("e5e0d4"));
        theme.SetFontSize("font_size", "Label", 16);
        theme.SetStylebox("panel", "TooltipPanel", Frame("0c121df7", "b18b58"));
        theme.SetColor("font_color", "TooltipLabel", new Color("f0e8d8"));
        theme.SetFontSize("font_size", "TooltipLabel", 15);
        theme.SetConstant("separation", "VBoxContainer", 8);
        theme.SetConstant("h_separation", "GridContainer", 10);
        theme.SetConstant("v_separation", "GridContainer", 10);
        return theme;
    }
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
        button.Theme = InterfaceTheme;
        button.Icon = icon;
        if (selected)
        {
            button.AddThemeStyleboxOverride("normal", Frame("403a35", "e5bd78"));
            button.AddThemeColorOverride("font_color", new Color("fff0cf"));
        }
    }
}
