using Godot;
using System;
using System.IO;

public partial class Main : Node
{
    private readonly CanvasLayer _interface = new();
    private readonly CharacterMenu _menu = new();
    private readonly PauseMenu _pause = new();
    private Crypt? _crypt;
    private CharacterPanel? _panel;
    private ServicePanel? _services;
    private GameHud? _hud;
    internal string RunDirectory { get => _menu.RunDirectory; set => _menu.RunDirectory = value; }
    internal string BindingPath { get => _pause.BindingPath; set => _pause.BindingPath = value; }
    internal string VaultPath { get; set; } = ProjectSettings.GlobalizePath("user://shared-chest.json");

    public override void _Ready()
    {
        AddChild(_interface);
        _interface.AddChild(_menu);
        _menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        GetTree().AutoAcceptQuit = false;
        _menu.Play += hero => EnterCrypt(hero);
        _menu.Continue += ContinueRun;
        _pause.SaveRun = SaveRun;
        _interface.AddChild(_pause);
        _pause.VisibilityChanged += UpdateInput;
        _pause.ExitToTitle += LeaveCrypt;
        _pause.SettingsChanged += ApplySettings;
    }

    private bool SaveRun()
    {
        if (_crypt == null || _crypt.Finished) return true;
        try
        {
            RunSave.Write(_crypt, RunDirectory);
            return true;
        }
        catch (Exception error)
        {
            GD.PushWarning($"Failed to save character: {error.Message}");
            return false;
        }
    }

    private void ContinueRun(string path)
    {
        try
        {
            var run = RunSave.Read(path);
            EnterCrypt(new Hero(run.Name, run.Class, new Color(run.Mantle), run.Difficulty), run);
            // Consume only after restoration succeeds. A dead character must never be replayable.
            File.Delete(path);
        }
        catch (Exception error)
        {
            GD.PushWarning($"Failed to continue character: {error.Message}");
            LeaveCrypt();
            _menu.ShowError("Unable to continue. The save was left intact.");
        }
    }

    private void EnterCrypt(Hero hero, RunSave? run = null)
    {
        _menu.Hide();
        _crypt = GD.Load<PackedScene>("res://Scenes/Environment/Crypt.tscn").Instantiate<Crypt>();
        _crypt.Difficulty = hero.Difficulty;
        _crypt.Filter = _pause.Filter;
        _crypt.GetNode<Player>("Player").Configure(hero);
        AddChild(_crypt);
        if (run != null)
        {
            var player = _crypt.GetNode<Player>("Player");
            player.Build.Restore(run.Build);
            player.Restore(run.Player);
            _crypt.RestoreWave(run);
            player.GetNode<Camera2D>("Camera2D").ForceUpdateScroll();
        }
        _crypt.StartHunt();
        _hud = new GameHud { Name = "GameHud" };
        _interface.AddChild(_hud);
        _panel = new CharacterPanel();
        _interface.AddChild(_panel);
        _panel.Bind(_crypt.GetNode<Player>("Player"));
        _services = new ServicePanel();
        _interface.AddChild(_services);
        _services.Bind(_crypt, VaultPath);
        _panel.VisibilityChanged += UpdateInput;
        _services.VisibilityChanged += UpdateInput;
        _interface.MoveChild(_pause, -1);
        _hud.Bind(_crypt.GetNode<Player>("Player"), hero);
        if (TouchControls.Enabled)
        {
            var controls = new TouchControls();
            _hud.AddChild(controls);
            controls.Bind(_hud, _crypt.GetNode<Player>("Player"), _panel, _pause);
        }
        ApplySettings();
    }

    private bool MenuOpen => _pause.Visible || _panel?.Visible == true || _services?.Visible == true;

    private void UpdateInput()
    {
        if (_crypt == null || !_crypt.IsInsideTree()) return;
        var movement = _crypt.GetNode<MovementInput>("Player/MovementInput");
        movement.MenuOpen = MenuOpen;
        if (movement.MenuOpen) movement.Stop();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_crypt == null || !_crypt.Finished) return;
        var player = _crypt.GetNode<Player>("Player");
        var hero = player.Character;
        bool victory = player.Health.Current > 0;
        string summary = $"{hero.Name}   ·   Level {player.Build.Level}   ·   Wave {_crypt.Wave}/{Crypt.FinalWave}   ·   {player.Build.Gold} gold";
        if (!victory)
        {
            ShowDeathDialog(summary, hero);
            return;
        }
        LeaveCrypt();
        _menu.ShowVictory(summary, hero);
    }

    private void ShowDeathDialog(string summary, Hero hero)
    {
        _panel?.Hide();
        _services?.Hide();
        _pause.Hide();
        GetTree().Paused = true;
        var shade = new ColorRect
        {
            Name = "DeathDialog", Color = new Color("09071088"),
            ProcessMode = ProcessModeEnum.WhenPaused
        };
        _interface.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = new Panel { Size = new(520, 210) };
        card.AddThemeStyleboxOverride("panel", MenuStyle.Frame("19151f", "b58152"));
        shade.AddChild(card);
        card.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.KeepSize);

        void CenterText(string text, int y, int size, string color)
        {
            var label = new Label
            {
                Text = text, Position = new(12, y), Size = new(496, 0),
                HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color(color),
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
            };
            label.AddThemeFontSizeOverride("font_size", size);
            card.AddChild(label);
        }
        CenterText("You died", 20, 36, "edbd87");
        CenterText(summary, 82, 16, "e4d8c9");

        void Close()
        {
            shade.Hide();
            shade.QueueFree();
            GetTree().Paused = false;
            LeaveCrypt();
        }
        var retry = MenuStyle.ActionButton(card, "Retry", 32, 130, 220, () =>
        {
            Close();
            EnterCrypt(hero);
        }, true);
        retry.Name = "DeathRetry";
        MenuStyle.ActionButton(card, "Main Menu", 268, 130, 220, Close).Name = "DeathMainMenu";
        retry.GrabFocus();
    }

    private void ApplySettings()
    {
        if (_hud == null || _crypt == null) return;
        _hud.Visible = _pause.ShowHud;
        _hud.RefreshBindings();
        _crypt.GetNode<Camera2D>("Player/Camera2D").Zoom = Vector2.One * _pause.Zoom;
    }

    public override void _Notification(int what)
    {
        if (!IsInsideTree()) return;
        if (what == NotificationWMCloseRequest)
        {
            if (SaveRun()) GetTree().Quit();
            else _pause.Open();
            return;
        }
        if (!TouchControls.Enabled) return;
        if (what == NotificationWMGoBackRequest)
        {
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = down }, true);
        }
        if ((what == NotificationApplicationPaused || what == NotificationApplicationFocusOut) &&
            _crypt != null && !_crypt.Finished && !GetTree().Paused) _pause.OpenSettings();
    }

    public override void _Input(InputEvent input)
    {
        if (MenuOpen) return;
        if (input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            if (_crypt == null) _menu.ShowTitle();
            else _pause.Open();
        }
        else if (input is InputEventKey) Shortcut(input);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventMouseButton) Shortcut(input);
    }

    private void Shortcut(InputEvent input)
    {
        if (MenuOpen || _crypt == null || _crypt.Finished || GetTree().Paused || !input.IsPressed() || input.IsEcho()) return;
        var action = Keybinds.Resolve(input);
        if (action is Command.Wave or Command.AltWave)
        {
            _crypt.SetAutoWaves(false);
            _crypt.StartNextWave();
        }
        else if (action is >= Command.Flask1 and <= Command.Flask5)
        {
            var player = _crypt.GetNode<Player>("Player");
            player.Build.UseFlask(action - Command.Flask1, player.Health, player.Mana);
        }
        else if (action == Command.Loot) _crypt.Filter.ToggleVisibility();
        else if (action == Command.Filter) _pause.OpenFilter();
        else if (action == Command.Pause) _pause.Open();
        else if (Keybinds.Page(action) != Key.None) _panel!.Open(Keybinds.Page(action));
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void LeaveCrypt()
    {
        _crypt?.GetParent().RemoveChild(_crypt);
        _crypt?.QueueFree();
        _crypt = null;
        _services?.QueueFree();
        _services = null;
        _panel?.QueueFree();
        _panel = null;
        _hud?.GetParent().RemoveChild(_hud);
        _hud?.QueueFree();
        _hud = null;
        _menu.ShowTitle();
    }
}
