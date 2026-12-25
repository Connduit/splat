using Godot;

public partial class Main : Node
{
    private readonly CanvasLayer _interface = new();
    private readonly CharacterMenu _menu = new();
    private readonly PauseMenu _pause = new();
    private Crypt? _crypt;
    private CharacterPanel? _panel;
    private ServicePanel? _services;
    private GameHud? _hud;

    public override void _Ready()
    {
        AddChild(_interface);
        _interface.AddChild(_menu);
        _menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.Play += EnterCrypt;
        _interface.AddChild(_pause);
        _pause.ExitToTitle += LeaveCrypt;
        _pause.SettingsChanged += ApplySettings;
    }

    private void EnterCrypt(Hero hero)
    {
        _menu.Hide();
        _crypt = GD.Load<PackedScene>("res://Scenes/Environment/Crypt.tscn").Instantiate<Crypt>();
        _crypt.Difficulty = hero.Difficulty;
        _crypt.Filter = _pause.Filter;
        _crypt.GetNode<Player>("Player").Configure(hero);
        AddChild(_crypt);
        _crypt.StartHunt();
        _hud = new GameHud { Name = "GameHud" };
        _interface.AddChild(_hud);
        _panel = new CharacterPanel();
        _interface.AddChild(_panel);
        _panel.Bind(_crypt.GetNode<Player>("Player"));
        _services = new ServicePanel();
        _interface.AddChild(_services);
        _services.Bind(_crypt);
        _interface.MoveChild(_pause, -1);
        _hud.Bind(_crypt.GetNode<Player>("Player"), hero, _services);
        ApplySettings();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_crypt == null || !_crypt.Finished) return;
        var player = _crypt.GetNode<Player>("Player");
        var hero = player.Character;
        bool victory = player.Health.Current > 0;
        string summary = $"{hero.Name}   ·   Level {player.Build.Level}   ·   Wave {_crypt.Wave}/{Crypt.FinalWave}   ·   {player.Build.Gold} gold";
        LeaveCrypt();
        _menu.ShowResult(victory, summary, hero);
    }

    private void ApplySettings()
    {
        if (_hud == null || _crypt == null) return;
        _hud.Visible = _pause.ShowHud;
        _crypt.GetNode<Camera2D>("Player/Camera2D").Zoom = Vector2.One * _pause.Zoom;
    }

    public override void _Input(InputEvent input)
    {
        if (_crypt != null && input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Z or Key.L } loot)
        {
            GetViewport().SetInputAsHandled();
            if (loot.PhysicalKeycode == Key.Z) _crypt.Filter.ToggleVisibility();
            else _pause.OpenFilter();
            return;
        }
        if (_panel != null && input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.I or Key.P or Key.C or Key.G } key)
        {
            GetViewport().SetInputAsHandled();
            _panel.Open(key.PhysicalKeycode);
            return;
        }
        if (!input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        if (_crypt == null) _menu.ShowTitle();
        else _pause.Open();
    }

    private void LeaveCrypt()
    {
        _crypt?.QueueFree();
        _crypt = null;
        _services?.QueueFree();
        _services = null;
        _panel?.QueueFree();
        _panel = null;
        _hud?.QueueFree();
        _hud = null;
        _menu.ShowTitle();
    }
}
