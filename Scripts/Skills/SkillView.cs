using Godot;
using System.Collections.Generic;
using System.Text;

public partial class SkillView : Node2D
{
    private SkillSystem _skills = null!;
    private readonly Label _label = new();
    private readonly List<(Vector2 From, Vector2 To)> _arcs = new();
    private float _arcTime, _swingTime;
    private Vector2 _swing;
    private float _angle, _radius;
    private Color _color;
    internal static Color Tint(DamageType type) => type switch
    {
        DamageType.Shadow => Colors.MediumPurple, DamageType.Poison => Colors.YellowGreen,
        DamageType.Holy => Colors.Gold, DamageType.Cold => Colors.Cyan,
        DamageType.Fire => Colors.OrangeRed, DamageType.Arcane => Colors.DeepSkyBlue,
        _ => Colors.Wheat
    };
    private int _selected;
    private double _refresh;

    public void Bind(SkillSystem skills, CanvasLayer hud)
    {
        _skills = skills;
        skills.Sweep += (at,dir,r,type) =>
        {
            _swing = at;
            _angle = dir.Angle();
            _radius = r;
            _color = Tint(type);
            _swingTime = .13f;
        };
        ZIndex = 4;
        skills.Arc += (a, b) => { _arcs.Add((a, b)); _arcTime = .24f; };
        var panel = new PanelContainer { Position = new(842, 194) };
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
        if (!_skills.Training && (key.Keycode == Key.L || (key.ShiftPressed && key.Keycode == Key.K) || (key.ShiftPressed && key.Keycode == Key.U))) return;
        if (GameShell.Shortcut(key,"skills")) _selected = (_selected + 1) % slots.Count;
        else switch (key.Keycode)
        {

            case Key.K when key.ShiftPressed: slots.Cycle(_selected); break;
            case Key.L: slots.Equip(_selected, null); break;
            case Key.M: _skills.Resource.SetCurrent(_skills.Resource.Maximum); break;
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
        _swingTime -= (float)delta;
        _arcTime -= (float)delta;
        if (_arcTime <= 0) _arcs.Clear();
        QueueRedraw();
        _refresh -= delta;
        if (_refresh > 0 || !_label.IsVisibleInTree()) return;
        _refresh = .1;
        var slots = _skills.Slots;
        var pool = _skills.Resource;
        var text = new StringBuilder();
        text.AppendLine($"{_skills.Rule.Name}  {pool.Current}/{pool.Maximum}    Statuses  {_skills.Statuses.Count}");
        for (int i = 0; i < slots.Count; i++)
        {
            bool auto = i >= slots.ManualCount;
            string key = auto ? $"A{i - slots.ManualCount + 1}" : (i < 4 ? GameShell.Binding($"skill_{i + 1}") : "—");
            if (!_skills.Training && slots[i] == null && i != _selected) continue;
            text.Append("      ").Append(i == _selected ? "›  " : "   ").Append(key).Append("   ");
            if (slots[i] is not { } skill) { text.AppendLine("—"); continue; }
            var price = _skills.PaymentFor(skill.Definition);
            string state = _skills.Defeated ? "defeated" : auto && !_skills.Automatic ? "off" :
                skill.Remaining > .00001f ? $"{skill.Remaining:F1}s" : _skills.SkeletonStatus(skill.Definition) ?? _skills.Unavailable(skill.Definition,price) ?? (skill.Waiting ? "waiting" : "ready");
            text.AppendLine($"{skill.Definition.Name}{(skill.Modifiers == default ? "" : "+")}   {state}   {price.Label}");
        }
        text.AppendLine(slots[_selected]?.Definition.Description ?? "Empty slot");
        text.AppendLine(_skills.Training ? $"{GameShell.Binding("skills")} select   Shift+K cycle   L remove   Shift+U boost" : $"{GameShell.Binding("skills")} inspect skill    •    Learn by leveling up");
        text.Append($"T auto {(_skills.Automatic ? "on" : "off")}   Last  {_skills.LastCast}");
        text.Append($"\n{_skills.Rule.Sources}");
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
        if (_swingTime > 0) DrawArc(_swing,_radius,_angle-1.1f,_angle+1.1f,24,_color,4);
        foreach (var ally in _skills.Allies)
        {
            var at = ally.Position;
            DrawCircle(at,12,Tint(ally.Effect.Type).Darkened(.65f));
            DrawTextureRect(Art.Icon(Art.Glyph(ally.Skill)),new(at-Vector2.One*9,Vector2.One*18),false);
        }
        if (_skills.Statuses.Count > 0)
            foreach (var enemy in _skills.VisibleEnemies)
            {
                var s = _skills.Statuses;
                if (!s.Has(enemy.Id)) continue;
                var p = enemy.Position + Vector2.Up*34;
                if (s.Has(enemy.Id,"judgment")) DrawArc(p,6,0,Mathf.Tau,10,Colors.Gold,2);
                DrawCircle(p,3,s.Has(enemy.Id,"freeze") ? Colors.Cyan : s.Has(enemy.Id,"poison") ?
                    Colors.YellowGreen : s.Has(enemy.Id,"burn") ? Colors.OrangeRed : Colors.Lavender);
            }
        if (_skills.Trap is { } trap) DrawArc(trap,110,0,Mathf.Tau,48,Colors.LightBlue,2);
        for (int i = 0; i < _skills.Companions; i++)
        {
            var p = _skills.Companion(i);
            if (_skills.Hawk)
                DrawPolyline([p+new Vector2(-13,-6),p,p+new Vector2(13,-6)],Colors.Gold,4);
            else DrawCircle(p,6,Colors.MediumPurple);
        }
        foreach (var arc in _arcs) DrawLine(arc.From, arc.To, Colors.SkyBlue, 4);
        for (int i = 0; i < _skills.Fields.Count; i++)
        {
            var field = _skills.Fields[i];
            if (field.Effect.Kind != EffectKind.Orbit)
            {
                if (field.Effect.Kind == EffectKind.Sweep) continue;
                var color = Tint(field.Effect.Type);
                DrawArc(field.Center,field.Radius,0,Mathf.Tau,48,new Color(color,.55f),2);
                if (field.Elapsed < field.Effect.Delay)
                    DrawArc(field.Center,field.Radius*field.Elapsed/field.Effect.Delay,0,Mathf.Tau,32,color,3);
                if (field.Effect.Kind == EffectKind.Trap) DrawCircle(field.Center,6,color);
                continue;
            }
            for (int j = 0; j < field.Effect.Count; j++)
            {
                var point = field.Blade(j);
                var tangent = (point - field.Center).Normalized().Orthogonal();
                DrawLine(point - tangent * 13, point + tangent * 13, Colors.Gold, 5);
            }
        }
    }
}
