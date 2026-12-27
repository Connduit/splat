using Godot;
using Expedition;
using System;
using System.Linq;
using System.IO;

public partial class ExpeditionTest : Node
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public override void _Ready()
    {
        try
        {
            Upgrades();
            Movement();
            Combat();
            Automation();
            LinkedSkills();
            EnemySpells();
            Talents();
            Rewards();
            Campaign();
            GD.Print("PASS seeded rooms, pursuit, separation, projectiles, skill talents, death, rewards, saves, crafting and campaign");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }

    private static void Upgrades()
    {
        var pack = new CharacterBuild();
        var hero = new Profile { XP = 570 };
        pack.SyncExpedition(20, 570, 0, true, hero.Stats);
        Check(pack.PackSize == 24 && !pack.ExpandPack(), "Starting pack");
        pack.CollectGold(1950);
        Check(pack.ExpandPack() && pack.PackSize == 30 && pack.ExpandPack() && !pack.ExpandPack(), "Pack upgrades");
        int gold = pack.Gold;
        Check(!pack.BuyFieldKit() && pack.Gold == gold, "Kit needs materials");
        pack.ChangeCurrency(Currency.Iron, 50);
        pack.ChangeCurrency(Currency.Dust, 25);
        pack.ChangeCurrency(Currency.Chaos, 3);
        Check(pack.BuyFieldKit() && pack.Gold == gold - 1500 && !pack.BuyFieldKit(), "Kit purchase");
        var restored = new CharacterBuild();
        restored.SyncExpedition(20, 570, 0, true, hero.Stats);
        restored.Restore(pack.Capture());
        Check(restored.PackSize == 36 && restored.FieldKit, "Saved upgrades");
        var low = new Battle(new(31, Route.Vigil), new());
        var high = new Battle(new(31, Route.Vigil), hero);
        low.Hurt(10);
        high.Hurt(10);
        Check(high.Enemies[0].Maximum > low.Enemies[0].Maximum &&
            high.Life.Maximum - high.Life.Current > low.Life.Maximum - low.Life.Current, "Mob level scaling");
    }

    private static void Movement()
    {
        var lengths = new System.Collections.Generic.HashSet<int>();
        for (int i = 0; i < 40; i++)
        {
            var run = new Journey(i, Route.Vault);
            lengths.Add(run.Rooms);
            for (; run.Room < run.Rooms; run.Room++)
            {
                var a = new Chamber(run);
                var b = new Chamber(run);
                Check(a.Pillars.SequenceEqual(b.Pillars) && a.Gate == b.Gate && a.Reachable(Vector2.Zero), "Layout");
            }
        }
        Check(lengths.Count == 3, "Dungeon lengths");
        var grid = new Battle(new(87, Route.Vigil), new());
        var naive = new Battle(new(87, Route.Vigil), new()) { UseGrid = false };
        Check(grid.Enemies.Select(e => e.Point).SequenceEqual(naive.Enemies.Select(e => e.Point)), "Spawn replay");
        foreach (var b in new[] { grid, naive })
        {
            b.Enemies.Clear();
            b.Enemies.Add(new(new(382, 192), Kind.Shade, 10));
            b.Enemies.Add(new(new(385, 193), Kind.Shade, 10));
        }
        for (int i = 0; i < 420; i++)
        {
            grid.Move(1f / 60, Vector2.Zero);
            naive.Move(1f / 60, Vector2.Zero);
            for (int j = 0; j < 2; j++)
            {
                var p = grid.Enemies[j].Point;
                Check(grid.Map.Clear(p) && p.DistanceTo(naive.Enemies[j].Point) < .01f, "Grid parity");
            }
        }
        Check(grid.Enemies.All(e => e.Point.Length() < 48), "Pillar detour");
        Check(grid.Enemies[0].Point.DistanceTo(grid.Enemies[1].Point) > 15, "Separation");
    }

    private static void LinkedSkills()
    {
        var build = new CharacterBuild();
        build.SyncExpedition(1, 0, 0, false, new(15, 15, 15));
        build.CollectGold(100);
        var armor = build.Items[2];
        var book = build.Skills;
        Check(build.Toggle(armor), "Equip body armor");
        Skill[] skills = [Skill.Frost, Skill.Lance, Skill.Cleave, Skill.Stab, Skill.Inferno];
        for (int i = 0; i < skills.Length; i++)
            Check(build.BuySkill(skills[i]) && book.Socket(armor, i, book.ActiveGem(skills[i])!) &&
                book[i] == skills[i], "Automatic bar assignment");
        Check(build.BuySupport(Support.Haste) && book.Socket(armor, 5, book.Stored(Support.Haste)!), "Shared link");
        var mana = new ResourcePool(200);
        foreach (var skill in skills)
            Check(book.Linked(skill).HasFlag(Support.Haste) && book.TrySpend(skill, mana), "Independent linked cast");
        var weapon = build.Items[0];
        Check(build.Toggle(weapon), "Equip one-hand weapon");
        book.Remove(armor, 1);
        book.Remove(armor, 2);
        Check(book.Socket(weapon, 0, book.ActiveGem(Skill.Lance)!) &&
            book.Socket(weapon, 1, book.ActiveGem(Skill.Cleave)!), "Two attacks in one weapon");
        book.Tick(5);
        Check(book.TrySpend(Skill.Lance, mana) && book.TrySpend(Skill.Cleave, mana), "Weapon casts");
        book.Remove(armor, 0);
        Check(book[0] == null && book[4] == Skill.Inferno && book.Linked(Skill.Stab) == Support.Haste,
            "Removing one skill must preserve others");
    }

    private static void EnemySpells()
    {
        foreach (var ability in Enum.GetValues<EnemyAbility>())
        {
            var battle = new Battle(new(31, Route.Vigil), new());
            battle.Enemies.Clear();
            var caster = ability switch
            {
                EnemyAbility.Pyre => new Foe(Vector2.Zero, Kind.Warden, 50),
                EnemyAbility.Surge => new Foe(Vector2.Zero, Kind.Warden, 50) { Phase = 1 },
                EnemyAbility.Bell => new Foe(Vector2.Zero, Kind.Warden, 50) { Phase = 2 },
                _ => new Foe(Vector2.Zero, Kind.Hexer, 50) { Special = ability }
            };
            caster.Cooldown = 0;
            battle.Enemies.Add(caster);
            var ally = new Foe(new(60, 0), Kind.Shade, 40) { HP = 10, Cooldown = 10 };
            battle.Enemies.Add(ally);
            var player = new Vector2(100, 0);
            int life = battle.Life.Current;
            battle.Tick(.01f, player, Vector2.Up, false);
            Check(caster.Casting == ability && caster.Warnings.Length > 0 && battle.Life.Current == life,
                $"Telegraph {ability}");
            for (int tick = 0; tick < 90; tick++) battle.Tick(1f / 60, player, Vector2.Up, false);
            Check(ability == EnemyAbility.MendPack ? ally.HP > 10 && battle.Life.Current == life :
                battle.Life.Current < life, $"Resolve {ability}");
        }
    }

    private static void Automation()
    {
        var build = new CharacterBuild();
        build.CollectGold(20);
        var armor = build.Items[2];
        var book = build.Skills;
        Check(build.Toggle(armor) && build.BuySkill(Skill.Frost) && build.BuySupport(Support.AutoCast)
            && book.Socket(armor, 0, book.ActiveGem(Skill.Frost)!), "Auto Cast setup");
        var fight = new Battle(new(31, Route.Vigil), new(), build: build);
        fight.Enemies.Clear();
        var target = new Foe(new(40, 0), Kind.Shade, 100);
        fight.Enemies.Add(target);
        var mana = new ResourcePool(40);
        bool Trigger() => fight.TryAutoCast(Skill.Frost, Vector2.Zero, mana, out _);
        Check(!Trigger(), "Unlinked skill triggered");
        Check(book.Socket(armor, 1, book.Stored(Support.AutoCast)!), "Link Auto Cast");
        book.Equip(Skill.Frost, 4);
        target.Point = new(180, 0);
        Check(!Trigger() && mana.Current == 40, "Out of range trigger");
        target.Point = new(40, 0);
        mana.SetCurrent(0);
        Check(!Trigger(), "Trigger without mana");
        mana.SetCurrent(40);
        Check(Trigger() && !Trigger() && mana.Current == 28, "Secondary bar, mana and cooldown");
        book.Tick(5);
        book.Remove(armor, 1);
        Check(!Trigger(), "Removed support still triggered");
    }

    private static void Combat()
    {
        var field = new Battle(new Journey(55, Route.Vigil), new(), build: new CharacterBuild());
        var item = new Gear("Band", GearSlot.Ring, new());
        field.GroundGear.Add((Vector2.Zero, item, .35f));
        field.Tick(.4f, Vector2.Zero, Vector2.Right, false);
        field.Tick(.01f, new Vector2(150, 0), Vector2.Right, false);
        Check(field.GroundGear.Count == 1 && field.Run.Gear.Count == 0, "Gear stays on ground");
        field.Tick(.01f, Vector2.Zero, Vector2.Right, false);
        Check(field.GroundGear.Count == 0 && field.Run.Gear.Single() == item, "Gear pickup");
        var r = new Journey(31, Route.Vigil);
        foreach (var role in new[] { Archetype.Warrior, Archetype.Ranger, Archetype.Mage })
        {
            var fight = new Battle(new Journey(31, Route.Vigil), new Profile { Origin = role });
            int attacks = 0;
            fight.Cue += cue => { if (cue == "fire") attacks++; };
            fight.Enemies.Clear();
            var near = new Foe(new(50, 0), Kind.Shade, 100);
            var far = new Foe(new(70, 0), Kind.Shade, 100);
            var behind = new Foe(new(-50, 0), Kind.Shade, 100);
            fight.Enemies.AddRange([near, far, behind]);
            fight.Tick(.08f, Vector2.Zero, Vector2.Right, true);
            int hp = near.HP;
            fight.Tick(.08f, Vector2.Zero, Vector2.Right, true);
            Check(hp < 100 && near.HP == hp, $"{role} hits once per attack");
            Check(behind.HP == 100 && far.HP == 100 && fight.Shots.Count == 0, $"{role} must hit one foe");
            for (int frame = 0; frame < 24; frame++) fight.Tick(1f / 60, Vector2.Zero, Vector2.Right, true);
            Check(attacks == 1, "RMB repeated too quickly");
            for (int frame = 0; frame < 36; frame++) fight.Tick(1f / 60, Vector2.Zero, Vector2.Right, true);
            Check(attacks == 2, "Held RMB cooldown");
            var ranged = new Battle(new Journey(31, Route.Vigil), new Profile { Origin = role });
            ranged.Enemies.Clear();
            var distant = new Foe(new(180, 0), Kind.Shade, 100);
            ranged.Enemies.Add(distant);
            ranged.Tick(.25f, Vector2.Zero, Vector2.Right, true);
            Check((distant.HP < 100) == (role != Archetype.Warrior), $"{role} attack range");
        }
        var b = new Battle(r, new());
        b.Enemies.Clear();
        b.Drops.Add(Vector2.Zero);
        b.Tick(.016f, Vector2.Zero, Vector2.Right, false);
        Check(r.ShardXP == 4 && b.Drops.Count == 0, "Pickup");
        r.Collect(19);
        r.Collect(51);
        Check(r.ShardXP == 74, "Uninterrupted shard progress");
        b.Enemies.Add(new(new(220, 0), Kind.Shade, 100));
        b.Tick(.01f, Vector2.Zero, Vector2.Right, false);
        Check(b.Shots.Count == 0, "Idle characters must not fire");
        b.Tick(.11f, Vector2.Zero, Vector2.Right, true);
        Check(b.Shots.Count == 1 && b.Shots[0].Damage == b.Hero.Damage, "Basic shot");
        b.Shots.Clear();
        var pillar = b.Map.Pillars[0];
        b.Enemies[0].Point = pillar + Vector2.Right * 100;
        b.Shots.Add(new(pillar + Vector2.Left * 100, Vector2.Right, 50));
        b.Tick(.3f, pillar + Vector2.Left * 100, Vector2.Up, false);
        Check(b.Enemies[0].HP == 100 && b.Shots.Count == 0, "Swept cover");
        b.Hurt(10);
        Check(b.Life.Current == 75, "Damage");
        int deaths = 0;
        b.Life.Changed += () => { if (b.Life.Current == 0) deaths++; };
        b.Tick(.5f, Vector2.Zero, Vector2.Up, false);
        b.Hurt(1000);
        b.Hurt(1000);
        Check(deaths == 1 && r.Dead, "Death once");
        var retry = new Battle(new(31, Route.Vigil), new());
        Check(retry.Run.ShardXP == 0 && retry.Life.Current == 85, "Retry");
    }

    private static void Rewards()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        var rng = new Random(9);
        Check(new Profile { XP = 52 }.OnDeath().XP == 49, "Death penalty");
        Check(new Profile { XP = 31 }.OnDeath().OnDeath().XP == 30, "Level floor");
        var currency = new Journey(7, Route.Vigil);
        var rolls = new Random(152);
        for (int i = 0; i < 100000; i++) currency.RollCurrency(rolls, Kind.Shade, Difficulty.Normal, Atlas.None);
        var drops = currency.CurrencyDrops;
        Check(drops[Currency.AlterationShard] > drops[Currency.ChaosShard] &&
            drops[Currency.Transmutation] > drops[Currency.Alteration] && drops[Currency.Alteration] > drops[Currency.Alchemy] &&
            drops[Currency.Alchemy] > drops[Currency.Chaos] && drops[Currency.Chaos] > drops[Currency.Regal], "Currency weights");
        int full = drops.Where(p => p.Key is not (Currency.AlterationShard or Currency.ChaosShard)).Sum(p => p.Value);
        Check(full is > 850 and < 1150, "Shade orb rate");
        var crafter = new CharacterBuild();
        crafter.SyncExpedition(1, 0, 0, false, Attributes.For(Archetype.Warrior));
        crafter.ChangeCurrency(Currency.Gold, 80);
        crafter.ChangeCurrency(Currency.Iron, 10);
        var sword = Stock.Blade.Roll(1, rng);
        sword.Identified = false;
        Check(crafter.Pickup(sword) && !crafter.Buy(Stock.Blade) &&
            crafter.Craft(GearSlot.Weapon, Quality.Common) == null &&
            crafter.Gold == 80 && crafter.Materials.Iron == 10, "Locked transactions spent funds");
        crafter.ChangeCurrency(Currency.Scroll, 1);
        Check(crafter.Identify(sword) && crafter.Buy(Stock.Blade) && !crafter.Buy(Stock.Greatsword) &&
            crafter.Craft(GearSlot.Weapon, Quality.Common) != null, "Weapon discovery");
        var boots = new Stock(GearSlot.Boots, GearAttribute.Dex);
        var pair = boots.Roll(1, rng);
        pair.Identified = false;
        Check(crafter.Pickup(pair) && crafter.IdentifyAllAtForge() == 1, "Bram identification");
        var flask = new Stock(GearSlot.Flask, Flask: FlaskKind.Life);
        crafter.Discover(flask.Preview(1));
        Check(crafter.Craft(GearSlot.Flask, Quality.Common)?.Flask == FlaskKind.Life, "Locked flask roll");
        var resumed = new CharacterBuild();
        resumed.Restore(crafter.Capture());
        resumed.SyncExpedition(1, 0, 0, false, Attributes.For(Archetype.Warrior));
        Check(resumed.KnownBase(boots) && resumed.KnownBase(Stock.Blade) &&
            !resumed.KnownBase(new Stock(GearSlot.Boots)) && !resumed.KnownBase(Stock.Greatsword), "Saved discoveries");
        var pending = new Journey(5, Route.Vigil) { Gold = 55, Kills = 12 };
        var hero = new Profile { XP = 22 };
        Check(hero.Extract(pending) == hero, "Premature transfer");
        pending.Finish();
        hero = hero.Extract(pending);
        hero = hero with { Focus = 1, Loadout = crafter.Capture() };
        hero.Save(path);
        File.WriteAllText(path + ".tmp", "interrupted");
        var loaded = Profile.Load(path);
        Check(loaded.Extract(pending) == loaded && loaded.Gold == 55 && loaded.Maps, "Replay receipt");
        Check(loaded.Stats == hero.Stats && loaded.XP == 30 && loaded.Level == 2 && loaded.Mastery == 1, "Profile");
        // Old saves can still contain a separate wand, its support and its bank.
        string json = File.ReadAllText(path);
        File.WriteAllText(path, json.Insert(1, """
            "Pack":[{"Unique":true,"Socket":1}],"Equipped":"00000000-0000-0000-0000-000000000001","Bank":[],"Shards":4,
            """));
        var restored = Profile.Load(path);
        Check(restored.Damage == 19 && restored.Gold == 55 && restored.Loadout!.Bag.Length == crafter.Items.Count,
            "Legacy save kept ordinary gear and ignored obsolete bonuses");
        restored.Save(path);
        Check(!File.ReadAllText(path).Contains("\"Shards\""), "Obsolete currency persisted");
        var loss = new Journey(65, Route.Eclipse) { Gold = 500 };
        loss.Die();
        loss.Finish();
        Check(restored.Extract(loss) == restored, "Death preserves profile");
        File.Delete(path);
    }

    private static void Talents()
    {
        var build = new CharacterBuild();
        var origin = Attributes.For(Archetype.Warrior);
        build.SyncExpedition(10, 270, 5, true, origin);
        build.ChangeCurrency(Currency.Gold, 20);
        var book = build.Skills;
        var frost = book.Effective(Skill.Frost);
        int power = book.Power(Skill.Frost, origin, 10);
        int stab = book.Power(Skill.Stab, origin, 10);
        Check(!build.Train(1) && build.Train(0) && !build.Train(3) && build.Train(1) &&
            build.Train(3) && build.Train(2) && build.Train(24), "Independent skill branches");
        Check(build.Stats == origin && book.Power(Skill.Frost, origin, 10) > power &&
            book.Power(Skill.Stab, origin, 10) > stab && book.Effective(Skill.Frost).Mana < frost.Mana &&
            book.Effective(Skill.Frost).Cooldown < frost.Cooldown, "Skill upgrades");
        Check(!build.RefundTalent(0) && build.RefundTalent(1) && !build.RefundTalent(2) && build.Gold == 19,
            "Either path supports the final talent");
        var combat = new Battle(new Journey(31, Route.Vigil), new Profile(), build: build);
        combat.Enemies.Clear();
        var foe = new Foe(new(40, 0), Kind.Shade, 500);
        combat.Enemies.Add(foe);
        combat.Cast(Skill.Frost, Vector2.Zero, Vector2.Right, Vector2.Right);
        Check(foe.Chill == 2.5f, "Frost talent effect");
        build.Learn(ClassPassives.Start);
        Check(build.ResetTalents() && build.Gold == 15 && build.Points == 12 &&
            !build.Learned(ClassPassives.Start) && build.ClassPoints == 0, "Retired class tree");
        foreach (var branch in Talent.Branches)
        {
            int root = Talent.Index(branch.Skill);
            Check(build.Train(root) && build.Train(root + 2) && build.Train(root + 3), "Focus path");
            int Hit(Vector2 point, Kind kind = Kind.Shade, bool chilled = false, bool wounded = false)
            {
                combat.Enemies.Clear();
                var enemy = new Foe(point, kind, 500) { Chill = chilled ? 1 : 0 };
                if (wounded) enemy.HP = 200;
                combat.Enemies.Add(enemy);
                if (branch.Skill == Skill.Lance) combat.Enemies.Add(new(new(40, 0), Kind.Shade, 500));
                int before = enemy.HP;
                combat.Cast(branch.Skill, Vector2.Zero, Vector2.Zero, Vector2.Right);
                return before - enemy.HP;
            }
            var close = new Vector2(40, 0);
            combat.Life.SetCurrent(50);
            Check(branch.Skill switch
            {
                Skill.Frost => Hit(close) > 0 && combat.Enemies[0].Chill == 2.5f,
                Skill.Frostbolt => Hit(close, chilled: true) > Hit(close),
                Skill.Inferno => Hit(new(90, 0)) > 0,
                Skill.Lance => Hit(new(40, 80)) > 0,
                Skill.Rain => Hit(close, Kind.Warden) > Hit(close),
                Skill.Cleave => Hit(close) > 0 && combat.Life.Current == 51,
                Skill.Stab => Hit(close, wounded: true) > Hit(close),
                _ => false
            }, branch.Name);
            build.ChangeCurrency(Currency.Gold, 3);
            Check(build.ResetTalents(), "Reset branch");
        }
        var old = build.Capture() with { SkillTalents = null, Passives = [0, 1, ClassPassives.Start] };
        var migrated = new CharacterBuild();
        migrated.SyncExpedition(10, 270, 5, true, origin);
        migrated.Restore(old, 5);
        Check(migrated.Points == 12 && !migrated.Learned(0) && !migrated.Learned(ClassPassives.Start) &&
            migrated.Gold == 15, "Legacy shared talent refund");
    }

    private static void Campaign()
    {
        foreach (var route in Enum.GetValues<Route>())
        {
            var run = new Journey(22, route);
            while (!run.Secured)
            {
                var hero = new Profile { Origin = Archetype.Mage };
                if (route != Route.Vigil) hero = hero with { XP = 300, Vitality = 5, Focus = 5 };
                var build = new CharacterBuild { Origin = Archetype.Mage };
                build.SyncExpedition(hero.Level, hero.XP, 0, false, hero.Stats);
                var book = build.Skills;
                if (route != Route.Vigil)
                {
                    build.CollectGold(40);
                    var armor = build.Items[2];
                    Check(build.Toggle(armor) && build.BuySkill(Skill.Frostbolt) &&
                        book.Socket(armor, 0, book.ActiveGem(Skill.Frostbolt)!), "Campaign gem");
                    for (int rank = 0; rank < 5; rank++) build.Train(Talent.Index(Skill.Frostbolt));
                }
                var mana = new ResourcePool(hero.Stats.MaxMana);
                var b = new Battle(run, hero, build: build);
                Check(!b.EnterGate(b.Map.Gate), "Premature gate");
                for (int tick = 0; tick < 3600 && !b.Cleared; tick++)
                {
                    var p = Vector2.Right.Rotated(tick * .03f) * 120;
                    var target = b.Enemies.MinBy(e => e.Point.DistanceTo(p));
                    var direction = p.DirectionTo(target?.Point ?? Vector2.Zero);
                    b.Tick(1f / 60, p, direction, true);
                    book.Tick(1.0 / 60);
                    if (tick % 12 == 0) mana.SetCurrent(mana.Current + 1);
                    if (target != null && book.TrySpend(Skill.Frostbolt, mana))
                        b.Cast(Skill.Frostbolt, p, target.Point - p, direction);
                }
                Check(b.Cleared && !run.Dead, $"Room {route} {run.Room} life {b.Life.Current} left {string.Join(",", b.Enemies.Select(e => e.Point))}");
                Check(!b.EnterGate(Vector2.Zero) && b.EnterGate(b.Map.Gate), "Gate proximity");
            }

            Check(run.Secured && run.Gold > 0, "Boss reward");
        }
    }
}
