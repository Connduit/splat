using Godot;
using System;

public partial class CharacterMenu : CenterContainer
{
    public event Action<Hero>? Play;
    private readonly Nightfall _canvas = new() { CustomMinimumSize = new(1280,720) };
    private readonly Control _title = new();
    private readonly Control _creator = new();
    private readonly Adventurer _preview = new() { Position = new(340,445), Scale = new(5,5) };
    private readonly LineEdit _name = new() { Text = Hero.Default.Name, MaxLength = 18, PlaceholderText = "Enter a name" };
    private Hero _hero = Hero.Default;
    private Button _newGame = null!;
    private Button _enter = null!;
    private Label _description = null!;
    private static readonly Color Gold = new("edc68e");

    public override void _Ready()
    {
        AddChild(_canvas);
        _canvas.AddChild(_title);
        _canvas.AddChild(_creator);
        Caption(_title, "D A R K   A R P G", 770, 206, 42);
        Caption(_title, "T H E   S U N L E S S   C R Y P T", 770, 276, 15);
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
        _creator.Hide();
        _title.Show();
        _newGame.GrabFocus();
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
        Caption(_creator, "Class changes your look only.", 746, 516, 15);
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
        _description.Text = role switch
        {
            Archetype.Warden => "A sworn guardian in a gilded mantle.",
            Archetype.Ranger => "A trailfinder in a peaked hood.",
            _ => "A keeper of the last light, crowned in gold."
        };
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

    private static StyleBoxFlat Frame(string fill, string edge)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(edge) };
        box.SetBorderWidthAll(1);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        return box;
    }

    private static Button ActionButton(Control parent, string title, int x, int y, int width,
        Action action, bool primary = false)
    {
        var button = new Button { Name = title.Replace(" ", ""), Text = title, Position = new(x,y) };
        button.AddThemeStyleboxOverride("normal", primary ? Frame("753328","d49560") : Frame("211d27","70513d"));
        button.AddThemeStyleboxOverride("hover", Frame("473039","deb176"));
        button.AddThemeStyleboxOverride("pressed", Frame("684031","ffc87e"));
        button.AddThemeStyleboxOverride("hover_pressed", Frame("684031","ffc87e"));
        button.AddThemeStyleboxOverride("focus", Frame("00000000","ffdb9c"));
        button.Size = new(width,52);
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }
}
