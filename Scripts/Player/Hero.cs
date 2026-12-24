using Godot;

public enum Archetype { Warrior, Ranger, Mage }

public sealed record Hero(string Name, Archetype Class, Color Mantle, Difficulty Difficulty = Difficulty.Normal)
{
    public static Hero Default { get; } = new("Rowan", Archetype.Warrior, new Color("bf4651"));
}
