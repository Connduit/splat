using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Loadout
{
    private readonly Item?[] _bag;
    private readonly Dictionary<GearSlot, Item> _worn = new();
    public int SetCount(Collection set) => _worn.Values.Where(i=>i.Mark?.Set==set).Select(i=>i.Mark!.Id).Distinct().Count();
    public int Capacity => _bag.Length;
    // Positions only. Balances remain authoritative, including in old saves.
    // Zero is an empty cell, positive entries are currency indices plus one.
    private int[]? _stacks;
    private int[]? StackCells()
    {
        if (Character==null) return null;
        _stacks??=new int[Capacity];
        int present=0;
        for (int i=0;i<Capacity;i++)
        {
            int id=_stacks[i];
            if (id==0) continue;
            if (_bag[i]!=null || id<1 || id>Materials.Length+2 || Currency(id-1)==0 || (present & (1<<id))!=0)
                _stacks[i]=0;
            else present|=1<<id;
        }
        int cell=Capacity-1;
        for (int id=1;id<=Materials.Length+2;id++)
        {
            if ((present & (1<<id))!=0 || Currency(id-1)==0) continue;
            while (cell>=0 && (_bag[cell]!=null || _stacks[cell]!=0)) cell--;
            if (cell<0) break;
            _stacks[cell--]=id;
        }
        return _stacks;
    }
    internal int StackAt(int index) => (uint)index<Capacity ? (StackCells()?[index] ?? 0)-1 : -1;
    private int StackMask
    {
        get
        {
            int mask=0;
            if (Character!=null)
                for (int i=0;i<Materials.Length+2;i++)
                    if (Currency(i)>0) mask|=1<<i;
            return mask;
        }
    }
    private static int StackCount(int mask)=>System.Numerics.BitOperations.PopCount((uint)mask);
    internal int Room
    {
        get
        {
            int room=Capacity-StackCount(StackMask);
            foreach (var item in _bag) if (item!=null) room--;
            return room;
        }
    }
    internal bool FitsStack(int slot) => Character==null || Currency(slot)>0 || Room>0;
    public int Free
    {
        get
        {
            var stacks=StackCells();
            for (int i=0;i<Capacity;i++)
                if (_bag[i]==null && (stacks==null || stacks[i]==0)) return i;
            return -1;
        }
    }
    public int Gold { get; private set; }
    public int Iron { get; private set; }
    public int Level { get; internal set; } = 1;
    public Weapon Main { get; private set; } = Weapon.Sword;
    public event Action<GearBonuses>? Changed;

    public const int PackCapacity = 30;
    public Loadout(int capacity = PackCapacity, bool starters = true)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 2);
        _bag = new Item[capacity];
        if (!starters) { Main = Weapon.Unarmed; return; }
        Item Starter(Weapon weapon) => ItemGenerator.Fixed(ItemCatalog.Items.Single(d => d.Weapon == weapon), true);
        var sword = Starter(Weapon.Sword);
        sword.Owner = this;
        _worn.Add(GearSlot.Main, sword);
        Add(Starter(Weapon.Bow));
        Add(Starter(Weapon.Staff));
    }

    // Separate skill sockets leave the ordered rune sockets available for runewords.
    internal static int SkillCapacity(Item item) => Smithing.Limit(item.Definition);
    internal IEnumerable<Item> Hosts => _worn.OrderBy(p=>p.Key).Select(p=>p.Value).Where(i=>SkillCapacity(i)>0);
    internal Item? Host(string id) => Character!=null && Character.SkillHosts.TryGetValue(id,out var host)
        ? _worn.Values.FirstOrDefault(i=>i.Id==host && SkillCapacity(i)>0) : null;
    internal bool Socketed(string id) => Character is {} h && h.Unlocked.Contains(id) &&
        h.Skills.Contains(id) && Host(id)!=null;
    internal int UsedSockets(Item item,string? except=null,string? replacing=null) =>
        Character is {} h ? h.SkillHosts.Where(p=>p.Value==item.Id && p.Key!=except && p.Key!=replacing)
            .Sum(p=>1+h.Attached(p.Key).Length) : 0;
    internal bool AttachSupport(string id,Support support) =>
        !InDungeon && support!=Support.None && Socketed(id) && Host(id) is {} item &&
        UsedSockets(item)<SkillCapacity(item) && Character!.Attach(id,support);
    internal bool CanSocket(Item item,string id,string? replacing=null) =>
        Character!=null && _worn.ContainsValue(item) &&
        UsedSockets(item,id,replacing)+1+Character.Attached(id).Length<=SkillCapacity(item);
    internal bool BindSkill(int slot,string? id,Item? item=null)
    {
        if (Character is not {} h || InDungeon || (uint)slot>=h.Skills.Length) return false;
        string? old=h.Skills[slot];
        bool swap=id!=null && id!=old && h.Skills.Contains(id);
        if (id!=null)
        {
            string? replacing=swap ? null : old;
            item??=Host(id) ?? Hosts.FirstOrDefault(i=>CanSocket(i,id,replacing));
            if (item==null || !CanSocket(item,id,replacing)) return false;
        }
        if (!h.Assign(slot,id)) return false;
        if (!swap && old!=null && old!=id)
        {
            h.SkillHosts.Remove(old);
            h.Supports.Remove(old);
            if (h.MouseSkill==old) h.MouseSkill=null;
        }
        if (id!=null) h.SkillHosts[id]=item!.Id;
        return true;
    }
    internal void SocketDefaults()
    {
        if (Character is not {} h) return;
        var blocked = Items().Where(i=>SkillCapacity(i)==0).Select(i=>i.Id).ToHashSet();
        foreach (var (id,host) in h.SkillHosts.ToArray())
            if (!h.Skills.Contains(id) || blocked.Contains(host)) h.SkillHosts.Remove(id);
        // Legacy links cost no sockets. Keep active skills first on crowded items.
        foreach (var item in Hosts)
        {
            var ids=h.SkillHosts.Where(p=>p.Value==item.Id).Select(p=>p.Key).ToArray();
            int free=Math.Max(0,SkillCapacity(item)-ids.Length);
            foreach (var id in ids)
            {
                var links=h.Attached(id);
                if (links.Length>free)
                {
                    if (free==0) h.Supports.Remove(id);
                    else h.Supports[id]=links[..free];
                }
                free-=Math.Min(free,links.Length);
            }
        }
        for (int i=0;i<h.Skills.Length;i++)
            if (h.Skills[i] is {} id && !h.SkillHosts.ContainsKey(id)) BindSkill(i,id);
    }

    public Item? At(int index) => (uint)index < Capacity ? _bag[index] : null;
    public Item? Worn(GearSlot slot) => _worn.GetValueOrDefault(slot);
    internal void Collect(int gold, int iron)
    {
        Gold += gold;
        Iron += iron;
    }

    public bool Add(Item item) => Store(item, null);
    internal bool Store(Item item, WorldLoot? source)
    {
        int index = Free;
        if (_closed || index < 0 || item.Owner != source || item.Salvaged) return false;
        item.Owner = this;
        _bag[index] = item;
        return true;
    }

    public bool Move(int from, int to)
    {
        if ((uint)to>=Capacity || (At(from)==null && StackAt(from)<0)) return false;
        if (StackCells() is {} stacks) (stacks[from],stacks[to])=(stacks[to],stacks[from]);
        (_bag[to], _bag[from]) = (_bag[from], _bag[to]);
        return true;
    }

    public void Sort(int start=0,int? count=null) => Array.Sort(_bag,start,count ?? Capacity-start, Comparer<Item?>.Create((a, b) =>
        a == b ? 0 : a == null ? 1 : b == null ? -1 :
        a.Quality != b.Quality ? b.Quality.CompareTo(a.Quality) :
        string.CompareOrdinal(a.Definition.Name, b.Definition.Name)));

    // Currency slots 1 and 2 are dust and iron. Higher material tiers follow iron.
    internal static IEnumerable<(int Slot, int Amount)> SalvageYield(Item item)
    {
        int tier = (int)item.Quality;
        yield return (2, ItemCatalog.Qualities[tier].Salvage);
        if (tier > 0) yield return (tier + 2, 1 + tier / 2);
        if (tier >= (int)Quality.Rare) yield return (1, tier - 1);
        int essence = EssenceTier(item);
        if (essence > 0) yield return (essence + 2, 1);
    }

    internal static string SalvageSummary(Item item) => string.Join("  ·  ",
        SalvageYield(item).Select(drop => $"+{drop.Amount} {Ui.CurrencyNames[drop.Slot]}"));

    private static int SalvageStacks(Item item)
    {
        int stacks = 0;
        foreach (var drop in SalvageYield(item)) stacks |= 1 << drop.Slot;
        return stacks;
    }

    internal bool FitsSalvage(Item item) => Character==null || StackCount(SalvageStacks(item) & ~StackMask)<=Room+1;

    public bool Salvage(int index, Item expected)
    {
        if (_closed || InDungeon || At(index) is not { Starter: false } item || Owned(item) || item.Locked || item.Favorite || item != expected || !FitsSalvage(item)) return false;
        _bag[index] = null;
        item.Salvaged = true;
        Character?.Records.Add("Salvaged");
        item.Owner = null;
        foreach (var (slot, amount) in SalvageYield(item))
        {
            if (slot == 1) Dust += amount;
            else if (slot == 2) Iron += amount;
            else _stock[slot - 2] += amount;
        }
        return true;
    }

    public bool Switch(Weapon weapon) =>
        Equip(Array.FindIndex(_bag, i => i is { Starter: true } && i.Definition.Weapon == weapon), GearSlot.Main);

    internal static bool Fits(Weapon? main, Item off) =>
        (main?.TwoHanded != true || off.Definition.RequiresMain == WeaponCategory.Bow) && off.Definition.Weapon?.TwoHanded != true &&
        (off.Definition.RequiresMain == null || off.Definition.RequiresMain == main?.Category);

    public bool Equip(int index, GearSlot slot, bool preview = false)
    {
        if (At(index) is not { } item || !Enum.IsDefined(slot) || (item.Definition.Slots & slot) == 0 ||
            !item.Definition.Meets(Character) || Level < item.Definition.RequiredLevel || (item.Starter && slot != GearSlot.Main)) return false;
        var weapon = item.Definition.Weapon;
        if (slot == GearSlot.Off && !Fits(Worn(GearSlot.Main)?.Definition.Weapon, item)) return false;
        var previous = Worn(slot);
        if (slot == GearSlot.Main)
        {
            if (weapon == null) return false;
            if (Worn(GearSlot.Off) is { } off && !Fits(weapon, off))
            {
                int spare = Free;
                if (spare < 0) return false;
                if (preview) return true;
                _bag[spare] = off;
                _worn.Remove(GearSlot.Off);
            }
        }
        if (preview) return true;
        _bag[index] = previous;
        item.PendingRecycle=false;
        _worn[slot] = item;
        if (!InDungeon && slot == GearSlot.Main && item.Quality >= Quality.Rare)
            Character?.Unlocked.Add(item.Definition.Id.Split('/')[0] switch
            {
                "bow" => "volley", "staff" => "lance", "dagger" => "step", _ => "earth"
            });
        Refresh();
        return true;
    }

    public bool Unequip(GearSlot slot)
    {
        // Only weapon-specific accessories need to leave with the main hand.
        if (slot==GearSlot.Main && Worn(slot)!=null && Worn(GearSlot.Off) is {} off && !Fits(null, off))
        {
            if (Room<2 || !UnequipTo(GearSlot.Off,Free)) return false;
        }
        return UnequipTo(slot,Free);
    }

    internal bool UnequipTo(GearSlot slot, int index, bool preview=false)
    {
        if (_closed || (uint)index >= Capacity || Worn(slot) is not {} item) return false;
        if (StackAt(index)>=0) return false;
        if (At(index)!=null) return Equip(index,slot,preview);
        if (slot==GearSlot.Main && Worn(GearSlot.Off) is {} off && !Fits(null, off)) return false;
        if (preview) return true;
        _worn.Remove(slot);
        _bag[index] = item;
        Refresh();
        return true;
    }

    internal bool SwapWorn(GearSlot from,GearSlot to,bool preview=false)
    {
        if (_closed || from==to || Worn(from) is not {} source) return false;
        var other = Worn(to);
        static bool Allows(Item? item,GearSlot slot) => item==null ||
            (item.Definition.Slots & slot)!=0 && (!item.Starter || slot==GearSlot.Main);
        if (!Allows(source,to) || !Allows(other,from)) return false;
        Item? After(GearSlot slot) => slot==from ? other : slot==to ? source : Worn(slot);
        if (After(GearSlot.Off) is {} off && !Fits(After(GearSlot.Main)?.Definition.Weapon,off)) return false;
        if (preview) return true;
        _worn[to]=source;
        if (other==null) _worn.Remove(from);
        else _worn[from]=other;
        Refresh();
        return true;
    }

    private void Refresh()
    {
        var item = Worn(GearSlot.Main);
        var weapon = item?.Definition.Weapon ?? Weapon.Unarmed;
        int extra = item?.Base.Value ?? 0;
        var off = Worn(GearSlot.Off);
        int Secondary(int damage) => (damage + off!.Base.Value) * 2 / 5;
        var second = off?.Definition.Weapon;
        Main = weapon with
        {
            MinDamage = weapon.MinDamage + extra + (second == null ? 0 : Secondary(second.MinDamage)),
            MaxDamage = weapon.MaxDamage + extra + (second == null ? 0 : Secondary(second.MaxDamage))
        };
        Changed?.Invoke(Bonuses());
    }
}
