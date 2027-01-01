using System.Linq;
using Godot;
using System;
using System.Collections.Generic;

public partial class SkillTest : Node
{
    private static void Depth()
    {
        var profile=new Profile("Arc",calling:Calling.Find("mage"));
        profile.Grant(int.MaxValue);
        Check(profile.Hero.ChoosePath("elementalist"),"primary");
        foreach(var path in PathRule.All)
            Check(PathImprint.For(path.Id) is {} imprint && SkillCatalog.All.Any(s=>s.Tags.HasFlag(imprint.Trigger)),"imprint "+path.Id);
        var slots=new SkillLoadout();
        slots.Equip(0,SkillCatalog.Fireball);
        slots.Equip(4,SkillCatalog.Nova);
        var bounds=new CryptBounds(10);
        var sim=new EnemySimulation(12,bounds);
        var body=new Combatant(0,new(300,240,0,1));
        var combat=new CombatSystem(sim,bounds,body){ Meter=new() };
        var build=new RunUpgrades(81,body,slots,new()){Gear=profile.Pack};
        var skills=new SkillSystem(sim,combat,body,slots){Build=build,Automatic=false};
        skills.Configure(profile.Pack);
        foreach (var def in SkillCatalog.All)
        {
            var instance = new SkillInstance(def);
            var baseline = skills.Resolve(instance, skills.PaymentFor(def));
            profile.Hero.SkillXp[def.Id] = Hero.XpFor(2);
            var upgraded = skills.Resolve(instance, skills.PaymentFor(def));
            Check(def.Effect.Kind switch
            {
                EffectKind.Shield => upgraded.Effect.Power == baseline.Effect.Power+3,
                EffectKind.Heal or EffectKind.Cry => upgraded.Effect.Power == baseline.Effect.Power+1,
                EffectKind.Mark => upgraded.Modifiers.StatusDuration > baseline.Modifiers.StatusDuration,
                _ => upgraded.Modifiers.Damage > baseline.Modifiers.Damage
            }, "gem level benefit "+def.Id);
            profile.Hero.SkillXp.Remove(def.Id);
        }
        bool Pick(string id)=>build.Apply(Upgrade.Pool.Single(u=>u.Id==id));
        Check(!Pick("safe-link") && Pick("relay") && Pick("safe-link") && !Pick("surge-link"),"relay branches");
        Check(Pick("inscribe") && !Pick("shelter"),"path choice");
        sim.TrySpawn(new("victim",0,900),new(75,0),default);
        var enemy=sim.Active[0];
        skills.Statuses.Apply(enemy.Id,new(StatusDefinition.Burn,body.Attack(DamageType.Fire,1),3));
        Check(skills.TryCast(4,default,Vector2.Right) && !skills.Statuses.Has(enemy.Id,"burn"),"consume");
        int before=enemy.Body.Health;
        skills.Triggers.Flush(.02f);
        Check(enemy.Body.Health<before && combat.Meter.Reactions==1,"deferred burst");
        var weapon=skills.Attack(default,body.Attack(DamageType.Physical,10));
        Check(weapon.Type==DamageType.Lightning && weapon.Contact?.Mark!=null &&
            skills.Attack(default,body.Attack(DamageType.Physical,10)).Type==DamageType.Physical,"one weapon");
        Check(!skills.TryCast(0,default,default) && skills.TryCast(0,default,Vector2.Right) &&
            body.Barrier==24 && combat.Shots[0].Payload.Amount.Added>=.35f,"manual release");
        combat.Strike(enemy,weapon,default);
        skills.Triggers.Flush(.02f);
        Check(combat.Meter.Reactions==1,"shared cooldown");
        skills.Step(default,Vector2.Right,0,.65f);
        combat.Strike(enemy,body.Attack(DamageType.Lightning,3),default);
        skills.Triggers.Flush(.02f);
        Check(combat.Meter.Reactions==2 && !skills.Statuses.Has(enemy.Id,"chill"),"conduction");
        skills.Clear();
        Check(body.Barrier==0,"clear run");
        GD.Print("PASS 81 status reactions, relay, path imprints and exclusions");
    }

    private static void Combinations()
    {
        foreach (var pair in new[] { ("warrior","rupture"), ("ranger","divine-volley"),
            ("necromancer","plague"), ("ranger","hunt"), ("mage","inferno") })
        {
            var hero = new Profile("Pair",calling:Calling.Find(pair.Item1));
            if (pair.Item2 is "rupture" or "divine-volley")
            {
                hero.Grant(1000);
                Check(hero.Hero.Train("spark") && hero.Hero.Train("arcane-initiation"),"cross-class Mana source");
            }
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
                var mana=skills.Pool("Mana")!;
                mana.SetCurrent(25);
                Check(!Cast(4) && mana.Current==25,"Nova holds 12 Mana in reserve");
                mana.SetCurrent(26);
                skills.Resource.SetCurrent(35);
            }
            Check(Cast(4),"automatic "+link.Name);
            if (link.Id=="rupture")
                Check(skills.Pool("Mana")!.Current==12 && skills.Resource.Current==35,"Nova preserves Rage");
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
        Check(SkillCatalog.All.Count >= 132,"skill count");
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
            if (def.Id=="shield-bash")
            {
                Check(profile.Pack.Add(ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id=="shield"))) &&
                    profile.Pack.Equip(0,GearSlot.Off),"equip shield");
            }
            skills.Configure(profile.Pack);
            if (skills.Rule.Name=="Rage")
            {
                Check(skills.Resource.Current==0 && skills.Rule.Maximum(1000)==50,"Rage starts empty with fixed cap");
                skills.Resource.Recover(1000);
                Check(skills.Resource.Current==50,"Rage cannot overflow");
                skills.Resource.SetCurrent(45);
            }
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
            var pulses=new List<int>();
            skills.Sweep+=(field,index)=>{ if (field.Damage.Ability==def.Id) pulses.Add(index); };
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
            if (def.Id=="cleave") Check(pulses.SequenceEqual([0]),"single Cleave sweep");
            if (def.Id=="flurry") Check(pulses.SequenceEqual([0,1,2]),"three Flurry strokes");
            if (def.Tags.HasFlag(SkillTags.Damage)) Check(victim.Body.Health<5000,"damage "+def.Name);
            if (def.Effect.Kind==EffectKind.Summon)
            {
                Check(skills.Allies.Count>0 && skills.Allies[0].Owner==body.Id,"summon ownership");
                if (def.Id=="skeleton")
                {
                    for (int i=1; i<=3; i++)
                    {
                        Check(skills.SkeletonStatus(def)==$"{i}/3","skeleton count");
                        skills.Resource.Recover(12); // Isolate the summon cap from Mana reserve.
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
        GD.Print($"PASS {SkillCatalog.All.Count} native skill casts, cooldowns, payments, damage, utility and cleanup");
    }
    private static void Expansion()
    {
        var catalog=SkillCatalog.All;
        var nodes=TalentGraph.Nodes.Values.Where(n=>n.Kind==TreeKind.Skill).ToLookup(n=>n.Tree);
        Check(catalog.Select(s=>s.Id).Distinct().Count()==catalog.Count,"stable skill ids");
        foreach (var c in Calling.All)
        {
            var owner=new Profile("Library",calling:c);
            Check(owner.Hero.Unlocked.Count==2,"starter pair "+c.Name);
            owner.Grant(int.MaxValue);
            foreach (var def in catalog.Where(s=>s.School==c.Name))
            {
                Check(owner.Hero.Unlocked.Contains(def.Id) && nodes[def.Id].Count() is >=8 and <=12,"mastery "+def.Id);
                Check(Upgrade.Pool.Any(u=>u.Id=="rank-"+def.Id),"run rank "+def.Id);
            }
        }
        var summon=SkillCatalog.RaiseSkeleton;
        bool Matches(int level,params string[] filters) =>
            GameShell.MatchesSkillFilters(new(filters),level,summon,true,true,true,0,"Mana, Summon");
        Check(!Matches(summon.UnlockLevel-1,"Available") &&
            !Matches(summon.UnlockLevel-1,"Available","Mana") &&
            Matches(summon.UnlockLevel,"Available","Mana") &&
            !Matches(summon.UnlockLevel,"Available","Melee") &&
            Matches(1,"Melee","Mana"),"Available enforces level even with other filters");
        var profile=new Profile("Weaver",calling:Calling.Find("mage"));
        profile.Grant(int.MaxValue);
        var h=profile.Hero;
        var bounds=new CryptBounds(10);
        var sim=new EnemySimulation(8,bounds);
        var body=new Combatant(0,new(300,240,0,1,0,2));
        var combat=new CombatSystem(sim,bounds,body);
        var slots=h.CreateSlots();
        var run=new RunUpgrades(1,body,slots,new()) { Gear=profile.Pack };
        var skills=new SkillSystem(sim,combat,body,slots);
        skills.Configure(profile.Pack);
        Check(SupportRule.All.Select(s=>s.Id).Distinct().Count()==Enum.GetValues<Support>().Length-1,"support ids");
        Check(skills.Scaling(SkillCatalog.RaiseSkeleton).Contains("Summon damage") &&
            skills.Scaling(SkillCatalog.RaiseSkeleton).Contains("Intelligence"),"summon scaling");
        var cleave=SkillCatalog.Cleave;
        Check(skills.Scaling(cleave).Contains("Strength") && h.Attach(cleave.Id,Support.ElementalInfusion) &&
            skills.Scaling(cleave).Contains("Intelligence") && !skills.Scaling(cleave).Contains("Strength") &&
            h.Attach(cleave.Id,Support.None),"scaling follows damage conversion");
        var sweep=cleave.Effect;
        SkillModifiers untouched=default;
        SupportRule.Apply(cleave,Support.Multishot,ref sweep,ref untouched);
        Check(sweep==cleave.Effect && untouched==default && !h.Attach(cleave.Id,Support.Multishot) &&
            !h.Attach(cleave.Id,Support.Crosswind),"projectile supports cannot modify Cleave");
        var volley=SkillCatalog.ArrowVolley.Id;
        Check(h.Attach(volley,Support.Rail) && !h.Attach(volley,Support.Multishot) &&
            h.Detach(volley,Support.Rail) && h.Attach(volley,Support.Multishot) &&
            !h.Attach(volley,Support.Rail) && h.Detach(volley,Support.Multishot),"fixed shot count excludes extra shots in either order");
        int shapes=0;
        h.Ranks["open-fury"]=h.Ranks["open-energy"]=1;
        skills.RefreshPools();
        foreach (var rule in SupportRule.All)
        {
            var def=catalog.First(rule.Fits);
            var instance=new SkillInstance(def);
            var price=skills.PaymentFor(def);
            var before=skills.Resolve(instance,price);
            Check(h.Attach(def.Id,rule.Id),"attach "+rule.Id);
            var after=skills.Resolve(instance,skills.PaymentFor(def));
            Check(after!=before || price!=skills.PaymentFor(def),"no effect "+rule.Id);
            if (before.Effect!=after.Effect && (before.Effect with { Power=after.Effect.Power })!=after.Effect) shapes++;
            Check(h.Attach(def.Id,Support.None),"detach "+rule.Id);
        }
        h.Ranks.Remove("open-fury");
        h.Ranks.Remove("open-energy");
        skills.RefreshPools();
        skills.Build=run;
        foreach (var link in Synergy.All.Where(l=>l.Id.EndsWith("-bond")))
        {
            for (int i=0;i<slots.Count;i++) slots.Equip(i,null);
            int manual=0,auto=slots.ManualCount;
            var target=link.Targets.Single();
            var instance=new SkillInstance(target);
            var price=skills.PaymentFor(target);
            var before=skills.Resolve(instance,price);
            Check(run.Progress(link)==0,"inactive "+link.Id);
            foreach (var skill in link.Skills)
                Check(slots.Equip(skill.Activation==Activation.Manual ? manual++ : auto++,skill),"pair slots");
            Check(run.Progress(link)==link.Needed && skills.Resolve(instance,price)!=before,"link "+link.Id);
        }
        var ice=catalog.Single(s=>s.Id=="ice-lance");
        var blizzard=catalog.Single(s=>s.Id=="blizzard");
        var axe=catalog.Single(s=>s.Id=="weapon-throw");
        for (int i=0;i<slots.Count;i++) slots.Equip(i,null);
        slots.Equip(0,axe);
        var echo=Upgrade.Pool.Single(u=>u.Id=="resonance");
        Check(!run.Eligible(echo) && skills.Pool("Rage")==null,"no pair or Rage");
        Check(h.Attach(axe.Id,Support.Spellsteel) && !skills.TryCast(0,default,Vector2.Right),"support alone cannot unlock Rage skills");
        Check(h.Train("edge") && h.Train("open-fury"),"unlock Rage");
        skills.RefreshPools();
        Check(skills.PaymentFor(axe).Fuel=="Mana","Mage throwing axe");
        slots.Equip(1,blizzard);
        Check(run.Apply(echo) && skills.TryCast(0,Vector2.Zero,Vector2.Right),"empowered cross-class cast");
        Check(combat.Shots.Single().Spec.Status!=null && slots[0]!.Remaining<axe.Cooldown,"chilling shot");
        slots.Equip(1,null);
        Check(skills.Resolve(slots[0]!,skills.PaymentFor(axe)).Effect.Status==null,"pair removal");
        Check(h.Attach(ice.Id,Support.Shrapnel) && h.Assign(1,ice.Id),"transformed loadout");
        h.SkillXp[ice.Id]=Hero.XpFor(5);
        Check(h.Train("ice-lance.Rhythm.1") && h.Train("ice-lance.Rhythm.2") &&
            h.Train("ice-lance.Rhythm.3"),"Crossfire");
        skills.Configure(profile.Pack);
        slots.Equip(1,ice);
        Check(skills.TryCast(1,Vector2.Zero,Vector2.Right) && combat.Shots.Count==4 &&
            combat.Shots.Skip(1).All(p=>p.Spec.Blast==75 && p.Spec.MaxHits==1),"Crossfire and Shrapnel");
        h.DisabledAutos.Add("nova");
        h.Unlocked.Remove("blizzard");
        var saved=Profile.Restore(profile.Capture()).Hero;
        Check(saved.DisabledAutos.Contains("nova"),"saved automatic preferences");
        Check(saved.Attached(ice.Id).Contains(Support.Shrapnel) && saved.Rank("ice-lance.Rhythm.3")==1 &&
            saved.Skills[1]==ice.Id && saved.Unlocked.Contains("blizzard"),"expanded save and level catch-up");
        // Direct hits can propagate once. Secondary applications never call Strike.
        combat.Clear();
        skills.Clear();
        Check(h.Attach("bolt",Support.Contagion),"contagion support");
        slots.Equip(0,SkillCatalog.SoulBolt);
        for (int n=0;n<5;n++)
            Check(sim.TrySpawn(new("Crowd",0,900),new(80+40*(n%3),40*(n/3)),Vector2.Zero),"spread target");
        Check(skills.TryCast(0,Vector2.Zero,Vector2.Right),"rot bolt");
        var shot=combat.Shots.Single();
        combat.Strike(sim.Active[0],shot.Payload,Vector2.Zero,shot.Spec.Status);
        Check(skills.Statuses.Count==4,"spread bounded to three neighbors");
        combat.Strike(sim.Active[0],shot.Payload,Vector2.Zero,shot.Spec.Status);
        Check(skills.Statuses.Count==4,"spread gate");
        var mine=catalog.Single(s=>s.Id=="glacial-prison");
        Check(h.Attach(mine.Id,Support.HairTrigger) && slots.Equip(4,mine) &&
            skills.TryCast(4,Vector2.Zero,Vector2.Right) && skills.Fields.Count==0,"instant mine consumed");
        Check(h.Attach("skeleton",Support.LoneTitan),"titan support");
        skills.Configure(profile.Pack);
        Check(slots.Equip(4,SkillCatalog.RaiseSkeleton) &&
            skills.TryCast(4,Vector2.Zero,Vector2.Right) &&
            skills.SkeletonStatus(SkillCatalog.RaiseSkeleton)=="1/1","solitary cap");
        var rogue=new Profile("Shade",calling:Calling.Find("rogue"));
        rogue.Grant(int.MaxValue);
        Check(rogue.Hero.Train("spark") && rogue.Hero.Train("arcane-initiation"),"unlock Mana skills");
        Check(rogue.Hero.Attach("ice-lance",Support.QuickBlood),"energy conversion");
        skills.Clear();
        skills.Configure(rogue.Pack);
        slots.Equip(0,ice);
        var energy=skills.Resource.Current;
        Check(skills.TryCast(0,Vector2.Zero,Vector2.Right) && skills.Resource.Current==energy-15,
            "Energy Ice Lance, exactly one payment");
        GD.Print($"PASS {nodes.Sum(g=>g.Count())} skill nodes, {SupportRule.All.Length} resolved supports, {shapes} non-power effect changes, {Synergy.All.Length} shared links, converted cast and save");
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
            Expansion();
            if (OS.GetCmdlineUserArgs().Contains("--catalog"))
                foreach (var d in SkillCatalog.All)
                    GD.Print($"| {d.Name} | {d.Activation} | {d.Requirement} | {d.Cooldown} | {d.Target} {d.Range} | {d.Effect.Type} | {d.Tags} | {d.UnlockLevel} | {d.Description} |");
            Combinations();
            Depth();
            foreach (var rule in SupportRule.All)
                Check(SkillCatalog.All.Any(rule.Fits),"eligible skill for "+rule.Id);
            var mage=new Profile("Arcanist",calling:Calling.Find("mage"));
            mage.Pack.Collect(80,0);
            var staff=mage.Pack.Host("fireball")!;
            Check(mage.Pack.AttachSupport("fireball",Support.Multishot) &&
                !mage.Pack.AttachSupport("fireball",Support.Multishot) &&
                mage.Pack.AttachSupport("fireball",Support.ProtectiveCasting) &&
                mage.Pack.AttachSupport("fireball",Support.SwiftFlight) &&
                mage.Pack.AttachSupport("fireball",Support.Efficiency) &&
                mage.Pack.UsedSockets(staff)==6 && !mage.Pack.AttachSupport("fireball",Support.Executioner),
                "shared staff capacity and duplicate prevention");
            var detail=InventoryView.Describe(staff,mage.Pack,true);
            Check(detail.Contains("Skill sockets   6/6") && detail.Contains(SkillCatalog.Fireball.Name) &&
                detail.Contains(SkillCatalog.Nova.Name) && detail.Contains("Protective Casting") &&
                !InventoryView.Describe(staff,mage.Pack).Contains("Skill sockets"),"detailed staff tooltip groups skills and links");
            var build=SavedBuild.Capture("Linked",mage);
            Check(mage.Hero.Detach("fireball",Support.Efficiency) &&
                mage.Hero.Detach("fireball",Support.SwiftFlight) && build.Supports["fireball"].Length==4 &&
                mage.Pack.UsedSockets(staff)==4,"independent removal and saved build snapshot");
            var json=System.Text.Json.JsonSerializer.Serialize(mage.Capture());
            var restored=Profile.Restore(System.Text.Json.JsonSerializer.Deserialize<ProfileData>(json)!);
            Check(restored.Hero.Attached("fireball").SequenceEqual([Support.Multishot,Support.ProtectiveCasting]) &&
                restored.Pack.UsedSockets(restored.Pack.Host("fireball")!)==4,"linked supports round trip");
            Check(System.Text.Json.JsonSerializer.Deserialize<SupportLinks>("""{"fireball":1}""")!["fireball"].Single()==Support.Multishot,
                "legacy support format");
            var zone=new CryptBounds(10);
            var foes=new EnemySimulation(3,zone);
            var caster=new Combatant(0,new(300,240,0,1,0,2));
            var battle=new CombatSystem(foes,zone,caster);
            var casting=new SkillSystem(foes,battle,caster,mage.Hero.CreateSlots());
            Check(mage.MoveCurrency(0,80,true) && mage.Pack.Buy("sword") && mage.Pack.Gold==0 && mage.Stash.Gold<80,"merchant stash funding");
            var runId=Guid.NewGuid();
            var gear=mage.Begin(runId);
            var vault=new SessionVault();
            vault.Begin(gear,1);
            mage.Hero.MouseSkill="fireball";
            mage.Hero.SkillXp["fireball"]=999;
            casting.Configure(gear);
            Check(casting.MouseSlot==0 && mage.Hero.SkillLevel("fireball")==1,"starter socket and mouse binding");
            Check(casting.TryCast(0,Vector2.Zero,Vector2.Right) && battle.Shots.Count==3 && caster.Barrier>=9,"multi-support cast");
            var liveFireball=casting.Slots[0]!;
            Check(gear.BindSkill(1,"fireball",gear.Host("fireball")),"move skill during dungeon");
            mage.Hero.ApplySlots(casting.Slots);
            Check(casting.Slots[1]==liveFireball && liveFireball.Remaining>0 && casting.MouseSlot==1,"keep live cooldown and mouse binding");
            Check(gear.BindSkill(0,"fireball"),"restore dungeon binding");
            mage.Hero.ApplySlots(casting.Slots);
            Check(gear.AttachSupport("fireball",Support.FuryInfusion) &&
                casting.PaymentFor(SkillCatalog.Fireball).Fuel=="Rage","support payment");
            Check(mage.Hero.SkillXp["fireball"]==999,"casting does not grant mastery");
            var mob=new EnemyDefinition("Training enemy",1,10,Experience:5);
            var expedition=new SurvivalRun(99,caster,casting.Slots,mob,DungeonDefinition.Create(mob,DungeonType.Expedition),runId);
            expedition.Upgrades.Gear=gear;
            expedition.Start();
            expedition.Kill(new Enemy { Id=1,Type=mob });
            expedition.Grant(1000);
            Check(expedition.Level==1 && expedition.Pending==0 && mage.Hero.SkillXp["nova"]==5,"no temporary levels and passive skill XP");
            Check(mage.Hero.SkillLevel("fireball")==2 && mage.Hero.Available(TalentGraph.SkillRoots["fireball"])==1 &&
                !casting.TryCast(0,default,Vector2.Right) && mage.Hero.SkillXp["fireball"]==1004,"monster mastery and cooldown");
            var scaled = casting.PaymentFor(SkillCatalog.Fireball);
            Check(scaled.Amount==15 && scaled.Summary(SkillCatalog.Fireball).Contains("17 Mana"),"gem cost before conversion");
            casting.Slots[0]!.Rank=2;
            Check(casting.PaymentFor(SkillCatalog.Fireball).Amount==16,"rank stacks with gem cost");
            casting.Slots.ResetRanks();
            var bash=SkillCatalog.All.Single(s=>s.Id=="shield-bash");
            Check(gear.Equip(0,GearSlot.Main) && casting.MouseSlot<0 &&
                casting.Unavailable(SkillCatalog.Fireball,casting.PaymentFor(SkillCatalog.Fireball))=="Not socketed","removed socket");
            expedition.Kill(new Enemy { Id=2,Type=mob with { Experience=495 } });
            Check(mage.Hero.SkillXp["fireball"]==1004,"unequipped skills earn no XP");
            Check(mage.Commit(vault.Finish(runId,gear,ExitReason.Extracted)!,2,false,expedition)==100 &&
                mage.Hero.Level==2 && mage.Hero.AttributePoints==1 &&
                Profile.Restore(mage.Capture()).Pack.Worn(GearSlot.Main)!.Definition.Id=="sword","persist weapon swap");
            var hero=mage.Hero;
            Check(hero.CanEnter(Province.Woods,DungeonType.Expedition,mage.World) &&
                !hero.CanEnter(Province.Woods,DungeonType.Hunt,mage.World),"route-specific clear");
            var haven=new SkillSystem(foes,battle,caster,hero.CreateSlots()) { RequireSockets=true };
            haven.Configure(mage.Pack);
            Check(!mage.Pack.Socketed("fireball") && !haven.TryCast(0,default,Vector2.Right),"Haven enforces sockets");
            casting.Configure(mage.Pack);
            Check(casting.Unavailable(bash,casting.PaymentFor(bash))=="Need shield","shield requirement");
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
        Check(skills.Mana.Current==4,"two Mana per second");
        Tick(8);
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
        Check(!skills.ToggleAuto(0) && skills.ToggleAuto(7),"toggle automatic slots only");
        Tick(.2f);
        Check(player.Health==50 && skills.Mana.Current==100 && slots[7]!.Remaining==0 && skills.ToggleAuto(7),"disabled aura stays slotted and idle");
        Tick(.2f);
        Check(player.Health == 66, "automatic heal restores 16 HP");
        Tick(3);
        Check(player.Health == 66, "Healing Aura still cooling down");
        Tick(.51f);
        Check(player.Health == 82, "Healing Aura repeats after 3.5 seconds");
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
