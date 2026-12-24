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
    private readonly Vector2[] _positions =
    [
        new(180,130), new(180,230), new(180,330),
        new(392,130), new(392,230), new(392,330), new(604,230)
    ];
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
        panel.Size = new(820,550);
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
        ActionButton(panel, "Close", 660, 24, 128, Close);
        _stats = Caption(panel, "", 490);
        BuildTree();
    }

    private static Label Caption(Control page, string text, int y)
    {
        var label = new Label
        {
            Text = text, Position = new(0,y), Size = new(820,28),
            HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color("edc68e")
        };
        page.AddChild(label);
        return label;
    }

    private void BuildTree()
    {
        _points = Caption(_skills, "", 88);
        _skills.Draw += DrawConnections;
        for (int i = 0; i < CharacterBuild.Tree.Count; i++)
        {
            int index = i;
            var pos = _positions[i];
            var button = ActionButton(_skills, "Passive" + i, (int)pos.X, (int)pos.Y, 176, () =>
            {
                Build.Learn(index);
                Refresh();
            });
            button.ToggleMode = true;
            _nodes.Add(button);
        }
        ActionButton(_skills, "Refund All", 310, 419, 200, () =>
        {
            Build.Reset();
            Refresh();
        });
    }

    private void DrawConnections()
    {
        var center = new Vector2(88,26);
        var origin = new Vector2(85,256);
        var gold = new Color("edc68e");
        for (int i = 0; i < _nodes.Count; i++)
        {
            var end = _positions[i] + center;
            var parents = CharacterBuild.Tree[i].Parents;
            if (parents.Length == 0) _skills.DrawLine(origin, end, gold, 2, true);
            foreach (int parent in parents)
                _skills.DrawLine(_positions[parent] + center, end,
                    Build.Learned(parent) ? gold : new Color("635263"), 2, true);
        }
        _skills.DrawColoredPolygon([new(85,235),new(104,256),new(85,277),new(66,256)], gold);
        _skills.DrawCircle(origin, 8, new Color("792f30"));
    }

    private void Refresh()
    {
        _stats.Text = $"Damage   {Build.Damage}       ·       Armor   {Build.Armor}       ·       Speed   {_player.MovementSpeed:0}       ·       Health   {_player.Health.Current}/{_player.Health.Maximum}";
        _points.Text = $"PASSIVE TREE    ·    {Build.Points} points available    ·    Follow a gold line to spend one point";
        _inventory.Refresh();
        for (int i = 0; i < _nodes.Count; i++)
        {
            var node = CharacterBuild.Tree[i];
            _nodes[i].Text = $"{node.Name}{(Build.Learned(i) ? "  [Active]" : "")}\n{node.Bonus.Description}";
            _nodes[i].Disabled = !Build.Available(i);
            _nodes[i].ButtonPressed = Build.Learned(i);
            _nodes[i].AddThemeStyleboxOverride("disabled", Build.Learned(i)
                ? Frame("66382a","edc68e") : Frame("191621","413749"));
            _nodes[i].AddThemeColorOverride("font_disabled_color",
                new Color(Build.Learned(i) ? "ffdfaa" : "968b98"));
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
