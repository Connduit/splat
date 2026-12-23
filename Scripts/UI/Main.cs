using Godot;

public partial class Main : Node
{
    private readonly CanvasLayer _interface = new();
    private readonly CharacterMenu _menu = new();
    private Crypt? _crypt;
    private Label? _identity;

    public override void _Ready()
    {
        AddChild(_interface);
        _interface.AddChild(_menu);
        _menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.Play += EnterCrypt;
    }

    private void EnterCrypt(Hero hero)
    {
        _menu.Hide();
        _crypt = GD.Load<PackedScene>("res://Scenes/Environment/Crypt.tscn").Instantiate<Crypt>();
        _crypt.GetNode<Adventurer>("Player/Adventurer").Apply(hero);
        AddChild(_crypt);
        _identity = new Label
        {
            Text = $"{hero.Name}   ·   {hero.Class}      |      Esc   Menu",
            Position = new(24, 18), Modulate = new Color("f5d7a1")
        };
        _identity.AddThemeConstantOverride("outline_size", 5);
        _interface.AddChild(_identity);
    }

    public override void _Input(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        if (_crypt != null)
        {
            _crypt.QueueFree();
            _crypt = null;
            _identity?.QueueFree();
            _identity = null;
        }
        _menu.ShowTitle();
    }
}
