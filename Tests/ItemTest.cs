using Godot;
using System;
using System.Diagnostics;
using System.Linq;

public partial class ItemTest : Node
{
    private static void Check(bool ok, string test)
    {
        if (!ok) throw new InvalidOperationException(test);
    }

    public override void _Ready()
    {
        try
        {
            AutoPickup();
            Generation();
            Ownership();
            DragAndBulk();
            var full = new Loadout(2);
            var vault = new SessionVault();
            vault.Begin(full, 1);
            new WorldLoot(5).Reward(EnemyRank.Guardian, default, 1, BossPlan.King.Reward, full);
            var id = Guid.NewGuid();
            Check(vault.Finish(id, full, ExitReason.Completed) is { Extracted.Count: 1, Gold: 20, Iron: 20 }
                && vault.Finish(id, full, ExitReason.Completed) == null, "full-pack prize exactly once");
            var player = GetNode<Player>("Crypt/Player");
            var arena = GetNode<EnemyArena>("Crypt/Enemies");
            arena.PrepareRun(42);
            arena.Run!.Start();
            arena.Skills.Slots.Equip(1, SkillCatalog.Whirlwind);
            Bonuses(player, arena);
            Encounter(player, arena);
            GD.Print("PASS items, ownership, equipment, skill and run modifiers, death loot");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void AutoPickup()
    {
        var defaults=WorldLoot.Options;
        try
        {
            var loot=new WorldLoot(5);
            var bag=new Loadout(2,false);
            var vault=new SessionVault();
            vault.Begin(bag,1);
            var sword=Fixed("sword");
            var helm=Fixed("helm");
            Check(loot.Place(sword,default) && loot.Place(helm,default),"ground items");
            WorldLoot.Options=new(Gear:true,Equip:true,Kinds:ItemCategory.Armor,Range:.5f);
            loot.Sweep(new(60,0),bag);
            Check(loot.Drops.Length==2,"pickup range");
            loot.Filter=new LootFilter { Minimum=Quality.Rare };
            loot.Reveal=true;
            loot.Sweep(default,bag);
            Check(loot.Drops.Length==2,"reveal does not override filter");
            loot.Filter=null;
            loot.Sweep(default,bag);
            Check(loot.Drops.Length==1 && bag.Worn(GearSlot.Helmet)==helm && bag.RiskCount==1,"empty only");
            Check(loot.Pickup(default,bag) && bag.Worn(GearSlot.Main)==sword,"manual equip");
            WorldLoot.Options=new(Gear:true,Equip:true);
            Check(loot.Place(Fixed("helm"),default) && loot.Place(Fixed("bow"),default),"duplicates");
            loot.Sweep(default,bag);
            Check(bag.Worn(GearSlot.Main)==sword && bag.Worn(GearSlot.Helmet)==helm && bag.Free<0,"no displacement");
            Check(loot.Place(Fixed("boots"),default),"boots");
            loot.Sweep(default,bag);
            Check(loot.Drops.Length==1 && bag.Worn(GearSlot.Boots)==null,"pack capacity");
            Check(vault.Finish(Guid.NewGuid(),bag,ExitReason.Death)!.Lost.Count==4,"auto-equipped gear at risk");
            var money=new WorldLoot(1);
            var purse=new Loadout(2,false);
            money.Reward(EnemyRank.Common,default,1,new(0,1,1));
            WorldLoot.Options=new(Iron:false);
            money.Sweep(default,purse);
            Check(money.Notice=="+1 gold" && money.Nearest(default)>=0,"nearby iron preserves gold notice");
            WorldLoot.Options=new(Iron:false,Notices:false);
            Check(money.Notice=="","hide active pickup text");
            money.Sweep(default,purse);
            Check(purse.Gold==1 && purse.Iron==0 && money.Pickup(default,purse) && purse.Iron==1 &&
                purse.Gold==1 && money.Drops.Length==0,"split currency without duplication");
            GD.Print("PASS auto-loot filters, range, capacity, equip, ownership and split currency");
        }
        finally { WorldLoot.Options=defaults; }
    }

    private static Item Fixed(string id) => ItemGenerator.Fixed(ItemCatalog.Items.Single(d => d.Id == id));

    private static void Generation()
    {
        var first = new ItemGenerator(83);
        var second = new ItemGenerator(83);
        foreach (var quality in Enum.GetValues<Quality>())
        for (int i = 0; i < 500; i++)
        {
            int level = 1 + i % 20;
            var a = first.Generate(level, quality: quality)!;
            var b = second.Generate(level, quality: quality)!;
            var rule = ItemCatalog.Qualities[(int)quality];
            Check(a.Id != b.Id && a.Definition == b.Definition && a.Base == b.Base &&
                a.Rolls.SequenceEqual(b.Rolls), "reproducible rolls with unique identities");
            Check(a.Quality == quality && a.Rolls.Count == rule.Count && a.Definition.RequiredLevel <= level &&
                a.Rolls.Select(r => r.Definition.Family).Distinct().Count() == rule.Count, "count and families");
            foreach (var r in a.Rolls)
            {
                var d = r.Definition;
                Check((a.Definition.Category & d.Categories) != 0 && (a.Definition.Allowed & d.Kind) != 0 &&
                    d.Level <= level && r.Tier >= Math.Max(rule.BestTier, 4 - (level - 1) / 4) && r.Tier <= 4 &&
                    r.Value >= d.Min * (5 - r.Tier) && r.Value <= d.Max * (5 - r.Tier), "affix eligibility");
            }
        }
        Check(first.Generate(10, ItemCategory.Material) == null, "no eligible equipment");
    }

    private static void DragAndBulk()
    {
        var pack = new Loadout(8);
        var stash = new Loadout(2,false);
        var ring = Fixed("ring");
        var other = Fixed("ring");
        var boots = Fixed("boots");
        Check(pack.Add(ring) && pack.Add(other) && pack.Add(boots),"fill pack");
        Check(pack.Equip(2,GearSlot.Ring1) && pack.SwapWorn(GearSlot.Ring1,GearSlot.Ring2),"move worn ring");
        Check(!pack.UnequipTo(GearSlot.Ring2,4) && pack.At(4)==boots,"reject incompatible swap");
        Check(pack.UnequipTo(GearSlot.Ring2,3,true) && pack.At(3)==other,"preview unchanged");
        Check(pack.UnequipTo(GearSlot.Ring2,3) && pack.At(3)==ring && pack.Worn(GearSlot.Ring2)==other,"swap worn");
        Check(pack.UnequipTo(GearSlot.Ring2,7) && pack.At(7)==other,"exact destination");
        Check(pack.Bulk(Loadout.Batch.Stash,stash,true).Count==2 && stash.Free==0,"space preview");
        Check(pack.Bulk(Loadout.Batch.Stash,stash).Count==2 && stash.At(0)==ring && stash.At(1)==boots &&
            pack.At(7)==other && pack.Bulk(Loadout.Batch.Stash,stash).Count==0,"partial stash");
        int gold=Commerce.Offer(other);
        Check(pack.Bulk(Loadout.Batch.Sell,stash,true)==(1,gold) && pack.Gold==0,"sale preview");
        Check(pack.Bulk(Loadout.Batch.Sell,stash)==(1,gold) && pack.Gold==gold && pack.At(7)==null,"sale");
        Check(stash.Transfer(0,pack,2) && pack.Equip(2,GearSlot.Ring1) && stash.Transfer(1,pack,3),"withdraw");
        Check(pack.Bulk(Loadout.Batch.Recycle,stash)==(1,1) && pack.Iron==1 && pack.Worn(GearSlot.Ring1)==ring &&
            pack.Items().Count(i=>i.Starter)==3 && pack.Bulk(Loadout.Batch.Recycle,stash).Count==0,"protected bulk");
        var small = new Loadout(2,false);
        Check(small.Add(Fixed("boots")) && stash.Add(Fixed("ring")) && stash.Add(Fixed("shield")),"prepare withdrawal");
        var first = stash.At(0);
        Check(stash.Bulk(Loadout.Batch.Stash,small,true).Count==1 && stash.At(0)==first &&
            stash.Bulk(Loadout.Batch.Stash,small).Count==1 && small.At(1)==first &&
            stash.At(0)==null && stash.At(1)!=null && stash.Bulk(Loadout.Batch.Stash,small).Count==0,"partial unstash");
        Check(stash.Bulk(Loadout.Batch.Stash,pack).Count==1 && !stash.Items().Any(),"unstash remaining");
        GD.Print("PASS bulk withdrawal, full pack and overflow");
        GD.Print("PASS gear swaps, preview, partial stash, sell and recycle");
    }

    private static void Ownership()
    {
        var gear = new Loadout(3);
        var world = new WorldLoot(41);
        var shield = Fixed("shield");
        var ring = Fixed("ring");
        Check(gear.Add(shield) && !gear.Equip(2, GearSlot.Main) && gear.Equip(2, GearSlot.Off), "shield");
        Check(!gear.Add(shield) && !new Loadout().Add(shield) && gear.Add(ring), "one owner");
        Check(!gear.Switch(Weapon.Bow) && gear.Worn(GearSlot.Off) == shield && gear.Main == Weapon.Sword,
            "atomic rejection at capacity");
        var dagger = Fixed("dagger");
        Check(world.Place(dagger, default) && !gear.Add(dagger) && !world.Place(dagger, default) &&
            !world.Pickup(default, gear) && world.Drops.Length == 1, "retain full pickup");
        Check(gear.Move(2, 0) && !gear.Salvage(2, ring) && gear.Salvage(0, ring) && !gear.Salvage(0, ring)
            && !gear.Add(ring) && gear.Iron == 1, "stale and repeated salvage");
        Check(gear.Switch(Weapon.Bow) && gear.At(0) == shield && !gear.Equip(0, GearSlot.Off), "auto stow");
        Check(gear.Switch(Weapon.Sword) && gear.Equip(0, GearSlot.Off), "restore");
        world.Minimum = Quality.Rare;
        Check(!world.Pickup(default, gear), "filtered");
        world.Minimum = Quality.Common;
        Check(!world.Pickup(new(999, 0), gear) && world.Pickup(default, gear) && !world.Pickup(default, gear),
            "distance and single pickup");
        Check(gear.Equip(0, GearSlot.Off) && gear.Main.MinDamage > Weapon.Sword.MinDamage, "dual wield");
        Check(gear.Salvage(0, shield) && gear.Add(Fixed("guard")) && gear.Equip(0, GearSlot.Off) &&
            !gear.Equip(0, GearSlot.Main), "knot stow needs room");
        Check(!gear.Unequip(GearSlot.Off) && gear.Salvage(0, dagger) && gear.Add(Fixed("heavy")) &&
            !gear.Equip(0, GearSlot.Chest), "level requirement");
    }

    private static void Bonuses(Player player, EnemyArena arena)
    {
        var gear = player.Gear;
        var body = player.Body;
        var skills = arena.Skills;
        var upgrades = arena.Run!.Upgrades;
        Check(gear.Add(Fixed("belt")) && gear.Equip(2, GearSlot.Belt) &&
            body.Maximum == 330 && body.Health == 300, "no free healing");
        Check(upgrades.Apply(Upgrade.Pool.Single(u => u.Id == "life")), "upgrade with gear");
        for (int i = 0; i < 25; i++)
            Check(gear.Unequip(GearSlot.Belt) && body.Maximum == 350 && gear.Equip(2, GearSlot.Belt)
                && body.Maximum == 380, "independent health layers");
        Check(gear.Add(Fixed("amulet")) && gear.Equip(2, GearSlot.Amulet) &&
            skills.Mana.Maximum == 120 && skills.Mana.Current == 100, "mana capacity");
        skills.Mana.Recover(20);
        Check(gear.Unequip(GearSlot.Amulet) && skills.Mana.Current == 100, "clamp mana");
        var generator = new ItemGenerator(22);
        var ring = Enumerable.Range(0, 1000).Select(_ => generator.Generate(20, ItemCategory.Accessory, Quality.Mythic)!)
            .First(i => i.Definition.Id == "ring" && i.Rolls.Any(r => r.Definition.Stat == GearStat.Area)
                && i.Rolls.Any(r => r.Definition.Stat == GearStat.Cooldown));
        Check(gear.Add(ring) && gear.Equip(3, GearSlot.Ring2), "second ring");
        skills.RunBonuses = new(Area: .1f, CooldownReduction: .1f);
        Check(skills.TryCast(1, default, Vector2.Right) &&
            Mathf.IsEqualApprox(skills.Fields[0].Radius, 115 * (1.1f + body.Gear.Percent(GearStat.Area))) &&
            Mathf.IsEqualApprox(skills.Slots[1]!.Remaining, SkillCatalog.Whirlwind.Cooldown * (.9f - body.Gear.Percent(GearStat.Cooldown))),
            "skill modifiers");
    }

    private static void Encounter(Player player, EnemyArena arena)
    {
        arena.Loot.Tables[EnemyRank.Common] = new(1, 1, 1);
        int count = arena.Spawner.Spawn(arena.Hollow, player.Position, 1000);
        Check(count == 1000, "stress setup");
        var damage = new Damage(0, DamageType.Physical, 10000, 0, 1);
        var timer = Stopwatch.StartNew();
        foreach (var enemy in arena.Simulation.Active)
        {
            arena.Combat.Strike(enemy, damage, default);
            arena.Combat.Strike(enemy, damage, default);
        }
        double burst = timer.Elapsed.TotalMilliseconds;
        Check(arena.Run!.Kills == count && arena.Loot.Drops.Length == 2 * count, "single death reward");
        arena.Loot.Radius = 10000;
        arena.Loot.Sweep(player.Position, player.Gear);
        Check(player.Gear.Gold == count && player.Gear.Iron == count && arena.Loot.Drops.Length == count,
            "auto pickup");
        timer.Restart();
        for (int i = 0; i < 600; i++) arena.Loot.Sweep(player.Position, player.Gear);
        GD.Print($"1000 forced kills with guaranteed equipment and stacks {burst:F2} ms, " +
            $"1000 remaining items sweep mean {timer.Elapsed.TotalMilliseconds / 600:F4} ms");
    }
}
