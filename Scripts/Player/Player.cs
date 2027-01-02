using Godot;

public partial class Player : CharacterBody2D
{
    private MovementInput _input = null!;
    private readonly MovementState _movement = new();
    public Vector2 Facing => _movement.Facing;
    public Combatant Body { get; } = new(0, new CharacterStats(300, 240, 4, 1, .15f, 2, 25));
    public Loadout Gear { get; internal set; } = new();
    public int SkillRequests => _input.Skills;
    private bool _hudClick;
    internal void ConsumeHudClick() => _hudClick = true;
    public bool Attacking => !Body.Dead && !_hudClick && _input.Attack;

    public override void _Ready() => _input = GetNode<MovementInput>("MovementInput");

    public override void _PhysicsProcess(double delta)
    {
        if (_hudClick && !_input.Attack) _hudClick = false;
        if (Body.Dead)
        {
            Velocity = Vector2.Zero;
            return;
        }
        Velocity = _movement.Step(_input.Read(this), Body.Stats.MoveSpeed.Value * Body.SpeedFactor);
        MoveAndSlide();
    }
}
