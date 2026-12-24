using Godot;

public enum GuardianAttack { Bell, Surge, Pyre }

public readonly record struct WarningZone(Vector2 Start, Vector2 End, float Radius)
{
    public bool Contains(Vector2 point)
    {
        var closest = Start == End ? Start : Geometry2D.GetClosestPointToSegment(point, Start, End);
        return closest.DistanceSquaredTo(point) <= Radius * Radius;
    }

    public static WarningZone[] Pattern(GuardianAttack attack, Vector2 target)
    {
        var direction = target.IsZeroApprox() ? Vector2.Down : target.Normalized();
        var flank = direction.Orthogonal() * 124;
        return attack switch
        {
            GuardianAttack.Bell => [new(Vector2.Zero, Vector2.Zero, 142)],
            GuardianAttack.Surge => [new(Vector2.Zero, direction * 400, 48)],
            GuardianAttack.Pyre => [new(target, target, 64), new(target + flank, target + flank, 64),
                new(target - flank, target - flank, 64)],
            _ => throw new System.ArgumentOutOfRangeException(nameof(attack))
        };
    }
}
