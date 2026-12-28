using Godot;

public static class Art
{
    public static readonly Texture2D Halo = LoadSheet("res://Art/halo.png");
    public static readonly Texture2D Heroes = LoadSheet("res://Art/vestments.png");
    public static readonly Texture2D Wardrobe = LoadSheet("res://Art/wardrobe.png");
    public static Rect2 HeroFrame(Calling? calling,int direction=0,int frame=0) =>
        new(frame*32,160*(calling==null ? 0 : System.Array.IndexOf(Calling.All,calling))+40*direction,32,40);
    public static readonly Texture2D Actors = LoadSheet("res://Art/procession.png");
    public static readonly Texture2D Tiles = LoadSheet("res://Art/slate.png");
    private static readonly Texture2D Atlas = LoadSheet("res://Art/relics.png");
    private static readonly ShaderMaterial Flicker = new() { Shader = GD.Load<Shader>("res://Art/ember.gdshader") };
    private static readonly AtlasTexture?[] Icons = new AtlasTexture[54];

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

    private static readonly System.Lazy<Texture2D> Sigils = new(() =>
    {
        // Each pair of hex digits is a seven-pixel row, drawn on a 24px tile.
        string[] masks = [
            "03070e1c384060", "11224411224411", "49241249241200", "081c3e08080808", "7f002a2a2a5555",
            "1c222a221c0808", "1c3e6b7f142a1c", "08087f1c080808", "08491c7f1c4941", "28554a2a4a5528",
            "08491c2a1c4908", "0103060c183060", "020509122c7478", "1c22495549221c", "03060912182448",
            "4141221c1c2241", "32494932264949", "00364936493600", "085d2a2a494100", "081c2a5d2a1c08",
            "412255001c3e36", "08142a5d41227f", "49082a1c2a0849", "1c222a1c081408", "1c22495549227f",
            "1c222a1c2a2a2a", "08081c3e7f0808", "1c3e6b77221c08", "081c3e086b3e1c", "08142a492a1408",
        ];
        using var image = Image.CreateEmpty(192,168,false,Image.Format.Rgba8);
        image.Fill(new Color("191421"));
        for (int i=0; i<masks.Length; i++)
        {
            var tint = Color.FromHsv((.09f+i*.381966f)%1,.56f,1);
            for (int y=0; y<7; y++)
            {
                int row = System.Convert.ToInt32(masks[i].Substring(y*2,2),16);
                for (int x=0; x<7; x++)
                    if ((row & (64 >> x)) != 0)
                        image.FillRect(new(i%8*24+2+x*3,(3+i/8)*24+2+y*3,3,3),tint.Lightened((6-y)*.055f));
            }
        }
        return ImageTexture.CreateFromImage(image);
    });

    public static AtlasTexture Icon(int i) => Icons[i] ??= new AtlasTexture
    {
        Atlas = i < 24 ? Atlas : Sigils.Value,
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
        "cleave" => 24,
        "flurry" => 25,
        "venom" => 26,
        "piercing" => 27,
        "rain" => 28,
        "bolt" => 29,
        "skeleton" => 30,
        "strike" => 31,
        "earth" => 32,
        "cry" => 33,
        "retaliation" => 34,
        "lance" => 35,
        "meteor" => 36,
        "familiar" => 37,
        "step" => 38,
        "execution" => 39,
        "echo" => 40,
        "smoke" => 41,
        "volley" => 42,
        "deadeye" => 43,
        "companion" => 44,
        "trap" => 45,
        "burst" => 46,
        "siphon" => 47,
        "plague" => 48,
        "souls" => 49,
        "judgment" => 50,
        "divine-shield" => 51,
        "consecration" => 52,
        "mark" => 53,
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
