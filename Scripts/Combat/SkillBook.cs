using System;
using System.Collections.Generic;
using System.Linq;

[Flags]
public enum Support { None = 0, Thrift = 1, Haste = 2, Empower = 4, Rime = 8, Drain = 16, Cull = 32, Focus = 64 }
public sealed record Gem(Skill? Active, Support Modifier = Support.None)
{
    public string Name => Active is Skill skill ? SkillBook.Info(skill).Name : Modifier.ToString();
}
public enum Skill { Frost, Lance, Mend, Rush, Inferno }

public sealed record SkillInfo(string Name, string Description, int Price, int Mana, double Cooldown, string Color);

public sealed class SkillBook(IReadOnlyDictionary<GearSlot, Gear> equipment)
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

    public static string Description(Support support) => support switch
    {
        Support.Thrift => "Half base mana cost, rounded up",
        Support.Haste => "25% shorter cooldown, +2 mana",
        Support.Empower => "+30% power, +4 mana",
        Support.Rime => "Chill on hit for 2s, +2 mana",
        Support.Drain => "Heal 2 HP per target hit, +3 mana",
        Support.Cull => "+50% damage below half HP, +2 mana",
        Support.Focus => "+40% power, 35% longer cooldown",
        _ => ""
    };

    public static bool Compatible(Skill skill, Support support) => support switch
    {
        Support.Rime => skill is Skill.Lance or Skill.Inferno,
        Support.Drain or Support.Cull => skill is Skill.Lance or Skill.Inferno or Skill.Frost,
        _ => true
    };

    public Gear? Source(Skill skill) =>
        equipment.Values.FirstOrDefault(item => item.Sockets.Any(g => g?.Active == skill));

    public Support Linked(Skill skill)
    {
        var source = Source(skill);
        Support links = Support.None;
        if (source != null)
            foreach (var gem in source.Sockets)
                if (gem != null && Compatible(skill, gem.Modifier)) links |= gem.Modifier;
        return links;
    }

    public bool Socket(Gear item, int index, Gem gem)
    {
        if (!equipment.TryGetValue(item.Slot, out var worn) || worn != item ||
            (uint)index >= item.SocketCount || item.Sockets[index] != null) return false;
        if (gem.Active is Skill skill)
        {
            if (!Known(skill) || gem.Modifier != Support.None || Source(skill) != null) return false;
            int free = Array.IndexOf(_slots, null);
            if (free >= 0) _slots[free] = skill;
        }
        else if (gem.Modifier == Support.None || !Enum.IsDefined(gem.Modifier) ||
                 item.Sockets.Contains(gem)) return false;
        item.Sockets[index] = gem;
        return true;
    }

    public void Remove(Gear item, int index)
    {
        if (item.Sockets[index]?.Active is Skill skill)
        {
            int key = SlotOf(skill);
            if (key >= 0) _slots[key] = null;
        }
        item.Sockets[index] = null;
    }

    internal void Release(Gear item)
    {
        for (int i = 0; i < item.SocketCount; i++) Remove(item, i);
    }

    public SkillInfo Effective(Skill skill)
    {
        var info = Info(skill);
        var links = Linked(skill);
        int mana = links.HasFlag(Support.Thrift) ? (info.Mana + 1) / 2 : info.Mana;
        double cooldown = info.Cooldown;
        if (links.HasFlag(Support.Haste)) { cooldown *= .75; mana += 2; }
        if (links.HasFlag(Support.Empower)) mana += 4;
        if (links.HasFlag(Support.Rime)) mana += 2;
        if (links.HasFlag(Support.Drain)) mana += 3;
        if (links.HasFlag(Support.Cull)) mana += 2;
        if (links.HasFlag(Support.Focus)) cooldown *= 1.35;
        if (Effects[Trait.Starwell] > 0) mana = (mana * 5 + 3) / 4;
        return info with { Mana = mana + 5 * Effects[Trait.Conduit],
            Cooldown = cooldown * Effects.Cooldown / 100 };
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
        var links = Linked(skill);
        if (links.HasFlag(Support.Focus)) baseValue *= 1.4;
        return (int)(baseValue * (100 + 2 * points) * (links.HasFlag(Support.Empower) ? 1.3 : 1) * Effects.SkillPower / 10000);
    }

    public string Preview(Skill skill, Attributes stats, int damage)
    {
        var unit = skill switch { Skill.Mend => "HP", Skill.Rush => "px", _ => "damage" };
        return $"{Scaling(skill)}  ·  {Power(skill, stats, damage)} {unit}";
    }

    internal void Learn(Skill skill)
    {
        _timers.Add(skill, 0);
        foreach (var item in equipment.Values)
        {
            int index = Array.IndexOf(item.Sockets, null);
            if (index >= 0 && Socket(item, index, new Gem(skill))) break;
        }
    }

    public void Equip(Skill skill, int slot)
    {
        if (Source(skill) == null) return;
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
