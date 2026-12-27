using Godot;

public partial class MovementInput : Node
{
    public int Skills => (Input.IsActionJustPressed("skill_1") ? 1 : 0) |
        (Input.IsActionJustPressed("skill_2") ? 2 : 0) |
        (Input.IsActionJustPressed("skill_3") ? 4 : 0) |
        (Input.IsActionJustPressed("skill_4") ? 8 : 0);

    public bool Attack => Input.IsActionPressed("attack") || Input.IsActionJustPressed("attack");

    public MovementCommand Read(Node2D actor) => new(
        Input.GetVector("move_left", "move_right", "move_up", "move_down"),
        actor.GlobalPosition.DirectionTo(actor.GetGlobalMousePosition()),
        Input.IsActionJustPressed("dodge"));
}
