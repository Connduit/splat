using System;
using System.Collections.Generic;
using Godot;

public sealed record StatusDefinition(string Id, float Duration, float Slow = 0, float Interval = 0,
    int Power = 0, DamageType Type = DamageType.Physical, int MaxStacks = 1)
{
    public static readonly StatusDefinition Chill = new("chill", 2, Slow: .4f);
    public static readonly StatusDefinition Burn = new("burn", 3, Interval: 1, Power: 4, Type: DamageType.Fire);
    public static readonly StatusDefinition Poison = new("poison", 4, Interval: 1, Power: 2,
        Type: DamageType.Poison, MaxStacks: 5);
}

public readonly record struct StatusPayload(StatusDefinition Definition, Damage Tick, float Duration);

public sealed class StatusSystem(EnemySimulation enemies, CombatSystem combat, SkillTriggers triggers)
{
    private sealed class Active(long target, StatusPayload payload)
    {
        public readonly long Target = target;
        public StatusPayload Payload = payload;
        public float Remaining = payload.Duration;
        public float Next = payload.Definition.Interval;
        public int Stacks = 1;
    }

    private readonly List<Active> _active = new();
    private readonly Dictionary<long,int> _counts = new();
    public bool Has(long id) => _counts.ContainsKey(id);
    public int Count => _active.Count;

    public void Apply(long target, StatusPayload payload)
    {
        if (!enemies.TryGet(target, out var enemy) || enemy.Body.Dead) return;
        var definition = payload.Definition;
        Active? existing = null;
        foreach (var item in _active)
            if (item.Target == target && item.Payload.Definition.Id == definition.Id)
            {
                existing = item;
                break;
            }
        if (existing == null)
        {
            _active.Add(new(target, payload));
            _counts[target] = _counts.GetValueOrDefault(target) + 1;
        }
        else
        {
            existing.Payload = payload;
            existing.Remaining = payload.Duration;
            existing.Stacks = Math.Min(existing.Stacks + 1, definition.MaxStacks);
        }
        if (definition.Slow > 0) enemy.Body.SpeedFactor = 1 - definition.Slow;
        triggers.Publish(new(TriggerKind.Status, payload.Tick.Source, target, definition.Id));
    }

    private void RemoveAt(int index)
    {
        var item = _active[index];
        if (--_counts[item.Target] == 0) _counts.Remove(item.Target);
        if (item.Payload.Definition.Slow > 0 && enemies.TryGet(item.Target, out var enemy))
            enemy.Body.SpeedFactor = 1;
        _active[index] = _active[^1];
        _active.RemoveAt(_active.Count - 1);
    }

    public void Clear()
    {
        while (_active.Count > 0) RemoveAt(_active.Count - 1);
    }

    public void Step(float delta)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var item = _active[i];
            if (!enemies.TryGet(item.Target, out var enemy) || enemy.Body.Dead)
            {
                RemoveAt(i);
                continue;
            }
            float interval = item.Payload.Definition.Interval;
            item.Next -= Math.Min(delta, item.Remaining);
            item.Remaining -= delta;
            while (interval > 0 && item.Next <= .00001f && !enemy.Body.Dead)
            {
                var tick = item.Payload.Tick;
                var amount = tick.Amount with { Factor = tick.Amount.Factor * item.Stacks };
                combat.Strike(enemy, tick with { Amount = amount, Periodic = true }, Vector2.Zero);
                item.Next += interval;
            }
            if (item.Remaining <= .00001f || enemy.Body.Dead) RemoveAt(i);
        }
    }
}
