using Godot;

public partial class ThreatView : Node2D
{
    public CombatSystem Combat = null!;
    public Player Actor = null!;
    private float _pain;

    public override void _Ready()
    {
        ZIndex = Depth.Danger;
        Combat.Windup += () => Sound.Play(Cue.Warning);
        Combat.HitResolved += (hit, _) =>
        {
            if (hit.Target == 0 && hit.Amount > 0) _pain = .18f;
        };
    }

    public override void _Process(double delta)
    {
        if (_pain > 0)
        {
            _pain = Mathf.Max(0, _pain - (float)delta);
            if (GetViewport().GetCamera2D() is { } camera)
                camera.Offset = Vector2.FromAngle(_pain * 120) * (30 * _pain * GameShell.Shake);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var danger = new Color("ff5348");
        if (_pain>0) DrawArc(Actor.Position,17,0,Mathf.Tau,32,danger,4);
        foreach (var warning in Combat.Warnings)
        {
            var p = warning.Target;
            float progress = 1 - warning.Left / warning.Duration;
            if (warning.Move is Pattern.Fan or Pattern.Bolt)
            {
                int count = warning.Move == Pattern.Fan ? 2 : 0;
                for (int i = -count; i <= count; i++)
                {
                    var ray = warning.Origin.DirectionTo(p).Rotated(i * .33f) * 540;
                    DrawLine(warning.Origin,warning.Origin+ray,Colors.Black,5);
                    DrawLine(warning.Origin, warning.Origin + ray, new Color(danger, .5f), 2);
                    DrawLine(warning.Origin, warning.Origin + ray * progress, danger, 3);
                }
                continue;
            }
            if (warning.Move==Pattern.Rush)
            {
                var path=warning.Origin.DirectionTo(p);
                var edge=p-path*warning.Radius;
                if (warning.Origin.DistanceTo(p)>warning.Radius)
                    DrawDashedLine(warning.Origin,edge,Colors.Wheat,2,9);
            }
            for (int i=0;i<4;i++)
            {
                var axis=Vector2.FromAngle(i*Mathf.Pi/2);
                DrawLine(p+axis*(warning.Radius+6),p+axis*(warning.Radius-6),Colors.White,2);
            }
            DrawCircle(p, warning.Radius, new Color(danger, .075f));
            DrawArc(p, warning.Radius, 0, Mathf.Tau, 48, Colors.Black, 6);
            DrawArc(p, warning.Radius, 0, Mathf.Tau, 48, danger, 3);
            DrawArc(p, warning.Radius * progress, 0, Mathf.Tau, 48, Colors.LightYellow, 2);
            DrawLine(p - Vector2.Down * 14, p + Vector2.Down * 3, Colors.White, 5);
            DrawCircle(p + Vector2.Down * 11, 3, Colors.White);
        }
        foreach (var shot in Combat.Shots)
        {
            if (!shot.Hostile) continue;
            var p = shot.Position;
            DrawLine(p, p - shot.Direction * 24, danger, 5);
            DrawRect(new Rect2(p - Vector2.One * 8, Vector2.One * 16), danger);
            DrawRect(new Rect2(p - Vector2.One * 8, Vector2.One * 16), Colors.White, false, 2);
        }
    }
}
