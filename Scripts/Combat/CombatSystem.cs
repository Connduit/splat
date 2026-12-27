using Godot;
using System;
using System.Collections.Generic;

public readonly record struct AttackCommand(Vector2 Origin, Vector2 Aim, bool Attack);
public readonly record struct Projectile(Vector2 Position, Vector2 Direction, Weapon Weapon,
    Damage Payload, float TimeLeft, float RangeLeft, HashSet<long>? Pierced);

public sealed class CombatSystem(EnemySimulation enemies, CryptBounds bounds, Combatant player)
{
    private readonly List<long> _near = new();
    private readonly List<long> _dead = new();
    private readonly List<(float Distance, long Id)> _contacts = new();
    private readonly List<Projectile> _shots = new();
    private float _cooldown;
    public IReadOnlyList<Projectile> Shots => _shots;
    public long Dealt { get; private set; }
    public event Action<Hit, Vector2>? HitResolved;
    public event Action<Vector2, Vector2, Weapon>? Swing;
    public event Action<Vector2, Weapon>? Impact;

    public void Clear()
    {
        _shots.Clear();
        Dealt = 0;
        _cooldown = 0;
    }

    public void Step(AttackCommand command, Weapon weapon, float delta, bool enemyAttacks = true)
    {
        _cooldown = Mathf.Max(0, _cooldown - delta);
        float rate = weapon.Rate * player.Stats.AttackSpeed.Value;
        if (!player.Dead && command.Attack && !command.Aim.IsZeroApprox() && rate > 0 && _cooldown <= .00001f)
        {
            _cooldown = 1 / rate;
            var payload = player.Attack(weapon.Type, Random.Shared.Next(weapon.MinDamage, weapon.MaxDamage + 1));
            var aim = command.Aim.Normalized();
            if (weapon.Behavior == AttackBehavior.Arc)
            {
                Swing?.Invoke(command.Origin, aim, weapon);
                Area(command.Origin, weapon.Range, aim, weapon.HalfArc, payload);
            }
            else
                _shots.Add(new(command.Origin, aim, weapon, payload, weapon.Lifetime, weapon.Range,
                    weapon.MaxHits > 1 && weapon.Blast <= 0 ? new HashSet<long>() : null));
        }

        for (int i = _shots.Count - 1; i >= 0; i--) Advance(i, delta);
        enemies.RemoveDead(_dead);
        _dead.Clear();
        if (!enemyAttacks || player.Dead) return;

        enemies.QueryRadius(command.Origin, enemies.MaxAttackRange, _near);
        foreach (long id in _near)
        {
            if (!enemies.TryGet(id, out var enemy) ||
                enemy.Position.DistanceTo(command.Origin) > enemy.Type.AttackRange ||
                bounds.Trace(enemy.Position, command.Origin) < 1 || !enemies.ReadyToAttack(id)) continue;
            if (player.Receive(enemy.Body.Attack(DamageType.Physical), Random.Shared.NextSingle()) is Hit hit)
                HitResolved?.Invoke(hit, command.Origin);
            if (player.Dead) break;
        }
    }

    private void Area(Vector2 origin, float radius, Vector2 aim, float halfArc, Damage payload)
    {
        enemies.QueryRadius(origin, radius, _near);
        foreach (long id in _near)
        {
            if (!enemies.TryGet(id, out var enemy)) continue;
            var offset = enemy.Position - origin;
            if (Mathf.Abs(aim.AngleTo(offset)) > halfArc || bounds.Trace(origin, enemy.Position) < 1) continue;
            Strike(enemy, payload, offset.Normalized());
        }
    }

    private void Strike(Enemy enemy, Damage payload, Vector2 direction)
    {
        if (enemy.Body.Receive(payload, Random.Shared.NextSingle()) is not Hit hit) return;
        Dealt += hit.Amount;
        if (hit.Killed) _dead.Add(enemy.Id);
        else if (hit.Amount > 0) enemies.KnockBack(enemy.Id, direction * 190);
        HitResolved?.Invoke(hit, enemy.Position);
    }

    private void Advance(int index, float delta)
    {
        var shot = _shots[index];
        var weapon = shot.Weapon;
        float travel = Mathf.Min(shot.RangeLeft, weapon.Speed * Mathf.Min(delta, shot.TimeLeft));
        var start = shot.Position;
        var end = start + shot.Direction * travel;
        float wall = bounds.Trace(start, end);
        float limit = wall * travel;
        _contacts.Clear();
        const float radius = 13;
        enemies.QueryRadius((start + end) / 2, travel / 2 + radius, _near);
        foreach (long id in _near)
        {
            if (!enemies.TryGet(id, out var enemy) || enemy.Body.Dead || shot.Pierced?.Contains(id) == true) continue;
            // First intersection of the swept segment with the enemy's hit circle.
            var offset = enemy.Position - start;
            float along = offset.Dot(shot.Direction);
            float square = radius * radius - (offset.LengthSquared() - along * along);
            if (square < 0) continue;
            float reach = Mathf.Sqrt(square);
            float entry = Mathf.Max(0, along - reach);
            if (along + reach < 0 || entry > limit || bounds.Trace(start, enemy.Position) < 1) continue;
            _contacts.Add((entry, id));
        }

        // Resolve in travel order even when a single tick crosses several targets.
        _contacts.Sort();
        foreach (var (distance, id) in _contacts)
        {
            if (!enemies.TryGet(id, out var victim)) continue;
            var contact = start + shot.Direction * distance;
            Impact?.Invoke(contact, weapon);
            if (weapon.Blast > 0) Area(contact, weapon.Blast, shot.Direction, Mathf.Pi, shot.Payload);
            else Strike(victim, shot.Payload, shot.Direction);
            shot.Pierced?.Add(id);
            if (shot.Pierced != null && shot.Pierced.Count < weapon.MaxHits) continue;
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
        Impact?.Invoke(start + shot.Direction * limit, weapon);
    }
}
