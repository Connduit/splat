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

public sealed class Gear(string name, GearSlot slot, Bonus bonus, Quality quality = Quality.Common)
{
    public string Name { get; } = name;
    public GearSlot Slot { get; } = slot;
    public Bonus Bonus { get; } = bonus;
    public Quality Quality { get; } = quality;
}
public sealed record Passive(string Name, Bonus Bonus, params int[] Parents);

public sealed class CharacterBuild
{
    public const int Capacity = 16;
    public IReadOnlyList<Gear> Items => _items;
    private readonly List<Gear> _items = new(Capacity)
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
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int NextLevel => 100 + 50 * (Level - 1);
    public int Gold { get; private set; }
    public int Points => 3 + (Level - 1) - _learned.Count;
    public event System.Action<string>? Rewarded;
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

    public void RewardKill(int tier)
    {
        int xp = Loot.Experience(tier);
        int previous = Level;
        Experience += xp;
        while (Experience >= NextLevel)
        {
            Experience -= NextLevel;
            Level++;
        }
        Potions++;
        Rewarded?.Invoke($"+{xp} XP   +1 potion" + (Level > previous ? $"   Level {Level}  +1 skill point" : ""));
    }

    public void CollectGold(int amount)
    {
        Gold += amount;
        Rewarded?.Invoke($"+{amount} gold");
    }

    public bool Store(Gear item)
    {
        if (_items.Count >= Capacity || _items.Contains(item)) return false;
        _items.Add(item);
        Rewarded?.Invoke($"{item.Quality} {item.Name}");
        return true;
    }

    public SkillBook Skills { get; } = new();

    public bool BuySkill(Skill skill)
    {
        int cost = SkillBook.Info(skill).Price;
        if (Skills.Known(skill) || Gold < cost) return false;
        Gold -= cost;
        Skills.Learn(skill);
        Rewarded?.Invoke($"Learned {SkillBook.Info(skill).Name}  −{cost} gold");
        return true;
    }

    public bool Buy(Stock stock)
    {
        int cost = Trade.Price(stock);
        if (Gold < cost) return false;
        var item = Trade.Create(stock);
        if (item != null && _items.Count >= Capacity) return false;
        Gold -= cost;
        if (item == null) Potions++;
        else _items.Add(item);
        Rewarded?.Invoke($"Bought {item?.Name ?? "potion"}  −{cost} gold");
        return true;
    }

    public (int Count, int Gold) SalePreview()
    {
        var spare = _items.Where(item => !Equipped(item)).ToArray();
        return (spare.Length, spare.Sum(Trade.Value));
    }

    public int SellAll()
    {
        var sale = SalePreview();
        if (sale.Count == 0) return 0;
        _items.RemoveAll(item => !Equipped(item));
        CollectGold(sale.Gold);
        return sale.Gold;
    }

    public bool Sell(Gear item)
    {
        if (Equipped(item) || !_items.Remove(item)) return false;
        CollectGold(Trade.Value(item));
        return true;
    }

    public Materials Materials { get; private set; }

    public bool Recycle(Gear item)
    {
        if (Equipped(item) || !_items.Remove(item)) return false;
        Materials += Crafting.Salvage(item.Quality);
        return true;
    }

    public Gear? Craft(GearSlot slot, Quality quality)
    {
        var cost = Crafting.Cost(quality);
        if (!Materials.Covers(cost) || _items.Count >= Capacity) return null;
        var item = Crafting.Roll(slot, quality, System.Random.Shared);
        Materials -= cost;
        _items.Add(item);
        return item;
    }

    public bool Forge(Gear item)
    {
        int index = _items.IndexOf(item);
        int cost = Trade.ForgeCost(item);
        if (index < 0 || item.Quality == Quality.Rare || Gold < cost) return false;
        var improved = Trade.Improve(item);
        Gold -= cost;
        _items[index] = improved;
        if (Equipped(item)) _equipped[item.Slot] = improved;
        Recalculate();
        Rewarded?.Invoke($"Upgraded {item.Name}  −{cost} gold");
        return true;
    }

    public void Drink(ResourcePool health)
    {
        if (Potions == 0 || health.Current == 0 || health.Current == health.Maximum) return;
        health.SetCurrent(health.Current + 35);
        Potions--;
    }
}
