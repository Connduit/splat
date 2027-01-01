using System;
using Godot;
using System.Collections.Generic;
using System.Diagnostics;

public enum EnemyRank { Common, Runner, Elite, Guardian }
public sealed record EnemyDefinition(string Name, float Speed, int MaxHealth,
    int Damage = 5, float AttackRange = 38, float AttackRate = 1, int Experience = 5, EnemyRank Rank = EnemyRank.Common,
    Role Role = Role.Melee, float Preferred = 0, BossPlan? Boss = null, Province? Faction=null, Tactic Tactic=Tactic.None)
{
    public CharacterStats Stats => new(MaxHealth, Speed, Damage, AttackRate);
}
internal enum DeathEffect { None, Decay, Volatile }
public enum EnemyState { Pursuing, Holding }

public struct Enemy
{
    // Positions are at the feet. Cover the torso and head at the rendered scale.
    internal const int HitCircles = 4;
    internal readonly (Vector2 Center, float Radius) HitCircle(int index)
    {
        if (index == 0) return (Position, 13);
        float scale = HollowView.SizeOf(HollowView.Row(this));
        return (Position + Vector2.Up * (7 * index * scale), 10 * scale + 3);
    }

    internal DeathEffect OnDeath;
    internal bool Frenzy, Swift, Venomous;
    internal readonly bool Enraged => (Frenzy || Type.Tactic==Tactic.Rage) && Body.Health*2<Body.Maximum;
    internal string? Traits;
    public long Id;
    public EnemyDefinition Type;
    public Vector2 Position;
    public Combatant Body;
    internal float Cooldown, Windup, Flash, RallyTime;
    public int Phase, Turn;
    internal Vector2 Impulse;
    public EnemyState State;
    internal Vector2 Heading;
}

public sealed class EnemySimulation(int capacity, CryptBounds bounds)
{
    private readonly Enemy[] _enemies = new Enemy[capacity];
    private readonly Vector2[] _push = new Vector2[capacity];
    private readonly float[] _pressure = new float[capacity];
    private readonly Dictionary<long, int> _indices = new(capacity);
    private readonly EnemyGrid _grid = new(capacity);
    private readonly List<int> _near = new();
    private long _lastId;
    private int _phase;
    private bool _farPass;

    public bool Siege { get; set; }
    public bool Raiding(in Enemy enemy) => Siege && enemy.Type.Role==Role.Melee &&
        enemy.Type.Boss==null && enemy.Id%3!=0;
    internal bool SpawnsClosed { get; set; }
    public float MaxAttackRange { get; private set; }
    public int Capacity => _enemies.Length;
    public int Count { get; private set; }
    public float Spacing { get; set; } = 24;
    public float SeparationStrength { get; set; } = 18;
    public double AiMilliseconds { get; private set; }
    public System.ReadOnlySpan<Enemy> Active => _enemies.AsSpan(0, Count);

    public bool TryGet(long id, out Enemy enemy)
    {
        bool found = _indices.TryGetValue(id, out int index);
        enemy = found ? _enemies[index] : default;
        return found;
    }

    public void QueryRadius(Vector2 center, float radius, List<long> results)
    {
        results.Clear();
        _grid.Query(center, radius, _near);
        foreach (int i in _near)
            if (_enemies[i].Position.DistanceSquaredTo(center) <= radius * radius)
                results.Add(_enemies[i].Id);
    }

    internal void QueryBodies(Vector2 center, float radius, List<long> results)
    {
        results.Clear();
        // The highest circle reaches 31 scaled pixels plus 3 pixels of shot tolerance.
        _grid.Query(center, radius + 31 * HollowView.SizeOf(10) + 3, _near);
        foreach (int i in _near)
        {
            ref readonly var enemy = ref _enemies[i];
            for (int j = 0; j < Enemy.HitCircles; j++)
            {
                var (point, size) = enemy.HitCircle(j);
                if (point.DistanceSquaredTo(center) > (radius + size) * (radius + size)) continue;
                results.Add(enemy.Id);
                break;
            }
        }
    }

    private Random? _traitRoll;
    private int _difficulty;

    // Level includes province, contract bonuses and depth. Keep lower zones unchanged.
    internal float AttackTempo => 1 + Math.Clamp(_difficulty-1,0,50)*.01f;
    internal float WindupTime(float seconds) => Mathf.Max(.4f,seconds/AttackTempo);

    internal void StartTraits(int seed,int level)
    {
        _traitRoll=new Random(seed ^ 0x631fa);
        _difficulty=level;
    }

    private void RollTraits(ref Enemy enemy)
    {
        if (_traitRoll==null || _difficulty<6 && Challenge==null) return;
        bool rare=enemy.Type.Rank is EnemyRank.Elite or EnemyRank.Guardian;
        if (!rare && _traitRoll.Next(100)>=Math.Min(12,1+_difficulty/5)) return;
        int rolls=rare ? 1+(_difficulty>=22 ? 1 : 0)+(_difficulty>=45 ? 1 : 0) : 1;
        // Draw without replacement. Innate tactics already supply their own effect.
        Span<int> pool=stackalloc int[6];
        int count=0;
        if (enemy.Type.Tactic!=Tactic.Ward) pool[count++]=0;
        if (enemy.Type.Tactic!=Tactic.Rage) pool[count++]=1;
        pool[count++]=2;
        pool[count++]=3;
        if (_difficulty>=(rare ? 13 : 33)) pool[count++]=4;
        if (_difficulty>=(rare ? 13 : 22)) pool[count++]=5;
        for (int n=0;n<rolls;n++)
        {
            int index=_traitRoll.Next(count);
            int trait=pool[index];
            pool[index]=pool[--count];
            switch (trait)
            {
                case 0:
                    enemy.Body.AddWard(Math.Max(1,enemy.Body.Maximum/4));
                    break;
                case 1:
                    enemy.Frenzy=true;
                    break;
                case 2:
                    enemy.Body.ResistantTo=(DamageType)_traitRoll.Next((int)DamageType.Arcane+1);
                    enemy.Traits=$"{enemy.Body.ResistantTo} −30%";
                    break;
                case 3:
                    enemy.Swift=true;
                    break;
                case 5:
                    enemy.Venomous=true;
                    break;
                case 4:
                    enemy.OnDeath=_difficulty>=22 && _traitRoll.Next(3)==0 ? DeathEffect.Volatile : DeathEffect.Decay;
                    break;
            }
        }
        if (enemy.Venomous) enemy.Traits=enemy.Traits==null ? "Venomous" : "Venomous · "+enemy.Traits;
        if (enemy.OnDeath!=DeathEffect.None)
            enemy.Traits=enemy.Traits==null ? enemy.OnDeath.ToString() : $"{enemy.OnDeath} · {enemy.Traits}";
        if (enemy.Swift) enemy.Traits=enemy.Traits==null ? "Swift" : "Swift · "+enemy.Traits;
    }

    internal Contract? Challenge { get; set; }
    public bool TrySpawn(EnemyDefinition type, Vector2 point, Vector2 player)
    {
        if (SpawnsClosed || Count == capacity || !bounds.Contains(point)) return false;
        _grid.Query(point, Spacing, _near);
        foreach (int i in _near)
            if (point.DistanceSquaredTo(_enemies[i].Position) < Spacing * Spacing) return false;

        MaxAttackRange = Mathf.Max(MaxAttackRange, type.AttackRange);
        var id = ++_lastId;
        _enemies[Count] = new Enemy { Id = id, Type = type, Body = new Combatant(id, Challenge?.Scale(type) ?? type.Stats),
            Position = point, Heading = point.DirectionTo(player) };
        if (type.Tactic==Tactic.Ward) _enemies[Count].Body.AddWard(type.MaxHealth/3);
        RollTraits(ref _enemies[Count]);
        _indices.Add(id, Count);
        _grid.Add(Count++, point);
        return true;
    }

    public void KnockBack(long id, Vector2 impulse)
    {
        if (!_indices.TryGetValue(id, out int i)) return;
        ref var e = ref _enemies[i];
        e.Flash = .09f;
        if (e.Type.Speed==0 && e.Type.Tactic==Tactic.Call) return;
        e.Impulse += impulse * (e.Type.Boss != null ? .12f : e.Type.Role == Role.Heavy ? .4f : 1);
    }

    public void CommitAttack(long id, float duration)
    {
        ref var e = ref _enemies[_indices[id]];
        e.Windup = duration;
        e.Turn++;
        if (e.Type.Boss==null) e.Cooldown=Mathf.Max(e.Cooldown,duration+.55f/AttackTempo);
        if (e.Type.Boss is { } boss) e.Cooldown = boss.Phases[e.Phase].Interval * (e.Enraged ? .8f : 1) / AttackTempo;
    }

    internal void Rally(long id)
    {
        if (_indices.TryGetValue(id,out int i)) _enemies[i].RallyTime=2;
    }

    internal void Lunge(long id, Vector2 point)
    {
        if (_indices.TryGetValue(id,out int i))
        {
            ref var e=ref _enemies[i];
            e.Impulse=e.Position.DirectionTo(point)*Mathf.Sqrt(3200*Mathf.Min(160,e.Position.DistanceTo(point)));
        }
    }

    public bool ReadyToAttack(long id)
    {
        if (!_indices.TryGetValue(id, out int i)) return false;
        ref var enemy = ref _enemies[i];
        float rate = enemy.Body.Stats.AttackSpeed.Value;
        if (enemy.Body.SpeedFactor == 0 && enemy.Type.Boss==null || enemy.Windup > 0 || enemy.Cooldown > .00001f || rate <= 0 || enemy.Body.Dead) return false;
        if (enemy.Enraged) rate*=1.6f;
        if (enemy.RallyTime>0) rate*=1.25f;
        enemy.Cooldown = 1 / (rate * AttackTempo);
        return true;
    }

    public void RemoveDead(List<long> ids)
    {
        if (ids.Count == 0) return;
        foreach (long id in ids)
            if (TryGet(id, out var enemy) && enemy.Body.Dead) Remove(id);
        Reindex();
    }

    public bool Despawn(long id)
    {
        if (!Remove(id)) return false;
        Reindex();
        return true;
    }

    private bool Remove(long id)
    {
        if (!_indices.Remove(id, out int index)) return false;
        if (index != --Count)
        {
            _enemies[index] = _enemies[Count];
            _indices[_enemies[index].Id] = index;
        }
        _enemies[Count] = default;
        return true;
    }

    public void Clear()
    {
        System.Array.Clear(_enemies, 0, Count);
        Count = 0;
        MaxAttackRange = 0;
        SpawnsClosed = false;
        _indices.Clear();
        _grid.Clear();
    }

    private void Reindex()
    {
        _grid.Clear();
        for (int i = 0; i < Count; i++) _grid.Add(i, _enemies[i].Position);
    }

    public void Step(Vector2 player, float delta)
    {
        long start = Stopwatch.GetTimestamp();
        bounds.Layout?.Route(player);
        for (int i = _phase; i < Count; i += 6)
        {
            ref var enemy = ref _enemies[i];
            var target=Raiding(enemy) ? Vector2.Zero : player;
            var offset = target - enemy.Position;
            if (offset.LengthSquared()>650*650 && (i/6%2==0)==_farPass) continue;
            float stop = Mathf.Min(36, enemy.Type.AttackRange);
            if (enemy.Type.Preferred > 0 && offset.LengthSquared() < enemy.Type.AttackRange * enemy.Type.AttackRange &&
                bounds.Trace(enemy.Position, player) >= 1)
            {
                float error = offset.Length() - enemy.Type.Preferred;
                enemy.Heading = Mathf.Abs(error) < 28 ? Vector2.Zero : offset.Normalized() * Mathf.Sign(error);
                enemy.State = enemy.Heading.IsZeroApprox() ? EnemyState.Holding : EnemyState.Pursuing;
                continue;
            }
            enemy.State = offset.LengthSquared() < stop * stop ? EnemyState.Holding : EnemyState.Pursuing;
            enemy.Heading = enemy.State == EnemyState.Holding ? Vector2.Zero : enemy.Position.DirectionTo(bounds.Aim(enemy.Position,target));
            if (enemy.Type.Tactic==Tactic.Flank && offset.LengthSquared() is > 6400 and < 90000 &&
                bounds.Trace(enemy.Position,target)>=1)
                enemy.Heading=enemy.Heading.Rotated(enemy.Id%2==0 ? .72f : -.72f);
        }
        _phase = (_phase + 1) % 6;
        if (_phase==0) _farPass=!_farPass;
        AiMilliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        // Accumulate both halves of each contact before moving either neighbor.
        System.Array.Clear(_push, 0, Count);
        Array.Clear(_pressure, 0, Count);
        for (int i = 0; i < Count; i++)
        {
            var point = _enemies[i].Position;
            _grid.Query(point, Spacing, _near);
            foreach (int j in _near)
            {
                if (j <= i) continue;
                var difference = point - _enemies[j].Position;
                if (difference.LengthSquared() >= Spacing * Spacing) continue;
                float distance = difference.Length();
                var normal = distance > 0 ? difference / distance : Vector2.Right;
                var push = normal * (Spacing - distance);
                _push[i] += push;
                _push[j] -= push;
                // Slow the approach when surrounded instead of crushing the front ranks.
                _pressure[i] += Spacing - distance;
                _pressure[j] += Spacing - distance;
            }
        }

        for (int i = 0; i < Count; i++)
        {
            ref var enemy = ref _enemies[i];
            enemy.Flash -= delta;
            if (enemy.RallyTime>0) enemy.RallyTime-=delta;
            enemy.Windup -= delta;
            if (enemy.Type.Boss is { } boss && enemy.Phase + 1 < boss.Phases.Length &&
                enemy.Body.Health <= enemy.Body.Maximum * boss.Phases[enemy.Phase + 1].Threshold)
            {
                enemy.Phase++;
                enemy.Turn = 0;
            }
            enemy.Cooldown = Mathf.Max(0, enemy.Cooldown - delta);
            float speed = enemy.Body.Stats.MoveSpeed.Value * (enemy.Swift ? 1.2f : 1) * (enemy.Type.Boss==null ? enemy.Body.SpeedFactor : Mathf.Max(.5f,enemy.Body.SpeedFactor)) * Mathf.Max(0, 1 - _pressure[i] / 8);
            if (enemy.RallyTime>0) speed*=1.2f;
            var velocity = enemy.Impulse + enemy.Heading * (enemy.Windup > 0 ? 0 : speed) +
                _push[i] * SeparationStrength * (enemy.Type.Role == Role.Heavy ? .6f : 1);
            enemy.Impulse = enemy.Impulse.MoveToward(Vector2.Zero, 1600 * delta);
            var point = enemy.Position + (velocity * delta).LimitLength(6);
            var away = point - player;
            if (away.LengthSquared() < 26 * 26)
                point = player + (away.IsZeroApprox() ? Vector2.Right : away.Normalized()) * 26;
            enemy.Position = bounds.Resolve(point);
        }
        Reindex();
    }
}
