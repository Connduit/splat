using System;
using System.Collections.Generic;
using System.Linq;

public enum Currency { Gold, Iron, Dust, Scroll, Transmutation, Alteration, Alchemy, Regal, Chaos }

public sealed partial class CharacterBuild
{
    private readonly Dictionary<GearSlot, Gear> _reserve = new();
    public bool SecondSet { get; private set; }
    public Gear? Reserve(GearSlot hand) => _reserve.GetValueOrDefault(hand);

    public Gear? BlockedReserve => _reserve.Values.FirstOrDefault(item => !MeetsRequirements(item));

    public void SwapHands()
    {
        if (BlockedReserve != null) return;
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

    public bool HandsFull => Worn(GearSlot.Weapon)?.TwoHanded == true;

    public GearSlot Target(Gear item)
    {
        if (Worn(GearSlot.Offhand) == item) return GearSlot.Offhand;
        if (Equipped(item)) return item.Slot;
        if (item.Slot == GearSlot.Weapon && !item.TwoHanded && !HandsFull && Worn(GearSlot.Weapon) != null && Worn(GearSlot.Offhand) == null)
            return GearSlot.Offhand;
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
    private readonly int[] _orbs = new int[Enum.GetValues<Orb>().Length];
    public int Count(Orb orb) => _orbs[(int)orb];

    public int UsedSlots => _items.Count + (Scrolls > 0 ? 1 : 0) + _orbs.Count(n => n > 0);
    public bool BagFull => UsedSlots >= Capacity;
    public bool CanCarry(Currency type) => type is Currency.Gold or Currency.Iron or Currency.Dust ||
        Amount(type) > 0 || !BagFull;
    public bool CanCarry(Orb orb) => Count(orb) > 0 || !BagFull;

    // Gear is packed first. Each nonempty currency stack follows in a stable order.
    public Currency? StackAt(int slot)
    {
        int index = slot - _items.Count;
        if (index < 0) return null;
        if (Scrolls > 0 && index-- == 0) return Currency.Scroll;
        for (int i = 0; i < _orbs.Length; i++)
            if (_orbs[i] > 0 && index-- == 0) return Enum.Parse<Currency>(((Orb)i).ToString());
        return null;
    }

    public bool CollectOrb(Orb orb)
    {
        if (!CanCarry(orb)) return false;
        _orbs[(int)orb]++;
        Rewarded?.Invoke($"+1 {orb} orb");
        return true;
    }

    public bool Transfer(Gear item, bool deposit)
    {
        var destination = deposit ? _stash : _items;
        if ((deposit ? _stash.Count >= StashCapacity : BagFull) ||
            !(deposit ? _items : _stash).Remove(item)) return false;
        destination.Add(item);
        return true;
    }

    private readonly Dictionary<Currency,int> _stored = new();
    public int Amount(Currency currency, bool stored = false)
    {
        if (stored) return _stored.GetValueOrDefault(currency);
        return currency switch
        {
            Currency.Gold => Gold,
            Currency.Iron => Materials.Iron,
            Currency.Dust => Materials.Dust,
            Currency.Scroll => Scrolls,
            _ => Count(Enum.Parse<Orb>(currency.ToString()))
        };
    }

    public void MoveCurrency(Currency currency, bool deposit, int limit = int.MaxValue)
    {
        int count = Math.Min(limit, Amount(currency, !deposit));
        if (count <= 0 || (!deposit && !CanCarry(currency))) return;
        int change = deposit ? -count : count;
        _stored[currency] = Amount(currency, true) - change;
        ChangeCurrency(currency, change);
    }

    internal void TransferSharedGear(Gear item, bool deposit)
    {
        if (deposit) _items.Remove(item);
        else _items.Add(item);
    }

    internal void ChangeCurrency(Currency currency, int change)
    {
        switch (currency)
        {
            case Currency.Gold: Gold += change; break;
            case Currency.Iron: Materials += new Materials(change, 0); break;
            case Currency.Dust: Materials += new Materials(0, change); break;
            case Currency.Scroll: Scrolls += change; break;
            default: _orbs[(int)Enum.Parse<Orb>(currency.ToString())] += change; break;
        }
        if (currency == Currency.Gold) Rewarded?.Invoke($"{(change < 0 ? "Stored" : "Withdrew")} {Math.Abs(change)} gold");
    }

    public void TransferSupplies(bool deposit)
    {
        foreach (var currency in Enum.GetValues<Currency>())
            if (currency != Currency.Gold) MoveCurrency(currency, deposit);
    }

    public bool MakeOrb(Orb orb)
    {
        var cost = Crafting.Price(orb);
        if (!CanCarry(orb) || !Materials.Covers(cost)) return false;
        Materials -= cost;
        _orbs[(int)orb]++;
        return true;
    }

    public bool ApplyOrb(Orb orb, Gear item)
    {
        int index = _items.IndexOf(item);
        if (!item.Identified || Count(orb) == 0 || (index < 0 && !Equipped(item)) || item.Quality != Crafting.Requires(orb))
            return false;
        var next = Crafting.Reforge(item, orb, Random.Shared);
        Replace(item, next, index);
        _orbs[(int)orb]--;
        return true;
    }
}
