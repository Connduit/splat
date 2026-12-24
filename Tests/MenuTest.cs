using Godot;
using System;
using System.Linq;

public partial class MenuTest : Node
{
    private Button Find(string name) => (Button)FindChild(name, true, false);

    private void Click(string name)
    {
        var button = Find(name);
        if (!button.IsVisibleInTree()) throw new Exception(name + " hidden");
        var point = button.GetGlobalRect().GetCenter();
        foreach (bool pressed in new[] { true, false })
            GetViewport().PushInput(new InputEventMouseButton
                { Position = point, ButtonIndex = MouseButton.Left, Pressed = pressed }, true);
    }

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Click("NewCharacter");
            Click("Back");
            Click("NewCharacter");
            var field = (LineEdit)FindChildren("*", "LineEdit", true, false).Single();
            field.Text = "   ";
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            if (!Find("EnterCrypt").Disabled) throw new Exception("Blank name accepted");
            field.Text = " Ash ";
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            Click("Mystic");
            Click("Frost");
            Click("EnterCrypt");
            var main = GetNode<Main>("Main");
            var avatar = main.GetNode<Adventurer>("Crypt/Player/Adventurer");
            if (avatar.Appearance != new Hero("Ash", Archetype.Mystic, new Color("568ac2")))
                throw new Exception("Appearance mismatch");
            void Escape() => GetViewport().PushInput(new InputEventKey
                { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true }, true);
            var player = avatar.GetParent<Player>();
            var hud = (GameHud)main.FindChild("GameHud", true, false);
            var bar = hud.GetNode<Control>("Bar");
            var health = bar.GetNode("Health").GetChild<Label>(1);
            var mana = bar.GetNode("Mana").GetChild<Label>(1);
            if (health.Text != "100 / 100" || mana.Text != "50 / 50")
                throw new Exception("Wrong starting resources");
            player.Health.SetCurrent(47);
            player.Mana.SetCurrent(-2);
            if (health.Text != "47 / 100" || mana.Text != "0 / 50")
                throw new Exception("Resource display did not update");
            var start = player.Position;
            foreach (char key in "QERF")
            {
                var slot = bar.GetNode<Control>("Slot" + key);
                var point = slot.GetGlobalRect().GetCenter();
                if (!GetViewport().GetVisibleRect().HasPoint(point)) throw new Exception("Slot off screen");
                foreach (bool pressed in new[] { true, false })
                    GetViewport().PushInput(new InputEventMouseButton
                        { Position = point, ButtonIndex = MouseButton.Left, Pressed = pressed }, true);
            }
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (player.Position != start) throw new Exception("HUD click moved player");
            void Press(Key key) => GetViewport().PushInput(new InputEventKey
                { PhysicalKeycode = key, Keycode = key, Pressed = true }, true);
            Press(Key.I);
            if (!GetTree().Paused) throw new Exception("Inventory did not pause");
            Click("Drink");
            Click("Gear0");
            if (player.Health.Current != 82 || player.Build.Potions != 1 || player.Build.Damage != 13)
                throw new Exception("Potion or weapon failed");
            Click("Gear1");
            if (player.Build.Damage != 11 || player.MovementSpeed < 259)
                throw new Exception("Weapon swap failed");
            Press(Key.P);
            if (!Find("Passive6").Disabled) throw new Exception("Capstone unlocked early");
            Click("Passive0");
            Click("Passive3");
            Click("Passive6");
            if (player.Build.Points != 0 || player.Build.Damage != 18 || player.Build.Armor != 1)
                throw new Exception("Passive chain failed");
            Click("RefundAll");
            if (player.Build.Points != 3 || player.Build.Damage != 11)
                throw new Exception("Refund failed");
            Escape();
            if (GetTree().Paused) throw new Exception("Panel stuck open");
            player.Position = new(80, 96);
            Escape();
            if (!GetTree().Paused || player.CanProcess()) throw new Exception("Game still running");
            Click("Controls");
            Click("BindUp");
            GetViewport().PushInput(new InputEventKey { Keycode = Key.K, PhysicalKeycode = Key.K, Pressed = true }, true);
            if (!InputMap.ActionHasEvent("move_up", new InputEventKey { PhysicalKeycode = Key.K }) ||
                InputMap.ActionHasEvent("move_up", new InputEventKey { PhysicalKeycode = Key.W }) ||
                !InputMap.ActionHasEvent("move_up", new InputEventKey { Keycode = Key.Up }))
                throw new Exception("Rebind failed");
            Escape();
            Click("Settings");
            Click("CameraZoom");
            Click("ShowHUD");
            if (hud.Visible) throw new Exception("HUD did not hide");
            Click("ShowHUD");
            if (!hud.Visible) throw new Exception("HUD did not return");
            if (player.GetNode<Camera2D>("Camera2D").Zoom.X != 1.25f)
                throw new Exception("Zoom failed");
            Escape();
            Click("Resume");
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (GetTree().Paused || player.Position != new Vector2(80, 96) || !player.CanProcess())
                throw new Exception("Resume failed");
            Escape();
            Click("QuitGame");
            Click("Cancel");
            Escape();
            if (GetTree().Paused) throw new Exception("Escape did not resume");
            Escape();
            Click("ExittoMainMenu");
            Click("Confirm");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Find("NewCharacter").IsVisibleInTree() || main.HasNode("Crypt"))
                throw new Exception("Return failed");
            GD.Print("PASS inventory, passives, HUD and menu navigation, name validation, customization, pause, rebinding, settings and exit");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
