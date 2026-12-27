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
    internal Vector2 Stick { get; set; }
    internal Vector2? Destination { get; set; }
    public Vector2 Movement
    {
        get
        {
            var movement = Input.GetVector("move_left", "move_right", "move_up", "move_down");
            if (!Stick.IsZeroApprox()) movement = Stick;
            if (!movement.IsZeroApprox()) Destination = null;
            if (Destination is not Vector2 goal) return movement;
            var offset = goal - GetParent<Node2D>().GlobalPosition;
            if (offset.LengthSquared() > 64) return offset.Normalized();
            Destination = null;
            return Vector2.Zero;
        }
    }

    public Vector2 AimFrom(Node2D body) =>
        body.GetGlobalTransformWithCanvas().AffineInverse() * _cursor;
}
