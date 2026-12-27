using Godot;

public enum DamageType { MeleePhysical, RangedPhysical, Spell }

public sealed record BasicAttack(DamageType Type, string Name, string Description, double Cooldown, float Range, float Radius)
{
    public static readonly BasicAttack Swing = new(DamageType.MeleePhysical, "Swing", "Melee physical · one foe in front.", .4, 78, 78);
    public static readonly BasicAttack Arrow = new(DamageType.RangedPhysical, "Bow Shot", "Physical arrow · hits the first enemy.", .45, 560, 23);
    public static readonly BasicAttack Pierce = new(DamageType.RangedPhysical, "Piercing Shot", "Bow · physical piercing arrow.", .45, 560, 23);
    public static readonly BasicAttack Bolt = new(DamageType.Spell, "Arcane Bolt", "Wand · hits the first enemy in its path.", .65, 420, 18);
    public static readonly BasicAttack Burst = new(DamageType.Spell, "Arcane Burst", "Wand · magic blast at cursor.", .65, 420, 85);

    public static readonly BasicAttack Frostbolt = Pierce with { Name = "Frostbolt", Type = DamageType.Spell, Radius = 16 };
    public static readonly BasicAttack Rain = Burst with { Name = "Rain of Arrows", Type = DamageType.RangedPhysical, Range = 500, Radius = 120 };
    public static readonly BasicAttack Cleave = Swing with { Name = "Cleave", Range = 108, Radius = 108 };
    public static readonly BasicAttack Stab = Swing with { Name = "Stab", Range = 88, Radius = 16 };
    public const float HalfArc = Mathf.Pi / 3;
    public bool Line => this == Arrow || this == Bolt || this == Pierce || this == Frostbolt || this == Stab;

    public static BasicAttack For(Archetype role) => role switch
    {
        Archetype.Warrior => Swing,
        Archetype.Ranger => Arrow,
        Archetype.Mage => Bolt,
        _ => throw new System.ArgumentOutOfRangeException(nameof(role))
    };

    public Vector2 EndPoint(Player player, Vector2 aim)
    {
        var start = player.GlobalPosition;
        var offset = aim - start;
        if (Line || this == Swing || this == Cleave)
            offset = (offset.IsZeroApprox() ? player.Facing : offset.Normalized()) * Range;
        var end = start + offset.LimitLength(Range);
        // Keep the burst origin on the near side of the first wall.
        var hit = player.Trace(start, end);
        return hit.Count == 0 ? end : hit["position"].AsVector2() + hit["normal"].AsVector2();
    }

    public bool Hits(Player player, Vector2 end, Hollow mob)
    {
        var point = mob.GlobalPosition;
        var origin = this == Burst || this == Rain ? end : player.GlobalPosition;
        if (this == Cleave && Mathf.Abs((end - origin).AngleTo(point - origin)) > HalfArc) return false;
        return ContainsPoint(origin, end, point) && player.Trace(origin, point).Count == 0;
    }

    public bool ContainsPoint(Vector2 origin, Vector2 end, Vector2 point)
    {
        if (this == Swing && Mathf.Abs((end - origin).AngleTo(point - origin)) > HalfArc) return false;
        if ((this == Stab || this == Arrow || this == Bolt) && (point - origin).Dot(end - origin) < 0) return false;
        var closest = Line
            ? Geometry2D.GetClosestPointToSegment(point, origin, end)
            : origin;
        return closest.DistanceSquaredTo(point) <= Radius * Radius;
    }
}
