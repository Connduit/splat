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
    private static readonly string[] Accents = ["ff9c81", "8bdcf5", "9bdeb1"];
    private Label _detail = null!;
    private static readonly Vector2[] Side =
    [
        new(490,425), new(365,425), new(300,354), new(300,496), new(177,316),
        new(177,534), new(76,360), new(76,490), new(165,425)
    ];
    private static readonly Vector2[] Top =
    [
        new(610,342), new(610,272), new(455,263), new(765,263), new(337,205),
        new(883,205), new(455,151), new(765,151), new(610,151)
    ];
    private static Vector2 PositionOf(int i)
    {
        int branch = i / Passive.BranchSize;
        int node = i % Passive.BranchSize;
        if (branch == 1) return Top[node];
        var point = Side[node];
        return branch == 0 ? point : new Vector2(1220 - point.X, point.Y);
    }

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
            var label = new Label
            {
                Text = Passive.Paths[row].ToUpperInvariant(),
                Position = row switch { 0 => new(275, 545), 1 => new(510, 194), _ => new(745, 545) },
                Size = new(200,32), HorizontalAlignment = HorizontalAlignment.Center,
                Modulate = new Color(Accents[row])
            };
            _skills.AddChild(label);
        }
        for (int i = 0; i < CharacterBuild.Tree.Count; i++)
        {
            int index = i;
            var size = new Vector2(104, CharacterBuild.Tree[i].Keystone ? 48 : 38);
            var pos = PositionOf(i) - size / 2;
            var button = ActionButton(_skills, "Passive" + i, (int)pos.X, (int)pos.Y, (int)size.X, () =>
            {
                if (Build.Learned(index)) Build.Refund(index);
                else Build.Learn(index);
                Refresh();
                Inspect(index);
            });
            button.Text = "";
            button.AddThemeFontSizeOverride("font_size", 12);
            button.Size = size;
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
            ? Build.CanRefund(index) ? "Click to refund" : "Reconnect or refund dependent nodes first"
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
        for (int i = 0; i < _nodes.Count; i++)
        {
            var pos = PositionOf(i);
            foreach (int other in Passive.Neighbors(i))
            {
                if (other <= i) continue;
                var color = Build.Learned(i) || Build.Learned(other) ? gold : muted;
                _skills.DrawLine(pos, PositionOf(other), color, 3, true);
            }
        }
        var start = PositionOf(Build.FirstPath * Passive.BranchSize);
        _skills.DrawString(ThemeDB.FallbackFont, new(510,394), Build.Origin.ToString(),
            HorizontalAlignment.Center, 200, 16, gold);
        var marker = start + new Vector2(0, Build.FirstPath == 1 ? -29 : 29);
        _skills.DrawColoredPolygon([marker + new Vector2(-7,0), marker + new Vector2(0,-7),
            marker + new Vector2(7,0), marker + new Vector2(0,7)], gold);
    }

    private void Refresh()
    {
        var stats = _player.Stats;
        var effects = Build.Effects;
        _stats.Text = $"STR {stats.Strength}    DEX {stats.Dexterity}    INT {stats.Intelligence}     ·     Damage {_player.AttackDamage:0.##}    Armor {Build.Armor}    Speed {_player.MovementSpeed:0}     ·     Attack rate {effects.AttackRate}%    Skill power {effects.SkillPower}%    Cooldowns {effects.Cooldown}%";
        _points.Text = $"{Build.Points} points available     ·     Start at your class marker and follow gold links     ·     One keystone per build     ·     Click a learned node to refund";
        _detail.Text = "Hover a node to inspect its effect. Each node costs one point.";
        _inventory.Refresh();
        for (int i = 0; i < _nodes.Count; i++)
        {
            var node = CharacterBuild.Tree[i];
            var button = _nodes[i];
            bool learned = Build.Learned(i);
            bool available = Build.Available(i);
            string accent = Accents[i / Passive.BranchSize];
            button.Text = (learned ? "✓ " : node.Keystone ? "◆ " : "") + node.Summary;
            button.Disabled = !available && !learned;
            button.TooltipText = node.Name + "\n" + (node.Keystone ? node.Detail : node.Summary);
            button.AddThemeStyleboxOverride("normal", Orb(learned ? "633a29" : "25202b", learned || Build.Root(i) ? "ffc376" : accent));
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
