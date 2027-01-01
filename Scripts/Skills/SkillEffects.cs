using Godot;
using System;
using System.Collections.Generic;

public sealed partial class SkillSystem
{
    private readonly List<(Vector2 Point, float Expires)> _corpses = new();
    private float _evading, _time, _guardWindow, _evadeWindow, _cry;
    internal float EvasionRemaining => _evading;
    private int _cryPower;
    public event Action<Vector2>? Reposition;

    public sealed class Ally(long id, string skill, Vector2 position, SkillEffect effect, Damage attack, float lifetime, StatusPayload? status)
    {
        public readonly long Id = id;
        public readonly string Skill = skill;
        public readonly SkillEffect Effect = effect;
        public readonly Damage Attack = attack;
        public readonly StatusPayload? Status = status;
        public long Owner => Attack.Source;
        public Vector2 Position = position;
        public float Life = lifetime, Next;
        public long Target;
    }

    private readonly List<Ally> _allies = new();
    private long _nextAlly;
    public IReadOnlyList<Ally> Allies => _allies;

    private void UpdateAllies(Vector2 origin, float delta)
    {
        for (int i = _allies.Count-1; i >= 0; i--)
        {
            var a = _allies[i];
            if ((a.Life -= delta) <= 0 || !Slots.Contains(a.Skill))
            {
                _allies.RemoveAt(i);
                continue;
            }
            if (a.Position.DistanceTo(origin) > 480 || !_combat.Visible(origin,a.Position)) a.Position = origin;
            var e = a.Effect;
            if ((a.Next -= delta) <= 0)
            {
                _visited.Clear();
                a.Next = .2f;
                a.Target = 0;
                if (Nearest(a.Position,400,out var victim))
                {
                    a.Target = victim.Id;
                    if (a.Position.DistanceTo(victim.Position) <= e.Reach)
                    {
                        Arc?.Invoke(a.Position,victim.Position);
                        _combat.Strike(victim,a.Attack,a.Position.DirectionTo(victim.Position),a.Status);
                        a.Next = e.Interval;
                    }
                }
            }
            var goal = origin + Vector2.FromAngle(a.Id*2.4f)*36;
            if (_enemies.TryGet(a.Target,out var enemy) && !enemy.Body.Dead)
                goal = enemy.Position.MoveToward(a.Position,e.Reach*.6f);
            var next = a.Position.MoveToward(goal,e.Speed*delta);
            if (_combat.Walkable(next) && _combat.Visible(a.Position,next)) a.Position = next;
        }
    }

    private int SummonCount(string id)
    {
        int count = 0;
        foreach (var ally in _allies) if (ally.Skill == id) count++;
        return count;
    }

    private int SummonCap(SkillEffect effect) => effect.Solitary ? 1 : Math.Min(6, effect.Count + PowerOf(Power.Pack));

    internal string? SkeletonStatus(SkillDefinition def)
    {
        if (def != SkillCatalog.RaiseSkeleton) return null;
        return $"{SummonCount(def.Id)}/{_skeletonCap}";
    }

    private int _skeletonCap=SkillCatalog.RaiseSkeleton.Effect.Count;
    private void RefreshSkeletonCap()
    {
        var def=SkillCatalog.RaiseSkeleton;
        var effect=def.Effect;
        SkillModifiers mod=default;
        TalentCast(def,ref effect,ref mod);
        var links=_equipment?.Character?.Attached(def.Id) ?? [];
        if (links.Length==0) SupportRule.Apply(def,_player.Gear.Gift(def.Id),ref effect,ref mod);
        foreach (var link in links) SupportRule.Apply(def,link,ref effect,ref mod);
        _skeletonCap=SummonCap(effect);
    }

    private bool CastSpecial(SkillDefinition def, SkillEffect e, Vector2 origin, Vector2 aim,
        Enemy target, Damage damage, float radius, float duration, StatusPayload? status)
    {
        var point = def.Id is "retaliation" or "consecration" ? origin : target.Position;
        if (def.Target==Targeting.Cursor)
        {
            point=origin+aim.LimitLength(def.Range);
            if (!_combat.Visible(origin,point)) return false;
        }
        if (def.Id == "retaliation" && _guardWindow <= 0 || def.Id == "echo" && _evadeWindow <= 0) return false;
        switch (e.Kind)
        {
            case EffectKind.Summon:
                int count = SummonCount(def.Id);
                int cap = SummonCap(e);
                if (count >= cap || _allies.Count >= MaxAllies) return false;
                int batch = def.Id == "souls" ? Math.Min(cap-count,MaxAllies-_allies.Count) : 1;
                for (int i=0; i<batch; i++)
                    _allies.Add(new(--_nextAlly,def.Id,origin,e,damage,duration > 0 ? duration : float.PositiveInfinity,status));
                if (def.Id == "echo") _evadeWindow = 0;
                break;
            case EffectKind.Step:
                point = origin + aim.Normalized()*def.Range;
                if (Reposition == null || !_combat.Visible(origin,point) || !_combat.Walkable(point)) return false;
                Reposition(point);
                _evading = .18f;
                _evadeWindow = _guardWindow = .6f;
                Arc?.Invoke(origin,point);
                _combat.Area(point,radius,aim,Mathf.Pi,damage,status);
                Ring?.Invoke(point,radius,Colors.Violet);
                break;
            case EffectKind.Drain:
                int before = target.Body.Health;
                _combat.Strike(target,damage,Vector2.Zero,status);
                _player.Heal(Math.Min(e.Count,(before-target.Body.Health)/2));
                Arc?.Invoke(origin,point);
                break;
            case EffectKind.Mark:
                if (Statuses.Has(target.Id,"judgment") || status == null) return false;
                Statuses.Apply(target.Id,status.Value);
                Ring?.Invoke(point,24,Colors.Gold);
                break;
            case EffectKind.Shield:
                _wardTime = duration;
                _player.Barrier = Math.Max(_player.Barrier,e.Power);
                _guardWindow = .6f;
                Ring?.Invoke(origin,42,Colors.Gold);
                break;
            case EffectKind.Cry:
                _cry = duration;
                _cryPower = e.Power;
                Ring?.Invoke(origin,70,Colors.Red);
                break;
            case EffectKind.Corpse:
                int index = _corpses.FindLastIndex(c => origin.DistanceTo(c.Point) <= def.Range && _combat.Visible(origin,c.Point));
                if (index < 0) return false;
                point = _corpses[index].Point;
                _corpses.RemoveAt(index);
                _combat.Area(point,radius,Vector2.Right,Mathf.Pi,damage,status);
                Ring?.Invoke(point,radius,Colors.Purple);
                break;
            case EffectKind.Ground:
            case EffectKind.Trap:
            case EffectKind.Sweep:
                if (_fields.Count >= MaxFields) return false;
                if (e.Kind == EffectKind.Trap && _fields.Exists(f => f.TrapId == def.Id)) return false;
                if (def.Id=="retaliation") _guardWindow = 0;
                var field = new Field(e,damage,radius,duration,status)
                {
                    TrapId = e.Kind==EffectKind.Trap ? def.Id : null,
                    Anchor = e.Kind == EffectKind.Sweep ? null : point,
                    Direction = def.Target == Targeting.Self ? Vector2.Right : aim,
                    NextPulse = e.Delay
                };
                if (UpdateField(field,origin,0) && duration>0) _fields.Add(field);
                break;
            default: return false;
        }
        return true;
    }
}
