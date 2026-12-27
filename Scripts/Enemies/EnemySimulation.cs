using System;
using Godot;
using System.Collections.Generic;
using System.Diagnostics;

public enum EnemyRank { Common, Runner, Elite, Guardian }
public sealed record EnemyDefinition(string Name, float Speed, int MaxHealth,
    int Damage = 5, float AttackRange = 38, float AttackRate = 1, int Experience = 5, EnemyRank Rank = EnemyRank.Common)
{
    public CharacterStats Stats => new(MaxHealth, Speed, Damage, AttackRate);
}
public enum EnemyState { Pursuing, Holding }

public struct Enemy
{
    public long Id;
    public EnemyDefinition Type;
    public Vector2 Position;
    public Combatant Body;
    internal float Cooldown;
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

    public bool TrySpawn(EnemyDefinition type, Vector2 point, Vector2 player)
    {
        if (Count == capacity || !bounds.Contains(point)) return false;
        _grid.Query(point, Spacing, _near);
        foreach (int i in _near)
            if (point.DistanceSquaredTo(_enemies[i].Position) < Spacing * Spacing) return false;

        MaxAttackRange = Mathf.Max(MaxAttackRange, type.AttackRange);
        var id = ++_lastId;
        _enemies[Count] = new Enemy { Id = id, Type = type, Body = new Combatant(id, type.Stats),
            Position = point, Heading = point.DirectionTo(player) };
        _indices.Add(id, Count);
        _grid.Add(Count++, point);
        return true;
    }

    public void KnockBack(long id, Vector2 impulse)
    {
        if (_indices.TryGetValue(id, out int i)) _enemies[i].Impulse += impulse;
    }

    public bool ReadyToAttack(long id)
    {
        if (!_indices.TryGetValue(id, out int i)) return false;
        ref var enemy = ref _enemies[i];
        float rate = enemy.Body.Stats.AttackSpeed.Value;
        if (enemy.Cooldown > .00001f || rate <= 0 || enemy.Body.Dead) return false;
        enemy.Cooldown = 1 / rate;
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
            var offset = player - enemy.Position;
            float stop = Mathf.Min(36, enemy.Type.AttackRange);
            enemy.State = offset.LengthSquared() < stop * stop ? EnemyState.Holding : EnemyState.Pursuing;
            enemy.Heading = enemy.State == EnemyState.Holding ? Vector2.Zero : enemy.Position.DirectionTo(bounds.Layout?.Aim(enemy.Position, player) ?? player);
        }
        _phase = (_phase + 1) % 6;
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
            enemy.Cooldown = Mathf.Max(0, enemy.Cooldown - delta);
            float speed = enemy.Body.Stats.MoveSpeed.Value * enemy.Body.SpeedFactor * Mathf.Max(0, 1 - _pressure[i] / 8);
            var velocity = enemy.Impulse + enemy.Heading * speed + _push[i] * SeparationStrength;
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
