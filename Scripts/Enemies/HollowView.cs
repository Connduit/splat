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

    public override void _Draw()
    {
        var warning = new Color(_mob.Special == GuardianAttack.Surge ? "69ddff" : "ff653e");
        foreach (var zone in _mob.Warnings)
        {
            if (zone.Start != zone.End)
            {
                DrawLine(zone.Start, zone.End, new Color(warning, .32f), zone.Radius * 2);
                var edge = (zone.End - zone.Start).Normalized().Orthogonal() * zone.Radius;
                DrawLine(zone.Start + edge, zone.End + edge, warning, 2);
                DrawLine(zone.Start - edge, zone.End - edge, warning, 2);
            }
            DrawCircle(zone.Start, zone.Radius, new Color(warning, .32f));
            DrawArc(zone.Start, zone.Radius, 0, Mathf.Tau, 64, warning, 2, true);
            if (zone.Start != zone.End) DrawCircle(zone.End, zone.Radius, new Color(warning, .32f));
        }
        if (_mob.Striking)
            DrawArc(new(0,-14), 32, _mob.StrikeAngle - .75f, _mob.StrikeAngle + .75f,
                20, new Color("ffc487"), 3, true);
        var bone = new Color("dfd3aa");
        if (_mob.Rank != MonsterRank.Common)
        {
            var color = _mob.Rank == MonsterRank.Rare ? new Color("ffd168") : new Color("86caff");
            DrawString(ThemeDB.FallbackFont, new(-110,-60), _mob.Guardian ?? _mob.Rank.ToString(), HorizontalAlignment.Center, 220, 14, color);
            bone = color;
        }
        var ember = new Color("ff5936");
        var dark = new Color("16101f");
        if (_mob.Chilled) DrawArc(Vector2.Zero, 20, 0, Mathf.Tau, 32, new Color("83dfff"), 3, true);
        if (_mob.WindingUp)
        {
            DrawCircle(Vector2.Zero, 44, new Color("ff3d212a"));
            DrawArc(Vector2.Zero, 44, 0, Mathf.Tau, 64, ember, 2, true);
        }
        DrawSetTransform(Vector2.Zero, 0, new(1,.45f));
        DrawCircle(Vector2.Zero, 18, new Color("080610bc"));
        DrawSetTransform(new(0, -2 * Mathf.Abs(Mathf.Sin(_stride))));
        DrawColoredPolygon([new(-16,0),new(-12,-28),new(12,-28),new(16,0),
            new(6,-6),new(0,0),new(-5,-8)], _mob.Hit ? Colors.White : new Color("38605b"));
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
        DrawRect(new Rect2(-21,-55,42,6), dark);
        DrawRect(new Rect2(-20,-54,40f*_mob.Health.Current/_mob.MaxHealth,4), ember);
    }
}
