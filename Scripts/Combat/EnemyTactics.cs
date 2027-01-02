using Godot;
using System.Collections.Generic;

public enum Role { Melee, Heavy, Archer, Mage }
public enum Pattern { Slam, Mortar, Bolt, Fan, Wall, Ranks, Orbit, Cross, Ring, Rush }
public sealed record BossPhase(float Threshold, float Interval, int Guards, params Pattern[] Moves);
public sealed record BossPlan(LootTable Reward, params BossPhase[] Phases)
{
    public static readonly BossPlan King = new(new(1, 1, 1, 20, 3, Weights: [0, 0, 400, 400, 175, 25]),
        new(1, 2.4f, 0, Pattern.Slam, Pattern.Mortar),
        new(.66f, 2, 2, Pattern.Fan, Pattern.Mortar, Pattern.Slam),
        new(.30f, 1.55f, 2, Pattern.Mortar, Pattern.Fan, Pattern.Slam));
    public static readonly BossPlan Keeper = King with
    {
        Reward = new(1, 1, 1, 12, 2, Weights: [0, 0, 300, 450, 200, 50])
    };
}

public static class EnemyTactics
{
    public static EnemyDefinition Specialist(EnemyDefinition basis, Role role) => role switch
    {
        Role.Heavy => basis with
        {
            Name = basis.Faction==Province.Woods ? "Treant" : basis.Faction==Province.Depths ? "Anvil" : "Breaker",
            Role = role,
            Speed = basis.Speed * .72f,
            MaxHealth = basis.MaxHealth * 3,
            Damage = basis.Damage * 2,
            AttackRange = 75,
            AttackRate = .5f,
            Experience = 14
        },
        Role.Archer => basis with
        {
            Name = basis.Faction==Province.Woods ? "Thornbow" : basis.Faction==Province.Depths ? "Gunner" : "Slinger",
            Role = role,
            AttackRange = 390,
            Preferred = 245,
            AttackRate = .4f,
            Experience = 9
        },
        Role.Mage => basis with
        {
            Name = basis.Faction==Province.Woods ? "Spore witch" : basis.Faction==Province.Depths ? "Smelter" : "Hexer",
            Role = role,
            AttackRange = 360,
            Preferred = 210,
            AttackRate = .28f,
            Damage = basis.Damage * 2,
            Experience = 12
        },
        _ => basis
    };
}

// Snapshot geometry so the warning and eventual hit agree even after knockback.
public readonly record struct Warning(long Owner, Pattern Move, Vector2 Origin, Vector2 Target,
    float Radius, float Duration, float Left);

public sealed partial class CombatSystem
{
    private readonly List<Warning> _warnings = new();
    public IReadOnlyList<Warning> Warnings => _warnings;
    public event System.Action<long, long>? Summoned;
    public event System.Action? Windup;
    public event System.Action<Warning>? Executed;

    private readonly List<long> _allies = new();
    private float _slow, _immunity;
    internal float SlowRemaining => _slow;
    internal float SlowImmunity => _immunity;

    internal void Slow(float factor,float duration)
    {
        if (_immunity>0 || player.Dead) return;
        player.SpeedFactor=factor;
        _slow=duration;
        _immunity=duration+3;
    }

    private void Reinforce(Enemy owner,Vector2 target,string name)
    {
        if (enemies.Count>=150) return;
        for (int i=0;i<4;i++)
        {
            var p=owner.Position+Vector2.FromAngle(i*Mathf.Pi/2)*92;
            if (p.DistanceTo(target)<65 || !Visible(owner.Position,p)) continue;
            var minion=new EnemyDefinition(name,125,20,4,Experience:1,Rank:EnemyRank.Runner,Faction:owner.Type.Faction);
            if (owner.Type.Tactic==Tactic.Call && owner.Type.Faction is {} zone)
            {
                // Summons can never summon or revive another generation.
                minion=zone.Id switch {
                    "crypt"=>minion with { Tactic=Tactic.Ward },
                    "woods"=>minion with { Tactic=Tactic.Flank },
                    "depths"=>minion with { Role=Role.Heavy,AttackRange=80,Tactic=Tactic.Ring },
                    "ice"=>minion with { Role=Role.Archer,AttackRange=265,Preferred=155,AttackRate=.36f,Tactic=Tactic.Chill },
                    "crown"=>minion with { Tactic=Tactic.Guard },
                    _=>minion with { Tactic=Tactic.Charge,AttackRange=150,AttackRate=.45f }
                };
            }
            if (!enemies.TrySpawn(minion,p,target)) continue;
            Summoned?.Invoke(owner.Id,enemies.Active[^1].Id);
            break;
        }
    }

    private void Assist(Enemy enemy,Vector2 target)
    {
        if (enemy.Type.Tactic==Tactic.Call)
        {
            if (enemy.Turn<2) Reinforce(enemy,target,"Oathbound");
            return;
        }
        enemies.QueryRadius(enemy.Position,185,_allies);
        int count=0;
        foreach (long id in _allies)
        {
            if (id==enemy.Id || !enemies.TryGet(id,out var ally) || ally.Body.Dead ||
                ally.Type.Boss!=null || !Visible(enemy.Position,ally.Position)) continue;
            if (enemy.Type.Tactic==Tactic.Rally)
                enemies.Rally(id);
            else if (enemy.Type.Tactic==Tactic.Guard)
                ally.Body.Barrier=Mathf.Max(ally.Body.Barrier,Mathf.Min(16,ally.Body.Maximum/4));
            else if (ally.Body.Health<ally.Body.Maximum) ally.Body.Heal(Mathf.Min(24,ally.Body.Maximum/5));
            else continue;
            if (++count==3) break;
        }
    }

    // Reduce composite moves to the same immutable impact circles used by ThreatView.
    internal static void Spread(List<Warning> list,Enemy unit,Vector2 target,Pattern shape,float start)
    {
        var axis=unit.Position.DirectionTo(target);
        for (int i=0;i<4;i++)
        {
            float t=i-1.5f;
            var point=shape switch {
                Pattern.Wall=>target+axis.Orthogonal()*t*81,
                Pattern.Ranks=>target+axis*t*92,
                Pattern.Orbit=>target+Vector2.FromAngle(unit.Turn+i*Mathf.Pi/2)*118,
                Pattern.Cross=>target+Vector2.FromAngle(i*Mathf.Pi/2)*96,
                _=>unit.Position+Vector2.FromAngle(unit.Turn+i*Mathf.Pi/2)*110
            };
            float delay=start+(shape==Pattern.Wall ? 0 : i*.19f);
            list.Add(new(unit.Id,Pattern.Mortar,unit.Position,point,39,delay,delay));
        }
    }

    private void Prepare(Enemy enemy, Vector2 playerPosition)
    {
        var move = enemy.Type.Role == Role.Archer ? Pattern.Bolt :
            enemy.Type.Role == Role.Mage ? Pattern.Mortar : Pattern.Slam;
        if (enemy.Type.Boss is { } plan)
        {
            var phase = plan.Phases[enemy.Phase];
            move = phase.Moves[enemy.Turn % phase.Moves.Length];
            if (move == Pattern.Slam && enemy.Position.DistanceTo(playerPosition) > 115)
                move = Pattern.Mortar;
            for (int i = 0; i < phase.Guards && enemy.Turn == 0; i++)
            {
                var point = enemy.Position + Vector2.FromAngle(i * Mathf.Pi) * 75;
                if (point.DistanceTo(playerPosition) > 65 && enemies.TrySpawn(
                    new("Retainer", 130, 26, enemy.Type.Damage / 3, Rank: EnemyRank.Runner,Faction:enemy.Type.Faction), point, playerPosition))
                    Summoned?.Invoke(enemy.Id, enemies.Active[^1].Id);
            }
        }
        move=enemy.Type.Tactic switch {
            Tactic.Fan=>Pattern.Fan, Tactic.Charge=>Pattern.Rush, Tactic.Wall=>Pattern.Wall,
            Tactic.Ranks=>Pattern.Ranks, Tactic.Orbit=>Pattern.Orbit, Tactic.Cross=>Pattern.Cross,
            Tactic.Ring=>Pattern.Ring, _=>move };
        if (enemy.Type.Faction is {} faction)
        {
            if (enemy.Type.Tactic==Tactic.Heal)
                move=faction.Id switch {
                    "crypt"=>Pattern.Bolt, "woods"=>Pattern.Mortar, "depths"=>Pattern.Fan,
                    "ice"=>Pattern.Wall, "crown"=>Pattern.Ranks, _=>Pattern.Orbit };
            if (enemy.Type.Tactic==Tactic.Guard && enemy.Type.Role==Role.Heavy)
                move=faction.Id switch {
                    "woods"=>Pattern.Fan, "depths"=>Pattern.Ring, "ice"=>Pattern.Wall,
                    "abyss"=>Pattern.Cross, _=>Pattern.Slam };
        }
        int firstWarning=_warnings.Count;
        bool composite=move is Pattern.Wall or Pattern.Ranks or Pattern.Orbit or Pattern.Cross or Pattern.Ring;
        if (composite)
        {
            if (_warnings.Count<20 || enemy.Type.Boss!=null) Spread(_warnings,enemy,playerPosition,move,1.25f);
            move=Pattern.Mortar;
        }
        float duration = move is Pattern.Fan or Pattern.Bolt ? .6f : .9f;
        float radius = move == Pattern.Slam ? (enemy.Type.Boss == null ? 92 : 130) :
            move == Pattern.Mortar ? 74 : 13;
        if (move==Pattern.Rush) radius=52;
        if (enemy.Type.Tactic==Tactic.Guard && move==Pattern.Slam) radius=enemy.Type.AttackRange+5;
        if (enemy.Type.Role==Role.Archer && (enemy.Type.Faction==Province.Woods || enemy.Type.Rank==EnemyRank.Elite))
            move=Pattern.Fan;
        if (enemy.Type.Faction==Province.Depths)
        {
            duration+=.25f;
            if (move is Pattern.Slam or Pattern.Mortar) radius+=24;
        }
        if (move==Pattern.Slam && enemy.Type.AttackRange==120) radius=145;
        if (enemy.Type.Rank==EnemyRank.Guardian && enemies.Challenge?.Trial is {} trial && enemy.Turn%2==0)
            trial.Telegraph(_warnings,enemy,playerPosition);
        else if (!composite && _warnings.Count<20 && move==Pattern.Mortar && enemy.Type.Faction is { } zone && zone!=Province.Crypt)
        {
            var offset=zone==Province.Woods ? Vector2.Right : Vector2.Down;
            int count=enemy.Type.Boss==null ? 1 : 2;
            for (int i=0;i<count;i++)
            {
                float delay=duration+.35f*(i+1);
                _warnings.Add(new(enemy.Id,move,enemy.Position,playerPosition+offset*(i==0 ? 125 : -125),
                    radius,delay,delay));
            }
        }
        // Compress only this cast's pattern, keeping its stagger and windup in sync.
        for (int i=firstWarning;i<_warnings.Count;i++)
        {
            var warning=_warnings[i];
            float delay=enemies.WindupTime(warning.Duration);
            _warnings[i]=warning with { Duration=delay, Left=delay };
        }
        duration=enemies.WindupTime(duration);
        enemies.CommitAttack(enemy.Id, duration);
        _warnings.Add(new(enemy.Id, move, enemy.Position, move == Pattern.Slam ? enemy.Position : playerPosition,
            radius, duration, duration));
        Windup?.Invoke();
    }

    private void ResolveWarnings(Vector2 target, float delta)
    {
        for (int i = _warnings.Count - 1; i >= 0; i--)
        {
            var w = _warnings[i];
            if (!enemies.TryGet(w.Owner, out var enemy) || enemy.Body.Dead)
            {
                _warnings.RemoveAt(i);
                continue;
            }
            if (w.Left > delta)
            {
                _warnings[i] = w with { Left = w.Left - delta };
                continue;
            }
            _warnings.RemoveAt(i);
            Executed?.Invoke(w);
            if (w.Move==Pattern.Rush) enemies.Lunge(w.Owner,w.Target);
            if (enemy.Type.Tactic==Tactic.Ward) enemy.Body.Recharge(6);
            var damage = enemy.Body.Attack(w.Move == Pattern.Slam ? DamageType.Physical : enemy.Type.Faction?.Element ?? DamageType.Fire);
            if (w.Move is Pattern.Bolt or Pattern.Fan)
            {
                int spread = w.Move == Pattern.Fan ? 2 : 0;
                var volley = spread > 0 ? new HashSet<long>() : null;
                for (int j = -spread; j <= spread; j++)
                    Launch(w.Origin, w.Origin.DirectionTo(w.Target).Rotated(j * .33f),
                        new(damage.Type, 540, 260*enemies.AttackTempo, 2.1f, 0), damage, hostile: true, volley: volley);
            }
            else if (target.DistanceTo(w.Target) <= w.Radius && Visible(w.Target, target))
                Hurt(damage, target);
        }
    }

    internal sealed class Remnant(Enemy enemy)
    {
        internal readonly Vector2 Center=enemy.Position;
        internal readonly bool Burst=enemy.OnDeath==DeathEffect.Volatile;
        internal readonly float Power=enemy.Body.Stats.Damage.Value;
        internal float Radius => Burst ? 78 : 64;
        internal float Delay => Burst ? 1.2f : .9f;
        internal float Age;
    }

    private readonly List<Remnant> _remnants=new();
    internal IReadOnlyList<Remnant> Remnants => _remnants;
    private float _decayCooldown;

    private void StepRemnants(Vector2 target,float delta)
    {
        _decayCooldown-=delta;
        int decay=0, burst=0;
        for (int i=_remnants.Count-1;i>=0;i--)
        {
            var field=_remnants[i];
            bool pending=field.Age<field.Delay;
            field.Age+=delta;
            if (field.Age<field.Delay) continue;
            if (field.Age>=field.Delay+(field.Burst ? .18f : 3f))
            {
                _remnants.RemoveAt(i);
                if (!field.Burst) continue;
            }
            if (target.DistanceSquaredTo(field.Center)>field.Radius*field.Radius || !Visible(field.Center,target)) continue;
            if (field.Burst)
            {
                if (pending) burst=Mathf.Max(burst,Mathf.CeilToInt(field.Power*1.25f));
            }
            else decay=Mathf.Max(decay,Mathf.CeilToInt(field.Power*.45f));
        }
        // Overlapping pools share a tick so a pack kill cannot multiply the damage.
        if (decay>0 && _decayCooldown<=0)
        {
            Hazard(DamageType.Shadow,decay,target);
            _decayCooldown=.5f;
        }
        if (burst>0 && !player.Dead) Hazard(DamageType.Fire,burst,target);
    }

    internal float PoisonRemaining { get; private set; }
    internal int PoisonDamage { get; private set; }
    private float _nextPoison;

    private void StepPoison(Vector2 point,float delta)
    {
        if (PoisonRemaining<=0) return;
        _nextPoison-=Mathf.Min(delta,PoisonRemaining);
        PoisonRemaining=Mathf.Max(0,PoisonRemaining-delta);
        while (_nextPoison<=.00001f && !player.Dead)
        {
            _nextPoison+=.5f;
            Hurt(new(-1,DamageType.Poison,PoisonDamage,0,1,Periodic:true),point);
        }
        if (PoisonRemaining==0) PoisonDamage=0;
    }

    internal void Hazard(DamageType type,int amount,Vector2 target) =>
        Hurt(new(-1,type,amount,0,1),target);

    internal event System.Action<Vector2,int,int>? WardHit;

    private void Hurt(Damage damage, Vector2 point)
    {
        if (!damage.Periodic && Specialist != null && Specialist.Defend(ref damage)) return;
        int shield=player.Shield, barrier=player.Barrier;
        int wards=shield+barrier;
        if (player.Receive(damage, System.Random.Shared.NextSingle()) is Hit hit)
        {
            int absorbed=wards-player.Shield-player.Barrier;
            if (absorbed>0) WardHit?.Invoke(point,shield-player.Shield,barrier-player.Barrier);
            Specialist?.Absorbed(absorbed);
            Meter?.Hurt(hit.Amount,absorbed);
            player.Records?.Add("Taken",hit.Amount-absorbed);
            player.Records?.Add("Absorbed",absorbed);
            if (hit.Amount>0 && enemies.TryGet(damage.Source,out var source))
            {
                // Only a penetrating hit applies venom. Refresh without delaying the next tick.
                if (source.Venomous && hit.Amount>absorbed && !player.Dead)
                {
                    if (PoisonRemaining<=0) _nextPoison=.5f;
                    PoisonRemaining=3;
                    PoisonDamage=Mathf.Max(PoisonDamage,Mathf.CeilToInt(source.Body.Stats.Damage.Value*.1f));
                }
                switch (source.Type.Tactic)
                {
                    case Tactic.Drain: source.Body.Heal(hit.Amount/2+1); break;
                    case Tactic.Root: Slow(.25f,.5f); break;
                    case Tactic.Chill: Slow(.65f,1.5f); break;
                }
            }
            HitResolved?.Invoke(hit, point);
        }
    }
}
