using Godot;
using System;

public partial class ManualShotTest : Node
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
            var player = GetNode<Walker>("Courtyard/Player");
            var shot = GetNode<ManualShot>("Courtyard/ManualShot");
            var target = shot.Target;
            void Aim(Vector2 direction)
            {
                using var mouse = new InputEventMouseMotion
                {
                    Position = player.GetGlobalTransformWithCanvas() * (direction * 300)
                };
                GetViewport().PushInput(mouse, true);
            }

            switch (_tick++)
            {
                case 1:
                    using (var click = new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true })
                        Check(click.IsActionPressed("courtyard_fire"), "Right mouse binding");
                    Aim(Vector2.Right);
                    Input.ActionPress("move_left");
                    Input.ActionPress("courtyard_fire");
                    break;
                case 2:
                    Check(target.Hits == 1 && player.Position.X < 0, "Moving shot");
                    Input.ActionRelease("move_left");
                    target.Position = player.Position + Vector2.Right * 420;
                    break;
                case 40:
                    Check(shot.Shots == 1, "Early repeat");
                    Aim(Vector2.Right);
                    break;
                case 41:
                    Check(target.Hits == 2, "Repeat at 0.65 seconds on range boundary");
                    target.Position += Vector2.Right;
                    break;
                case 80:
                    Check(shot.Shots == 3 && target.Hits == 2, "Beyond range");
                    target.Position = player.Position + Vector2.Down * 120;
                    break;
                case 119:
                    Check(shot.Shots == 4 && target.Hits == 2, "Off-axis miss");
                    target.Position = player.Position + Vector2.Up * 220;
                    Aim(Vector2.Up);
                    break;
                case 158:
                    Check(shot.Shots == 5 && target.Hits == 2, "Pillar cover");
                    Input.ActionRelease("courtyard_fire");
                    break;
                case 200:
                    Check(shot.Shots == 5, "Release");
                    GD.Print("PASS moving shot, range, recovery, miss, pillar cover and release");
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
