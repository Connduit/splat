using Godot;
using System.Collections.Generic;
using static MenuStyle;

public partial class AtlasView : Panel
{
    private static readonly Vector2 Hub = new(610, 338);
    private static readonly string[] ColorsByBranch = ["efbe74", "94daca", "fa998c", "bda6ff"];
    private readonly Dictionary<Atlas, Button> _buttons = new();
    private CharacterBuild _build = null!;
    private Label _points = null!, _detail = null!;
    private AtlasNode? _hover;
    private (int, int, Atlas, Atlas)? _last;

    public void Bind(CharacterBuild build, System.Action back, System.Action close)
    {
        _build = build;
        Name = "AtlasView";
        Size = new(1220,676);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        AddThemeStyleboxOverride("panel", Frame("15121c", "bd9058"));
        ActionButton(this, "Back to passives", 28, 22, 192, back);
        ActionButton(this, "Close Atlas", 1020, 22, 172, close);
        Label Caption(int y, int size)
        {
            var label = new Label { Position = new(0,y), Size = new(1220,28),
                HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", size);
            AddChild(label);
            return label;
        }
        _points = Caption(28, 23);
        _points.Modulate = new Color("f4ce94");
        Caption(76, 16).Text = build.ExpeditionMode ? $"1 point per extraction   ·   {AtlasTree.Limit} total   ·   Changes apply next expedition   ·   Refund an end node for 1 gold" : $"Earn 1 point per wave cleared   ·   {AtlasTree.Limit} per run   ·   Changes apply next wave   ·   Click an allocated end node to refund for 1 gold";
        _detail = Caption(585, 16);
        Caption(626, 15).Text = "★  Allocated     ·     +  Adding     ·     −  Removing     ·     Chance bonuses add percentage points";
        Vector2[] offsets = [new(112,65), new(306,65), new(306,174), new(500,65), new(500,174), new(112,174)];
        for (int i = 0; i < AtlasTree.Nodes.Length; i++)
        {
            var node = AtlasTree.Nodes[i];
            int branch = i / offsets.Length;
            var sign = new Vector2(branch % 2 == 0 ? -1 : 1, branch < 2 ? -1 : 1);
            var pos = Hub + sign * offsets[i % offsets.Length] - new Vector2(85,34);
            var button = ActionButton(this, "Atlas" + node.Id, (int)pos.X, (int)pos.Y, 170, () =>
            {
                _build.ToggleAtlas(node.Id);
                Refresh();
            });
            button.Size = new(170,68);
            button.AddThemeFontSizeOverride("font_size", node.Risk == "" ? 14 : 13);
            button.MouseEntered += () => { _hover = node; Describe(); };
            button.MouseExited += () => { _hover = null; Describe(); };
            button.TooltipText = node.Risk == "" ? node.Detail : $"{node.Effect} · {node.Risk}";
            _buttons.Add(node.Id, button);
        }
        Refresh();
    }

    public override void _Process(double delta)
    {
        if (IsVisibleInTree() && _last != (_build.AtlasPoints, _build.Funds, _build.PlannedAtlas, _build.ActiveAtlas)) Refresh();
    }

    private void Describe()
    {
        _detail.Text = "Select a branch from the center. Hover over a node to see its costs and tradeoffs.";
        if (_hover is not { } node) return;
        string status = _build.AtlasLock(node);
        if (status == "") status = _build.PlannedAtlas.Has(node.Id) ? "Refund for 1 gold" : "Spend 1 point";
        _detail.Text = $"{node.Name}   ·   {node.Effect}   {node.Risk}   {node.Detail}    ·    {status}";
    }

    private void Refresh()
    {
        var plan = _build.PlannedAtlas;
        _last = (_build.AtlasPoints, _build.Funds, plan, _build.ActiveAtlas);
        _points.Text = $"Atlas Tree     ·     {_build.AtlasPoints} points available     ·     {_build.Funds} gold";
        for (int i = 0; i < AtlasTree.Nodes.Length; i++)
        {
            var node = AtlasTree.Nodes[i];
            var button = _buttons[node.Id];
            bool selected = plan.Has(node.Id);
            bool active = _build.ActiveAtlas.Has(node.Id);
            string mark = selected ? active ? "★ " : "+ " : active ? "− " : "";
            string accent = ColorsByBranch[i / 6];
            button.Text = $"{mark}{node.Name}\n{node.Effect}";
            if (node.Risk != "") button.Text += $"\n{node.Risk}";
            button.AddThemeStyleboxOverride("normal", Frame(selected ? "453442" : "211d27", selected ? accent : "665468"));
            button.Modulate = selected || plan.Has(node.Parent) || active ? new Color(accent) : new Color("99929f");
        }
        Describe();
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 Center(Atlas id) => id == 0 ? Hub : _buttons[id].GetRect().GetCenter();
        foreach (var node in AtlasTree.Nodes)
            DrawLine(Center(node.Parent), Center(node.Id), new Color(_build.PlannedAtlas.Has(node.Id) ? "edbe78" : "715b69"), 3, true);
        DrawCircle(Hub, 24, new Color("bd9058"));
        DrawCircle(Hub, 21, new Color("271d30"));
        for (int i = 0; i < 8; i++)
            DrawLine(Hub, Hub + Vector2.Up.Rotated(i * Mathf.Pi / 4) * (i % 2 == 0 ? 16 : 9), new Color("edbe78"), 2, true);
    }
}
