using Godot;
using System;
using System.IO;
using System.Linq;

public partial class ProfileTest : Node
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    public override void _Ready()
    {
        try
        {
            Run();
            Classes();
            GD.Print("PASS profile, progression, loadouts, economy, settlement, recovery");
            GetTree().Quit();
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Classes()
    {
        var store = new ProfileStore(Path.Combine(Path.GetTempPath(), $"classes-{Guid.NewGuid()}"));
        var account = new Profile("Legacy");
        var legacy = account.Capture();
        legacy.Characters[0].ClassId = null;
        account = Profile.Restore(legacy with { Version = 2, Others = null });
        Check(account.Hero.Legacy && account.Hero.ClassId == "mage", "legacy migration");
        var first = account.Hero.Id;
        foreach (var c in Calling.All)
        {
            Check(account.Create(c.Name,c), "create "+c.Id);
            var h = account.Hero;
            Check(h.Skills[0] == c.ManualSkill && h.Skills[4] == c.AutoSkill &&
                account.Pack.Worn(GearSlot.Main)?.Definition.Id == c.WeaponId &&
                account.Pack.Worn(GearSlot.Off)?.Definition.Id == c.Offhand, "starting kit "+c.Id);
            Check(h.Favor(0) && h.CreateSlots()[0]!.Modifiers.CooldownReduction == .1f && h.Favor(0),"skill focus");
            Check(!h.ChoosePath(c.Paths.First().Id) && !h.Train(h.Training.Id), "level gate");
            account.Grant(240);
            Check(h.ChoosePath(c.Paths.First().Id) && !h.ChoosePath(c.Paths.Last().Id,true),"secondary gate");
            h.ResetPaths();
            account.Grant(1500);
            foreach (var p in c.Paths)
            {
                int points = h.Points;
                var other = c.Paths.First(x => x != p);
                Check(!h.ChoosePath(PathRule.All.First(x => x.ClassId != c.Id).Id) &&
                    h.ChoosePath(p.Id) && !h.ChoosePath(p.Id,true) && h.ChoosePath(other.Id,true), "path exclusivity");
                Check(!h.Train(p.Nodes[1].Id) && h.Train(p.Nodes[0].Id) && !h.Train(p.Nodes[0].Id) &&
                    h.Train(p.Nodes[2].Id) && !h.Train(p.Nodes[1].Id) && h.Train(other.Nodes[0].Id) &&
                    !h.Train(other.Nodes[1].Id) && h.Train(h.Training.Id) && h.Points == points-5,"talent costs");
                Check(store.Save(account) && store.Read()?.Hero is { } restored && restored.Path == p &&
                    restored.Secondary == other && restored.Points == h.Points, "saved "+p.Id);
                Exercise(account.Pack,p);
                h.ResetPaths();
                Check(h.Points == points && h.Talents.Count == 0,"refund");
            }
        }
        account = store.Read()!;
        Check(account.Characters.Count() == 7 && account.Select(first) && account.Hero.Level == 1 &&
            account.Hero.Path == null && account.Pack.Gold == 80,"roster independence");
        Check(account.Delete(first) && !account.Select(first) && store.Save(account) &&
            store.Read()!.Characters.Count() == 6, "delete and restore");
        account.Begin(Guid.NewGuid());
        Check(!account.Select(account.Hero.Id) && !account.Delete(account.Hero.Id) &&
            !account.Create("Blocked",Calling.All[0]),"run isolation");
        GD.Print("PASS six classes, 18 paths, progression, resource spending, roster and migration");
    }

    private static void Exercise(Loadout pack, PathRule p)
    {
        var h = pack.Character!;
        var bounds = new CryptBounds(10);
        var sim = new EnemySimulation(50,bounds);
        var body = new Combatant(0,new(300,240,4,1,0,2,25));
        body.SetGear(pack.Bonuses());
        body.Restore();
        var combat = new CombatSystem(sim,bounds,body);
        var slots = h.CreateSlots();
        var upgrades = new RunUpgrades(11,body,slots,new ExperienceDrops()) { Gear = pack };
        var skills = new SkillSystem(sim,combat,body,slots) { Automatic = false, Build = upgrades };
        skills.Configure(pack);
        var link = upgrades.Links.Last();
        Check(upgrades.Progress(link) == link.Needed && skills.Rule == h.Resource,"class link");
        var origin = Vector2.Zero;
        var aim = Vector2.Right;
        Check(sim.TrySpawn(new("test",0,5000),new(70,0),origin),"target");
        var target = sim.Active[0];
        int before = skills.Resource.Current;
        Check(skills.TryCast(0,origin,aim) && skills.Resource.Current == before-slots[0]!.Definition.Cost,"class cost");
        var hit = new Damage(0,DamageType.Physical,10,0,2);
        var weapon = skills.Attack(origin,hit);
        skills.Resource.SetCurrent(0);
        combat.Strike(target,weapon,aim);
        combat.Strike(target,weapon,aim);
        Check(skills.Resource.Current == h.Resource.OnWeapon,"one payout");
        skills.Dodge(true,origin);
        switch (p.Id)
        {
            case "berserker":
                skills.Resource.SetCurrent(90);
                Check(skills.SpeedBonus > 0,"rage speed");
                break;
            case "juggernaut": Check(body.Shield == 30,"barrier"); break;
            case "blademaster":
                skills.Attack(origin,hit);
                Check(skills.Attack(origin,hit).CritChance == 1,"third crit"); break;
            case "elementalist":
                slots.Equip(4,SkillCatalog.Lightning);
                Check(skills.TryCast(4,origin,aim) && target.Body.SpeedFactor < 1,"lightning chill"); break;
            case "archmage": Check(combat.Shots[0].Payload.Amount.Added > .6f,"high mana"); break;
            case "battlemage":
                skills.Clear();
                skills.Resource.SetCurrent(80);
                Check(skills.TryCast(0,origin,aim) && combat.Shots[1].Payload.Amount.Added > .8f,"empower"); break;
            case "assassin":
                target.Body.Restore();
                Check(skills.Against(target,weapon).CritChance == 1,"opener"); break;
            case "trickster": Check(skills.Resource.Current == 20 && slots[0]!.Remaining <= 3,"dodge"); break;
            case "duelist":
                var sword = ItemGenerator.Fixed(ItemCatalog.Items.Single(d => d.Id == "sword"));
                int free = pack.Free;
                Check(pack.Add(sword) && pack.Equip(free,GearSlot.Off) && skills.SpeedBonus > 0,"dual wield"); break;
            case "marksman": Check(skills.Pierce == 2,"pierce"); break;
            case "beastmaster":
                skills.Step(origin,aim,0,.02f);
                Check(skills.Companions == 1 && combat.Dealt > 20,"hawk"); break;
            case "trapper":
                skills.Step(origin,aim,0,.02f);
                Check(skills.Trap.HasValue && target.Body.SpeedFactor < 1,"trap"); break;
            case "lich":
                combat.Step(new(origin,aim,false),pack.Main,.2f,false);
                skills.Step(origin,aim,0,1);
                Check(skills.Statuses.Count == 2,"decay preserves burn"); break;
            case "soulbinder":
                combat.Strike(target,hit with { Amount = 10000 },aim);
                skills.Step(origin,aim,0,.02f);
                Check(skills.Companions == 1 && skills.Resource.Current == 7,"bound soul"); break;
            case "death-knight":
                body.Receive(new(1,DamageType.Fire,10,0,1),1);
                combat.Strike(target,skills.Attack(origin,hit),aim);
                Check(body.Health == body.Maximum-5,"drain"); break;
            case "templar":
                body.Receive(new(1,DamageType.Fire,100,0,1),1);
                Check(skills.TryCast(4,origin,aim) && body.Shield == 25 && skills.Resource.Current == 16,"healing shield"); break;
            case "crusader":
                skills.Attack(origin,hit);
                long dealt = combat.Dealt;
                skills.Attack(origin,hit);
                Check(combat.Dealt > dealt,"nova"); break;
            case "inquisitor":
                skills.Statuses.Apply(target.Id,new(StatusDefinition.Chill,hit,2));
                Check(skills.Against(target,hit).Amount.Factor > 1,"judgment"); break;
            default: throw new InvalidOperationException(p.Name);
        }
    }

    private static void Run()
    {
        var store = new ProfileStore(Path.Combine(Path.GetTempPath(), $"splat-{Guid.NewGuid()}"));
        var account = new Profile("Tester", 2);
        Check(store.Save(account, true) && !store.Save(new("Other"), true), "never overwrite");
        account.Grant(500);
        var hero = account.Hero;
        Check(hero.Level == 4 && hero.Experience == 80 && hero.AttributePoints == 9 &&
            hero.PassivePoints == 3 && !hero.Learn(Hero.Tree[1]), "levels, carry and prerequisite");
        foreach (var stat in Hero.Primary) Check(hero.Allocate(stat), "allocation");
        Check(hero.Learn(Hero.Tree[0]) && hero.Learn(Hero.Tree[1]) && !hero.Learn(Hero.Tree[1]), "passives");
        var pack = account.Pack;
        var totals = pack.Bonuses();
        Check(totals[GearStat.PhysicalDamage] == 14 && totals[GearStat.Health] == 10 &&
            totals[GearStat.AttackSpeed] == 10 && totals[GearStat.Mana] == 6 &&
            totals[GearStat.ManaRegen] == 2 && totals[GearStat.ElementalDamage] == 2, "derived modifiers");
        Check(hero.Assign(1,"whirlwind") && hero.Assign(5,"orbit") && !hero.Assign(3,"nova") &&
            !hero.Assign(6,"aura"), "activation and unlocks");
        Check(pack.Buy("ring"), "purchase");
        var ring = pack.At(2)!;
        Check(pack.UpgradeItem(2, ring) && ring.Base.Value == 4 && pack.Equip(2, GearSlot.Ring1), "temper");
        var random = new ItemGenerator(5).Generate(18, quality: Quality.Mythic)!;
        Check(pack.Add(random) && pack.Transfer(2, account.Stash, 0) && !pack.Add(random), "deposit");
        Check(pack.Buy("sword"), "merchant");
        var sword = pack.At(2)!;
        Check(pack.Sell(2, sword) && !pack.Sell(2, sword) && !pack.Add(sword), "sale once");
        int before = pack.Gold;
        Check(!pack.Buy("amulet") && pack.Gold == before, "funds");
        Check(store.Save(account), store.Error);
        account = store.Read()!;
        Check(account.Pack.Worn(GearSlot.Ring1) is { Upgrade: 1 } worn && worn.Id == ring.Id &&
            worn.Base == ring.Base && account.Stash.At(0)!.Id == random.Id &&
            account.Stash.At(0)!.Rolls.SequenceEqual(random.Rolls) && account.Hero.CreateSlots()[1]!.Definition.Id == "whirlwind",
            "exact restoration");
        var id = Guid.NewGuid();
        var run = account.Begin(id);
        var vault = new SessionVault();
        vault.Begin(run, 1);
        run.Boost(new(GearStat.Vitality, 6));
        Check(run.Bonuses()[GearStat.Health] == account.Pack.Bonuses()[GearStat.Health] + 30, "temporary attribute");
        var safe = ItemGenerator.Fixed(ItemCatalog.Items.First());
        Check(run.Add(safe) && run.Protect(2) && run.Add(ItemGenerator.Fixed(ItemCatalog.Items.Last())), "secure");
        run.Collect(80, 6);
        Check(store.Read()!.Pack.Gold == before, "interruption");
        var death = vault.Finish(id, run, ExitReason.Death)!;
        Check(account.Commit(death, 50, false) == 25 && account.Commit(death, 50, false) < 0 &&
            account.Pack.At(2)!.Id == safe.Id && account.Pack.Gold == before, "death eligibility");
        var second = Guid.NewGuid();
        var clone = account.Begin(second);
        vault = new();
        vault.Begin(clone, 1);
        clone.Collect(32, 4);
        Check(account.Commit(vault.Finish(second, clone, ExitReason.Extracted)!, 8, false) == 108 &&
            store.Save(account), "success");
        account = store.Read()!;
        Check(account.Pack.Gold == before + 32 && account.Commit(death, 1, false) == -1, "restart protection");
        var data = account.Capture();
        Check(Profile.Restore(data with { Version = 1, Committed = null }).Id == account.Id, "migration");
        string save = File.ReadAllText(store.Path);
        string missing = save.Replace("\"Definition\": \"ring\"", "\"Definition\": \"absent\"");
        File.WriteAllText(store.Path, missing);
        Check(store.Read() == null && !store.Save(account) && File.ReadAllText(store.Path) == missing, "unknown definition");
        File.WriteAllText(store.Path, "{");
        Check(store.Read() == null && store.Read(true) is { } recovered && store.Save(recovered, recover: true) &&
            store.Read()!.Id == account.Id, "backup recovery");
        account.Hero.Refund();
        Check(account.Hero.Learned.Count == 0 && account.Hero.Allocated.Count == 0, "refund");
        account.Grant(int.MaxValue);
        Check(account.Hero.Level == Hero.Rules.Cap && account.Hero.Experience == 0, "cap");
        while (account.Pack.Free >= 0) account.Pack.Add(ItemGenerator.Fixed(ItemCatalog.Items.First()));
        before = account.Pack.Gold;
        Check(!account.Pack.Buy("sword") && before == account.Pack.Gold, "capacity");
        account.Stash.Add(ItemGenerator.Fixed(ItemCatalog.Items.First()));
        var final = Guid.NewGuid();
        var last = account.Begin(final);
        vault = new();
        vault.Begin(last, 1);
        Check(last.Equip(3, GearSlot.Off) && last.Add(ItemGenerator.Fixed(ItemCatalog.Items.Last())), "vacate slot");
        Check(account.Commit(vault.Finish(final, last, ExitReason.Completed)!, 8, true) == 0 &&
            account.Overflow.Count == 1 && !account.Claim(), "overflow");
        account = Profile.Restore(account.Capture());
        Check(account.Pack.Salvage(3, account.Pack.At(3)!) && account.Claim() && !account.Claim(), "claim once");
    }
}
