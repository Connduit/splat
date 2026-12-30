using Godot;
using System.Linq;
using System.Collections.Generic;

public static class Art
{
    public static readonly Texture2D Halo = Sheets.Light.Load();
    public static readonly Texture2D Heroes = Sheets.Body.Load();
    public static readonly Texture2D Wardrobe = Sheets.Gear.Load();
    public static readonly Texture2D Armory = Sheets.Armory.Load();
    internal static readonly Texture2D Sigils=Sheets.Sigils.Load();
    public static Rect2 HeroFrame(Calling? calling,int direction=0,int frame=0) =>
        new(frame*32,160*(calling==null ? 0 : Sheets.Classes.GetValueOrDefault(calling.Id))+40*direction,32,40);
    public static readonly Texture2D Actors = Sheets.Actors.Load();
    private static readonly Texture2D Props = Sheets.Props.Load();
    public static void Prop(CanvasItem view,int index,Vector2 foot,float size) =>
        view.DrawTextureRectRegion(Props,new(foot-new Vector2(.5f,.86f)*size,Vector2.One*size),new(index*64,0,64,64));

    internal static readonly Texture2D Provinces=Sheets.Provinces.Load();
    internal static void ProvinceProp(CanvasItem view,int zone,Vector2 foot,float size,int variant=0) =>
        view.DrawTextureRectRegion(Provinces,new(foot-new Vector2(.5f,.86f)*size,Vector2.One*size),new(352+64*variant,zone*64,64,64));
    public static readonly Texture2D Threshold=Sheets.Threshold.Load();
    public static readonly Texture2D Tiles = Sheets.Tiles.Load();
    private static readonly Texture2D Atlas = Sheets.Relics.Load();
    private static readonly ShaderMaterial Flicker = new() { Shader = GD.Load<Shader>("res://Art/ember.gdshader") };
    private static readonly AtlasTexture?[] Icons = new AtlasTexture[76];

    private static readonly Texture2D Sparks = Sheets.Sparks.Load();
    public static void Stamp(CanvasItem view,int id,Vector2 center,float size,Color tint) =>
        view.DrawTextureRectRegion(Sparks,new Rect2(center-Vector2.One*(size/2),Vector2.One*size),new((uint)id<8 ? id*24 : 72,0,24,24),tint);

    private static readonly Texture2D Insignia=Sheets.Insignia.Load();
    private static readonly Texture2D Links=Sheets.Links.Load();
    internal static int SupportGlyph(SupportRule rule)
    {
        if (ResourcePlan.Transfer(rule.Id)!=null || rule.Id==Support.Efficiency) return 74;
        if (rule.Tags.HasFlag(SkillTags.Summon)) return 72;
        if (rule.Tags.HasFlag(SkillTags.Healing)) return 73;
        if (rule.Tags.HasFlag(SkillTags.Defense)) return 71;
        if (rule.Tags.HasFlag(SkillTags.Chain)) return 69;
        if (rule.Tags.HasFlag(SkillTags.Projectile)) return 68;
        if (rule.Tags.HasFlag(SkillTags.Duration)) return 70;
        return 75;
    }
    public static AtlasTexture Icon(int i)
    {
        if ((uint)i>=Icons.Length || i>=68 && Sheets.Links.Missing || i is >=60 and <68 && Sheets.Insignia.Missing) i=8;
        int cell=i<60 ? i : i>=68 ? i-68 : i-60;
        return Icons[i] ??= new AtlasTexture
        {
            Atlas=i<60 ? Atlas : i>=68 ? Links : Insignia,
            Region=new(cell%8*24,cell/8*24,24,24),
            FilterClip=true
        };
    }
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

    public static int Glyph(string id) =>
        Sheets.Icons.TryGetValue(id,out int icon) && !Sheets.Insignia.Missing ? icon :
        id.Contains('/') ? Glyph(id.Split('/')[0]) : id switch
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
            Material = Ui.Reduced ? null : Flicker,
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
        if (icon is AtlasTexture) button.TextureFilter=CanvasItem.TextureFilterEnum.Nearest;
        button.MouseDefaultCursorShape = button.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
        button.AddThemeColorOverride("font_color",new Color(selected ? Ui.Brass : Ui.Paper));
        button.AddThemeColorOverride("font_disabled_color",new Color(selected ? Ui.Jade : "88919f"));
        foreach (string state in Ui.ButtonStates)
            button.AddThemeStyleboxOverride(state,Ui.ButtonFrame(state,selected));
        button.AddThemeColorOverride("font_hover_color", new("ffdfaa"));
    }
}
