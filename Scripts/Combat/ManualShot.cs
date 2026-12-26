using Godot;

public partial class ManualShot : Node
{
    [Export] public Walker Shooter { get; set; } = null!;
    [Export] public PracticeTarget Target { get; set; } = null!;
    public int Shots { get; private set; }
    private double _recovery;
    private WalkerInput _input = null!;

    public override void _Ready() => _input = Shooter.GetNode<WalkerInput>("WalkerInput");

    public override void _PhysicsProcess(double delta)
    {
        _recovery -= delta;
        if (_recovery > 1e-8 || !_input.Fire) return;

        var bolt = BasicAttack.Bolt;
        _recovery = bolt.Cooldown;
        Shots++;
        var start = Shooter.GlobalPosition;
        var end = start + Shooter.AimDirection * bolt.Range;
        var point = Target.GlobalPosition;
        // Segment distance includes a rounded end cap. Enforce strict range as well.
        if (start.DistanceSquaredTo(point) <= bolt.Range * bolt.Range &&
            bolt.ContainsPoint(start, end, point) && Trace(start, point).Count == 0)
        {
            Target.Hit();
            end = point;
        }
        else
        {
            var wall = Trace(start, end);
            if (wall.Count > 0) end = wall["position"].AsVector2();
        }

        var effect = new AttackEffect { Attack = bolt, Offset = end - start };
        GetParent().AddChild(effect);
        effect.GlobalPosition = start;
    }

    private Godot.Collections.Dictionary Trace(Vector2 start, Vector2 end)
    {
        using var ray = PhysicsRayQueryParameters2D.Create(start, end, 1, [Shooter.GetRid()]);
        return Shooter.GetWorld2D().DirectSpaceState.IntersectRay(ray);
    }
}
