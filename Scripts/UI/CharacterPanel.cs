using Godot;
using System.Collections.Generic;
using static MenuStyle;

public partial class CharacterPanel : ColorRect
{
    private readonly InventoryView _inventory = new();
    private readonly StatsView _sheet = new();
    private readonly GemView _gems = new();
    private Key _active;
    private readonly Panel _treePanel = new();
    private readonly Control _skills = new();
    private readonly List<Button> _nodes = new();
    private static readonly string[] Accents = ["ff9c81", "e2bc85", "8bdcf5", "beadff", "ff91ae", "9bdeb1"];
    private Label _detail = null!;
    private static readonly Vector2 Center = new(610, 348);
    private static Vector2 Orbit(float path, float depth)
    {
        float angle = Mathf.Pi + path * Mathf.Tau / 6;
        return Center + new Vector2(Mathf.Cos(angle) * (134 + 65 * depth),
            Mathf.Sin(angle) * (78 + 27 * depth));
    }
    private static Vector2 PositionOf(int i) => Orbit(i / Passive.Columns, i % Passive.Columns);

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
        AddChild(_gems);
        _gems.Bind(player, Close);
        ActionButton(panel, "Gems   [G]", 660, 24, 166, () => Open(Key.G));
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
            var label = new Label { Text = $"{Passive.Paths[row].ToUpperInvariant()}\n{CharacterBuild.Tree[row * Passive.Columns + 6].Name}", Position = Orbit(row, 6) + new Vector2(row is 1 or 5 ? -168 : row is 2 or 4 ? 31 : -72, row is 0 or 3 ? -66 : -20),
                Size = new(144,44), HorizontalAlignment = HorizontalAlignment.Center,
                Modulate = new Color(Accents[row]) };
            _skills.AddChild(label);
        }
        for (int i = 0; i < CharacterBuild.Tree.Count; i++)
        {
            int index = i;
            int diameter = CharacterBuild.Tree[i].Keystone ? 38 : 28;
            var pos = PositionOf(i) - Vector2.One * diameter / 2;
            var button = ActionButton(_skills, "Passive" + i, (int)pos.X, (int)pos.Y, diameter, () =>
            {
                if (Build.Learned(index)) Build.Refund(index);
                else Build.Learn(index);
                Refresh();
                Inspect(index);
            });
            button.Text = "";
            button.AddThemeFontSizeOverride("font_size", 12);
            button.Size = new(diameter, diameter);
            button.AddThemeStyleboxOverride("hover", Orb("684031", "ffdb91"));
            button.AddThemeStyleboxOverride("pressed", Orb("804328", "ffffff"));
            button.AddThemeStyleboxOverride("focus", Orb("00000000", "ffdb91"));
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
            : Build.Available(index) ? "Click to learn" : "Connect to a lit node";
        _detail.Text = $"{node.Name}   ·   {(node.Keystone ? node.Detail : node.Summary)}   ·   {state}";
    }

    private static StyleBoxFlat Orb(string fill, string edge)
    {
        var style = Frame(fill, edge);
        style.ContentMarginLeft = style.ContentMarginRight = 0;
        style.SetCornerRadiusAll(22);
        style.SetBorderWidthAll(2);
        return style;
    }

    private void DrawConnections()
    {
        var gold = new Color("efbe72");
        var muted = new Color("5b4a54");
        for (int depth = 0; depth <= 6; depth += 2)
        {
            Vector2 last = Orbit(0, depth);
            for (int step = 1; step <= 180; step++)
            {
                var point = Orbit(step / 30f, depth);
                _skills.DrawLine(last, point, new Color("332935"), 1, true);
                last = point;
            }
        }
        var start = Orbit(Build.FirstPath + .5f, -1.1f);
        for (int i = 0; i < _nodes.Count; i++)
        {
            var pos = PositionOf(i);
            if (Build.Root(i)) _skills.DrawLine(start, pos, gold, 3, true);
            foreach (int other in Passive.Neighbors(i))
            {
                if (other <= i) continue;
                var color = Build.Learned(i) || Build.Learned(other) ? gold : muted;
                var end = PositionOf(other);
                if (i % Passive.Columns != other % Passive.Columns)
                    _skills.DrawLine(pos, end, color, 3, true);
                else
                {
                    float path = i / Passive.Columns;
                    float direction = other - i == Passive.Columns ? 1 : -1;
                    for (int j = 1; j <= 24; j++)
                    {
                        var next = Orbit(path + direction * j / 24, i % Passive.Columns);
                        _skills.DrawLine(pos, next, color, 2, true);
                        pos = next;
                    }
                    pos = PositionOf(i);
                }
            }
            float radius = CharacterBuild.Tree[i].Keystone ? 23 : 17;
            _skills.DrawArc(pos, radius, 0, Mathf.Tau, 48, Build.Learned(i) ? gold : muted, 1, true);
        }
        _skills.DrawCircle(start, 14, gold);
        _skills.DrawCircle(start, 10, new Color("71382d"));
        _skills.DrawString(ThemeDB.FallbackFont, Center + new Vector2(-60,6), Build.Origin.ToString(),
            HorizontalAlignment.Center, 120, 16, gold);
    }

    private void Refresh()
    {
        var stats = _player.Stats;
        var effects = Build.Effects;
        _stats.Text = $"STR {stats.Strength}    DEX {stats.Dexterity}    INT {stats.Intelligence}     ·     Damage {Build.Damage}    Armor {Build.Armor}    Speed {_player.MovementSpeed:0}     ·     Attack rate {effects.AttackRate}%    Skill power {effects.SkillPower}%    Cooldowns {effects.Cooldown}%";
        _points.Text = $"{Build.Points} points available     ·     Start at your class marker and follow gold links     ·     One keystone per build     ·     Click a learned node to refund";
        _detail.Text = "Hover a node to inspect its effect. Each node costs one point.";
        _inventory.Refresh();
        for (int i = 0; i < _nodes.Count; i++)
        {
            var node = CharacterBuild.Tree[i];
            var button = _nodes[i];
            bool learned = Build.Learned(i);
            bool available = Build.Available(i);
            string accent = Accents[i / Passive.Columns];
            button.Text = learned ? "✓" : node.Keystone ? "◆" : node.Name[..1];
            button.Disabled = !available && !learned;
            button.TooltipText = node.Name + "\n" + (node.Keystone ? node.Detail : node.Summary);
            button.AddThemeStyleboxOverride("normal", Orb(learned ? "633a29" : "25202b", learned ? "ffc376" : accent));
            button.AddThemeStyleboxOverride("disabled", Orb("191621", node.Keystone ? "976a44" : accent));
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
        _gems.Visible = page == Key.G;
        if (_gems.Visible) _gems.Refresh();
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
        else if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.I or Key.P or Key.C or Key.G } key)
        {
            if (key.PhysicalKeycode == _active) Close();
            else Open(key.PhysicalKeycode);
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
