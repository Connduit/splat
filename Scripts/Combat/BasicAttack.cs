using Godot;

public enum DamageType { MeleePhysical, RangedPhysical, Spell }

public sealed record BasicAttack(DamageType Type, string Name, string Description, double Cooldown, float Range, float Radius)
{
    public static readonly BasicAttack Sweep = new(DamageType.MeleePhysical, "Sweep", "Melee physical · nearby foes.", .4, 0, 78);
    public static readonly BasicAttack Pierce = new(DamageType.RangedPhysical, "Piercing Shot", "Bow · physical piercing arrow.", .45, 560, 23);
    public static readonly BasicAttack Burst = new(DamageType.Spell, "Arcane Burst", "Wand · magic blast at cursor.", .65, 420, 85);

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
