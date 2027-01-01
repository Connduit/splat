using System;
using System.Collections.Generic;
using System.Linq;

public enum ExitReason { Extracted, Completed, Death, Abandoned }
public sealed record RewardResult(Guid RunId, ExitReason Reason, IReadOnlyList<Item> Extracted,
    IReadOnlyList<Item> Protected, IReadOnlyList<Item> Lost, int Gold, int Iron, int LostGold, int LostIron)
{
    internal IReadOnlyDictionary<int,int> StockFinds { get; init; } = new Dictionary<int,int>();
    internal IReadOnlyDictionary<GearSlot,Guid>? Equipped { get; init; }
    internal Guid? MerchantPrize { get; init; }
    internal Guid[]? SecureIds { get; init; }
    internal bool Retained => Reason is ExitReason.Completed or ExitReason.Extracted;
}

// Session storage. Only one exploration loadout may borrow from it at a time.
public sealed class SessionVault
{
    private readonly List<Item> _items = new();
    private Loadout? _active;
    public int Count => _items.Count;
    public int Gold { get; private set; }
    public int Iron { get; private set; }

    public bool Rotate(Loadout gear, int index)
    {
        if (gear != _active || _items.Count == 0) return false;
        var incoming = _items[0];
        if (gear.Exchange(index, incoming, this) is not { } outgoing) return false;
        _items.RemoveAt(0);
        _items.Add(outgoing);
        return true;
    }

    public void Begin(Loadout gear, int slots)
    {
        if (_active != null || gear.InDungeon) throw new InvalidOperationException("Active expedition");
        gear.Begin(slots);
        _active = gear;
        // Keep room for finds. Never truncate overflow.
        while (_items.Count > 0 && gear.Free >= 0 && gear.Free < gear.Capacity / 2)
        {
            var item = _items[^1];
            _items.RemoveAt(_items.Count - 1);
            gear.Borrow(item, this);
        }
    }

    public RewardResult? Finish(Guid id, Loadout gear, ExitReason reason)
    {
        if (gear != _active) return null;
        _active = null;
        var result = gear.Settle(id, reason, this, _items);
        Gold += result.Gold;
        Iron += result.Iron;
        return result;
    }
}

public sealed partial class Loadout
{
    private readonly HashSet<Item> _owned = new();
    private readonly List<Item> _secure = new();
    // The expedition copy can already contain owned materials and orbs. Settle only new finds.
    private readonly Dictionary<int,int> _stockFinds=new();
    internal bool CollectStock(int tier,bool prize=false)
    {
        if (tier<1 || tier>=Materials.Length || (!InDungeon && Character!=null) || _closed ||
            (!prize && !FitsStack(tier+2)) || _stock[tier]>=CurrencyLimit(tier+2))
            return false;
        _stock[tier]++;
        _stockFinds[tier]=_stockFinds.GetValueOrDefault(tier)+1;
        return true;
    }

    internal void RetainStock(int tier,int count) => _stock[tier]+=count;

    private Item? _prize;
    internal void Award(Item item)
    {
        // Arena victory pauses immediately. The Merchant holds this prize until claimed.
        if (_prize != null || item.Owner != null || !InDungeon) throw new InvalidOperationException();
        item.Owner = this;
        _prize = item;
    }
    private bool _closed;
    public int SecureCapacity { get; private set; } = 1;
    public bool InDungeon { get; private set; }
    public IReadOnlyList<Item> Secure => _secure.AsReadOnly();
    public bool Owned(Item item) => item.Starter || _owned.Contains(item);
    public int RiskCount => Carried().Count(i => !Owned(i));
    internal IEnumerable<Item> Items() => Carried().Concat(_secure);
    private IEnumerable<Item> Carried() => _bag.OfType<Item>().Concat(_worn.Values);

    internal void Begin(int slots)
    {
        SecureCapacity = Math.Max(1, slots);
        InDungeon = true;
        _owned.UnionWith(Items());
    }

    internal void Borrow(Item item, SessionVault vault)
    {
        if (item.Owner != vault || Free < 0) throw new InvalidOperationException();
        item.Owner = this;
        _owned.Add(item);
        _bag[Free] = item;
    }

    internal Item? Exchange(int index, Item incoming, SessionVault vault)
    {
        if (incoming.Owner != vault || At(index) is not { Starter: false } item || !_owned.Remove(item))
            return null;
        item.Owner = vault;
        incoming.Owner = this;
        _owned.Add(incoming);
        _bag[index] = incoming;
        return item;
    }

    internal bool CanProtect(int index) => InDungeon && !_closed && _secure.Count<SecureCapacity &&
        At(index) is {} item && !Owned(item) && (item.Definition.Category & ItemCategory.Equipment)!=0;

    public bool Protect(int index)
    {
        if (!CanProtect(index)) return false;
        var item=At(index)!;
        _bag[index] = null;
        _secure.Add(item);
        return true;
    }

    public bool Release(int index)
    {
        if ((uint)index >= _secure.Count || Free < 0) return false;
        _bag[Free] = _secure[index];
        _secure.RemoveAt(index);
        return true;
    }

    // Keep the permanent instance when an existing secure item is released during a run.
    internal Item[] RestoreSecure(Guid[]? slots, Item[] finds)
    {
        if (slots == null) return finds;
        var released = _secure.Where(i => !slots.Contains(i.Id)).ToArray();
        foreach (var item in released) item.Owner = null;
        var held = _secure.Concat(finds).Where(i => slots.Contains(i.Id)).ToDictionary(i => i.Id);
        _secure.Clear();
        foreach (var id in slots)
        {
            held[id].Owner = this;
            _secure.Add(held[id]);
        }
        return released.Concat(finds.Where(i => !held.ContainsKey(i.Id))).ToArray();
    }

    // Reconcile the run's item IDs with the permanent instances. Never import temporary stats.
    internal Item[] RestoreEquipment(RewardResult result,Item[] finds)
    {
        if (result.Equipped==null) return finds;
        var available=Items().Concat(finds).ToDictionary(i=>i.Id);
        var desired=new Dictionary<GearSlot,Item>();
        foreach (var (slot,id) in result.Equipped)
        {
            if (!available.TryGetValue(id,out var item))
            {
                // A lost drop must not displace an owned item on death.
                if (Worn(slot) is {} prior && !result.Equipped.Values.Contains(prior.Id)) desired[slot]=prior;
                continue;
            }
            if (!Enum.IsDefined(slot) || (item.Definition.Slots & slot)==0 || desired.ContainsValue(item) ||
                item.Starter && slot!=GearSlot.Main) return finds;
            desired[slot]=item;
        }
        if (desired.TryGetValue(GearSlot.Off,out var off) &&
            !Fits(desired.GetValueOrDefault(GearSlot.Main)?.Definition.Weapon,off)) desired.Remove(GearSlot.Off);
        var displaced=_worn.Values.Where(i=>!desired.ContainsValue(i)).ToArray();
        for (int i=0;i<_bag.Length;i++)
            if (_bag[i] is {} item && desired.ContainsValue(item)) _bag[i]=null;
        _worn.Clear();
        foreach (var (slot,item) in desired)
        {
            item.Owner=this;
            item.PendingRecycle=false;
            _worn.Add(slot,item);
        }
        foreach (var item in displaced) item.Owner=null;
        Refresh();
        return displaced.Concat(finds.Where(i=>!desired.ContainsValue(i))).ToArray();
    }

    internal RewardResult Settle(Guid id, ExitReason reason, SessionVault vault, List<Item> storage)
    {
        bool success = reason is ExitReason.Completed or ExitReason.Extracted;
        var risk = Carried().Append(_prize).OfType<Item>().Where(i => !Owned(i)).ToArray();
        var safe = _secure.Where(i => !Owned(i)).ToArray();
        foreach (var item in Carried().Append(_prize).OfType<Item>().Concat(safe))
        {
            if (item.Starter || !(success || Owned(item) || _secure.Contains(item))) continue;
            item.Owner = vault;
            storage.Add(item);
        }
        var result = new RewardResult(id, reason, success ? risk : [], safe, success ? [] : risk,
            success ? Gold : 0, success ? Iron : 0, success ? 0 : Gold, success ? 0 : Iron)
            { MerchantPrize=success ? _prize?.Id : null, SecureIds=_secure.Select(i=>i.Id).ToArray(),
              StockFinds=new Dictionary<int,int>(_stockFinds), Equipped=_worn.ToDictionary(p=>p.Key,p=>p.Value.Id) };
        foreach (var (tier,count) in _stockFinds) _stock[tier]-=count;
        _stockFinds.Clear();
        _prize = null;
        _closed = true;
        Array.Clear(_bag);
        _temporary.Clear();
        _owned.Clear();
        _worn.Clear();
        _secure.Clear();
        Gold = Iron = 0;
        Refresh();
        return result;
    }
}
