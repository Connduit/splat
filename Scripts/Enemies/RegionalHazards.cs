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
            void Beam(int x,int y,int w,int h,string color) =>
                _bell.DrawRect(new Rect2(x,y,w,h),new Color(color));
            _bell.DrawSetTransform(new(0,10),0,new(1,.32f));
            _bell.DrawCircle(default,54,new Color("09091088"));
            _bell.DrawSetTransform(default);
            foreach (int x in new[]{-41,31})
            {
                Beam(x,-62,11,73,"342125");
                Beam(x+2,-58,6,65,"925331");
                Beam(x+2,-54,2,48,"c78850");
                Beam(x-4,5,19,8,"49424a");
                Beam(x-3,5,17,2,"8e8791");
            }
            Beam(-48,-67,96,12,"512e28");
            Beam(-48,-67,96,3,"bf8651");
            Beam(-5,-56,10,14,"8b552a");
            Beam(-2,-16,4,21,"704329");
            _bell.DrawCircle(new(0,4),6,new Color("efa959"));
            _bell.DrawColoredPolygon([new(-30,0),new(-21,-12),new(-18,-35),new(-10,-46),
                new(10,-46),new(18,-35),new(21,-12),new(30,0)],new Color("7a4024"));
            _bell.DrawColoredPolygon([new(-27,-2),new(-19,-13),new(-16,-35),new(-9,-44),
                new(5,-44),new(12,-35),new(13,-13),new(20,-2)],new Color("cb8034"));
            _bell.DrawColoredPolygon([new(-17,-7),new(-13,-34),new(-7,-41),new(-5,-12)],new Color("ffe199"));
            Beam(-19,-33,38,3,"f8bd61");
            Beam(-22,-13,44,3,"955327");
            Beam(-31,-4,62,6,"d89240");
            Beam(-30,-4,56,2,"fff3ab");
            Beam(-46,-84,92,10,"17101b");
            Beam(-44,-82,88,6,"582632");
            Beam(-44,-82,Mathf.RoundToInt(88*(Run?.Bell ?? 450)/450f),6,"85dcc0");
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
