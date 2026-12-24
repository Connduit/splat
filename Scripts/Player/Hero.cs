using Godot;

public enum Archetype { Warden, Ranger, Mystic }

public sealed record Hero(string Name, Archetype Class, Color Mantle, Difficulty Difficulty = Difficulty.Normal)
{
    public static Hero Default { get; } = new("Rowan", Archetype.Warden, new Color("bf4651"));
}
