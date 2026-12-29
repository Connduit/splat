using Godot;
using System.Linq;
using System.Collections.Generic;

public static class Art
{
    public static readonly Texture2D Halo = LoadSheet("res://Art/halo.png");
    public static readonly Texture2D Heroes = LoadSheet("res://Art/vestments.png");
    public static readonly Texture2D Wardrobe = LoadSheet("res://Art/wardrobe.png");
    public static Rect2 HeroFrame(Calling? calling,int direction=0,int frame=0) =>
        new(frame*32,160*(calling==null ? 0 : System.Array.IndexOf(Calling.All,calling))+40*direction,32,40);
    public static readonly Texture2D Actors = LoadSheet("res://Art/procession.png");
    private static readonly Texture2D Props = LoadSheet("res://Art/cloister.png");
    public static void Prop(CanvasItem view,int index,Vector2 foot,float size) =>
        view.DrawTextureRectRegion(Props,new(foot-new Vector2(.5f,.86f)*size,Vector2.One*size),new(index*64,0,64,64));

    public static readonly Texture2D Tiles = LoadSheet("res://Art/slate.png");
    private static readonly Texture2D Atlas = LoadSheet("res://Art/relics.png");
    private static readonly ShaderMaterial Flicker = new() { Shader = GD.Load<Shader>("res://Art/ember.gdshader") };
    private static readonly AtlasTexture?[] Icons = new AtlasTexture[60];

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

    private static readonly Texture2D Sparks = LoadSheet("res://Art/sparks.png");
    public static void Stamp(CanvasItem view,int id,Vector2 center,float size,Color tint) =>
        view.DrawTextureRectRegion(Sparks,new Rect2(center-Vector2.One*(size/2),Vector2.One*size),new(id*24,0,24,24),tint);

    public static AtlasTexture Icon(int i) => Icons[i] ??= new AtlasTexture
    {
        Atlas = Atlas,
        Region = new(i % 8 * 24, i / 8 * 24, 24, 24),
        FilterClip = true
    };
    private static readonly Dictionary<string,int> SkillGlyphs = SkillCatalog.All.ToDictionary(s=>s.Id,s=>s.Effect.Kind switch
    {
        EffectKind.Trap=>46, EffectKind.Chain=>12, EffectKind.Drain=>48,
        EffectKind.Summon=>s.Effect.Reach>=150 ? 37 : 45,
        EffectKind.Orbit=>13, EffectKind.Sweep=>24,
        _=>s.Effect.Type switch
        {
            DamageType.Fire=>10, DamageType.Cold=>14, DamageType.Poison=>26, DamageType.Shadow=>29,
            DamageType.Lightning=>12, DamageType.Holy=>31, DamageType.Arcane=>35, _=>27
        }
    });

    public static int Glyph(string id) => id.Contains('/') ? Glyph(id.Split('/')[0]) : id switch
    {
        "axe" or "greataxe" or "greatsword" or "halberd" => 24,
        "mace" or "hammer" or "maul" => 22,
        "pike" or "spear" or "polearm" => 35,
        "wand" or "scepter" => 2, "tower" => 4, "orb" => 29, "book" => 20,
        "crossbow" => 1, "quiver" => 42, "rapier" => 3,
        "sword" => 0,
        "bow" => 1,
        "staff" => 2,
        "dagger" => 3,
        "shield" => 4,
        "light" => 59,
        "medium" => 58,
        "heavy" => 5,
        "belt" => 55,
        "amulet" => 56,
        "guard" => 57,
        "oath" => 54,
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
        _ => SkillGlyphs.GetValueOrDefault(id,8)
    };
    public static void Glow(Node2D parent, Vector2 at, Color color, float size)
    {
        if (!GameShell.Lighting || Ui.Atmosphere==0) return;
        parent.AddChild(new Sprite2D
        {
            Position = at,
            Modulate = new Color(color,color.A*Ui.Atmosphere),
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
