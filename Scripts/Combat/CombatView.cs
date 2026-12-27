using Godot;
using System.Collections.Generic;

public partial class CombatView : Node2D
{
    private readonly record struct Effect(Vector2 Point, Color Color, float Radius, string Text, float End);
    private readonly List<Effect> _effects = new();
    private CombatSystem _combat = null!;
    private float _time;
    private float _swingEnd;
    private Vector2 _origin;
    private float _angle;
    private Weapon _weapon = Weapon.Sword;
    public float Duration { get; set; } = .38f;

    public void Bind(CombatSystem combat)
    {
        _combat = combat;
        ZIndex = 5;
        combat.Swing += (origin, aim, weapon) =>
        {
            _origin = origin;
            _angle = aim.Angle();
            _weapon = weapon;
            _swingEnd = _time + .17f;
        };
        combat.Impact += (point, weapon) => Add(point, Tint(weapon), Mathf.Max(10, weapon.Blast), "");
        combat.HitResolved += (hit, point) =>
        {
            Color color = hit.Target == 0 ? Colors.Tomato : hit.Critical ? Colors.Gold : Colors.White;
            Add(point, color, hit.Killed ? 24 : 8, $"{(hit.Critical ? "CRIT " : "")}-{hit.Amount}");
            if (hit.Killed) Add(point, Colors.OrangeRed, 30, "");
        };
    }

    private static Color Tint(ShotSpec shot) => shot.Type switch
    {
        DamageType.Physical => Colors.Wheat,
        DamageType.Fire => Colors.OrangeRed,
        _ => Colors.Cyan
    };

    public void Ring(Vector2 point, float radius, Color color) => Add(point, color, radius, "");

    private void Add(Vector2 point, Color color, float radius, string text)
    {
        if (_effects.Count < 128) _effects.Add(new(point, color, radius, text, _time + Duration));
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        for (int i = _effects.Count - 1; i >= 0; i--)
            if (_time >= _effects[i].End) _effects.RemoveAt(i);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_time < _swingEnd)
        {
            float arc = _weapon.HalfArc;
            DrawArc(_origin, _weapon.Range, _angle - arc, _angle + arc, 32, Colors.Wheat, 4);
            var edge = new Color("ffd99188");
            DrawLine(_origin, _origin + Vector2.FromAngle(_angle - arc) * _weapon.Range, edge, 2);
            DrawLine(_origin, _origin + Vector2.FromAngle(_angle + arc) * _weapon.Range, edge, 2);
        }
        for (int i = 0; i < _combat.Shots.Count; i++)
        {
            var shot = _combat.Shots[i];
            DrawLine(shot.Position, shot.Position - shot.Direction * 22, Tint(shot.Spec), 3);
            DrawCircle(shot.Position, shot.Spec.Blast > 0 ? 7 : 3, Tint(shot.Spec));
        }
        foreach (var fx in _effects)
        {
            float progress = 1 - (fx.End - _time) / Duration;
            DrawArc(fx.Point, fx.Radius * (.4f + progress), 0, Mathf.Tau, 24, new Color(fx.Color, 1 - progress), 3);
            if (fx.Text.Length == 0) continue;
            var point = fx.Point + new Vector2(-12, -30 - 36 * progress);
            DrawStringOutline(ThemeDB.FallbackFont, point, fx.Text, fontSize: 17, size: 4, modulate: Colors.Black);
            DrawString(ThemeDB.FallbackFont, point, fx.Text, fontSize: 17, modulate: fx.Color);
        }
    }
}
