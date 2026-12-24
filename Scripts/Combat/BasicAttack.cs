using Godot;

public sealed record BasicAttack(string Name, string Description, double Cooldown, float Range, float Radius)
{
    public static readonly BasicAttack Sweep = new("Sweep", "Strike all nearby enemies.", .4, 0, 78);
    public static readonly BasicAttack Pierce = new("Piercing Shot", "Shoot through enemies in a line.", .45, 560, 23);
    public static readonly BasicAttack Burst = new("Arcane Burst", "Blast an area at the cursor.", .65, 420, 85);

    public static BasicAttack For(Archetype role) => role switch
    {
        Archetype.Warrior => Sweep,
        Archetype.Ranger => Pierce,
        Archetype.Mage => Burst,
        _ => throw new System.ArgumentOutOfRangeException(nameof(role))
    };

    public Vector2 EndPoint(Player player, Vector2 aim)
    {
        var start = player.GlobalPosition;
        if (this == Sweep) return start;
        var offset = aim - start;
        if (this == Pierce)
            offset = (offset.IsZeroApprox() ? player.Facing : offset.Normalized()) * Range;
        var end = start + offset.LimitLength(Range);
        // Keep the burst origin on the near side of the first wall.
        var hit = player.Trace(start, end);
        return hit.Count == 0 ? end : hit["position"].AsVector2() + hit["normal"].AsVector2();
    }

    public bool Hits(Player player, Vector2 end, Hollow mob)
    {
        var point = mob.GlobalPosition;
        var origin = this == Burst ? end : player.GlobalPosition;
        var closest = this == Pierce
            ? Geometry2D.GetClosestPointToSegment(point, origin, end)
            : origin;
        return closest.DistanceSquaredTo(point) <= Radius * Radius &&
            player.Trace(origin, point).Count == 0;
    }
}
