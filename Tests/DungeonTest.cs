using Godot;
using System;
using System.Linq;
using System.Diagnostics;

public partial class DungeonTest : Node
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public override void _Ready()
    {
        Check(Province.Crypt.ExperiencePercent(5)==100 && Province.Crypt.ExperiencePercent(6)==90 &&
            Province.Crypt.ExperiencePercent(60)==10 && Province.Woods.ExperiencePercent(6)==100,"zone experience");
        try
        {
            ZoneDifficulty();
            Layouts();
            Expansion();
            Ownership();
            OrbDrops();
            Play();
            WorldRoutes();
            Challenges();
            TierCombat();
            GD.Print("PASS layouts, navigation, room encounters, exits, vault and loss");
            GetTree().Quit();
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            GetTree().Quit(1);
        }
    }

    private static void ZoneDifficulty()
    {
        var common=new EnemyDefinition("Base",80,100,20);
        int lastBatch=0,lastLimit=0,lastHealth=0,lastDamage=0;
        float lastDelay=float.MaxValue;
        foreach (var region in Province.All)
        {
            DungeonDefinition Route(DungeonType type) => Factions.Bind(DungeonDefinition.Create(common,type) with {Region=region});
            var route=Route(DungeonType.Survival);
            var run=new SurvivalRun(42,new Combatant(0,new(300,240,4,1)),new SkillLoadout(),common,route);
            var phase=run.Director.Current;
            var enemy=route.Pool[EnemyRank.Common];
            Check(phase.Batch>lastBatch && phase.Limit>lastLimit && phase.Interval<lastDelay &&
                enemy.MaxHealth>lastHealth && enemy.Damage>lastDamage,"zone progression "+region.Name);
            var sim=new EnemySimulation(100,new CryptBounds(16));
            var spawner=new EnemySpawner(sim);
            run.Director.Step(0,sim,spawner,default);
            Check(sim.Count==phase.Batch,"opening wave "+region.Name);
            run.Director.Step(phase.Interval+.01f,sim,spawner,default);
            Check(sim.Count==2*phase.Batch,"repeat wave "+region.Name);
            var room=Route(DungeonType.Exploration).Encounters[RoomKind.Combat];
            Check(room.Count==region.GroupSize(6) && room.Reinforcements==region.GroupSize(2),"room scaling");
            (lastBatch,lastLimit,lastDelay,lastHealth,lastDamage)=(phase.Batch,phase.Limit,phase.Interval,enemy.MaxHealth,enemy.Damage);
        }
    }

    private static void OrbDrops()
    {
        var loot=new WorldLoot(174){Region=Province.Crown};
        var early=new WorldLoot(174){Region=Province.Crypt};
        int low=0, high=0;
        for (int i=0;i<10000;i++)
        {
            var tier=early.RollMaterial(EnemyRank.Guardian,1);
            Check(tier is 0 or 1 && early.RollOrb(EnemyRank.Guardian)?.Action is null or Method.Roll or Method.Reforge,"early drop limits");
            if (tier>0) low++;
            if (loot.RollMaterial(EnemyRank.Guardian,33)>0) high++;
        }
        Check(low>0 && high>low*2,"zone-scaled materials");
        foreach (var (rank,expected) in new[]{(EnemyRank.Common,500),(EnemyRank.Runner,500),
            (EnemyRank.Elite,10000),(EnemyRank.Guardian,50000)})
        {
            var rolls=Enumerable.Range(0,100000).Select(_=>loot.RollOrb(rank)).OfType<ForgeOrb>().ToArray();
            Check(Math.Abs(rolls.Length-expected)<expected/5,"orb chance "+rank);
            if (rank==EnemyRank.Guardian)
                foreach (var orb in Smithing.Orbs)
                    Check(Math.Abs(rolls.Count(o=>o==orb)*100d/rolls.Length-orb.DropWeight)<1,"weight "+orb.Name);
        }
        var profile=new Profile("Delver",calling:Calling.All[0]);
        var vault=new SessionVault();
        var empty=new LootTable(0,0,0);
        foreach (var reason in new[]{ExitReason.Extracted,ExitReason.Death,ExitReason.Abandoned,ExitReason.Completed})
        {
            var id=Guid.NewGuid();
            var gear=profile.Begin(id);
            vault.Begin(gear,1);
            for (int i=0;i<100 && loot.Drops.Length==0;i++) loot.Reward(EnemyRank.Guardian,default,1,empty);
            int tier=loot.Drops[0].StockTier;
            int before=profile.Pack.Stock(tier);
            loot.Sweep(default,gear);
            Check(loot.Drops.Length==0 && gear.Stock(tier)==before+1,"orb sweep");
            var result=vault.Finish(id,gear,reason)!;
            Check(result.StockFinds[tier]==1 && profile.Commit(result,1,false)>=0 &&
                profile.Commit(result,1,false)<0,"settle orb once");
            profile=Profile.Restore(profile.Capture());
            Check(profile.Pack.Stock(tier)==before+(reason is ExitReason.Extracted or ExitReason.Completed ? 1 : 0),
                "persist earned orbs only "+reason);
        }
        var prize=profile.Begin(Guid.NewGuid());
        vault.Begin(prize,1);
        while (prize.Free>=0) Check(prize.Add(ItemGenerator.Fixed(ItemCatalog.Items.First())),"fill pack");
        var missing=Smithing.Orbs.First(o=>prize.Stock(o.Tier)==0);
        Check(!prize.CollectStock(missing.Tier),"full pack rejects new stack");
        for (int i=0;i<100 && prize.Stock(missing.Tier)==0;i++)
            loot.Reward(EnemyRank.Guardian,default,1,empty,prize);
        Check(prize.Stock(missing.Tier)>0 && prize.CollectStock(missing.Tier),"guardian prize and existing stack");
    }

    private static void Layouts()
    {
        var config = DungeonDefinition.Create(new("test", 120, 30), DungeonType.Exploration).Layout!;
        for (int seed = 0; seed < 100; seed++)
        {
            var settings = config with { Count = 6 + seed % 19, Branch = seed % 2 == 0 };
            var a = DungeonLayout.Generate(settings, seed);
            var b = DungeonLayout.Generate(settings, seed);
            Check(a.Rooms.SequenceEqual(b.Rooms) && a.Floor.SetEquals(b.Floor) &&
                a.Rooms.Count == settings.Count && a.Rooms.Select(r => r.Cell).Distinct().Count() == settings.Count,
                "seed or overlap");
            Check(a.Rooms[0].Template.Kind == RoomKind.Entrance && a.Rooms[2].Template.Kind == RoomKind.Extraction,
                "early gate");
            foreach (var r in a.Rooms.Skip(1))
                Check(r.Parent < r.Index && r.Cell.DistanceSquaredTo(a.Rooms[r.Parent].Cell) == 1, "connected");
        }
        var map = DungeonLayout.Generate(config, 548210083);
        var bounds = new CryptBounds(10) { Layout = map };
        Check(map.Trace(default, new(-450,0)) < 1 && !bounds.Contains(new(-324,0)), "wall");
        var sim = new EnemySimulation(1000, bounds);
        var start = map.Rooms.Single(r => r.Template.Kind == RoomKind.Final).Center;
        Check(sim.TrySpawn(new("runner", 140, 20), start, default), "spawn");
        for (int i = 0; i < 3600 && sim.Active[0].Position.Length() > 45; i++)
        {
            sim.Step(default, 1f / 60);
            Check(bounds.Contains(sim.Active[0].Position), "navigation left floor");
        }
        Check(sim.Active[0].Position.Length() < 46, $"failed pursuit {sim.Active[0].Position}");
        sim.Clear();
        foreach (var cell in map.Floor)
            sim.TrySpawn(new("crowd", 100, 30), (Vector2)cell * DungeonLayout.Tile, default);
        int count = sim.Count;
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 240; i++) sim.Step(default, 1f / 60);
        GD.Print($"{count} vault enemies, 240 steps mean {timer.Elapsed.TotalMilliseconds / 240:F3} ms");
        foreach (var enemy in sim.Active) Check(bounds.Contains(enemy.Position), "crowd collision");
    }

    private static void Expansion()
    {
        var templates=new System.Collections.Generic.HashSet<string>();
        var units=new System.Collections.Generic.HashSet<string>();
        foreach (var zone in Province.All)
        foreach (var card in RouteCard.All)
        {
            var route=Factions.Bind(DungeonDefinition.Create(new("base",120,30),card.Type) with { Region=zone });
            var basis=route.Pool[EnemyRank.Common];
            units.Add(basis.Name);
            units.Add(route.Pool[EnemyRank.Runner].Name);
            for(int i=2;i<=8;i++) units.Add(Factions.Unit(basis,i).Name);
            if (route.Layout is not {} layout) continue;
            for (int seed=0;seed<60;seed++)
            {
                var map=DungeonLayout.Generate(layout,seed);
                Check(map.Rooms.SequenceEqual(DungeonLayout.Generate(layout,seed).Rooms),"seed "+zone.Id);
                foreach(var r in map.Rooms)
                {
                    templates.Add(r.Template.Tag);
                    Check(map.Floor.Contains(r.Origin+r.Template.Loot) &&
                        r.Template.Spawns.All(p=>map.Floor.Contains(r.Origin+p)),"anchors");
                }
            }
        }
        Check(templates.Count==102 && units.Count==54,"catalog "+templates.Count+"/"+units.Count);
        GD.Print($"PASS 1080 regional layouts, {templates.Count} templates, {units.Count} faction profiles");
    }

    private static void Ownership()
    {
        var vault = new SessionVault();
        var gear = new Loadout(20);
        var generator = new ItemGenerator(17);
        vault.Begin(gear, 1);
        for (int i = 0; i < 18; i++) Check(gear.Add(generator.Generate(1, ItemCategory.Shield)!), "pack");
        var first = gear.At(2)!;
        Check(gear.Protect(2) && !gear.Protect(3) && gear.Release(0) && gear.At(2) == first, "secure transfer");
        gear.Collect(10, 20);
        var id = Guid.NewGuid();
        Check(vault.Finish(id, gear, ExitReason.Extracted)!.Extracted.Count == 18 &&
            vault.Finish(id, gear, ExitReason.Extracted) == null && vault.Gold == 10, "one settlement");
        gear = new(20);
        vault.Begin(gear, 1);
        Check(vault.Count == 10 && vault.Rotate(gear, 2) && gear.At(2) == first &&
            !gear.Salvage(2, first) && !gear.Protect(2) && gear.Equip(2, GearSlot.Off), "overflow and owned");
        var risk = generator.Generate(2, ItemCategory.Shield)!;
        var safe = generator.Generate(2)!;
        Check(gear.Add(risk) && gear.Equip(2, GearSlot.Off) && gear.At(2) == first && gear.Add(safe) &&
            gear.Protect(10), "replacement");
        var scrap = generator.Generate(2)!;
        Check(gear.Add(scrap) && !gear.Salvage(10, scrap) && gear.At(10)==scrap && gear.Iron==0, "no salvage during a run");
        gear.Collect(1, 2);
        var death = vault.Finish(Guid.NewGuid(), gear, ExitReason.Death)!;
        Check(death.Lost.Count == 2 && death.Lost.Contains(risk) && death.Lost.Contains(scrap) && death.Protected.Single() == safe && death.LostIron == 2 &&
            vault.Count == 19 && vault.Iron == 20 && vault.Gold == 10, "loss and retention");
    }

    private void WorldRoutes()
    {
        var trials=new System.Collections.Generic.HashSet<string>();
        var mode=GD.Load<PackedScene>("res://Scenes/Survival.tscn").Instantiate<SurvivalMode>();
        AddChild(mode);
        foreach (var region in Province.All)
        foreach (var format in new[]{DungeonType.Hunt,DungeonType.Expedition,DungeonType.Exploration})
        for (int variant=0;variant<(format==DungeonType.Exploration ? 10 : format==DungeonType.Expedition ? 2 : 1);variant++)
        {
            mode.Region=region;
            int seed=120+(region==Province.Crypt ? 0 : region==Province.Woods ? 2 : 4)+(format==DungeonType.Expedition ? 1 : 0);
            if (format==DungeonType.Exploration) seed=120+variant;
            bool material=format==DungeonType.Exploration && variant==0;
            mode.Challenge=material ? new Contract(region.Id,format,5,seed){Mods=["rush"]} : null;
            mode.NewRun(true,format,seed);
            var arena=mode.GetNode<EnemyArena>("Crypt/Enemies");
            var player=mode.Actor;
            var trip=arena.Expedition!;
            var rooms=trip.Map.Rooms;
            void Visit(Room room)
            {
                player.Position=room.Center;
                trip.Step(.1f);
            }
            void Fight()
            {
                for (int i=0;i<5;i++)
                {
                    foreach (var enemy in arena.Simulation.Active)
                        arena.Combat.Strike(enemy,new(0,DamageType.Physical,9999,0,1),default);
                    arena.Combat.Step(new(player.Position,Vector2.Right,false),Weapon.Sword,.01f);
                    trip.Step(6);
                }
            }
            var final=rooms.Single(r=>r.Template.Kind==RoomKind.Final);
            if (format==DungeonType.Hunt)
            {
                Visit(final);
                Check(arena.Simulation.Count==0 && !trip.Available,"ward");
            }
            Visit(rooms[1]);
            Fight();
            if (format==DungeonType.Expedition)
            {
                trip.Request();
                trip.Request();
                trip.Step(.1f);
                Check(!trip.Available && trip.Caches==1 && trip.Pressure>=2,"optional pressure");
            }
            if (format!=DungeonType.Hunt)
            {
                if (trip.Event?.Id=="lock") { Visit(rooms[3]); trip.Request(); Fight(); }
                Visit(rooms[^1]);
                Fight();
                trip.Request();
                trip.Step(.1f);
                Fight();
                Check(trip.Resolved,"event "+trip.Event?.Id);
                int drops=arena.Loot.Drops.Length;
                trip.Request();
                trip.Step(6);
                Check(arena.Loot.Drops.Length==drops && trip.Remaining==0,"no repeat event");
                if (format==DungeonType.Exploration)
                {
                    trials.Add(trip.Trial!.Id);
                    player.Position=trip.Altar(variant%2);
                    Check(trip.CanInteract,"altar");
                    trip.Request();
                    Check(trip.Stage==1 && !trip.CanInteract,"trial once");
                    Fight();
                    Fight();
                    Check(trip.Conquered && trip.Remaining==0 && arena.Loot.Drops.Length>drops,"trial "+trip.Trial.Id);
                    if (material)
                    {
                        var drop=arena.Loot.Drops[^1].Item!;
                        var receipt=new RewardResult(mode.Run.Id,ExitReason.Extracted,[drop],[],[],0,0,0,0);
                        Check(trip.BankedReagent(receipt) &&
                            !trip.BankedReagent(receipt with { Extracted=[] }) &&
                            !trip.BankedReagent(receipt with { Reason=ExitReason.Death,Extracted=[],Protected=[drop] }),"trial reagent");
                    }
                    trip.Request();
                    Check(trip.Stage==3,"no repeat trial");
                }
            }
            Visit(rooms[2]);
            Visit(rooms[3]);
            if (!trip.Done.Contains(Goal.CollectSeal))
            {
                Check(trip.CanInteract && arena.Simulation.Count==0,"strongbox waits for interaction");
                trip.Request();
                trip.Step(.1f);
                Check(arena.Simulation.Count>0 && !trip.CanInteract,"strongbox guards spawn once");
                Fight();
            }
            if (format==DungeonType.Expedition && variant==0)
            {
                Visit(rooms[2]);
                trip.Request();
                trip.Step(4);
                Check(trip.Result?.Reason==ExitReason.Extracted,"expedition escape");
                continue;
            }
            Visit(rooms.Single(r=>r.Template.Kind==RoomKind.Elite));
            Check(arena.Simulation.Active.ToArray().Any(e=>e.Type.Name==(format==DungeonType.Expedition ? region.Lieutenant : region.Captain)),"captain");
            Fight();
            Visit(final);
            Check(arena.Simulation.Active.ToArray().Any(e=>e.Type.Name==(format==DungeonType.Expedition ? region.Rival : region.Sovereign)),$"regional boss {region.Id} {format} {trip.Notice}");
            Fight();
            trip.Request();
            trip.Step(4);
            Check(trip.Result?.Reason==ExitReason.Completed,"completion "+region.Id+format);
        }
        foreach (var region in Province.All)
        {
            mode.Region=region;
            mode.NewRun(true,DungeonType.Siege,42);
            var defense=mode.GetNode<EnemyArena>("Crypt/Enemies");
            var body=mode.Actor.Body;
            int hp=body.Health;
            defense.Pulse(5.5f,default);
            Check(body.Health==hp,"hazard telegraph");
            defense.Pulse(1.6f,new(240,0));
            Check(body.Health==hp,"escaped hazard");
            defense.Pulse(region==Province.Crypt ? 10.5f : 7.5f,default);
            defense.Pulse(1.6f,default);
            Check(body.Health<hp,"hazard damage");
            var director=mode.Run.Director;
            director.Step(180,defense.Simulation,defense.Spawner,mode.Actor.Position);
            Check(defense.Simulation.TryGet(director.GuardianId,out var ruler),"assault");
            mode.Run.Drops.Add(new(900,900),mode.Run.Required);
            defense.Combat.Strike(ruler,new(0,DamageType.Physical,9999,0,1),default);
            defense._PhysicsProcess(15);
            defense._PhysicsProcess(.016);
            Check(mode.Run.State==RunState.Victory,"bell survived");
            Check(mode.Run.Drops.Active.Count==0 && mode.Run.Level>1 && mode.Run.Pending==0,"victory collects distant XP without draft");
            var loot=new WorldLoot(83){ Region=region };
            var hunt=Factions.Bind(DungeonDefinition.Create(defense.Hollow,DungeonType.Hunt) with { Region=region });
            loot.Reward(EnemyRank.Guardian,default,1,hunt.Pool[EnemyRank.Guardian].Boss!.Reward);
            Check(loot.Drops[0].Item?.Definition.Category==region.Focus,"targeted reward");
        }
        mode.NewRun(true,DungeonType.Siege,54);
        var siege=mode.GetNode<EnemyArena>("Crypt/Enemies");
        Check(siege.Simulation.TrySpawn(siege.Hollow,default,mode.Actor.Position),"raider");
        // Every third ID targets the player instead of the bell.
        if (!siege.Simulation.Raiding(siege.Simulation.Active[^1]))
            Check(siege.Simulation.TrySpawn(siege.Hollow,new Vector2(24,0),mode.Actor.Position),"bell raider");
        siege._PhysicsProcess(15);
        Check(mode.Run.Bell==450,"idle raiders leave bell untouched");
        siege._PhysicsProcess(.016);
        Check(mode.Run.Bell<450,"bell damaged");
        mode.Run.HitBell(450);
        siege._PhysicsProcess(.016);
        Check(mode.Run.State==RunState.Defeat,"bell broken");
        mode.NewRun(true,DungeonType.Delve,23);
        var delve=mode.GetNode<EnemyArena>("Crypt/Enemies");
        for (int floor=1;floor<=2;floor++)
        {
            var director=mode.Run.Director;
            director.Step(30,delve.Simulation,delve.Spawner,mode.Actor.Position);
            Check(delve.Simulation.TryGet(director.GuardianId,out var boss),"floor boss");
            if (floor==2) delve.Combat.Strike(boss,new(0,DamageType.Physical,9999,0,1),default);
            delve._PhysicsProcess(15);
            director.Step(19.5f,delve.Simulation,delve.Spawner,mode.Actor.Position);
            delve._PhysicsProcess(.25);
            Check(!mode.Run.AtLanding && !delve.Simulation.SpawnsClosed,"portals wait for timer");
            int survivors=delve.Simulation.Count;
            delve._PhysicsProcess(.25);
            Check(survivors>0 && delve.Simulation.Count==survivors && mode.Run.AtLanding &&
                delve.Simulation.SpawnsClosed && !delve.Simulation.TrySpawn(delve.Hollow,default,mode.Actor.Position),
                "survivors stay and spawning ends at 50s");
            if (floor==1)
            {
                Check(delve.Simulation.TryGet(boss.Id,out var live) && !live.Body.Dead,"portal with living guardian");
                delve.Combat.Strike(live,new(0,DamageType.Physical,9999,0,1),default);
            }
            delve._PhysicsProcess(.016);
            Check(mode.Run.AtLanding && mode.Run.CanBank==(floor==2),"landing "+floor);
            mode.Run.Drops.Add(mode.Actor.Position, mode.Run.Required);
            delve._PhysicsProcess(.016);
            Check(mode.Run.State==RunState.UpgradeSelection,"landing XP still levels");
            while (mode.Run.State==RunState.UpgradeSelection)
                Check(mode.Run.Choose(mode.Run.Choices,0),"landing upgrade");
            void Press(Key key) => mode._Input(new InputEventKey { Keycode=key, PhysicalKeycode=key, Pressed=true });
            mode.Actor.Position=Vector2.Zero;
            Press(Key.Enter);
            Press(Key.Space);
            Check(mode.Run.AtLanding && mode.Run.State==RunState.Active,"no remote portal");
            mode.Actor.Position=RunPortals.Exit;
            Press(Key.Space);
            if (floor==1)
            {
                Check(mode.Run.State==RunState.Active,"locked bank");
                mode.Actor.Position=RunPortals.Down;
                Press(Key.Space);
                Check(!mode.Run.AtLanding && mode.Run.Depth==2 && !delve.Simulation.SpawnsClosed && delve.Simulation.Count>0 && delve.EntryRemaining>0,"descent starts with idle enemies");
            }
        }
        Check(mode.Run.State==RunState.Victory,"delve bank");
        mode.QueueFree();
        Check(trials.Count==Ordeal.Pool.Length,"trial coverage "+string.Join(",",trials));
        GD.Print("PASS 81 six optional trials, two branches and no repeat payout");
        GD.Print("PASS regional objectives, 15 one-shot events, pressure, siege failure and delve landings");
    }

    private void Play()
    {
        var mode = GD.Load<PackedScene>("res://Scenes/Survival.tscn").Instantiate<SurvivalMode>();
        AddChild(mode);
        mode.Explore(77);
        var arena = mode.GetNode<EnemyArena>("Crypt/Enemies");
        var player = mode.GetNode<Player>("Crypt/Player");
        var trip = arena.Expedition!;
        void Move(Room room)
        {
            player.Position = room.Center;
            trip.Step(.1f);
        }
        Move(trip.Map.Rooms[2]);
        trip.Request();
        trip.Step(3);
        Check(trip.Result == null, "locked");
        foreach (var room in trip.Map.Rooms)
        {
            Move(room);
            if (room.Template.Kind==RoomKind.Treasure)
            {
                Check(!trip.Map.StrongboxOpened && !trip.Done.Contains(Goal.CollectSeal),"approach leaves box closed");
                trip.Request();
                trip.Step(.1f);
                Check(trip.Map.StrongboxOpened && trip.Remaining>0,"open chest and spawn guards");
            }
            for (int wave = 0; wave < 3; wave++)
            {
                foreach (var enemy in arena.Simulation.Active)
                    arena.Combat.Strike(enemy, new Damage(0, DamageType.Physical, 9999, 0, 1), default);
                arena.Combat.Step(new(player.Position, Vector2.Right, false), Weapon.Sword, .01f);
                trip.Step(6);
            }
        }
        Check(trip.Ready && trip.Pressure > 0 && trip.Cleared.Count == 6, "real kills and all goals");
        Move(trip.Map.Rooms[2]);
        trip.Request();
        trip.Step(.6f);
        Check(trip.Extracting && trip.Progress > 0, "channel");
        Move(trip.Map.Rooms[0]);
        Check(!trip.Extracting && trip.Progress == 0 && trip.Result == null, "cancel");
        Move(trip.Map.Rooms.Single(r => r.Template.Kind == RoomKind.Final));
        Check(arena.Loot.Pickup(player.Position, player.Gear), "boss reward");
        Check(mode.Run.Upgrades.Apply(Upgrade.Pool.Single(u => u.Id == "life")) && player.Body.Maximum > 300,
            "temporary health");
        trip.Request();
        trip.Step(3);
        Check(mode.Run.Upgrades.History.Count == 0 && player.Body.Maximum == 300 && arena.Simulation.Count == 0 &&
            arena.Loot.Drops.IsEmpty && mode.Run.Drops.Active.Count == 0, "terminal cleanup");
        var result = trip.Result!;
        Check(result.Reason == ExitReason.Completed && result.Extracted.Count == 1, "completion");
        trip.Request();
        trip.Step(3);
        Check(trip.Result == result, "repeat exit");
        mode.NewRun(false);
        mode.Explore(77);
        var fresh = mode.GetNode<EnemyArena>("Crypt/Enemies").Expedition!;
        Check(fresh.Done.Count == 0 && fresh.Seen.Count == 0 && mode.Run.Level == 1, "isolation");
        if (OS.GetCmdlineUserArgs().Contains("--endurance"))
        {
            arena = mode.GetNode<EnemyArena>("Crypt/Enemies");
            player = mode.GetNode<Player>("Crypt/Player");
            player.Position = fresh.Map.Rooms.Single(r => r.Template.Kind == RoomKind.Final).Center;
            arena.Skills.Automatic = false;
            int guards = 0;
            arena.Combat.Summoned += (_, _) => guards++;
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < 36000; i++)
            {
                player.Body.Restore();
                arena._PhysicsProcess(1.0 / 60);
                if (i is 1200 or 2400)
                {
                    var boss = arena.Simulation.Active.ToArray().Single(e => e.Type.Boss != null);
                    arena.Combat.Strike(boss, new(0, DamageType.Physical, 285, 0, 1), default);
                }
            }
            Check(fresh.Pressure == fresh.Definition.Pressure.Cap && guards is > 0 and <= 4 &&
                fresh.Remaining == arena.Simulation.Count, "sustained boss and tracked guards");
            GD.Print($"Keeper 36000 ticks in {timer.Elapsed.TotalSeconds:F2}s, {guards} guards, {fresh.Remaining} alive");
        }
        fresh.Abandon();
        Check(mode.GetNode<EnemyArena>("Crypt/Enemies").Combat.Warnings.Count == 0, "cancel hazards");
        Check(fresh.Result?.Reason == ExitReason.Abandoned, "abandon");
    }
    private void Challenges()
    {
        foreach(var region in Province.All)
        {
            var mode=GD.Load<PackedScene>("res://Scenes/Survival.tscn").Instantiate<SurvivalMode>();
            mode.Region=region;
            AddChild(mode);
            mode.Challenge=new Contract(region.Id,DungeonType.Hunt,5,7) { Mods=["rush","ward"] };
            mode.NewRun(true,DungeonType.Hunt,7);
            var arena=mode.GetNode<EnemyArena>("Crypt/Enemies");
            var trip=arena.Expedition!;
            var player=mode.Actor;
            var trial=mode.Challenge.Trial!;
            void HitAll()
            {
                foreach(var enemy in arena.Simulation.Active)
                    arena.Combat.Strike(enemy,new(0,DamageType.Physical,99999,0,1),default);
                arena.Combat.Step(new(player.Position,Vector2.Right,false),Weapon.Sword,.016f);
                trip.Step(6);
            }
            foreach(var room in trip.Map.Rooms)
            {
                player.Position=room.Center;
                trip.Step(.1f);
                if(room.Template.Kind==RoomKind.Treasure) { trip.Request(); trip.Step(.1f); HitAll(); }
                if(room.Template.Kind==RoomKind.Final)
                {
                    Check(arena.Simulation.Active.ToArray().Count(e=>e.Type.Name==trial.Beacon)==2,"beacons");
                    HitAll();
                    trip.Step(2);
                    var ruler=arena.Simulation.Active.ToArray().Single(e=>e.Type.Name==trial.Name);
                    // Move out from behind the arena pillars before requesting a windup.
                    var aim=ruler.Position.MoveToward(room.Center,30);
                    arena.Combat.Step(new(aim,Vector2.Right,false),Weapon.Sword,.016f);
                    Check(arena.Combat.Warnings.Count>=3,"pinnacle warning "+region.Id+" "+arena.Combat.Warnings.Count);
                    for(int phase=1;phase<=2;phase++)
                    {
                        arena.Combat.Strike(ruler,new(0,DamageType.Physical,ruler.Body.Maximum*.36f+ruler.Body.Shield+ruler.Body.Barrier,0,1,Penetration:1),default);
                        arena.Simulation.Step(player.Position,.016f);
                        Check(arena.Simulation.TryGet(ruler.Id,out var live) && live.Phase==phase,"pinnacle phases");
                    }
                }
                for(int i=0;i<5;i++) HitAll();
            }
            trip.Request();
            trip.Step(3);
            Check(trip.Result?.Reason==ExitReason.Completed,"pinnacle completion");
            var j=new Journey();
            j.Completed[DungeonType.Hunt]=4;
            j.Record(mode.Run,ExitReason.Completed);
            Check(j.Trials.Contains(trial.Id),"pinnacle record");
            Check(j.Seals[trial.Name]==1,"court seal");
            j.Record(mode.Run,ExitReason.Death);
            Check(j.Seals[trial.Name]==1,"no seal on death");
            j.Seals[trial.Name]=Journey.SealCost;
            var plan=mode.Challenge!;
            var mark=Inscription.All.First(i=>i.Boss==trial.Name);
            Check(j.CanFocus(plan,region,mark.Id) && !j.CanFocus(plan,region,"royal-tithe"),"boss source");
            var prize=new ItemGenerator(81).Generate(16,challenge:plan with { Exclusive=mark.Id },major:true,boss:trial.Name);
            Check(prize?.Mark==mark,"focused prize");
            mode.QueueFree();
        }
        GD.Print("PASS six pinnacle objective gates, attack warnings, phases, exits and records");
    }

    private void TierCombat()
    {
        var scene=GD.Load<PackedScene>("res://Scenes/Environment/Crypt.tscn");
        var watch=Stopwatch.StartNew();
        int hits=0;
        foreach(var path in PathRule.All)
        {
            var profile=new Profile("Trial",calling:Calling.Find(path.ClassId));
            profile.Grant(int.MaxValue);
            profile.Hero.ChoosePath(path.Id);
            var crypt=scene.Instantiate<Crypt>();
            var player=crypt.GetNode<Player>("Player");
            player.Gear=profile.Begin(Guid.NewGuid());
            AddChild(crypt);
            var arena=crypt.GetNode<EnemyArena>("Enemies");
            var plan=new Contract("crypt",DungeonType.Survival,20,91).Roll(91);
            arena.PrepareRun(91,Factions.Bind(DungeonDefinition.Create(arena.Hollow,DungeonType.Survival) with { Contract=plan }));
            player.Position=new(0,120);
            var run=arena.Run!;
            run.Start();
            Check(arena.Simulation.TrySpawn(arena.Hollow,new(45,120),player.Position),"training target");
            for(int i=0;i<90;i++)
            {
                if (i==0) arena.Skills.TryCast(0,player.Position,Vector2.Right);
                arena.Combat.Step(new(player.Position,Vector2.Right,true),player.Gear.Main,1f/60);
                arena._PhysicsProcess(1f/60);
                if (run.State!=RunState.Active) break;
            }
            if (arena.Combat.Dealt>0) hits++;
            Check(arena.Simulation.Challenge==plan && run.Director.Current.Batch>6,"scaled waves");
            RemoveChild(crypt);
            crypt.Free();
        }
        GD.Print($"T20 short probes on 18 paths, {hits} dealt damage, {watch.ElapsedMilliseconds} ms including setup and teardown");
        Check(hits==PathRule.All.Count(),"combat probe");
    }

}
