using System.Linq;
using Godot;
using System;
using System.Collections.Generic;

public partial class SkillTest : Node
{
    private static void Combinations()
    {
        foreach (var pair in new[] { ("warrior","rupture"), ("ranger","divine-volley"),
            ("necromancer","plague"), ("ranger","hunt"), ("mage","inferno") })
        {
            var hero = new Profile("Pair",calling:Calling.Find(pair.Item1));
            var slots = hero.Hero.CreateSlots();
            for (int i=0; i<slots.Count; i++) slots.Equip(i,null);
            var link = Array.Find(Synergy.All,l=>l.Id==pair.Item2)!;
            foreach (var def in link.Skills) slots.Equip(def.Activation==Activation.Manual ? 0 : 4,def);
            var bounds = new CryptBounds(10);
            var sim = new EnemySimulation(5,bounds);
            var body = new Combatant(0,new(300,240,0,1,0,2));
            var combat = new CombatSystem(sim,bounds,body);
            var run = new RunUpgrades(1,body,slots,new()) { Gear = hero.Pack };
            var skills = new SkillSystem(sim,combat,body,slots) { Build = run };
            skills.Configure(hero.Pack);
            var origin = Vector2.Zero;
            bool Cast(int i) => skills.TryCast(i,origin,Vector2.Right);
            sim.TrySpawn(new("Target",0,1000),new(88,0),origin);
            var enemy = sim.Active[0];
            if (link.Id=="hunt")
            {
                Check(run.Progress(link)<link.Needed,"rank gate");
                foreach (var item in Upgrade.Pool)
                    if (item.Id is "rank-companion" or "rank-piercing") Check(run.Apply(item),"rank up");
            }
            Check(run.Progress(link)==link.Needed,"pair "+link.Name);
            if (link.Id=="rupture")
            {
                skills.Resource.SetCurrent(25);
                Check(!Cast(4) && skills.Resource.Current==25,"Nova holds 12 in reserve");
                skills.Resource.SetCurrent(35);
            }
            Check(Cast(4),"automatic "+link.Name);
            if (link.Id=="inferno")
            {
                Check(skills.Statuses.Has(enemy.Id,"burn"),"burning blades");
                continue;
            }
            if (link.Id=="plague")
            {
                sim.TrySpawn(new("Corpse",0,1),new(140,0),origin);
                combat.Strike(sim.Active[1],body.Attack(DamageType.Physical,10),Vector2.Zero);
                skills.Statuses.Clear();
            }
            int hp = enemy.Body.Health;
            Check(Cast(0),"manual "+link.Name);
            switch (link.Id)
            {
                case "rupture":
                    Check(hp-enemy.Body.Health==108 && skills.Statuses.Has(enemy.Id,"freeze"),"shatter");
                    skills.Step(origin,Vector2.Right,0,1);
                    Check(enemy.Body.SpeedFactor==1,"overlapping controls expire");
                    break;
                case "divine-volley":
                    var hit = combat.Shots[0].Payload;
                    Check(skills.Against(enemy,hit).Amount.Added==.5f,"marked volley");
                    break;
                case "plague": Check(skills.Statuses.Has(enemy.Id,"poison"),"poison burst"); break;
                case "hunt": Check(combat.Shots[0].Payload.Amount.Added==.25f,"rank synergy"); break;
            }
        }
        GD.Print("PASS rupture, marked volley, poison burst, rank synergy and burning blades");
    }

    private static void Library()
    {
        Check(SkillCatalog.All.Count == 36,"skill count");
        Check(SkillCatalog.All.All(d=>d.Cost>0 || d.RequiredStack!=null),"every ability spends a resource");
        foreach (var def in SkillCatalog.All)
        {
            var calling = Calling.Find(def.School.ToLowerInvariant());
            var profile = new Profile("Check",calling:calling);
            var slots = profile.Hero.CreateSlots();
            int slot = def.Activation == Activation.Manual ? 0 : 4;
            if (def.Id==calling.ManualSkill || def.Id==calling.AutoSkill)
                Check(slots[slot]?.Definition==def,"starter "+def.Name);
            for (int i=0;i<slots.Count;i++) slots.Equip(i,null);
            slots.Equip(slot,def);
            var bounds = new CryptBounds(10);
            var enemies = new EnemySimulation(8,bounds);
            var body = new Combatant(0,new(300,240,4,1,0,2));
            var combat = new CombatSystem(enemies,bounds,body);
            var skills = new SkillSystem(enemies,combat,body,slots);
            skills.Configure(profile.Pack);
            var origin = Vector2.Zero;
            skills.Reposition += p => origin=p;
            bool Cast() => skills.TryCast(slot,origin,Vector2.Right);
            Check(enemies.TrySpawn(new("Target",0,5000),new(def.Id=="step"?210:80,0),origin),"target");
            var victim = enemies.Active[0];
            if (def.RequiredStack != null)
            {
                Check(!Cast(),"stack gate "+def.Name);
                skills.Stacks!.Gain(2);
            }
            if (def.Id=="burst")
            {
                Check(!Cast(),"requires corpse");
                enemies.TrySpawn(new("Corpse",0,1),new(120,0),origin);
                combat.Strike(enemies.Active[1],body.Attack(DamageType.Physical,10),Vector2.Zero);
            }
            if (def.Id=="echo")
            {
                Check(!Cast(),"echo gate");
                slots.Equip(0,SkillCatalog.Shadowstep);
                Check(skills.TryCast(0,origin,Vector2.Right),"evade");
            }
            if (def.Id=="retaliation")
            {
                Check(!Cast(),"retaliation gate");
                body.AddWard(20);
                var hit = new Damage(1,DamageType.Physical,5,0,1);
                skills.Defend(ref hit);
            }
            if (def.Id is "siphon" or "aura") body.Receive(new(1,DamageType.Physical,80,0,1),1);
            int hp = body.Health, resource = skills.Resource.Current;
            int cost = skills.PaymentFor(def).Amount;
            skills.Step(origin,Vector2.Right,slot==0 ? 1 : 0,.01f);
            Check(skills.LastCast==def.Name && !Cast(),"activation and cooldown "+def.Name);
            Check(skills.Resource.Current==resource-cost,"payment "+def.Name);
            if (def.Id is "rain" or "meteor" or "trap") Check(victim.Body.Health==5000,"delay");
            if (def.Id=="mark") Check(skills.Against(victim,body.Attack(DamageType.Physical)).Amount.Added>0,"mark");
            if (def.Id=="cry") Check(skills.Against(victim,body.Attack(DamageType.Physical)).Amount.Added>0,"cry");
            if (def.Id=="divine-shield") Check(body.Barrier==85,"barrier");
            if (def.Id=="step") Check(origin.X==185,"step");
            if (def.Id=="earth") Check(victim.Body.SpeedFactor==0,"stagger");
            if (def.Id is "siphon" or "aura") Check(body.Health>hp,"heal");
            skills.Automatic=false;
            for (int tick=0;tick<100;tick++)
            {
                skills.Step(origin,Vector2.Right,0,.02f);
                combat.Step(new(origin,Vector2.Right,false),Weapon.Sword,.02f,false);
            }
            if (def.Tags.HasFlag(SkillTags.Damage)) Check(victim.Body.Health<5000,"damage "+def.Name);
            if (def.Effect.Kind==EffectKind.Summon)
            {
                Check(skills.Allies.Count>0 && skills.Allies[0].Owner==body.Id,"summon ownership");
                if (def.Id=="skeleton")
                {
                    for (int i=1; i<=3; i++)
                    {
                        Check(skills.SkeletonStatus(def)==$"{i}/3","skeleton count");
                        slots.Tick(4);
                        Check(Cast()==(i<3),"skeleton limit");
                    }
                }
            }
            skills.Step(origin,Vector2.Right,0,10);
            Check(skills.Fields.Count==0 && body.Barrier==0 && (def.Effect.Duration==0 || skills.Allies.Count==0),"expire "+def.Name);
            skills.Clear();
            Check(skills.Allies.Count==0,"summon cleanup");
            if (def.Id=="skeleton") Check(skills.SkeletonStatus(def)=="0/3","skeleton reset");
        }
        GD.Print("PASS 36 native skill casts, cooldowns, payments, damage, utility and cleanup");
    }
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
    }

    public override void _Ready()
    {
        try
        {
            Run();
            Library();
            Combinations();
            foreach (var rule in SupportRule.All)
                Check(SkillCatalog.All.Any(rule.Fits),"eligible skill for "+rule.Id);
            var mage=new Profile("Arcanist",calling:Calling.Find("mage"));
            Check(mage.Hero.Attach("fireball",Support.Multishot),"attach multishot");
            var zone=new CryptBounds(10);
            var foes=new EnemySimulation(3,zone);
            var caster=new Combatant(0,new(300,240,0,1,0,2));
            var battle=new CombatSystem(foes,zone,caster);
            var casting=new SkillSystem(foes,battle,caster,mage.Hero.CreateSlots());
            casting.Configure(mage.Pack);
            Check(casting.TryCast(0,Vector2.Zero,Vector2.Right) && battle.Shots.Count==3,"supported cast");
            Check(mage.Hero.Attach("fireball",Support.FuryInfusion) &&
                casting.PaymentFor(SkillCatalog.Fireball).Fuel=="Rage","support payment");
            GD.Print("PASS support coverage, multishot cast and Rage conversion");
            GD.Print("PASS skill costs, slots, triggers, modifiers, targeting, fields, statuses and healing");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Run()
    {
        var bounds = new CryptBounds(10);
        var enemies = new EnemySimulation(20, bounds);
        var player = new Combatant(0, new CharacterStats(100, 240, 0, 1));
        var combat = new CombatSystem(enemies, bounds, player);
        var skills = new SkillSystem(enemies, combat, player) { Automatic = false };
        var slots = skills.Slots;
        var origin = Vector2.Zero;
        bool Cast(int slot) => skills.TryCast(slot, origin, Vector2.Right);
        Enemy Spawn(float x)
        {
            Check(enemies.TrySpawn(new("test", 0, 500), new(x, 0), origin), "spawn");
            return enemies.Active[^1];
        }
        void Tick(float delta)
        {
            skills.Step(origin, Vector2.Right, 0, delta);
            combat.Step(new(origin, Vector2.Right, false), Weapon.Sword, delta, false);
            skills.Triggers.Flush(delta);
        }
        void Reset()
        {
            skills.Clear();
            enemies.Clear();
            combat.Clear();
            skills.Mana.SetCurrent(100);
        }

        Check(!Cast(4) && !Cast(7) && slots[4]!.Remaining == 0, "missing target or full health");
        Check(!skills.TryCast(0, origin, origin) && skills.Mana.Current == 100, "no aim");
        skills.Mana.SetCurrent(0);
        Check(!Cast(0) && slots[0]!.Remaining == 0, "insufficient mana");
        Tick(2);
        Check(skills.Mana.Current == 20 && Cast(0) && skills.Mana.Current == 4, "regen and cost");
        Check(slots.Equip(2, SkillCatalog.Fireball) && slots[0] == null, "move skill");
        skills.Mana.SetCurrent(100);
        Check(!Cast(2) && !slots.Equip(4, SkillCatalog.Fireball), "cooldown and slot kind");
        slots.Equip(0, SkillCatalog.Fireball);
        Reset();
        var boost = new SkillModifiers(.5f, .25f, .25f, 2, 2, .5f);
        slots[0]!.Modify(boost);
        Check(Cast(0) && combat.Shots.Count == 3 && slots[0]!.Modifiers.ExtraChains == 0, "compatible boost");
        Check(combat.Shots[0].Spec.Blast == 115 && combat.Shots[0].Payload.Amount.Value == 30 &&
            Mathf.IsEqualApprox(slots[0]!.Remaining, .24f), "area, damage and cooldown");
        Reset();
        slots[0]!.Modify(default);
        var first = Spawn(80);
        var second = Spawn(120);
        Check(Cast(0), "fireball");
        Tick(.2f);
        Check(first.Body.Health == 480 && second.Body.Health == 480 && skills.Statuses.Count == 2, "impact");
        Tick(3);
        Check(first.Body.Health == 468 && skills.Statuses.Count == 0, "three burn ticks");
        Reset();
        var ids = new List<long>();
        combat.HitResolved += (hit, _) => ids.Add(hit.Target);
        for (int i = 1; i <= 8; i++) Spawn(i * 40);
        slots[4]!.Modify(boost);
        Check(Cast(4) && ids.Count == 7 && new HashSet<long>(ids).Count == 7 &&
            ids[0] == enemies.Active[0].Id, "nearest chain with distinct targets");
        Reset();
        first = Spawn(88);
        Check(Cast(5), "orbit");
        Tick(.01f);
        Check(first.Body.Health == 488, "orbit contact gate");
        Tick(.51f);
        Check(first.Body.Health == 476, "second blade after gate");
        Tick(4);
        Check(skills.Fields.Count == 0, "orbit expires");
        Reset();
        first = Spawn(80);
        Check(Cast(1) && first.Body.Health == 491, "whirlwind starts");
        for (int i = 0; i < 90; i++) Tick(1f / 60);
        Check(first.Body.Health == 446 && skills.Fields.Count == 0, "six pulses");
        Check(Cast(6) && Mathf.IsEqualApprox(first.Body.SpeedFactor, .6f), "chill");
        Tick(2);
        Check(first.Body.SpeedFactor == 1, "chill ends");
        var poison = new StatusPayload(StatusDefinition.Poison, player.Attack(DamageType.Poison, 2), 4);
        for (int i = 0; i < 6; i++) skills.Statuses.Apply(first.Id, poison);
        int before = first.Body.Health;
        Tick(1);
        Check(first.Body.Health == before - 10, "poison cap");
        skills.Statuses.Apply(first.Id, poison);
        Tick(3);
        Check(skills.Statuses.Count == 1, "refresh");
        Tick(1);
        Check(skills.Statuses.Count == 0, "expire");
        Reset();
        player.Receive(new(10, DamageType.Fire, 50, 0, 1), 1);
        skills.Automatic = true;
        Tick(.2f);
        Check(player.Health == 72, "automatic heal");
        player.Receive(new(10, DamageType.Fire, 100, 0, 1), 1);
        Tick(5);
        Check(player.Dead && !Cast(1), "no revival or casts after defeat");

        var triggers = new SkillTriggers();
        int count = 0;
        foreach (var kind in Enum.GetValues<TriggerKind>())
            triggers.On(kind, message =>
            {
                count++;
                triggers.Publish(message);
                triggers.Publish(message with { Kind = (TriggerKind)((int)message.Kind + 1) });
            });
        triggers.Publish(new(TriggerKind.Activated, 0, 1));
        triggers.Flush(.01f);
        Check(count == 4, "bounded recursion");
        triggers.Publish(new(TriggerKind.Activated, 0, 1));
        triggers.Flush(.01f);
        Check(count == 4, "activation frequency");
    }
}
