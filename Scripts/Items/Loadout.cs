using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Loadout
{
    private readonly Item?[] _bag;
    private readonly Dictionary<GearSlot, Item> _worn = new();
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

    public void Sort() => Array.Sort(_bag, (a, b) =>
        a == b ? 0 : a == null ? 1 : b == null ? -1 :
        a.Quality != b.Quality ? b.Quality.CompareTo(a.Quality) :
        string.CompareOrdinal(a.Definition.Name, b.Definition.Name));

    public bool Salvage(int index, Item expected)
    {
        if (At(index) is not { Starter: false } item || Owned(item) || item != expected) return false;
        _bag[index] = null;
        item.Salvaged = true;
        item.Owner = null;
        Iron += ItemCatalog.Qualities[(int)item.Quality].Salvage;
        return true;
    }

    public bool Switch(Weapon weapon) =>
        Equip(Array.FindIndex(_bag, i => i is { Starter: true } && i.Definition.Weapon == weapon), GearSlot.Main);

    private static bool Fits(Weapon? main, Item off) =>
        main is { TwoHanded: false } && off.Definition.Weapon?.TwoHanded != true &&
        (off.Definition.RequiresMain == null || off.Definition.RequiresMain == main.Category);

    public bool Equip(int index, GearSlot slot)
    {
        if (At(index) is not { } item || !Enum.IsDefined(slot) || (item.Definition.Slots & slot) == 0 ||
            Level < item.Definition.RequiredLevel || (item.Starter && slot != GearSlot.Main)) return false;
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
                _bag[spare] = off;
                _worn.Remove(GearSlot.Off);
            }
        }
        _bag[index] = previous;
        _worn[slot] = item;
        Refresh();
        return true;
    }

    public bool Unequip(GearSlot slot)
    {
        int index = Free;
        if (index < 0 || (slot == GearSlot.Main && Worn(GearSlot.Off) != null) ||
            !_worn.Remove(slot, out var item)) return false;
        _bag[index] = item;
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
