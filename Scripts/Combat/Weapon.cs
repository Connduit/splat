using Godot;

public enum WeaponCategory { Sword, Bow, Staff, Dagger, Unarmed }
public enum AttackBehavior { Arc, Projectile }
public enum Hand { Main, Off }

public sealed record Weapon(string Id, string Name, WeaponCategory Category, int MinDamage,
    int MaxDamage, DamageType Type, float Rate, float Range, AttackBehavior Behavior,
    bool TwoHanded, Hand Slot = Hand.Main, float HalfArc = Mathf.Pi / 3,
    float Speed = 0, float Lifetime = 0, float Blast = 0, int MaxHits = 1)
{
    public const float BasicFactor=.4f;
    public string BasicRange => $"{Mathf.RoundToInt(MinDamage*BasicFactor)}–{Mathf.RoundToInt(MaxDamage*BasicFactor)}";
    public static readonly Weapon Sword = new("sword", "Sword", WeaponCategory.Sword, 14, 20,
        DamageType.Physical, 2.5f, 108, AttackBehavior.Arc, false);
    public static readonly Weapon Dagger = new("dagger", "Fang", WeaponCategory.Dagger, 9, 14,
        DamageType.Physical, 4, 78, AttackBehavior.Arc, false, HalfArc: .75f);
    public static readonly Weapon Unarmed = new("fists", "Fists", WeaponCategory.Unarmed, 1, 3,
        DamageType.Physical, 2, 50, AttackBehavior.Arc, false);
    public static readonly Weapon Bow = new("bow", "Bow", WeaponCategory.Bow, 26, 32,
        DamageType.Physical, 3, 720, AttackBehavior.Projectile, true, Speed: 960, Lifetime: 1);
    public static readonly Weapon Staff = new("staff", "Staff", WeaponCategory.Staff, 31, 40,
        DamageType.Fire, 1.4f, 560, AttackBehavior.Projectile, true, Speed: 460, Lifetime: 1.3f, Blast: 85);
}
