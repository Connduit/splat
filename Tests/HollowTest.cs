using Godot;
using System;

public partial class HollowTest : Node
{
    private int _tick;

    private static void CheckPassives()
    {
        var build = new CharacterBuild();
        for (int i = 0; i < 300; i++) build.RewardKill(2);
        foreach (var role in new[] { Archetype.Warrior, Archetype.Mage, Archetype.Ranger })
        {
            build.Reset();
            build.Origin = role;
            int root = role switch { Archetype.Warrior => 0, Archetype.Mage => 9, _ => 18 };
            for (int i = 0; i < CharacterBuild.Tree.Count; i++)
                if (build.Available(i) != (i == root)) throw new Exception("Wrong class start");
            for (int i = root; i < root + Passive.BranchSize; i++)
            {
                if (!build.Available(i)) throw new Exception($"Unreachable passive {i}");
                build.Learn(i);
            }
            var effects = build.Effects;
            bool valid = role switch
            {
                Archetype.Warrior => build.Armor == 8 && build.SpeedPercent == 75 && build.Damage == 15,
                Archetype.Mage => build.Skills.Effective(Skill.Frost).Mana == 17 &&
                     build.Skills.Effective(Skill.Frost).Cooldown == 1.4 && effects.SkillPower == 165,
                _ => effects.Hit(100, true) == 180 && effects.Hit(100, false) == 85 && effects.AttackRate == 125
            };
            if (!valid || !build.HasKeystone) throw new Exception($"Keystone {role} failed");
            build.Refund(root + 1);
            if (!build.Learned(root + 1)) throw new Exception("Detached branch");
            build.Refund(root + 2);
            if (build.Learned(root + 2)) throw new Exception("Alternate route blocked");
            if (build.CanRefund(root + 8)) throw new Exception("Keystone bridge disconnected");
            build.Learn(root + 2);
            int other = (root + Passive.BranchSize) % CharacterBuild.Tree.Count;
            for (int i = other; i < other + Passive.BranchSize; i++) build.Learn(i);
            if (build.Learned(other + 8) || !build.Learned(other + 7)) throw new Exception("Hybrid path failed");
            build.Refund(root + 8);
            build.Learn(other + 8);
            if (!build.Learned(other + 8)) throw new Exception("Keystone replacement failed");
        }
    }

    private static void CheckProgression()
    {
        var build = new CharacterBuild();
        if (build.RefreshStock() || build.Gold != 0) throw new Exception("Free refresh");
        build.Learn(0);
        for (int i = 0; i < 3; i++) build.RewardKill(0);
        if (build.Level != 2 || build.Experience != 20 || build.Points != 3)
            throw new Exception("XP carryover or point allocation failed");
        build.Reset();
        if (build.Points != 4) throw new Exception("Refund lost level points");

        var relic = new Gear("Relic", GearSlot.Charm, new Bonus(Guard: 1), Quality.Rare);
        build.Store(relic);
        if (!build.Recycle(relic) || build.Recycle(relic)) throw new Exception("Duplicate salvage");
        build.Recycle(build.Items[0]);
        build.Recycle(build.Items[0]);
        if (build.Materials != new Materials(5,3)) throw new Exception("Rare salvage failed");
        while (build.Items.Count < CharacterBuild.Capacity)
            build.Store(new Gear("Spare", GearSlot.Weapon, new Bonus(Power: 1)));
        var original = build.Items[0];
        build.Toggle(original);
        build.Store(new Gear("Replacement", original.Slot, new Bonus(Guard: 2)));
        var replacement = build.Items[^1];
        if (!build.Toggle(replacement) || build.Items[^1] != original || !build.Toggle(original) ||
            !build.Equipped(original) || build.Items.Count != CharacterBuild.Capacity)
            throw new Exception("Full bag swap");
        if (build.Craft(GearSlot.Charm, Quality.Rare) != null || build.Materials != new Materials(5,3))
            throw new Exception("Full bag consumed materials");
        build.Sell(build.Items[0]);
        var result = build.Craft(GearSlot.Charm, Quality.Rare);
        if (result is not { Quality: Quality.Rare, Bonus: { Power: > 0, Guard: > 0, Haste: > 0 } } ||
            build.Materials != default) throw new Exception("Rare crafting failed");

        int lastGold = 0, lastGear = 0, lastRare = 0;
        for (int tier = 0; tier <= 4; tier++)
        {
            var random = new Random(42);
            int gold = 0, gear = 0, rare = 0;
            for (int i = 0; i < 5000; i++)
            {
                var loot = Loot.Roll(tier, random);
                gold += loot.Gold;
                if (loot.Item == null) continue;
                gear++;
                if (loot.Item.Quality == Quality.Rare) rare++;
            }
            if (gold <= lastGold || gear <= lastGear || rare <= lastRare)
                throw new Exception("Loot scaling failed");
            (lastGold, lastGear, lastRare) = (gold, gear, rare);
        }
    }

    private void SetSweep(bool pressed) => GetViewport().PushInput(new InputEventMouseButton
        { Position = new(640,360), ButtonIndex = MouseButton.Right, Pressed = pressed }, true);

    private void Sweep()
    {
        SetSweep(true);
        SetSweep(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var player = GetNode<Player>("Crypt/Player");
            var east = GetNodeOrNull<Hollow>("Crypt/East");
            var west = GetNode<Hollow>("Crypt/West");
            switch (_tick++)
            {
                case 0:
                    CheckPassives();
                    CheckProgression();
                    break;
                case 5:
                    if (west.Position.DistanceTo(player.Position) <= west.Sight * 1.4f)
                        throw new Exception("Target inside normal pursuit range");
                    west.TakeHit(1);
                    break;
                case 18:
                    if (west.Velocity.X <= 0 || west.Velocity.Length() < west.Speed * .9f)
                        throw new Exception("Distant hit did not trigger pursuit");
                    west.ResetPatrol();
                    west.Health.SetCurrent(west.MaxHealth);
                    break;
                case 30:
                    if (east.Position.X <= 365) throw new Exception("Patrol did not start");
                    player.Position = new(250,60);
                    break;
                case 108:
                    if (!east.WindingUp || player.Health.Current != 87 || player.Shield.Current != 160)
                        throw new Exception($"Expected chase and windup at {east.Position}");
                    break;
                case 140:
                    if (player.Health.Current != 87 || player.Shield.Current != 80) throw new Exception("Expected melee strike and windup damage");
                    Sweep();
                    break;
                case 141:
                    Sweep();
                    break;
                case 145:
                    if (east.Health.Current != 20) throw new Exception("Sweep cooldown failed");
                    break;
                case 166:
                case 192:
                    Sweep();
                    break;
                case 196:
                    if (east != null) throw new Exception("Dead Hollow still present");
                    if (player.Build.Experience != 40 || player.Build.Points != 3 || player.Build.Potions != 3)
                        throw new Exception("Kill rewards missing");
                    break;
                case 235:
                    player.Position = new(0,96);
                    Input.ActionPress("move_right");
                    SetSweep(true);
                    break;
                case 255:
                    if (player.SweepTime > 0) throw new Exception("Sweep repeated before cooldown");
                    break;
                case 262:
                    if (player.SweepTime <= 0) throw new Exception("Held sweep failed while moving");
                    Input.ActionRelease("move_right");
                    SetSweep(false);
                    break;
                case 290:
                    if (player.SweepTime > 0) throw new Exception("Sweep continued after release");
                    SetSweep(true);
                    GetTree().Paused = true;
                    GetTree().Paused = false;
                    break;
                case 294:
                    if (player.SweepTime > 0) throw new Exception("Pause did not cancel sweep");
                    west.ResetPatrol();
                    player.Health.SetCurrent(1);
                    player.Shield.SetCurrent(0);
                    player.Position = west.Position + new Vector2(24,0);
                    break;
                case 296:
                    if (player.Health.Current != 0) throw new Exception("Close melee did not kill immediately");
                    GD.Print("PASS direct-hit aggro, held sweep, release, pause, patrol, chase, windup, damage, sweep cooldown, kill and death");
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
