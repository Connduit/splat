using Godot;

public partial class EnemyArena
{
    private readonly Node2D _field = new() { ZIndex = 3 };
    private Vector2 _mark;
    private float _nextPulse = 7;
    private const float WarningTime = 1.6f;
    private float Radius => (Run!.Definition.Region == Province.Woods ? 96 : 76)+(Simulation.Challenge?.Has("wide")==true ? 22 : 0);

    internal void Pulse(float delta, Vector2 target)
    {
        if (Run == null) return;
        if (Run.AtLanding || Expedition != null && (Expedition.Current?.Template.Kind is not
            (RoomKind.Combat or RoomKind.Elite or RoomKind.Final) || Expedition.Remaining == 0))
        {
            if (_nextPulse <= WarningTime) _field.QueueRedraw();
            _nextPulse = 7;
            return;
        }
        float before = _nextPulse;
        _nextPulse -= delta;
        if (_nextPulse > WarningTime) return;
        if (before > WarningTime)
        {
            _mark = target;
            Sound.Play(Cue.Warning);
        }
        _field.QueueRedraw();
        if (_nextPulse > 0) return;
        var region = Run.Definition.Region;
        if (target.DistanceTo(_mark) <= Radius)
            {
            var plan=Simulation.Challenge;
            var element=plan?.Has("arcane")==true ? DamageType.Arcane : plan?.Has("fire")==true ? DamageType.Fire : region.Element;
            Combat.Hazard(element,plan?.Has("fire")==true ? 26 : region==Province.Depths ? 22 : 14,target);
        }
        _feedback.Ring(_mark, Radius, new Color(region.Tint));
        _nextPulse = (region == Province.Crypt ? 12 : 9) - Mathf.Min(3, Run.FloorsCleared * .2f);
        if (Simulation.Challenge?.Has("arcane")==true) _nextPulse*=.75f;
    }

    private void DrawField()
    {
        if (Simulation.Siege)
        {
            _field.DrawCircle(default, 36, new Color("171320"));
            _field.DrawArc(default, 36, 0, Mathf.Tau, 32, Colors.Gold, 3);
            _field.DrawCircle(new(0, 13), 5, Colors.Wheat);
            _field.DrawCircle(new(0, -16), 4, Colors.Gold);
            _field.DrawColoredPolygon([new(-18, 11), new(-12, 2), new(-10, -10), new(-5, -15), new(5, -15), new(10, -10), new(12, 2), new(18, 11)], new Color("d79542"));
            _field.DrawLine(new(-18, 11), new(18, 11), Colors.Wheat, 3);
        }
        if (_nextPulse > WarningTime) return;
        var tint = new Color(Run!.Definition.Region.Tint);
        _field.DrawCircle(_mark, Radius, new Color(tint, .2f));
        _field.DrawArc(_mark, Radius, 0, Mathf.Tau, 48, Colors.OrangeRed, 4);
        _field.DrawArc(_mark, Radius * _nextPulse / WarningTime, 0, Mathf.Tau, 48, tint, 3);
    }
}
