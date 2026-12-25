using Godot;

public enum Archetype { Warrior, Ranger, Mage }

public sealed record Hero(string Name, Archetype Class, Color Mantle, Difficulty Difficulty = Difficulty.Normal)
{
    public Attributes Stats => Attributes.For(Class);
    public static Hero Default { get; } = new("Rowan", Archetype.Warrior, new Color("bf4651"));
}

public readonly record struct Attributes(int Strength, int Dexterity, int Intelligence)
{
    public int Points(GearAttribute attribute) => attribute switch
    {
        GearAttribute.Str => Strength,
        GearAttribute.Dex => Dexterity,
        GearAttribute.Int => Intelligence,
        _ => throw new System.ArgumentOutOfRangeException(nameof(attribute))
    };

    public int BonusHealth => Strength / 2;
    public int MeleePercent => Strength / 5;
    public int ActionSpeed => Dexterity / 10 * 2;
    public int EvasionPercent => Dexterity / 5;
    public int ShieldPercent => Intelligence / 10;
    public int Accuracy => 100;
    public int Evasion(int gear) => (100 + gear) * (100 + EvasionPercent) / 100;
    public int MaxShieldTenths => 200 * (100 + ShieldPercent) / 100;
    public double MissChance => 10.0 / (Accuracy + 10);
    public int BonusMana => Intelligence / 2;
    public int MaxHealth => 80 + BonusHealth;
    public int MaxMana => 40 + BonusMana;

    public static Attributes For(Archetype role) => role switch
    {
        Archetype.Warrior => new(15, 5, 5),
        Archetype.Ranger => new(5, 15, 5),
        Archetype.Mage => new(5, 5, 15),
        _ => throw new System.ArgumentOutOfRangeException(nameof(role))
    };
}
