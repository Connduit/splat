using Godot;

public enum WeaponCategory { Sword, Bow, Staff }
public enum AttackBehavior { Arc, Projectile }
public enum Hand { Main, Off }

public sealed record Weapon(string Id, string Name, WeaponCategory Category, int MinDamage,
    int MaxDamage, DamageType Type, float Rate, float Range, AttackBehavior Behavior,
    bool TwoHanded, Hand Slot = Hand.Main, float HalfArc = Mathf.Pi / 3,
    float Speed = 0, float Lifetime = 0, float Blast = 0, int MaxHits = 1)
{
    public static readonly Weapon Sword = new("sword", "Sword", WeaponCategory.Sword, 14, 20,
        DamageType.Physical, 2.5f, 108, AttackBehavior.Arc, false);
    public static readonly Weapon Bow = new("bow", "Bow", WeaponCategory.Bow, 26, 32,
        DamageType.Physical, 3, 720, AttackBehavior.Projectile, true, Speed: 960, Lifetime: 1);
    public static readonly Weapon Staff = new("staff", "Staff", WeaponCategory.Staff, 31, 40,
        DamageType.Fire, 1.4f, 560, AttackBehavior.Projectile, true, Speed: 460, Lifetime: 1.3f, Blast: 85);
}

public sealed class Loadout
{
    public Weapon Main { get; private set; } = Weapon.Sword;
    public Weapon? Off { get; private set; }

    public bool Equip(Weapon weapon)
    {
        if (weapon.Slot == Hand.Off)
        {
            if (Main.TwoHanded || weapon.TwoHanded) return false;
            Off = weapon;
        }
        else
        {
            Main = weapon;
            if (weapon.TwoHanded) Off = null;
        }
        return true;
    }
}
