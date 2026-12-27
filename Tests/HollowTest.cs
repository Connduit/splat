using System.Linq;
using Godot;
using System;

public partial class HollowTest : Node
{
    private int _tick;

    private static void CheckPassives()
    {
        var utility = new CharacterBuild();
        var flask = new Gear("Flask", GearSlot.Flask, new()) { Charges = 0 };
        utility.Pickup(flask);
        utility.UpdateWaveProgress(2);
        utility.ToggleAtlas(Atlas.Lore);
        utility.ToggleAtlas(Atlas.Wellspring);
        if (flask.Charges != 0) throw new Exception("Premature refill");
        utility.BeginWave();
        if (flask.Charges != Gear.MaxCharges) throw new Exception("Missing Wellspring refill");
        var atlas = new CharacterBuild();
        atlas.UpdateWaveProgress(3);
        atlas.CollectGold(5);
        atlas.ToggleAtlas(Atlas.Lore);
        atlas.ToggleAtlas(Atlas.Hunt);
        atlas.ToggleAtlas(Atlas.Regicide);
        atlas.BeginWave();
        atlas.ToggleAtlas(Atlas.Hunt);
        atlas.ToggleAtlas(Atlas.Regicide);
        var continued = new CharacterBuild();
        continued.Restore(atlas.Capture(), 3);
        if (continued.AtlasPoints != 1 || continued.Funds != 4 || continued.PlannedAtlas.Has(Atlas.Regicide) ||
            !continued.ActiveAtlas.Has(Atlas.Regicide)) throw new Exception("Atlas refund or restore");
        continued.RewardKill(0);
        if (continued.Experience != 33 ||
            Loot.Roll(0, new Random(10), 5, continued.ActiveAtlas, true).Item?.Quality != Quality.Rare)
            throw new Exception("Atlas rewards");
        continued.BeginWave();
        if (continued.ActiveAtlas.Has(Atlas.Regicide)) throw new Exception("Stale Atlas effects");

        foreach (var role in Enum.GetValues<Archetype>())
        {
            var hero = new CharacterBuild { Origin = role };
            int first = ClassPassives.Start;
            if (hero.Available(first)) throw new Exception("Class paths unlocked too early");
            hero.UpdateWaveProgress(4);
            if (hero.ClassPoints != 0 || hero.Available(first)) throw new Exception("Early path point");
            hero.UpdateWaveProgress(5);
            hero.Learn(first);
            if (!hero.Learned(first) || hero.Points != 3 || hero.ClassPoints != 0 || hero.Available(first + 1))
                throw new Exception("Class path wave gate or point cost");
            if (role == Archetype.Warrior && hero.Armor != hero.Stats.Strength / 5 ||
                role == Archetype.Mage && hero.SpellDamage != 10 + hero.UsableMana / 8 ||
                role == Archetype.Ranger && hero.SpeedPercent != 100 + hero.Stats.Dexterity)
                throw new Exception("Class scaling failed");
            hero.UpdateWaveProgress(9);
            if (hero.ClassPoints != 0) throw new Exception("Early second point");
            hero.UpdateWaveProgress(10);
            var resumed = new CharacterBuild { Origin = role };
            resumed.Restore(hero.Capture(), 10);
            resumed.UpdateWaveProgress(10);
            if (!resumed.Learned(first) || resumed.ClassPoints != 1) throw new Exception("Duplicate or lost wave reward");
            int otherPath = first + ClassPassives.PathSize;
            hero.Learn(otherPath);
            if (hero.Learned(otherPath) || hero.RouteTo(otherPath).Count != 0 ||
                hero.ClassPoints != 1 || !hero.Available(first + 1)) throw new Exception("Path exclusivity");
            var legacy = new CharacterBuild { Origin = role };
            legacy.Restore(hero.Capture() with { Passives = [hero.FirstPath * Passive.BranchSize, first, otherPath] }, 10);
            if (legacy.ClassPoints != 2 || legacy.Points != 2 || !legacy.Available(otherPath))
                throw new Exception("Legacy multi-path reset");
            hero.UpdateWaveProgress(15);
            hero.CollectGold(20);
            hero.Reset();
            hero.Learn(hero.FirstPath * Passive.BranchSize);
            foreach (int path in new[] { 0, 5, 10 })
            {
                int root = first + path;
                foreach (int leaf in new[] { root + 3, root + 4 })
                {
                    var route = hero.RouteTo(leaf);
                    if (route.Count != 3 || route[0] != root) throw new Exception("Class path disconnected");
                    foreach (int step in route) hero.Learn(step);
                    if (!hero.Learned(leaf) || hero.Effects[hero.Node(leaf).Effect] < hero.Node(leaf).Value ||
                        hero.CanRefund(root)) throw new Exception("Class passive or dependency failed");
                    foreach (var step in route.Reverse()) hero.Refund(step);
                    if (hero.Learned(root)) throw new Exception("Class refund failed");
                }
            }
        }
        var build = new CharacterBuild();
        build.CollectGold(50000);
        for (int i = 0; i < 300; i++) build.RewardKill(2);
        foreach (var role in new[] { Archetype.Warrior, Archetype.Mage, Archetype.Ranger })
        {
            build.Reset();
            build.Origin = role;
            int root = role switch { Archetype.Warrior => 0, Archetype.Mage => 9, _ => 18 };
            for (int target = 0; target < CharacterBuild.Tree.Count; target++)
            {
                var route = build.RouteTo(target);
                if (route.Count == 0 || route[0] != root || route[^1] != target)
                    throw new Exception($"Unreachable passive {target} from {role}");
                foreach (int step in route)
                {
                    if (!build.Available(step)) throw new Exception($"Invalid route to {target}");
                    build.Learn(step);
                }
                if (!build.CanRefund(target)) throw new Exception($"Cannot refund {target}");
                build.Reset();
            }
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
                     build.Skills.Effective(Skill.Frost).Cooldown == 1.75 && effects.SkillPower == 165,
                _ => effects.Hit(100, true) == 180 && effects.Hit(100, false) == 85 && effects.AttackRate == 105
            };
            if (!valid || !build.HasKeystone) throw new Exception($"Keystone {role} failed");
            build.Refund(root + 1);
            if (!build.Learned(root + 1)) throw new Exception("Detached branch");
            build.Refund(root + 2);
            if (build.Learned(root + 2)) throw new Exception("Alternate route blocked");
            if (build.CanRefund(root + 8)) throw new Exception("Keystone bridge disconnected");
            build.Learn(root + 2);
            int other = (root + Passive.BranchSize) % Passive.TravelStart;
            int first = Passive.TravelStart + build.FirstPath * Passive.TravelLength;
            for (int i = first; i < first + Passive.TravelLength; i++)
            {
                if (build.Available(other) || !build.Available(i)) throw new Exception("Class shortcut");
                build.Learn(i);
            }
            if (build.CanRefund(first) || !build.Available(other) || build.Effects[Trait.AllAttributes] != 1)
                throw new Exception("Travel path or refund protection failed");
            for (int i = other; i < other + Passive.BranchSize; i++) build.Learn(i);
            if (!build.Learned(other + 8) || !build.Learned(other + 7)) throw new Exception("Hybrid path failed");
            build.Refund(root + 8);
            build.Learn(other + 8);
            if (!build.Learned(other + 8)) throw new Exception("Keystone replacement failed");
        }
    }

    private static void CheckSpecializations()
    {
        int Find(Trait effect)
        {
            for (int i = 0; i < Passive.Nodes.Count; i++)
                if (Passive.Nodes[i].Effect == effect) return i;
            throw new Exception($"Missing trait {effect}");
        }
        PassiveEffects Effect(Trait trait) => new([Find(trait)]);
        var migrated = new CharacterBuild();
        migrated.Restore(new CharacterBuild().Capture() with { Level = 8, Passives = [0,1,3,5,117] });
        if (!migrated.Learned(5) || migrated.Learned(117) || migrated.Points != 6)
            throw new Exception("Disconnected old route was not refunded");
        var caster = new CharacterBuild { Origin = Archetype.Mage };
        caster.Restore(new CharacterBuild().Capture() with { Level = 30 });
        foreach (var effect in new[] { Trait.CastRate, Trait.SpellDamage })
            foreach (int step in caster.RouteTo(Find(effect))) caster.Learn(step);
        if (caster.CastRate <= 80 || caster.SpellDamage <= 10 || caster.HasKeystone)
            throw new Exception("Caster specialization requires a keystone or has no effect");
        var stats = Attributes.For(Archetype.Mage);
        var frenzy = Effect(Trait.Frenzy);
        var overrun = Effect(Trait.Overrun);
        if (frenzy.AttackRate != 130 || frenzy.SkillPower != 70 ||
            Effect(Trait.Whiteout).AttackRate != 60 ||
            Effect(Trait.Pact).ShieldTenths(stats) != stats.MaxShieldTenths / 2 ||
            Effect(Trait.Starwell).MaxMana(stats) != stats.MaxMana * 2 ||
            overrun.Hit(100, false) != 85 || overrun.Hit(100, false, wounded: true) != 160 ||
            Effect(Trait.ChillDamage).Hit(100, false, chilled: true) != 112)
            throw new Exception("Outer passives did not apply their modifiers");

        var build = new CharacterBuild();
        for (int i = 0; i < 100; i++) build.RewardKill(4);
        build.Toggle(build.Items[2]);
        foreach (int step in build.RouteTo(Find(Trait.Nightfall))) build.Learn(step);
        if (build.Armor != 0 || build.Resistance(IncomingDamage.Chaos) < 30 ||
            build.RouteTo(Find(Trait.Frenzy)).Count == 0) throw new Exception("Nightfall tradeoff failed");
        build.CollectGold(100);
        build.Reset();
        if (build.Armor != build.Worn(GearSlot.Armor)!.Bonus.Guard + 1 || build.Resistance(IncomingDamage.Chaos) != 0) throw new Exception("Reset failed");
        foreach (int step in build.RouteTo(Find(Trait.Starwell))) build.Learn(step);
        if (build.Skills.Effective(Skill.Frost).Mana != 15) throw new Exception("Starwell cost failed");
    }

    private static void CheckTwoHanded()
    {
        var b = new CharacterBuild();
        b.CollectGold(100);
        var main = b.Items[0];
        var off = b.Items[1];
        var shield = new Gear("Shield", GearSlot.Offhand, new(Guard: 2));
        b.Store(shield);
        b.Toggle(main);
        b.Toggle(off);
        b.BuySkill(Skill.Frost);
        b.Skills.Socket(off, 0, b.Skills.ActiveGem(Skill.Frost)!);
        if (!b.Buy(Stock.Greatsword)) throw new Exception("Greatsword unavailable");
        var sword = b.Items[^1];
        var upgrade = sword.Quality == Quality.Magic ? Orb.Regal : Orb.Chaos;
        b.CollectOrb(upgrade);
        while (!b.BagFull) b.Store(new Gear("Extra", GearSlot.Belt, new()));
        if (b.Toggle(sword) || b.Skills.Source(Skill.Frost) != off || !b.Equipped(main))
            throw new Exception("Full bag disrupted both hands");
        b.Sell(b.Items[^1]);
        if (!b.Toggle(sword) || !b.HandsFull || b.Worn(GearSlot.Offhand) != null || b.Damage != 10 + sword.Bonus.PhysicalDamage ||
            b.Skills.Source(Skill.Frost) != null || !b.Items.Contains(off) || !b.Items.Contains(main) || b.Toggle(shield))
            throw new Exception("Two-handed replacement failed");
        if (!b.BagFull || off.Sockets[0]?.Active != Skill.Frost || b.LooseGems.Any() || b.Sell(off) || b.Recycle(off))
            throw new Exception("Socketed gear should occupy just one protected slot");
        var restored = new CharacterBuild();
        restored.Restore(b.Capture());
        var packed = restored.Items.Single(item => item.HasGems);
        if (packed.Sockets[0] != restored.Skills.ActiveGem(Skill.Frost) || restored.LooseGems.Any() ||
            !restored.Transfer(packed, true) || !restored.Transfer(packed, false) ||
            !restored.Toggle(packed) || restored.Skills.Source(Skill.Frost) != packed)
            throw new Exception("Packed socket lost on reload or re-equip");
        restored.SwapHands();
        if (restored.Skills.Source(Skill.Frost) != null || restored.LooseGems.Any()) throw new Exception("Reserve skill active");
        restored.SwapHands();
        if (restored.Skills.Source(Skill.Frost) != packed) throw new Exception("Reserve lost skill");
        b.SwapHands();
        if (b.HandsFull) throw new Exception("Reserve blocked offhand");
        b.SwapHands();
        if (!b.HandsFull || !b.ApplyOrb(upgrade, sword) || !b.HandsFull || !b.Toggle(main) || !b.Toggle(shield))
            throw new Exception("Weapon set or upgrade lost handedness");
        var rolled = Crafting.Roll(GearSlot.Weapon, Quality.Common, new Random(1), twoHanded: true);
        if (rolled.Bonus.PhysicalDamage + rolled.Bonus.SpellDamage < 6 || !Crafting.Reforge(rolled, Orb.Transmutation, new Random(2)).TwoHanded ||
            !b.RefreshStock() || !b.Available(Stock.Greatsword) || !b.Available(Stock.Blade))
            throw new Exception("Weapon base changed during reroll");
    }

    private static void CheckGear()
    {
        var old = new CharacterBuild();
        var legacyShield = new Gear("Shield", GearSlot.Offhand, new());
        old.Store(legacyShield);
        old.Toggle(legacyShield);
        while (!old.BagFull) old.Store(new Gear("Extra", GearSlot.Boots, new()));
        var save = old.Capture();
        save.Equipped[GearSlot.Offhand] = new(SavedGear.From(legacyShield), [-1, -1, -1, 0]);
        var migrated = new CharacterBuild();
        migrated.Restore(save with { Gems = [new(Skill.Frost, Support.None, 3, 42)],
            Bar = [Skill.Frost, null, null, null] });
        if (migrated.UsedSlots != CharacterBuild.Capacity || migrated.Skills[0] != null ||
            migrated.StoredGems.Single() is not { Active: Skill.Frost, Level: 3, Experience: 42 })
            throw new Exception("Legacy socket overflow");
        var reloaded = new CharacterBuild();
        reloaded.Restore(migrated.Capture());
        reloaded.Sell(reloaded.Items[0]);
        if (!reloaded.MoveGem(reloaded.StoredGems.Single(), false) ||
            reloaded.GemAt(CharacterBuild.Capacity - 1)?.Active != Skill.Frost)
            throw new Exception("Stored gem did not survive reload");

        var capped = Gear.FromRolls("Test", GearSlot.Armor, Quality.Rare, 1,
            Enumerable.Repeat(GearRoll.Existing(GearStat.PhysicalDamage, 1), 5)
                .Concat(Enumerable.Repeat(GearRoll.Existing(GearStat.Fire, 1), 5)).ToArray());
        if (capped.Rolls.Count != 7 || capped.Rolls.Count(r => r.Kind == Affix.Implicit) != 1 ||
            capped.Bonus != new Bonus(PhysicalDamage: 3, Guard: 1, Fire: 3))
            throw new Exception("Affix cap counted implicit defense or allowed extra modifiers");
        var layered = Gear.FromRolls("Layered plate", GearSlot.Armor, Quality.Rare, 1,
            [new(GearStat.Armor, 4, 3, 5, 2, Affix.Prefix), GearRoll.Existing(GearStat.Fire, 7),
             new(GearStat.Armor, 2, 2, 2, 0, Affix.Implicit)]);
        if (!layered.Details.Contains("── Implicit ──\n+2 armor\n\n── Explicit ──\n+4 armor\n+7% fire resistance") ||
            !layered.Ranges.Contains("Prefix") || !layered.Ranges.Contains("Suffix") || !layered.Ranges.Contains("3–5"))
            throw new Exception("Tooltip merged base defense with explicit rolls");
        layered.Identified = false;
        if (layered.Modifiers() != "Unidentified" || layered.Ranges != "Unidentified" || layered.Details.Contains("Implicit"))
            throw new Exception("Unidentified modifiers exposed");
        var mixed = new CharacterBuild();
        var focus = new Gear("Focus", GearSlot.Ring, new(PhysicalDamage: 3, SpellDamage: 7,
            MoveSpeed: 5, AttackSpeed: 25, CastSpeed: 50));
        mixed.Store(focus);
        if (!mixed.Toggle(focus) || mixed.DamageFor(Skill.Stab) != 13 || mixed.DamageFor(Skill.Frostbolt) != 17 ||
            mixed.SpeedPercent != 105 || mixed.AttackRate != 105 || mixed.CastRate != 130 ||
            Math.Abs(mixed.Skills.Effective(Skill.Stab).Cooldown - .3 / 1.05) > .001 ||
            Math.Abs(mixed.Skills.Effective(Skill.Frostbolt).Cooldown - .7 / 1.3) > .001 ||
            SavedGear.From(focus).Restore().Bonus != focus.Bonus) throw new Exception("Typed stat isolation");
        var weaponRandom = new Random(41);
        foreach (var role in Enum.GetValues<Archetype>())
        {
            var hero = new CharacterBuild { Origin = role };
            var shield = new Gear("Shield", GearSlot.Offhand, new(Guard: 1));
            if (hero.MeetsRequirements(shield) != (role == Archetype.Warrior)) throw new Exception("Shield requirement");
            foreach (var type in Enum.GetValues<WeaponType>())
            {
                var item = Crafting.Roll(GearSlot.Weapon, Quality.Common, weaponRandom,
                    twoHanded: type is WeaponType.Bow or WeaponType.Staff, weapon: type);
                bool allowed = role switch
                {
                    Archetype.Warrior => type is WeaponType.Axe or WeaponType.Mace or WeaponType.Sword,
                    Archetype.Ranger => type is WeaponType.Bow or WeaponType.Dagger or WeaponType.Claw,
                    _ => type is WeaponType.Wand or WeaponType.Sceptre or WeaponType.Staff
                };
                if (item.Attribute != null || item.Rolls.Single().Stat != (Weapons.Caster(type) ? GearStat.SpellDamage : GearStat.PhysicalDamage) ||
                    !hero.Store(item) || hero.Toggle(item) != allowed)
                    throw new Exception($"Unexpected {role} requirement for {type}");
                if (allowed) hero.Toggle(item);
                hero.Sell(item);
            }
        }
        var veteran = new CharacterBuild();
        while (veteran.Level < 7) veteran.RewardKill(4);
        var heavyAxe = new Gear("Heavy axe", GearSlot.Weapon, new(PhysicalDamage: 5), requiredLevel: 7, twoHanded: true, weapon: WeaponType.Axe);
        veteran.CollectGold(1);
        veteran.Store(heavyAxe);
        if (veteran.Toggle(heavyAxe)) throw new Exception("Ignored STR requirement");
        veteran.Learn(0);
        if (!veteran.Toggle(heavyAxe) || veteran.CanRefund(0) || veteran.CanReset)
            throw new Exception("Passive requirements ignored");
        veteran.SwapHands();
        veteran.Reset();
        veteran.SwapHands();
        if (veteran.BlockedReserve != heavyAxe || veteran.HandsFull) throw new Exception("Reserve bypassed STR requirement");
        foreach (bool heavy in new[] { false, true })
        {
            var expected = Weapons.For(heavy);
            var rolled = Enumerable.Range(0, 200).Select(_ =>
                Crafting.Roll(GearSlot.Weapon, Quality.Common, weaponRandom, twoHanded: heavy).Weapon!.Value).ToHashSet();
            if (!rolled.SetEquals(expected)) throw new Exception("Incomplete weapon drop pool");
            foreach (var type in expected)
            {
                var rare = Crafting.Roll(GearSlot.Weapon, Quality.Rare, weaponRandom, twoHanded: heavy, weapon: type);
                if (rare.Bonus.MoveSpeed != 0 || (Weapons.Caster(type)
                    ? rare.Bonus.CastSpeed == 0 || rare.Bonus.AttackSpeed != 0
                    : rare.Bonus.AttackSpeed == 0 || rare.Bonus.CastSpeed != 0))
                    throw new Exception($"Incorrect speed roll for {type}");
                var piece = Crafting.Roll(GearSlot.Weapon, Quality.Common, weaponRandom, twoHanded: heavy, weapon: type);
                if (piece.SocketCount != (heavy ? 6 : 3) || !piece.TypeLabel.Contains(type.ToString()) ||
                    Crafting.Reforge(piece, Orb.Transmutation, weaponRandom).Weapon != type)
                    throw new Exception($"Lost weapon type {type}");
            }
        }
        foreach (var stat in Enum.GetValues<GearAttribute>())
        {
            var primary = stat switch
            {
                GearAttribute.Str => new Attributes(20, 0, 0),
                GearAttribute.Dex => new Attributes(0, 20, 0),
                _ => new Attributes(0, 0, 20)
            };
            var baseRandom = new Random(13);
            var armorBase = Crafting.Roll(GearSlot.Armor, Quality.Common, baseRandom, attribute: stat);
            var weaponBase = Crafting.Roll(GearSlot.Weapon, Quality.Common, baseRandom, twoHanded: true, attribute: stat);
            var saved = Gear.FromRolls(armorBase.Name, armorBase.Slot, armorBase.Quality, 1, armorBase.Rolls, attribute: stat);
            if (!saved.Rolls.SequenceEqual(armorBase.Rolls) || saved.Bonus != armorBase.Bonus)
                throw new Exception("Defense converted twice on reload");
            var defense = armorBase.EffectiveBonus(primary);
            if (defense.Guard + defense.Evasion / Gear.EvasionPerPoint + defense.Shield / Gear.ShieldPerPoint !=
                armorBase.Bonus.Guard + armorBase.Bonus.Evasion / Gear.EvasionPerPoint + armorBase.Bonus.Shield / Gear.ShieldPerPoint + 2 ||
                weaponBase.EffectiveBonus(primary) != weaponBase.Bonus ||
                weaponBase.EffectiveBonus(new Attributes(5, 5, 5)) != weaponBase.Bonus ||
                Crafting.Reforge(weaponBase, Orb.Transmutation, baseRandom).Attribute != null ||
                Crafting.Reforge(armorBase, Orb.Transmutation, baseRandom).Attribute != stat)
                throw new Exception($"Incorrect scaling or lost {stat} base");
        }

        var b = new CharacterBuild();
        var main = b.Items[0];
        var off = b.Items[1];
        b.CollectGold(100);
        if (!b.Toggle(main) || !b.Toggle(off) || !b.BuySkill(Skill.Frost) ||
            !b.Skills.Socket(off, 0, b.Skills.ActiveGem(Skill.Frost)!))
            throw new Exception("Offhand socket unavailable");
        foreach (var support in new[] { Support.Ambush, Support.Siphon, Support.Shatter, Support.Slayer })
        {
            if (!b.BuySupport(support) || !b.Skills.Socket(off, 1, b.Skills.Stored(support)!) ||
                b.Skills.Linked(Skill.Frost) != support || !SkillBook.Compatible(Skill.Cleave, support) ||
                b.Skills.Effective(Skill.Frost).Mana != (support == Support.Siphon ? 12 : 14))
                throw new Exception($"Invalid link for {support}");
            b.Skills.Remove(off, 1);
        }
        if (!b.CollectOrb(Orb.Transmutation) || !b.ApplyOrb(Orb.Transmutation, off) || b.Worn(GearSlot.Weapon) != main ||
            b.Worn(GearSlot.Offhand) is not { Slot: GearSlot.Weapon, Quality: Quality.Magic } upgraded ||
            b.Skills.Source(Skill.Frost) != upgraded) throw new Exception("Offhand upgrade broke links");
        b.SwapHands();
        b.SwapHands();
        if (b.Worn(GearSlot.Offhand) != upgraded || !b.Toggle(upgraded) || b.Damage != 10 + main.Bonus.PhysicalDamage)
            throw new Exception("Offhand swap or removal failed");

        b = new CharacterBuild();
        CheckTwoHanded();
        var ring = new Gear("Ward", GearSlot.Ring, new(Fire: 50, Lightning: 20, Cold: 30), requiredLevel: 2);
        if (!b.Store(ring) || b.Toggle(ring)) throw new Exception("Level gate failed");
        b.RewardKill(4);
        b.RewardKill(0);
        if (!b.Toggle(ring) || b.Mitigate(100, IncomingDamage.Fire) != 50 ||
            b.Mitigate(100, IncomingDamage.Lightning) != 80 || b.Mitigate(100, IncomingDamage.Cold) != 70 ||
            b.Mitigate(100, IncomingDamage.Chaos) != 100 || b.Mitigate(100, IncomingDamage.Physical) != 98)
            throw new Exception("Resistance mismatch");
        var second = new Gear("Ward", GearSlot.Ring, new(Fire: 40, Chaos: 40));
        b.Store(second);
        if (!b.Toggle(second) || b.Worn(GearSlot.Ring2) != second || b.Resistance(IncomingDamage.Fire) != 75 || b.Mitigate(100, IncomingDamage.Chaos) != 60)
            throw new Exception("Second ring or cap failed");
        var random = new Random(42);
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            if (b.Worn(slot) != null) continue;
            var item = Crafting.Roll(Crafting.Base(slot), Quality.Common, random, weapon: WeaponType.Axe);
            if (!b.Store(item) || !b.Toggle(item) || b.Worn(slot) != item) throw new Exception($"Missing {slot}");
        }
        var weapon = b.Worn(GearSlot.Weapon);
        int damage = b.Damage;
        b.SwapHands();
        if (b.Damage >= damage || b.Reserve(GearSlot.Weapon) != weapon) throw new Exception("Reserve stats active");
        b.SwapHands();
        if (b.Damage != damage || b.Worn(GearSlot.Weapon) != weapon) throw new Exception("Swap lost weapon");

        b = new CharacterBuild();
        var blade = b.Items[0];
        b.Toggle(blade);
        b.CollectGold(5);
        b.BuySkill(Skill.Frost);
        b.Skills.Socket(blade, 0, b.Skills.ActiveGem(Skill.Frost)!);
        for (int i = 0; i < 3; i++) b.Store(Crafting.Roll(GearSlot.Belt, Quality.Rare, random));
        b.RecycleAll();
        foreach (var orb in new[] { Orb.Transmutation, Orb.Alteration, Orb.Regal, Orb.Chaos })
        {
            if (!b.CollectOrb(orb) || !b.ApplyOrb(orb, blade) || b.Count(orb) != 0) throw new Exception($"Failed {orb}");
            var next = b.Worn(GearSlot.Weapon)!;
            if (next.Bonus == blade.Bonus || b.Skills.Source(Skill.Frost) != next || b.Damage != 10 + next.Bonus.PhysicalDamage)
                throw new Exception("Reforge lost links or stats");
            blade = next;
        }
        if (!b.CollectOrb(Orb.Alchemy) || b.ApplyOrb(Orb.Alchemy, blade) || b.Count(Orb.Alchemy) != 1)
            throw new Exception("Invalid use consumed orb");
        var spare = Crafting.Roll(GearSlot.Boots, Quality.Common, random, 8);
        b.Store(spare);
        if (!b.ApplyOrb(Orb.Alchemy, spare) || b.Items[0] is not { RequiredLevel: 8, Quality: Quality.Rare })
            throw new Exception("Alchemy changed requirement");
        spare = b.Items[0];
        if (!b.Transfer(spare, true) || b.Store(spare) || b.Recycle(spare)) throw new Exception("Stash duplicated gear");
        while (!b.BagFull) b.Store(Crafting.Roll(GearSlot.Gloves, Quality.Common, random));
        if (b.Transfer(spare, false) || b.Stash.Count != 1) throw new Exception("Full backpack lost item");
        b.SellAll();
        if (!b.Transfer(spare, false) || b.Items[0] != spare) throw new Exception("Withdrawal failed");
    }

    private static void CheckCurrencySlots()
    {
        var shards = new CharacterBuild();
        shards.RecycleAll();
        for (int i = 0; i < 9; i++) shards.Store(new Gear("Ring", GearSlot.Ring, new(), Quality.Magic));
        shards.Store(new Gear("Boots", GearSlot.Boots, new(), Quality.Rare));
        if (shards.RecycleAll() != new SalvageYield(0,18,1) || shards.UsedSlots != 2 ||
            shards.StackAt(0) != Currency.AlterationShard || shards.StackAt(1) != Currency.ChaosShard)
            throw new Exception("Shard stacks");
        shards.MoveCurrency(Currency.ChaosShard, true);
        var loaded = new CharacterBuild();
        loaded.Restore(shards.Capture());
        loaded.ChangeCurrency(Currency.ChaosShard, 19);
        loaded.MoveCurrency(Currency.ChaosShard, false);
        var ring = new Gear("Ring", GearSlot.Ring, new(), Quality.Magic);
        loaded.Store(ring);
        if (!loaded.Recycle(ring) || loaded.Count(Orb.Alteration) != 1 || loaded.Count(Orb.Chaos) != 1 ||
            loaded.UsedSlots != 2 || loaded.Amount(Currency.ChaosShard) + loaded.Amount(Currency.AlterationShard) != 0)
            throw new Exception("Automatic shard conversion after save and withdrawal");
        loaded.ChangeCurrency(Currency.ChaosShard, 19);
        loaded.MoveCurrency(Currency.ChaosShard, true);
        loaded.MoveCurrency(Currency.Chaos, true);
        loaded.ChangeCurrency(Currency.ChaosShard, 3);
        while (!loaded.BagFull) loaded.Store(new Gear("Full", GearSlot.Belt, new()));
        loaded.MoveCurrency(Currency.ChaosShard, false);
        if (loaded.Amount(Currency.ChaosShard, true) != 19 || loaded.Amount(Currency.ChaosShard) != 3)
            throw new Exception("Full bag must preserve stored shards when both stacks need space");
        var bag = new CharacterBuild();
        bag.CollectGold(20);
        bag.RecycleAll();
        if (!bag.BuyScroll() || !bag.MakeScroll() || !bag.CollectOrb(Orb.Chaos) ||
            bag.UsedSlots != 2 || bag.StackAt(0) != Currency.Scroll || bag.StackAt(1) != Currency.Chaos)
            throw new Exception("Currency stacks did not occupy two slots");
        bag.MoveCurrency(Currency.Scroll, true);
        while (!bag.BagFull) bag.Store(new Gear("Spare", GearSlot.Belt, new()));
        int gold = bag.Gold;
        var materials = bag.Materials;
        bag.MoveCurrency(Currency.Scroll, false);
        if (bag.Scrolls != 0 || bag.Amount(Currency.Scroll, true) != 2 || bag.BuyScroll() || bag.MakeScroll() ||
            bag.Gold != gold || bag.Materials != materials || bag.CollectOrb(Orb.Regal))
            throw new Exception("Full bag accepted a new stack or spent resources");
        if (!bag.CollectOrb(Orb.Chaos) || bag.Count(Orb.Chaos) != 2 || bag.UsedSlots != CharacterBuild.Capacity)
            throw new Exception("Failed to merge into a full bag");
        var flask = new Gear("Life flask", GearSlot.Flask, new());
        if (!bag.Pickup(flask) || bag.Worn(GearSlot.Flask) != flask || !bag.BagFull)
            throw new Exception("Empty flask slot should accept pickup with a full pack");
        bag.SellAll();
        if (bag.UsedSlots != 1 || bag.Count(Orb.Chaos) != 2) throw new Exception("Bulk sale lost currency");
        bag.MoveCurrency(Currency.Chaos, true);
        if (bag.UsedSlots != 0) throw new Exception("Empty stack retained slot");
    }

    private static void CheckRollRanges()
    {
        static void Check(Gear item)
        {
            if (item.Rolls.Any(r => r.Tier < GearRoll.BestTier(item.RequiredLevel) || r.Tier > 4 || r.Minimum >= r.Maximum || r.Value < r.Minimum || r.Value > r.Maximum) ||
                item.Details.Contains(item.Quality.ToString()) || item.Ranges.Contains("Fixed") ||
                !SavedGear.From(item).Restore().Rolls.SequenceEqual(item.Rolls))
                throw new Exception($"Invalid gear ranges or display for {item.Name}");
        }
        foreach (var role in Enum.GetValues<Archetype>())
        {
            var hero = new CharacterBuild();
            hero.ChooseStartingWeapons(role);
            foreach (var item in hero.Items) Check(item);
        }
        var random = new Random(38);
        foreach (int level in new[] { 1, 4, 5, 8, 9, 12, 13, 100 })
        {
            int highest = level >= 13 ? 4 : level >= 9 ? 3 : level >= 5 ? 2 : 1;
            var tiers = Enumerable.Range(0, 100).SelectMany(_ => Crafting.Roll(GearSlot.Weapon, Quality.Rare,
                random, level, weapon: WeaponType.Sword).Rolls).GroupBy(r => r.Stat);
            foreach (var group in tiers.Where(g => g.Key is GearStat.PhysicalDamage or GearStat.AttackSpeed))
                if (!group.Select(r => r.Tier).ToHashSet().SetEquals(Enumerable.Range(5 - highest, highest)))
                    throw new Exception($"Incorrect tier pool at level {level}");
        }
        foreach (int level in new[] { 1, 5, 9, 13, 100 })
        foreach (var slot in Crafting.Bases)
        foreach (var stat in Enum.GetValues<GearAttribute>())
        foreach (var quality in Enum.GetValues<Quality>())
        {
            var item = Crafting.Roll(slot, quality, random, level, attribute: stat);
            Check(item);
            if (Crafting.CanApply(item, Orb.Regal)) Check(Crafting.Reforge(item, Orb.Regal, random));
        }
        var legacy = SavedGear.From(Gear.FromRolls("Legacy", GearSlot.Weapon, Quality.Common, 13,
            [new(GearStat.PhysicalDamage, 7, 6, 8, 4)])) with { BestTierFirst = false };
        var migrated = legacy.Restore();
        if (migrated.Rolls.Single() is not { Value: 7, Tier: 1, Minimum: 6, Maximum: 8 } ||
            SavedGear.From(migrated).Restore().Rolls.Single().Tier != 1) throw new Exception("Reversed legacy tier twice");
        var old = Gear.FromRolls("Old boots", GearSlot.Boots, Quality.Common, 9,
            [new(GearStat.Armor, 2, 2, 2, 0, Affix.Implicit)]);
        Check(old);
        if (old.Rolls.Single() is not { Value: 2, Tier: 2 }) throw new Exception("Old roll migration failed");
    }

    private static void CheckIdentification()
    {
        CheckRollRanges();
        CheckCurrencySlots();
        var build = new CharacterBuild();
        var random = new Random(9);
        var gear = Crafting.Roll(GearSlot.Ring, Quality.Magic, random);
        gear.Identified = false;
        build.Store(gear);
        build.CollectGold(100);
        if (build.Toggle(gear) || Crafting.CanApply(gear, Orb.Regal) || build.Identify(gear) || build.MakeScroll() ||
            gear.Details.Contains(gear.Bonus.Description)) throw new Exception("Unidentified item leak");
        build.Recycle(build.Items[0]);
        build.Recycle(build.Items[0]);
        if (!build.MakeScroll() || build.Materials != default) throw new Exception("Common salvage conversion");
        build.TransferSupplies(true);
        if (build.Identify(gear) || build.Amount(Currency.Scroll,true) != 1) throw new Exception("Stored scroll spent");
        build.TransferSupplies(false);
        if (!build.Identify(gear) || build.Scrolls != 0 || build.Identify(gear) || !build.Toggle(gear))
            throw new Exception("Identification cost");
        foreach (var orb in Enum.GetValues<Orb>())
        {
            for (int i = 0; i < 2; i++) build.Store(Crafting.Roll(GearSlot.Ring, Quality.Rare, random));
            build.RecycleAll();
            if (!build.CollectOrb(orb)) throw new Exception("Orb pickup failed");
            build.TransferSupplies(true);
            if (build.Count(orb) != 0) throw new Exception("Orb deposit failed");
            build.TransferSupplies(false);
            if (build.Count(orb) != 1) throw new Exception("Orb withdrawal failed");
        }
        for (int i = 0; i < 300; i++)
        {
            var item = Loot.Roll(3, random, 8).Item;
            if (item == null) continue;
            if (item.RequiredLevel != 8 || item.Identified != (item.Quality == Quality.Common) || item.Bonus != GearRoll.Total(item.Rolls))
                throw new Exception("Drop quality or roll totals");
            foreach (var roll in item.Rolls)
                if (roll.Value < roll.Minimum || roll.Value > roll.Maximum) throw new Exception("Roll outside tier");
        }
    }

    private static void CheckShopAndSupports()
    {
        var random = new Random(53);
        foreach (var stat in Enum.GetValues<GearAttribute>())
        {
            var wearer = new CharacterBuild();
            var relic = new Stock(GearSlot.Trinket, stat, Active: true).Roll(1, random);
            if (!wearer.Store(relic) || !wearer.Toggle(relic)) throw new Exception("Active trinket setup");
            int phys = wearer.PhysicalDamage, spell = wearer.SpellDamage;
            if (!wearer.UseTrinket(0) || wearer.UseTrinket(0) ||
                stat == GearAttribute.Str && (wearer.Armor < 3 || wearer.Mitigate(100, IncomingDamage.Fire) != 60) ||
                stat == GearAttribute.Dex && (phys <= 10 || wearer.PhysicalDamage != phys + 18) ||
                stat == GearAttribute.Int && (spell <= 10 || wearer.SpellDamage != spell + 18))
                throw new Exception("Trinket use or cooldown");
            var loaded = new CharacterBuild();
            loaded.Restore(wearer.Capture());
            if (loaded.TrinketTime(stat) != 30 || loaded.Worn(GearSlot.Trinket)?.ActiveTrinket != true)
                throw new Exception("Trinket save");
            loaded.TickTrinkets(6);
            if (loaded.PhysicalDamage != phys || loaded.SpellDamage != spell || loaded.UseTrinket(0) ||
                loaded.Mitigate(100, IncomingDamage.Fire) != 100) throw new Exception("Active trinket expiry");
            loaded.TickTrinkets(24);
            if (!loaded.UseTrinket(0)) throw new Exception("Trinket cooldown did not end");
        }
        var bases = Trade.Catalog.Values.SelectMany(group => group).ToArray();
        if (bases.Select(stock => stock.Id).Distinct().Count() != 45 ||
            !Crafting.Bases.All(slot => bases.Any(stock => stock.Slot == slot)))
            throw new Exception("Merchant catalog incomplete");
        foreach (var stock in bases)
        {
            var preview = stock.Preview(9);
            var item = stock.Roll(9, random);
            if (preview.Name != item.Name || preview.TypeLabel != item.TypeLabel ||
                item.RequiredLevel != 9 || item.Flask != preview.Flask || item.Quality == Quality.Common)
                throw new Exception("Mara changed the selected base");
        }
        int rares = Enumerable.Range(0, 1000).Count(_ => Stock.Blade.Roll(1, random).Quality == Quality.Rare);
        if (rares < 150 || rares > 250) throw new Exception("Unexpected rarity weighting");
        var customer = new CharacterBuild();
        customer.CollectGold(100);
        customer.Buy(Stock.Greatsword);
        var resumed = new CharacterBuild();
        resumed.Restore(customer.Capture());
        if (resumed.Buy(Stock.Greatsword) || resumed.Gold != 75) throw new Exception("Lost sold stock");
        for (int i = 0; i < 4; i++) resumed.RewardKill(0);
        if (!resumed.Buy(Stock.Greatsword) || resumed.Items[^1].RequiredLevel != 2)
            throw new Exception("Level restock failed");

        foreach (var (skill, support, mana, faster) in new[]
        {
            (Skill.Cleave, Support.MeleePhysical, 1, false), (Skill.Stab, Support.IronGrip, 2, false),
            (Skill.Rain, Support.FasterAttacks, 1, true), (Skill.Lance, Support.ViciousProjectiles, 2, false),
            (Skill.Frostbolt, Support.FasterCasting, 1, true), (Skill.Inferno, Support.SpellPower, 2, false)
        })
        {
            var build = new CharacterBuild();
            build.CollectGold(50);
            var gear = build.Items[2];
            var book = build.Skills;
            if (!build.Toggle(gear) || !build.BuySkill(skill) || !build.BuySupport(support) ||
                !book.Socket(gear, 0, book.ActiveGem(skill)!)) throw new Exception("Starter link setup");
            var before = book.Effective(skill);
            int power = book.Power(skill, build.Stats, 10);
            if (!book.Socket(gear, 1, book.Stored(support)!) || book.Effective(skill).Mana != before.Mana + mana ||
                (faster ? book.Effective(skill).Cooldown >= before.Cooldown : book.Power(skill, build.Stats, 10) <= power) ||
                SkillBook.Compatible(SkillBook.IsSpell(skill) ? Skill.Cleave : Skill.Inferno, support))
                throw new Exception($"Bad support effect {support}");
        }
    }

    private static void CheckProgression()
    {
        int previous = 0;
        for (int level = 1; level < CharacterBuild.MaxLevel; level++)
        {
            int required = CharacterBuild.RequiredXP(level);
            if (required <= previous) throw new Exception("Non-increasing level cost");
            previous = required;
        }
        var veteran = new CharacterBuild();
        veteran.Restore(new CharacterBuild().Capture() with { Level = CharacterBuild.MaxLevel - 1, Experience = previous - 1 });
        veteran.CollectGold(20);
        var armor = veteran.Items[2];
        veteran.Toggle(armor);
        veteran.BuySkill(Skill.Frost);
        var gem = veteran.Skills.ActiveGem(Skill.Frost)!;
        veteran.Skills.Socket(armor, 0, gem);
        int points = veteran.Points, levels = 0;
        veteran.LeveledUp += () => levels++;
        veteran.RewardKill(0);
        veteran.RewardKill(0);
        if (!veteran.AtMaxLevel || veteran.Level != CharacterBuild.MaxLevel || veteran.Experience != 0 ||
            veteran.Points != points + 1 || levels != 1 || gem.Experience != 60 || !veteran.Progress.Contains("MAX"))
            throw new Exception("Character cap or ongoing gem XP");
        var capped = new CharacterBuild();
        capped.Restore(veteran.Capture());
        if (!capped.AtMaxLevel || capped.Experience != 0 ||
            Loot.Roll(2, new Random(1), 150, Atlas.Regicide, true).Item?.RequiredLevel != CharacterBuild.MaxLevel)
            throw new Exception("Cap persistence or endless loot requirements");

        var build = new CharacterBuild();
        if (build.RefreshStock() || build.Gold != 0) throw new Exception("Free refresh");
        build.Learn(0);
        for (int i = 0; i < 4; i++) build.RewardKill(0);
        if (build.Level != 2 || build.Experience != 20 || build.Points != 3)
            throw new Exception("XP carryover or point allocation failed");
        build.Reset();
        if (!build.Learned(0)) throw new Exception("Free refund");
        build.CollectGold(1);
        build.Reset();
        if (build.Gold != 0 || build.ClassPoints != 0) throw new Exception("Refund cost or pool");
        if (build.Points != 4) throw new Exception("Refund lost level points");

        var relic = new Gear("Relic", GearSlot.Charm, new Bonus(Guard: 1), Quality.Rare);
        build.Store(relic);
        if (!build.Recycle(relic) || build.Recycle(relic)) throw new Exception("Duplicate salvage");
        build.Recycle(build.Items[0]);
        build.Recycle(build.Items[0]);
        if (build.Materials != new Materials(2,0) || build.Amount(Currency.ChaosShard) != 1)
            throw new Exception("Rare salvage failed");
        build.ChangeCurrency(Currency.Iron, 9);
        for (int i = 0; i < 3; i++)
            if (!build.RefineDust()) throw new Exception("Dust refining failed");
        while (!build.BagFull)
            build.Store(new Gear("Spare", GearSlot.Weapon, new Bonus(PhysicalDamage: 1)));
        var original = build.Items[0];
        build.Toggle(original);
        build.Store(new Gear("Replacement", original.Slot, new Bonus(Guard: 2)));
        var replacement = build.Items[^1];
        if (!build.Toggle(replacement) || build.Items[^1] != original || !build.Toggle(original) ||
            !build.Equipped(original) || build.UsedSlots != CharacterBuild.Capacity)
            throw new Exception("Full bag swap");
        if (build.Craft(GearSlot.Charm, Quality.Rare) != null || build.Materials != new Materials(5,3))
            throw new Exception("Full bag consumed materials");
        build.Sell(build.Items[0]);
        var result = build.Craft(GearSlot.Charm, Quality.Rare);
        if (result is not { Quality: Quality.Rare, Bonus: { PhysicalDamage: > 0, Guard: > 0, MoveSpeed: > 0 } } ||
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

    private bool Swinging() => GetNode("Crypt").GetChildren().OfType<AttackEffect>().Any(a => a.Attack == BasicAttack.Swing);

    private void SetSwing(bool pressed) => GetViewport().PushInput(new InputEventMouseButton
        { Position = GetNodeOrNull<Hollow>("Crypt/East")?.GetGlobalTransformWithCanvas().Origin ?? new Vector2(900,360), ButtonIndex = MouseButton.Right, Pressed = pressed }, true);

    private void Swing()
    {
        SetSwing(true);
        SetSwing(false);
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
                    CheckSpecializations();
                    CheckShopAndSupports();
                    CheckProgression();
                    CheckGear();
                    CheckIdentification();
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
                    if (!east.WindingUp || player.Health.Current != 87 || player.Shield.Current != 150)
                        throw new Exception($"Expected chase and windup at {east.Position}");
                    break;
                case 140:
                    if (player.Health.Current != 87 || player.Shield.Current != 50) throw new Exception("Expected melee strike and windup damage");
                    Swing();
                    break;
                case 141:
                    Swing();
                    break;
                case 145:
                    var flask = Crafting.Roll(GearSlot.Flask, Quality.Common, new Random(4));
                    flask.Charges = 3;
                    if (!player.Build.Store(flask) || !player.Build.Toggle(flask)) throw new Exception("Flask equip failed");
                    if (east.Health.Current != 20) throw new Exception("Swing cooldown failed");
                    break;
                case 172:
                case 204:
                    Swing();
                    break;
                case 208:
                    if (east != null) throw new Exception("Dead Hollow still present");
                    if (player.Build.Experience != 30 || player.Build.Points != 3 || player.Build.Worn(GearSlot.Flask)!.Charges != 4)
                        throw new Exception("Kill rewards missing");
                    break;
                case 235:
                    player.Position = new(0,96);
                    Input.ActionPress("move_right");
                    SetSwing(true);
                    break;
                case 255:
                    if (Swinging()) throw new Exception("Swing repeated before cooldown");
                    break;
                case 269:
                    if (!Swinging()) throw new Exception("Held swing failed while moving");
                    Input.ActionRelease("move_right");
                    SetSwing(false);
                    break;
                case 290:
                    if (Swinging()) throw new Exception("Swing continued after release");
                    SetSwing(true);
                    GetTree().Paused = true;
                    GetTree().Paused = false;
                    break;
                case 294:
                    if (Swinging()) throw new Exception("Pause did not cancel swing");
                    west.ResetPatrol();
                    player.Health.SetCurrent(1);
                    player.Shield.SetCurrent(0);
                    player.Position = west.Position + new Vector2(24,0);
                    break;
                case 296:
                    if (player.Health.Current != 0) throw new Exception("Close melee did not kill immediately");
                    GD.Print("PASS direct-hit aggro, held swing, release, pause, patrol, chase, windup, damage, swing cooldown, kill and death");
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
