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
            main._Input(new InputEventAction { Action = "ui_cancel", Pressed = true });
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Find("NewCharacter").IsVisibleInTree() || main.HasNode("Crypt"))
                throw new Exception("Return failed");
            GD.Print("PASS menu navigation, name validation, customization and crypt entry");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
