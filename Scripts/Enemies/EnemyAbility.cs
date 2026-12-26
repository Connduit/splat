using Godot;

// Keep the first three IDs stable for saved guardian fights.
public enum EnemyAbility { Bell, Surge, Pyre, Mortar, Bolt, IceRing, Miasma, MendPack }

public static class HollowPacks
{
    public static IncomingDamage DamageType(EnemyAbility? attack) => attack switch
    {
        EnemyAbility.Bell or EnemyAbility.IceRing => IncomingDamage.Cold,
        EnemyAbility.Surge or EnemyAbility.Bolt => IncomingDamage.Lightning,
        EnemyAbility.Pyre or EnemyAbility.Mortar => IncomingDamage.Fire,
        EnemyAbility.Miasma => IncomingDamage.Chaos,
        _ => IncomingDamage.Physical
    };

    private static readonly EnemyAbility[] Roles =
        [EnemyAbility.Mortar, EnemyAbility.Bolt, EnemyAbility.IceRing, EnemyAbility.Miasma, EnemyAbility.MendPack];

    public static EnemyAbility? Specialist(int wave, int index)
    {
        int spacing = wave < 7 ? 4 : 3;
        if (wave < 2 || index % spacing != 1) return null;
        int unlocked = Mathf.Min(wave - 1, Roles.Length);
        return Roles[(index / spacing + wave - 2) % unlocked];
    }
}

public readonly record struct WarningZone(Vector2 Start, Vector2 End, float Radius, float InnerRadius = 0)
{
    public bool Contains(Vector2 point)
    {
        var closest = Start == End ? Start : Geometry2D.GetClosestPointToSegment(point, Start, End);
        float distance = closest.DistanceSquaredTo(point);
        return distance >= InnerRadius * InnerRadius && distance <= Radius * Radius;
    }

    public static WarningZone[] Pattern(EnemyAbility attack, Vector2 target)
    {
        var direction = target.IsZeroApprox() ? Vector2.Down : target.Normalized();
        var flank = direction.Orthogonal() * 124;
        return attack switch
        {
            EnemyAbility.Mortar => [new(target, target, 58)],
            EnemyAbility.Bolt => [new(Vector2.Zero, direction * 360, 22)],
            EnemyAbility.IceRing => [new(Vector2.Zero, Vector2.Zero, 168, 62)],
            EnemyAbility.Miasma => [new(target, target, 70)],
            EnemyAbility.MendPack => [new(Vector2.Zero, Vector2.Zero, 170)],
            EnemyAbility.Bell => [new(Vector2.Zero, Vector2.Zero, 142)],
            EnemyAbility.Surge => [new(Vector2.Zero, direction * 400, 48)],
            EnemyAbility.Pyre => [new(target, target, 64), new(target + flank, target + flank, 64),
                new(target - flank, target - flank, 64)],
            _ => throw new System.ArgumentOutOfRangeException(nameof(attack))
        };
    }
}
