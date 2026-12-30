using Godot;

public partial class EnemyArena
{
    private readonly Node2D _field = new() { ZIndex = Depth.Hazard };
    private readonly Node2D _bell = new() { ZIndex = Depth.Portal };
    private readonly Vector2[] _marks=new Vector2[5];
    private int _count, _pulse;
    private void Aim(Province zone,Vector2 p)
    {
        _marks[0]=p;
        _count=1;
        _pulse++;
        if (zone==Province.Crypt || zone==Province.Woods) return;
        int pairs=zone==Province.Void ? 2 : 1;
        for (int i=0;i<pairs;i++)
        {
            var axis=zone==Province.Ice ? Vector2.Right : zone==Province.Crown ?
                (_pulse%2==0 ? Vector2.Down : Vector2.Right) :
                Vector2.FromAngle(_pulse*.85f+i*Mathf.Pi/2);
            var offset=axis*(zone==Province.Ice ? 137 : 152);
            _marks[_count++]=p+offset;
            _marks[_count++]=p-offset;
        }
    }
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
        bool anomaly=Expedition is { Fighting:true, Trial.Id:"rift" } trip && trip.Side(trip.Current);
        _nextPulse -= delta+(anomaly ? Mathf.Clamp(before-WarningTime-delta,0,delta) : 0);
        if (_nextPulse > WarningTime) return;
        if (before > WarningTime)
        {
            Aim(Run.Definition.Region,target);
            Sound.Play(Cue.Warning);
        }
        _field.QueueRedraw();
        if (_nextPulse > 0) return;
        var region = Run.Definition.Region;
        bool touched=false;
        for (int i=0;i<_count;i++)
        {
            _feedback.Ring(_marks[i], Radius, new Color(region.Tint));
            touched |= target.DistanceTo(_marks[i])<=Radius;
        }
        if (touched)
        {
            var plan=Simulation.Challenge;
            var element=plan?.Has("arcane")==true ? DamageType.Arcane : plan?.Has("fire")==true ? DamageType.Fire : region.Element;
            Combat.Hazard(element,plan?.Has("fire")==true ? 26 : region==Province.Depths ? 22 : 14,target);
            if (region==Province.Ice) Combat.Slow(.5f,1.5f);
            if (region==Province.Woods) Combat.Slow(.3f,.55f);
        }
        _nextPulse = (region == Province.Crypt ? 12 : 9) - Mathf.Min(3, Run.FloorsCleared * .2f);
        if (Simulation.Challenge?.Has("arcane")==true || Expedition?.Current?.Template.Trapped==true) _nextPulse*=.75f;
    }

    private void DrawBell()
    {
        if (Simulation.Siege)
        {
            _bell.DrawCircle(default, 36, new Color("171320"));
            _bell.DrawArc(default, 36, 0, Mathf.Tau, 32, Colors.Gold, 3);
            _bell.DrawCircle(new(0, 13), 5, Colors.Wheat);
            _bell.DrawCircle(new(0, -16), 4, Colors.Gold);
            _bell.DrawColoredPolygon([new(-18, 11), new(-12, 2), new(-10, -10), new(-5, -15), new(5, -15), new(10, -10), new(12, 2), new(18, 11)], new Color("d79542"));
            _bell.DrawLine(new(-18, 11), new(18, 11), Colors.Wheat, 3);
        }
    }

    private void DrawField()
    {
        if (_nextPulse > WarningTime) return;
        var tint = new Color(Run!.Definition.Region.Tint);
        for (int i=0;i<_count;i++)
        {
            _field.DrawCircle(_marks[i], Radius, new Color(tint, .2f));
            _field.DrawArc(_marks[i], Radius, 0, Mathf.Tau, 48, Colors.Black, 7);
            _field.DrawArc(_marks[i], Radius, 0, Mathf.Tau, 48, Colors.OrangeRed, 4);
            _field.DrawArc(_marks[i], Radius * _nextPulse / WarningTime, 0, Mathf.Tau, 48, tint, 3);
        }
    }
}
