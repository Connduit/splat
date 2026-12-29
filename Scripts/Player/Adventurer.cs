using Godot;

public partial class Adventurer : Node2D
{
    private Player _player = null!;
    private float _stride, _attack, _cast, _hurt, _fall;

    private int _glyph;
    private float _guard;

    public override void _Ready()
    {
        _player = GetParent<Player>();
        ZIndex = Depth.Player;
    }

    public void Bind(CombatSystem combat, SkillSystem skills)
    {
        combat.Attacked += () => _attack = .19f;
        skills.Cast += (def,_) =>
        {
            if (def.Tags.HasFlag(SkillTags.Melee)) _attack = .19f;
            if (def.Activation==Activation.Manual || _cast<=0)
            {
                _cast = .23f;
                _glyph = Art.Glyph(def.Id);
            }
        };
        combat.HitResolved += (hit, _) =>
        {
            if (hit.Target!=0) return;
            if (_player.Body.Shield>0 || _player.Body.Barrier>0 || hit.Amount==0) _guard=.19f;
            if (hit.Amount>0) _hurt=.13f;
        };
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _stride += dt * (_player.Velocity.Length() > 200 ? 11 : 7);
        _attack = Mathf.Max(0, _attack - dt);
        _cast = Mathf.Max(0, _cast - dt);
        _guard = Mathf.Max(0,_guard-dt);
        _hurt = Mathf.Max(0, _hurt - dt);
        _fall = _player.Body.Dead ? Mathf.Min(1, _fall + dt * 4) : 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var gear = _player.Gear;
        var aim = _player.Facing;
        int direction=Poses.Direction(aim);
        bool moving=_player.Velocity.LengthSquared()>=1;
        var state=_player.Body.Dead ? Motion.Death : _hurt>0 ? Motion.Hit : _guard>0 ? Motion.Block :
            _attack>0 ? Motion.Attack : _cast>0 ? Motion.Cast : moving ? Motion.Move : Motion.Idle;
        float elapsed=state switch {
            Motion.Hit=>.13f-_hurt, Motion.Block=>.19f-_guard, Motion.Attack=>.19f-_attack,
            Motion.Cast=>.23f-_cast, _=>_stride/7
        };
        int frame=Poses.Hero[state].Sample(elapsed);
        float side = aim.X < 0 ? -1 : 1;
        Poses.Shadow(this,default,20);
        var pivot = -aim * (_hurt * 36);
        float angle = side * _fall * 1.5f;
        DrawSetTransform(pivot, angle);
        var tint = Poses.Flash(_hurt>.04f,Colors.White,new Color(2,1,1));
        Paint(this,gear,gear.Character?.Style ?? Plain,direction,frame,aim,pivot,angle,tint,1,_attack,_guard,_cast);
        if (_player.Body.Dead) return;
        if (_guard>0 || _player.Body.Barrier>0)
            DrawArc(new(0,-25),37,aim.Angle()-.95f,aim.Angle()+.95f,15,Colors.Aquamarine,3);
        if (_cast > 0 && GameShell.Effects>0) DrawTextureRect(Art.Icon(_glyph), new Rect2(aim * 28 + new Vector2(-16, -42), new(32, 32)), false, new Color(1, 1, 1, _cast * 4));
        DrawLine(aim * 27, aim * 37, new Color("ffd481"), 3);
    }

    // Variant art shares a silhouette with the root until the next atlas pass.
    private static Color Finish(string id)
    {
        if (!id.Contains('/')) return Colors.White;
        foreach (var d in ItemCatalog.Items)
            if (d.Id==id) return d.RequiredLevel==5 ? new Color("ffbe77") : new Color("8cd8ff");
        return Colors.White;
    }

    private static readonly Appearance Plain=new();
    private static readonly Color[] Dyes=[Colors.White,new("ffa581"),new("82edcf"),new("dca5ff")];
    private static readonly Color[] Skin=[Colors.White,new("ffcf99"),new("cf895f"),new("915641")];
    private static readonly Color[] Hair=[new("392838"),new("af4932"),new("efc278"),new("dcdfea")];

    // Temporary pixel accents over the class atlas until the modular heads arrive.
    private static void Detail(CanvasItem canvas,Appearance style,int direction,float bob,Color tint)
    {
        int x=direction==1 ? 4 : direction==3 ? -4 : 0;
        var hair=Hair[style.Color];
        void Chip(int dx,int y,int w,int h,Color color) =>
            canvas.DrawRect(new(x+dx,y+bob,w,h),color*tint);
        if (style.Hair>0)
        {
            Chip(-11,-53,22,6,hair);
            Chip(-13,-49,4,style.Hair*5,hair);
            Chip(9,-49,4,style.Hair*5,hair);
            if (direction==2) Chip(-10,-48,20,style.Hair*5,hair);
        }
        if (direction!=2)
        {
            if (style.Skin>0)
            {
                Chip(-8,-46,16,12,Skin[style.Skin]);
                Chip(-6,-42,3,3,Colors.Black);
                Chip(3,-42,3,3,Colors.Black);
            }
            if (style.Face>0) Chip(-5,-44,2,style.Face*3,new("ad4739"));
            if (style.Beard>0) Chip(-6,-36,12,style.Beard*3,hair);
            if (style.Jewel>0) Chip(-3,-27,6,6,Dyes[style.Jewel]);
        }
    }

    internal static void Paint(CanvasItem canvas,Loadout gear,Appearance style,int direction,int frame,
        Vector2 aim,Vector2 pivot,float angle,Color tint,float scale,float _attack=0,float _guard=0,float _cast=0)
    {
        float side=aim.X<0 ? -1 : 1;
        canvas.DrawSetTransform(pivot,angle,Vector2.One*scale);
        var source = Art.HeroFrame(gear.Character?.Class,direction,frame);
        float width=64+style.Body*3;
        Rect2 dest = new(-width/2,-68,width,80);
        float bob = frame==0 ? 2 : 0;
        void Hand(bool main)
        {
            var slot = main ? GearSlot.Main : GearSlot.Off;
            if (gear.Worn(slot) is not {} item) return;
            var weapon = item.Definition.Weapon;
            float reach = Mathf.Sin(Mathf.Pi*_attack/.19f);
            float sign = main ? side : -side;
            float motion = weapon?.Behavior==AttackBehavior.Arc ? reach : -reach*.18f;
            var hand = Poses.Hand(sign,bob,_cast) + aim*(main ? reach*14 : _guard*50);
            float rotation = angle + sign*motion;
            canvas.DrawSetTransform(pivot+hand.Rotated(angle)*scale,rotation,new(sign*scale,scale));
            float size = weapon?.Category switch { WeaponCategory.Dagger => 26, null => 30, _ => 42 };
            var grip = weapon?.Category is WeaponCategory.Sword or WeaponCategory.Dagger or WeaponCategory.Staff ?
                new Vector2(.23f,.77f) : new Vector2(.5f,.5f);
            var id=style.Resolve(gear,slot) ?? item.Definition.Id;
            canvas.DrawTextureRect(Art.Icon(Art.Glyph(id)),new Rect2(-size*grip,Vector2.One*size),false,tint*Finish(id));
            canvas.DrawSetTransform(pivot,angle,Vector2.One*scale);
        }
        void Layer(GearSlot slot,int row)
        {
            if (style.Resolve(gear,slot) is not {} id) return;
            canvas.DrawTextureRectRegion(Art.Wardrobe,dest,new(frame*32,row*160+direction*40,32,40),tint*Finish(id)*Dyes[slot==GearSlot.Chest ? style.Dye : style.Trim]);
        }
        bool behind = direction==2;
        if (behind) Hand(true);
        if (direction!=0) Hand(false);
        canvas.DrawTextureRectRegion(Art.Heroes,dest,source,tint*Dyes[style.Palette]);
        Detail(canvas,style,direction,bob,tint);
        Layer(GearSlot.Boots,5);
        Layer(GearSlot.Chest,Poses.Torso(style.Resolve(gear,GearSlot.Chest)));
        Layer(GearSlot.Helmet,3);
        Layer(GearSlot.Gloves,4);
        Layer(GearSlot.Belt,7);
        if (!behind) Layer(GearSlot.Amulet,6);
        if (direction==0) Hand(false);
        if (!behind) Hand(true);
        canvas.DrawSetTransform(default);
    }
}

public partial class Portrait : Control
{
    internal Loadout Gear=null!;
    internal Appearance Style=null!;
    internal float Zoom;
    internal int Direction;
    private int _frame;
    public override void _Process(double delta)
    {
        int frame=Poses.Hero[Motion.Idle].Sample(Time.GetTicksMsec()*.001f);
        if (_frame!=frame) { _frame=frame; QueueRedraw(); }
    }
    public override void _Draw() => Adventurer.Paint(this,Gear,Style,Direction,_frame,
        Vector2.Down.Rotated(-Direction*Mathf.Pi/2),default,0,Colors.White,Zoom);
    internal static Portrait Add(Control parent,Loadout gear,Appearance style,int x,int y,float zoom)
    {
        var view=new Portrait { Gear=gear, Style=style, Position=new(x,y), Zoom=zoom,
            TextureFilter=TextureFilterEnum.Nearest,MouseFilter=MouseFilterEnum.Ignore };
        parent.AddChild(view);
        return view;
    }
}
