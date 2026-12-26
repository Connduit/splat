using Godot;
using System;
using System.Linq;

public partial class SkillTest : Node
{
    private int _tick;

    private void Press(Key key, bool down = true) => GetViewport().PushInput(
        new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var crypt = GetNode<Crypt>("Crypt");
            var player = crypt.GetNode<Player>("Player");
            var build = player.Build;
            var book = build.Skills;
            var mob = crypt.GetNodeOrNull<Hollow>("North");
            var second = crypt.GetChildren().OfType<Hollow>().FirstOrDefault(h => h != mob);
            void Aim(Vector2 point) => GetViewport().PushInput(new InputEventMouseMotion
                { Position = player.GetCanvasTransform() * point }, true);
            switch (_tick++)
            {
                case 0:
                    foreach (var enemy in crypt.GetChildren().OfType<Hollow>()) enemy.SetPhysicsProcess(false);
                    mob!.Position = new(50,96);
                    mob.Health.Reset(60);
                    if (build.BuySkill(Skill.Frostbolt)) throw new Exception("Bought without gold");
                    if (Enum.GetValues<Skill>().Any(book.Known) || Enumerable.Range(0, SkillBook.Keys.Length).Any(i => book[i] != null))
                        throw new Exception("New character started with skills");
                    if (book.Power(Skill.Frost, Attributes.For(Archetype.Mage), 10) != 19 ||
                        book.Power(Skill.Lance, Attributes.For(Archetype.Ranger), 10) != 26)
                        throw new Exception("Attribute scaling");
                    build.Toggle(build.Items[2]);
                    foreach (var slot in Enum.GetValues<GearSlot>())
                    foreach (var quality in Enum.GetValues<Quality>())
                    {
                        var gear = new Gear("Test", slot, new Bonus(), quality);
                        int expected = slot switch
                        {
                            GearSlot.Weapon or GearSlot.Offhand => 3,
                            GearSlot.Armor => 6,
                            GearSlot.Charm or GearSlot.Ring or GearSlot.Ring2 or GearSlot.Belt or GearSlot.Flask or >= GearSlot.Flask2 => 0,
                            _ => 4
                        };
                        if (slot == GearSlot.Weapon && new Gear("Greatsword", slot, new(), quality, twoHanded: true).SocketCount != 6)
                            throw new Exception("Two-handed weapon socket count");
                        if (gear.SocketCount != expected) throw new Exception($"Socket count for {quality} {slot}");
                    }
                    var weapon = new Gear("Training blade", GearSlot.Weapon, new Bonus(), attribute: GearAttribute.Dex);
                    build.Store(weapon);
                    build.Toggle(weapon);
                    build.CollectGold(51);
                    foreach (var skill in Enum.GetValues<Skill>().Where(s => !SkillBook.IsAura(s)))
                        if (!build.BuySkill(skill)) throw new Exception("Purchase failed");
                    if (book[0] != null || book.TrySpend(Skill.Frost, player.Mana) ||
                        build.BuySupport(Support.Haste) || book.Socket(build.Worn(GearSlot.Armor)!, 0, new Gem(null, Support.Haste)))
                        throw new Exception("Unowned support or unsocketed skill");
                    foreach (var skill in Enum.GetValues<Skill>().Where(s => !SkillBook.IsAura(s)))
                    {
                        var item = build.Worn((int)skill < 3 || skill == Skill.Stab ? GearSlot.Armor : GearSlot.Weapon)!;
                        if (!book.Socket(item, skill == Skill.Stab ? 3 : (int)skill % 3, book.ActiveGem(skill)!)) throw new Exception("Active socket");
                    }
                    if (build.Gold != 0 || book.SlotOf(Skill.Inferno) != -1) throw new Exception("Full bar");
                    book.Equip(Skill.Inferno, 4);
                    var restored = new CharacterBuild();
                    restored.Restore(build.Capture());
                    if (restored.Skills[4] != Skill.Inferno || restored.Skills[0] != Skill.Frost)
                        throw new Exception("Secondary bar save");
                    book.RestoreBar(build.Capture().Bar[..4], new());
                    if (book[4] != null || book[0] != Skill.Frost) throw new Exception("Legacy bar");
                    break;
                case 3:
                    Press(Key.Q);
                    break;
                case 5:
                    if (!mob!.Chilled || mob.Health.Current != 44 || player.Mana.Current != 30)
                        throw new Exception("Frost nova");
                    break;
                case 152:
                    if (mob!.Health.Current != 44) throw new Exception("Early repeat");
                    break;
                case 155:
                    Press(Key.Q,false);
                    if (mob!.Health.Current != 28) throw new Exception("Held skill");
                    book.Equip(Skill.Frost,1);
                    if (book[0] != Skill.Lance || book.Remaining(Skill.Frost) <= 0) throw new Exception("Swap");
                    Aim(new(300,96));
                    Press(Key.Q);
                    Press(Key.Q,false);
                    break;
                case 158:
                    if (mob!.Health.Current != 6) throw new Exception("Lance");
                    mob.Health.Reset(200);
                    second!.Position = new(80,96);
                    second.Health.Reset(200);
                    player.Mana.SetCurrent(42);
                    Press(Key.R);
                    Press(Key.R,false);
                    break;
                case 161:
                    if (mob!.Health.Current != 183 || second!.Health.Current != 183 || !second.Chilled) throw new Exception("Frostbolt");
                    Aim(mob.Position);
                    Press(Key.F);
                    Press(Key.F,false);
                    break;
                case 164:
                    if (mob!.Health.Current != 157 || second!.Health.Current != 157) throw new Exception("Rain");
                    book.Equip(Skill.Cleave, 2);
                    Press(Key.R);
                    Press(Key.R,false);
                    break;
                case 167:
                    if (mob!.Health.Current is < 128 or > 129 || second!.Health.Current is < 128 or > 129) throw new Exception("Cleave");
                    second.Health.Reset(200);
                    book.Equip(Skill.Stab, 2);
                    Press(Key.R);
                    Press(Key.R,false);
                    break;
                case 170:
                    if (mob!.Health.Current is < 112 or > 114 || second!.Health.Current != 200) throw new Exception("Stab");
                    second.Position = new(-400,96);
                    mob.Health.Reset(6);
                    book.Equip(Skill.Inferno,1);
                    player.Mana.SetCurrent(0);
                    Press(Key.E);
                    break;
                case 174:
                    if (mob == null || book.Remaining(Skill.Inferno) > 0) throw new Exception("Mana gate");
                    player.Mana.SetCurrent(50);
                    Aim(mob.Position);
                    break;
                case 178:
                    Press(Key.E,false);
                    if (mob != null || build.Experience != 50) throw new Exception("Inferno rewards");
                    book.Tick(1);
                    var armor = build.Worn(GearSlot.Armor)!;
                    build.CollectGold(100);
                    foreach (var support in new[] { Support.Thrift, Support.Haste, Support.Empower, Support.Haste })
                        if (!build.BuySupport(support)) throw new Exception("Support purchase");
                    book.Remove(armor, 2);
                    if (!book.Socket(armor, 2, book.Stored(Support.Thrift)!)) throw new Exception("Thrift");
                    var pool = new ResourcePool(5);
                    if (!book.TrySpend(Skill.Lance, pool) || pool.Current != 0) throw new Exception("Mana");
                    book.Remove(armor, 0);
                    book.Socket(armor, 0, book.Stored(Support.Haste)!);
                    if (Math.Abs(book.Effective(Skill.Lance).Cooldown - .75) > .001 ||
                        book.Effective(Skill.Lance).Mana != 7 || book.Remaining(Skill.Lance) <= 0)
                        throw new Exception("Stacked supports");
                    build.CollectGold(100);
                    if (!build.CollectOrb(Orb.Transmutation) || !build.ApplyOrb(Orb.Transmutation, armor)) throw new Exception("Upgrade");
                    var improved = book.Source(Skill.Lance)!;
                    if (improved.SocketCount != 6 || book.Socket(improved, 4, book.Stored(Support.Haste)!) ||
                        !book.Socket(improved, 5, book.Stored(Support.Empower)!) ||
                        book.Power(Skill.Lance, player.Stats, 10) != 28) throw new Exception("Socket upgrade");
                    var haste = improved.Sockets[0]!;
                    var lance = book.ActiveGem(Skill.Lance)!;
                    if (lance.Experience != 50 || haste.Experience != 0 ||
                        book.Socket(build.Worn(GearSlot.Weapon)!, 2, haste)) throw new Exception("Gem ownership or kill XP");
                    player.Health.SetCurrent(1);
                    player.Mana.SetCurrent(0);
                    build.RewardKill(2);
                    build.RewardKill(2);
                    if (build.Level != 2 || player.Health.Current != player.Health.Maximum || player.Mana.Current != player.Mana.Maximum)
                        throw new Exception("Level-up did not restore health and mana");
                    if (lance.Level != 2 || lance.Experience != 50 || haste.Level != 2 ||
                        book.Stored(Support.Haste)!.Experience != 0 || book.ActiveGem(Skill.Frost)!.Experience != 50 ||
                        book.Power(Skill.Lance, player.Stats, 10) <= 28 || book.Effective(Skill.Lance).Cooldown >= .75)
                        throw new Exception("Gem progression");
                    build.Toggle(improved);
                    player.Health.SetCurrent(5);
                    player.Mana.SetCurrent(3);
                    build.RewardKill(0);
                    if (build.Level != 2 || player.Health.Current != 5 || player.Mana.Current != 3)
                        throw new Exception("Ordinary XP restored health or mana");
                    if (lance.Experience != 50 || haste.Experience != 0) throw new Exception("Stored gem earned XP");
                    if (book.Source(Skill.Lance) != null || !book.Known(Skill.Lance) ||
                        book.SlotOf(Skill.Lance) >= 0 || book.TrySpend(Skill.Lance, player.Mana))
                        throw new Exception("Unequipped skill");
                    build.Toggle(improved);
                    if (improved.Sockets[0] != haste || improved.Sockets[1] != lance || book.Source(Skill.Lance) != improved ||
                        book.Remaining(Skill.Lance) <= 0 || book.SlotOf(Skill.Lance) < 0)
                        throw new Exception("Reequip lost sockets or reset cooldown");
                    for (int i = 0; i < improved.SocketCount; i++) book.Remove(improved, i);
                    if (!book.Socket(improved, 0, lance)) throw new Exception("Resocket failed");
                    for (int i = 0; i < 300; i++) build.RewardKill(4);
                    if (lance.Level != Gem.MaxLevel || lance.Experience != 0 || haste.Level != 2)
                        throw new Exception("Gem cap or persistent XP");
                    CheckProjectiles(crypt, player, improved);
                    GD.Print("PASS Fork, Chain, GMP, skill purchase, swap, cooldown, hold, mana, all seven attacks and XP");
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

    private static void CheckProjectiles(Crypt crypt, Player player, Gear armor)
    {
        var build = player.Build;
        var book = build.Skills;
        build.SellAll();
        build.TransferSupplies(true);
        build.CollectGold(30);
        foreach (var enemy in crypt.GetChildren().OfType<Hollow>()) enemy.Position = new(-500, 0);
        var scene = GD.Load<PackedScene>("res://Scenes/Enemies/Hollow.tscn");
        Hollow Target(int x, int y)
        {
            var target = scene.Instantiate<Hollow>();
            target.Position = new(x,y);
            crypt.AddChild(target);
            target.SetPhysicsProcess(false);
            return target;
        }
        player.Position = new(-150, 120);
        var first = Target(-50,120);
        var upper = Target(50,62);
        var lower = Target(50,178);
        var side = Target(-50,220);
        void Shoot(params Hollow[] expected)
        {
            Hollow[] all = [first, upper, lower, side];
            foreach (var enemy in all) enemy.Health.Reset(1000);
            player.Mana.SetCurrent(player.Mana.Maximum);
            book.Tick(10);
            int damage = book.Power(Skill.Lance, player.Stats, build.Damage);
            player.Cast(Skill.Lance, first.Position);
            foreach (var enemy in all)
                if (enemy.Health.Current != 1000 - (expected.Contains(enemy) ? damage : 0))
                    throw new Exception($"Projectile hit mismatch {book.Linked(Skill.Lance)} at {enemy.Position}");
        }
        void Link(Support support, int index)
        {
            if (!build.BuySupport(support) || !book.Socket(armor, index, book.Stored(support)!) ||
                !SkillBook.Compatible(Skill.Frostbolt, support) || SkillBook.Compatible(Skill.Stab, support))
                throw new Exception($"Invalid support {support}");
        }
        Link(Support.Fork, 1);
        Shoot(first, upper, lower);
        book.Remove(armor, 1);
        Link(Support.Chain, 2);
        Shoot(first, side, lower);
        book.Remove(armor, 2);
        Link(Support.GreaterMultipleProjectiles, 3);
        upper.Position = new(50,78);
        lower.Position = new(50,209);
        Shoot(first, upper, lower);
        book.Socket(armor, 1, book.Stored(Support.Fork)!);
        book.Socket(armor, 2, book.Stored(Support.Chain)!);
        if (book.Effective(Skill.Lance).Mana != 18) throw new Exception("Projectile mana costs");
        Shoot(first, upper, lower, side);
    }
}
