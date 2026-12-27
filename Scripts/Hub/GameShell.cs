using Godot;
using System;
using System.IO;
using System.Linq;

public partial class GameShell : Node
{
    public Profile Account { get; private set; } = null!;
    private ProfileStore _store = null!;
    private string _directory = "";
    private readonly Sound _sound = new();
    private readonly ConfigFile _preferences = new();
    private readonly CanvasLayer _ui = new() { Layer = 15 };
    private readonly ColorRect _panel = new() { Color = new Color("080c16b8"), MouseFilter = Control.MouseFilterEnum.Stop };
    private Control _content = null!;
    private Panel? _window;
    private readonly Label _hint = new() { Position = new(32, 23) };
    private Haven? _haven;
    private SurvivalMode? _mode;
    private string _message = "";
    private bool _unsaved;
    private int _slot;
    private bool _hard;
    private int _seed;
    private Key _page;
    private Action? _settingsBack;
    private bool _pauseMenuOpen;
    public bool IsSettingsOpen => _settingsBack != null && _panel.Visible;

    public override void _Ready()
    {
        _directory = ProjectSettings.GlobalizePath("user://");
        if (OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--playtest"))
            _directory = Path.Combine(_directory, "playtest");
        Directory.CreateDirectory(_directory);
        _preferences.Load(Path.Combine(_directory, "preferences.cfg"));
        _slot = Math.Clamp((int)_preferences.GetValue("game","slot", 1), 1, 3);
        AddChild(_sound);
        ApplyOptions(true);
        AddChild(_ui);
        _ui.AddChild(_hint);
        _ui.AddChild(_panel);
        _panel.Theme = Art.InterfaceTheme;
        _hint.Theme = Art.InterfaceTheme;
        _hint.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color("101628e8"), ContentMarginLeft = 10, ContentMarginRight = 10,
            ContentMarginTop = 6, ContentMarginBottom = 6
        });
        _hint.AddThemeFontSizeOverride("font_size", 18);
        MainMenu();
    }

    private void Preferences()
    {
        _preferences.SetValue("game", "slot", _slot);
        if (_preferences.Save(Path.Combine(_directory, "preferences.cfg")) != Error.Ok)
            _message = "Could not save settings";
    }

    // All in-game menus are compact, centered dialogs. Their authored 1280x720
    // layout is scaled uniformly into the frame, preserving spacing at every resolution.
    private void Clear(bool modal = true)
    {
        foreach (var child in _panel.GetChildren())
        {
            _panel.RemoveChild(child);
            child.QueueFree();
        }
        _panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _panel.Color = modal ? new Color("080c16b8") : new Color("101728fa");
        _window = null;
        _content = new Control { Size = new(1280, 720), MouseFilter = Control.MouseFilterEnum.Pass };
        if (modal)
        {
            _window = new Panel
            {
                Position = new(100, 55), Size = new(1080, 610), Theme = Art.InterfaceTheme,
                MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true
            };
            _window.AddThemeStyleboxOverride("panel", Art.Frame("111925f5", "806b50"));
            _content.Position = new(2, 2);
            _content.Scale = new(.84f, .84f);
            _window.AddChild(_content);
            _panel.AddChild(_window);
        }
        else
        {
            _content.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _panel.AddChild(_content);
        }
        _panel.Show();
        GetTree().Paused = true;
    }

    private void Text(int x, int y, string value, int size = 17, string tint = "d7e3f6")
    {
        var label = new Label { Position = new(x,y), Text = value, Modulate = new Color(tint) };
        label.AddThemeFontSizeOverride("font_size", size);
        _content.AddChild(label);
    }

    private void CenterText(int x, int y, int width, string value, int size = 18, string tint = "d7e3f6")
    {
        var label = new Label
        {
            Position = new(x, y), Size = new(width, size + 14), Text = value,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Modulate = new Color(tint)
        };
        label.AddThemeFontSizeOverride("font_size", size);
        _content.AddChild(label);
    }

    private PanelContainer Surface(int x, int y, int width, int height)
    {
        var surface = new PanelContainer
        {
            Position = new(x, y), Size = new(width, height), Theme = Art.InterfaceTheme,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        surface.AddThemeStyleboxOverride("panel", Art.Frame("111925ed", "554a3d"));
        _content.AddChild(surface);
        return surface;
    }

    private void Button(int x, int y, int width, string name, Action action, bool enabled = true,
        Item? item = null, bool selected = false, int glyph = -1)
    {
        var b = new Button { Text = name, Position = new(x,y), Size = new(width,42), Disabled = !enabled,
            FocusMode = Control.FocusModeEnum.None, ClipText = true,
            TooltipText = item == null ? "" : InventoryView.Describe(item) };
        b.AddThemeFontSizeOverride("font_size", 16);
        b.Alignment = HorizontalAlignment.Center;
        b.AddThemeColorOverride("font_color", item == null ? Colors.AliceBlue : LootView.Tint(item));
        Art.Dress(b, selected, item != null ? Art.Icon(Art.Glyph(item.Definition.Id)) : glyph >= 0 ? Art.Icon(glyph) : null);
        b.Pressed += () => Sound.Play(Cue.Click);
        b.Pressed += () => Callable.From(() => { if (IsInstanceValid(b) && b.IsInsideTree()) action(); }).CallDeferred();
        _content.AddChild(b);
    }

    private void MainMenu()
    {
        _pauseMenuOpen = false;
        _settingsBack = null;
        Clear(modal: false);
        _hint.Hide();
        _store = new ProfileStore(Path.Combine(_directory, $"slot-{_slot}"));
        var mural = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        mural.Draw += () =>
        {
            foreach (int side in new[] {-1,1})
            {
                var p = new Vector2(640 + side * 406,350);
                var metal = new Color("806145");
                mural.DrawLine(p + new Vector2(0,-310),p + new Vector2(0,310),metal,1);
                for (int j = 0; j < 3; j++)
                    mural.DrawArc(p,139+5*j,-1.36f,4.48f,80,metal,j==1 ? 3 : 1);
                mural.DrawTextureRectRegion(Art.Actors,new(p-new Vector2(128,160),new Vector2(256,320)),
                    new(0,side<0 ? 0 : 400,32,40));
                mural.DrawTextureRect(Art.Icon(23),new(p+new Vector2(-24,-227),new Vector2(48,48)),false);
            }
        };
        _content.AddChild(mural);
        Surface(405, 175, 470, 365);
        Text(440, 58, "S P L A T", 50, "f1cf8f");
        Text(440, 139, "THE WAYFARER'S REST", 19, "8de6d0");
        Button(440, 199, 400, $"Profile slot {_slot} / 3     •     Next", () =>
        {
            _slot = _slot % 3 + 1;
            Preferences();
            _message = "";
            MainMenu();
        });
        Button(440, 252, 400, "Continue   /   Enter Haven", () => Load(false), _store.Exists);
        if (!_store.Exists)
        {
            Button(440, 312, 400, "New game   /   Choose class", () => Creation(true,Calling.All[0],""));
        }
        else
        {
            Button(440, 305, 400, "Characters   /   Select or create", () =>
            {
                var profile = _store.Read();
                if (profile == null) { _message = _store.Error; MainMenu(); return; }
                Account = profile;
                Roster();
            });
            Button(440, 360, 400, "Restore previous save…", () =>
            {
                var old = _store.Read(true);
                if (old == null) { _message = _store.Error; MainMenu(); return; }
                Clear();
                Text(330, 225, $"Backup    /    {old.Hero.Name}    Level {old.Hero.Level}    {old.Pack.Gold} gold", 23);
                Text(330, 285, "Restore this older version? The current file will be archived.");
                Button(330, 353, 290, "Restore backup", () => Load(true));
                Button(636, 353, 290, "Cancel", MainMenu);
            }, File.Exists(_store.Backup));
        }
        Button(440, 416, 400, "Settings", Settings);
        Button(440, 470, 400, "Exit", _sound.Close);
        Text(95, 615, Short(_message), 16, "ffb28d");
    }

    private static string Short(string value) => value.Length <= 110 ? value : value[..107] + "...";

    private void Load(bool backup)
    {
        var profile = _store.Read(backup);
        if (profile == null || (backup && !_store.Save(profile, recover: true)))
        {
            if (_haven != null) { _message = _store.Error; Render(); return; }
            _message = $"Unable to load. {_store.Error}";
            MainMenu();
            return;
        }
        Account = profile;
        _unsaved = false;
        _message = backup ? "Backup restored" : "";
        Return();
    }

    public bool Save(bool create = false)
    {
        _unsaved = !_store.Save(Account, create);
        if (_unsaved) _message = "Save failed. " + _store.Error;
        return !_unsaved;
    }

    private void LeaveHub()
    {
        if (_haven != null) { RemoveChild(_haven); _haven.QueueFree(); _haven = null; }
        _hint.Hide();
    }

    public void Return()
    {
        if (_mode != null)
        {
            if (_unsaved) Save();
            RemoveChild(_mode);
            _mode.QueueFree();
            _mode = null;
        }
        LeaveHub();
        _haven = GD.Load<PackedScene>("res://Scenes/Haven.tscn").Instantiate<Haven>();
        _haven.ProcessMode = ProcessModeEnum.Pausable;
        _haven.Actor.Gear = Account.Pack;
        AddChild(_haven);
        _haven.AddChild(new InventoryView { Player = _haven.Actor, Hub = this });
        Resume();
    }

    private void Resume()
    {
        _pauseMenuOpen = false;
        _settingsBack = null;
        _panel.Hide();
        _hint.Show();
        GetTree().Paused = false;
        _page = Key.None;
        RefreshActor();
    }

    private void PauseMenu()
    {
        if (_haven == null) return;
        _pauseMenuOpen = true;
        _hint.Hide();
        Clear();
        CenterText(300, 112, 680, "PAUSED", 36, "f1cf8f");
        CenterText(300, 166, 680, "Your adventure is paused.", 18, "aab8ca");
        Button(440, 238, 400, "Resume", Resume);
        Button(440, 294, 400, "Settings", () => OpenSettings(PauseMenu));
        Button(440, 350, 400, "Return to Main Menu", ConfirmMainMenu);
        CenterText(340, 424, 600, "Your progress is saved automatically.", 14, "b5a18b");
    }

    private void ConfirmMainMenu()
    {
        _pauseMenuOpen = true;
        Clear();
        CenterText(270, 160, 740, "RETURN TO MAIN MENU?", 30, "f1cf8f");
        CenterText(270, 218, 740, "You can continue from your latest saved progress.", 17);
        Button(440, 300, 400, "Yes, Return to Main Menu", LeaveToMainMenu);
        Button(440, 356, 400, "Cancel", PauseMenu);
    }

    public void LeaveToMainMenu()
    {
        // A run is intentionally not committed here; the last hub save remains authoritative.
        if (_haven != null && !Save())
        {
            _message = "Could not save. " + _store.Error;
            PauseMenu();
            return;
        }
        if (_mode != null)
        {
            RemoveChild(_mode);
            _mode.QueueFree();
            _mode = null;
        }
        LeaveHub();
        _settingsBack = null;
        _pauseMenuOpen = false;
        _message = "";
        MainMenu();
    }

    public void RefreshActor()
    {
        var actor = _haven!.Actor;
        actor.Body.SetGear(Account.Pack.Bonuses());
        actor.Body.Restore();
    }

    public override void _Process(double delta)
    {
        if (_haven == null || _panel.Visible) return;
        var h = Account.Hero;
        var key = _haven.Nearest();
        string hints = (bool)_preferences.GetValue("game","hints", true)
            ? $"{Binding("inventory")} pack    {Binding("character")} stats    {Binding("passives")} training    {Binding("skills")} skills    B stash    M merchant    K forge    G gate    Esc menu" : "";
        _hint.Text = $"HAVEN    /    {h.Name}    Lv {h.Level}      {Account.Pack.Gold} gold    {Account.Pack.Iron} iron\n" +
            hints + "\n" + (key == Key.None ? "" : $"F   {Haven.Stations.First(s => s.Key == key).Name}") +
            (_unsaved ? "\n" + Short(_message) : "");
    }

    public void OpenSettings(Action returnToCaller)
    {
        _settingsBack = returnToCaller;
        Settings();
    }

    private void BackFromSettings()
    {
        if (_settingsBack is not { } back) { MainMenu(); return; }
        _settingsBack = null;
        _panel.Hide();
        back();
    }

    public override void _Input(InputEvent input)
    {
        if (_capture == null && _settingsBack != null && _panel.Visible && input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            BackFromSettings();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_capture != null && input is InputEventKey { Pressed: true, Echo: false } pressed) { Capture(pressed); return; }
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (_haven != null && key.Keycode == Key.Escape)
        {
            var inventory = _haven.GetChildren().OfType<InventoryView>().FirstOrDefault();
            if (inventory?.CloseFromEscape() == true)
            {
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        if (_haven == null) return;
        if (_panel.Visible)
        {
            if (key.Keycode == Key.Escape)
            {
                // Escape unwinds the topmost UI layer first. Settings returns to
                // its caller; any open service/dialog closes; the pause dialog
                // itself resumes gameplay.
                if (_settingsBack != null) BackFromSettings();
                else if (_page != Key.None) Resume();
                else if (_pauseMenuOpen) Resume();
                else PauseMenu();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (GetTree().Paused) return;
        Key page = key.Keycode == Key.F ? _haven.Nearest() :
            Shortcut(key,"skills") ? Key.J : Shortcut(key,"passives") ? Key.C :
            key.Keycode is Key.C or Key.J ? Key.None : key.Keycode;
        if (page == Key.Escape)
        {
            if (!Save()) return;
            PauseMenu();
        }
        else if (page is Key.G or Key.B or Key.M or Key.C or Key.K or Key.J ||
            (OS.IsDebugBuild() && key.CtrlPressed && page == Key.P))
        {
            _page = page;
            _selected = -1;
            if (!_unsaved) _message = "";
            Render();
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
