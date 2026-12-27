using Godot;

public partial class Player : CharacterBody2D
{
    private MovementInput _input = null!;
    private readonly MovementState _movement = new();
    public Vector2 Facing => _movement.Facing;
    public bool Dodging => _movement.Dodging;

    public override void _Ready() => _input = GetNode<MovementInput>("MovementInput");

    public override void _PhysicsProcess(double delta)
    {
        Velocity = _movement.Step(_input.Read(this), (float)delta);
        MoveAndSlide();
    }
}
