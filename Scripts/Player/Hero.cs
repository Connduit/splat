using Godot;

public enum Archetype { Warrior, Ranger, Mage }

public sealed record Hero(string Name, Archetype Class, Color Mantle, Difficulty Difficulty = Difficulty.Normal)
{
    public Attributes Stats => Attributes.For(Class);
    public static Hero Default { get; } = new("Rowan", Archetype.Warrior, new Color("bf4651"));
}

public readonly record struct Attributes(int Strength, int Dexterity, int Intelligence)
{
    public int BonusHealth => Strength * 2;
    public int BonusSpeed => Dexterity * 2;
    public int BonusMana => Intelligence * 2;
    public int MaxHealth => 80 + BonusHealth;
    public int MaxMana => 40 + BonusMana;

    public static Attributes For(Archetype role) => role switch
    {
        Archetype.Warrior => new(15, 10, 5),
        Archetype.Ranger => new(10, 15, 5),
        Archetype.Mage => new(5, 10, 15),
        _ => throw new System.ArgumentOutOfRangeException(nameof(role))
    };
}
