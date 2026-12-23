using Godot;

public partial class MovementInput : Node
{
    public Vector2 ReadDirection() =>
        Input.GetVector("move_left", "move_right", "move_up", "move_down");
}
