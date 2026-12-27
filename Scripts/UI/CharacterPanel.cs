using Godot;
using System.Collections.Generic;
using static MenuStyle;

public partial class CharacterPanel : ColorRect
{
    private readonly InventoryView _inventory = new();
    internal InventoryView Backpack => _inventory;
    private readonly StatsView _sheet = new();
    private readonly GemView _gems = new();
    private Key _active;
    private readonly Panel _treePanel = new();
    private readonly AtlasView _atlas = new();
    private readonly Control _skills = new();
    private readonly List<Button> _nodes = new();
    private static readonly string[] Accents = ["ff9c81", "8bdcf5", "9bdeb1"];
    private Label _detail = null!;
    // Stretch the circle horizontally to leave room for readable stat labels.
    private static Vector2 Radial(float degrees, float radius) =>
        Vector2.Right.Rotated(Mathf.DegToRad(degrees)) * new Vector2(1.75f, 1) * radius;

    private static float OriginAngle(int branch) => 150 + 120 * branch;
    private static Vector2 Wheel(int c) => Center + Radial(-150 + c * 30, 720);
    private static readonly (float Offset, float Radius)[] Branch =
    [
        (0,114), (0,205), (-17,285), (17,285), (-21,384),
        (21,384), (-15,495), (15,495), (0,465)
    ];
    private static readonly string[] Themes =
    [
        "Life & sustain", "Cold spells", "Mana & spells", "Cast speed", "Chill", "Boss damage",
        "Attack speed", "Evasion & speed", "Resistances", "Armor", "Physical damage", "Life & armor"
    ];

    private bool _classView;
    private readonly List<Label> _sharedLabels = new();
    private static Vector2 PositionOf(int i)
    {
        if (i >= ClassPassives.Start)
        {
            int local = i - ClassPassives.Start;
            int branchIndex = local / ClassPassives.PathSize;
            int step = local % ClassPassives.PathSize;
            int x = 220 + branchIndex * 390;
            return step == 0 ? new(x,205) : new(x + (step % 2 == 1 ? -92 : 92), step <= 2 ? 350 : 495);
        }
        if (i >= Passive.OuterStart)
        {
            int outer = i - Passive.OuterStart;
            int step = outer % Passive.ClusterSize;
            return Wheel(outer / Passive.ClusterSize) + (step == 8 ? Vector2.Zero : Radial(-90 + 45 * step, 108));
        }
        if (i >= Passive.TravelStart)
        {
            int travel = i - Passive.TravelStart;
            int step = travel % Passive.TravelLength;
            return Center + Radial(OriginAngle(travel / Passive.TravelLength) + 30 * (step + 1), step == 1 ? 280 : 172);
        }
        var (angle, radius) = Branch[i % Passive.BranchSize];
        return Center + Radial(OriginAngle(i / Passive.BranchSize) + angle, radius);
    }

    private void FocusOrigin() => SetView(1, _classView ? Center : Center + Radial(OriginAngle(Build.FirstPath), 150));

    private Player _player = null!;
    private CharacterBuild Build => _player.Build;
    private string Milestone => Build.ExpeditionMode ? "extraction" : "wave";
    private Label _stats = null!;
    private Button _refund = null!;
    private Label _points = null!;

    public void Bind(Player player)
    {
        _player = player;
        Build.Rewarded += RefreshWavePoints;
        TreeExiting += () => Build.Rewarded -= RefreshWavePoints;
        Color = new Color("08060bcc");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
        var panel = _treePanel;
        panel.Size = new(1220,676);
        panel.AddThemeStyleboxOverride("panel", Frame("15121c", "bd9058"));
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        BuildNavigation();
        AddChild(_atlas);
        _atlas.Hide();
        _atlas.Bind(Build, () => Open(Key.P), Close);
        ActionButton(panel, "Atlas Tree", 774, 24, 132, () => { panel.Hide(); _atlas.Show(); });
        AddChild(_inventory);
        _inventory.OpenGems = gem => { Open(Key.K); _gems.Select(gem); };
        _inventory.Bind(player, Close, () => Open(Key.P));
        ShortcutButton(panel, "Inventory", Command.Inventory, 32, 24, 210, () => Open(Key.I));
        ShortcutButton(panel, "Stats", Command.Stats, 480, 24, 134, () => Open(Key.C));
        AddChild(_sheet);
        _sheet.Bind(player, Close, () => Open(Key.I), () => Open(Key.P));
        AddChild(_gems);
        _gems.Bind(player, Close);
        ShortcutButton(panel, "Gems", Command.Gems, 626, 24, 134, () => Open(Key.K));
        ActionButton(panel, "Close", 1060, 24, 128, Close);
        _stats = Caption(panel, "", 624);
        _stats.AddThemeFontSizeOverride("font_size", 14);
        _detail = Caption(panel, "", 590);
        _detail.Modulate = new Color("e9dfde");
        BuildTree();
        _treePanel.AddChild(_talents);
        _talents.Hide();
        if (Build.ExpeditionMode) BuildTalents();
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

    private readonly Control _view = new()
    {
        Name = "TreeViewport", Position = new(10,128), Size = new(1200,454), ClipContents = true
    };
    private readonly LineEdit _search = new()
    {
        Name = "PassiveSearch", PlaceholderText = "Find a passive or stat", ClearButtonEnabled = true,
        Position = new(32,82), Size = new(265,40)
    };
    private readonly List<int> _matches = new();
    private int _match;
    private IReadOnlyList<int> _route = [];
    private Button _next = null!, _fit = null!;
    private static readonly Vector2 Center = new(610,350);

    private readonly Control _navigation = new() { MouseFilter = MouseFilterEnum.Ignore };

    private void BuildNavigation()
    {
        _treePanel.AddChild(_navigation);
        _navigation.AddChild(_view);
        _view.AddChild(_skills);
        _skills.Size = new(1220,580);
        _skills.MouseFilter = MouseFilterEnum.Ignore;
        _navigation.AddChild(_search);
        Button Tool(string id, string title, int x, int width, System.Action action)
        {
            var button = ActionButton(_navigation, id, x, 82, width, action);
            button.Text = title;
            button.Size = new(width,40);
            return button;
        }
        _next = Tool("NextPassive", "Next", 305, 150, NextMatch);
        _next.Disabled = true;
        _search.TextChanged += Search;
        _search.TextSubmitted += _ => NextMatch();
        Tool("Overview", "Overview", 822, 124, () => SetView(_classView ? 1 : .25f, Center));
        Tool("ZoomOut", "−", 970, 48, () => Zoom(-.25f, _view.Size / 2));
        _fit = Tool("FitTree", "100%", 1026, 106, () => FocusOrigin());
        _fit.TooltipText = "Reset zoom and center tree";
        Tool("ZoomIn", "+", 1140, 48, () => Zoom(.25f, _view.Size / 2));
        FocusOrigin();
        _view.GuiInput += input =>
        {
            if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                Pan(_skills.Position + motion.Relative);
        };
    }

    private void Pan(Vector2 position)
    {
        var middle = _view.Size / 2 - Center * _skills.Scale;
        var limit = (new Vector2(1560,900) * _skills.Scale - _view.Size / 2).Max(Vector2.Zero);
        _skills.Position = position.Clamp(middle - limit, middle + limit);
    }

    private void SetView(float scale, Vector2 center)
    {
        _skills.Scale = Vector2.One * scale;
        Pan(_view.Size / 2 - center * scale);
        _fit.Text = $"{scale * 100:0}%";
    }

    private void Zoom(float step, Vector2 anchor)
    {
        var scale = Mathf.Clamp(_skills.Scale.X + step, .25f, 2.5f);
        var point = (anchor - _skills.Position) / _skills.Scale;
        SetView(scale, point + (_view.Size / 2 - anchor) / scale);
    }

    private void Search(string text)
    {
        string query = text.Trim();
        _matches.Clear();
        _route = [];
        for (int i = 0; i < _nodes.Count; i++)
        {
            bool match = _nodes[i].Visible && query.Length > 0 && Build.Node(i).Matches(query);
            if (match) _matches.Add(i);
            _nodes[i].Modulate = match || query.Length == 0 ? Colors.White : new Color("999999");
        }
        _next.Disabled = _matches.Count < 2;
        _next.Text = query.Length == 0 ? "Next" : "No matches";
        _detail.Text = query.Length == 0 ? "Hover a node to inspect its effect. Each node costs one point." :
            "No passives match. Try a shorter name.";
        _match = -1;
        NextMatch();
        _skills.QueueRedraw();
    }

    private void NextMatch()
    {
        if (_matches.Count == 0) return;
        _match = (_match + 1) % _matches.Count;
        int index = _matches[_match];
        _next.Text = _matches.Count == 1 ? "1 match" : $"{_match + 1} / {_matches.Count}   Next ›";
        SetView(Mathf.Max(1, _skills.Scale.X), PositionOf(index));
        Inspect(index);
        _skills.QueueRedraw();
    }

    private void BuildTree()
    {
        _points = Caption(_treePanel, "", 90);
        _points.Position = new(460,90);
        _points.Size = new(350,28);
        _points.AddThemeFontSizeOverride("font_size", 15);
        _skills.Draw += DrawConnections;
        for (int c = 0; c < Passive.Clusters.Length; c++)
        {
            var title = new Label
            {
                Text = $"{Passive.Clusters[c].ToUpperInvariant()} · {Themes[c]}", Position = Wheel(c) - new Vector2(115,60),
                Size = new(230,24), HorizontalAlignment = HorizontalAlignment.Center, Modulate = new Color("edc68e")
            };
            title.MouseFilter = MouseFilterEnum.Ignore;
            title.AddThemeFontSizeOverride("font_size", 13);
            _sharedLabels.Add(title);
            _skills.AddChild(title);
        }
        for (int row = 0; row < Passive.Paths.Length; row++)
        {
            var label = new Label
            {
                Text = Passive.Paths[row].ToUpperInvariant(),
                Position = PositionOf(row * Passive.BranchSize) + new Vector2(-100, row == 1 ? 24 : 27),
                Size = new(200,32), HorizontalAlignment = HorizontalAlignment.Center,
                Modulate = new Color(Accents[row])
            };
            label.MouseFilter = MouseFilterEnum.Ignore;
            _sharedLabels.Add(label);
            _skills.AddChild(label);
        }
        int shared = ClassPassives.Start;
        var switchTree = ActionButton(_treePanel, "ClassTree", 256, 24, 210, null);
        switchTree.Text = "Class Tree";
        switchTree.Pressed += () =>
        {
            _classView = !_classView;
            switchTree.Text = _classView ? "Skill Tree" : "Class Tree";
            foreach (var label in _sharedLabels) label.Visible = !_classView;
            for (int i = 0; i < _nodes.Count; i++) _nodes[i].Visible = (i >= shared) == _classView;
            _search.Clear();
            Search("");
            FocusOrigin();
            Refresh();
        };
        for (int i = 0; i < shared + ClassPassives.For(Build.Origin).Count; i++)
        {
            int index = i;
            var size = i >= shared ? new Vector2(170,68) : i >= Passive.TravelStart && i < Passive.OuterStart ? new Vector2(82,32) : new Vector2(104, CharacterBuild.Tree[i].Keystone ? 48 : 38);
            var pos = PositionOf(i) - size / 2;
            var button = ActionButton(_skills, "Passive" + i, (int)pos.X, (int)pos.Y, (int)size.X, () =>
            {
                if (Build.Learned(index)) Build.Refund(index);
                else Build.Learn(index);
                Refresh();
                Inspect(index);
            });
            button.Visible = i < shared;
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
        _refund = ActionButton(_treePanel, "Refund All", 918, 24, 134, () =>
        {
            if (ShowingTalents)
            {
                if (Build.ResetTalents()) Refresh();
                else _detail.Text = "Check gold and equipped gear requirements.";
                return;
            }
            if (!Build.CanReset)
            {
                _detail.Text = "Check gold and equipped gear requirements.";
                return;
            }
            Build.Reset();
            Refresh();
        });
    }

    private void Inspect(int index)
    {
        var node = Build.Node(index);
        _route = Build.RouteTo(index);
        _skills.QueueRedraw();
        string state = Build.Learned(index)
            ? Build.CanRefund(index) ? "Refund · 1 gold" : "Requires 1 gold and no dependencies"
            : Build.PathLocked(index) ? "Refund your current path to switch"
            : Build.ClearedMilestones * ClassPassives.PointInterval < ClassPassives.RequiredWave(index) ? $"Clear {Milestone} {ClassPassives.RequiredWave(index)}"
            : Build.Available(index) ? "Click to learn" : $"{_route.Count} pts to reach · {(_classView ? Build.ClassPoints : Build.Points)} free";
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
            if (!_nodes[i].Visible) continue;
            var pos = PositionOf(i);
            foreach (int other in ClassPassives.Neighbors(i))
            {
                if (other <= i) continue;
                var color = Build.Learned(i) && Build.Learned(other) ? gold : muted;
                _skills.DrawLine(pos, PositionOf(other), color, 3, true);
            }
        }
        var path = new Color("65ebca");
        for (int i = 0; i < _route.Count; i++)
        {
            int index = _route[i];
            if (i > 0) _skills.DrawLine(PositionOf(_route[i-1]), PositionOf(index), path, 4, true);
            _skills.DrawStyleBox(Orb("00000000", "65ebca"), _nodes[index].GetRect().Grow(2));
        }
        foreach (int index in _matches)
        {
            bool current = index == _matches[_match];
            _skills.DrawStyleBox(Orb("00000000", current ? "ffda77" : "81e8ff"),
                _nodes[index].GetRect().Grow(current ? 6 : 3));
        }
        if (_classView) return;
        var start = PositionOf(Build.FirstPath * Passive.BranchSize);
        _skills.DrawString(ThemeDB.FallbackFont, new(510,356), "ORIGINS",
            HorizontalAlignment.Center, 200, 16, gold);
        var marker = start + new Vector2(0, -30);
        _skills.DrawColoredPolygon([marker + new Vector2(-7,0), marker + new Vector2(0,-7),
            marker + new Vector2(7,0), marker + new Vector2(0,7)], gold);
    }

    private void RefreshWavePoints(string message)
    {
        if (_treePanel.IsVisibleInTree() && _classView) Refresh();
    }

    private void Refresh()
    {
        var stats = _player.Stats;
        var effects = Build.Effects;
        _stats.Text = $"STR {stats.Strength}    DEX {stats.Dexterity}    INT {stats.Intelligence}     ·     Phys {Build.PhysicalDamage}   Spell {Build.SpellDamage}    Armor {Build.Armor}    Move speed {_player.MovementSpeed:0}     ·     Attack speed {Build.AttackRate}%   Cast speed {Build.CastRate}%    Skill power {effects.SkillPower}%    Cooldowns {effects.Cooldown}%";
        _refund.Text = $"Reset · {Build.ResetCost} gold";
        _refund.AddThemeFontSizeOverride("font_size", 14);
        _points.Text = _classView ? $"Class Tree   ·   {Build.ClassPoints} points   ·   Next after {Milestone} {(Build.ClearedMilestones + 1) * ClassPassives.PointInterval}" :
            $"Skill Tree   ·   {Build.Points} points   ·   Drag to pan";
        _detail.Text = _classView ? $"Choose one path. Gain a point every 5 {Milestone}s. Refund the entire path to switch." :
            "Follow connected nodes. Stars grant bonuses. Diamonds have tradeoffs and can be combined.";
        _route = [];
        if (_matches.Count > 0) Inspect(_matches[_match]);
        _inventory.Refresh();
        _navigation.Visible = !ShowingTalents;
        _talents.Visible = ShowingTalents;
        if (ShowingTalents)
        {
            RefreshTalents();
            return;
        }
        for (int i = 0; i < _nodes.Count; i++)
        {
            var node = Build.Node(i);
            var button = _nodes[i];
            bool learned = Build.Learned(i);
            bool available = Build.Available(i);
            bool notable = i < ClassPassives.Start && i >= Passive.OuterStart && (i - Passive.OuterStart) % Passive.ClusterSize == 8;
            string accent = i < Passive.TravelStart ? Accents[i / Passive.BranchSize] : node.Effect switch
            {
                Trait.Strength => Accents[0],
                Trait.Intelligence => Accents[1],
                Trait.Dexterity => Accents[2],
                Trait.Fire or Trait.Health or Trait.Armor => Accents[0],
                Trait.Mana or Trait.Shield or Trait.Cold or Trait.SkillPower or Trait.SpellDamage or Trait.CastRate => Accents[1],
                Trait.Speed or Trait.AttackRate or Trait.Lightning or Trait.Evasion => Accents[2],
                Trait.Chaos => "da9bff",
                _ => "e5c28e"
            };
            button.Text = (learned ? "✓ " : node.Keystone ? "◆ " : notable ? "★ " : "") + (notable ? node.Name : node.Summary);
            if (i < ClassPassives.Start) button.AddThemeFontSizeOverride("font_size", button.Text.Length > 14 ? 10 : 12);
            if (i >= ClassPassives.Start)
            {
                accent = Accents[Build.FirstPath];
                string gate = Build.PathLocked(i) ? "Locked" : $"{Milestone} {ClassPassives.RequiredWave(i)}";
                button.Text = $"{(learned ? "✓ " : "")}{node.Name}  ·  {gate}\n{node.Summary}";
            }
            button.Disabled = !available && !learned;
            button.TooltipText = node.Name + "\n" + (node.Keystone ? node.Detail : node.Summary);
            button.AddThemeStyleboxOverride("normal", Orb(learned ? "633a29" : "25202b", learned || Build.Root(i) ? "ffc376" : accent));
            button.AddThemeStyleboxOverride("disabled", Orb(notable ? "382634" : "191621", node.Keystone ? "d99851" : accent));
            button.AddThemeColorOverride("font_color", new Color(learned ? "ffe7b7" : accent));
            button.AddThemeColorOverride("font_disabled_color", new Color("ada2b4"));
        }
        _skills.QueueRedraw();
    }

    public void Open(Key page)
    {
        Color = new Color(page == Key.I ? "08060b66" : "08060bcc");
        Show();
        _active = page;
        _atlas.Hide();
        _treePanel.Visible = page == Key.P;
        _inventory.Visible = page == Key.I;
        _sheet.Visible = page == Key.C;
        _gems.Visible = page == Key.K;
        if (_gems.Visible) _gems.Refresh();
        if (_sheet.Visible) _sheet.Refresh(_player);
        Refresh();
    }

    private void Close()
    {
        Hide();
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (!_treePanel.Visible && GetViewport().GuiGetFocusOwner() is LineEdit && !input.IsActionPressed("ui_cancel")) return;
        if (_treePanel.Visible && !ShowingTalents)
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel &&
                _view.GetGlobalRect().HasPoint(wheel.Position))
            {
                Zoom(wheel.ButtonIndex == MouseButton.WheelUp ? .25f : -.25f, wheel.Position - _view.GlobalPosition);
                GetViewport().SetInputAsHandled();
                return;
            }
            if (input is InputEventKey { Pressed: true, CtrlPressed: true, Keycode: Key.F })
            {
                _search.GrabFocus();
                _search.SelectAll();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (_search.HasFocus() && !input.IsActionPressed("ui_cancel")) return;
        }
        if (_inventory.Visible && _inventory.HandleTargeting(input))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        var page = Keybinds.Page(Keybinds.Resolve(input));
        if (input.IsActionPressed("ui_cancel")) Close();
        else if (input.IsPressed() && !input.IsEcho() && input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } && page != Key.None)
        {
            if (page == _active) Close();
            else Open(page);
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
