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
            switch (_tick++)
            {
                case 0:
                    var floor = GetNode<Node2D>("Crypt/Floor");
                    Check(Art.Actors.GetSize() == new Vector2(128, 440), "actor sheet loaded");
                    Check(Art.Tiles.GetSize() == new Vector2(256, 64), "ground sheet loaded");
                    Check(Art.Icon(0).Atlas.GetSize() == new Vector2(192, 72), "icon sheet loaded");
                    Check(Art.Halo.GetSize() == new Vector2(64, 64), "light texture loaded");
                    Check(floor.ZIndex < player.ZIndex, "floor below player across all Y positions");
                    CheckBinding("move_right", Key.D, Key.Right);
                    CheckBinding("move_left", Key.A, Key.Left);
                    CheckBinding("move_up", Key.W, Key.Up);
                    CheckBinding("move_down", Key.S, Key.Down);
                    Check(GameShell.Binding("character") == "C", "stats shortcut");
                    Check(GameShell.Binding("skills") == "K", "skills shortcut");
                    Check(GameShell.Binding("passives") == "N", "training shortcut");
                    void CheckWeapon(Key key, Weapon expected)
                    {
                        GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true });
                        Check(player.Gear.Main == expected, $"equip {expected.Name} with {key}");
                    }
                    CheckWeapon(Key.E, Weapon.Bow);
                    CheckWeapon(Key.R, Weapon.Staff);
                    CheckWeapon(Key.Q, Weapon.Sword);
                    var state = new MovementState();
                    var idleDodge = new MovementCommand(Vector2.Zero, Vector2.Left, true);
                    Check(state.Step(idleDodge, .01f).X < -240, "idle dodge toward aim");
                    Check(state.Step(new(Vector2.Right, Vector2.Up, false), .05f).X < 0, "locked dodge");
                    Check(state.Step(idleDodge, .12f).IsZeroApprox(), "cooldown");
                    Check(state.Step(idleDodge, .5f).X < -240, "recharged");
                    Input.ActionPress("move_up");
                    Input.ActionPress("dodge");
                    break;
                case 2:
                    Check(player.Dodging && player.Position.Y < 90, "moving dodge");
                    Input.ActionRelease("dodge");
                    Input.ActionRelease("move_up");
                    break;
                case 12:
                    Check(!player.Dodging && player.Position.Y is > 32 and < 35, "pillar blocks dodge");
                    Input.ActionPress("move_down");
                    Input.ActionPress("move_right");
                    GetViewport().PushInput(new InputEventMouseButton
                        { ButtonIndex = MouseButton.WheelUp, Pressed = true }, true);
                    break;
                case 24:
                    Check(player.Position.X > 30 && Mathf.IsEqualApprox(player.Velocity.Length(), 240), "diagonal speed");
                    var camera = player.GetNode<Camera2D>("Camera2D");
                    Check(camera.Zoom.X > 1 && camera.GetScreenCenterPosition().X > 0, "zoom and follow");
                    GD.Print("PASS bindings, movement, dodge, collision and camera");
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
