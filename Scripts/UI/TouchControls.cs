using Godot;
using System;
using System.Collections.Generic;
using static MenuStyle;

// Menus and ground taps use Godot's mouse emulation. Combat tracks each finger independently.
public partial class TouchControls : Control
{
    public static bool Enabled => OS.HasFeature("android") || OS.GetName() == "Android" || Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--touch");
    private const int Move = -2, Attack = -1;
    private readonly Dictionary<int, Control> _targets = new();
    private readonly Dictionary<int, (int Action, Vector2 Start)> _fingers = new();
    private MovementInput _input = null!;
    private Vector2 _stick;
    private WalkerInput? _walker;
    private bool _mouseStick;
    private bool _touchStick;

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
    internal void BindExpedition(WalkerInput walker, MovementInput input, SkillSlot[] slots, Action<Command> command, Action swap)
    {
        Name = "TouchControls";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _walker = walker;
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
        var swapButton = ActionButton(this, "Swap bar", 1145, 18, 112, swap);
        swapButton.Text = "Bar 1 / 2";
        swapButton.Pressed += () => swapButton.Text = slots[0].Index == 0 ? "Bar 1 / 2" : "Bar 2 / 2";
        ActionButton(this, "Interact", 1030, 394, 180, () => command(Command.Interact));
        ActionButton(this, "Trinket 1", 1028, 652, 110, () => command(Command.Trinket1));
        ActionButton(this, "Trinket 2", 1146, 652, 110, () => command(Command.Trinket2));
    }

    private void BindPads()
    {
        var pad = new Control { Name = "Stick", Position = new(50,446), Size = new(220,220) };
        if (_walker != null)
        {
            pad.Position = new(14, 416);
            pad.Size = new(244, 244);
            pad.MouseFilter = MouseFilterEnum.Stop;
        }
        AddChild(pad);
        _targets[Move] = pad;
        pad.Draw += () =>
        {
            var center = pad.Size / 2;
            float radius = center.X - 4;
            pad.DrawCircle(center, radius, new Color("100e19c9"), antialiased: true);
            pad.DrawArc(center, radius, 0, Mathf.Tau, 64, new Color("dfbd80cc"), 3, true);
            for (int i = 0; i < 4; i++)
            {
                var axis = Vector2.Up.Rotated(i * Mathf.Pi / 2);
                var tip = center + axis * (radius - 12);
                var side = axis.Orthogonal() * 10;
                pad.DrawPolyline([tip - axis * 10 - side, tip, tip - axis * 10 + side], new Color("ebcd96"), 4, true);
            }
            var thumb = center + _stick * 68;
            pad.DrawCircle(thumb, 42, new Color("312732"), antialiased: true);
            pad.DrawCircle(thumb, 38, new Color(_stick.IsZeroApprox() ? "b08d5e" : "f0c985"), antialiased: true);
            pad.DrawArc(thumb, 38, 0, Mathf.Tau, 48, Colors.Ivory, 2, true);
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
        // Some devices deliver a primary pointer as mouse events. Native touches take priority.
        if (_walker != null && !_touchStick && input is InputEventMouse mouse)
        {
            if (mouse is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
            {
                if (click.Pressed && InStickArea(click.Position)) _mouseStick = true;
                else if (!click.Pressed && _mouseStick)
                {
                    ReleaseStick();
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
            if (!_mouseStick) return;
            Steer(mouse.Position);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is InputEventScreenTouch touch)
        {
            if (touch.Pressed && !touch.Canceled && !_input.MenuOpen)
            {
                foreach (var (action, control) in _targets)
                {
                    if (action == Move ? !InStickArea(touch.Position) :
                        !control.GetGlobalRect().HasPoint(touch.Position)) continue;
                    if (_skillTapped != null && control is SkillSlot slot && slot.Player.Build.Skills[slot.Index] == null)
                        return; // Allow the assignment popup via emulated mouse input.
                    foreach (var finger in _fingers.Values)
                        if (finger.Action == action) return;
                    _fingers[touch.Index] = (action, touch.Position);
                    if (action == Move)
                    {
                        _touchStick = true;
                        _mouseStick = false;
                        Steer(touch.Position);
                    }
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
                if (finger.Action == Move) ReleaseStick();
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

    private bool InStickArea(Vector2 point) => _walker == null
        ? _targets[Move].GetGlobalRect().HasPoint(point)
        : new Rect2(0, 350, 262, 370).HasPoint(point);

    private void ReleaseStick()
    {
        _mouseStick = _touchStick = false;
        Steer(_targets[Move].GetGlobalRect().GetCenter());
    }

    private void Steer(Vector2 position)
    {
        var pad = _targets[Move];
        _stick = ((position - pad.GetGlobalRect().GetCenter()) / 68).LimitLength();
        if (_stick.LengthSquared() < .01f) _stick = Vector2.Zero;
        if (_walker == null) _input.Stick = _stick;
        else
        {
            _walker.Destination = null;
            _walker.Stick = _stick;
        }
        pad.QueueRedraw();
    }

    public override void _Notification(int what)
    {
        if ((what != NotificationPaused && what != NotificationApplicationFocusOut) || (_fingers.Count == 0 && !_mouseStick)) return;
        ResetTouches();
    }

    internal void ResetTouches()
    {
        _input.Stop();
        _fingers.Clear();
        foreach (var control in _targets.Values) control.Modulate = Colors.White;
        ReleaseStick();
    }
}
