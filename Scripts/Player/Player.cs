using Godot;

public partial class Player : CharacterBody2D
{
    [Export(PropertyHint.Range, "0,800,1")] public float Speed { get; set; } = 240;
    public ResourcePool Health { get; } = new(100);
    public ResourcePool Mana { get; } = new(50);
    public Vector2 Facing { get; private set; } = Vector2.Down;
    private MovementInput _input = null!;

    public override void _Ready() => _input = GetNode<MovementInput>("MovementInput");

    public override void _PhysicsProcess(double delta)
    {
        Move(_input.ReadDirection(Speed * (float)delta));
    }

    public void Move(Vector2 direction)
    {
        // Screen-relative steering keeps every compass direction equally fast.
        Velocity = direction.LimitLength() * Speed;
        if (!direction.IsZeroApprox())
            Facing = direction.Normalized();
        MoveAndSlide();
    }
}
