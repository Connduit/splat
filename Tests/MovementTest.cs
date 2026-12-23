using Godot;
using System;

public partial class MovementTest : Node
{
    private int _tick;

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var player = GetNode<Player>("Crypt/Player");
            void Click(Vector2 destination)
            {
                var point = player.GetCanvasTransform() * destination;
                foreach (bool pressed in new[] { true, false })
                    GetViewport().PushInput(new InputEventMouseButton
                        { Position = point, ButtonIndex = MouseButton.Left, Pressed = pressed }, true);
            }
            switch (_tick++)
            {
                case 0:
                    var floor = GetNode<Node2D>("Crypt/Floor");
                    Check(floor.ZIndex < player.ZIndex, "floor below player across all Y positions");
                    CheckBinding("move_right", Key.D, Key.Right);
                    CheckBinding("move_left", Key.A, Key.Left);
                    CheckBinding("move_up", Key.W, Key.Up);
                    CheckBinding("move_down", Key.S, Key.Down);
                    Input.ActionPress("move_right");
                    Input.ActionPress("move_down");
                    break;
                case 10:
                    var offset = player.Position - new Vector2(0, 96);
                    Check(offset.DistanceTo(Vector2.One.Normalized() * 40) < .001f, "diagonal");
                    Input.ActionRelease("move_right");
                    Input.ActionRelease("move_down");
                    break;
                case 11:
                    Check(player.Velocity.IsZeroApprox() && player.Facing.IsEqualApprox(Vector2.One.Normalized()), "idle facing");
                    player.Position = new(0, 96);
                    Input.ActionPress("move_up");
                    break;
                case 41:
                    Check(player.Position.Y is > 32 and < 34 && player.GetSlideCollisionCount() > 0, "pillar");
                    Input.ActionRelease("move_up");
                    player.Position = new(0, 500);
                    Input.ActionPress("move_down");
                    break;
                case 81:
                    Check(player.Position.Y is > 590 and < 600 && player.GetSlideCollisionCount() > 0, "wall");
                    Check(player.GetNode<Camera2D>("Camera2D").IsCurrent(), "camera");
                    Input.ActionRelease("move_down");
                    player.Position = new(0, 96);
                    player.GetNode<Camera2D>("Camera2D").Zoom = Vector2.One * 1.5f;
                    break;
                case 84:
                    Click(new(0, -97));
                    break;
                case 160:
                    Check(player.Position.DistanceTo(new(0, -97)) < .51f && player.Velocity.IsZeroApprox(),
                        $"route around pillar ended at {player.Position}");
                    Click(new(150, -97));
                    break;
                case 165:
                    Check(player.Position.X > 10, "second click");
                    Input.ActionPress("move_left");
                    break;
                case 170:
                    Input.ActionRelease("move_left");
                    break;
                case 180:
                    Check(player.Position.X < 1 && player.Velocity.IsZeroApprox(), "keyboard cancels route");
                    GD.Print("PASS movement, bindings, facing, collisions, camera and click navigation");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void CheckBinding(string action, Key physical, Key arrow)
    {
        Check(InputMap.ActionHasEvent(action, new InputEventKey { PhysicalKeycode = physical }), action);
        Check(InputMap.ActionHasEvent(action, new InputEventKey { Keycode = arrow }), action);
    }

    private static void Check(bool passed, string name)
    {
        if (!passed) throw new InvalidOperationException(name);
    }
}
