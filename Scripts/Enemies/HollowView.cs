using Godot;

public partial class HollowView : Node2D
{
    private Hollow _mob = null!;
    private float _stride;

    public override void _Ready() => _mob = GetParent<Hollow>();

    public override void _Process(double delta)
    {
        _stride += (float)delta * _mob.Velocity.Length() * .12f;
        QueueRedraw();
    }

    internal static Color Tint(IncomingDamage type) => type switch
    {
        IncomingDamage.Fire => new("ff793d"),
        IncomingDamage.Cold => new("66dfff"),
        IncomingDamage.Lightning => new("ffe55c"),
        IncomingDamage.Chaos => new("d68aff"),
        _ => new("ff493b")
    };

    internal static void DrawCrest(CanvasItem canvas, EnemyAbility? special, Color color)
    {
        canvas.DrawSetTransform(new(0,-43));
        switch (special)
        {
            case EnemyAbility.Mortar:
                canvas.DrawColoredPolygon([new(-7,3),new(-5,-8),new(-1,-4),new(3,-13),new(7,1),new(0,6)],color);
                break;
            case EnemyAbility.Bolt:
                canvas.DrawColoredPolygon([new(2,-11),new(-8,0),new(-1,0),new(-3,8),new(8,-4),new(2,-4)],color);
                break;
            case EnemyAbility.IceRing:
                canvas.DrawPolyline([new(-14,5),new(-13,-6),new(-6,0),new(0,-10),new(6,0),new(13,-6),new(14,5)],color,3,true);
                break;
            case EnemyAbility.Miasma:
                for (int i = -1; i <= 1; i++) canvas.DrawCircle(new(i*9,i == 0 ? -5 : 1),4,color);
                break;
            case EnemyAbility.MendPack:
                canvas.DrawLine(new(-8,-1), new(8,-1), color, 5);
                canvas.DrawLine(new(0,-9), new(0,7), color, 5);
                break;
        }
        canvas.DrawSetTransform(Vector2.Zero);
    }

    internal static void DrawWarnings(CanvasItem canvas, WarningZone[] zones, Color warning, Color fill)
    {
        foreach (var zone in zones)
        {
            if (zone.InnerRadius > 0)
            {
                canvas.DrawArc(zone.Start, (zone.InnerRadius + zone.Radius) / 2, 0, Mathf.Tau, 96, fill,
                    zone.Radius - zone.InnerRadius, true);
                canvas.DrawArc(zone.Start, zone.InnerRadius, 0, Mathf.Tau, 64, warning, 2, true);
            }
            else if (zone.Start != zone.End)
            {
                canvas.DrawLine(zone.Start, zone.End, fill, zone.Radius * 2);
                var edge = (zone.End - zone.Start).Normalized().Orthogonal() * zone.Radius;
                canvas.DrawLine(zone.Start + edge, zone.End + edge, warning, 2);
                canvas.DrawLine(zone.Start - edge, zone.End - edge, warning, 2);
            }
            if (zone.InnerRadius == 0) canvas.DrawCircle(zone.Start, zone.Radius, fill);
            canvas.DrawArc(zone.Start, zone.Radius, 0, Mathf.Tau, 64, warning, 2, true);
            if (zone.Start != zone.End) canvas.DrawCircle(zone.End, zone.Radius, fill);
        }
    }

    public override void _Draw()
    {
        var warning = _mob.Special == EnemyAbility.MendPack ? new Color("77f599") : Tint(_mob.SpecialType);
        var fill = new Color(warning, _mob.Pulsing ? .44f : .08f + .19f * _mob.Charge);
        DrawWarnings(this, _mob.Warnings, warning, fill);
        if (_mob.Striking)
            DrawArc(new(0,-14), 32, _mob.StrikeAngle - .75f, _mob.StrikeAngle + .75f,
                20, new Color("ffc487"), 3, true);
        var bone = new Color("dfd3aa");
        if (_mob.Rank != MonsterRank.Common || _mob.Title != null)
        {
            var color = _mob.Rank == MonsterRank.Rare ? new Color("ffd168") : _mob.Rank == MonsterRank.Elite ? new Color("86caff") : warning;
            DrawString(ThemeDB.FallbackFont, new(-110,-64), (_mob.Enraged ? "Enraged " : "") + (_mob.Title ?? _mob.Rank.ToString()), HorizontalAlignment.Center, 220, 14, color);
            bone = color;
        }
        var ember = new Color("ff5936");
        var dark = new Color("16101f");
        if (_mob.Chilled) DrawArc(Vector2.Zero, 20, 0, Mathf.Tau, 32, new Color("83dfff"), 3, true);
        if (_mob.WindingUp)
        {
            DrawCircle(Vector2.Zero, 44, new Color(Tint(_mob.HeavyType), .18f));
            DrawArc(Vector2.Zero, 44, 0, Mathf.Tau, 64, Tint(_mob.HeavyType), 2, true);
        }
        DrawSetTransform(Vector2.Zero, 0, new(1,.45f));
        DrawCircle(Vector2.Zero, 18, new Color("080610bc"));
        DrawSetTransform(new(0, -2 * Mathf.Abs(Mathf.Sin(_stride))));
        DrawColoredPolygon([new(-16,0),new(-12,-28),new(12,-28),new(16,0),
            new(6,-6),new(0,0),new(-5,-8)], _mob.Hit ? Colors.White : _mob.Special != null ? warning.Darkened(.57f) : new Color("38605b"));
        for (int i = 0; i < 3; i++)
            DrawArc(new(0,-29+i*4), 9, .5f, 2.64f, 10, bone, 2);
        DrawCircle(new(0,-34), 11, bone);
        DrawRect(new Rect2(-6,-30,12,9), bone);
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 eye = new(5*side,-33);
            DrawCircle(eye, 4, dark);
            DrawCircle(eye, 2, ember);
            DrawLine(new(13*side,-24),new(20*side,_mob.WindingUp ? -40 : -11), bone, 4);
        }
        DrawCrest(this, _mob.Special, warning);
        if (_mob.Enraged) DrawArc(new(0,-22), 24, 0, Mathf.Tau, 32, ember, 2, true);
        if (_mob.Warnings.Length > 0)
            DrawLine(new(-20,-48), new(-20+40*_mob.Charge,-48), warning, 3);
        DrawRect(new Rect2(-21,-59,42,6), dark);
        DrawRect(new Rect2(-20,-58,40f*_mob.Health.Current/_mob.MaxHealth,4), ember);
    }
}
