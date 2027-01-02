using Godot;
using System.Collections.Generic;

public partial class BattleHud : Control
{
    private EnemyArena? Arena { get; init; }
    public SkillSystem Skills { get; set; } = null!;
    public Player Actor { get; init; } = null!;
    private readonly StyleBoxFlat _panel = Art.Frame("101724f3");
    private readonly List<SkillSystem.EffectIcon> _effects = new();
    private double _refresh;

    public const int HudLayer = Depth.Hud;

    public static BattleHud Attach(Node parent, Player actor, SkillSystem skills, EnemyArena? arena = null)
    {
        var layer = new CanvasLayer { Layer = HudLayer, ProcessMode = ProcessModeEnum.Always };
        var hud = new BattleHud
        {
            Name = "PlayerHud", Actor = actor, Arena = arena, Position = new(16,600),
            PivotOffset = new(624,112), Scale = Vector2.One*.9f,
            MouseFilter = MouseFilterEnum.Ignore, Skills = skills
        };
        layer.AddChild(hud);
        parent.AddChild(layer);
        return hud;
    }

    public override void _Process(double delta)
    {
        if ((_refresh -= delta) > 0) return;
        _refresh = .06;
        Scale=Vector2.One*(.9f*Ui.Scale);
        QueueRedraw();
    }

    private void Caption(int x, int y, int width, string text, Color tint, int size = 15) =>
        DrawString(ThemeDB.FallbackFont, new(x,y), text, HorizontalAlignment.Center, width, size, tint);

    private static readonly Color Gold = new("e0b778"), Bronze = new("876037"), Ink = new("090b11");
    private static readonly Dictionary<string, ImageTexture> Glass = new();

    // Bake the shading once per resource. Cropping the texture keeps the liquid level flat.
    private static ImageTexture Liquid(string tint)
    {
        if (Glass.TryGetValue(tint, out var texture)) return texture;
        using var image = Image.CreateEmpty(112,112,false,Image.Format.Rgba8);
        var baseColor = new Color(tint);
        for (int y = 0; y < 112; y++)
        for (int x = 0; x < 112; x++)
        {
            float u = (x-55.5f)/56, v = (y-55.5f)/56;
            float r = u*u + v*v;
            if (r > 1) continue;
            float light = Mathf.Clamp(1-r*.83f + .34f*v - .15f*u,0,1);
            float vein = .05f*Mathf.Sin(20*v + 3*Mathf.Sin(5*u + v*6));
            var color = Ink.Lerp(baseColor, light).Lerp(baseColor.Lightened(.42f),
                Mathf.Clamp(light * (.29f + vein) + .44f*Mathf.Pow(r,9),0,1));
            image.SetPixel(x,y,color);
        }
        return Glass[tint] = ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture? _shieldGlass, _barrierGlass;

    // Opposing crescents keep both defenses visible inside the resource orb.
    private static ImageTexture WardGlass(bool barrier)
    {
        if ((barrier ? _barrierGlass : _shieldGlass) is {} cached) return cached;
        using var image=Image.CreateEmpty(112,112,false,Image.Format.Rgba8);
        var deep=new Color(barrier ? "a55916db" : "2359a5db");
        var frost=new Color(barrier ? "ffcf64ee" : "84dfffee");
        var edge=new Color(barrier ? "fff6ce" : "dcfaff");
        for (int y=0;y<112;y++)
        for (int x=0;x<112;x++)
        {
            float u=55.5f-x, v=y-55.5f;
            float rim=56-Mathf.Sqrt(u*u+v*v);
            float seam=Mathf.Sqrt((u+37)*(u+37)+v*v)-56;
            if (rim<0 || seam<0) continue;
            float mist=.5f+.5f*Mathf.Sin(.33f*v+2*Mathf.Sin(.14f*u+.09f*v));
            float glow=Mathf.Exp(-rim*.15f)+Mathf.Exp(-seam*.18f);
            var color=deep.Lerp(frost,Mathf.Clamp(.16f+.22f*mist+.8f*glow,0,1));
            color=color.Lerp(edge,Mathf.Exp(-Mathf.Min(rim,seam)*.65f));
            color.A*=Mathf.Min(1,Mathf.Min(rim,seam));
            image.SetPixel(barrier ? x : 111-x,y,color);
        }
        var texture=ImageTexture.CreateFromImage(image);
        if (barrier) _barrierGlass=texture;
        else _shieldGlass=texture;
        return texture;
    }

    private void Jewel(Vector2 p, float size, Color tint)
    {
        DrawColoredPolygon([p+Vector2.Up*size, p+Vector2.Right*size,
            p+Vector2.Down*size, p+Vector2.Left*size],tint);
    }

    private const int HealthX=116, ResourceX=1132;
    private void Orb(int x, string name, int value, int maximum, string tint, Charges? stacks=null, Combatant? wards=null)
    {
        Vector2 center = new(x,43);
        DrawCircle(center,69,Ink);
        DrawCircle(center,66,Bronze);
        DrawCircle(center,64,new Color("302a29"));
        DrawCircle(center,59,Gold);
        DrawCircle(center,58,Ink);
        DrawCircle(center,56,new Color("171c28"));
        int height = Mathf.RoundToInt(112*Mathf.Clamp((float)value/Mathf.Max(1,maximum),0,1));
        if (height > 0)
        {
            DrawTextureRectRegion(Liquid(tint),new(x-56,99-height,112,height),new(0,112-height,112,height));
            float half = Mathf.Sqrt(height*(112-height));
            if (half > 0) DrawLine(new(x-half,99-height),new(x+half,99-height),new Color(tint).Lightened(.55f),2);
        }
        void Crescent(int current,int capacity,bool barrier)
        {
            if (current<=0) return;
            int fill=Mathf.Clamp(Mathf.CeilToInt(112f*current/Mathf.Max(1,capacity)),4,112);
            DrawTextureRectRegion(WardGlass(barrier),new(x-56,99-fill,112,fill),new(0,112-fill,112,fill));
        }
        if (wards!=null)
        {
            Crescent(wards.Shield,wards.MaxShield,false);
            Crescent(wards.Barrier,wards.MaxBarrier,true);
        }
        DrawArc(center,49,3.55f,4.66f,30,new Color("ffffff59"),3,true);
        DrawArc(center,51,.65f,1.8f,30,new Color("ffffff2a"),2,true);
        for (int i=0;i<12;i++)
        {
            if (stacks!=null && i>=7) continue;
            Vector2 point = center + Vector2.FromAngle(i*Mathf.Tau/12)*63;
            Jewel(point,i%3 == 0 ? 6 : 2,Gold);
            if (i%3 == 0) Jewel(point,3,Ink);
        }
        Caption(x-55,39,110,name,Colors.Wheat,14);
        Caption(x-55,57,110,$"{value} / {maximum}",Colors.White,15);
        if (stacks==null) return;

        // Set the charge stones directly into the upper half of the bezel.
        var lit=stacks.Ready ? Gold : new Color(Ui.Jade);
        int cap=stacks.Rule.Maximum;
        for (int i=0;i<cap;i++)
        {
            float angle=Mathf.Pi*(1+(i+1f)/(cap+1));
            var pos=center+Vector2.FromAngle(angle)*63;
            Jewel(pos,9,Ink);
            Jewel(pos,7,i<stacks.Count ? lit : Bronze);
            Jewel(pos,5,i<stacks.Count ? lit.Lightened(.45f) : new Color("191a23"));
        }
    }

    private static int SlotX(int slot,int manual) => slot==8 ? 239 : slot < manual ? 329+82*slot : 685+82*(slot-manual);

    private static readonly Rect2 EffectsButton = new(HealthX-52,-65,28,28);
    private bool CanToggleEffects => !GetTree().Paused && (Arena?.Run is null or { State: RunState.Active });

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left or MouseButton.Right } click ||
            GetTree().CurrentScene is not GameShell game || GetTree().Paused && game.PickingSlot<0) return;
        var mouse = GetGlobalTransformWithCanvas().AffineInverse()*click.Position;
        if (click.ButtonIndex==MouseButton.Left && CanToggleEffects && EffectsButton.HasPoint(mouse))
        {
            Actor.ConsumeHudClick();
            game.ToggleEffectBars();
            QueueRedraw();
            GetViewport().SetInputAsHandled();
            return;
        }
        var slots = Skills.Slots;
        for (int i=8;i>=0;i--)
        {
            if (i!=8 && i>=slots.Count) continue;
            int x = SlotX(i,slots.ManualCount);
            if (!new Rect2(x,0,78,83).HasPoint(mouse)) continue;
            if (click.ButtonIndex==MouseButton.Right)
            {
                if (!GetTree().Paused && Skills.ToggleAuto(i))
                {
                    if (Arena==null) game.Save();
                    QueueRedraw();
                    GetViewport().SetInputAsHandled();
                }
                return;
            }
            int center = Mathf.RoundToInt((GetGlobalTransformWithCanvas()*new Vector2(x+39,0)).X);
            if (game.PickingSlot==i) return; // Outside click closes the picker.
            game.PickSkill(i,center);
            GetViewport().SetInputAsHandled();
            return;
        }
    }

    private readonly StyleBoxFlat _tooltip = Art.Frame("101721",Ui.Brass);

    private void SkillTooltip(SkillInstance skill, int center, int top)
    {
        var def = skill.Definition;
        var price = Skills.PaymentFor(def);
        string state = Skills.AutoOff(def) ? "Off" : skill.Remaining > 0 ? $"{skill.Remaining:F1}s remaining" :
            Skills.SkeletonStatus(def) ?? Skills.Unavailable(def,price) ?? (skill.Waiting ? "Waiting for target" : "Ready");
        bool expanded=Input.IsKeyPressed(Key.Shift);
        var font=ThemeDB.FallbackFont;
        var lines=new List<(string Text,string Tint,int Size)>();
        int width=0;
        void Add(string value,string tint,int size=14)
        {
            foreach (var paragraph in value.Split('\n'))
            {
                string line="";
                foreach (var word in paragraph.Split(' ',System.StringSplitOptions.RemoveEmptyEntries))
                {
                    string next=line.Length==0 ? word : line+" "+word;
                    if (font.GetStringSize(next,fontSize:size).X>360 && line.Length>0)
                    {
                        lines.Add((line,tint,size));
                        line=word;
                    }
                    else line=next;
                }
                if (line.Length>0) lines.Add((line,tint,size));
            }
        }
        string level=Actor.Gear.Character is {} owner ? $"Lv {owner.SkillLevel(def.Id)}" : $"Rank {skill.Rank}";
        if (skill.Rank>1 && Actor.Gear.Character!=null) level+=$" • Rank {skill.Rank}";
        Add($"{def.Name} • {def.Activation} • {level}",Ui.Brass,16);
        if (def.Activation==Activation.Automatic)
            Add(Skills.AutoOff(def) ? "Right-click to enable" : "Right-click to disable",Ui.Brass,13);
        bool blocked=Skills.Unavailable(def,price)!=null;
        Add(def.RequiredStack==null ? $"{price.Summary(def)} • {state}" : blocked ? "Unavailable" : state,
            blocked ? "ff9381" : Ui.Jade);
        if (expanded && def.RequiredStack==null) Add(def.Description,Ui.Paper);
        Add(Skills.Describe(skill),Ui.Paper);
        Add(Skills.Scaling(def,compact:!expanded),"a2c8ed");
        Add(expanded ? Skills.Sources(skill) : "Shift • Details",Ui.Muted,13);
        foreach (var line in lines)
            width=Mathf.Max(width,Mathf.CeilToInt(font.GetStringSize(line.Text,fontSize:line.Size).X));
        int x=Mathf.Clamp(center-width/2,16,1232-width);
        int y=top-14-lines.Count*19;
        DrawStyleBox(_tooltip,new(x-10,y-8,width+20,lines.Count*19+16));
        foreach (var line in lines)
        {
            DrawString(font,new(x,y+15),line.Text,fontSize:line.Size,modulate:new Color(line.Tint));
            y+=19;
        }
    }

    public override void _Draw()
    {
        var mouse = GetLocalMousePosition();
        var body = Actor.Body;
        var skills = Skills;
        var slots = skills.Slots;
        var run = Arena?.Run;
        if (Arena?.Expedition is { Extracting:true } trip && !GetTree().Paused)
        {
            float seconds=trip.Definition.Exit.Seconds;
            float fraction=Mathf.Clamp(trip.Progress/seconds,0,1);
            DrawRect(new(450,-137,348,54),Ink);
            DrawRect(new(450,-137,348,54),Gold,false,2);
            Caption(450,-113,348,$"Extracting   {Mathf.Max(0,seconds-trip.Progress):0.0}s",Colors.White,19);
            DrawRect(new(464,-103,320,10),Bronze);
            DrawRect(new(464,-103,320*fraction,10),Colors.Aquamarine);
        }
        var hero = Arena == null ? Actor.Gear.Character : null;
        int xp = run?.Experience ?? hero?.Experience ?? 0;
        bool capped = hero?.Level >= Hero.Rules.Cap;
        int required = run?.Required ?? Hero.Rules.Required(hero?.Level ?? 1);
        string level = run != null ? $"RUN LEVEL {run.Level}" : hero != null ? $"LEVEL {hero.Level}" : "Training";
        string progress = run?.Definition.Type==DungeonType.Expedition ? $"EXPEDITION   ·   Zone level {run.Definition.Region.Level}" : capped ? $"{level}   MAX" : $"{level}   {xp} / {required} XP";

        if (Actor.Gear.Character is {} owner && owner.PassivePoints+owner.ClassPoints>0)
            progress+=$"     ◆  {owner.PassivePoints} shared   {owner.ClassPoints} class";
        int picking = (GetTree().CurrentScene as GameShell)?.PickingSlot ?? -1;
        if (picking<0 && GetTree().Paused && (hero != null || run != null))
        {
            DrawStyleBox(_panel,new(0,90,1248,30));
            Caption(0,111,176,$"Health  {body.Health}/{body.Maximum}",Colors.Salmon);
            Caption(176,111,180,$"{skills.Rule.Name}  {skills.Resource.Current}/{skills.Resource.Maximum}",Colors.LightSkyBlue);
            DrawTextureRect(Art.Icon(Art.Glyph(Actor.Gear.Main.Id)),new(558,93,24,24),false);
            for (int i=0; i<slots.Count; i++)
            {
                var rect = new Rect2(602+i*40,93,24,24);
                DrawRect(rect,Ink);
                if (slots[i] is not {} skill) continue;
                DrawTextureRect(Art.Icon(Art.Glyph(skill.Definition.Id)),rect,false);
                if (rect.HasPoint(mouse)) SkillTooltip(skill,(int)rect.GetCenter().X,90);
            }
            Caption(920,111,328,progress,Gold,14);
            return;
        }
        DrawStyleBox(_panel,new(111,-5,1026,117));
        DrawLine(new(170,-3),new(1078,-3),Gold);
        DrawLine(new(170,110),new(1078,110),Bronze);
        Orb(HealthX,"Health",body.Health,body.Maximum,"cf122f");
        Orb(ResourceX,skills.Rule.Name,skills.Resource.Current,skills.Resource.Maximum,skills.Rule.Color,skills.Stacks,body);
        if (run != null || hero != null)
        {
            DrawRect(new(198,89,852,18),Ink);
            if (run?.Definition.Type!=DungeonType.Expedition) DrawRect(new(198,89,capped ? 852 : 852f*xp/required,18),new Color("996120"));
            for (int i=1;i<10;i++) DrawLine(new(198+85.2f*i,89),new(198+85.2f*i,94),Gold);
            Caption(198,103,852,progress,Colors.White,13);
        }
        else Caption(198,103,852,body.Dead ? "Defeated   •   H revive" : "Training",Colors.Wheat);

        if (GameShell.ShowEffects && picking<0 && (run==null || run.State==RunState.Active))
            DrawEffects(mouse);

        if (picking<0 && CanToggleEffects && GetTree().CurrentScene is GameShell)
        {
            bool hover = EffectsButton.HasPoint(mouse);
            var center = EffectsButton.GetCenter();
            var tint = hover ? Colors.Wheat : Gold;
            DrawRect(EffectsButton, Ink);
            DrawRect(EffectsButton, hover ? Gold : Bronze, false, 1);
            DrawLine(center-Vector2.Right*6, center+Vector2.Right*6, tint, 2);
            if (!GameShell.ShowEffects)
                DrawLine(center-Vector2.Down*6, center+Vector2.Down*6, tint, 2);
            if (hover)
            {
                DrawStyleBox(_panel,new(48,-107,200,30));
                Caption(48,-87,200,GameShell.ShowEffects ? "Hide buffs & debuffs" : "Show buffs & debuffs",Colors.Wheat,14);
            }
        }

        void Tile(int x,int glyph,string binding,string detail,float left,float period,bool blocked,bool auto=false)
        {
            DrawStyleBox(_panel,new(x,0,78,83));
            Caption(x,16,78,binding,auto ? Colors.Aquamarine : Colors.Wheat,13);
            if (glyph < 0) { Caption(x,50,78,"—",Colors.SlateGray); return; }
            Rect2 rect = new(x+21,21,36,36);
            DrawRect(rect.Grow(3),Ink);
            DrawRect(rect.Grow(2),auto ? new Color("518782") : Bronze,false);
            DrawTextureRect(Art.Icon(glyph),rect,false);
            if (left > 0 || blocked || body.Dead)
            {
                float fraction = blocked || body.Dead ? 1 : Mathf.Clamp(left / Mathf.Max(.001f,period),0,1);
                DrawRect(new(rect.Position,new Vector2(36,36*fraction)),new Color("040913dc"));
                if (left > 0)
                {
                    DrawLine(new(x+21,59),new(x+21+36*(1-fraction),59),Gold,2);
                    Caption(x,45,78,left>=10 ? $"{Mathf.CeilToInt(left)}" : $"{Mathf.Ceil(left*10)/10:F1}",Colors.White,16);
                }
            }
            Caption(x,76,78,body.Dead ? "Down" : detail,blocked ? Colors.Salmon : Colors.LightSteelBlue,13);
        }
        Jewel(new(670,41),9,Bronze);
        Jewel(new(670,41),5,Gold);
        var weapon = Actor.Gear.Main;
        if (skills.MouseSlot is int mouseSlot && mouseSlot>=0 && slots[mouseSlot] is {} bound)
        {
            var def=bound.Definition;
            bool blocked=skills.Unavailable(def,skills.PaymentFor(def))!=null;
            Tile(239,Art.Glyph(def.Id),GameShell.Binding("attack"),blocked ? "Basic" : def.Name,bound.Remaining,bound.LastCooldown,blocked);
            if (picking<0 && new Rect2(239,0,78,83).HasPoint(mouse)) SkillTooltip(bound,278,-68);
        }
        else Tile(239,Art.Glyph(weapon.Id),GameShell.Binding("attack"),weapon.Name,Arena?.Combat.Remaining ?? 0,Arena?.Combat.Period ?? 0,false);
        for (int i = 0; i < slots.Count; i++)
        {
            bool auto = i >= slots.ManualCount;
            int x = SlotX(i,slots.ManualCount);
            string key = auto ? $"Auto {i-slots.ManualCount+1}" : GameShell.Binding($"skill_{i+1}");
            if (slots[i] is not { } skill) { Tile(x,-1,key,"",0,0,false,auto); continue; }
            var def = skill.Definition;
            var price = skills.PaymentFor(def);
            var reason = skills.Unavailable(def,price);
            bool low = reason != null;
            if (reason=="Not socketed") reason="Socket";
            else if (reason=="Need shield") reason="Shield";
            else if (low && def.RequiredStack!=null) reason="Locked";
            else if (reason!=null && reason.Length>10)
                reason = price.Reserve>0 && skills.Pool(price.Fuel)?.Current>=price.Amount ?
                    $"Keep {price.Reserve}" : price.Label;
            bool off = auto && (!skills.Automatic || skills.AutoOff(def));
            string detail = off ? "Off" : skills.SkeletonStatus(def) ?? (low ? reason! : skill.Waiting ? "Waiting" :
                price.Amount > 0 ? price.Label : skill.Remaining > 0 ? "Recast" : "Ready");
            Tile(x,Art.Glyph(def.Id),key,detail,skill.Remaining,skill.LastCooldown,low || off,auto);
            if (picking<0 && new Rect2(x,0,78,83).HasPoint(mouse)) SkillTooltip(skill,x+39,-68);
        }
        if (picking>=0)
            DrawRect(new(SlotX(picking,slots.ManualCount),0,78,83),Gold,false,3);
    }

    private static readonly Color Positive=new("70e4c2"), Negative=new("ff887b");
    private void DrawEffects(Vector2 mouse)
    {
        _effects.Clear();
        Skills.ActiveEffects(_effects);
        if (_effects.Count==0) return;
        SkillSystem.EffectIcon? hover=null;
        int hoverX=0, top=-10;
        // Leave the center clear for the extraction cast bar.
        for (int side=0;side<2;side++)
        {
            bool harmful=side==1;
            var tint=harmful ? Negative : Positive;
            // Center the first tile on its orb and grow both bars inward.
            int x=(harmful ? ResourceX : HealthX)-18;
            int step=harmful ? -39 : 39;
            // Charge stones reach y=-29 above the resource orb. Wrap away from the HUD.
            const int bottom=-33;
            // Keep untimed icons anchored and append countdowns in the same bar.
            int index=0;
            for (int pass=0;pass<2;pass++)
            {
                bool timed=pass==1;
                foreach (var effect in _effects)
                {
                    if (effect.Harmful!=harmful || (effect.Seconds>0)!=timed) continue;
                    int y=bottom-36-index/8*40;
                    int left=x+index%8*step;
                    index++;
                    var rect=new Rect2(left,y,36,36);
                    bool focused=rect.HasPoint(mouse);
                    DrawRect(rect,Ink);
                    DrawTextureRect(Art.Icon(effect.Glyph),new(left+4,y+4,28,28),false);
                    if (effect.Seconds>0)
                    {
                        DrawRect(new(left+1,y+20,34,15),new Color("070b12ee"));
                        Caption(left,y+33,36,$"{Mathf.Ceil(effect.Seconds*10)/10:0.#}s",Colors.White,12);
                    }
                    if (effect.Count>1)
                    {
                        DrawRect(new(left+16,y,20,15),Ink);
                        Caption(left+16,y+13,20,effect.Count.ToString(),tint,12);
                    }
                    DrawRect(rect,focused ? Colors.White : tint,false,focused ? 2 : 1);
                    if (focused) { hover=effect; hoverX=left+18; }
                    top=Mathf.Min(top,y);
                }
            }
        }
        if (hover is not {} info) return;
        string duration=info.Permanent ? "Permanent" : info.Seconds>0 ? $"{Mathf.Ceil(info.Seconds*10)/10:0.#}s" : info.Until;
        string title=info.Name+(info.Count>1 ? $" ×{info.Count}" : "")+"   ·   "+duration;
        var font=ThemeDB.FallbackFont;
        int width=Mathf.Clamp((int)font.GetStringSize(title,fontSize:16).X+32,340,500);
        int height=(int)font.GetMultilineStringSize(info.Description,HorizontalAlignment.Center,width-24,14).Y+50;
        int start=Mathf.Clamp(hoverX-width/2,60,1188-width);
        int y0=top-height-8;
        DrawStyleBox(_tooltip,new(start,y0,width,height));
        Caption(start,y0+23,width,title,info.Harmful ? Negative : Positive,16);
        DrawMultilineString(font,new(start+12,y0+44),info.Description,HorizontalAlignment.Center,width-24,14,modulate:Colors.White);
    }
}
