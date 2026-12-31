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
    private string? _sweepId;
    private int _pulse;
    private Color _color;
    internal static Color Tint(DamageType type) => EffectLook.For(type).Tint;
    private int _selected;
    private double _refresh;

    public void Bind(SkillSystem skills, CanvasLayer hud)
    {
        _skills = skills;
        _marks.Draw+=Indicators;
        AddChild(_marks);
        skills.Sweep += (field,pulse) =>
        {
            _swing = field.Center;
            _angle = field.Direction.Angle();
            _radius = field.Radius;
            _color = Tint(field.Effect.Type);
            _sweepId=field.Damage.Ability;
            _pulse=pulse;
            _swingTime = SwingDuration;
        };
        ZIndex = Depth.Ability;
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
        _marks.QueueRedraw();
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
        text.AppendLine(_skills.Training ? $"{GameShell.Binding("skills")} select   Shift+K cycle   L remove   Shift+U boost" : $"{GameShell.Binding("skills")} inspect skill    •    Learn through permanent progression");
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

    private readonly Node2D _marks=new() { ZAsRelative=false,ZIndex=Depth.Indicator };
    private void Indicators()
    {
        // Keep bars in one pass to avoid alternating solid and textured draws per sprite.
        Rect2 visible = (GetCanvasTransform().AffineInverse()*GetViewportRect()).Grow(120);
        foreach (ref readonly var enemy in _skills.VisibleEnemies)
        {
            var body=enemy.Body;
            if (body.Dead || body.Health>=body.Maximum || !visible.HasPoint(enemy.Position)) continue;
            float scale=HollowView.SizeOf(HollowView.Row(enemy));
            var p=enemy.Position-new Vector2(12,39)*scale;
            _marks.DrawRect(new(p,new Vector2(24,4)*scale),new Color("130f17"));
            _marks.DrawRect(new(p+Vector2.One*scale,new Vector2(Mathf.Clamp(22f*body.Health/body.Maximum,1,21),2)*scale),new Color("e45656"));
        }
        if (_skills.Statuses.Count > 0)
            foreach (var enemy in _skills.VisibleEnemies)
            {
                var s = _skills.Statuses;
                if (!visible.HasPoint(enemy.Position) || !s.Has(enemy.Id)) continue;
                var p = enemy.Position + Vector2.Up*34;
                if (s.Has(enemy.Id,"judgment")) _marks.DrawArc(p,6,0,Mathf.Tau,10,Colors.Gold,2);
                var status=EffectLook.Status(s,enemy.Id);
                EffectLook.Sigil(_marks,status,p,16,0);
            }
    }

    private float SwingDuration => _sweepId switch { "cleave"=>.26f, "flurry"=>.12f, _=>.13f };

    private void DrawSwing()
    {
        if (Ui.Reduced || GameShell.Effects==0 || _sweepId is not ("cleave" or "flurry"))
        {
            DrawArc(_swing,_radius,_angle-1.1f,_angle+1.1f,24,_color,4);
            return;
        }
        float t=1-_swingTime/SwingDuration;
        float fade=1-t*t;
        bool heavy=_sweepId=="cleave";
        var tint=heavy ? new Color("ff994a") : new Color("56efca");
        float sign=heavy || _pulse%3!=1 ? 1 : -1;
        float head=Mathf.Min(1,.12f+1.55f*t);
        float tail=Mathf.Max(0,1.45f*t-.45f);
        Vector2 Point(float u)
        {
            if (heavy) return _swing+Vector2.FromAngle(_angle-1.1f+2.2f*u)*_radius;
            float skew=_pulse%3==2 ? 0 : sign*(u-.5f)*.98f;
            return _swing+Vector2.FromAngle(_angle+skew)*(_radius*(.18f+.82f*u));
        }
        var prev=Point(tail);
        for (int i=1;i<=20;i++)
        {
            float f=i/20f;
            var next=Point(Mathf.Lerp(tail,head,f));
            float width=(heavy ? 13 : 7)*Mathf.Sin(f*2.9f);
            DrawLine(prev,next,new Color(tint,fade*f),width,true);
            DrawLine(prev,next,new Color(Colors.White,fade*f),2,true);
            prev=next;
        }
    }

    public override void _Draw()
    {
        if (_swingTime > 0) DrawSwing();
        foreach (var ally in _skills.Allies)
        {
            var at = ally.Position;
            DrawCircle(at,11,new Color("090c17ab"));
            if (ally.Skill=="skeleton") Art.Stamp(this,4,at+Vector2.Up*10,30,Colors.White);
            else DrawTextureRect(Art.Icon(Art.Glyph(ally.Skill)),new(at-new Vector2(14,22),Vector2.One*28),false);
        }
        if (_skills.Trap is { } trap) DrawArc(trap,110,0,Mathf.Tau,48,Colors.LightBlue,2);
        for (int i = 0; i < _skills.Companions; i++)
        {
            var p = _skills.Companion(i);
            if (_skills.Hawk)
                Art.Stamp(this,5,p,34,Colors.White);
            else Art.Stamp(this,3,p,22,Colors.MediumPurple);
        }
        foreach (var arc in _arcs)
        {
            var bend = (arc.To-arc.From).Normalized().Orthogonal()*8;
            var a = arc.From.Lerp(arc.To,.36f)+bend;
            var b = arc.From.Lerp(arc.To,.59f)-bend;
            DrawLine(arc.From,a,Colors.SkyBlue,3);
            DrawLine(a,b,Colors.White,3);
            DrawLine(b,arc.To,Colors.SkyBlue,3);
        }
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
                if (field.Effect.Kind == EffectKind.Trap)
                    DrawTextureRect(Art.Icon(45),new(field.Center-Vector2.One*15,Vector2.One*30),false);
                if (GameShell.Effects>0)
                    for (int j=0;j<(GameShell.Effects==64 ? 3 : 6);j++)
                    {
                        var ray = Vector2.FromAngle(j*Mathf.Tau/(GameShell.Effects==64 ? 3 : 6)+(Ui.Reduced ? 0 : field.Elapsed*.4f));
                        EffectLook.Sigil(this,field.Effect.Type,field.Center+ray*field.Radius,18,field.Elapsed,GameShell.Opacity);
                    }
                continue;
            }
            for (int j = 0; j < field.Effect.Count; j++)
            {
                var point = field.Blade(j);
                var tangent = (point - field.Center).Normalized().Orthogonal();
                DrawSetTransform(point,tangent.Angle()+Mathf.Pi/4);
                Art.Stamp(this,6,default,38,Colors.White);
                DrawSetTransform(default);
            }
        }
    }
}
