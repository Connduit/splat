using System;
using System.Collections.Generic;

public enum TriggerKind { Activated, Hit, Critical, Kill, Damaged, Status, Reaction }
public readonly record struct SkillEvent(TriggerKind Kind, long Source, long Target, string? Id = null, DamageType? Type = null, Godot.Vector2 Position = default);

// Gameplay reactions run after combat finishes enumerating targets.
public sealed class SkillTriggers
{
    private sealed class Rule(TriggerKind kind, Action<SkillEvent> action, float interval)
    {
        public readonly TriggerKind Kind = kind;
        public readonly Action<SkillEvent> Action = action;
        public readonly float Interval = Math.Max(.01f, interval);
        public float Next;
    }

    private readonly List<Rule> _rules = new();
    private readonly Queue<(Rule Rule, SkillEvent Event, int Depth)> _pending = new();
    internal CombatMeter? Meter;
    private float _time;
    private int _depth;

    public void On(TriggerKind kind, Action<SkillEvent> reaction, float interval = .1f) =>
        _rules.Add(new(kind, reaction, interval));

    internal void Publish(SkillEvent message)
    {
        if (_depth >= 4) return;
        foreach (var rule in _rules)
        {
            if (rule.Kind != message.Kind || rule.Next > _time) continue;
            rule.Next = _time + rule.Interval;
            _pending.Enqueue((rule, message, _depth + 1));
        }
    }

    internal void Reset()
    {
        _pending.Clear();
        foreach (var rule in _rules) rule.Next=0;
    }

    public void Flush(float delta)
    {
        if (_depth != 0) return;
        while (_pending.TryDequeue(out var item))
        {
            if (Meter!=null) Meter.Triggered++;
            _depth = item.Depth;
            try { item.Rule.Action(item.Event); }
            finally { _depth = 0; }
        }
        _time += delta;
    }
}
