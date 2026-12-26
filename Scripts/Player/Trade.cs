public enum Stock { Refill, Blade, Mail, Charm, Greatsword }

public static class Trade
{
    public static int Price(Stock stock) => stock switch
    {
        Stock.Refill => 3, Stock.Blade => 15, Stock.Mail => 12, Stock.Charm => 10, Stock.Greatsword => 25,
        _ => throw new System.ArgumentOutOfRangeException(nameof(stock))
    };

    public static Gear? Create(Stock stock) => stock switch
    {
        Stock.Greatsword => new("Sun greatsword", GearSlot.Weapon, new(PhysicalDamage: 10), Quality.Magic, twoHanded: true),
        Stock.Blade => new("Sun blade", GearSlot.Weapon, new(PhysicalDamage: 5), Quality.Magic),
        Stock.Mail => new("Dusk mail", GearSlot.Armor, new(Guard: 3), Quality.Magic, attribute: GearAttribute.Int),
        Stock.Charm => new("Swift seal", GearSlot.Charm, new(MoveSpeed: 15), Quality.Magic),
        _ => null
    };

    public static int Value(Gear item) => 2 + 3 * (int)item.Quality;
}
