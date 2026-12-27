using Godot;

public readonly record struct MovementCommand(Vector2 Move, Vector2 Aim, bool Dodge);

public sealed class MovementState
{
    private const float DodgeSpeed = 720;
    private const float DodgeDuration = .15f;
    private const float DodgeCooldown = .6f;

    private float _remaining;
    private float _cooldown;
    private Vector2 _direction;

    public Vector2 Facing { get; private set; } = Vector2.Down;
    public float DodgeRemaining => _cooldown;
    public float DodgePeriod => DodgeCooldown;
    public bool Dodging => _remaining > 0;

    public Vector2 Step(MovementCommand command, float delta, float speed = 240)
    {
        if (!command.Aim.IsZeroApprox()) Facing = command.Aim.Normalized();
        _remaining = Mathf.Max(0, _remaining - delta);
        _cooldown = Mathf.Max(0, _cooldown - delta);
        if (command.Dodge && _cooldown <= 0)
        {
            _direction = command.Move.IsZeroApprox() ? Facing : command.Move.Normalized();
            _remaining = DodgeDuration;
            _cooldown = DodgeCooldown;
        }

        return Dodging ? _direction * DodgeSpeed : command.Move.LimitLength() * speed;
    }
}
