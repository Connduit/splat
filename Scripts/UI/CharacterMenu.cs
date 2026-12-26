using static MenuStyle;
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public partial class CharacterMenu : CenterContainer
{
    public event Action<Hero>? Play;
    internal Func<IEnumerable<(string Path, string Label)>>? Profiles;
    internal Action? Settings;
    private bool Hybrid => Profiles != null;
    internal event Action<string>? Continue;
    internal string RunDirectory { get; set; } = ProjectSettings.GlobalizePath("user://runs");
    private readonly List<(string Path, string Label)> _saves = new();
    private int _index;
    private string? _pendingDeletion;
    private Button _delete = null!;
    private Button _continue = null!, _previous = null!, _next = null!;
    private Label _notice = null!;
    private readonly Nightfall _canvas = new() { CustomMinimumSize = new(1280,720) };
    private readonly Control _title = new();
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
        // Center the title column in the 600-unit panel to the right of the artwork.
        _title.Position = new(10, 0);
        _canvas.AddChild(_creator);
        Caption(_title, "D A R K   A R P G", 770, 206, 42);
        Caption(_title, Hybrid ? "T H E    R E F U G E" : $"{Crypt.EndlessThreshold} WAVES   ·   THEN ENDLESS", 770, 276, 15);
        _continue = ActionButton(_title, "Continue", 770, 322, 400, () => Continue?.Invoke(_saves[_index].Path), true);
        _continue.ClipText = true;
        _continue.Alignment = HorizontalAlignment.Center;
        _previous = ActionButton(_title, "PreviousRun", 710, 322, 48, () => SelectRun(-1));
        _previous.Text = "‹";
        _next = ActionButton(_title, "NextRun", 1182, 322, 48, () => SelectRun(1));
        _next.Text = "›";
        _previous.Size = _next.Size = new(48, 52);
        _delete = ActionButton(_title, "DeleteRun", 770, 522, 400, () =>
        {
            string path = _saves[_index].Path;
            if (_pendingDeletion != path)
            {
                _pendingDeletion = path;
                _delete.Text = "Confirm permanent deletion";
                return;
            }
            try
            {
                File.Delete(path);
                ShowTitle();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ShowError("Could not delete character.");
                SelectRun(0);
            }
        });
        _notice = Caption(_title, "", 770, 588);
        _newGame = ActionButton(_title, "New Character", 770, 390, 400, () =>
        {
            _pendingDeletion = null;
            _delete.Text = "Delete character";
            _title.Hide();
            _creator.Show();
            _name.GrabFocus();
            _name.SelectAll();
        }, true);
        if (Settings != null) ActionButton(_title, "Settings", 770,456,194,Settings);
        ActionButton(_title, "Quit", Settings == null ? 770 : 976, 456, Settings == null ? 400 : 194, () => GetTree().Quit());
        BuildCreator();
        ShowTitle();
    }

    public void ShowTitle()
    {
        Show();
        _creator.Hide();
        _title.Show();
        _notice.Text = "";
        _saves.Clear();
        try
        {
            if (Profiles != null) _saves.AddRange(Profiles());
            else if (Directory.Exists(RunDirectory))
                foreach (var path in Directory.GetFiles(RunDirectory, "*.json").OrderDescending())
                {
                    try
                    {
                        var run = RunSave.Read(path);
                        _saves.Add((path, $"{run.Name}  ·  {run.Class}  ·  Lv {run.Build.Level}  ·  Wave {run.Wave}"));
                    }
                    catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
                    {
                        ShowError("A saved character could not be read.");
                    }
                }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Saved characters are unavailable.");
        }
        _delete.Visible = _continue.Visible = _saves.Count > 0;
        _next.Visible = _previous.Visible = _saves.Count > 1;
        _index = 0;
        if (_continue.Visible) SelectRun(0);
        else _newGame.GrabFocus();
    }

    internal void ShowError(string text) => _notice.Text = text;

    private void SelectRun(int step)
    {
        _index = (_index + step + _saves.Count) % _saves.Count;
        string label = _saves[_index].Label;
        var font = _continue.GetThemeFont("font");
        int size = 16;
        while (size > 11 && font.GetStringSize(label, fontSize: size).X > 374) size--;
        _continue.AddThemeFontSizeOverride("font_size", size);
        _continue.Text = (_saves.Count > 1 ? $"Continue   ·   {_index+1} / {_saves.Count}" : "Continue") + "\n" + label;
        _continue.Size = new(400, 52);
        _pendingDeletion = null;
        _delete.Text = "Delete character";
        _continue.GrabFocus();
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (Hybrid && IsVisibleInTree() && _creator.Visible && input.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            ShowTitle();
        }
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
        var difficulty = ActionButton(_creator, "Difficulty", 746, 438, 448, null);
        difficulty.Text = "Difficulty     Normal";
        difficulty.TooltipText = "Cycle difficulty for stronger enemies and better loot.";
        difficulty.Pressed += () =>
        {
            var next = (Difficulty)(((int)_hero.Difficulty + 1) % 3);
            _hero = _hero with { Difficulty = next };
            difficulty.Text = $"Difficulty     {next}";
        };
        ActionButton(_creator, "Back", 746, 518, 128, ShowTitle);
        _enter = ActionButton(_creator, Hybrid ? "Enter Refuge" : "Enter Crypt", 886, 518, 308, () =>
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
        if (Hybrid) _description.Text = role switch
        {
            Archetype.Warrior => "Strength   ·   Life and physical gear",
            Archetype.Ranger => "Dexterity   ·   Faster automatic seekers",
            _ => "Intelligence   ·   Stronger arcane bolts"
        };
        var stats = _hero.Stats;
        _attributes.Text = $"STR  {stats.Strength}       DEX  {stats.Dexterity}       INT  {stats.Intelligence}";
    }

    private static void Group(Button button, ButtonGroup group, bool selected)
    {
        button.ToggleMode = true;
        button.ButtonGroup = group;
        button.ButtonPressed = selected;
    }

    private Label Caption(Control parent, string text, int x, int y, int size = 14)
    {
        var label = new Label { Text = text, Position = new(x,y), Modulate = Gold };
        if (parent == _title)
        {
            label.Size = new(400, 0);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        label.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(label);
        return label;
    }
}
