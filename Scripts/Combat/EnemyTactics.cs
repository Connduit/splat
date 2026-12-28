using Godot;
using System.Collections.Generic;

public enum Role { Melee, Heavy, Archer, Mage }
public enum Pattern { Slam, Mortar, Bolt, Fan }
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
        float duration = move is Pattern.Fan or Pattern.Bolt ? .6f : .9f;
        float radius = move == Pattern.Slam ? (enemy.Type.Boss == null ? 92 : 130) :
            move == Pattern.Mortar ? 74 : 13;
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
        else if (move==Pattern.Mortar && enemy.Type.Faction is { } zone && zone!=Province.Crypt)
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
            var damage = enemy.Body.Attack(w.Move == Pattern.Slam ? DamageType.Physical : enemy.Type.Faction?.Element ?? DamageType.Fire);
            if (w.Move is Pattern.Bolt or Pattern.Fan)
            {
                int spread = w.Move == Pattern.Fan ? 2 : 0;
                var volley = spread > 0 ? new HashSet<long>() : null;
                for (int j = -spread; j <= spread; j++)
                    Launch(w.Origin, w.Origin.DirectionTo(w.Target).Rotated(j * .33f),
                        new(damage.Type, 540, 260, 2.1f, 0), damage, hostile: true, volley: volley);
            }
            else if (target.DistanceTo(w.Target) <= w.Radius && Visible(w.Target, target))
                Hurt(damage, target);
        }
    }

    internal void Hazard(DamageType type,int amount,Vector2 target) =>
        Hurt(new(-1,type,amount,0,1),target);

    private void Hurt(Damage damage, Vector2 point)
    {
        if (Specialist != null && Specialist.Defend(ref damage)) return;
        if (player.Receive(damage, System.Random.Shared.NextSingle()) is Hit hit)
            HitResolved?.Invoke(hit, point);
    }
}
