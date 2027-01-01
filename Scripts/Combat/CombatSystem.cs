using Godot;
using System;
using System.Collections.Generic;

public readonly record struct AttackCommand(Vector2 Origin, Vector2 Aim, bool Attack);
public readonly record struct ShotSpec(DamageType Type, float Range, float Speed, float Lifetime,
    float Blast, int MaxHits = 1, StatusPayload? Status = null, bool Ground = false);
public readonly record struct Projectile(Vector2 Position, Vector2 Direction, ShotSpec Spec,
    Damage Payload, float TimeLeft, float RangeLeft, HashSet<long>? Pierced, bool Hostile);

public sealed partial class CombatSystem(EnemySimulation enemies, CryptBounds bounds, Combatant player)
{
    internal CombatMeter? Meter;
    private readonly List<long> _near = new();
    private readonly List<long> _dead = new();
    private readonly List<(float Distance, long Id)> _contacts = new();
    private readonly List<Projectile> _shots = new();
    internal SkillSystem? Specialist { get; set; }
    private float _cooldown;
    public float Remaining => _cooldown;
    public float Period { get; private set; }
    public IReadOnlyList<Projectile> Shots => _shots;
    public long Dealt { get; private set; }
    public event Action? Attacked;
    public event Action<Hit, Vector2>? HitResolved;
    public event Action<Vector2, Vector2, Weapon>? Swing;
    public event Action<Vector2, ShotSpec>? Impact;
    public event Action<long, StatusPayload>? Afflicted;

    public void Launch(Vector2 origin, Vector2 direction, ShotSpec spec, Damage payload, bool hostile = false, HashSet<long>? volley = null)
    {
        _shots.Add(new(origin, direction.Normalized(), spec, payload, spec.Lifetime, spec.Range,
            volley ?? (spec.MaxHits > 1 ? new HashSet<long>() : null), hostile));
    }

    internal bool Walkable(Vector2 point) => bounds.Contains(point);
    public bool Visible(Vector2 from, Vector2 to) => bounds.Trace(from, to) >= 1;

    public void Clear(bool resetDamage = true)
    {
        _shots.Clear();
        _warnings.Clear();
        _remnants.Clear();
        _decayCooldown=0;
        PoisonRemaining=_nextPoison=0;
        PoisonDamage=0;
        player.SpeedFactor=1;
        _slow=_immunity=0;
        if (resetDamage) Dealt = 0;
        _cooldown = 0;
    }

    public void Step(AttackCommand command, Weapon weapon, float delta, bool enemyAttacks = true)
    {
        _immunity-=delta;
        if (_slow>0 && (_slow-=delta)<=0) player.SpeedFactor=1;
        _cooldown = Mathf.Max(0, _cooldown - delta);
        float rate = weapon.Rate * player.Stats.AttackSpeed.Value * (1 + (Specialist?.SpeedBonus ?? 0));
        if (!player.Dead && command.Attack && !command.Aim.IsZeroApprox() && rate > 0 && _cooldown <= .00001f)
        {
            _cooldown = Period = 1 / rate;
            Attacked?.Invoke();
            var payload = player.Attack(weapon.Type, Random.Shared.Next(weapon.MinDamage, weapon.MaxDamage + 1));
            var stat=weapon.Behavior==AttackBehavior.Arc ? GearStat.MeleeDamage : GearStat.ProjectileDamage;
            payload=payload with { Amount=payload.Amount with { Added=payload.Amount.Added+player.Gear.Percent(stat) } };
            if (Specialist != null) payload = Specialist.Attack(command.Origin, payload);
            // Only the free attack is discounted. Other weapon-based effects retain full power.
            payload=payload with { Amount=payload.Amount with { Factor=payload.Amount.Factor*Weapon.BasicFactor } };
            var aim = command.Aim.Normalized();
            if (weapon.Behavior == AttackBehavior.Arc)
            {
                if (Specialist != null) payload = payload with { Amount = payload.Amount with
                    { Added=payload.Amount.Added+Specialist.MeleeBonus } };
                Swing?.Invoke(command.Origin, aim, weapon);
                Area(command.Origin, weapon.Range*(Specialist?.WeaponReach ?? 1), aim, weapon.HalfArc, payload);
            }
            else
                Launch(command.Origin, aim, new(payload.Type, weapon.Range*(Specialist?.WeaponReach ?? 1), weapon.Speed*(Specialist?.Flight ?? 1),
                    weapon.Lifetime*(Specialist?.WeaponReach ?? 1), weapon.Blast, weapon.MaxHits + (Specialist?.Pierce ?? 0) + (weapon.Blast==0 ? Math.Min(2,player.Gear[GearStat.Pierce]) : 0)), payload);
        }

        for (int i = _shots.Count - 1; i >= 0; i--)
            if (!_shots[i].Hostile || enemyAttacks) Advance(i, delta, command.Origin);
        enemies.RemoveDead(_dead);
        _dead.Clear();
        if (!enemyAttacks || player.Dead) return;

        StepPoison(command.Origin,delta);
        if (player.Dead) return;
        StepRemnants(command.Origin,delta);
        if (player.Dead) return;
        ResolveWarnings(command.Origin, delta);
        enemies.QueryRadius(command.Origin, enemies.MaxAttackRange, _near);
        foreach (long id in _near)
        {
            if (!enemies.TryGet(id, out var enemy) || enemies.Raiding(enemy) ||
                enemy.Position.DistanceTo(command.Origin) > enemy.Type.AttackRange ||
                bounds.Trace(enemy.Position, command.Origin) < 1 || !enemies.ReadyToAttack(id)) continue;
            if (enemy.Type.Tactic is Tactic.Heal or Tactic.Guard or Tactic.Call or Tactic.Rally)
                Assist(enemy,command.Origin);
            if (enemy.Type.Boss != null || enemy.Type.Role != Role.Melee || enemy.Type.Tactic==Tactic.Charge)
                Prepare(enemy, command.Origin);
            else Hurt(enemy.Body.Attack(DamageType.Physical), command.Origin);
            if (player.Dead) break;
        }
    }

    internal bool Area(Vector2 origin, float radius, Vector2 aim, float halfArc, Damage payload, StatusPayload? status = null)
    {
        bool connected = false;
        if (halfArc >= Mathf.Pi) enemies.QueryBodies(origin, radius, _near);
        else enemies.QueryRadius(origin, radius, _near);
        foreach (long id in _near)
        {
            if (!enemies.TryGet(id, out var enemy)) continue;
            var offset = enemy.Position - origin;
            if (Mathf.Abs(aim.AngleTo(offset)) > halfArc || bounds.Trace(origin, enemy.Position) < 1) continue;
            connected = true;
            Strike(enemy, payload, offset.Normalized(), status);
        }
        return connected;
    }

    internal void Strike(Enemy enemy, Damage payload, Vector2 direction, StatusPayload? status = null)
    {
        if (Specialist != null) payload = Specialist.Against(enemy, payload);
        if (enemy.Type.Boss!=null && enemy.Windup<=0 && enemy.Cooldown>.35f)
            payload=payload with { Amount=payload.Amount with { Added=payload.Amount.Added+.15f } };
        if (enemy.Body.Receive(payload, Random.Shared.NextSingle()) is not Hit hit) return;
        if (hit.Amount > 0 && payload.Contact != null) Specialist?.WeaponHit(payload.Contact,hit.Critical,enemy.Id);
        Specialist?.ContactEffects(enemy,payload,hit);
        Meter?.Strike(payload,hit);
        Dealt += hit.Amount;
        if (hit.Killed)
        {
            if (enemy.Type.Tactic==Tactic.Revive) Reinforce(enemy,enemy.Position,"Restless shade");
            if (enemy.OnDeath!=DeathEffect.None && _remnants.Count<24)
                _remnants.Add(new Remnant(enemy));
            _dead.Add(enemy.Id);
        }
        else if (hit.Amount > 0) enemies.KnockBack(enemy.Id, direction * 190);
        HitResolved?.Invoke(hit, enemy.Position);
        if (!hit.Killed && payload.Decay) Specialist?.ApplyDecay(enemy.Id);
        if (!hit.Killed && payload.Contact?.Mark is {} mark) Afflicted?.Invoke(enemy.Id,mark);
        if (!hit.Killed && status.HasValue) Afflicted?.Invoke(enemy.Id, status.Value);
    }

    private void Advance(int index, float delta, Vector2 target)
    {
        var shot = _shots[index];
        var spec = shot.Spec;
        float travel = Mathf.Min(shot.RangeLeft, spec.Speed * Mathf.Min(delta, shot.TimeLeft));
        var start = shot.Position;
        var end = start + shot.Direction * travel;
        float wall = bounds.Trace(start, end);
        float limit = wall * travel;
        if (shot.Hostile)
        {
            var closest = Geometry2D.GetClosestPointToSegment(target, start, start + shot.Direction * limit);
            if (target.DistanceTo(closest) <= 13 && Visible(start, target))
            {
                // A point-blank fan can overlap, but deals damage only once.
                if (shot.Pierced?.Add(player.Id) != false) Hurt(shot.Payload, target);
            }
            else if (wall == 1 && shot.TimeLeft > delta && shot.RangeLeft > travel)
            {
                _shots[index] = shot with { Position = end, TimeLeft = shot.TimeLeft - delta,
                    RangeLeft = shot.RangeLeft - travel };
                return;
            }
            _shots.RemoveAt(index);
            return;
        }
        _contacts.Clear();
        enemies.QueryBodies((start + end) / 2, travel / 2, _near);
        foreach (long id in _near)
        {
            if (!enemies.TryGet(id, out var enemy) || enemy.Body.Dead || shot.Pierced?.Contains(id) == true) continue;
            // Resolve only the earliest contact across the whole silhouette.
            float entry = float.PositiveInfinity;
            for (int j = 0; j < Enemy.HitCircles; j++)
            {
                var (center, radius) = enemy.HitCircle(j);
                var offset = center - start;
                float along = offset.Dot(shot.Direction);
                float across = offset.Cross(shot.Direction);
                float square = radius * radius - across * across;
                if (square < 0) continue;
                float reach = Mathf.Sqrt(square);
                if (along + reach >= 0) entry = Mathf.Min(entry, Mathf.Max(0, along - reach));
            }
            if (entry > limit || bounds.Trace(start, enemy.Position) < 1) continue;
            _contacts.Add((entry, id));
        }

        // Resolve in travel order even when a single tick crosses several targets.
        _contacts.Sort();
        foreach (var (distance, id) in _contacts)
        {
            if (!enemies.TryGet(id, out var victim)) continue;
            var contact = start + shot.Direction * distance;
            Impact?.Invoke(contact, spec);
            if (spec.Ground) Specialist?.BurningGround(contact,spec);
            if (spec.Blast > 0) Area(contact, spec.Blast, shot.Direction, Mathf.Pi, shot.Payload, spec.Status);
            else Strike(victim, shot.Payload, shot.Direction, spec.Status);
            shot.Pierced?.Add(id);
            if (shot.Pierced != null && shot.Pierced.Count < spec.MaxHits) continue;
            _shots.RemoveAt(index);
            return;
        }

        if (wall == 1 && shot.TimeLeft > delta && shot.RangeLeft > travel)
        {
            _shots[index] = shot with { Position = end, TimeLeft = shot.TimeLeft - delta,
                RangeLeft = shot.RangeLeft - travel };
            return;
        }

        _shots.RemoveAt(index);
        Impact?.Invoke(start + shot.Direction * limit, spec);
        if (spec.Ground) Specialist?.BurningGround(start + shot.Direction * limit,spec);
    }
}
