using Godot;
using System;
using static MenuStyle;

public partial class PauseMenu : ColorRect
{
    public event Action? ExitToTitle;
    public event Action? SettingsChanged;
    public bool ShowHud { get; private set; } = true;
    public float Zoom { get; private set; } = 1;

    private readonly Control _home = new();
    private readonly Control _controls = new();
    private readonly Control _settings = new();
    private readonly Control _confirm = new();
    private readonly Label _prompt = new();
    private readonly Label _hint = new();
    private readonly string[] _directions = ["Up", "Down", "Left", "Right"];
    private readonly Key[] _keys = [Key.W, Key.S, Key.A, Key.D];
    private readonly Button[] _bindings = new Button[4];
    private int _capture = -1;
    private bool _quit;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.WhenPaused;
        Color = new Color("07050bd4");
        Hide();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new Panel { Size = new(440, 484) };
        panel.AddThemeStyleboxOverride("panel", Frame("14111b","b48250"));
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        foreach (var page in new[] { _home, _controls, _settings, _confirm })
        {
            panel.AddChild(page);
            page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            page.Hide();
        }

        Heading(_home, "Paused");
        Row(_home, "Resume", 0, Resume, true);
        Row(_home, "Controls", 1, () => Display(_controls));
        Row(_home, "Settings", 2, () => Display(_settings));
        Row(_home, "Exit to Main Menu", 3, () => Confirm(false));
        Row(_home, "Quit Game", 4, () => Confirm(true));

        Heading(_controls, "Movement");
        for (int i = 0; i < _keys.Length; i++)
        {
            int index = i;
            _bindings[i] = Row(_controls, "Bind" + _directions[i], i, () =>
            {
                _capture = index;
                _hint.Text = "Press a letter or number. Esc cancels.";
                RefreshKeys();
            });
        }
        Row(_controls, "Back", 4, Home);
        Note(_controls, _hint);
        RefreshKeys();

        Heading(_settings, "Settings");
        var hud = Row(_settings, "Show HUD", 0);
        var zoom = Row(_settings, "Camera Zoom", 1);
        hud.Pressed += ToggleHud;
        void ToggleHud()
        {
            ShowHud = !ShowHud;
            UpdateSettings();
        }
        zoom.Pressed += () =>
        {
            Zoom = Zoom >= 1.5f ? 1 : Zoom + .25f;
            UpdateSettings();
        };
        void UpdateSettings()
        {
            hud.Text = ShowHud ? "HUD     On" : "HUD     Off";
            zoom.Text = $"Camera zoom     {Zoom * 100:0}%";
            SettingsChanged?.Invoke();
        }
        UpdateSettings();
        Row(_settings, "Back", 4, Home);
        Note(_settings, new Label { Text = "Changes last until you quit the game." });

        Heading(_confirm, "End this run?");
        Note(_confirm, _prompt, 140);
        Row(_confirm, "Cancel", 3, Home);
        Row(_confirm, "Confirm", 4, () =>
        {
            Resume();
            if (_quit) GetTree().Quit();
            else ExitToTitle?.Invoke();
        }, true);
    }

    private static void Heading(Control page, string title)
    {
        var label = new Label { Text = title, Modulate = new Color("edc68e") };
        label.AddThemeFontSizeOverride("font_size", 32);
        Note(page, label, 28);
    }

    private static void Note(Control page, Label label, int y = 432)
    {
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.Position = new(0,y);
        label.Size = new(440,32);
        page.AddChild(label);
    }

    private static Button Row(Control page, string text, int row, Action? action = null, bool primary = false) =>
        ActionButton(page, text, 40, 98 + row * 66, 360, action, primary);

    private void Display(Control selected)
    {
        foreach (var page in new[] { _home, _controls, _settings, _confirm })
            page.Visible = page == selected;
        foreach (var child in selected.GetChildren())
            if (child is Button button)
            {
                button.GrabFocus();
                break;
            }
    }

    private void Home() => Display(_home);

    public void Open()
    {
        GetTree().Paused = true;
        Show();
        Home();
    }

    private void Resume()
    {
        Hide();
        GetTree().Paused = false;
    }

    private void Confirm(bool quit)
    {
        _quit = quit;
        _prompt.Text = quit ? "Quit the game? Progress will be lost." : "Return to title? Progress will be lost.";
        Display(_confirm);
    }

    private void RefreshKeys()
    {
        if (_capture < 0) _hint.Text = "Left click moves. Hold right click to repeat attacks.";
        for (int i = 0; i < _keys.Length; i++)
            _bindings[i].Text = i == _capture ? "Listening..." :
                $"Move {_directions[i]}     ·     {OS.GetKeycodeString(_keys[i])} / {_directions[i]} arrow";
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            if (_capture >= 0)
            {
                _capture = -1;
                RefreshKeys();
            }
            else if (_home.Visible) Resume();
            else Home();
            return;
        }
        if (_capture < 0) return;
        GetViewport().SetInputAsHandled();
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        var code = key.PhysicalKeycode;
        if (code is not (>= Key.A and <= Key.Z or >= Key.Key0 and <= Key.Key9))
        {
            _hint.Text = "Use a letter or number. Esc cancels.";
            return;
        }
        if (code is Key.I or Key.P or Key.C || MovementInput.SkillSlot(code) >= 0)
        {
            _hint.Text = "Reserved for skills or character panels.";
            return;
        }
        int used = Array.IndexOf(_keys, code);
        if (used >= 0 && used != _capture)
        {
            _hint.Text = $"Already used for {_directions[used]}. Try another key.";
            return;
        }
        string action = "move_" + _directions[_capture].ToLowerInvariant();
        InputMap.ActionEraseEvent(action, new InputEventKey { PhysicalKeycode = _keys[_capture] });
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = code });
        _keys[_capture] = code;
        _capture = -1;
        RefreshKeys();
    }
}
