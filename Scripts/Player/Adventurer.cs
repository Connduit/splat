using Godot;

public partial class Adventurer : Node2D
{
    private Player _player = null!;
    private float _stride, _attack, _cast, _hurt, _fall;

    private int _glyph;
    private string? _skill;
    private Vector2 _sweepAim;
    private float _guard, _interact, _period=.19f, _duration=.23f;
    private Motion _gesture;
    private SkillSystem? _skills;
    private float _evadeStart;
    private bool _alternate, _manual;
    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed:true, Echo:false } key && GameShell.Shortcut(key,"interact")) _interact=.3f;
    }

    public override void _Ready()
    {
        _player = GetParent<Player>();
        ZIndex = Depth.Player;
    }

    public void Bind(CombatSystem combat, SkillSystem skills)
    {
        _skills=skills;
        combat.Attacked += () =>
        {
            _alternate = !_alternate;
            _attack = _period = Mathf.Min(combat.Period*.92f,_player.Gear.Main.TwoHanded ? .31f : .2f);
        };
        skills.Sweep += (field,_) => _sweepAim=field.Direction;
        skills.Cast += (def,effect) =>
        {
            bool manual=def.Activation==Activation.Manual;
            if (!manual && (_cast>0 || _attack>0)) return;
            _manual=manual;
            _skill=def.Id;
            _gesture=effect.Kind switch
            {
                EffectKind.Step=>Motion.Move, EffectKind.Shield=>Motion.Block,
                EffectKind.Drain=>Motion.Channel, EffectKind.Summon or EffectKind.Cry=>Motion.Special,
                EffectKind.Trap or EffectKind.Ground=>Motion.Interact,
                _ when def.Tags.HasFlag(SkillTags.Melee)=>Motion.Heavy, _=>Motion.Cast
            };
            if (skills.EvasionRemaining>0) _evadeStart=skills.EvasionRemaining;
            _duration=_gesture==Motion.Channel ? Mathf.Clamp(effect.Duration,.23f,.6f) : .23f;
            if (def.Id=="cleave") _duration=.26f;
            if (def.Id=="flurry") _duration=effect.Interval*3;
            for (int i=0;i<skills.Slots.Count;i++)
                if (skills.Slots[i] is {} slot && slot.Definition.Id==def.Id && slot.LastCooldown>0)
                    _duration=Mathf.Min(_duration,slot.LastCooldown);
            _cast=_duration;
            _glyph=Art.Glyph(def.Id);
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
        _stride += dt;
        _interact=Mathf.Max(0,_interact-dt);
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
        bool special=_cast>0 && _skill is "cleave" or "flurry";
        var aim = special ? _sweepAim : _player.Facing;
        int direction=Poses.Direction(aim);
        bool moving=_player.Velocity.LengthSquared()>=1;
        Motion gait=_player.Velocity.LengthSquared()>40000 ? Motion.Sprint : Motion.Move;
        bool casting=_cast>0 && (_manual || _attack<=0 && !moving);
        float evade=_skills?.EvasionRemaining ?? 0;
        var state=_player.Body.Dead ? Motion.Death : evade>0 ? Motion.Dodge : _player.Body.SpeedFactor==0 ? Motion.Stagger :
            _hurt>0 ? Motion.Hit : _guard>0 ? Motion.Block : casting ? _gesture :
            _attack>0 ? gear.Main.TwoHanded ? Motion.Heavy : Motion.Attack :
            _interact>0 ? Motion.Interact : moving ? gait : Motion.Idle;
        float strike=Mathf.Sin(Mathf.Pi*_attack/_period);
        float lift=_manual || casting ? Mathf.Sin(Mathf.Pi*_cast/_duration) : 0;
        float elapsed=state switch {
            Motion.Dodge=>_evadeStart-evade, Motion.Hit=>.13f-_hurt, Motion.Block when _guard>0=>.19f-_guard,
            Motion.Idle or Motion.Move or Motion.Sprint or Motion.Stagger=>_stride,
            _ when casting=>_duration-_cast, Motion.Interact=>.3f-_interact,
            _=>_period-_attack
        };
        // Preserve the walking cadence while hands follow attack and cast recovery.
        int frame=moving && state is Motion.Attack or Motion.Heavy or Motion.Cast or Motion.Channel
            ? Poses.Hero[gait].Sample(_stride)
            : Poses.Hero[state].Sample(elapsed);
        float side = aim.X < 0 ? -1 : 1;
        Poses.Shadow(this,default,20);
        var pivot = -aim * (_hurt * 36);
        float angle = side * (_fall * 1.5f + (state switch {
            Motion.Dodge=>.52f*Mathf.Sin(Mathf.Pi*evade/Mathf.Max(.01f,_evadeStart)), Motion.Heavy=>.16f*(casting ? lift : strike),
            Motion.Interact=>.12f, Motion.Stagger=>-.18f, Motion.Special=>-.15f*lift, _=>0
        }));
        bool alternate=_alternate;
        if (special && state==Motion.Heavy && !Ui.Reduced)
        {
            float t=1-_cast/_duration;
            if (_skill=="cleave")
            {
                aim=aim.Rotated(-1.1f+2.2f*Mathf.Min(1,t*1.55f));
                pivot+=_sweepAim*lift*7;
                angle+=side*lift*(t-.4f)*.7f;
                alternate=true;
            }
            else
            {
                int beat=(int)(t*3);
                lift=Mathf.Sin(Mathf.Pi*(t*3-beat));
                alternate=beat!=1;
                aim=aim.Rotated(beat==2 ? 0 : alternate ? -.24f : .24f);
                pivot+=aim*lift*(beat==2 ? 10 : 6);
                angle=side*lift*(alternate ? .17f : -.17f);
            }
        }
        var tint = Poses.Flash(_hurt>.04f,Colors.White,new Color(2,1,1));
        Paint(this,gear,gear.Character?.Style ?? Plain,direction,frame,aim,pivot,angle,tint,1,casting && state==Motion.Heavy ? lift : strike,
            state==Motion.Block ? Mathf.Max(_guard/.19f,lift) : 0,
            state==Motion.Interact ? -.55f : lift,alternate);
        if (_player.Body.Dead) return;
        if (_guard>0 || _player.Body.Barrier>0)
            DrawArc(new(0,-25),37,aim.Angle()-.95f,aim.Angle()+.95f,15,Colors.Aquamarine,3);
        if (!special && _cast > 0 && GameShell.Effects>0) DrawTextureRect(Art.Icon(_glyph), new Rect2(aim * 28 + new Vector2(-16, -42), new(32, 32)), false, new Color(1, 1, 1, _cast * 4));
        DrawLine(_player.Facing * 27, _player.Facing * 37, new Color("ffd481"), 3);
    }

    private static Color Finish(Item item,string id)
    {
        if (item.Definition.Id==id)
        {
            switch (item.Kind)
            {
                case "Curse": return new("d084ee");
                case "Set": return new("93ffbb");
                case "Unique": case "Relic": return new("ffda96");
            }
        }
        if (id.Contains('/'))
            foreach (var d in ItemCatalog.Items)
                if (d.Id==id) return d.RequiredLevel==5 ? new("ffbe77") : new("8cd8ff");
        return Colors.White;
    }

    private static readonly Appearance Plain=new();
    private static readonly Color[] Dyes=[Colors.White,new("ffa581"),new("82edcf"),new("dca5ff")];
    private static readonly Color[] Skin=[Colors.White,new("ffcf99"),new("cf895f"),new("915641")];
    private static readonly Color[] Hair=[new("392838"),new("af4932"),new("efc278"),new("dcdfea")];

    internal static void Paint(CanvasItem canvas,Loadout gear,Appearance style,int direction,int frame,
        Vector2 aim,Vector2 pivot,float angle,Color tint,float scale,float strike=0,float brace=0,float lift=0,bool alternate=false)
    {
        float side=aim.X<0 ? -1 : 1;
        canvas.DrawSetTransform(pivot,angle,Vector2.One*scale);
        var source = Art.HeroFrame(gear.Character?.Class,direction,frame);
        float width=64+style.Body*3;
        Rect2 dest = new(-width/2,-68,width,80);
        float bob = frame==0 ? 2 : 0;
        bool behind=direction==2;
        var gloves=style.Resolve(gear,GearSlot.Gloves);
        var leather=gloves!=null && gear.Worn(GearSlot.Gloves) is {} worn
            ? Finish(worn,gloves)*Dyes[style.Trim]*new Color("c27b45")
            : new Color("8895ab");
        bool dual=gear.Worn(GearSlot.Off)?.Definition.Weapon!=null;
        void Hand(bool main)
        {
            var slot=main ? GearSlot.Main : GearSlot.Off;
            var item=gear.Worn(slot);
            if (!main && item==null) return;
            string id=style.Resolve(gear,slot) ?? "fists";
            var relic=Relic.For(id);
            float sign=main ? side : -side;
            float power=!dual ? main ? strike : 0 : main==alternate ? strike : 0;
            var (turn,reach)=relic.Gesture(power,lift,brace);
            var origin=Poses.Hand(sign*width/64,bob,0);
            var hand=origin+aim*reach-new Vector2(0,lift*12);
            float rotation=sign*(.28f+turn);
            if (relic.Grip is Grip.Draw or Grip.Shoot)
                rotation=Mathf.LerpAngle(0,new Vector2(aim.X*sign,aim.Y).Angle(),power)*sign;
            if (relic.Grip is Grip.Stab or Grip.Thrust)
                rotation=Mathf.LerpAngle(sign*.28f,aim.Angle()+Mathf.Pi/2,power);
            if (relic.Grip is Grip.Slash or Grip.Sweep or Grip.Chop or Grip.Crush)
                rotation+=Mathf.Asin(Mathf.Clamp(aim.Y,-1,1))*sign*power*.75f;
            if (relic.Grip==Grip.Knot)
            {
                var blade=Relic.For(style.Resolve(gear,GearSlot.Main) ?? "sword");
                var swing=blade.Gesture(strike,lift,brace);
                hand=Poses.Hand(side*width/64,bob,0)+aim*swing.Reach-new Vector2(0,lift*12);
                rotation=side*(.28f+swing.Turn);
            }
            if (relic.Grip==Grip.Back) { hand=new(-14,-29+bob); rotation=-.34f; }
            else if (relic.Grip!=Grip.Knot)
            {
                canvas.DrawLine(origin,hand,new Color("100f1c")*tint,9);
                canvas.DrawLine(origin,hand,new Color("515470")*tint,5);
            }
            canvas.DrawSetTransform(pivot+hand.Rotated(angle)*scale,angle+rotation,new(sign*scale,scale));
            if (relic.Cell>=0 && item!=null)
            {
                var finish=Finish(item,id)*tint*Dyes[style.Trim];
                canvas.DrawTextureRectRegion(Art.Armory,new(-32,-52,64,80),
                    new(relic.Cell%8*32,relic.Cell/8*40,32,40),finish);
                if (relic.Grip is Grip.Draw or Grip.Shoot)
                {
                    float h=relic.Grip==Grip.Draw ? 26 : 20;
                    float draw=relic.Grip==Grip.Draw ? 12*power : 7*(1-power);
                    canvas.DrawPolyline([new(-14,-h),new(-14-draw,0),new(-14,h)],finish,1.5f);
                    canvas.DrawLine(new(-14-draw,0),new(23-draw,0),new Color("ffd481")*tint,2);
                    canvas.DrawColoredPolygon([new(26-draw,0),new(18-draw,-4),new(18-draw,4)],finish);
                }
                if (id.Contains('/') || item.Kind!="" && item.Definition.Id==id)
                    canvas.DrawPolyline([new(-5,-9),new(0,-14),new(5,-9)],finish,3);
            }
            if (relic.Grip is not (Grip.Back or Grip.Knot))
            {
                canvas.DrawRect(new(-4,-4,8,8),new Color("100f1c")*tint);
                canvas.DrawRect(new(-3,-3,6,5),leather*tint);
                if (item?.Definition.Weapon?.TwoHanded==true && relic.Grip is not (Grip.Draw or Grip.Shoot))
                    canvas.DrawRect(new(-4,5,8,5),new Color("8895ab")*tint);
            }
            canvas.DrawSetTransform(pivot,angle,Vector2.One*scale);
        }
        void Tile(int row,Color color) => canvas.DrawTextureRectRegion(Art.Wardrobe,dest,
            new(frame*32,row*160+direction*40,32,40),tint*color);
        void Layer(GearSlot slot,int row)
        {
            if (style.Resolve(gear,slot) is not {} id || gear.Worn(slot) is not {} item) return;
            var finish=Finish(item,id);
            Tile(row,finish*Dyes[slot==GearSlot.Chest ? style.Dye : style.Trim]);
            if (slot is GearSlot.Chest or GearSlot.Helmet && (id.Contains('/') || item.Kind!="" && id==item.Definition.Id))
            {
                float y=(slot==GearSlot.Chest ? -25 : -50)+bob;
                float tip=item.Kind=="Curse" ? 6 : -6;
                canvas.DrawPolyline([new(-9,y),new(-5,y+tip),new(0,y),new(5,y+tip),new(9,y)],finish*tint,2);
            }
        }
        var accessory=Relic.For(style.Resolve(gear,GearSlot.Off) ?? "").Grip;
        bool quiver=accessory==Grip.Back;
        if (behind) Hand(true);
        if (quiver ? !behind : accessory==Grip.Knot ? behind : direction!=0) Hand(false);
        bool helmet=style.Resolve(gear,GearSlot.Helmet)!=null;
        bool custom=gear.Worn(GearSlot.Helmet)!=null || style.Skin+style.Hair+style.Beard+style.Face>0;
        if (helmet || custom) Tile(8+(int)source.Position.Y/160,Dyes[style.Palette]);
        else canvas.DrawTextureRectRegion(Art.Heroes,dest,source,tint*Dyes[style.Palette]);
        Layer(GearSlot.Boots,5);
        Layer(GearSlot.Chest,Poses.Torso(style.Resolve(gear,GearSlot.Chest)));
        Layer(GearSlot.Gloves,4);
        Layer(GearSlot.Belt,7);
        if (helmet) Layer(GearSlot.Helmet,3);
        else if (custom)
        {
            Tile(14,style.Skin==0 ? new Color("49435b") : Skin[style.Skin]);
            if (style.Hair>0) Tile(14+style.Hair,Hair[style.Color]);
            if (style.Face>0) Tile(20+style.Face,Colors.White);
            if (style.Beard>0) Tile(17+style.Beard,Hair[style.Color]);
        }
        if (!behind)
        {
            if (style.Jewel>0) Tile(6,Dyes[style.Jewel]);
            Layer(GearSlot.Amulet,6);
        }
        if (quiver ? behind : accessory!=Grip.Knot && direction==0) Hand(false);
        if (!behind) Hand(true);
        if (!behind && accessory==Grip.Knot) Hand(false);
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
