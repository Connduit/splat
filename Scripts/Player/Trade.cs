using System;
using System.Collections.Generic;
using System.Linq;

public enum TradeGroup { Weapons, Armor, Accessories, Flasks, Trinkets }

public sealed record Stock(GearSlot Slot, GearAttribute Attribute = GearAttribute.Str,
    WeaponType? Weapon = null, bool TwoHanded = false, FlaskKind Flask = FlaskKind.Hybrid, bool Active = false)
{
    public static readonly Stock Blade = new(GearSlot.Weapon, Weapon: WeaponType.Sword);
    public static readonly Stock Greatsword = Blade with { TwoHanded = true };
    public static readonly Stock Charm = new(GearSlot.Charm);

    public string Id => this == Blade ? "Blade" : Slot switch
    {
        GearSlot.Trinket when Active => $"Active{Attribute}",
        GearSlot.Weapon => $"{Weapon}{(TwoHanded ? "2H" : "1H")}",
        GearSlot.Flask => $"{Flask}Flask",
        _ => $"{Attribute}{Slot}"
    };

    public static Stock FromGear(Gear item) => Crafting.Base(item.Slot) switch
    {
        GearSlot.Weapon => new(GearSlot.Weapon, Weapon: item.Weapon, TwoHanded: item.TwoHanded),
        GearSlot.Flask => new(GearSlot.Flask, Flask: item.Flask),
        var slot => new(slot, item.Attribute ?? GearAttribute.Str, Active: item.ActiveTrinket)
    };

    public int Price => Slot switch
    {
        GearSlot.Trinket when Active => 45,
        GearSlot.Weapon => TwoHanded ? 25 : 15,
        GearSlot.Flask or GearSlot.Charm or GearSlot.Belt or GearSlot.Ring => 10,
        _ => 12
    };

    public Gear Preview(int level)
    {
        string name = Active ? Crafting.RelicName(Attribute) : Weapon is WeaponType type ? Crafting.WeaponName(type, TwoHanded) :
            Slot == GearSlot.Flask ? $"{Flask} flask" : Crafting.Name(Slot, Attribute);
        return new Gear(name, Slot, new Bonus(), requiredLevel: level, twoHanded: TwoHanded,
            attribute: Attribute, weapon: Weapon) { Flask = Flask, ActiveTrinket = Active };
    }

    public Gear Roll(int level, Random random)
    {
        var quality = random.Next(5) == 0 ? Quality.Rare : Quality.Magic;
        return Crafting.Roll(Slot, quality, random, level, TwoHanded, Attribute, Weapon, Flask, Active);
    }
}

public static class Trade
{
    private static IEnumerable<Stock> Variants(params GearSlot[] slots) =>
        from slot in slots from stat in Enum.GetValues<GearAttribute>() select new Stock(slot, stat);

    public static readonly Dictionary<TradeGroup, Stock[]> Catalog = new()
    {
        [TradeGroup.Weapons] = [.. Weapons.OneHand.Select(type => new Stock(GearSlot.Weapon, Weapon: type)),
            .. Weapons.TwoHands.Select(type => new Stock(GearSlot.Weapon, Weapon: type, TwoHanded: true))],
        [TradeGroup.Armor] = [.. Variants(GearSlot.Armor, GearSlot.Helmet, GearSlot.Gloves, GearSlot.Boots)],
        [TradeGroup.Accessories] = [.. Variants(GearSlot.Offhand, GearSlot.Charm, GearSlot.Ring, GearSlot.Belt)],
        [TradeGroup.Trinkets] = [.. Variants(GearSlot.Trinket), .. Variants(GearSlot.Trinket).Select(s => s with { Active = true })],
        [TradeGroup.Flasks] = [.. Enum.GetValues<FlaskKind>().Select(kind => new Stock(GearSlot.Flask, Flask: kind))]
    };

    public static int Value(Gear item) => 2 + 3 * (int)item.Quality;
}
