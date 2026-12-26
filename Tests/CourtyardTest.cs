using Godot;
using System;

public partial class CourtyardTest : Node
{
    private int _tick;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var body = GetNode<Walker>("Courtyard/Player");
            var camera = body.GetNode<Camera2D>("Camera2D");
            switch (_tick++)
            {
                case 0:
                    Check(body.Position == new Vector2(0,96) && camera.IsCurrent(), "Spawn or camera");
                    Check(GetNode<Node2D>("Courtyard").YSortEnabled && GetNode<Node2D>("Courtyard/Floor").ZIndex < body.ZIndex, "Depth sorting");
                    Input.ActionPress("move_right");
                    Input.ActionPress("move_down");
                    break;
                case 1:
                    using (var mouse = new InputEventMouseMotion { Position = new Vector2(160,360) })
                        GetViewport().PushInput(mouse, true);
                    break;
                case 10:
                    Check(body.Position.DistanceTo(new Vector2(0,96) + Vector2.One.Normalized() * 40) < .01f, "Diagonal speed");
                    Check(body.AimDirection.X < -.99f && body.Facing.IsEqualApprox(Vector2.One.Normalized()), "Independent aim");
                    Check(camera.GetScreenCenterPosition().DistanceTo(body.Position) < 5, "Camera follow");
                    Input.ActionRelease("move_down");
                    Input.ActionRelease("move_right");
                    break;
                case 12:
                    Check(body.MoveDirection.IsZeroApprox() && body.Facing.IsEqualApprox(Vector2.One.Normalized()), "Idle facing");
                    body.Position = new(0,96);
                    Input.ActionPress("move_up");
                    break;
                case 42:
                    Check(body.Position.Y is > 30 and < 36, $"Pillar {body.Position}");
                    Input.ActionRelease("move_up");
                    body.Position = new(0, 560);
                    body.Speed = 120;
                    Input.ActionPress("move_down");
                    break;
                case 52:
                    Check(Mathf.Abs(body.Position.Y - 580) < .01f, "Configured speed");
                    break;
                case 90:
                    Check(body.Position.Y is > 585 and < 610, $"Boundary {body.Position}");
                    Input.ActionRelease("move_down");
                    GD.Print("PASS courtyard movement, aim, camera, depth order, pillar and perimeter");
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
}
