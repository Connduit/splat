using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Loadout
{
    private readonly Item?[] _bag;
    private readonly Dictionary<GearSlot, Item> _worn = new();
    public int SetCount(Collection set) => _worn.Values.Where(i=>i.Mark?.Set==set).Select(i=>i.Mark!.Id).Distinct().Count();
    public int Capacity => _bag.Length;
    public int Free => Array.IndexOf(_bag, null);
    public int Gold { get; private set; }
    public int Iron { get; private set; }
    public int Level { get; internal set; } = 1;
    public Weapon Main { get; private set; } = Weapon.Sword;
    public event Action<GearBonuses>? Changed;

    public Loadout(int capacity = 20, bool starters = true)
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
        if (At(from) == null || (uint)to >= Capacity) return false;
        (_bag[to], _bag[from]) = (_bag[from], _bag[to]);
        return true;
    }

    public void Sort(int start=0,int? count=null) => Array.Sort(_bag,start,count ?? Capacity-start, Comparer<Item?>.Create((a, b) =>
        a == b ? 0 : a == null ? 1 : b == null ? -1 :
        a.Quality != b.Quality ? b.Quality.CompareTo(a.Quality) :
        string.CompareOrdinal(a.Definition.Name, b.Definition.Name)));

    public bool Salvage(int index, Item expected)
    {
        if (_closed || InDungeon || At(index) is not { Starter: false } item || Owned(item) || item.Locked || item.Favorite || item != expected) return false;
        _bag[index] = null;
        item.Salvaged = true;
        Character?.Records.Add("Salvaged");
        item.Owner = null;
        int tier=YieldTier(item);
        if (tier>0) _stock[tier]++;
        if (EssenceTier(item) is int essence && essence>0) _stock[essence]++;
        if (item.Quality>=Quality.Rare) Dust++;
        Iron += ItemCatalog.Qualities[(int)item.Quality].Salvage;
        return true;
    }

    public bool Switch(Weapon weapon) =>
        Equip(Array.FindIndex(_bag, i => i is { Starter: true } && i.Definition.Weapon == weapon), GearSlot.Main);

    internal static bool Fits(Weapon? main, Item off) =>
        main != null && (!main.TwoHanded || off.Definition.RequiresMain == WeaponCategory.Bow) && off.Definition.Weapon?.TwoHanded != true &&
        (off.Definition.RequiresMain == null || off.Definition.RequiresMain == main.Category);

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

    public bool Unequip(GearSlot slot) => UnequipTo(slot,Free);

    internal bool UnequipTo(GearSlot slot, int index, bool preview=false)
    {
        if (_closed || (uint)index >= Capacity || Worn(slot) is not {} item) return false;
        if (At(index)!=null) return Equip(index,slot,preview);
        if (slot==GearSlot.Main && Worn(GearSlot.Off)!=null) return false;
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
