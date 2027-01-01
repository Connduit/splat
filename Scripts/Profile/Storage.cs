using System;
using System.Collections.Generic;
using System.Linq;

public sealed class VaultTab
{
    public string Name { get; set; } = "General";
    public int Ink { get; set; }
    public ItemCategory? Affinity { get; set; }
    internal static readonly string[] Colors = ["edcf94","94ddca","9ec5fa","dbaafa","ffab95"];
}

public sealed partial class Profile
{
    public List<VaultTab> Tabs { get; private set; } = new();
    private void PrepareTabs(List<VaultTab>? tabs)
    {
        Tabs=tabs ?? new();
        while (Tabs.Count*20<Stash.Capacity) Tabs.Add(new(){Name="Vault "+(Tabs.Count+1)});
        if (Tabs.Count!=(Stash.Capacity+19)/20 || Tabs.Any(t=>t==null || string.IsNullOrWhiteSpace(t.Name) ||
            t.Name.Length>14 || (uint)t.Ink>=VaultTab.Colors.Length || t.Affinity is {} a && !Enum.IsDefined(a)))
            throw new System.IO.InvalidDataException("Invalid stash tabs");
    }

    internal int Destination(Item item,int page)
    {
        // Prefer matching tabs, then the selected tab, then other free space.
        foreach (int i in Enumerable.Range(0,Tabs.Count).OrderBy(i=>
            Tabs[i].Affinity==item.Definition.Category ? 0 : i==page ? 1 : 2))
        {
            int free=Stash.EmptySlot(i);
            if (free>=0) return free;
        }
        return -1;
    }

    // Legacy packs and guaranteed rewards may have more balances than empty cells.
    // Bank whole unplaced stacks only. If the vault is capped, retain the balance.
    private void BankExcess(Loadout pack)
    {
        if (pack.Room>=0) return;
        var placed=Enumerable.Range(0,pack.Capacity).Select(pack.StackAt).ToHashSet();
        for (int i=0;i<Loadout.Materials.Length+2 && pack.Room<0;i++)
        {
            int count=pack.Currency(i);
            if (count==0 || placed.Contains(i)) continue;
            if (i<2) pack.SendCoins(Stash,i,count);
            else pack.SendStock(Stash,i-2,count);
        }
    }

    internal (int Items, int Stacks) DepositAll(int page, bool preview=false)
    {
        if (Running || !HasCharacters) return default;
        int items = Pack.Bulk(Loadout.Batch.Stash, Stash, preview, item => Destination(item, page)).Count;
        return (items, MoveAllCurrency(true, preview:preview));
    }

    internal int MoveAllCurrency(bool deposit,bool materialsOnly=false,bool preview=false)
    {
        if (Running || !HasCharacters) return 0;
        var source=deposit ? Pack : Stash;
        var target=deposit ? Stash : Pack;
        int stacks=0, room=target.Room;
        for (int slot=materialsOnly ? 2 : 0;slot<Loadout.Materials.Length+2;slot++)
        {
            int amount=Math.Min(source.Currency(slot),Loadout.CurrencyLimit(slot)-target.Currency(slot));
            if (amount<=0) continue;
            if (!deposit && target.Currency(slot)==0 && room--<=0) continue;
            if (preview || MoveCurrency(slot,amount,deposit)) stacks++;
        }
        return stacks;
    }

    internal bool MoveCurrency(int slot,int amount,bool deposit)
    {
        if (slot>=2) return MoveStock(slot-2,amount,deposit);
        if (slot<0 || Running || !HasCharacters) return false;
        return deposit ? Pack.SendCoins(Stash,slot,amount) : Stash.SendCoins(Pack,slot,amount);
    }

    internal bool MoveStock(int tier,int amount,bool deposit)
    {
        if (Running || !HasCharacters || amount<=0 || (uint)tier>=Loadout.Materials.Length) return false;
        return deposit ? Pack.SendStock(Stash,tier,amount) : Stash.SendStock(Pack,tier,amount);
    }
}

public sealed partial class Loadout
{
    internal int EmptySlot(int tab) => Array.IndexOf(_bag,null,tab*20,Math.Min(20,Capacity-tab*20));
    // Slot zero of the serialized crafting stock is unused on characters (iron is a separate balance).
    internal int Stock(int tier) => tier==0 && Character!=null ? Iron : _stock[tier];
    // Seven full legacy reagent stacks must still fit in the merged catalyst stack.
    internal static int CurrencyLimit(int slot) => slot==CatalystTier+2 ? 700000000 : 100000000;
    internal int Currency(int slot) => slot switch { 0=>Gold, 1=>Dust, _=>Stock(slot-2) };
    internal bool SendCoins(Loadout to,int slot,int amount)
    {
        if (slot is <0 or >1 || !to.FitsStack(slot) || _closed || InDungeon || to.InDungeon || to._closed || to==this ||
            amount<=0 || Currency(slot)<amount || to.Currency(slot)>100000000-amount) return false;
        if (slot==0) { Gold-=amount; to.Gold+=amount; }
        else { Dust-=amount; to.Dust+=amount; }
        return true;
    }

    internal bool SendStock(Loadout to,int tier,int amount)
    {
        if (_closed || InDungeon || to.InDungeon || to._closed || to==this || amount<=0 ||
            !to.FitsStack(tier+2) || Stock(tier)<amount || to.Stock(tier)>CurrencyLimit(tier+2)-amount) return false;
        if (tier==0 && Character!=null) Iron-=amount;
        else _stock[tier]-=amount;
        if (tier==0 && to.Character!=null) to.Iron+=amount;
        else to._stock[tier]+=amount;
        return true;
    }
    internal bool Brew()
    {
        if (_closed || InDungeon || Gold<20 || Character is not { Tonic:false }) return false;
        Gold-=20;
        Character.Tonic=true;
        return true;
    }
    internal bool TryTonic(Combatant body)
    {
        if (!InDungeon || _closed || Character is not { Tonic:true } || body.Dead || body.Health>=body.Maximum*.35f) return false;
        Character.Tonic=false;
        body.Heal(Math.Max(1,body.Maximum/5));
        return true;
    }

    internal bool Refine()
    {
        if (_closed || InDungeon || Iron<5 || (Iron>5 && !FitsStack(3)) || _stock[1]>=100000000) return false;
        Iron-=5;
        _stock[1]++;
        return true;
    }
}
