public enum Stock { Potion, Blade, Mail, Charm }

public static class Trade
{
    public static int Price(Stock stock) => stock switch
    {
        Stock.Potion => 3, Stock.Blade => 15, Stock.Mail => 12, Stock.Charm => 10,
        _ => throw new System.ArgumentOutOfRangeException(nameof(stock))
    };

    public static Gear? Create(Stock stock) => stock switch
    {
        Stock.Blade => new("Sun blade", GearSlot.Weapon, new(Power: 5), Quality.Magic),
        Stock.Mail => new("Dusk mail", GearSlot.Armor, new(Guard: 3), Quality.Magic),
        Stock.Charm => new("Swift seal", GearSlot.Charm, new(Haste: 15), Quality.Magic),
        _ => null
    };

    public static int Value(Gear item) => 2 + 3 * (int)item.Quality;
    public static int ForgeCost(Gear item) => item.Quality == Quality.Common ? 6 : 12;

    public static Gear Improve(Gear item)
    {
        var b = item.Bonus;
        var improved = b.Power > 0 ? b with { Power = b.Power + 2 } :
            b.Guard > 0 ? b with { Guard = b.Guard + 1 } : b.Haste > 0 ? b with { Haste = b.Haste + 5 } :
            b.Fire > 0 ? b with { Fire = b.Fire + 6 } :
            b.Lightning > 0 ? b with { Lightning = b.Lightning + 6 } :
            b.Cold > 0 ? b with { Cold = b.Cold + 6 } : b with { Chaos = b.Chaos + 6 };
        return new(item.Name, item.Slot, improved, item.Quality + 1, item.RequiredLevel);
    }
}
