using Godot;
using System;
using static MenuStyle;

public partial class PauseMenu : ColorRect
{
    internal Func<bool>? SaveRun;
    internal bool ExpeditionMode { get; init; }
    internal bool TitleOnly { get; init; }
    internal Action? ReturnToRefuge;
    internal bool InRun;
    private Button? _return;
    private Action? _refreshSettings;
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
    public string BindingPath { get; set; } = "user://keybinds.cfg";
    private readonly Button[] _bindings = new Button[(int)Command.None];
    private readonly Button _category = new();
    private int _group;
    private static readonly string[] Groups = ["Movement", "Skills & waves", "Flasks & utility", "Character", "Alternate keys & trinkets"];
    private static readonly int[] Starts = [0, 7, 14, 21, 25, 32];
    private static readonly string[] Labels =
    [
        "Move up", "Move down", "Move left", "Move right", "Move to cursor", "Basic attack", "Interact",
        "Skill 1", "Skill 2", "Skill 3", "Skill 4", "Next wave", "Show / hide loot", "Loot filter",
        "Flask 1", "Flask 2", "Flask 3", "Flask 4", "Flask 5", "Inspect rolls", "Menu (also Esc)",
        "Inventory", "Skill Tree", "Character stats", "Gems", "Move up", "Move down", "Move left", "Move right", "Next wave", "Trinket 1", "Trinket 2"
    ];
    private int _capture = -1;
    private bool _quit;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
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

        Heading(_home, "Game Menu");
        if (!ExpeditionMode) Note(_home, new Label { Text = "Game paused." });
        Row(_home, "Resume", 0, Resume, true);
        Row(_home, "Controls", 1, () => Display(_controls));
        Row(_home, "Settings", 2, OpenSettings);
        Row(_home, "Exit to Main Menu", 3, () => Confirm(false));
        Row(_home, "Quit Game", 4, () => Confirm(true));

        if (ExpeditionMode)
        {
            _return = ActionButton(_home, "Abandon run", 40, 423, 360, () => {
                Resume();
                ReturnToRefuge?.Invoke();
            });
            _return.Size = new(360,44);
        }
        Keybinds.Load(BindingPath);
        _category.Name = "BindingPage";
        _category.Position = new(65,14);
        _category.Size = new(310,42);
        _controls.AddChild(_category);
        void Cycle(int step)
        {
            _group = (_group + step + Groups.Length) % Groups.Length;
            RefreshKeys();
        }
        _category.Pressed += () => Cycle(1);
        ActionButton(_controls, "PreviousKeys", 12, 14, 48, () => Cycle(-1)).Text = "‹";
        ActionButton(_controls, "NextKeys", 380, 14, 48, () => Cycle(1)).Text = "›";
        for (int i = 0; i < _bindings.Length; i++)
        {
            int index = i;
            int row = i - Starts[Array.FindLastIndex(Starts, first => first <= index)];
            _bindings[i] = ActionButton(_controls, "Bind" + (Command)i, 24, 70 + row * 43, 392, () =>
            {
                _capture = index;
                RefreshKeys();
            });
            _bindings[i].Size = new(392,39);
        }
        ActionButton(_controls, "Reset bindings", 24, 378, 190, () => Changed(Keybinds.Save(BindingPath)));
        ActionButton(_controls, "Back", 226, 378, 190, Home);
        Note(_controls, _hint);
        _hint.AddThemeFontSizeOverride("font_size", 14);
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
            if (ExpeditionMode) SavePreferences();
            SettingsChanged?.Invoke();
        }
        _refreshSettings = UpdateSettings;
        if (ExpeditionMode) LoadPreferences();
        UpdateSettings();
        Row(_settings, "Loot Filter", 2, OpenFilter);
        Row(_settings, "Keybinds", 3, () => Display(_controls));
        BuildFilter();
        if (ExpeditionMode) Filter.Changed += SavePreferences;
        Row(_settings, "Back", 4, Home);
        Note(_settings, new Label { Text = "Keybinds save automatically on this device." });

        Heading(_confirm, ExpeditionMode ? "Leave game?" : "Save and leave?");
        Note(_confirm, _prompt, 140);
        Row(_confirm, "Cancel", 3, Home);
        Row(_confirm, "Confirm", 4, () =>
        {
            if (SaveRun?.Invoke() != true)
            {
                _prompt.Text = "Save failed. Check disk space and try again.";
                return;
            }
            Resume();
            if (_quit) GetTree().Quit();
            else ExitToTitle?.Invoke();
        }, true);
    }

    private bool _reading;
    private void LoadPreferences()
    {
        using var config = new ConfigFile();
        if (config.Load(BindingPath + ".display") != Error.Ok) return;
        _reading = true;
        Zoom = Mathf.Clamp(config.GetValue("display","zoom",1f).AsSingle(),1,1.5f);
        ShowHud = config.GetValue("display","hud",true).AsBool();
        Filter.Reset();
        if (!config.GetValue("loot","gold",true).AsBool()) Filter.ToggleGold();
        if (config.GetValue("loot","skip",false).AsBool()) Filter.TogglePickup();
        foreach (var quality in Enum.GetValues<Quality>())
            foreach (var slot in Crafting.Bases)
                if (!config.GetValue("loot",$"{quality}-{slot}",true).AsBool()) Filter.Toggle(quality,slot);
        _reading = false;
    }

    private void SavePreferences()
    {
        if (_reading) return;
        using var config = new ConfigFile();
        config.SetValue("display","zoom",Zoom);
        config.SetValue("display","hud",ShowHud);
        config.SetValue("loot","gold",Filter.ShowGold);
        config.SetValue("loot","skip",Filter.SkipExcluded);
        foreach (var quality in Enum.GetValues<Quality>())
            foreach (var slot in Crafting.Bases)
                if (!Filter.Includes(quality,slot)) config.SetValue("loot",$"{quality}-{slot}",false);
        if (config.Save(BindingPath + ".display") != Error.Ok) GD.PushWarning("Could not save preferences");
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
        Heading(_loot, ExpeditionMode ? "Expedition loot" : "Ground loot");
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
            for (int i = 0; i < Crafting.Bases.Length; i++)
            {
                var slot = Crafting.Bases[i];
                var button = ActionButton(groups[i / 3], $"{quality}{slot}", 100 + i % 3 * 108, y, 104,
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
            hint.Text = Filter.Hidden ? "Loot hidden. Toggle visibility in play to show." : "Gold always collects.";
        }
        Filter.Changed += UpdateOptions;
        UpdateOptions();
        ActionButton(_loot, "Reset Filter", 18, 399, 195, Filter.Reset);
        ActionButton(_loot, "Done", 227, 399, 195, Resume, true);
    }

    public void OpenFilter()
    {
        Show();
        Display(_loot);
    }

    private void Home()
    {
        if (TitleOnly) { if (_controls.Visible) Display(_settings); else Resume(); return; }
        if (_return != null) _return.Visible = InRun;
        GetTree().Paused = true;
        Display(_home);
    }

    public void OpenSettings()
    {
        if (TitleOnly)
        {
            LoadPreferences();
            _refreshSettings?.Invoke();
            RefreshKeys();
        }
        Show();
        Display(_settings);
        GetTree().Paused = true;
    }

    public void Open()
    {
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
        _prompt.Text = quit ? "Save this character and quit?" : "Save this character and return to the title?";
        if (ExpeditionMode) _prompt.Text = InRun ? "Leaving forfeits your pending haul." : "Secured progress is saved automatically.";
        Display(_confirm);
    }

    private void RefreshKeys()
    {
        string group = ExpeditionMode && _group == 1 ? "Skills & loot" : Groups[_group];
        _category.Text = $"{group}    {_group+1}/{Groups.Length}";
        _hint.Text = _capture < 0 ? "Choose an action. Assigned keys swap automatically." : "Press a key or mouse button. Esc cancels.";
        for (int i = 0; i < _bindings.Length; i++)
        {
            bool unused = ExpeditionMode && (Command)i is Command.Move or Command.Wave or Command.AltWave;
            _bindings[i].Visible = !unused && i >= Starts[_group] && i < Starts[_group+1];
            _bindings[i].Text = Labels[i] + "     ·     " + (i == _capture ? "Listening…" : Keybinds.Label((Command)i));
        }
    }

    private void Changed(bool saved)
    {
        _capture = -1;
        RefreshKeys();
        if (!saved) _hint.Text = "Could not save. Changes apply for this session.";
        SettingsChanged?.Invoke();
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (input.IsActionPressed("ui_cancel") || input is InputEventKey { Pressed:true, Keycode:Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            if (_capture >= 0)
            {
                _capture = -1;
                RefreshKeys();
            }
            else if (_home.Visible || _loot.Visible || TitleOnly) Resume();
            else Home();
            return;
        }
        if (_loot.Visible && input is InputEventKey { Pressed: true, Echo: false } && Keybinds.Resolve(input) == Command.Filter)
        {
            GetViewport().SetInputAsHandled();
            Resume();
            return;
        }
        if (_capture < 0) return;
        GetViewport().SetInputAsHandled();
        long code = Keybinds.Code(input);
        if (code != 0 && input.IsPressed() && !input.IsEcho()) Changed(Keybinds.Save(BindingPath, (Command)_capture, code));
    }
}
