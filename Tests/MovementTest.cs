using Godot;
using System;
using System.Linq;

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
                    var issues=Sheets.Audit().ToArray();
                    Check(issues.Length==0,string.Join(", ",issues));
                    Check(Art.Icon(-1)==Art.Icon(8) && Art.Glyph("missing/id")==8,"safe icon fallback");
                    Check(Art.Icon(Art.Glyph("ring")).Atlas.GetSize()==new Vector2(192,24),"insignia atlas");
                    Check(Poses.Direction(Vector2.Down)==0 && Poses.Direction(Vector2.Right)==1 &&
                        Poses.Direction(Vector2.Up)==2 && Poses.Direction(Vector2.Left)==3,"sheet orientation");
                    Check(Depth.Danger>Depth.Indicator && Depth.Indicator>Depth.Player && Depth.Player>Depth.Ability,
                        "telegraphs above indicators and player");
                    var floor = GetNode<Node2D>("Crypt/Floor");
                    Check(Art.Actors.GetSize() == new Vector2(128, 3560), "actor sheet loaded");
                    Check(Art.Tiles.GetSize() == new Vector2(256, 64), "ground sheet loaded");
                    Check(Art.Icon(0).Atlas.GetSize() == new Vector2(192, 192), "icon sheet loaded");
                    Check(Art.Heroes.GetSize() == new Vector2(128,960), "six class sheets loaded");
                    Check(Art.Wardrobe.GetSize() == new Vector2(128,3840), "wearable layers loaded");
                    Check(Art.Armory.GetSize() == new Vector2(256,120), "held relics loaded");
                    Check(Ui.Tooltip("  ") == null, "blank hover suppressed");
                    var tip = Ui.Tooltip("Skill\nDescription\nDamage");
                    AddChild(tip);
                    Check(tip.GetChildCount()==3 && tip.GetChild<Label>(0).Modulate!=tip.GetChild<Label>(2).Modulate, "skill tooltip hierarchy");
                    tip.QueueFree();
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
                    Check(GameShell.Shortcut(new InputEventKey { PhysicalKeycode=Key.Space },"interact"),"Space interacts");
                    Check(state.Step(new(Vector2.Zero,Vector2.Left))==Vector2.Zero && state.Facing==Vector2.Left,"idle aim");
                    Input.ActionPress("move_up");
                    break;
                case 20:
                    Input.ActionRelease("move_up");
                    Check(player.Position.Y is > 32 and < 35, "pillar blocks movement");
                    Input.ActionPress("move_down");
                    Input.ActionPress("move_right");
                    GetViewport().PushInput(new InputEventMouseButton
                        { ButtonIndex = MouseButton.WheelUp, Pressed = true }, true);
                    break;
                case 32:
                    Check(player.Position.X > 30 && Mathf.IsEqualApprox(player.Velocity.Length(), 240), "diagonal speed");
                    var camera = player.GetNode<Camera2D>("Camera2D");
                    Check(camera.Zoom.X > 1 && camera.GetScreenCenterPosition().X > 0, "zoom and follow");
                    GD.Print("PASS bindings, movement, interaction, collision and camera");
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
