using Godot;
using System.Collections.Generic;

public partial class CombatView : Node2D
{
    private readonly record struct Effect(Vector2 Point, Color Color, float Radius, string Text, float End, int DeathRow);
    private readonly List<Effect> _effects = new();
    private CombatSystem _combat = null!;
    private float _time;
    private float _swingEnd;
    private Vector2 _origin;
    private float _angle, _impactHold;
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
        combat.Executed += warning =>
        {
            if (warning.Move is Pattern.Mortar or Pattern.Slam)
                Add(warning.Target, Colors.Tomato, warning.Radius, "");
        };
        combat.Impact += (point, weapon) => Add(point, Tint(weapon), Mathf.Max(10, weapon.Blast), "");
        combat.HitResolved += (hit, point) =>
        {
            Sound.Play(hit.Target == 0 ? hit.Amount==0 ? Cue.Ward : Cue.Hurt : hit.Killed ? Cue.Death : hit.Critical ? Cue.Critical : Cue.Hit);
            if (hit.Target != 0 && hit.Critical && _time < _swingEnd) _impactHold = .04f;
            Color color = hit.Target == 0 ? Colors.Tomato : hit.Critical ? Colors.Gold : Colors.White;
            if (hit.Target != 0 && !hit.Critical) color = hit.Type switch
            {
                DamageType.Holy => Colors.Gold, DamageType.Shadow => Colors.MediumPurple,
                DamageType.Poison => Colors.YellowGreen, DamageType.Cold => Colors.Cyan,
                DamageType.Fire => Colors.Coral, DamageType.Lightning => Colors.LightSkyBlue, _ => color
            };
            Add(point, color, hit.Killed ? 24 : 8, $"{(hit.Critical ? "CRIT " : "")}-{hit.Amount}");

        };
    }

    private static Color Tint(ShotSpec shot) => shot.Type switch
    {
        DamageType.Physical => shot.Speed > 900 ? Colors.White : shot.MaxHits>1 ? Colors.Gold : Colors.Wheat,
        DamageType.Shadow => Colors.MediumPurple,
        DamageType.Poison => Colors.YellowGreen,
        DamageType.Arcane => Colors.DeepSkyBlue,
        DamageType.Fire => Colors.OrangeRed,
        _ => Colors.Cyan
    };

    internal void Fall(in Enemy enemy)
    {
        int row=HollowView.Row(enemy);
        if (row==10 && _effects.Count>=GameShell.Effects && _effects.Count>0) _effects.RemoveAt(0);
        Add(enemy.Position,Colors.OrangeRed,30,"",row);
    }

    public void Ring(Vector2 point, float radius, Color color) => Add(point, color, radius, "");

    private void Add(Vector2 point, Color color, float radius, string text, int deathRow = 0)
    {
        if (text.Length == 0 && GameShell.Effects == 0) return;
        if (_effects.Count < (GameShell.Effects == 0 ? 32 : GameShell.Effects)) _effects.Add(new(point, color, radius, text, _time + Duration, deathRow));
    }

    public override void _Process(double delta)
    {
        // Briefly hold only the weapon animation. Simulation and warnings keep moving.
        float hold = Mathf.Min((float)delta, _impactHold);
        _impactHold -= hold;
        _swingEnd += hold;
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
            float sweep = Mathf.Clamp(1 - (_swingEnd - _time) / .17f, 0, 1);
            var tip = Vector2.FromAngle(_angle + arc * (2 * sweep - 1)) * _weapon.Range;
            DrawLine(_origin + tip * .4f, _origin + tip, Colors.White, 4);
            float end = _angle - arc + arc*2*sweep;
            if (GameShell.Effects>0)
                for (int j=0;j<3;j++)
                    DrawArc(_origin,_weapon.Range-5*j,Mathf.Max(_angle-arc,end-.95f),end,16,
                        new Color(Colors.Wheat,GameShell.Opacity*(1-j*.29f)),5);
            var edge = new Color("ffd99188");
            DrawLine(_origin, _origin + Vector2.FromAngle(_angle - arc) * _weapon.Range, edge, 2);
            DrawLine(_origin, _origin + Vector2.FromAngle(_angle + arc) * _weapon.Range, edge, 2);
        }
        for (int i = 0; i < _combat.Shots.Count; i++)
        {
            var shot = _combat.Shots[i];
            if (shot.Hostile) continue;
            var tint = Tint(shot.Spec);
            DrawSetTransform(shot.Position,shot.Direction.Angle());
            Art.Stamp(this,shot.Spec.Type==DamageType.Physical ? 1 : 0,new(-9,0),shot.Spec.Blast>0 ? 36 : 24,tint);
            DrawSetTransform(default);
            if (shot.Spec.Blast > 0 && GameShell.Lighting && GameShell.Effects > 0 && i < 20)
                DrawTextureRect(Art.Halo, new(shot.Position - Vector2.One * 35, Vector2.One * 70), false,
                    new Color(Tint(shot.Spec), GameShell.Opacity));
            if (shot.Spec.Type!=DamageType.Physical)
                Art.Stamp(this,3,shot.Position,shot.Spec.Blast>0 ? 16 : 9,Colors.White);
        }
        foreach (var fx in _effects)
        {
            float progress = 1 - (fx.End - _time) / Duration;
            if (GameShell.Effects > 0) DrawArc(fx.Point, fx.Radius * (.4f + progress), 0, Mathf.Tau, 24, new Color(fx.Color, GameShell.Opacity * (1 - progress)), 3);
            if (GameShell.Effects>0 && progress<.5f)
                Art.Stamp(this,3,fx.Point,Mathf.Min(52,fx.Radius+18)*(1-progress),new Color(fx.Color,GameShell.Opacity));
            if (GameShell.Effects > 0 && fx.DeathRow>0)
            {
                float scale=HollowView.SizeOf(fx.DeathRow);
                DrawSetTransform(fx.Point,progress*1.4f,Vector2.One*scale);
                DrawTextureRectRegion(Art.Actors,new(-16,-34,32,40),new(0,fx.DeathRow*40,32,40),
                    new Color(1,.66f,.48f,(1-progress)*GameShell.Opacity));
                DrawSetTransform(default);
                for (int i = 0; i < 5; i++)
                {
                    var shard = Vector2.FromAngle(i * Mathf.Tau / 5);
                    var position = fx.Point + shard * progress * 34;
                    DrawLine(position, position + shard * 6, new Color(fx.Color, GameShell.Opacity * (1 - progress)), 3);
                }
            }
            if (!GameShell.Numbers || fx.Text.Length == 0) continue;
            var point = fx.Point + new Vector2(-12, -30 - 36 * progress);
            DrawStringOutline(ThemeDB.FallbackFont, point, fx.Text, fontSize: 17, size: 4, modulate: Colors.Black);
            DrawString(ThemeDB.FallbackFont, point, fx.Text, fontSize: 17, modulate: fx.Color);
        }
    }
}
