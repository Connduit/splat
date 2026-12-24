using Godot;
using System.Collections.Generic;
using static MenuStyle;

public partial class CharacterPanel : ColorRect
{
    private readonly InventoryView _inventory = new();
    private readonly StatsView _sheet = new();
    private Key _active;
    private readonly Panel _treePanel = new();
    private readonly Control _skills = new();
    private readonly List<Button> _nodes = new();
    private static readonly string[] Accents = ["ff9c81", "e2bc85", "8bdcf5", "beadff", "ff91ae", "9bdeb1"];
    private Label _detail = null!;
    private static Vector2 PositionOf(int index) =>
        new(112 + index % Passive.Columns * 158, 136 + index / Passive.Columns * 75);
    private Player _player = null!;
    private CharacterBuild Build => _player.Build;
    private Label _stats = null!;
    private Label _points = null!;

    public void Bind(Player player)
    {
        _player = player;
        ProcessMode = ProcessModeEnum.WhenPaused;
        Color = new Color("08060bcc");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
        var panel = _treePanel;
        panel.Size = new(1220,676);
        panel.AddThemeStyleboxOverride("panel", Frame("15121c", "bd9058"));
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        panel.AddChild(_skills);
        _skills.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_inventory);
        _inventory.Bind(player, Close, () => Open(Key.P));
        ActionButton(panel, "Inventory   [I]", 32, 24, 210, () => Open(Key.I));
        ActionButton(panel, "Passive Tree   [P]", 256, 24, 210, () => Open(Key.P));
        ActionButton(panel, "Stats   [C]", 480, 24, 166, () => Open(Key.C));
        AddChild(_sheet);
        _sheet.Bind(player, Close, () => Open(Key.I), () => Open(Key.P));
        ActionButton(panel, "Close", 1060, 24, 128, Close);
        _stats = Caption(panel, "", 624);
        _detail = Caption(panel, "", 590);
        _detail.Modulate = new Color("e9dfde");
        BuildTree();
    }

    private static Label Caption(Control page, string text, int y)
    {
        var label = new Label
        {
            Text = text, Position = new(0,y), Size = new(1220,28),
            HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color("edc68e")
        };
        page.AddChild(label);
        return label;
    }

    private void BuildTree()
    {
        _points = Caption(_skills, "", 90);
        _skills.Draw += DrawConnections;
        for (int row = 0; row < Passive.Paths.Length; row++)
        {
            var label = new Label { Text = Passive.Paths[row], Position = new(22, 150 + 75 * row),
                Modulate = new Color(Accents[row]) };
            _skills.AddChild(label);
        }
        for (int i = 0; i < CharacterBuild.Tree.Count; i++)
        {
            int index = i;
            var pos = PositionOf(i);
            var button = ActionButton(_skills, "Passive" + i, (int)pos.X, (int)pos.Y, 132, () =>
            {
                if (Build.Learned(index)) Build.Refund(index);
                else Build.Learn(index);
                Refresh();
                Inspect(index);
            });
            button.AddThemeFontSizeOverride("font_size", 13);
            button.MouseEntered += () => Inspect(index);
            button.FocusEntered += () => Inspect(index);
            _nodes.Add(button);
        }
        ActionButton(_skills, "Refund All", 852, 24, 190, () =>
        {
            Build.Reset();
            Refresh();
        });
    }

    private void Inspect(int index)
    {
        var node = CharacterBuild.Tree[index];
        string state = Build.Learned(index)
            ? Build.CanRefund(index) ? "Click to refund" : "Refund dependent nodes first"
            : node.Keystone && Build.HasKeystone ? "Refund your keystone first"
            : Build.Points == 0 ? "No points left"
            : Build.Available(index) ? "Click to learn" : "Connect from the left";
        _detail.Text = $"{node.Name}   ·   {(node.Keystone ? node.Detail : node.Summary)}   ·   {state}";
    }

    private void DrawConnections()
    {
        for (int i = 0; i < _nodes.Count; i++)
        foreach (int parent in Passive.Parents(i))
        {
            var start = PositionOf(parent) + new Vector2(132,26);
            var end = PositionOf(i) + new Vector2(0,26);
            _skills.DrawLine(start, end, new Color(Build.Learned(parent) ? "f1c47c" : "635263"), 2, true);
        }
    }

    private void Refresh()
    {
        var stats = _player.Stats;
        var effects = Build.Effects;
        _stats.Text = $"STR {stats.Strength}    DEX {stats.Dexterity}    INT {stats.Intelligence}     ·     Damage {Build.Damage}    Armor {Build.Armor}    Speed {_player.MovementSpeed:0}     ·     Attack rate {effects.AttackRate}%    Skill power {effects.SkillPower}%    Cooldowns {effects.Cooldown}%";
        _points.Text = $"{Build.Points} points available     ·     Start on the left and follow lit paths     ·     One keystone per build     ·     Click a learned node to refund";
        _detail.Text = "Hover a node to inspect its effect. Each node costs one point.";
        _inventory.Refresh();
        for (int i = 0; i < _nodes.Count; i++)
        {
            var node = CharacterBuild.Tree[i];
            var button = _nodes[i];
            bool learned = Build.Learned(i);
            bool available = Build.Available(i);
            string accent = Accents[i / Passive.Columns];
            button.Text = $"{(learned ? "✓ " : node.Keystone ? "◆ " : "")}{node.Name}\n{node.Summary}";
            button.Disabled = !available && !learned;
            button.TooltipText = node.Keystone ? node.Detail : node.Summary;
            button.AddThemeStyleboxOverride("normal", Frame(learned ? "633a29" : "25202b", learned ? "ffc376" : accent));
            button.AddThemeStyleboxOverride("disabled", Frame("191621", node.Keystone ? "976a44" : "413749"));
            button.AddThemeColorOverride("font_color", new Color(learned ? "ffe7b7" : accent));
            button.AddThemeColorOverride("font_disabled_color", new Color("ada2b4"));
        }
        _skills.QueueRedraw();
    }

    public void Open(Key page)
    {
        GetTree().Paused = true;
        Color = new Color(page == Key.I ? "08060b66" : "08060bcc");
        Show();
        _active = page;
        _treePanel.Visible = page == Key.P;
        _inventory.Visible = page == Key.I;
        _sheet.Visible = page == Key.C;
        if (_sheet.Visible) _sheet.Refresh(_player);
        Refresh();
    }

    private void Close()
    {
        Hide();
        GetTree().Paused = false;
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (input.IsActionPressed("ui_cancel")) Close();
        else if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.I or Key.P or Key.C } key)
        {
            if (key.PhysicalKeycode == _active) Close();
            else Open(key.PhysicalKeycode);
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
