using System.Collections.Generic;
using System.Linq;

public enum GearSlot { Weapon, Armor, Charm }

public sealed record Bonus(int Power = 0, int Guard = 0, int Haste = 0)
{
    public string Description => string.Join("  ", new[]
    {
        Power == 0 ? "" : $"+{Power} damage",
        Guard == 0 ? "" : $"+{Guard} armor",
        Haste == 0 ? "" : $"+{Haste}% speed"
    }.Where(text => text.Length > 0));
}

public sealed record Gear(string Name, GearSlot Slot, Bonus Bonus);
public sealed record Passive(string Name, Bonus Bonus, params int[] Parents);

public sealed class CharacterBuild
{
    public IReadOnlyList<Gear> Items { get; } = new Gear[]
    {
        new("Iron cleaver", GearSlot.Weapon, new(Power: 3)),
        new("Duelist blade", GearSlot.Weapon, new(Power: 1, Haste: 8)),
        new("Ring mail", GearSlot.Armor, new(Guard: 2)),
        new("Scout cloak", GearSlot.Armor, new(Haste: 12)),
        new("Wolf tooth", GearSlot.Charm, new(Power: 2)),
        new("Bone ward", GearSlot.Charm, new(Guard: 1))
    };

    // Any one incoming connection unlocks a node, regardless of starting archetype.
    public static IReadOnlyList<Passive> Tree { get; } = new Passive[]
    {
        new("Edge", new(Power: 2)),
        new("Stone", new(Guard: 1)),
        new("Wind", new(Haste: 8)),
        new("Rend", new(Power: 3), 0),
        new("Ironheart", new(Guard: 2), 1),
        new("Fleetfoot", new(Haste: 12), 2),
        new("Eclipse", new(Power: 2, Guard: 1), 3, 4, 5)
    };

    private readonly Dictionary<GearSlot, Gear> _equipped = new();
    private readonly HashSet<int> _learned = new();
    private int _earned = 3;
    public int Points => _earned - _learned.Count;
    public int Potions { get; private set; } = 2;
    public int Damage { get; private set; } = 10;
    public int Armor { get; private set; }
    public int SpeedPercent { get; private set; } = 100;

    private void Recalculate()
    {
        var bonuses = _equipped.Values.Select(item => item.Bonus)
            .Concat(_learned.Select(index => Tree[index].Bonus)).ToArray();
        Damage = 10 + bonuses.Sum(b => b.Power);
        Armor = bonuses.Sum(b => b.Guard);
        SpeedPercent = 100 + bonuses.Sum(b => b.Haste);
    }

    public bool Equipped(Gear item) => _equipped.GetValueOrDefault(item.Slot) == item;

    public void Toggle(Gear item)
    {
        if (!Items.Contains(item)) return;
        if (Equipped(item)) _equipped.Remove(item.Slot);
        else _equipped[item.Slot] = item;
        Recalculate();
    }

    public bool Learned(int index) => _learned.Contains(index);
    public bool Available(int index) => Points > 0 && !Learned(index) &&
        (Tree[index].Parents.Length == 0 || Tree[index].Parents.Any(Learned));

    public void Learn(int index)
    {
        if (!Available(index)) return;
        _learned.Add(index);
        Recalculate();
    }

    public void Reset()
    {
        _learned.Clear();
        Recalculate();
    }

    public void RewardKill()
    {
        _earned++;
        Potions++;
    }

    public void Drink(ResourcePool health)
    {
        if (Potions == 0 || health.Current == 0 || health.Current == health.Maximum) return;
        health.SetCurrent(health.Current + 35);
        Potions--;
    }
}
