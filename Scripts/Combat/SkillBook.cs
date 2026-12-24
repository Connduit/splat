using System;
using System.Collections.Generic;

public enum Support { None, Thrift, Haste, Empower }
public enum Skill { Frost, Lance, Mend, Rush, Inferno }

public sealed record SkillInfo(string Name, string Description, int Price, int Mana, double Cooldown, string Color);

public sealed class SkillBook
{
    public PassiveEffects Effects { get; internal set; } = new([]);
    public const string Keys = "QERF";
    public static SkillInfo Info(Skill skill) => skill switch
    {
        Skill.Frost => new("Frost Nova", "Chill nearby foes for 2s.", 5, 12, 2, "83dfff"),
        Skill.Lance => new("Storm Lance", "Pierce foes in a line.", 6, 9, .8, "ffd468"),
        Skill.Mend => new("Mend", "Restore health.", 8, 18, 5, "82e9a1"),
        Skill.Rush => new("Shadow Rush", "Dash toward the cursor.", 10, 8, 1.2, "ce9aff"),
        Skill.Inferno => new("Inferno", "Blast the cursor area.", 12, 20, 2.5, "ff8056"),
        _ => throw new ArgumentOutOfRangeException(nameof(skill))
    };

    private readonly Skill?[] _slots = new Skill?[Keys.Length];
    private readonly Dictionary<Skill,double> _timers = new();
    private static readonly Skill[] All = Enum.GetValues<Skill>();
    public Skill? this[int slot] => _slots[slot];
    public bool Known(Skill skill) => _timers.ContainsKey(skill);
    public int SlotOf(Skill skill) => Array.IndexOf(_slots, skill);
    public double Remaining(Skill skill) => _timers.GetValueOrDefault(skill);

    private readonly Dictionary<Skill, Support> _links = new();
    public Support Linked(Skill skill) => _links.GetValueOrDefault(skill);

    public void CycleLink(Skill skill)
    {
        if (!Known(skill)) return;
        _links[skill] = (Support)(((int)Linked(skill) + 1) % Enum.GetValues<Support>().Length);
    }

    public SkillInfo Effective(Skill skill)
    {
        var info = Info(skill);
        var linked = Linked(skill) switch
        {
            Support.Thrift => info with { Mana = (info.Mana + 1) / 2 },
            Support.Haste => info with { Cooldown = info.Cooldown * .75, Mana = info.Mana + 2 },
            Support.Empower => info with { Mana = info.Mana + 4 },
            _ => info
        };
        return linked with { Mana = linked.Mana + 5 * Effects[Trait.Conduit],
            Cooldown = linked.Cooldown * Effects.Cooldown / 100 };

    }

    public static string Scaling(Skill skill) => skill switch
    {
        Skill.Mend => "STR",
        Skill.Lance or Skill.Rush => "DEX",
        _ => "INT"
    };

    public int Power(Skill skill, Attributes stats, int damage)
    {
        var (baseValue, points) = skill switch
        {
            Skill.Mend => (35, stats.Strength),
            Skill.Rush => (180, stats.Dexterity),
            Skill.Lance => (damage * 2, stats.Dexterity),
            Skill.Frost => (damage * 1.5, stats.Intelligence),
            Skill.Inferno => (damage * 3, stats.Intelligence),
            _ => throw new ArgumentOutOfRangeException(nameof(skill))
        };
        return (int)(baseValue * (100 + 2 * points) * (Linked(skill) == Support.Empower ? 1.3 : 1) * Effects.SkillPower / 10000);
    }

    public string Preview(Skill skill, Attributes stats, int damage)
    {
        var unit = skill switch { Skill.Mend => "HP", Skill.Rush => "px", _ => "damage" };
        return $"{Scaling(skill)}  ·  {Power(skill, stats, damage)} {unit}";
    }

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
        var info = Effective(skill);
        if (mana.Current < info.Mana) return false;
        _timers[skill] = info.Cooldown;
        mana.SetCurrent(mana.Current - info.Mana);
        return true;
    }
}
