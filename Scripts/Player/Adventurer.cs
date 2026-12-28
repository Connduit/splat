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
        ZIndex = 7;
    }

    public void Bind(CombatSystem combat, SkillSystem skills)
    {
        combat.Attacked += () => _attack = .19f;
        skills.Cast += () =>
        {
            foreach (var def in SkillCatalog.All)
            {
                if (def.Name != skills.LastCast) continue;
                if (def.Tags.HasFlag(SkillTags.Melee)) _attack = .19f;
                if (def.Activation==Activation.Manual || _cast<=0)
                {
                    _cast = .23f;
                    _glyph = Art.Glyph(def.Id);
                }
                break;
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
        int direction = Mathf.Abs(aim.X) > Mathf.Abs(aim.Y) ? (aim.X > 0 ? 1 : 3) : (aim.Y > 0 ? 0 : 2);
        int frame = _player.Velocity.LengthSquared() < 1 ? ((int)(_stride / 4) % 2)*2 : (int)_stride % 4;
        float side = aim.X < 0 ? -1 : 1;
        DrawSetTransform(default, 0, new(1, .42f));
        DrawCircle(default, 20, new Color("080618ae"));
        var pivot = -aim * (_hurt * 36);
        float angle = side * _fall * 1.5f;
        DrawSetTransform(pivot, angle);
        var tint = GameShell.Flashes && _hurt > .04f ? new Color(2, 1, 1) : Colors.White;
        var source = Art.HeroFrame(gear.Character?.Class,direction,frame);
        Rect2 dest = new(-32,-68,64,80);
        float bob = frame==0 ? 2 : 0;
        void Hand(bool main)
        {
            var slot = main ? GearSlot.Main : GearSlot.Off;
            if (gear.Worn(slot) is not {} item) return;
            var weapon = item.Definition.Weapon;
            float reach = Mathf.Sin(Mathf.Pi*_attack/.19f);
            float sign = main ? side : -side;
            float motion = weapon?.Behavior==AttackBehavior.Arc ? reach : -reach*.18f;
            var hand = new Vector2(sign*18,-18+bob-_cast*25) + aim*(main ? reach*14 : _guard*50);
            float rotation = angle + sign*motion;
            DrawSetTransform(pivot+hand.Rotated(angle),rotation,new(sign,1));
            float size = weapon?.Category switch { WeaponCategory.Dagger => 26, null => 30, _ => 42 };
            var grip = weapon?.Category is WeaponCategory.Sword or WeaponCategory.Dagger or WeaponCategory.Staff ?
                new Vector2(.23f,.77f) : new Vector2(.5f,.5f);
            DrawTextureRect(Art.Icon(Art.Glyph(item.Definition.Id)),new Rect2(-size*grip,Vector2.One*size),false,tint);
            DrawSetTransform(pivot,angle);
        }
        void Layer(GearSlot slot,int row)
        {
            if (gear.Worn(slot)==null) return;
            DrawTextureRectRegion(Art.Wardrobe,dest,new(frame*32,row*160+direction*40,32,40),tint);
        }
        bool behind = direction==2;
        if (behind) Hand(true);
        if (direction!=0) Hand(false);
        DrawTextureRectRegion(Art.Heroes,dest,source,tint);
        Layer(GearSlot.Boots,5);
        Layer(GearSlot.Chest,gear.Worn(GearSlot.Chest)?.Definition.Id switch { "heavy"=>2,"medium"=>1,_=>0 });
        Layer(GearSlot.Helmet,3);
        Layer(GearSlot.Gloves,4);
        Layer(GearSlot.Belt,7);
        if (!behind) Layer(GearSlot.Amulet,6);
        if (direction==0) Hand(false);
        if (!behind) Hand(true);
        DrawSetTransform(default);
        if (_player.Body.Dead) return;
        if (_guard>0 || _player.Body.Barrier>0)
            DrawArc(new(0,-25),37,aim.Angle()-.95f,aim.Angle()+.95f,15,Colors.Aquamarine,3);
        if (_cast > 0 && GameShell.Effects>0) DrawTextureRect(Art.Icon(_glyph), new Rect2(aim * 28 + new Vector2(-16, -42), new(32, 32)), false, new Color(1, 1, 1, _cast * 4));
        DrawLine(aim * 27, aim * 37, new Color("ffd481"), 3);
    }
}
