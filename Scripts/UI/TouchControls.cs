using Godot;
using System;
using System.Collections.Generic;
using static MenuStyle;

// Menus and ground taps use Godot's mouse emulation. Combat tracks each finger independently.
public partial class TouchControls : Control
{
    public static bool Enabled => OS.HasFeature("android") || Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--touch");
    private const int Move = -2, Attack = -1;
    private readonly Dictionary<int, Control> _targets = new();
    private readonly Dictionary<int, (int Action, Vector2 Start)> _fingers = new();
    private MovementInput _input = null!;
    private Vector2 _stick;

    public void Bind(GameHud hud, Player player, CharacterPanel panel, PauseMenu pause)
    {
        Name = "TouchControls";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _input = player.GetNode<MovementInput>("MovementInput");
        var filter = player.GetParent<Crypt>().Filter;
        void Tab(string title, int index, Action action)
        {
            var button = ActionButton(this, title, 28 + index * 111, 14, 104, action);
            button.Name = "Touch" + title;
        }
        Tab("Menu", 0, pause.Open);
        Tab("Bag", 1, () => panel.Open(Key.I));
        Tab("Stats", 2, () => panel.Open(Key.C));
        Tab("Tree", 3, () => panel.Open(Key.P));
        Tab("Gems", 4, () => panel.Open(Key.K));
        Tab("Loot", 5, filter.ToggleVisibility);
        Tab("Filter", 6, pause.OpenFilter);

        BindPads();
        for (int i = 0; i < SkillBook.Keys.Length; i++)
            _targets[i] = hud.GetNode<SkillSlot>("Bar/Slot" + SkillBook.Keys[i]);
    }

    private Action<int>? _skillTapped;
    internal void BindExpedition(MovementInput input, SkillSlot[] slots, Action<Command> command, Action swap)
    {
        Name = "TouchControls";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _input = input;
        BindPads();
        for (int i = 0; i < slots.Length; i++) _targets[i] = slots[i];
        _skillTapped = i => command(Command.Skill1 + i);
        void Tab(string title, int index, Command action) =>
            ActionButton(this, title, 368 + index * 111, 18, 104, () => command(action));
        Tab("Menu", 0, Command.Pause);
        Tab("Bag", 1, Command.Inventory);
        Tab("Stats", 2, Command.Stats);
        Tab("Tree", 3, Command.Passives);
        Tab("Gems", 4, Command.Gems);
        Tab("Loot", 5, Command.Loot);
        Tab("Filter", 6, Command.Filter);
        ActionButton(this, "Swap bar", 1145, 18, 112, swap);
        ActionButton(this, "Interact", 1030, 394, 180, () => command(Command.Interact));
        ActionButton(this, "Trinket 1", 990, 652, 124, () => command(Command.Trinket1));
        ActionButton(this, "Trinket 2", 1120, 652, 124, () => command(Command.Trinket2));
    }

    private void BindPads()
    {
        var pad = new Control { Name = "Stick", Position = new(50,446), Size = new(220,220) };
        AddChild(pad);
        _targets[Move] = pad;
        pad.Draw += () =>
        {
            var center = pad.Size / 2;
            pad.DrawCircle(center, 108, new Color("14111c99"));
            pad.DrawArc(center, 106, 0, Mathf.Tau, 64, new Color("dfbd80aa"), 3, true);
            pad.DrawCircle(center + _stick * 68, 38, new Color("e6c38cba"));
        };
        var attack = new Control { Name = "Attack", Position = new(1030,466), Size = new(180,180) };
        AddChild(attack);
        _targets[Attack] = attack;
        attack.Draw += () =>
        {
            attack.DrawCircle(new(90,90), 88, new Color("682b25df"));
            attack.DrawArc(new(90,90), 86, 0, Mathf.Tau, 64, new Color("edbc82"), 3, true);
            attack.DrawString(ThemeDB.FallbackFont, new(0,98), "Attack", HorizontalAlignment.Center, 180, 25);
        };
    }

    public override void _Input(InputEvent input)
    {
        if (!IsVisibleInTree()) return;
        if (input is InputEventScreenTouch touch)
        {
            if (touch.Pressed && !touch.Canceled && !_input.MenuOpen)
            {
                foreach (var (action, control) in _targets)
                {
                    if (!control.GetGlobalRect().HasPoint(touch.Position)) continue;
                    if (_skillTapped != null && control is SkillSlot slot && slot.Player.Build.Skills[slot.Index] == null)
                        return; // Allow the assignment popup via emulated mouse input.
                    foreach (var finger in _fingers.Values)
                        if (finger.Action == action) return;
                    _fingers[touch.Index] = (action, touch.Position);
                    if (action == Move) Steer(touch.Position);
                    else
                    {
                        if (action >= 0) _skillTapped?.Invoke(action);
                        _input.TouchAction(action, true);
                        control.Modulate = new Color("ffdb99");
                    }
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
            else if (_fingers.Remove(touch.Index, out var finger))
            {
                if (finger.Action == Move) Steer(_targets[Move].GetGlobalRect().GetCenter());
                else _input.TouchAction(finger.Action, false);
                _targets[finger.Action].Modulate = Colors.White;
                GetViewport().SetInputAsHandled();
            }
        }
        else if (input is InputEventScreenDrag drag && _fingers.TryGetValue(drag.Index, out var held))
        {
            if (held.Action == Move) Steer(drag.Position);
            else _input.TouchAim(held.Action, drag.Position - held.Start);
            GetViewport().SetInputAsHandled();
        }
    }

    private void Steer(Vector2 position)
    {
        var pad = _targets[Move];
        _stick = ((position - pad.GetGlobalRect().GetCenter()) / 68).LimitLength();
        _input.Stick = _stick.Length() < .15f ? Vector2.Zero : _stick;
        pad.QueueRedraw();
    }

    public override void _Notification(int what)
    {
        if ((what != NotificationPaused && what != NotificationApplicationFocusOut) || _fingers.Count == 0) return;
        ResetTouches();
    }

    internal void ResetTouches()
    {
        _input.Stop();
        _fingers.Clear();
        foreach (var control in _targets.Values) control.Modulate = Colors.White;
        Steer(_targets[Move].GetGlobalRect().GetCenter());
    }
}
