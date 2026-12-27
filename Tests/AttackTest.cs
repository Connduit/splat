using Godot;
using System;
using System.Linq;

public partial class AttackTest : Node
{
    private int _tick;

    private static void CheckAttributes(Player player)
    {
        if (BasicAttack.For(Archetype.Warrior).Type != DamageType.MeleePhysical ||
            BasicAttack.For(Archetype.Ranger).Type != DamageType.RangedPhysical ||
            BasicAttack.For(Archetype.Mage).Type != DamageType.Spell)
            throw new Exception("Class attack damage types");
        foreach (int n in new[] { 1, 2 })
        {
            var stats = new Attributes(10 * n, 10 * n, 10 * n);
            if (stats.BonusHealth != 5 * n || stats.MeleePercent != 2 * n ||
                stats.ActionSpeed != 2 * n || stats.EvasionPercent != 2 * n ||
                stats.BonusMana != 5 * n || stats.MaxShieldTenths != 200 + 2 * n)
                throw new Exception("Attribute scaling failed");
        }
        var ranger = Attributes.For(Archetype.Ranger);
        if (ranger.Evasion(0) <= player.Build.Evasion)
            throw new Exception("Dexterity ratings did not improve combat chances");
        foreach (var stat in Enum.GetValues<GearAttribute>())
        {
            var piece = new Gear("Test base", GearSlot.Armor, new(Guard: 2), attribute: stat);
            if (!player.Build.Store(piece) || !player.Build.Toggle(piece) ||
                player.Build.Armor != (stat == GearAttribute.Str ? 3 : 0) ||
                player.Build.Evasion != (stat == GearAttribute.Dex ? 141 : 101) ||
                player.Shield.Maximum != (stat == GearAttribute.Int ? 300 : 200))
                throw new Exception($"Wrong defense for {stat}");
            player.Build.Toggle(piece);
            player.Build.Recycle(piece);
            if (player.Shield.Maximum != 200 || player.Build.Armor != 0 || player.Build.Evasion != 101)
                throw new Exception("Unequipped defenses still active");
        }
        var ring = new Gear("Test ward", GearSlot.Ring, new(Fire: 50));
        player.Build.Store(ring);
        player.Build.Toggle(ring);
        player.TakeDamage(48, false, IncomingDamage.Fire);
        player.Build.Toggle(ring);
        player.Build.Recycle(ring);
        if (player.Health.Current != 83 || player.Shield.Current != 0)
            throw new Exception("Shield overflow failed");
        player._PhysicsProcess(2);
        if (player.Shield.Current != 0) throw new Exception("Early shield recharge");
        var hunter = player.GetNode<Hollow>("../East");
        hunter.Hunt();
        player._PhysicsProcess(3);
        if (player.Shield.Current != 0) throw new Exception("Shield recharged during pursuit");
        hunter.ResetPatrol();
        player._PhysicsProcess(2);
        if (player.Shield.Current != 0) throw new Exception("Shield skipped post-combat delay");
        player._PhysicsProcess(1);
        if (player.Shield.Current != 40) throw new Exception("Shield recharge failed");
    }

    private void Aim(Player player, Vector2 target, bool pressed = true)
    {
        GetViewport().PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Right, Pressed = pressed,
            Position = player.GetCanvasTransform() * target
        }, true);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var crypt = GetNode<Crypt>("Crypt");
            var player = crypt.GetNode<Player>("Player");
            var near = crypt.GetNodeOrNull<Hollow>("East")!;
            var far = crypt.GetNodeOrNull<Hollow>("West");
            var side = crypt.GetNode<Hollow>("North");
            switch (_tick++)
            {
                case 0:
                    foreach (var mob in crypt.GetChildren().OfType<Hollow>()) mob.SetPhysicsProcess(false);

                    far!.Position = new(300,96);
                    side.Position = new(300,152);
                    if (player.Character.Stats != new Attributes(15, 5, 5) || player.Health.Maximum != 87 || player.AttackDamage != 10.3)
                        throw new Exception("Warrior stats failed");
                    CheckAttributes(player);
                    near.Position = new(120,96);
                    player.Configure(Hero.Default with { Class = Archetype.Ranger });
                    if (player.Character.Stats != new Attributes(5, 15, 5) || player.Health.Maximum != 82 ||
                        player.Mana.Maximum != 42 || player.MovementSpeed != 240 || player.Build.AttackRate != 82 || player.Build.Skills.Effective(Skill.Frost).Cooldown != 200.0 / 82)
                        throw new Exception("Ranger stats failed");
                    break;
                case 3:
                    Aim(player, far!.Position);
                    break;
                case 39:
                    Aim(player, far!.Position, false);
                    if (near.Health.Current != 10 || far!.Health.Current != far.MaxHealth || side.Health.Current != side.MaxHealth)
                        throw new Exception("Bow shot or repeat failed");
                    player.Configure(Hero.Default with { Class = Archetype.Mage });
                    break;
                case 74:
                    near.Position = new(150,96);
                    Aim(player, far!.Position);
                    Aim(player, far!.Position, false);
                    break;
                case 77:
                    if (near != null || far!.Health.Current != far.MaxHealth || side.Health.Current != side.MaxHealth ||
                        player.Build.Experience != 30) throw new Exception("Single-target bolt or kill reward failed");
                    far!.Position = new(0,-65);
                    break;
                case 126:
                    Aim(player, far!.Position);
                    Aim(player, far!.Position, false);
                    break;
                case 178:
                    player.Configure(Hero.Default with { Class = Archetype.Ranger });
                    Aim(player, far!.Position);
                    break;
                case 180:
                    if (far!.Health.Current != far.MaxHealth) throw new Exception("Attack crossed pillar");
                    GD.Print("PASS single-target arrow, repeat, single-target bolt, kill reward and pillar cover");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
