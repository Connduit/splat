using System;
using System.Collections.Generic;

public sealed class SkillInstance(SkillDefinition definition)
{
    public SkillDefinition Definition { get; } = definition;
    public SkillModifiers Modifiers { get; private set; }
    public int Rank { get; internal set; } = 1;
    public float LastCooldown { get; internal set; }
    public float Remaining { get; internal set; }
    public bool Waiting { get; internal set; }
    public void Modify(SkillModifiers modifiers) => Modifiers = modifiers.Compatible(Definition.Tags);
}

public sealed class SkillLoadout
{
    // Keep instance cooldowns even if a skill moves or is temporarily removed.
    private readonly Dictionary<string, SkillInstance> _known = new();
    private readonly SkillInstance?[] _slots;
    internal int Revision { get; private set; }
    public int ManualCount { get; }
    public int Count => _slots.Length;
    public SkillInstance? this[int slot] => _slots[slot];

    public SkillLoadout(int manual = 4, int automatic = 4)
    {
        ManualCount = manual;
        _slots = new SkillInstance?[manual + automatic];
        int m = 0, a = manual;
        foreach (var skill in new[] { SkillCatalog.Fireball, SkillCatalog.Whirlwind, SkillCatalog.Lightning, SkillCatalog.Orbit, SkillCatalog.Nova, SkillCatalog.Aura })
        {
            if (skill.Activation == Activation.Manual && m < manual) Equip(m++, skill);
            if (skill.Activation == Activation.Automatic && a < Count) Equip(a++, skill);
        }
    }

    internal int RankOf(string id) => _known.GetValueOrDefault(id)?.Rank ?? 1;

    internal void ResetRanks()
    {
        foreach (var skill in _known.Values) skill.Rank=1;
        Revision++;
    }

    internal bool Contains(string id)
    {
        foreach (var slot in _slots) if (slot?.Definition.Id == id) return true;
        return false;
    }

    public bool Equip(int slot, SkillDefinition? skill)
    {
        if (slot < 0 || slot >= Count) return false;
        if (skill == null)
        {
            Revision++;
            _slots[slot] = null;
            return true;
        }
        if ((slot < ManualCount) != (skill.Activation == Activation.Manual)) return false;
        if (!_known.TryGetValue(skill.Id, out var instance))
            _known.Add(skill.Id, instance = new(skill));
        int previous = Array.IndexOf(_slots, instance);
        if (previous >= 0) _slots[previous] = _slots[slot];
        Revision++;
        _slots[slot] = instance;
        return true;
    }

    public void Cycle(int slot)
    {
        bool next = _slots[slot] == null;
        foreach (var skill in SkillCatalog.All)
        {
            if (next && Equip(slot, skill)) return;
            if (_slots[slot]?.Definition.Id == skill.Id) next = true;
        }
        Equip(slot, null);
    }

    internal void Tick(float delta)
    {
        foreach (var skill in _known.Values) skill.Remaining = Math.Max(0, skill.Remaining - delta);
    }
}
