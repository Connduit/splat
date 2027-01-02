using System.Linq;
using Godot;
using System;

public partial class CombatTest : Node
{
    private static void Check(bool passed, string name)
    {
        if (!passed) throw new InvalidOperationException(name);
    }

    public override void _Ready()
    {
        try
        {
            var hero=new Combatant(0,new CharacterStats(100,100,1,1)) { Barrier=30 };
            hero.AddWard(20);
            hero.Receive(new Damage(1,DamageType.Physical,15,0,1),1);
            Check(hero.Barrier==15 && hero.MaxBarrier==30 && hero.Shield==20,"independent barrier fill");
            hero.Receive(new Damage(1,DamageType.Physical,25,0,1),1);
            Check(hero.Barrier==0 && hero.Shield==10 && hero.MaxShield==20 && hero.Health==100,"shield after barrier");
            Check(HollowView.ShieldFraction(hero)==.2f,"shield bar shows combined remaining protection");
            hero.Receive(new Damage(1,DamageType.Physical,10,0,1),1);
            Check(HollowView.ShieldFraction(hero)==0,"shield bar clears on break");
            CheckDamage();
            CheckAttacks();
            CheckBoss();
            CheckFactions();
            CheckTraits();
            CheckRemnants();
            CheckTempo();
            CheckVenom();
            GD.Print("PASS stats, mitigation, healing, death, arc, cooldowns, swept shots, piercing, blast and cover");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void CheckVenom()
    {
        var bounds=new CryptBounds(16);
        var sim=new EnemySimulation(1,bounds);
        sim.StartTraits(19,46);
        var player=new Combatant(0,new(300,240,0,1,Poison:.5f));
        var combat=new CombatSystem(sim,bounds,player);
        for (int i=0;i<100;i++)
        {
            sim.Clear();
            Check(sim.TrySpawn(new("Adder",0,50,20,Rank:EnemyRank.Elite),new(30,0),default),"venom spawn");
            if (sim.Active[0].Venomous) break;
        }
        void Step(float dt) => combat.Step(new(default,Vector2.Right,false),Weapon.Sword,dt);
        player.Barrier=20;
        Step(.01f);
        Check(player.Health==300 && combat.PoisonRemaining==0,"barrier prevents poison");
        sim.Step(default,1);
        Step(.01f);
        Check(player.Health==280 && combat.PoisonRemaining==3,"venom applies on hit");
        sim.Step(default,1);
        Step(.25f);
        Check(combat.PoisonDamage==2 && combat.PoisonRemaining==3,"venom refresh");
        sim.Clear();
        Step(.25f);
        Check(player.Health==259,"poison ticks through resistance after source removal");
        Step(2.75f);
        Check(player.Health==254 && combat.PoisonRemaining==0,"poison expires");
    }

    private static void CheckTempo()
    {
        float previous=2;
        foreach (int level in new[]{1,6,13,22,33,46,100})
        {
            var bounds=new CryptBounds(16);
            var sim=new EnemySimulation(1,bounds);
            sim.StartTraits(43,level);
            var player=new Combatant(0,new(300,240,0,1));
            var combat=new CombatSystem(sim,bounds,player);
            Check(sim.TrySpawn(new("Archer",90,50,AttackRange:400,Role:Role.Archer),new(180,0),default),"archer spawn");
            var idle=new AttackCommand(default,Vector2.Right,false);
            combat.Step(idle,Weapon.Sword,.01f);
            float delay=combat.Warnings[0].Duration;
            Check(delay<previous && delay>=.4f && delay==sim.Active[0].Windup && (level!=1 || delay==.6f),"zone windup");
            Check(Mathf.IsEqualApprox(sim.Active[0].Cooldown,1.15f/sim.AttackTempo),"attack recovery");
            combat.Step(idle,Weapon.Sword,delay);
            Check(combat.Shots.Count==1 && combat.Shots[0].Spec.Speed==260*sim.AttackTempo,"bolt speed");
            previous=delay;
        }
    }

    private static void CheckRemnants()
    {
        var bounds=new CryptBounds(16);
        var sim=new EnemySimulation(3,bounds);
        var player=new Combatant(0,new(300,240,0,1));
        var combat=new CombatSystem(sim,bounds,player);
        void Kill(DeathEffect effect,int x)
        {
            Check(sim.TrySpawn(new("Cursed",0,10,20),new(x,0),default),"cursed spawn");
            var enemy=sim.Active[^1];
            enemy.OnDeath=effect;
            combat.Strike(enemy,new(0,DamageType.Physical,20,0,1),default);
        }
        void Step(float dt,int x=0) => combat.Step(new(new(x,0),Vector2.Right,false),Weapon.Sword,dt);
        Kill(DeathEffect.Decay,30);
        Kill(DeathEffect.Decay,-30);
        Step(.85f);
        Check(player.Health==300 && combat.Remnants.Count==2,"decay warning");
        Step(.1f);
        Check(player.Health==291,"overlapping decay pools");
        Step(.5f,150);
        Check(player.Health==291,"escape decay");
        Step(.1f);
        Check(player.Health==282,"decay reentry");
        Step(3);
        Check(combat.Remnants.Count==0 && player.Health==282,"decay expiry");
        Kill(DeathEffect.Volatile,30);
        Step(1);
        Check(player.Health==282,"volatile warning");
        Step(.25f);
        Step(.05f);
        Check(player.Health==257,"single volatile explosion");
        combat.Clear();
        Check(combat.Remnants.Count==0,"clear remnants between floors");
    }

    private static void CheckTraits()
    {
        var sim=new EnemySimulation(1,new CryptBounds(16));
        var elite=new EnemyDefinition("Sentinel",80,1000,Rank:EnemyRank.Elite);
        bool ward=false, rage=false, resist=false, swift=false;
        foreach (int level in new[]{1,6,22,45})
        {
            sim.StartTraits(15,level);
            for (int i=0;i<20;i++)
            {
                sim.Clear();
                Check(sim.TrySpawn(elite,new(60,0),default),"trait spawn");
                var e=sim.Active[0];
                Check(level>=13 || !e.Venomous,"no early venom");
                int count=(e.Venomous?1:0)+(e.Frenzy?1:0)+(e.Swift?1:0)+(e.Body.Shield>0?1:0)+(e.Body.ResistantTo!=null?1:0)+(e.OnDeath!=DeathEffect.None?1:0);
                Check(count==(level==1?0:level==6?1:level==22?2:3),"elite trait progression");
                if (level!=45) continue;
                swift|=e.Swift;
                ward|=e.Body.Shield==250;
                if (e.Body.ResistantTo is {} element)
                {
                    var hit=new Damage(0,element,100,0,1);
                    Check(e.Body.Receive(hit,1)?.Amount==70 &&
                        e.Body.Receive(hit with { Penetration=.3f },1)?.Amount==100,"typed resistance and penetration");
                    resist=true;
                }
                if (e.Frenzy)
                {
                    Check(!e.Enraged,"healthy enemy calm");
                    e.Body.Receive(new Damage(0,DamageType.Fire,800,0,1,Penetration:1),1);
                    Check(e.Enraged && sim.ReadyToAttack(e.Id) && sim.Active[0].Cooldown<1,"low health frenzy");
                    rage=true;
                }
            }
        }
        Check(ward && rage && resist && swift,"all traits rolled");
    }

    private static void CheckFactions()
    {
        var bounds=new CryptBounds(16);
        var sim=new EnemySimulation(24,bounds);
        var player=new Combatant(0,new(300,240,0,1));
        var combat=new CombatSystem(sim,bounds,player);
        var idle=new AttackCommand(default,Vector2.Right,false);
        var basis=new EnemyDefinition("test",80,60,Faction:Province.Crypt);
        Check(sim.TrySpawn(basis,new(60,0),default),"front rank");
        sim.Active[0].Body.Receive(new(0,DamageType.Physical,30,0,1),1);
        foreach (int slot in new[]{5,6,7})
            Check(sim.TrySpawn(Factions.Unit(basis,slot),new(90,(slot-5)*35),default),"support");
        combat.Step(idle,Weapon.Sword,.01f);
        Check(sim.Count==5 && sim.Active[0].Body.Barrier>0 && sim.Active[0].Body.Health>30,"guard, heal and summon");
        combat.Slow(.5f,1);
        combat.Slow(.1f,4);
        Check(player.SpeedFactor==.5f,"control immunity");
        var hudSkills=new SkillSystem(sim,combat,player);
        player.Challenge=new Contract(Province.Crypt.Id,DungeonType.Survival,1,42) { Mods=["strain"] };
        var upgrades=new RunUpgrades(42,player,hudSkills.Slots,new ExperienceDrops());
        hudSkills.Build=upgrades;
        Check(upgrades.Apply(Upgrade.Pool.First(u=>u.Id=="power")),"apply run buff");
        var effects=new System.Collections.Generic.List<SkillSystem.EffectIcon>();
        hudSkills.ActiveEffects(effects);
        Check(!effects.Exists(e=>e.Name is "Might" or "Resource Strain"),"hide run-wide effects");
        player.Challenge=null;
        Check(effects.Exists(e=>e.Harmful && !e.Permanent && e.Seconds==1) &&
            effects.Exists(e=>!e.Harmful && !e.Permanent && e.Seconds==4),"simultaneous timed buff and debuff");
        combat.Step(idle,Weapon.Sword,1.1f);
        Check(player.SpeedFactor==1,"control release");
        effects.Clear();
        hudSkills.ActiveEffects(effects);
        Check(!effects.Exists(e=>e.Harmful) && effects.Exists(e=>e.Seconds>2),"slow expires before immunity");
        var names=new System.Collections.Generic.HashSet<string>();
        for (int roll=0;roll<Factions.Rolls;roll++)
        {
            sim.Clear();
            combat.Clear();
            var elite=Factions.Modify(basis with { Rank=EnemyRank.Elite,Role=Role.Heavy,AttackRange=75 },roll,5);
            Check(names.Add(elite.Name) && sim.TrySpawn(elite,new(60,0),default),"elite "+roll);
            combat.Step(idle,Weapon.Sword,.01f);
            Check(combat.Warnings.Count>0,"elite tell "+roll);
            combat.Step(idle with { Origin=new(350,0) },Weapon.Sword,2);
            Check(combat.Warnings.Count==0,"elite recovery "+roll);
        }
        GD.Print("PASS support, control immunity and 15 elite telegraphs");
    }

    private static void CheckBoss()
    {
        var bounds = new CryptBounds(10);
        var sim = new EnemySimulation(12,bounds);
        var player = new Combatant(0, new CharacterStats(300,240,0,1));
        var combat = new CombatSystem(sim,bounds,player);
        var king = new EncounterDirector(1,new("Hollow",90,30)).Guardian;
        Check(sim.TrySpawn(king, new(36,0), default), "king spawn");
        var idle = new AttackCommand(default, Vector2.Right, false);
        combat.Step(idle, Weapon.Sword, .01f);
        Check(combat.Warnings[0].Move == Pattern.Slam && player.Health == 300, "windup");
        combat.Step(idle with { Origin = new(-190,0) }, Weapon.Sword, 1);
        Check(player.Health == 300, "avoid slam");
        var body = sim.Active[0].Body;
        body.Receive(new(0,DamageType.Physical,750,0,1),1);
        sim.Step(default, 3);
        combat.Step(idle, Weapon.Sword, .01f);
        Check(sim.Active[0].Phase == 1 && combat.Warnings[0].Move == Pattern.Fan && sim.Count > 1, "reinforcements");
        combat.Step(idle, Weapon.Sword, .65f);
        Check(combat.Shots.Count == 5, "volley");
        combat.Step(idle, Weapon.Sword, .2f);
        Check(player.Health == 280, "single fan hit");
        body.Receive(new(0,DamageType.Physical,600,0,1),1);
        sim.Step(default, 3);
        combat.Step(idle, Weapon.Sword, .01f);
        Check(sim.Active[0].Phase == 2 && combat.Warnings[0].Move == Pattern.Mortar, "final phase");
        combat.Strike(sim.Active[0], new(0,DamageType.Physical,999,0,1), default);
        combat.Step(idle, Weapon.Sword, 1);
        Check(combat.Warnings.Count == 0 && player.Health == 280, "cancel on kill");
        combat.Clear();
        Check(combat.Shots.Count == 0, "cleanup");
    }

    private static void CheckDamage()
    {
        var body = new Combatant(7, new CharacterStats(200, 90, 5, 1, Armor: 100,
            Physical: .2f, Fire: .5f, Cold: .5f, Lightning: .5f, Poison: .5f));
        var packet = new Damage(0, DamageType.Physical, new Stat(20, .5f, 2), .5f, 2);
        Check(body.Receive(packet, .1f) is { Amount: 48, Critical: true, Source: 0, Target: 7 }, "physical crit");
        foreach (var type in new[] { DamageType.Fire, DamageType.Cold, DamageType.Lightning, DamageType.Poison })
            Check(body.Receive(packet with { Type = type }, .8f) is { Amount: 30, Critical: false }, "resistance");
        body.Heal(500);
        Check(body.Health == 200, "heal cap");
        body.UpdateStats(body.Stats with { MaxHealth = 10 });
        Check(body.Health == 10, "resize");
        int deaths = 0;
        body.Died += _ => deaths++;
        body.Receive(packet, 0);
        body.Heal(5);
        Check(body.Receive(packet, 0) == null && deaths == 1 && body.Dead, "single death");
        body.Restore();
        Check(body.Health == 10, "revive");
    }

    private static void CheckAttacks()
    {
        var bounds = new CryptBounds(10);
        var enemies = new EnemySimulation(20, bounds);
        var player = new Combatant(0, new CharacterStats(10, 240, 0, 1));
        var combat = new CombatSystem(enemies, bounds, player);
        var attack = new AttackCommand(Vector2.Zero, Vector2.Right, true);
        void Spawn(float x, float y = 0, int hp = 30) =>
            Check(enemies.TrySpawn(new("Hollow", 0, hp), new(x, y), Vector2.Zero), "spawn");
        void Reset()
        {
            enemies.Clear();
            combat.Clear();
        }

        var sword = Weapon.Sword with { MinDamage = 15, MaxDamage = 15 };
        Spawn(50,hp:12);
        Spawn(60, 40,12);
        Spawn(-60);
        Spawn(130);
        combat.Step(attack, sword, .01f);
        long first = combat.Dealt;
        Check(first == 12, "two arc hits");
        combat.Step(attack, sword, .39f);
        Check(combat.Dealt == first, "swing cooldown");
        combat.Step(attack, sword, .01f);
        Check(enemies.Count == 2 && combat.Dealt == 24, "multi-kill and cleanup");

        Reset();
        Spawn(140);
        Spawn(50,hp:12);
        var bow = Weapon.Bow with { MinDamage = 30, MaxDamage = 30 };
        combat.Step(attack, bow, .2f);
        Check(enemies.Count == 1 && enemies.Active[0].Position.X == 140 && combat.Shots.Count == 0, "nearest hit");
        Reset();
        Spawn(50, hp: 100);
        Spawn(110, hp: 100);
        combat.Step(attack, bow with { MaxHits = 2 }, .05f);
        combat.Step(attack with { Attack = false }, bow, .1f);
        Check(enemies.Active[0].Body.Health == 88 && enemies.Active[1].Body.Health == 88 &&
            combat.Shots.Count == 0, "pierce once per target");

        Reset();
        foreach (var (rank, height) in new[] { (EnemyRank.Common, 24), (EnemyRank.Elite, 52), (EnemyRank.Guardian, 82) })
        {
            Check(enemies.TrySpawn(new("Target", 0, 100, Rank: rank), new(96, height), default), "body target");
            combat.Step(attack, bow, .2f);
            Check(combat.Dealt == 12, "bow hits upper body once " + rank);
            Reset();
        }
        Check(enemies.TrySpawn(new("Guardian", 0, 100, Rank: EnemyRank.Guardian), new(96, 110), default), "high miss");
        combat.Step(attack, bow, .2f);
        Check(combat.Dealt == 0, "shot clears guardian head");
        Reset();
        Check(enemies.TrySpawn(new("Guardian", 0, 100, Rank: EnemyRank.Guardian), new(96, 74), default), "blast target");
        combat.Launch(default, Vector2.Right, new(DamageType.Fire, 300, 1000, 1, 10), new(0, DamageType.Fire, 20, 0, 1));
        combat.Step(attack with { Attack = false }, bow, .2f);
        Check(combat.Dealt == 20, "small spell blast hits guardian once at impact");
        Reset();
        Spawn(80,hp:12);
        Spawn(90, 40,12);
        combat.Step(attack, Weapon.Staff, .2f);
        Check(enemies.Count == 0 && combat.Dealt == 24, "blast");
        Reset();
        Spawn(30);
        var idle = attack with { Attack = false };
        combat.Step(idle, bow, .01f);
        combat.Step(idle, bow, .01f);
        Check(player.Health == 5, "enemy cooldown");
        enemies.Step(Vector2.Zero, 1);
        combat.Step(idle, bow, .01f);
        Check(player.Dead, "defeat");
        player.Restore();
        Reset();
        bounds.AddPillar(new(80, 0));
        Spawn(160);
        combat.Step(attack, bow, .25f);
        Check(combat.Dealt == 0 && combat.Shots.Count == 0, "pillar");
    }
}
