using Godot;

public partial class MovementInput : Node
{
    public MovementCommand Read(Node2D actor) => new(
        Input.GetVector("move_left", "move_right", "move_up", "move_down"),
        actor.GlobalPosition.DirectionTo(actor.GetGlobalMousePosition()),
        Input.IsActionJustPressed("dodge"));
}
