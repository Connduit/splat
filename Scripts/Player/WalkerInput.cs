using Godot;

public partial class WalkerInput : Node
{
    private Vector2 _cursor;

    public override void _Ready() => _cursor = GetViewport().GetMousePosition();

    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouse mouse) _cursor = mouse.Position;
    }

    public bool Fire => Input.IsActionPressed("courtyard_fire") || Input.IsActionJustPressed("courtyard_fire");
    public Vector2 Movement => Input.GetVector("move_left", "move_right", "move_up", "move_down");

    public Vector2 AimFrom(Node2D body) =>
        body.GetGlobalTransformWithCanvas().AffineInverse() * _cursor;
}
