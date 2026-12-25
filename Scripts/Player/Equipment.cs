using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class CharacterBuild
{
    private readonly Dictionary<GearSlot, Gear> _reserve = new();
    public bool SecondSet { get; private set; }
    public Gear? Reserve(GearSlot hand) => _reserve.GetValueOrDefault(hand);

    public void SwapHands()
    {
        foreach (var hand in new[] { GearSlot.Weapon, GearSlot.Offhand })
        {
            _reserve.Remove(hand, out var next);
            if (_equipped.Remove(hand, out var current))
            {
                Skills.Release(current);
                _reserve[hand] = current;
            }
            if (next != null) _equipped[hand] = next;
        }
        SecondSet = !SecondSet;
        Recalculate();
    }

    public GearSlot Target(Gear item)
    {
        if (Equipped(item)) return item.Slot;
        var kind = Crafting.Base(item.Slot);
        return Enum.GetValues<GearSlot>().FirstOrDefault(s => Crafting.Base(s) == kind && Worn(s) == null, kind);
    }

    public int Resistance(IncomingDamage type)
    {
        if (type == IncomingDamage.Physical) return 0;
        int bonus = type switch
        {
            IncomingDamage.Fire => Effects[Trait.Fire],
            IncomingDamage.Lightning => Effects[Trait.Lightning],
            IncomingDamage.Cold => Effects[Trait.Cold],
            _ => Effects[Trait.Chaos]
        };
        return Math.Min(75, bonus + 30 * Effects[Trait.Nightfall] + _equipped.Values.Sum(g => type switch
        {
            IncomingDamage.Fire => g.Bonus.Fire,
            IncomingDamage.Lightning => g.Bonus.Lightning,
            IncomingDamage.Cold => g.Bonus.Cold,
            _ => g.Bonus.Chaos
        }));
    }

    public int Mitigate(int amount, IncomingDamage type) => Math.Max(1, type == IncomingDamage.Physical
        ? amount - Armor : (amount * (100 - Resistance(type)) + 50) / 100);

    public const int StashCapacity = 32;
    private readonly List<Gear> _stash = new();
    public IReadOnlyList<Gear> Stash => _stash;
    public Materials StoredMaterials { get; private set; }
    private readonly int[] _orbs = new int[Enum.GetValues<Orb>().Length];
    private readonly int[] _storedOrbs = new int[Enum.GetValues<Orb>().Length];
    public int Count(Orb orb, bool stored = false) => (stored ? _storedOrbs : _orbs)[(int)orb];

    public bool Transfer(Gear item, bool deposit)
    {
        var destination = deposit ? _stash : _items;
        if (destination.Count >= (deposit ? StashCapacity : Capacity) ||
            !(deposit ? _items : _stash).Remove(item)) return false;
        destination.Add(item);
        return true;
    }

    public void TransferSupplies(bool deposit)
    {
        var total = Materials + StoredMaterials;
        Materials = deposit ? default : total;
        StoredMaterials = deposit ? total : default;
        foreach (var orb in Enum.GetValues<Orb>())
        {
            int i = (int)orb;
            int count = _orbs[i] + _storedOrbs[i];
            _orbs[i] = deposit ? 0 : count;
            _storedOrbs[i] = deposit ? count : 0;
        }
    }

    public bool MakeOrb(Orb orb)
    {
        var cost = Crafting.Price(orb);
        if (!Materials.Covers(cost)) return false;
        Materials -= cost;
        _orbs[(int)orb]++;
        return true;
    }

    public bool ApplyOrb(Orb orb, Gear item)
    {
        int index = _items.IndexOf(item);
        if (Count(orb) == 0 || (index < 0 && !Equipped(item)) || item.Quality != Crafting.Requires(orb))
            return false;
        var next = Crafting.Reforge(item, orb, Random.Shared);
        Replace(item, next, index);
        _orbs[(int)orb]--;
        return true;
    }
}
