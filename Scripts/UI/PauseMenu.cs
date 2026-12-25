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
    public LootFilter Filter { get; } = new();
    private readonly Control _loot = new();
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
        foreach (var page in new[] { _home, _controls, _settings, _loot, _confirm })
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
        hud.Disabled = TouchControls.Enabled;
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
        Row(_settings, "Loot Filter   [L]", 2, OpenFilter);
        BuildFilter();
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
        foreach (var page in new[] { _home, _controls, _settings, _loot, _confirm })
            page.Visible = page == selected;
        foreach (var child in selected.GetChildren())
            if (child is Button button)
            {
                button.GrabFocus();
                break;
            }
    }

    private void BuildFilter()
    {
        Heading(_loot, "Ground loot");
        int page = 0;
        var groups = new Control[(Crafting.Bases.Length + 2) / 3];
        for (int i = 0; i < groups.Length; i++)
        {
            groups[i] = new Control { Visible = i == 0 };
            _loot.AddChild(groups[i]);
        }
        var cycle = ActionButton(_loot, "FilterPage", 18, 68, 404, null);
        cycle.Size = new(404,38);
        cycle.Text = $"Gear types  1/{groups.Length}   →";
        cycle.Pressed += () =>
        {
            groups[page].Hide();
            page = (page + 1) % groups.Length;
            groups[page].Show();
            cycle.Text = $"Gear types  {page+1}/{groups.Length}   →";
        };
        foreach (var quality in Enum.GetValues<Quality>())
        {
            int y = 115 + (int)quality * 56;
            _loot.AddChild(new Label { Text = quality.ToString(), Position = new(18,y+12),
                Modulate = LootDrop.Tint(quality) });
            foreach (var slot in Crafting.Bases)
            {
                var button = ActionButton(groups[(int)slot / 3], $"{quality}{slot}", 100 + (int)slot % 3 * 108, y, 104,
                    () => Filter.Toggle(quality, slot));
                button.Size = new(104,46);
                button.AddThemeFontSizeOverride("font_size", 14);
                void Update()
                {
                    bool show = Filter.Includes(quality, slot);
                    button.Text = $"{(show ? "+" : "−")} {Crafting.Label(slot)}";
                    button.Modulate = show ? LootDrop.Tint(quality) : new Color("998f99");
                }
                Filter.Changed += Update;
                Update();
            }
        }
        var gold = ActionButton(_loot, "GoldLabels", 18, 288, 144, Filter.ToggleGold);
        var pickup = ActionButton(_loot, "FilterPickup", 172, 288, 250, Filter.TogglePickup);
        var hint = new Label();
        Note(_loot, hint, 348);
        void UpdateOptions()
        {
            gold.Text = Filter.ShowGold ? "Gold visible" : "Gold hidden";
            pickup.Text = Filter.SkipExcluded ? "Pick up matching gear" : "Pick up all gear";
            hint.Text = Filter.Hidden ? "Z has hidden all drops. Press Z in play to show." : "Z toggles visibility. Gold always collects.";
        }
        Filter.Changed += UpdateOptions;
        UpdateOptions();
        ActionButton(_loot, "Reset Filter", 18, 399, 195, Filter.Reset);
        ActionButton(_loot, "Done", 227, 399, 195, Resume, true);
    }

    public void OpenFilter()
    {
        Open();
        Display(_loot);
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
            else if (_home.Visible || _loot.Visible) Resume();
            else Home();
            return;
        }
        if (_loot.Visible && input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.L })
        {
            GetViewport().SetInputAsHandled();
            Resume();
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
        if (code is >= Key.Key1 and <= Key.Key5 or Key.I or Key.P or Key.C or Key.G or Key.Z or Key.L || MovementInput.SkillSlot(code) >= 0)
        {
            _hint.Text = "Reserved for flasks, skills or menus.";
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
