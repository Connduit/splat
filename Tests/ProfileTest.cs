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
            GD.Print("PASS profile, progression, loadouts, economy, settlement, recovery");
            GetTree().Quit();
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            GetTree().Quit(1);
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
