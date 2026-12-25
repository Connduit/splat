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
        Stock.Greatsword => new("Sun greatsword", GearSlot.Weapon, new(Power: 10), Quality.Magic, twoHanded: true),
        Stock.Blade => new("Sun blade", GearSlot.Weapon, new(Power: 5), Quality.Magic, attribute: GearAttribute.Dex),
        Stock.Mail => new("Dusk mail", GearSlot.Armor, new(Guard: 3), Quality.Magic, attribute: GearAttribute.Int),
        Stock.Charm => new("Swift seal", GearSlot.Charm, new(Haste: 15), Quality.Magic),
        _ => null
    };

    public static int Value(Gear item) => 2 + 3 * (int)item.Quality;
    public static int ForgeCost(Gear item) => item.Quality == Quality.Common ? 6 : 12;

    public static Gear Improve(Gear item)
    {
        var stat = item.Rolls.Count == 0 ? GearStat.Fire : GearRoll.FixedStats(item.Bonus)[0].Stat;
        int increase = stat switch
        {
            GearStat.Damage => 2, GearStat.Armor => 1, GearStat.Speed => 5,
            GearStat.Evasion => Gear.EvasionPerPoint, GearStat.Shield => Gear.ShieldPerPoint, _ => 6
        };
        return Gear.FromRolls(item.Name, item.Slot, item.Quality + 1, item.RequiredLevel,
            [.. item.Rolls, GearRoll.Fixed(stat, increase)], item.TwoHanded, item.Attribute ?? GearAttribute.Str, item.Weapon);
    }
}
