using Godot;
using System.Collections.Generic;
using System.Text;

public partial class SkillView : Node2D
{
    private SkillSystem _skills = null!;
    private readonly Label _label = new();
    private readonly List<(Vector2 From, Vector2 To)> _arcs = new();
    private float _arcTime;
    private int _selected;
    private double _refresh;

    public void Bind(SkillSystem skills, CanvasLayer hud)
    {
        _skills = skills;
        ZIndex = 4;
        skills.Arc += (a, b) => { _arcs.Add((a, b)); _arcTime = .24f; };
        var panel = new PanelContainer { Position = new(842, 175) };
        hud.AddChild(panel);
        panel.AddChild(_label);
        _label.Draw += DrawSkills;
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("101321e8"),
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 8,
            ContentMarginBottom = 8
        });
        _label.AddThemeFontSizeOverride("font_size", 15);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        var slots = _skills.Slots;
        if (!_skills.Training && (key.Keycode is Key.K or Key.L || (key.ShiftPressed && key.Keycode == Key.U))) return;
        if (GameShell.Shortcut(key,"skills")) _selected = (_selected + 1) % slots.Count;
        else switch (key.Keycode)
        {

            case Key.K: slots.Cycle(_selected); break;
            case Key.L: slots.Equip(_selected, null); break;
            case Key.M: _skills.Mana.SetCurrent(_skills.Mana.Maximum); break;
            case Key.T: _skills.Automatic = !_skills.Automatic; break;
            case Key.I when key.ShiftPressed: _skills.Venom = !_skills.Venom; break;
            case Key.U when key.ShiftPressed:
                if (slots[_selected] is { } skill)
                    skill.Modify(skill.Modifiers == default ? new(.5f, .25f, .25f, 2, 2, .5f) : default);
                break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
        _refresh = 0;
    }

    public override void _Process(double delta)
    {
        _arcTime -= (float)delta;
        if (_arcTime <= 0) _arcs.Clear();
        QueueRedraw();
        _refresh -= delta;
        if (_refresh > 0 || !_label.IsVisibleInTree()) return;
        _refresh = .1;
        var slots = _skills.Slots;
        var mana = _skills.Mana;
        var text = new StringBuilder();
        text.AppendLine($"Mana  {mana.Current}/{mana.Maximum}    Statuses  {_skills.Statuses.Count}");
        for (int i = 0; i < slots.Count; i++)
        {
            bool auto = i >= slots.ManualCount;
            string key = auto ? $"A{i - slots.ManualCount + 1}" : (i < 4 ? GameShell.Binding($"skill_{i + 1}") : "—");
            if (!_skills.Training && slots[i] == null && i != _selected) continue;
            text.Append("      ").Append(i == _selected ? "›  " : "   ").Append(key).Append("   ");
            if (slots[i] is not { } skill) { text.AppendLine("—"); continue; }
            string state = _skills.Defeated ? "defeated" : auto && !_skills.Automatic ? "off" :
                skill.Remaining > .00001f ? $"{skill.Remaining:F1}s" : mana.Current < skill.Definition.Cost ?
                "low mana" : skill.Waiting ? "waiting" : "ready";
            text.AppendLine($"{skill.Definition.Name}{(skill.Modifiers == default ? "" : "+")}   {state}   {skill.Definition.Cost} MP");
        }
        text.AppendLine(slots[_selected]?.Definition.Description ?? "Empty slot");
        text.AppendLine(_skills.Training ? $"{GameShell.Binding("skills")} select   K cycle   L remove   Shift+U boost" : $"{GameShell.Binding("skills")} inspect skill    •    Learn by leveling up");
        text.Append($"T auto {(_skills.Automatic ? "on" : "off")}   Last  {_skills.LastCast}");
        _label.Text = text.ToString();
        _label.QueueRedraw();
    }

    private void DrawSkills()
    {
        var slots = _skills.Slots;
        float line = _label.GetLineHeight() + _label.GetThemeConstant("line_spacing");
        int row = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (!_skills.Training && slots[i] == null && i != _selected) continue;
            row++;
            if (slots[i] is not { } skill) continue;
            var point = new Vector2(0, row * line);
            _label.DrawTextureRect(Art.Icon(Art.Glyph(skill.Definition.Id)), new(point, new Vector2(18, 18)), false);
            if (skill.Remaining > 0)
            {
                float fill = Mathf.Clamp(skill.Remaining / skill.Definition.Cooldown, 0, 1);
                _label.DrawRect(new(point, new Vector2(18, 18 * fill)), new Color("08091cb0"));
            }
        }
    }

    public override void _Draw()
    {
        foreach (var arc in _arcs) DrawLine(arc.From, arc.To, Colors.SkyBlue, 4);
        for (int i = 0; i < _skills.Fields.Count; i++)
        {
            var field = _skills.Fields[i];
            if (field.Effect.Kind != EffectKind.Orbit) continue;
            for (int j = 0; j < field.Effect.Count; j++)
            {
                var point = field.Blade(j);
                var tangent = (point - field.Center).Normalized().Orthogonal();
                DrawLine(point - tangent * 13, point + tangent * 13, Colors.Gold, 5);
            }
        }
    }
}
