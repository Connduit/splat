using Godot;
using System.Collections.Generic;

public partial class CombatView : Node2D
{
    private readonly record struct Effect(Vector2 Point, Color Color, float Radius, string Text, float End, float Life, int DeathRow, int SpriteRow, DamageType? Element);
    private readonly List<Effect> _effects = new();
    private CombatSystem _combat = null!;
    private float _time;
    private float _swingEnd;
    private Vector2 _origin;
    private float _angle, _impactHold, _swingLife=.17f;
    private Weapon _weapon = Weapon.Sword;
    public float Duration { get; set; } = .38f;

    public void Bind(CombatSystem combat)
    {
        _combat = combat;
        ZIndex = Depth.Effects;
        combat.Swing += (origin, aim, weapon) =>
        {
            _origin = origin;
            _angle = aim.Angle();
            _weapon = weapon;
            _swingLife=Mathf.Min(combat.Period,weapon.TwoHanded ? .24f : weapon.Category==WeaponCategory.Dagger ? .11f : .17f);
            _swingEnd = _time + _swingLife;
        };
        combat.Executed += warning =>
        {
            if (warning.Move is Pattern.Mortar or Pattern.Slam)
                Add(warning.Target, Colors.Tomato, warning.Radius, "");
        };
        combat.Impact += (point, weapon) =>
        {
            if (weapon.Blast>0) Sound.Play(weapon.Type==DamageType.Cold ? Cue.Shatter : Cue.Blast);
            var effect=EffectLook.For(weapon.Type);
            Add(point,effect.Tint,Mathf.Max(10,weapon.Blast),"",life:effect.Duration,element:weapon.Type);
        };
        combat.WardHit += (at,shield,barrier) =>
        {
            if (shield>0) Add(at,Colors.LightSkyBlue,32,"",life:.28f,element:DamageType.Cold);
            if (barrier>0) Add(at,Colors.Gold,42,"",life:.32f,element:DamageType.Holy);
            Sound.Play(Cue.Ward);
        };
        combat.HitResolved += (hit, point) =>
        {
            Sound.Play(hit.Target == 0 ? hit.Amount==0 ? Cue.Ward : Cue.Hurt : hit.Killed ? Cue.Death : hit.Critical ? Cue.Critical : Cue.Hit);
            if (hit.Target != 0 && hit.Critical && _time < _swingEnd) _impactHold = Ui.Reduced ? 0 : GameShell.ImpactHold;
            Color color = hit.Target == 0 ? Colors.Tomato : hit.Critical ? Colors.Gold : Colors.White;
            if (hit.Target!=0 && !hit.Critical) color=EffectLook.For(hit.Type).Tint;
            Add(point, color, hit.Killed ? 24 : hit.Critical ? 17 : 8, hit.Amount==0 ? "Guard" : $"{(hit.Critical ? "CRIT " : "")}-{hit.Amount}",element:hit.Type);

        };
    }

    internal void Fall(in Enemy enemy)
    {
        int row=HollowView.Row(enemy);
        if (row==10 && _effects.Count>=GameShell.Effects && _effects.Count>0) _effects.RemoveAt(0);
        Add(enemy.Position,Colors.OrangeRed,30,"",row,spriteRow:HollowView.SheetRow(enemy));
    }

    public void Ring(Vector2 point, float radius, Color color) => Add(point, color, radius, "");

    private void Add(Vector2 point, Color color, float radius, string text, int deathRow = 0,float? life=null,int spriteRow=0,DamageType? element=null)
    {
        if (text.Length == 0 && GameShell.Effects == 0) return;
        if (_effects.Count < (GameShell.Effects == 0 ? 32 : GameShell.Effects)) _effects.Add(new(point, color, radius, text, _time + (life ?? Duration), life ?? Duration, deathRow,spriteRow,element));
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
            float sweep = Mathf.Clamp(1 - (_swingEnd - _time) / _swingLife, 0, 1);
            var tip = Vector2.FromAngle(_angle + arc * (2 * sweep - 1)) * _weapon.Range;
            DrawLine(_origin + tip * .4f, _origin + tip, Colors.White, _weapon.TwoHanded ? 7 : 3);
            float end = _angle - arc + arc*2*sweep;
            if (GameShell.Effects>0)
                for (int j=0;j<3;j++)
                    DrawArc(_origin,_weapon.Range-5*j,Mathf.Max(_angle-arc,end-.95f),end,16,
                        new Color(Colors.Wheat,GameShell.Opacity*(1-j*.29f)),5);
            var edge = new Color("ffd99188");
            DrawLine(_origin, _origin + Vector2.FromAngle(_angle - arc) * _weapon.Range, edge, 2);
            DrawLine(_origin, _origin + Vector2.FromAngle(_angle + arc) * _weapon.Range, edge, 2);
        }
        var visible=GetCanvasTransform().AffineInverse()*GetViewportRect();
        var margin=visible.Grow(120);
        for (int i = 0; i < _combat.Shots.Count; i++)
        {
            var shot = _combat.Shots[i];
            if (shot.Hostile || !margin.HasPoint(shot.Position)) continue;
            var look=EffectLook.For(shot.Spec.Type);
            var tint=look.Tint;
            DrawSetTransform(shot.Position,shot.Direction.Angle());
            if (GameShell.Effects>0 && i<GameShell.Effects)
                DrawLine(new(-24,0),default,new Color(tint,.52f*GameShell.Opacity),3);
            EffectLook.Sigil(this,shot.Spec.Type,default,look.Size*(shot.Spec.Blast>0 ? 1.4f : 1),_time);
            DrawSetTransform(default);
            if (shot.Spec.Blast > 0 && GameShell.Lighting && GameShell.Effects >= look.Detail*64 && i < 20)
                DrawTextureRect(Art.Halo, new(shot.Position - Vector2.One * 35, Vector2.One * 70), false,
                    new Color(tint,GameShell.Opacity*look.Intensity));
            if (shot.Spec.Type!=DamageType.Physical)
                Art.Stamp(this,3,shot.Position,shot.Spec.Blast>0 ? 16 : 9,Colors.White);
        }
        foreach (var fx in _effects)
        {
            if (!margin.HasPoint(fx.Point) && !visible.Intersects(new Rect2(fx.Point-Vector2.One*fx.Radius,Vector2.One*2*fx.Radius))) continue;
            float progress = 1 - (fx.End - _time) / fx.Life;
            if (GameShell.Effects > 0) DrawArc(fx.Point, fx.Radius * (.4f + progress), 0, Mathf.Tau, 24, new Color(fx.Color, GameShell.Opacity * (1 - progress)), 3);
            if (GameShell.Effects>0 && fx.Element is {} element)
            {
                var look=EffectLook.For(element);
                EffectLook.Sigil(this,element,fx.Point,look.Size*(1.45f-progress),progress*fx.Life,
                    GameShell.Opacity*(1-progress));
                if (!Ui.Reduced && GameShell.Effects>=look.Detail*64 && fx.Radius>=16)
                    for (int j=-1;j<=1;j++)
                    {
                        var dir=Vector2.FromAngle((fx.Point-_origin).Angle()+j*.68f);
                        var at=fx.Point+dir*progress*42;
                        DrawLine(at,at+dir*6,new Color(look.Tint,(1-progress)*GameShell.Opacity),2);
                    }
            }
            else if (GameShell.Effects>0 && progress<.5f)
                Art.Stamp(this,3,fx.Point,Mathf.Min(52,fx.Radius+18)*(1-progress),new Color(fx.Color,GameShell.Opacity));
            if (GameShell.Effects > 0 && fx.DeathRow>0)
            {
                float scale=HollowView.SizeOf(fx.DeathRow);
                DrawSetTransform(fx.Point,progress*1.4f,Vector2.One*scale);
                DrawTextureRectRegion(Art.Actors,new(-16,-34,32,40),new(0,fx.SpriteRow*40,32,40),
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
