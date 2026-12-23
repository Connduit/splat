using Godot;

public partial class Main : Node
{
    private readonly CanvasLayer _interface = new();
    private readonly CharacterMenu _menu = new();
    private readonly PauseMenu _pause = new();
    private Crypt? _crypt;
    private Label? _identity;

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
        _crypt.GetNode<Adventurer>("Player/Adventurer").Apply(hero);
        AddChild(_crypt);
        _identity = new Label
        {
            Text = $"{hero.Name}   ·   {hero.Class}      |      Esc   Pause",
            Position = new(24, 18), Modulate = new Color("f5d7a1")
        };
        _identity.AddThemeConstantOverride("outline_size", 5);
        _interface.AddChild(_identity);
        ApplySettings();
    }

    private void ApplySettings()
    {
        if (_identity == null || _crypt == null) return;
        _identity.Visible = _pause.ShowHud;
        _crypt.GetNode<Camera2D>("Player/Camera2D").Zoom = Vector2.One * _pause.Zoom;
    }

    public override void _Input(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        if (_crypt == null) _menu.ShowTitle();
        else _pause.Open();
    }

    private void LeaveCrypt()
    {
        _crypt?.QueueFree();
        _crypt = null;
        _identity?.QueueFree();
        _identity = null;
        _menu.ShowTitle();
    }
}
