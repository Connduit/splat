using static MenuStyle;
using Godot;
using System;

public partial class CharacterMenu : CenterContainer
{
    public event Action<Hero>? Play;
    private readonly Nightfall _canvas = new() { CustomMinimumSize = new(1280,720) };
    private readonly Control _title = new();
    private readonly Control _result = new();
    private readonly Control _creator = new();
    private readonly Adventurer _preview = new() { Position = new(340,445), Scale = new(5,5) };
    private readonly LineEdit _name = new() { Text = Hero.Default.Name, MaxLength = 18, PlaceholderText = "Enter a name" };
    private Hero _hero = Hero.Default;
    private Button _newGame = null!;
    private Button _enter = null!;
    private Label _description = null!;
    private Label _attributes = null!;
    private static readonly Color Gold = new("edc68e");

    public override void _Ready()
    {
        AddChild(_canvas);
        _canvas.AddChild(_title);
        _canvas.AddChild(_result);
        _canvas.AddChild(_creator);
        Caption(_title, "D A R K   A R P G", 770, 206, 42);
        Caption(_title, $"SURVIVE {Crypt.FinalWave} WAVES   ·   ONE LIFE", 770, 276, 15);
        _newGame = ActionButton(_title, "New Character", 770, 356, 400, () =>
        {
            _title.Hide();
            _creator.Show();
            _name.GrabFocus();
            _name.SelectAll();
        }, true);
        ActionButton(_title, "Quit", 770, 422, 400, () => GetTree().Quit());
        BuildCreator();
        ShowTitle();
    }

    public void ShowTitle()
    {
        Show();
        _result.Hide();
        _creator.Hide();
        _title.Show();
        _newGame.GrabFocus();
    }

    public void ShowResult(bool victory, string summary, Hero hero)
    {
        _title.Hide();
        foreach (var old in _result.GetChildren())
        {
            _result.RemoveChild(old);
            old.QueueFree();
        }
        _result.Show();
        Caption(_result, victory ? "Crypt conquered" : "Run ended", 770, 206, 38);
        Caption(_result, summary, 770, 280, 15);
        ActionButton(_result, "Retry", 770, 356, 400, () => Play?.Invoke(hero), true).GrabFocus();
        ActionButton(_result, "Main Menu", 770, 422, 400, ShowTitle);
    }

    private void BuildCreator()
    {
        _creator.AddChild(_preview);
        Caption(_creator, "Create Character", 746, 70, 36);
        Caption(_creator, "NAME", 746, 145);
        _name.Position = new(746,176);
        _name.Size = new(448,48);
        _name.AddThemeStyleboxOverride("normal", Frame("201b25","755941"));
        _creator.AddChild(_name);
        Caption(_creator, "CLASS", 746, 250);
        _description = Caption(_creator, "", 746, 347, 16);
        _attributes = Caption(_creator, "", 746, 376, 15);
        var classes = new ButtonGroup();
        foreach (var role in Enum.GetValues<Archetype>())
        {
            var button = ActionButton(_creator, role.ToString(), 746 + (int)role * 152, 280, 144,
                () => SelectClass(role));
            Group(button, classes, role == _hero.Class);
        }
        SelectClass(_hero.Class);
        Caption(_creator, "MANTLE", 746, 410);
        var colors = new ButtonGroup();
        int index = 0;
        foreach (var (label, color) in new[] { ("Ember","bf4651"), ("Moss","538f71"),
                     ("Frost","568ac2"), ("Dusk","956aba") })
        {
            var dye = new Color(color);
            var button = ActionButton(_creator, label, 746 + index++ * 114, 442, 106, () =>
            {
                _hero = _hero with { Mantle = dye };
                _preview.Apply(_hero);
            });
            Group(button, colors, dye == _hero.Mantle);
            button.AddThemeColorOverride("font_color", dye.Lightened(.45f));
        }
        var difficulty = ActionButton(_creator, "Difficulty", 746, 510, 448, null);
        difficulty.Text = "Difficulty     Normal";
        difficulty.TooltipText = "Cycle difficulty for stronger enemies and better loot.";
        difficulty.Pressed += () =>
        {
            var next = (Difficulty)(((int)_hero.Difficulty + 1) % 3);
            _hero = _hero with { Difficulty = next };
            difficulty.Text = $"Difficulty     {next}";
        };
        ActionButton(_creator, "Back", 746, 580, 128, ShowTitle);
        _enter = ActionButton(_creator, "Enter Crypt", 886, 580, 308, () =>
        {
            if (!_enter.Disabled) Play?.Invoke(_hero with { Name = _name.Text.Trim() });
        }, true);
        _name.TextChanged += text => _enter.Disabled = string.IsNullOrWhiteSpace(text);
    }

    private void SelectClass(Archetype role)
    {
        _hero = _hero with { Class = role };
        _preview.Apply(_hero);
        var attack = BasicAttack.For(role);
        _description.Text = $"{attack.Name}   ·   {attack.Description}";
        var stats = _hero.Stats;
        _attributes.Text = $"STR  {stats.Strength}       DEX  {stats.Dexterity}       INT  {stats.Intelligence}";
    }

    private static void Group(Button button, ButtonGroup group, bool selected)
    {
        button.ToggleMode = true;
        button.ButtonGroup = group;
        button.ButtonPressed = selected;
    }

    private static Label Caption(Control parent, string text, int x, int y, int size = 14)
    {
        var label = new Label { Text = text, Position = new(x,y), Modulate = Gold };
        label.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(label);
        return label;
    }
}
