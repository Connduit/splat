using System;
using System.Collections.Generic;
using System.Linq;

public enum Currency { Gold, Iron, Dust, Scroll, Transmutation, Alteration, Alchemy, Regal, Chaos, AlterationShard, ChaosShard }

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
                _reserve[hand] = current;
            }
            if (next != null) _equipped[hand] = next;
        }
        Skills.EquipmentChanged();
        SecondSet = !SecondSet;
        Recalculate();
    }


    public int ResistancePenalty => ClearedMilestones * 20;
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
        return Math.Min(75, bonus - ResistancePenalty + 30 * Effects[Trait.Nightfall] + _equipped.Values.Sum(g => type switch
        {
            IncomingDamage.Fire => g.Bonus.Fire,
            IncomingDamage.Lightning => g.Bonus.Lightning,
            IncomingDamage.Cold => g.Bonus.Cold,
            _ => g.Bonus.Chaos
        }));
    }

    public int Mitigate(int amount, IncomingDamage type)
    {
        int result = type == IncomingDamage.Physical ? amount - Armor : (amount * (100 - Resistance(type)) + 50) / 100;
        if (type is IncomingDamage.Fire or IncomingDamage.Cold or IncomingDamage.Lightning && Effects[Trait.IronWall] > 0)
            result -= Armor / 2;
        if (Active(GearAttribute.Str)) result = result * 60 / 100;
        return Math.Max(1, result);
    }

    public const int StashCapacity = 32;
    private readonly List<Gear> _stash = new();
    public IReadOnlyList<Gear> Stash => _stash;
    private readonly List<Gem> _storedGems = new();
    public IReadOnlyList<Gem> StoredGems => _storedGems;

    public bool MoveGem(Gem gem, bool deposit)
    {
        if (deposit)
        {
            if (!LooseGems.Contains(gem)) return false;
            _storedGems.Add(gem);
        }
        else if (BagFull || gem.Active is Skill skill && Skills.Known(skill) || !_storedGems.Remove(gem))
            return false;
        Skills.TransferSharedGem(gem, deposit);
        return true;
    }

    private readonly int[] _orbs = new int[Enum.GetValues<Orb>().Length];
    public int Count(Orb orb) => _orbs[(int)orb];

    public IEnumerable<Gem> LooseGems => Skills.Owned.Where(g => !Skills.Socketed(g)).OrderBy(g => g.Attribute);
    public Gem? GemAt(int slot) => slot < PackedSlots ? null : LooseGems.ElementAtOrDefault(slot - PackedSlots);
    public int UsedSlots => PendingGear + PackedSlots + LooseGems.Count();
    public const int ShardsPerOrb = 20;
    private int _alterationShards, _chaosShards;
    private int PackedSlots => (_alterationShards > 0 ? 1 : 0) + (_chaosShards > 0 ? 1 : 0) +
        _items.Count + (Scrolls > 0 ? 1 : 0) + _orbs.Count(n => n > 0);
    public bool BagFull => UsedSlots >= PackSize;
    public bool CanCarry(Currency type, int count = 1)
    {
        if (type is Currency.Gold or Currency.Iron or Currency.Dust) return true;
        if (type is not (Currency.AlterationShard or Currency.ChaosShard)) return Amount(type) > 0 || !BagFull;
        var orb = type == Currency.AlterationShard ? Orb.Alteration : Orb.Chaos;
        int held = Amount(type);
        long total = (long)held + count;
        int needed = total % ShardsPerOrb == 0 ? 0 : 1;
        if (total >= ShardsPerOrb && Count(orb) == 0) needed++;
        return UsedSlots - (held > 0 ? 1 : 0) + needed <= PackSize;
    }
    public bool CanCarry(Orb orb) => Count(orb) > 0 || !BagFull;

    // Gear is packed first. Each nonempty currency stack follows in a stable order.
    public Currency? StackAt(int slot)
    {
        int index = slot - _items.Count;
        if (index < 0) return null;
        if (Scrolls > 0 && index-- == 0) return Currency.Scroll;
        for (int i = 0; i < _orbs.Length; i++)
            if (_orbs[i] > 0 && index-- == 0) return Enum.Parse<Currency>(((Orb)i).ToString());
        if (_alterationShards > 0 && index-- == 0) return Currency.AlterationShard;
        if (_chaosShards > 0 && index == 0) return Currency.ChaosShard;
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
            Currency.AlterationShard => _alterationShards,
            Currency.ChaosShard => _chaosShards,
            _ => Count(Enum.Parse<Orb>(currency.ToString()))
        };
    }

    internal SharedChest? Bank { get; set; }
    public bool UseBank { get; set; }
    private int Available(Currency currency) => Amount(currency) + Amount(currency, true) +
        (UseBank && Bank is { Available: true } ? Bank.Count(currency) : 0);
    public int Funds => Available(Currency.Gold);
    public Materials Supplies => new(Available(Currency.Iron), Available(Currency.Dust));
    public event Action? FundsChanged;
    private bool SpendGold(int cost)
    {
        if (!Spend((Currency.Gold, cost))) return false;
        FundsChanged?.Invoke();
        return true;
    }
    private bool SpendMaterials(Materials cost) => Spend((Currency.Iron, cost.Iron), (Currency.Dust, cost.Dust));

    private bool Spend(params (Currency Kind, int Cost)[] costs)
    {
        var deficits = new Dictionary<Currency,int>();
        foreach (var (kind, cost) in costs)
        {
            if (Available(kind) < cost) return false;
            int deficit = cost - Amount(kind) - Amount(kind, true);
            if (deficit > 0) deficits.Add(kind, deficit);
        }
        // Commit the bank portion as one transaction before debiting either local source.
        if (deficits.Count > 0 && Bank?.Pay(deficits) != true) return false;
        foreach (var (kind, cost) in costs)
        {
            int carried = Math.Min(Amount(kind), cost);
            ChangeCurrency(kind, -carried, false);
            _stored[kind] = Amount(kind, true) - (cost - carried - deficits.GetValueOrDefault(kind));
        }
        return true;
    }

    internal void LoseBackpack()
    {
        // Removing the bag first makes gems in its sockets loose. Equipped,
        // reserve and stored sockets still protect their gems.
        _items.Clear();
        foreach (var gem in LooseGems.ToArray()) Skills.TransferSharedGem(gem, true);
        Skills.EquipmentChanged();
        foreach (var kind in Enum.GetValues<Currency>())
            ChangeCurrency(kind, -Amount(kind), false);
    }

    internal bool CollectCurrency(Currency kind, int count)
    {
        if (CanCarry(kind, count))
        {
            ChangeCurrency(kind, count);
            return true;
        }
        _stored[kind] = Amount(kind, true) + count;
        return false;
    }

    public void MoveCurrency(Currency currency, bool deposit, int limit = int.MaxValue)
    {
        int count = Math.Min(limit, Amount(currency, !deposit));
        if (count <= 0 || (!deposit && !CanCarry(currency, count))) return;
        int change = deposit ? -count : count;
        _stored[currency] = Amount(currency, true) - change;
        ChangeCurrency(currency, change);
    }

    internal void FinishBankTransfer(int gearCount)
    {
        foreach (var item in _stash.Take(gearCount))
            foreach (var gem in item.Sockets.OfType<Gem>()) Skills.TransferSharedGem(gem, true);
        _stash.RemoveRange(0, gearCount);
        _storedGems.Clear();
        _stored.Clear();
        FundsChanged?.Invoke();
    }

    internal void TransferSharedGear(Gear item, bool deposit)
    {
        if (deposit) _items.Remove(item);
        else _items.Add(item);
    }

    internal void ChangeCurrency(Currency currency, int change, bool notify = true)
    {
        switch (currency)
        {
            case Currency.Gold: Gold += change; break;
            case Currency.Iron: Materials += new Materials(change, 0); break;
            case Currency.Dust: Materials += new Materials(0, change); break;
            case Currency.Scroll: Scrolls += change; break;
            case Currency.AlterationShard: AddShards(ref _alterationShards, Orb.Alteration, change); break;
            case Currency.ChaosShard: AddShards(ref _chaosShards, Orb.Chaos, change); break;
            default: _orbs[(int)Enum.Parse<Orb>(currency.ToString())] += change; break;
        }
        if (notify && currency == Currency.Gold) Rewarded?.Invoke($"{(change < 0 ? "Stored" : "Withdrew")} {Math.Abs(change)} gold");
    }

    private void AddShards(ref int held, Orb orb, int change)
    {
        long total = (long)held + change;
        held = (int)(total % ShardsPerOrb);
        _orbs[(int)orb] += (int)(total / ShardsPerOrb);
    }

    public void TransferSupplies(bool deposit)
    {
        foreach (var currency in Enum.GetValues<Currency>())
            if (currency != Currency.Gold) MoveCurrency(currency, deposit);
    }

    public int AvailableOrbs(Orb orb) => Available(Enum.Parse<Currency>(orb.ToString()));

    public bool ApplyOrb(Orb orb, Gear item, bool atForge = false)
    {
        int index = _items.IndexOf(item);
        if ((index < 0 && !Equipped(item)) || !Crafting.CanApply(item, orb) ||
            (!atForge && Count(orb) == 0) || !Spend((Enum.Parse<Currency>(orb.ToString()), 1)))
            return false;
        var next = Crafting.Reforge(item, orb, Random.Shared);
        Replace(item, next, index);
        return true;
    }
}
