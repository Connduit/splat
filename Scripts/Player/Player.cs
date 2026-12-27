using Godot;

public partial class Player : CharacterBody2D
{
    private MovementInput _input = null!;
    private readonly MovementState _movement = new();
    public Vector2 Facing => _movement.Facing;
    public Combatant Body { get; } = new(0, new CharacterStats(300, 240, 4, 1, .15f, 2, 25));
    public Loadout Gear { get; internal set; } = new();
    public int SkillRequests => Dodging ? 0 : _input.Skills;
    public bool Attacking => !Body.Dead && !Dodging && _input.Attack;
    public float DodgeRemaining => _movement.DodgeRemaining;
    public float DodgePeriod => _movement.DodgePeriod;
    public bool Dodging => _movement.Dodging;

    public override void _Ready() => _input = GetNode<MovementInput>("MovementInput");

    public override void _PhysicsProcess(double delta)
    {
        if (Body.Dead)
        {
            Velocity = Vector2.Zero;
            return;
        }
        Velocity = _movement.Step(_input.Read(this), (float)delta, Body.Stats.MoveSpeed.Value);
        MoveAndSlide();
    }
}
