using Godot;

public partial class Adventurer : Node2D
{
    private Player _player = null!;
    private float _stride, _attack, _cast, _hurt, _fall;

    public override void _Ready()
    {
        _player = GetParent<Player>();
        ZIndex = 7;
    }

    public void Bind(CombatSystem combat, SkillSystem skills)
    {
        combat.Attacked += () => _attack = .19f;
        skills.Cast += () => _cast = .23f;
        combat.HitResolved += (hit, _) =>
        {
            if (hit.Target == 0 && hit.Amount > 0) _hurt = .13f;
        };
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _stride += dt * (_player.Velocity.Length() > 200 ? 11 : 7);
        _attack = Mathf.Max(0, _attack - dt);
        _cast = Mathf.Max(0, _cast - dt);
        _hurt = Mathf.Max(0, _hurt - dt);
        _fall = _player.Body.Dead ? Mathf.Min(1, _fall + dt * 4) : 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var gear = _player.Gear;
        var aim = _player.Facing;
        int direction = Mathf.Abs(aim.X) > Mathf.Abs(aim.Y) ? (aim.X > 0 ? 1 : 3) : (aim.Y > 0 ? 0 : 2);
        int frame = _player.Velocity.LengthSquared() < 1 ? ((int)(_stride / 4) % 2) : (int)_stride % 4;
        float side = aim.X < 0 ? -1 : 1;
        DrawSetTransform(default, 0, new(1, .42f));
        DrawCircle(default, 20, new Color("080618ae"));
        var pivot = _player.Dodging ? aim * 6 : -aim * (_hurt * 36);
        float angle = side * (_player.Dodging ? .68f : _fall * 1.5f);
        DrawSetTransform(pivot, angle);
        var tint = GameShell.Flashes && _hurt > .04f ? new Color(2, 1, 1) : Colors.White;
        DrawTextureRectRegion(Art.Actors, new(-32, -68, 64, 80), new(frame * 32, direction * 40, 32, 40), tint);
        float bob = frame == 0 ? 2 : 0;
        void Wear(GearSlot slot, int x, int y, int size)
        {
            if (gear.Worn(slot) is not { } item) return;
            DrawTextureRect(Art.Icon(Art.Glyph(item.Definition.Id)), new(x - size / 2, y + bob - size / 2, size, size), false);
        }
        Wear(GearSlot.Chest, 0, -23, 23);
        Wear(GearSlot.Helmet, 0, -41, 28);
        Wear(GearSlot.Amulet, 0, -24, 12);
        Wear(GearSlot.Off, (int)(-side * 17), -19, 23);
        if (gear.Main.Category != WeaponCategory.Unarmed)
        {
            float swing = _attack > 0 ? 1 - _attack / .19f : 0;
            float extension = Mathf.Sin(swing * Mathf.Pi);
            var hand = new Vector2(side * 17, -21 + bob) + aim * (12 * extension);
            bool melee = gear.Main.Behavior == AttackBehavior.Arc;
            DrawSetTransform(pivot + hand.Rotated(angle), angle + side * (melee ? extension * 1.4f : -extension * .28f), new(side, 1));
            float size = gear.Main.Category == WeaponCategory.Dagger ? 22 : 36;
            DrawTextureRect(Art.Icon(Art.Glyph(gear.Main.Id)), new(-size / 2, -size / 2, size, size), false);
        }
        DrawSetTransform(default);
        if (_cast > 0) DrawTextureRect(Art.Icon(23), new Rect2(aim * 28 + new Vector2(-16, -42), new(32, 32)), false, new Color(1, 1, 1, _cast * 4));
        if (_player.Dodging) DrawLine(-_player.Velocity.Normalized() * 36, default, Colors.Aquamarine, 4);
        DrawLine(aim * 27, aim * 37, new Color("ffd481"), 3);
    }
}
