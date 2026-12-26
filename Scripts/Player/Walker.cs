using Godot;

public partial class Walker : CharacterBody2D
{
    [Export(PropertyHint.Range, "0,800,1")] public float Speed { get; set; } = 240;
    public Vector2 MoveDirection { get; private set; }
    public Vector2 Facing { get; private set; } = Vector2.Down;
    public Vector2 AimDirection { get; private set; } = Vector2.Down;
    private WalkerInput _input = null!;

    public override void _Ready() => _input = GetNode<WalkerInput>("WalkerInput");

    public override void _PhysicsProcess(double delta)
    {
        MoveDirection = _input.Movement;
        if (!MoveDirection.IsZeroApprox()) Facing = MoveDirection.Normalized();
        var aim = _input.AimFrom(this);
        if (aim.LengthSquared() > 1) AimDirection = aim.Normalized();
        Velocity = MoveDirection * Speed;
        MoveAndSlide();
    }
}
