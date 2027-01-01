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
        foreach (var field in Combat.Remnants) DrawRemnant(field);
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
        int detailed=0;
        foreach (var shot in Combat.Shots)
        {
            if (!shot.Hostile) continue;
            DrawBolt(shot,detailed++ < GameShell.Effects);
        }
    }

    private static readonly Color Rot=new("b48aff"), Ember=new("ff733c");
    private void DrawRemnant(CombatSystem.Remnant field)
    {
        var center=field.Center;
        float radius=field.Radius;
        var color=field.Burst ? Ember : Rot;
        float progress=Mathf.Min(1,field.Age/field.Delay);
        bool active=progress>=1;
        DrawCircle(center,radius,new Color(color,active ? (field.Burst ? .5f : .24f) : .08f));
        DrawArc(center,radius,0,Mathf.Tau,48,Colors.Black,4);
        DrawArc(center,radius,0,Mathf.Tau,48,color,2);
        if (!active)
        {
            DrawArc(center,radius*progress,0,Mathf.Tau,48,Colors.Ivory,2);
            DrawString(ThemeDB.FallbackFont,center+new Vector2(-60,4),field.Burst ? "VOLATILE" : "DECAY",
                HorizontalAlignment.Center,120,12,Colors.Ivory);
        }
        else if (!field.Burst && !Ui.Reduced)
        {
            for (int i=0;i<7;i++)
            {
                float phase=(field.Age+i*.43f)%1;
                var p=center+Vector2.FromAngle(i*2.4f)*(12+i*6);
                DrawArc(p,2+phase*9,0,Mathf.Tau,16,new Color(color,1-phase),2);
            }
        }
    }

    // Local +X follows flight. The bright ridge marks the simulated impact point.
    private static readonly Vector2[] Outline=[new(10,0),new(-7,-7),new(-4,0),new(-7,7)];
    private static readonly Vector2[] Head=[new(8,0),new(-5,-5),new(-3,0),new(-5,5)];
    private static readonly Vector2[] Facet=[new(6,0),new(-4,-3),new(-2,0)];
    private static readonly Vector2[] Wake=[new(-36,0),new(-3,-5),new(3,0),new(-3,5)];
    private static readonly Color[] Fade=[new("ff362000"),new("ff35149a"),new("ffca7cff"),new("ff35149a")];
    private static readonly Color Rim=new("361221"), Edge=new("ff4934"), Core=new("fff6ce");

    private void DrawBolt(in Projectile shot,bool detailed)
    {
        DrawSetTransform(shot.Position,shot.Direction.Angle());
        var tint=EffectLook.For(shot.Spec.Type).Tint;
        if (detailed)
        {
            if (GameShell.Lighting)
                DrawTextureRect(Art.Halo,new(-24,-18,42,36),false,new Color(Edge,.7f*GameShell.Opacity));
            float travel=Mathf.Max(0,shot.Spec.Range-shot.RangeLeft);
            // Grow the wake from the muzzle and shed sparks along the flight path.
            if (travel>0)
            {
                float angle=shot.Direction.Angle();
                DrawSetTransform(shot.Position,angle,new(Mathf.Min(1,travel/36),1));
                DrawPolygon(Wake,Fade);
                DrawSetTransform(shot.Position,angle);
                if (!Ui.Reduced)
                    for (int i=0;i<2;i++)
                    {
                        float age=(travel+i*13)%26;
                        if (age+6>travel) continue;
                        var point=new Vector2(-6-age,(i==0 ? -1 : 1)*(2+age*.18f));
                        DrawLine(point,point+Vector2.Right*3,new Color(tint,(1-age/26)*GameShell.Opacity),1.5f);
                    }
            }
        }

        // Keep the hostile silhouette readable even with effects disabled.
        DrawLine(new(-19,0),default,Rim,4);
        DrawLine(new(-18,0),default,Edge,2);
        DrawColoredPolygon(Outline,Rim);
        DrawColoredPolygon(Head,Edge);
        DrawColoredPolygon(Facet,tint.Lightened(.45f));
        DrawLine(new(-7,0),new(5,0),Core,2);
        DrawSetTransform(default);
    }
}
