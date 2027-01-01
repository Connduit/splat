using System;
using System.Collections.Generic;
using System.Linq;

public sealed record Recipe(int Gold, int Iron, int Increase, int Limit);
public static class Commerce
{
    public const int RefreshPrice = 15;
    public static readonly Recipe Temper = new(15, 3, 2, 3);
    public static readonly string[] Stock = ["sword", "dagger", "shield", "boots", "ring", "amulet"];
    public static int Price(ItemDefinition d) => 20 + d.Base.Value;
    public static int Offer(Item i) => Price(i.Definition) / 3 + 3 * (int)i.Quality + i.Upgrade * 2;
}

public sealed partial class Loadout
{
    public Hero? Character { get; internal set; }
    private readonly List<Bonus> _temporary = new();
    public GearBonuses Bonuses() => new(_worn.Values, Character, _temporary);
    public void Boost(Bonus bonus)
    {
        if (!InDungeon || _closed) return;
        _temporary.Add(bonus);
        Refresh();
    }

    public bool Transfer(int index, Loadout destination, int slot)
    {
        if (InDungeon || destination.InDungeon || _closed || destination._closed ||
            At(index) is not { Starter: false } item || item.Owner != this ||
            (uint)slot >= destination.Capacity || destination.StackAt(slot)>=0 || destination.At(slot) is { Starter: true }) return false;
        var previous = destination.At(slot);
        item.PendingRecycle=false;
        if (previous!=null) previous.PendingRecycle=false;
        _bag[index] = previous;
        destination._bag[slot] = item;
        item.Owner = destination;
        if (previous != null) previous.Owner = this;
        return true;
    }

    public enum Batch { Sell, Recycle, Stash }

    public (int Count,int Reward) Bulk(Batch action,Loadout stash,bool preview=false, Func<Item,int>? destination=null, Dictionary<int,int>? yields=null)
    {
        if (_closed || InDungeon || stash==this || stash.InDungeon || stash._closed) return default;
        int count=0, reward=0;
        int room = stash.Room;
        int packRoom=Room, stacks=StackMask;
        for (int i=0;i<Capacity;i++)
        {
            if (At(i) is not {} item || Owned(item) || action!=Batch.Stash && (item.Locked || item.Favorite)) continue;
            switch (action)
            {
                case Batch.Sell:
                    if (!preview && !Sell(i,item)) continue;
                    reward += Commerce.Offer(item);
                    break;
                case Batch.Recycle:
                    if (preview && Character!=null)
                    {
                        int added=SalvageStacks(item) & ~stacks;
                        int required=StackCount(added);
                        if (required>packRoom+1) continue;
                        packRoom+=1-required;
                        stacks|=added;
                    }
                    else if (!preview && !Salvage(i,item)) continue;
                    if (yields != null)
                        foreach (var (slot, amount) in SalvageYield(item))
                            yields[slot] = yields.GetValueOrDefault(slot) + amount;
                    reward += ItemCatalog.Qualities[(int)item.Quality].Salvage;
                    break;
                case Batch.Stash:
                    if (count>=room) return (count,0);
                    if (!preview && !Transfer(i,stash,destination?.Invoke(item) ?? stash.Free)) continue;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(action));
            }
            count++;
        }
        return (count,reward);
    }

    private string[] _vendor = Commerce.Stock;
    internal IReadOnlyList<string> Vendor => _vendor;

    internal bool RefreshVendor()
    {
        if (_closed || InDungeon || ShoppingGold<Commerce.RefreshPrice) return false;
        var eligible=ItemCatalog.Items.Where(d=>d.Drops && d.RequiredLevel<=Level).Select(d=>d.Id).ToArray();
        if (eligible.Length<=Commerce.Stock.Length) return false;
        Random.Shared.Shuffle(eligible);
        var next=eligible[..Commerce.Stock.Length];
        if (next.All(_vendor.Contains)) next[0]=eligible[next.Length];
        _vendor=next;
        Spend(0,Commerce.RefreshPrice);
        return true;
    }

    internal long ShoppingGold => ForgeAvailable ? Available(0) : 0;

    public bool Buy(string id)
    {
        if (InDungeon || !_vendor.Contains(id) || Free < 0) return false;
        var d = ItemCatalog.Items.Single(i => i.Id == id);
        int cost = Commerce.Price(d);
        if (Level<d.RequiredLevel || ShoppingGold < cost || !Add(ItemGenerator.Fixed(d))) return false;
        Spend(0,cost);
        return true;
    }

    public bool BuyBack(Stack<Item> sold)
    {
        if (InDungeon || _closed || !sold.TryPeek(out var item) || item.Owner != sold ||
            Free < 0 || ShoppingGold < Commerce.Offer(item)) return false;
        Spend(0,Commerce.Offer(item));
        _bag[Free] = sold.Pop();
        item.Owner = this;
        return true;
    }

    public bool Sell(int index, Item item, Stack<Item>? sold = null)
    {
        if (_closed || InDungeon || item.Starter || item.Locked || item.Favorite || At(index) != item) return false;
        item.PendingRecycle=false;
        _bag[index] = null;
        Gold += Commerce.Offer(item);
        item.Salvaged = sold == null;
        item.Owner = sold;
        sold?.Push(item);
        return true;
    }

    public bool UpgradeItem(int index, Item item)
    {
        var recipe = Commerce.Temper;
        if (_closed || InDungeon || item.Starter || item.Locked || At(index) != item || item.Upgrade >= recipe.Limit ||
            !Funded(item)) return false;
        PayForge(item);
        item.Base = item.Base with { Value = item.Base.Value + recipe.Increase };
        item.Upgrade++;
        return true;
    }
}
