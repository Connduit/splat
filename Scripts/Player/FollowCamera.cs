using Godot;

public partial class FollowCamera : Camera2D
{
    public override void _Ready() => Zoom = Vector2.One * GameShell.CameraScale;

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true } mouse) return;
        float step = mouse.ButtonIndex switch
        {
            MouseButton.WheelUp => .125f,
            MouseButton.WheelDown => -.125f,
            _ => 0
        };
        if (step == 0) return;
        Zoom = Vector2.One * Mathf.Clamp(Zoom.X + step, .75f, 2f);
        GetViewport().SetInputAsHandled();
    }
}
