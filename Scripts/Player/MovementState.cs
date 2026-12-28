using Godot;

public readonly record struct MovementCommand(Vector2 Move, Vector2 Aim);

public sealed class MovementState
{
    public Vector2 Facing { get; private set; } = Vector2.Down;

    public Vector2 Step(MovementCommand command, float speed = 240)
    {
        if (!command.Aim.IsZeroApprox()) Facing = command.Aim.Normalized();
        return command.Move.LimitLength() * speed;
    }
}
