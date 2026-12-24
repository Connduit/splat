using System;
using System.Collections.Generic;

public enum Skill { Frost, Lance, Mend, Rush, Inferno }

public sealed record SkillInfo(string Name, string Description, int Price, int Mana, double Cooldown, string Color);

public sealed class SkillBook
{
    public const string Keys = "QERF";
    public static SkillInfo Info(Skill skill) => skill switch
    {
        Skill.Frost => new("Frost Nova", "Nearby foes take 150% damage and move at half speed for 2s.", 0, 12, 2, "83dfff"),
        Skill.Lance => new("Storm Lance", "Pierce enemies in a line for 200% damage.", 6, 9, .8, "ffd468"),
        Skill.Mend => new("Mend", "Restore up to 35 health.", 8, 18, 5, "82e9a1"),
        Skill.Rush => new("Shadow Rush", "Dash up to 180 pixels toward the cursor.", 10, 8, 1.2, "ce9aff"),
        Skill.Inferno => new("Inferno", "Blast the cursor area for 300% damage.", 12, 20, 2.5, "ff8056"),
        _ => throw new ArgumentOutOfRangeException(nameof(skill))
    };

    private readonly Skill?[] _slots = [Skill.Frost, null, null, null];
    private readonly Dictionary<Skill,double> _timers = new() { [Skill.Frost] = 0 };
    private static readonly Skill[] All = Enum.GetValues<Skill>();
    public Skill? this[int slot] => _slots[slot];
    public bool Known(Skill skill) => _timers.ContainsKey(skill);
    public int SlotOf(Skill skill) => Array.IndexOf(_slots, skill);
    public double Remaining(Skill skill) => _timers.GetValueOrDefault(skill);

    internal void Learn(Skill skill)
    {
        _timers.Add(skill, 0);
        int free = Array.IndexOf(_slots, null);
        if (free >= 0) _slots[free] = skill;
    }

    public void Equip(Skill skill, int slot)
    {
        if (!Known(skill)) return;
        int old = SlotOf(skill);
        if (old >= 0) _slots[old] = _slots[slot];
        _slots[slot] = skill;
    }

    public void Tick(double delta)
    {
        foreach (var skill in All)
            if (Remaining(skill) > 0) _timers[skill] = Math.Max(0, _timers[skill] - delta);
    }

    public bool TrySpend(Skill skill, ResourcePool mana)
    {
        if (SlotOf(skill) < 0 || Remaining(skill) > 1e-9) return false;
        var info = Info(skill);
        if (mana.Current < info.Mana) return false;
        _timers[skill] = info.Cooldown;
        mana.SetCurrent(mana.Current - info.Mana);
        return true;
    }
}
