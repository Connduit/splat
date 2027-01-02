using Godot;
using System;
using System.Linq;

public partial class SurvivalTest : Node
{
    private SurvivalMode _mode = null!;
    private SurvivalRun _old = null!;
    private int _tick;
    private double _pausedAt;

    private static void Check(bool passed, string name)
    {
        if (!passed) throw new InvalidOperationException(name);
    }

    private void Press(Key key)
    {
        GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true });
        GetViewport().PushInput(new InputEventKey { Keycode = key });
    }

    public override void _Ready()
    {
        _mode = GD.Load<PackedScene>("res://Scenes/Survival.tscn").Instantiate<SurvivalMode>();
        _mode.FixedSeed = 314;
        AddChild(_mode);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var run = _mode.Run;
            var arena = _mode.GetNode<EnemyArena>("Crypt/Enemies");
            switch (_tick++)
            {
                case 0:
                    Check(GetTree().Paused && run.State == RunState.Preparing, "preparing");
                    CheckRules();
                    Press(Key.Enter);
                    break;
                case 1:
                    Check(run.State == RunState.Active && !GetTree().Paused, "start");
                    arena.Skills.Automatic = false;
                    var player = _mode.GetNode<Player>("Crypt/Player");
                    int opening = arena.Simulation.Count;
                    Check(opening>0,"opening wave present on arrival");
                    var initial = arena.Simulation.Active[0].Position;
                    arena._PhysicsProcess(10);
                    Check(arena.EntryRemaining>0 && arena.Simulation.Count==opening && run.Director.Elapsed==0 &&
                        arena.Simulation.Active[0].Position==initial,"entry holds enemies and clock");
                    player.Position+=Vector2.Right;
                    arena._PhysicsProcess(.016);
                    Check(arena.EntryRemaining==0 && run.Director.Elapsed>0 && arena.Simulation.Count==opening,"movement starts instance without duplicating wave");
                    var shield = ItemGenerator.Fixed(ItemCatalog.Items.Single(d => d.Id == "shield"));
                    Check(arena.Loot.Place(shield, player.Position), "run drop");
                    Press(Key.Space);
                    Check(player.Gear.At(2) == shield && player.Gear.Equip(2, GearSlot.Off), "run pickup");
                    Press(Key.I);
                    Press(Key.N);
                    Check(GetTree().Paused && _mode.Run == run, "inventory blocks restart");
                    Press(Key.I);
                    for (int level = 1; level < 30; level++) Check(run.Cost(level + 1) > run.Cost(level), "XP curve");
                    player.Body.Receive(new(1,DamageType.Fire,40,0,1),1);
                    arena.Skills.Resource.SetCurrent(0);
                    run.Grant(run.Cost(1) + run.Cost(2) + 4);
                    Check(player.Body.Health==player.Body.Maximum && arena.Skills.Resource.Current==arena.Skills.Resource.Maximum,"level restores health and resource");
                    _pausedAt = run.Director.Elapsed;
                    Check(run.Pending == 2 && run.Level == 3 && run.Experience == 4 && run.TotalExperience == run.Cost(1)+run.Cost(2)+4, "overflow");
                    break;
                case 6:
                    Check(GetTree().Paused && run.Director.Elapsed == _pausedAt, "simulation pause");
                    var offer = run.Choices;
                    Press(Key.Key1);
                    Check(run.Pending == 1 && !run.Choose(offer, 0), "stale selection");
                    Check(run.Choose(run.Choices, 0) && run.Upgrades.History.Count == 2, "second pick");
                    break;
                case 9:
                    Check(!GetTree().Paused && run.Director.Elapsed > _pausedAt, "resume");
                    run.Drops.Add(new(500, 0), 55);
                    arena.Skills.TryCast(0, new(0, 96), Vector2.Right);
                    _old = run;
                    Press(Key.N);
                    break;
                case 10:
                    Check(_mode.GetNode<Player>("Crypt/Player").Gear.Worn(GearSlot.Off) == null &&
                        arena.Loot.Drops.Length == 0, "reset run equipment");
                    Check(_old.State == RunState.Completed && _old.Id != run.Id && run.Level == 1 &&
                        run.Upgrades.History.Count == 0 && run.Drops.Active.Count == 0 &&
                        arena.Combat.Shots.Count == 0 && arena.Skills.Mana.Current == 100 &&
                        arena.Skills.Slots[0]!.Remaining == 0 && arena.Simulation.Count <= 6, "restart");
                    Check(arena.EntryRemaining>0 && arena.Simulation.Count>0,"restart renews entry delay");
                    arena._PhysicsProcess(arena.EntryRemaining+.01);
                    Check(arena.EntryRemaining==0 && run.Director.Elapsed>0 && run.Director.Elapsed<.02,"timeout starts without catch-up");
                    run.Director.Step(600, arena.Simulation, arena.Spawner, Vector2.Zero);
                    Check(!run.Director.Won && run.Director.GuardianId > 0, "guardian required");
                    Press(Key.Backslash);
                    break;
                case 12:
                    Check(run.Outcome == RunState.Victory && GetTree().Paused, "victory");
                    Press(Key.Enter);
                    break;
                case 13:
                    arena._PhysicsProcess(15);
                    _mode.GetNode<Player>("Crypt/Player").Body.Receive(new(99, DamageType.Fire, 999, 0, 1), 1);
                    break;
                case 15:
                    Check(run.Outcome == RunState.Defeat && GetTree().Paused, "defeat");
                    GD.Print("PASS survival, XP, offers, pause, restart, director, victory and defeat");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            GetTree().Quit(1);
        }
    }

    private static void CheckRules()
    {
        var drops = new ExperienceDrops();
        drops.Add(new(100, 0), 5);
        Check(drops.Collect(Vector2.Zero, .2f) == 0 && drops.Collect(Vector2.Zero, 0) == 5 &&
            drops.Collect(Vector2.Zero, 1) == 0, "attraction and pickup once");
        drops.Attraction = 0;
        for (int i = 0; i < 1026; i++) drops.Add(new(60, 0), 1);
        Check(drops.Collect(Vector2.Zero, 1) == 0 && drops.Active.Count == 1024 &&
            drops.Collect(new(60, 0), 0) == 1026, "bounded consolidation");

        var slots = new SkillLoadout();
        slots.Equip(5, null);
        var body = new Combatant(0, new(300, 240, 4, 1));
        var upgrades = new RunUpgrades(42, body, slots, drops);
        var seeded = new RunUpgrades(42, body, slots, drops);
        var all = upgrades.Draw(100);
        Check(all.SequenceEqual(seeded.Draw(100)) && all.Distinct().Count() == all.Count &&
            all.Count < Upgrade.Pool.Count, "seed and eligibility");
        Upgrade Find(string id) => Upgrade.Pool.Single(x => x.Id == id);
        var inferno = Synergy.All.Single(rule => rule.Id == "inferno");
        Check(upgrades.Progress(inferno)==1 && !upgrades.Eligible(Find("blade")) &&
            !upgrades.Eligible(Find("rank-orbit")) && Upgrade.Pool.All(u=>!u.Id.StartsWith("learn-")),
            "only equipped skills");
        Check(slots.Equip(5,SkillCatalog.Orbit) && upgrades.Apply(Find("blade")), "equipped orbit");
        Check(upgrades.Progress(inferno) == 2, "orbit unlock");
        Check(!upgrades.Eligible(Find("binary")) && upgrades.Apply(Find("rank-orbit")) &&
            upgrades.Apply(Find("binary")) && !upgrades.Apply(Find("binary")),"rank-gated transformation once");
        var storm = Synergy.All.Single(rule => rule.Id == "storm");
        for (int i = 1; i <= 3; i++)
            Check(upgrades.Apply(Find("haste")) && upgrades.Progress(storm) == Math.Min(3, 1+i), "storm cap");

        var bounds = new CryptBounds(10);
        var targets = new EnemySimulation(10, bounds);
        var combat = new CombatSystem(targets, bounds, body);
        var skills = new SkillSystem(targets, combat, body, slots) { Build = upgrades };
        var icons=new System.Collections.Generic.List<SkillSystem.EffectIcon>();
        skills.ActiveEffects(icons);
        Check(!icons.Any(icon=>icon.Name==inferno.Name || icon.Until=="While linked"),"active links stay off HUD");
        float Fireball()
        {
            skills.Clear();
            combat.Clear();
            Check(skills.TryCast(0, Vector2.Zero, Vector2.Right), "fireball");
            return combat.Shots[0].Payload.Amount.Added;
        }
        Check(Mathf.IsEqualApprox(Fireball(), .15f) && Mathf.IsEqualApprox(Fireball(), .15f),
            "convergence applies once per cast");
        skills.Clear();
        Check(skills.TryCast(1, Vector2.Zero, Vector2.Right) &&
            skills.Fields[0].Status?.Definition == StatusDefinition.Chill, "Winter Gale chills on contact");
        slots.Equip(6, null);
        Check(Fireball() == 0, "convergence deactivates");
        Check(upgrades.Apply(Find("ward")) && body.Shield == 30, "ward");
        body.Receive(new Damage(1, DamageType.Fire, 55, 0, 1), 1);
        Check(body.Health == 275 && body.Shield == 0 && body.MaxShield == 30, "ward overflow");
        Check(!upgrades.Eligible(Find("glass")) && upgrades.Apply(Find("power")) &&
            upgrades.Apply(Find("glass")) && upgrades.Apply(Find("guard")) &&
            !upgrades.Eligible(Find("bastion")), "prerequisites and exclusions");
        for (int i = 0; i < 5; i++) Check(upgrades.Apply(Find("life")), "life stack");
        Check(!upgrades.Apply(Find("life")) && body.Maximum == 450, "stack limit");

        for (int i=0;i<5;i++)
            Check(upgrades.Apply(Find("magic")) && upgrades.Apply(Find("tempo")), "stack skill upgrades");
        Check(Mathf.IsEqualApprox(upgrades.Bonuses.Damage,.6f) &&
            Mathf.IsEqualApprox(upgrades.Bonuses.CooldownReduction,.3f) &&
            !upgrades.Eligible(Find("magic")) && !upgrades.Eligible(Find("tempo")), "run damage and cooldown caps");

        var exhausted = new RunUpgrades(3, new Combatant(0, new(300, 240, 4, 1)), new SkillLoadout(0, 0), new ExperienceDrops());
        for (int i = 0; i < 200; i++)
        {
            var offer = exhausted.Draw(3);
            Check(offer.Count == 3 && offer.Distinct().Count() == 3 && exhausted.Apply(offer[0]), "three choices through exhaustion");
        }
        Check(exhausted.Stacks("reserve") > 0, "reserve after capped upgrades");

        var variety=new RunUpgrades(49,body,slots,drops);
        Check(variety.Draw(3).Distinct().Count()==3 && !variety.Eligible(Find("quick-fuse")) &&
            !variety.Eligible(Find("wild-march")) && variety.Apply(Find("undertow")) &&
            variety.Apply(Find("clockwork")) && variety.Apply(Find("hand-cast")),"run offer compatibility");
        skills.Build=variety;
        var shot=skills.Resolve(slots[0]!,skills.PaymentFor(SkillCatalog.Fireball));
        Check(shot.Effect.Speed>SkillCatalog.Fireball.Effect.Speed && shot.Modifiers.Damage>=.34f &&
            shot.Modifiers.CooldownReduction<0,"volley and manual trade-off");
        Check(skills.Resolve(slots[4]!,skills.PaymentFor(slots[4]!.Definition)).Modifiers.CooldownReduction>=.07f,"automatic tempo");
        var replay=new SurvivalRun(9,body,slots,new("Hollow",0,10));
        Check(replay.Upgrades.Apply(Find("rank-fireball")) && slots[0]!.Rank==2,"temporary rank");
        slots.Equip(0,null);
        replay.ResetProgress();
        Check(slots[0]?.Definition==SkillCatalog.Fireball && slots[0]!.Rank==1,"off-bar rank cleanup");

        CheckDuration(false, 600);
        CheckDuration(true, 300);
    }

    private static void CheckDuration(bool easy, int duration)
    {
        var sim = new EnemySimulation(1000, new CryptBounds(10));
        var common = new EnemyDefinition("Hollow", 90, 30);
        var definition = DungeonDefinition.Create(common, DungeonType.Survival) with { ShortSurvival = easy };
        var run = new SurvivalRun(12, new Combatant(0, new(300, 240, 4, 1)), new SkillLoadout(), common, definition);
        var director = run.Director;
        Check(director.Duration == duration && director.Guardian.MaxHealth == (easy ? 900 : 1800), "duration and boss");
        Check(director.Guardian.Boss!.Reward.Weights!.Skip(2).Sum() == (easy ? 600 : 1000), "king rarity");
        var spawner = new EnemySpawner(sim);
        for (int second = 0; second < duration; second++)
        {
            director.Step(1, sim, spawner, Vector2.Zero);
            Check(sim.Count <= director.Current.Limit, "phase cap");
            if (second + 1 < duration - 60) Check(director.GuardianId == 0, "early king");
            if (second + 1 == duration - 60)
            {
                Check(director.GuardianId != 0, "scheduled king");
                director.Killed(director.GuardianId);
                Check(!director.Won, "timer required");
            }
        }
        Check(director.Won, "timer and kill");
    }
}
