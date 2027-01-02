using Godot;
using System;
using System.IO;
using System.Linq;

public partial class ProfileTest : Node
{
    private static void CheckSecureRewards()
    {
        var rewards = new Profile("Rewards",calling:Calling.Find("mage"));
        var runId = Guid.NewGuid();
        var gear = rewards.Begin(runId);
        var vault = new SessionVault();
        vault.Begin(gear,1);
        Item Ring() => ItemGenerator.Fixed(ItemCatalog.Items.Single(i=>i.Id=="ring"));
        var prize = Ring();
        var held = Ring();
        gear.Award(prize);
        Check(gear.Add(held) && gear.Protect(0),"protect alongside prize");
        Check(rewards.Commit(vault.Finish(runId,gear,ExitReason.Completed)!,0,false)>=0,"win with empty bag");
        rewards = Profile.Restore(rewards.Capture());
        Check(rewards.Pack.Free==0 && rewards.Pack.Secure.Single().Id==held.Id &&
            rewards.Overflow.Single().Id==prize.Id && rewards.Claim() && !rewards.Claim() &&
            rewards.Pack.At(0)?.Id==prize.Id,"merchant holds prize despite empty bag");
        runId = Guid.NewGuid();
        gear = rewards.Begin(runId);
        vault = new SessionVault();
        vault.Begin(gear,1);
        var replacement = Ring();
        Check(gear.Release(0) && gear.Add(replacement) && gear.Protect(2),"replace persistent secure item");
        Check(rewards.Commit(vault.Finish(runId,gear,ExitReason.Death)!,0,false)>=0 &&
            rewards.Pack.Secure.Single().Id==replacement.Id && rewards.Pack.At(1)?.Id==held.Id,
            "released owned item returns once and replacement stays secure");
    }

    private static void CheckSoloOffhand()
    {
        var profile = new Profile("Solo", calling: Calling.Find("mage"));
        var gear = profile.Pack;
        Item Gear(string id) => ItemGenerator.Fixed(ItemCatalog.Items.Single(i => i.Id == id));
        var shield = Gear("shield");
        Check(gear.Add(shield) && !gear.Equip(0, GearSlot.Off), "staff blocks shield");
        Check(gear.Unequip(GearSlot.Main) && gear.Equip(0, GearSlot.Off), "standalone shield");
        Check(!Loadout.Fits(null, Gear("guard")) && !Loadout.Fits(null, Gear("quiver")) &&
            Loadout.Fits(null, Gear("book")), "standalone accessories");
        Check(gear.Add(Gear("wand")) && gear.Equip(0, GearSlot.Main) &&
            gear.UnequipTo(GearSlot.Main, 0) && gear.Worn(GearSlot.Off)==shield &&
            gear.Equip(0, GearSlot.Main) && gear.Unequip(GearSlot.Main) &&
            gear.Worn(GearSlot.Off)==shield, "drag and double-click preserve offhand");
        profile = Profile.Restore(profile.Capture());
        var id = Guid.NewGuid();
        var run = profile.Begin(id);
        var vault = new SessionVault();
        vault.Begin(run, 1);
        Check(run.Worn(GearSlot.Off)?.Id == shield.Id &&
            profile.Commit(vault.Finish(id, run, ExitReason.Completed)!, 0, false) >= 0 &&
            profile.Pack.Worn(GearSlot.Main)==null && profile.Pack.Worn(GearSlot.Off)?.Id == shield.Id,
            "standalone shield survives save and dungeon");
    }

    private void HavenChecks()
    {
        CheckSecureRewards();
        CheckSoloOffhand();
        var legacy=new Profile("Old pack",calling:Calling.Find("mage"));
        var ring=ItemGenerator.Fixed(ItemCatalog.Items.Single(i=>i.Id=="ring"));
        foreach (var (callingId, label) in new[] { ("mage", "+8 Maximum Mana"), ("rogue", "+8 Maximum Energy"), ("warrior", "inactive, Rage capped at 50") })
        {
            var pack = new Profile("Check", calling: Calling.Find(callingId)).Pack;
            Check(ring.Definition.DescribeStats(pack.Character!.Resource, ring.Base).Contains(label) &&
                ItemCatalog.Items.Single(d=>d.Id=="book").DescribeStats(pack.Character.Resource).Contains(label.Replace("+8", "+14")),
                "merchant and catalog resource labels " + callingId);
            Check(InventoryView.Describe(ring, pack).Contains(label) &&
                InventoryView.Describe(ring, pack, true).Contains(label), "resource tooltip " + callingId);
        }
        legacy.Pack.Add(ring);
        legacy.Pack.Collect(15,0);
        Check(legacy.Pack.Move(29,19),"legacy currency setup");
        var snapshot20=legacy.Capture();
        var expanded=Profile.Restore(snapshot20 with {Pack=snapshot20.Pack with {
            Bag=snapshot20.Pack.Bag[..20],StackCells=snapshot20.Pack.StackCells![..20] }});
        Check(expanded.Pack.Capacity==30 && expanded.Pack.At(0)?.Id==ring.Id &&
            expanded.Pack.StackAt(19)==0 && expanded.Pack.Gold==15,"expand pack in place");
        Check(legacy.DepositAll(0,preview:true)==(1,1) && legacy.Pack.Gold==15 &&
            legacy.DepositAll(0)==(1,1) && legacy.Stash.Gold==15 && legacy.Stash.Items().Contains(ring) &&
            legacy.DepositAll(0)==(0,0),"one deposit stores equipment and currency");
        var old=new Profile("Haven",20,Calling.Find("warrior"));
        old.Pack.Collect(80,6);
        var slots=new Profile("Purse",calling:Calling.Find("warrior"));
        slots.Pack.Collect(80,6);
        var bag=slots.Pack;
        Check(bag.Room==28 && bag.StackAt(29)==0 && bag.StackAt(28)==2,"gold and iron stacks");
        Check(bag.Move(29,1) && bag.StackAt(1)==0 && bag.Free==0,"drag gold");
        slots=Profile.Restore(slots.Capture());
        bag=slots.Pack;
        Check(bag.StackAt(1)==0 && bag.Room==28,"stack position round trip");
        Check(slots.MoveAllCurrency(true)==2 && bag.Room==30,"empty stacks release cells");
        while (bag.Room>1) Check(bag.Add(ItemGenerator.Fixed(ItemCatalog.Items[0])),"fill pack");
        var drops=new WorldLoot(1);
        drops.Reward(EnemyRank.Common,default,1,new(0,1,1));
        Check(drops.Pickup(default,bag) && bag.Free<0 && bag.Gold==1 && bag.Iron==0 &&
            drops.Drops.Length==1 && drops.Drops[0].Iron==1,"only one new stack fits");
        Check(!slots.MoveStock(0,1,false) && !drops.Pickup(default,bag) &&
            slots.MoveAllCurrency(false,preview:true)==1 && slots.MoveAllCurrency(false)==1 &&
            bag.Gold==81 && slots.Stash.Stock(0)==6,"full pack merges only existing stacks");
        Check(slots.MoveCurrency(0,81,true) && drops.Pickup(default,bag) && bag.Iron==1 &&
            drops.Drops.Length==0 && bag.Free<0,"released cell accepts remaining currency");
        Check(bag.Move(29,0) && bag.StackAt(0)==2 && bag.At(29)!=null,"swap gear and stack");
        bag.Sort();
        Check(bag.StackAt(29)==2 && bag.Room==0,"sort preserves stacks");
        var full=slots.Capture();
        var legacyStacks=Profile.Restore(full with {Pack=full.Pack with {StackCells=null,Dust=7}});
        Check(legacyStacks.Pack.Room==0 && legacyStacks.Pack.Dust+legacyStacks.Stash.Dust==7 &&
            legacyStacks.Pack.Iron+legacyStacks.Stash.Stock(0)==7,"legacy excess banked without loss");
        var rareStack=new ItemGenerator(17).Generate(10,quality:Quality.Rare)!;
        Check(slots.MoveStock(0,1,true) && bag.Add(rareStack) && !bag.Salvage(29,rareStack) &&
            bag.At(29)==rareStack && bag.Dust==0,"recycling requires room for new stacks");
        var initial=old.Capture();
        var materials=new int[Loadout.Materials.Length];
        materials[1]=4;
        materials[6]=9;
        materials[7]=2;
        var oldStock=Enumerable.Range(0,18).ToArray();
        oldStock[0]=0;
        var oldCells=new int[initial.Pack.Bag.Length];
        oldCells[0]=16;
        var merged=Profile.Restore(initial with {Version=18,Pack=initial.Pack with {Stock=oldStock,StackCells=oldCells},
            Stash=initial.Stash with {Stock=oldStock}});
        Check(merged.Pack.Stock(6)==63 && merged.Stash.Stock(6)==63 &&
            merged.Pack.StackAt(0)==Loadout.FirstOrb+2 && Smithing.Orbs.All(o=>merged.Pack.Stock(o.Tier)==o.Tier+6 &&
            merged.Stash.Stock(o.Tier)==o.Tier+6),"merge regional stock and remap orb cells");
        Check(Profile.Restore(merged.Capture()).Pack.Stock(6)==63,"migration once");
        var capped=new int[13];
        Array.Fill(capped,100000000,6,7);
        var large=Profile.Restore(initial with {Version=18,Stash=initial.Stash with {Stock=capped}});
        Check(Profile.Restore(large.Capture()).Stash.Stock(6)==700000000,"full reagent stacks survive consolidation");
        var supplies=Profile.Restore(initial with { Pack=initial.Pack with { Stock=materials } });
        var inventory=supplies.Pack;
        Check(inventory.Room==inventory.Capacity-5,"base, catalyst and orb stacks occupy three additional cells");
        foreach (int tier in new[]{1,6,7})
        {
            int source=Enumerable.Range(0,inventory.Capacity).Single(i=>inventory.StackAt(i)==tier+2);
            Check(inventory.Move(source,0) && inventory.StackAt(0)==tier+2 &&
                inventory.Currency(tier+2)==materials[tier],"material stack moves as one item");
            int room=inventory.Room;
            Check(supplies.MoveStock(tier,materials[tier],true) && inventory.Room==room+1 && inventory.StackAt(0)<0,
                "depositing a material stack frees its slot");
        }
        var wallet=Profile.Restore(initial with {Pack=initial.Pack with {Dust=8}});
        int starting=wallet.Pack.Gold;
        Check(wallet.MoveCurrency(0,20,true) && wallet.MoveCurrency(1,5,true) &&
            !wallet.MoveCurrency(1,4,true) && !wallet.MoveCurrency(0,21,false) &&
            !wallet.MoveCurrency(0,-1,true),"currency transfer bounds");
        wallet=Profile.Restore(wallet.Capture());
        Check(wallet.Stash.Gold==20 && wallet.Pack.Gold==starting-20 &&
            wallet.Stash.Dust==5 && wallet.Pack.Dust==3,"stash currency persistence");
        Check(wallet.Create("Second",Calling.Find("ranger")),"shared currency character");
        int otherGold=wallet.Pack.Gold;
        Check(wallet.MoveCurrency(0,20,false) && wallet.MoveCurrency(1,5,false) &&
            wallet.Pack.Gold==otherGold+20 && wallet.Pack.Dust==5 &&
            wallet.Stash.Gold==0 && wallet.Stash.Dust==0,"shared currency withdrawal");
        var bulk=Profile.Restore(initial with {Pack=initial.Pack with {Dust=7},StashGold=99999999});
        int iron=bulk.Pack.Iron;
        Check(bulk.MoveAllCurrency(true,true)==1 && bulk.Stash.Stock(0)==iron &&
            bulk.Pack.Gold==starting && bulk.Pack.Dust==7,"material-only deposit");
        Check(bulk.MoveAllCurrency(true,preview:true)==2 && bulk.Stash.Dust==0 &&
            bulk.MoveAllCurrency(true)==2 && bulk.Stash.Gold==100000000 &&
            bulk.Pack.Gold==starting-1 && bulk.Stash.Dust==7,"bulk preview and stack cap");
        Check(bulk.MoveAllCurrency(false,true)==1 && bulk.Pack.Iron==iron &&
            bulk.MoveAllCurrency(false)==2 && bulk.Pack.Dust==7 && bulk.Pack.Gold==100000000 &&
            bulk.Stash.Gold==starting-1 && bulk.MoveAllCurrency(false)==0,"bulk withdrawal preserves excess");
        Item Gear(string id)=>ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id==id));
        var axe=Gear("axe");
        Check(old.Stash.Add(axe),"old storage");
        var saved=old.Capture() with {Version=14,Tabs=null,History=null};
        var p=Profile.Restore(saved);
        Check(p.Tabs.Count==4 && p.Stash.Capacity==80 && p.Stash.At(0)?.Id==axe.Id,"v14 expansion");
        p.Tabs[2]=new(){Name="Tools",Ink=2,Affinity=ItemCategory.Weapon};
        var bow=Gear("bow");
        Check(p.Pack.Add(bow) && p.Destination(bow,0)==40 && p.Pack.Transfer(0,p.Stash,40),"affinity");
        p.Stash.Sort(40,20);
        Check(p.Stash.At(0)?.Id==axe.Id && p.MoveStock(0,4,true) && !p.MoveStock(0,5,false),"bounded stack split");
        var before=p.Pack.Bonuses();
        var main=p.Pack.Main;
        var h=p.Hero;
        h.Style=new Appearance {Hair=3,Dye=2}.Change(GearSlot.Main,"axe");
        Check(h.Style.Resolve(p.Pack,GearSlot.Main)=="axe" &&
            h.Style.Change(GearSlot.Main,"bow").Resolve(p.Pack,GearSlot.Main)==main.Id &&
            h.Style.Change(GearSlot.Main,"greatsword").Resolve(p.Pack,GearSlot.Main)==main.Id &&
            p.Pack.Main==main && Enum.GetValues<GearStat>().All(s=>p.Pack.Bonuses()[s]==before[s]),"cosmetics isolated");
        var outfit=new Outfit(Guid.NewGuid(),"Court",h.Style);
        h.Outfits.Add(outfit);
        var build=SavedBuild.Capture("Guard",p) with {OutfitId=outfit.Id};
        h.Builds.Add(build);
        h.Style=new();
        p=build.Preview(p,out _);
        Check(p.Hero.Style.Hair==3 && p.Tabs[2].Name=="Tools","linked outfit");
        Check(p.Pack.Brew() && !p.Pack.Brew(),"one tonic");
        var body=new Combatant(0,new CharacterStats(100,100,1,1));
        body.Receive(new Damage(1,DamageType.Physical,80,0,1),1);
        Check(!p.Pack.TryTonic(body),"no tonic use in Haven");
        var id=Guid.NewGuid();
        var copy=p.Begin(id);
        Check(p.MoveAllCurrency(true)==0 && !p.MoveCurrency(0,1,true),"no gold deposits during runs");
        var vault=new SessionVault();
        vault.Begin(copy,1);
        Check(copy.TryTonic(body) && body.Health==40 && !copy.TryTonic(body),"single expedition dose");
        var lost=Gear("staff");
        Check(copy.Add(lost) && !copy.Transfer(0,p.Stash,1) && !p.MoveStock(0,1,false),"no live deposits");
        var result=vault.Finish(id,copy,ExitReason.Death)!;
        Check(p.Commit(result,100,false)>=0 && p.Commit(result,100,false)<0 &&
            !p.OwnedItems().Any(i=>i.Id==lost.Id) && !p.Discoveries.ContainsKey("base/staff"),"death cannot unlock gear");
        var first=p.Hero.Id;
        Check(p.Create("Other",Calling.Find("ranger")) && p.MoveStock(0,4,false) && p.Stash.Transfer(40,p.Pack,0),"shared ownership");
        var restored=Profile.Restore(System.Text.Json.JsonSerializer.Deserialize<ProfileData>(
            System.Text.Json.JsonSerializer.Serialize(p.Capture()))!);
        Check(restored.Pack.At(0)?.Id==bow.Id && restored.Stash.At(40)==null && restored.Stash.Stock(0)==0 &&
            restored.History.Titles.Contains("host") && restored.Hero.Records.Read("Kills")==0 &&
            restored.Totals().Read("Kills")==100 && restored.Delete(first) && restored.Totals().Read("Kills")==100,"lifetime records");
        Check(Bestiary.All.All(e=>Bestiary.Key(e.Region,e.Enemy.Name)==e.Id),"regional enemy keys");
        var keeper=Bestiary.All.First(e=>e.Region==Province.Crypt && e.Enemy.Rank==EnemyRank.Guardian);
        var enemies=new EnemySimulation(1,new CryptBounds(10));
        Check(enemies.TrySpawn(keeper.Enemy,new(100,100),default),"record target");
        var run=new SurvivalRun(42,body,restored.Hero.CreateSlots(),new("Hollow",1,1));
        run.Start();
        run.Observe(new Hit(0,enemies.Active[0].Id,DamageType.Fire,85,false,true),enemies);
        restored.Begin(run.Id);
        Check(restored.Commit(new(run.Id,ExitReason.Completed,[],[],[],0,0,0,0),0,false,run)>=0 &&
            restored.History.Defeats[keeper.Id]==1 && restored.Hero.Records.Read("Best hit")==85,"settled bestiary");
        var assisted=new SurvivalRun(43,body,restored.Hero.CreateSlots(),new("Hollow",1,1)) { Assisted=true };
        assisted.Tally.Add("Damage",900);
        restored.Begin(assisted.Id);
        restored.Commit(new(assisted.Id,ExitReason.Death,[],[],[],0,0,0,0),0,false,assisted);
        Check(restored.Hero.Records.Read("Damage")==85,"ignore debug damage");
        Check(GameShell.Shortcut(new InputEventKey { PhysicalKeycode=Key.Space },"interact"),"Space interacts in Haven");
        var local=new Profile("Practice",calling:Calling.Find("mage"));
        var haven=GD.Load<PackedScene>("res://Scenes/Haven.tscn").Instantiate<Haven>();
        haven.Actor.Gear=local.Pack;
        AddChild(haven);
        foreach (var station in Haven.Stations)
        {
            haven.Actor.Position=station.Position;
            Check(haven.Bounds.Contains(station.Position) && haven.Nearest()==station.Page,"reachable "+station.Name);
        }
        var view=new InventoryView { Player=haven.Actor };
        haven.AddChild(view);
        var statsKey=new InputEventKey { PhysicalKeycode=Key.C,Pressed=true };
        view._Input(statsKey);
        var labels=view.FindChildren("*","Label",true,false).Cast<Label>().Where(l=>l.ClipText).ToArray();
        Check(labels.Any(l=>l.Text=="Critical multiplier") && labels.Any(l=>l.Text=="Fire resist"),"stats sections");
        foreach (var label in labels)
            Check(label.GetThemeFont("font").GetStringSize(label.Text,fontSize:label.GetThemeFontSize("font_size")).X<=label.Size.X,
                "clipped stat "+label.Text);
        view._Input(statsKey);
        var inventoryKey=new InputEventKey { PhysicalKeycode=Key.I,Pressed=true };
        view._Input(inventoryKey);
        var inventoryPanel=view.GetChild<ColorRect>(0);
        var search=inventoryPanel.GetChildren().OfType<LineEdit>().Single();
        var hint=inventoryPanel.GetChildren().OfType<Label>().Single(l=>l.Text.StartsWith("Double-click to equip"));
        Check(search.Position.Y>=hint.GetRect().End.Y && search.GetRect().End.Y<=470,"empty inventory search clears hint and details");
        Check(inventoryPanel.GetChildren().OfType<Panel>().Count(p=>p.Size==new Vector2(640,720))==2 &&
            inventoryPanel.GetChildren().OfType<ItemSlot>().Count(c=>c.Size==Vector2.One*Ui.PackSize)==30,"inventory shortcut matches trade panes");
        view._Input(inventoryKey);
        view.QueueFree();
        string snapshot=System.Text.Json.JsonSerializer.Serialize(local.Capture());
        for (int defense=0;defense<3;defense++)
        {
            haven.Practice(1+2*defense,defense);
            for (int tick=0;tick<180;tick++) haven._PhysicsProcess(1d/60);
            Check(haven.SampleDamage>0 && haven.Practicing,"practice connects "+defense);
            haven.RefreshLoadout();
            Check(!haven.Practicing && System.Text.Json.JsonSerializer.Serialize(local.Capture())==snapshot,"no practice rewards");
        }
        haven.QueueFree();
        GD.Print("PASS 82 training isolation, stations and automatic attacks");
        GD.Print("PASS 82 migration, affinity, ownership, death, appearance isolation, outfits, bestiary and lifetime records");
    }
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    public override void _Ready()
    {
        try
        {
            Run();
            Resources();
            TalentPools();
            TalentChecks();
            BranchChecks();
            Classes();
            Smith();
            OrbClicks();
            InspectGear();
            EndgameChecks();
            HavenChecks();
            GD.Print("PASS profile, progression, loadouts, economy, settlement, recovery");
            GetTree().Quit();
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            GetTree().Quit(1);
        }
    }

    private void InspectGear()
    {
        var item=new ItemGenerator(42).Generate(14,quality:Quality.Rare)!;
        var slot=new ItemSlot { Item=item,Gear=new Profile("Compare",calling:Calling.Find("mage")).Pack,
            Size=new(50,50),TooltipText="Equipment" };
        AddChild(slot);
        Check(slot.TooltipText=="" && slot._GetTooltip(default)=="","no native gear tooltip");
        var pos=slot.GetGlobalRect().GetCenter();
        GetViewport().PushInput(new InputEventMouseMotion { Position=pos,GlobalPosition=pos },true);
        foreach (var key in new[]{Key.Tab,Key.Shift})
        foreach (bool down in new[]{true,false})
        {
            GetViewport().PushInput(new InputEventKey { Keycode=key,Pressed=down },true);
            var layer=slot.GetChildren().OfType<CanvasLayer>().Single();
            var cards=layer.GetChildren().OfType<HBoxContainer>().Single(c=>c.Visible);
            Check(!down || cards.GetChildCount()==1,$"{key} replaces comparison cards");
            var lines=cards.FindChildren("*","Label",true,false).Cast<Label>().Select(l=>l.Text).ToArray();
            Check(lines.Any(l=>l.Contains("Best possible tier"))==down &&
                lines.Any(l=>l.Contains(item.Rolls[0].Definition.Kind.ToString()))==down &&
                lines.Any(l=>l.Contains("Hold Shift or Tab"))!=down,$"live {key} gear details");
        }
        slot.QueueFree();
    }

    private void OrbClicks()
    {
        var profile=new Profile("Orbs",calling:Calling.All[0]);
        profile.Pack.Collect(80,6);
        while (profile.Hero.Level<5) profile.Grant(Hero.Rules.Required(profile.Hero.Level));
        var pack=profile.Pack;
        var flux=Smithing.Orb(Method.Reforge)!;
        var gear=new ItemGenerator(123).Generate(4,quality:Quality.Rare)!;
        Check(pack.Add(gear) && pack.Mint(flux),"direct orb setup");
        var panel=new Control { Size=new(500,150),ProcessMode=ProcessModeEnum.Always };
        AddChild(panel);
        var source=new ItemSlot { Size=new(50,50) };
        var target=new ItemSlot { Position=new(80,0),Size=new(50,50),Item=gear };
        panel.AddChild(source);
        panel.AddChild(target);
        int applied=0;
        source.EnableOrb(panel,pack,flux.Tier+2,_=>applied++);
        target.EnableDrag(pack,()=>{},0);
        void Click(ItemSlot cell,MouseButton button)
        {
            var pos=cell.GetGlobalRect().GetCenter();
            GetViewport().PushInput(new InputEventMouseMotion { Position=pos,GlobalPosition=pos },true);
            foreach (bool down in new[]{true,false})
                GetViewport().PushInput(new InputEventMouseButton {
                    ButtonIndex=button,Pressed=down,Position=pos,GlobalPosition=pos
                },true);
        }
        Click(source,MouseButton.Right);
        Click(source,MouseButton.Right);
        Click(target,MouseButton.Left);
        Check(pack.OrbCount(flux)==1 && applied==0,"cancel without spending");
        Click(source,MouseButton.Right);
        gear.Locked=true;
        Click(target,MouseButton.Left);
        Check(pack.OrbCount(flux)==1 && applied==0,"locked target preserves orb");
        gear.Locked=false;
        Click(target,MouseButton.Left);
        Check(applied==1 && pack.OrbCount(flux)==0 && pack.At(0)!=gear && pack.At(0)!.Id==gear.Id &&
            pack.At(0)!.Definition.Implicit==gear.Definition.Implicit && pack.At(0)!.Rolls.Count==gear.Rolls.Count,
            "right-click orb then left-click gear");
        panel.QueueFree();
        pack.Collect(0,12);
        Check(pack.Mint(flux) && pack.Mint(flux) && profile.MoveStock(flux.Tier,1,false) &&
            pack.Transfer(0,profile.Stash,0),"stash gear and carried orb");
        var stored=profile.Stash.At(0)!;
        Check(pack.ApplyOrb(flux,profile.Stash,0,stored)==null && pack.Stock(flux.Tier)==0 &&
            pack.ApplyOrb(flux,profile.Stash,0,stored)!=null && pack.OrbCount(flux)==1 &&
            Profile.Restore(profile.Capture()).Stash.At(0)!.Id==gear.Id,"stash roll, stale target and persistence");
    }

    private static void ForgePayments()
    {
        var profile=new Profile("Forge",calling:Calling.All[0]);
        profile.Pack.Collect(80,6);
        var legacy=profile.Capture();
        profile=Profile.Restore(legacy with { Pack=legacy.Pack with { Stock=new int[13] } });
        var flux=Smithing.Orb(Method.Reforge)!;
        Check(profile.Pack.OrbCount(flux)==0 && profile.MoveStock(0,4,true) && profile.Pack.Mint(flux) &&
            profile.Pack.Iron==0 && profile.Stash.Stock(0)==0 && !profile.Pack.Mint(flux),"legacy stock and split orb cost");
        profile=Profile.Restore(profile.Capture());
        Check(profile.MoveStock(flux.Tier,1,false) && profile.Pack.Stock(flux.Tier)==1,"orb saved and withdrawn");
        profile=new Profile("Forge",calling:Calling.All[0]);
        profile.Pack.Collect(80,6);
        var bag=profile.Pack;
        var sword=ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id=="sword"));
        Check(bag.Add(sword) && profile.MoveCurrency(0,75,true) && profile.MoveStock(0,5,true),"split funding");
        Check(bag.Funded(sword) && bag.UpgradeItem(0,sword) && bag.Gold==0 && bag.Iron==0 &&
            profile.Stash.Gold==65 && profile.Stash.Stock(0)==3,"temper spends carried balances first");
        var drill=Smithing.Recipes.Single(r=>r.Action==Method.Drill);
        Check(bag.CraftIssue(0,sword,drill,0,0)==null && profile.Stash.Stock(0)==3 &&
            bag.Craft(0,sword,drill,0,0) && profile.Stash.Stock(0)==0,"stash-only iron and free preview");
        while (profile.Hero.Level<10) profile.Grant(Hero.Rules.Required(profile.Hero.Level));
        var rare=new ItemGenerator(42).Generate(14,quality:Quality.Rare)!;
        Check(bag.Add(rare),"forge test gear");
        var snapshot=profile.Capture();
        var carried=new int[Loadout.Materials.Length];
        var stored=new int[Loadout.Materials.Length];
        carried[2]=1;
        var enchant=Smithing.Recipes.Single(r=>r.Action==Method.Enchant);
        int cost=bag.Cost(rare,enchant.Action).Count;
        stored[2]=cost-2;
        Profile Reload()=>Profile.Restore(snapshot with {
            Pack=snapshot.Pack with {Stock=carried,Dust=1},
            Stash=snapshot.Stash with {Stock=stored,Dust=4}
        });
        var restored=Reload();
        var pack=restored.Pack;
        Check(!pack.Craft(1,pack.At(1),enchant,0,0) && pack.Dust==1 && restored.Stash.Dust==4 &&
            pack.Stock(2)==1 && restored.Stash.Stock(2)==cost-2,"no partial forge charge");
        stored[2]=cost;
        restored=Reload();
        pack=restored.Pack;
        Check(pack.Craft(1,pack.At(1),enchant,0,0) && pack.Dust==0 && restored.Stash.Dust==2 &&
            pack.Stock(2)==0 && restored.Stash.Stock(2)==1,"split dust and alloy after reload");
        var final=Profile.Restore(restored.Capture());
        Check(final.Stash.Dust==2 && final.Stash.Stock(2)==1 && final.Pack.At(1)!.Enchant!=null,
            "persist both sides of forge payment");
    }

    private static void Smith()
    {
        ForgePayments();
        var store=new ProfileStore(Path.Combine(Path.GetTempPath(), $"smith-{Guid.NewGuid()}"));
        var chaosStore=new ProfileStore(Path.Combine(Path.GetTempPath(), $"chaos-{Guid.NewGuid()}"));
        var chaos=new Profile("ShadowDamage",calling:Calling.All[0]);
        var sword=new ItemData(Guid.NewGuid(),"sword",20,Quality.Common,5,false,0,[],
            Sockets:1,Runes:[GearStat.ChaosDamage]).Restore(new());
        Check(chaos.Pack.Add(sword) && chaosStore.Save(chaos),"save chaos rune");
        var serialized=File.ReadAllText(chaosStore.Path);
        Check(serialized.Contains("ChaosDamage"),"new stat name");
        File.WriteAllText(chaosStore.Path,serialized.Replace("ChaosDamage","ShadowDamage"));
        var converted=chaosStore.Read()!;
        Check(converted.Hero.Name=="ShadowDamage" && converted.Pack.Items().Any(i=>i.Runes.Contains(GearStat.ChaosDamage)),
            "legacy shadow rune loads as chaos without changing player text");
        var legacy=new Profile("Seventh",calling:Calling.All[0]);
        var oldStore=new ProfileStore(Path.Combine(Path.GetTempPath(),$"old-{Guid.NewGuid()}"));
        Check(oldStore.Save(legacy,true),"prepare previous format");
        var json=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(oldStore.Path))!;
        json["Version"]=7;
        var character=json["Characters"]![0]!.AsObject();
        foreach (var key in new[]{"Filters","FilterIndex","Supports"}) character.Remove(key);
        var oldPack=json["Pack"]!;
        oldPack.AsObject().Remove("Dust");
        oldPack.AsObject().Remove("Stock");
        var oldWeapon=oldPack["Worn"]!["Main"]!.AsObject();
        oldWeapon["Starter"]=true;
        oldWeapon["Base"]=0;
        foreach (var key in new[]{"Mark","Sockets","Runes","Enchant","Favorite","Locked","PendingRecycle"}) oldWeapon.Remove(key);
        var bytes=json.ToJsonString();
        File.WriteAllText(oldStore.Path,bytes);
        var migrated=oldStore.Read()!;
        Check(migrated.Pack.Worn(GearSlot.Main)!.Id==legacy.Pack.Worn(GearSlot.Main)!.Id &&
            !migrated.Pack.Worn(GearSlot.Main)!.Starter && !migrated.Hero.Filter.Recycle && oldStore.Save(migrated) &&
            File.ReadAllText(oldStore.Path+$".v7-{legacy.Id}.bak")==bytes,"v7 identity and backup");
        foreach (bool sell in new[]{true,false})
        {
            var owner=new Profile("Arms",calling:Calling.All[0]);
            owner.Pack.Collect(80,6);
            var bag=owner.Pack;
            if (bag.Worn(GearSlot.Off)!=null) bag.Unequip(GearSlot.Off);
            int weaponSlot=bag.Free;
            Check(bag.Unequip(GearSlot.Main),"remove starter");
            var weapon=bag.At(weaponSlot)!;
            Check(bag.UpgradeItem(weaponSlot,weapon),"temper starter");
            Check(bag.Craft(weaponSlot,weapon,Smithing.Recipes.Single(r=>r.Action==Method.Drill),0,0),"socket starter");
            weapon=bag.At(weaponSlot)!;
            Check(sell ? bag.Sell(weaponSlot,weapon) : bag.Salvage(weaponSlot,weapon),"dispose starter");
            Check(Profile.Restore(owner.Capture()).Pack.Main.Id==Weapon.Unarmed.Id,"unarmed reload");
        }
        var shopper=new Profile("Buyer",calling:Calling.All[0]);
        shopper.Pack.Collect(80,6);
        var wallet=shopper.Pack;
        var initial=wallet.Vendor.ToArray();
        int startGold=wallet.Gold;
        Check(wallet.RefreshVendor() && wallet.Gold==startGold-Commerce.RefreshPrice &&
            wallet.Vendor.Except(initial).Any(),"paid refresh");
        var savedShop=Profile.Restore(shopper.Capture()).Pack;
        Check(savedShop.Vendor.SequenceEqual(wallet.Vendor) && !savedShop.Buy(initial.Except(wallet.Vendor).First()) &&
            savedShop.Buy(savedShop.Vendor[0]),"stock saved and stale offer rejected");
        Check(!new Loadout(2,false).RefreshVendor(),"no free reroll");
        var account=new Profile("Smith",calling:Calling.All[0]);
        while (account.Hero.Level<10) account.Grant(Hero.Rules.Required(account.Hero.Level));
        var pack=account.Pack;
        var gen=new ItemGenerator(34);
        pack.Collect(2000,500);
        var high=new Loadout(4,false);
        high.Collect(5000,5000);
        var mythic=gen.Generate(15,quality:Quality.Mythic)!;
        Check(high.Add(mythic) && !high.UpgradeItem(0,mythic) && high.Iron==5000,"iron alone cannot temper mythic");
        int needed=high.Cost(mythic).Count;
        for (int i=0;i<needed;i+=3)
        {
            var source=gen.Generate(15,quality:Quality.Mythic)!;
            Check(high.Add(source) && high.Salvage(1,source),"shard salvage");
        }
        Check(high.UpgradeItem(0,mythic) && high.MaterialCount(5)==3-needed,"pay exact shards");
        gen=new ItemGenerator(34);
        for (int n=0;n<40;n++)
        {
            var dust=gen.Generate(1,quality:Quality.Rare)!;
            Check(pack.Add(dust) && pack.Salvage(0,dust),"rare salvage");
        }
        var item=Enumerable.Range(0,100).Select(_=>gen.Generate(1,quality:Quality.Rare)!)
            .First(x=>x.Rolls[0].Minimum<x.Rolls[0].Maximum);
        Check(pack.Add(item),"forge input");
        void Craft(Method method,int choice=0)
        {
            var old=pack.At(0)!;
            var recipe=Smithing.Recipes.Single(r=>r.Action==method);
            var orb=Smithing.Orb(method);
            if (orb!=null)
            {
                Check(!pack.Craft(0,old,recipe,0,choice) && pack.Mint(orb),"requires "+orb.Name);
                Check(pack.Mint(orb) && account.MoveStock(orb.Tier,1,false) &&
                    !pack.Craft(-1,old,recipe,0,choice) && pack.OrbCount(orb)==2,"invalid target preserves orbs");
            }
            int gold=pack.Gold,iron=pack.Iron,dust=pack.Dust;
            Check(pack.Craft(0,old,recipe,0,choice),method.ToString());
            if (orb!=null) Check(pack.Stock(orb.Tier)==0 && account.Stash.Stock(orb.Tier)==1,
                "spend one carried "+orb.Name);
            Check(pack.At(0)!.Id==item.Id && !pack.Craft(0,old,recipe,0,choice) &&
                pack.Gold==gold-recipe.Gold && pack.Iron==iron-recipe.Iron && pack.Dust==dust-recipe.Dust,
                "stable identity and no replay");
        }
        Craft(Method.Roll);
        var kept=pack.At(0)!.Rolls[0];
        Craft(Method.Preserve);
        Check(pack.At(0)!.Rolls[0]==kept,"locked roll");
        Craft(Method.Reforge);
        var beforeAlteration=pack.At(0)!;
        Check(Smithing.Prepare(beforeAlteration,Method.Replace,-1,-1,new Random(81),out var randomRoll)==null &&
            Smithing.Prepare(beforeAlteration,Method.Replace,0,1,new Random(81),out var withTarget)==null &&
            randomRoll.Rolls.SequenceEqual(withTarget.Rolls) && randomRoll.Rolls.Length==beforeAlteration.Rolls.Count,
            "Alteration replaces all explicit modifiers independent of target and group");
        Craft(Method.Replace);
        Craft(Method.Remove);
        Craft(Method.Add);
        Craft(Method.Drill);
        Craft(Method.Inlay);
        Craft(Method.Extract);
        Craft(Method.Inlay,1);
        Craft(Method.Enchant);
        Craft(Method.Cleanse);
        Craft(Method.Enchant,2);
        var before=pack.At(0)!;
        before.Locked=true;
        Check(!pack.Sell(0,before) && !pack.Salvage(0,before) && !pack.UpgradeItem(0,before),"locked");
        var rare=Enumerable.Range(0,100).Select(_=>gen.Generate(15,quality:Quality.Rare)!).First(i=>i.Rolls[0].Tier==4);
        Check(pack.Add(rare) && pack.Craft(1,rare,Smithing.Recipes.Single(r=>r.Action==Method.Raise),0,0)
            && pack.At(1)!.Rolls[0].Tier is 3 or 4,"tier roll");
        int remainingDust=pack.Dust;
        Check(pack.Craft(-1,null,Smithing.Recipes.Single(r=>r.Action==Method.Create),0,0),"create");
        var hero=account.Hero;
        Check(hero.Attach("cleave",Support.FocusedImpact) && !hero.Attach("cleave",Support.Multishot),"support eligibility");
        hero.FilterIndex=2;
        hero.Filter.Recycle=true;
        Check(store.Save(account,true),store.Error);
        account=store.Read()!;
        pack=account.Pack;
        Check(pack.At(0) is { Locked:true, Enchant:not null } saved &&
            saved.Runes.SequenceEqual(before.Runes) && saved.Id==before.Id && pack.Dust==remainingDust && saved.Enchant==before.Enchant &&
            account.Hero.Attached("cleave").Contains(Support.FocusedImpact) && account.Hero.Filter.Recycle,"craft save");
        var id=Guid.NewGuid();
        var run=account.Begin(id);
        var vault=new SessionVault();
        vault.Begin(run,1);
        var drop=gen.Generate(1,quality:Quality.Common)!;
        var safe=gen.Generate(1,quality:Quality.Common)!;
        int slot=run.Free;
        Check(run.Add(safe) && run.Protect(slot) && run.Add(drop) && !run.Craft(slot,drop,Smithing.Recipes[7],0,0),"extraction boundary");
        var result=vault.Finish(id,run,ExitReason.Extracted)!;
        Check(account.Commit(result,0,false)>=0 && account.Commit(result,0,false)<0,"single commit");
        Check(pack.RecycleRewards(account.Hero.Filter)==1 && pack.RecycleRewards(account.Hero.Filter)==0 &&
            pack.Items().Any(i=>i.Id==safe.Id) && !pack.Items().Any(i=>i.Id==drop.Id),"smith excludes protected reward");
        var world=new WorldLoot(7) { Filter=account.Hero.Filter };
        world.Place(gen.Generate(1,quality:Quality.Common)!,Vector2.Zero);
        Check(world.Nearest(Vector2.Zero)<0 && world.Drops.Length==1,"hidden retained");
        world.Reveal=true;
        Check(world.Nearest(Vector2.Zero)==0,"temporary reveal");
        Item Named(Inscription mark)
        {
            var original=ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id==mark.BaseId));
            return (ItemData.Capture(original) with { Mark=mark.Id }).Restore(new());
        }
        foreach (var mark in Inscription.All)
        {
            var named=Named(mark);
            Check(ItemData.Capture(named).Restore(new()).Mark==mark,"mark roundtrip");
            if (mark.Set is {} set)
            {
                var pieces=Inscription.All.Where(m=>m.Set==set).Select(Named).ToArray();
                var pair=new GearBonuses(pieces.Take(2));
                var duplicate=new GearBonuses([pieces[0],Named(pieces[0].Mark!)]);
                Check(pair[set.Pair.Stat]>=set.Pair.Value && new GearBonuses(pieces)[set.Trio.Stat]>=set.Trio.Value &&
                    duplicate[set.Trio.Stat]==0,"distinct set thresholds");
            }
        }
        var hands=new Loadout(5,false) { Level=20 };
        Item Fixed(string name)=>ItemGenerator.Fixed(ItemCatalog.Items.Single(i=>i.Id==name));
        Check(hands.Add(Fixed("crossbow")) && hands.Equip(0,GearSlot.Main) && hands.Add(Fixed("quiver")) &&
            hands.Equip(0,GearSlot.Off) && hands.Add(Fixed("greatsword")) && hands.Equip(0,GearSlot.Main) &&
            hands.Worn(GearSlot.Off)==null && !hands.Equip(1,GearSlot.Off),"compatible quiver and automatic stow");
        var curse=Named(Inscription.All.Single(i=>i.Id=="hollow"));
        var wearer=new Profile("Effects",calling:Calling.Find("warrior"));
        var gear=wearer.Pack;
        gear.Level=20;
        var bounds=new CryptBounds(16);
        var sim=new EnemySimulation(1,bounds);
        var body=new Combatant(0,new(300,240,0,1));
        var hudSkills=new SkillSystem(sim,new CombatSystem(sim,bounds,body),body);
        hudSkills.Configure(gear);
        var effects=new System.Collections.Generic.List<SkillSystem.EffectIcon>();
        Check(gear.Add(Named(curse.Mark!)) && gear.Equip(0,GearSlot.Helmet),"equip curse for effects");
        hudSkills.ActiveEffects(effects);
        Check(effects.Exists(e=>e.Permanent && e.Harmful) && effects.Exists(e=>e.Permanent && !e.Harmful),"persistent effect lanes");
        gear.Unequip(GearSlot.Helmet);
        effects.Clear();
        hudSkills.ActiveEffects(effects);
        Check(!effects.Exists(e=>e.Harmful),"removed curse disappears");
        Check(hands.Add(curse) && hands.Equip(2,GearSlot.Helmet) && hands.Bonuses()[GearStat.Speed]==-15 &&
            hands.Unequip(GearSlot.Helmet) && hands.Bonuses()[GearStat.Speed]==0,"curse removal");
        GD.Print("PASS v7 archive, quiver compatibility and curse removal");
        GD.Print("PASS smithing, locks, inscriptions, saved supports, extraction and auto-recycling");
    }

    private static void Classes()
    {
        var store = new ProfileStore(Path.Combine(Path.GetTempPath(), $"classes-{Guid.NewGuid()}"));
        var account = new Profile("Legacy");
        var solo = new Profile("Solo",calling:Calling.All[0]);
        var shared = ItemGenerator.Fixed(ItemCatalog.Items.First());
        Check(solo.Stash.Add(shared) && solo.Delete(solo.Hero.Id) && !solo.HasCharacters &&
            !solo.Characters.Any() && store.Save(solo,true),"save empty roster");
        var empty = store.Read()!;
        Check(!empty.HasCharacters && empty.Stash.At(0)?.Id==shared.Id &&
            empty.Create("New",Calling.All[1]) && empty.Hero.ClassId=="mage" &&
            store.Save(empty) && store.Read()!.Stash.At(0)?.Id==shared.Id,"repopulate roster");
        store = new ProfileStore(Path.Combine(Path.GetTempPath(), $"classes-{Guid.NewGuid()}"));
        var previous = new Profile("Old rogue",calling:Calling.Find("rogue"));
        var rogue = previous.Hero;
        rogue.Unlocked.Clear();
        rogue.Unlocked.UnionWith(["whirlwind","lightning"]);
        rogue.Skills[0]="whirlwind";
        rogue.Skills[4]="lightning";
        var updated = Profile.Restore(previous.Capture() with { Version=5 }).Hero;
        Check(updated.Skills[0]=="flurry" && updated.Skills[4]=="venom" && updated.Unlocked.Contains("whirlwind"),"starter migration");
        updated.Assign(0,"whirlwind");
        updated.Assign(4,"lightning");
        updated.Assign(1,"flurry");
        var custom = Profile.Restore(previous.Capture() with { Version=5 }).Hero;
        Check(custom.Skills[0]=="whirlwind" && custom.Skills[1]=="flurry" && custom.Skills[4]=="lightning","keep custom slots");
        custom.EquipClassPair();
        Check(custom.Skills[0]=="flurry" && custom.Skills[1]=="whirlwind" && custom.Skills[4]=="venom","restore class pair");
        var legacy = account.Capture();
        legacy.Characters[0].ClassId = null;
        account = Profile.Restore(legacy with { Version = 2, Others = null });
        Check(account.Hero.Legacy && account.Hero.ClassId == "mage", "legacy migration");
        var first = account.Hero.Id;
        foreach (var c in Calling.All)
        {
            Check(account.Create(c.Name,c), "create "+c.Id);
            Check(account.Pack.Room==account.Pack.Capacity,"empty new roster bag");
            account.Pack.Collect(80,0);
            var h = account.Hero;
            Check(account.Pack.Free==0 && account.Pack.Items().Count(i=>i.Definition.Weapon!=null)==1 &&
                h.Skills[0] == c.ManualSkill && h.Skills[4] == c.AutoSkill &&
                account.Pack.Worn(GearSlot.Main)?.Definition.Id == c.WeaponId &&
                account.Pack.Worn(GearSlot.Off)?.Definition.Id == c.Offhand, "starting kit "+c.Id);
            Check(h.Favor(0) && h.CreateSlots()[0]!.Modifiers.CooldownReduction == .1f && h.Favor(0),"skill focus");
            Check(!h.ChoosePath(c.Paths.First().Id) && !h.Train(c.Id+".training"),"level gate");
            while (h.Level < 20) account.Grant(Hero.Rules.Required(h.Level));
            Check(h.Train(c.Id+".training") && h.ChoosePath(c.Paths.First().Id) &&
                !h.ChoosePath(c.Paths.Last().Id,true),"secondary gate");
            Check(h.RefundTalents(account.Pack,[],clearPaths:true) && account.Pack.Gold==70,"paid early reset");
            while (h.Level < 40) account.Grant(Hero.Rules.Required(h.Level));
            foreach (var p in c.Paths)
            {
                var other = c.Paths.First(x => x != p);
                Check(!h.ChoosePath(PathRule.All.First(x => x.ClassId != c.Id).Id) &&
                    h.ChoosePath(p.Id) && !h.ChoosePath(p.Id,true) && h.ChoosePath(other.Id,true), "path exclusivity");
                Check(store.Save(account) && store.Read()?.Hero is { } restored && restored.Path == p &&
                    restored.Secondary == other && restored.Points == h.Points, "saved "+p.Id);
                Exercise(account.Pack,p);
                Check(h.RefundTalents(account.Pack,[],clearPaths:true),"path refund");
            }
        }
        Check(account.Characters.Count() == 7 && account.Select(first) && account.Hero.Level == 1 &&
            account.Hero.Path == null && account.Pack.Gold == 0,"roster independence");
        Check(account.Delete(first) && !account.Select(first) && store.Save(account) &&
            store.Read()!.Characters.Count() == 6, "delete and restore");
        account.Begin(Guid.NewGuid());
        Check(!account.Select(account.Hero.Id) && !account.Delete(account.Hero.Id) &&
            !account.Create("Blocked",Calling.All[0]),"run isolation");
        GD.Print("PASS six classes, 18 paths, progression, resource spending, roster and migration");
    }

    private static void BranchChecks()
    {
        foreach (var tree in TalentGraph.Nodes.Values.Where(n=>n.Kind is TreeKind.Shared or TreeKind.Class).GroupBy(n=>n.Tree))
        {
            int budget=tree.Key=="shared" ? Hero.Rules.Cap-1 : Hero.Rules.Cap/3+Bestiary.Guardians.Count;
            int capacity=tree.GroupBy(n=>n.Exclusion ?? n.Id).Sum(group=>group.Max(n=>n.MaxRank*n.Cost));
            Check(capacity>=2*budget,"meaningful endgame choices "+tree.Key);
            Check(tree.All(a=>tree.All(b=>a==b || a.Position.DistanceTo(b.Position)>=75)),"node spacing "+tree.Key);
            GD.Print($"{tree.Key}: {tree.Count()} nodes, {capacity} compatible points, {budget} available");
        }
        int count=0;
        foreach (var branch in TalentGraph.Nodes.Values.GroupBy(n=>(n.Tree,n.Branch)))
        {
            var first=branch.First();
            var c = first.Kind switch
            {
                TreeKind.Class=>Calling.Find(first.Tree),
                TreeKind.Path=>Calling.Find(PathRule.All.Single(p=>p.Id==first.Tree).ClassId),
                _=>Calling.All[0]
            };
            var profile=new Profile("Route",calling:c);
            profile.Pack.Collect(80,0);
            var h=profile.Hero;
            profile.Grant(int.MaxValue);
            if (first.Kind==TreeKind.Skill)
            {
                h.GrantSkillXp(first.Tree,int.MaxValue);
                Check(h.SkillLevel(first.Tree)==11 && h.Available(first)==8,"compatible mastery cap "+first.Tree);
                h.ExtraMastery[first.Tree]=50;
                Check(h.Available(first)==8,"bonus mastery capped");
            }
            if (first.Kind==TreeKind.Path)
            {
                Check(h.ChoosePath(first.Tree),"choose "+first.Tree);
                count++;
            }
            foreach (var node in branch.OrderBy(n=>n.Position.Y))
            {
                if (node.Exclusion!=null && branch.FirstOrDefault(t=>t.Exclusion==node.Exclusion && h.Rank(t.Id)>0) is {} rival)
                {
                    Check(!h.Train(node.Id) && h.Lock(node)!.StartsWith("Conflicts"),"exclusive "+node.Id);
                    Check(h.RefundTalents(profile.Pack,[rival.Id]),"switch "+node.Id);
                }
                Check(h.Train(node.Id),node.Id+" / "+h.Lock(node));
                Check(h.Rank(node.Id)==1 && !h.Train("missing"),"rank and unknown node");
            }
            Check(h.ValidPaths(),"valid "+first.Tree);
            Check(h.RefundTalents(profile.Pack,branch.Where(n=>h.Rank(n.Id)>0).Select(n=>n.Id).ToArray()) && h.Ranks.Count==0,"reset "+first.Tree);
        }
        Check(count==54,"all specialization branches");
        var bridge=new Profile("Crossing",calling:Calling.Find("warrior"));
        bridge.Grant(int.MaxValue);
        bridge.Pack.Collect(80,0);
        foreach (var id in new[]{"warrior.Might.1","warrior.Might.2","warrior.Might.3",
            "warrior.Might.right.1","warrior.Might.right.2","warrior.Might.right.3","warrior.Might.right.4",
            "warrior.Fortitude.left.5","warrior.Fortitude.left.6"})
            Check(bridge.Hero.Train(id),"cross into Fortitude via "+id);
        bridge=Profile.Restore(System.Text.Json.JsonSerializer.Deserialize<ProfileData>(
            System.Text.Json.JsonSerializer.Serialize(bridge.Capture()))!);
        Check(bridge.Hero.Rank("warrior.Fortitude.left.6")==1 && bridge.Hero.ClassPoints==24 &&
            !bridge.Hero.RefundTalents(bridge.Pack,["warrior.Might.right.4"]) &&
            bridge.Hero.RefundTalents(bridge.Pack,["warrior.Fortitude.left.5","warrior.Fortitude.left.6"]) &&
            bridge.Hero.ClassPoints==26,"saved crossing and dependent refunds");
        var legacy=new Profile("Old",calling:Calling.All[0]);
        var hero=legacy.Hero;
        legacy.Grant(500);
        hero.Learned.Add("edge");
        hero.PassivePoints--;
        hero.PathId="berserker";
        hero.Talents.UnionWith(["warrior.training","berserker.root"]);
        var restored=Profile.Restore(legacy.Capture() with { Version=3 }).Hero;
        Check(restored.Path==null && restored.PreviousPaths.Contains("berserker.root") &&
            restored.Rank("edge")==1 && restored.Rank("warrior.training")==1 && restored.Points==2,"v3 credits");
        var build=new Profile("Limits",calling:Calling.All[0]);
        build.Pack.Collect(80,0);
        build.Grant(int.MaxValue);
        var w=build.Hero;
        Check(w.ChoosePath("berserker") && w.ChoosePath("juggernaut",true),"dual selection");
        Check(w.Train("juggernaut.Iron_Fortress.1") && w.Train("juggernaut.Iron_Fortress.2") &&
            !w.Train("juggernaut.Iron_Fortress.3") && w.Train("juggernaut.Retaliation.1") &&
            w.Train("juggernaut.Retaliation.2") && !w.Train("juggernaut.Endurance.1"),"secondary cap");
        var cross=TalentGraph.Nodes["warrior.Might.3"].Routes[1];
        Check(w.Train("warrior.training") && w.Train(cross) && w.Train("warrior.Might.3"),"cross-branch route");
        Check(!w.RefundTalents(build.Pack,[cross]),"required connection");
        Check(w.Train("warrior.Might.2") && w.RefundTalents(build.Pack,[cross]),"alternative path");
        var link=Synergy.Resonances(w.Class)[0];
        Check(w.Train("berserker.Rampage.1") && w.Train("berserker.Rampage.2") && w.Train("berserker.Rampage.3") &&
            link.Condition!.Matches(build.Pack,link.Skills),"path synergy");
        Check(w.RefundTalents(build.Pack,["berserker.Rampage.3"]) &&
            !link.Condition!.Matches(build.Pack,link.Skills),"refunded synergy");
        GD.Print("PASS all branch routes, limited secondary, v3 credits and talent synergies");
    }

    private static void Resources()
    {
        foreach (var c in Calling.All)
        {
            var account = new Profile("Pools",calling:c);
            var pack = account.Pack;
            Check(pack.Room==pack.Capacity && pack.Worn(GearSlot.Main)!=null,"empty starting bag "+c.Id);
            Check(c.Resource.Maximum(pack.Bonuses()[GearStat.Mana])==50 &&
                c.Resource.Start==(c.Id=="warrior" ? 0 : 50),"starting pool "+c.Id);
            var starter=account.Hero.CreateSlots();
            var costs=new ResourcePlan(pack);
            var automatic=costs.Resolve(starter[4]!.Definition);
            Check(costs.Resolve(starter[0]!.Definition).Amount+automatic.Amount+automatic.Reserve<=50,
                "starter pair fits a full pool "+c.Id);
            pack.Collect(80,0);
            var h = account.Hero;
            account.Grant(int.MaxValue);
            var bounds = new CryptBounds(10);
            var sim = new EnemySimulation(10,bounds);
            var body = new Combatant(0,new(300,240,4,1,0,2,25));
            var combat = new CombatSystem(sim,bounds,body);
            var slots = h.CreateSlots();
            var skills = new SkillSystem(sim,combat,body,slots) { Automatic=false };
            skills.Configure(pack);
            pack.Changed += g => { body.SetGear(g); skills.RefreshPools(); };
            var origin = Vector2.Zero;
            bool Cast(int slot) => skills.TryCast(slot,origin,Vector2.Right);
            void Tick(float dt) => skills.Step(origin,Vector2.Right,0,dt);
            Check((skills.Stacks!=null)==(c.Id=="rogue"),"rogue-only combo meter "+c.Id);
            string native = c.Id switch { "warrior"=>"Rage", "rogue" or "ranger"=>"Energy", _=>"Mana" };
            Check(skills.Rule.Name==native && skills.ExtraPools.Count==0,"native "+c.Id);
            int percent=c.Id switch { "warrior"=>0,"rogue"=>36,"ranger"=>24,_=>2 };
            Check(Mathf.IsEqualApprox(skills.RegenPerSecond,skills.Resource.Maximum*percent/100f) &&
                skills.Rule.Recovery(200)==2*percent,"percentage recovery "+c.Id);
            Check(Profile.Restore(account.Capture() with { Version=4 }).Hero.Resource.Name==native,"v4 mapping");
            Check(sim.TrySpawn(new("test",0,50000),new(70,0),origin),"charge target");
            for (int i=0;i<3;i++)
            {
                if (c.Id is "mage" or "necromancer") Check(Cast(0),"boss cast");
                else combat.Strike(sim.Active[0],skills.Attack(origin,new(0,DamageType.Physical,1,0,1)),Vector2.Right);
                Tick(1);
            }
            if (c.Id!="rogue")
                Check(skills.Stacks==null && skills.Resolve(slots[0]!,skills.PaymentFor(slots[0]!.Definition)).Spent==0,
                    "no class charges "+c.Id);
            if (c.Id=="rogue")
            {
                var combo = skills.Stacks!;
                Check(combo.Count==3 && Cast(0) && combo.Count==3,"manual preserves unreserved points");
                slots.Equip(2,SkillCatalog.Execution);
                Check(Cast(2) && combo.Count==0,"Execution consumes points");
                combo.Gain(2);
                combo.Gain(2);
                Check(combo.Count==2,"generation limit");
                combo.Tick(20);
                Check(combo.Count==0,"decay");
            }
            if (c.Id is "mage" or "paladin")
            {
                if (c.Id=="mage") Check(h.ChoosePath("archmage"),"archmage");
                else for (int i=1;i<=5;i++) Check(h.Train("paladin.Devotion."+i),"Prayer route");
                skills.Configure(pack);
                Check(skills.Stacks==null && ChargeRule.For(Profile.Restore(account.Capture()).Hero)==null,
                    "specializations cannot restore charges");
            }
            skills.Clear();
            Check((skills.Stacks?.Count ?? 0)==0 && body.Barrier==0,"reset");
            if (native=="Mana")
            {
                skills.Resource.SetCurrent(27);
                slots.Equip(4,SkillCatalog.Lightning);
                Check(!Cast(4) && slots[4]!.Remaining==0 && skills.Resource.Current==27,"reserve");
                skills.Resource.SetCurrent(28);
                Check(Cast(4) && skills.Resource.Current==16,"paid auto");
                continue;
            }
            if (c.Id!="warrior") continue;
            slots.Equip(2,SkillCatalog.Execution);
            int initial = skills.Resource.Current;
            Check(!Cast(2) && slots[2]!.Remaining==0 && skills.Resource.Current==initial,"missing secondary");
            slots.Equip(1,SkillCatalog.Fireball);
            skills.Resource.SetCurrent(50);
            Check(!Cast(1) && slots[1]!.Remaining==0 && skills.Resource.Current==50,"no implicit conversion");
            foreach (var spell in new[]{SkillCatalog.Nova,SkillCatalog.PlagueAura,SkillCatalog.Consecration,SkillCatalog.MarkOfJudgment})
            {
                Check(slots.Equip(4,spell) && skills.PaymentFor(spell).Fuel=="Mana" &&
                    !Cast(4) && slots[4]!.Remaining==0 && skills.Resource.Current==50,"no Rage fallback for "+spell.Name);
            }
            Check(h.Attach("fireball",Support.FuryInfusion) && !Cast(1) &&
                new ResourcePlan(pack).Resolve(SkillCatalog.Fireball,true).Fuel=="Mana" &&
                h.Attach("fireball",Support.None),"support alone cannot unlock Mana spells");
            void Wear(string id,GearSlot slot)
            {
                int index = pack.Free;
                Check(pack.Add(ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id==id))) && pack.Equip(index,slot),id);
            }
            var blizzard=SkillCatalog.All.Single(s=>s.Id=="blizzard");
            slots.Equip(3,blizzard);
            Check(skills.Pool("Mana")==null && !Cast(3) && skills.Resource.Current==50,"Rage alone cannot pay for Blizzard");
            Wear("amulet",GearSlot.Amulet);
            Tick(6);
            Check(skills.Pool("Mana")==null && !Cast(3) && !Cast(1),"Sun Stone cannot unlock Mana");
            Check(h.Train("spark") && h.Train("arcane-initiation"),"mana unlock");
            skills.RefreshPools();
            Tick(7.2f);
            Check(skills.Pool("Mana") is { Maximum:68, Current:24 },"Sun Stone improves unlocked Mana");
            var cursor=new Vector2(-160,80);
            skills.Step(origin,Vector2.Right,1<<3,0,cursor);
            Check(skills.Fields.Any(f=>f.Anchor==cursor) && skills.Pool("Mana")!.Current==0,
                "Blizzard spends 24 Mana at the cursor instead of the nearby enemy");
            Check(pack.Unequip(GearSlot.Amulet) && skills.Pool("Mana") is { Maximum:48, Current:0 },"remove bonus only");
            Tick(16.7f);
            Check(Cast(1) && skills.Pool("Mana")!.Current==0,"talent mana");
            slots.Equip(4,SkillCatalog.Nova);
            skills.Pool("Mana")!.SetCurrent(26);
            Check(Cast(4) && skills.Pool("Mana")!.Current==12,"Frost Nova uses unlocked Mana");
            slots.Tick(1);
            Wear("amulet",GearSlot.Amulet);
            Check(h.RefundTalents(pack,["arcane-initiation"]),"refund mana");
            skills.RefreshPools();
            Check(skills.Pool("Mana")==null && !Cast(1) && h.Unlocked.Contains("fireball"),"refund removes Mana despite necklace");
            Check(h.Train("edge") && h.Train("open-fury") && h.Train("fury-infusion"),"conversion talent");
            skills.RefreshPools();
            Check(!Cast(3) && skills.PaymentFor(blizzard).Fuel=="Mana","Fury Infusion excludes Blizzard");
            Check(skills.Cost(SkillCatalog.Fireball)==15,"infusion rounding");
            skills.Build = new RunUpgrades(1,body,slots,new ExperienceDrops()) { Gear=pack };
            Check(skills.Build.Apply(Upgrade.Pool.Single(u=>u.Id=="infuse")) && skills.Cost(SkillCatalog.Fireball)==14,"support");
            Wear("oath",GearSlot.Main);
            skills.Resource.SetCurrent(30);
            Check(skills.Cost(SkillCatalog.Fireball)==12 && Cast(1) && skills.Resource.Current==18,"oath wins once");
        }
        GD.Print("PASS native pools, charges, reserve, unlock, removal, conversion priority and v4 mapping");
    }

    private static void TalentPools()
    {
        var profile=new Profile("Pools",calling:Calling.Find("warrior"));
        var h=profile.Hero;
        profile.Grant(Hero.Rules.Required(1));
        Check(h.PassivePoints==1 && h.ClassPoints==0 && !h.Train("warrior.training"),"shared cannot fund class");
        profile.Grant(Hero.Rules.Required(2));
        Check(h.ClassPoints==1 && h.Train("warrior.training") && h.PassivePoints==2 &&
            h.Train("edge") && h.PassivePoints==1 && h.ClassPoints==0,"separate level budgets");
        Check(h.Allocate(GearStat.Strength) && h.AttributeRefundCost==2 &&
            !h.RefundAttributes(profile.Pack) && !h.RefundTalents(profile.Pack,["edge"]) &&
            h.Allocated[GearStat.Strength]==1 && h.Rank("edge")==1,"unfunded early refunds blocked");
        profile.Pack.Collect(6,0);
        Check(h.RefundAttributes(profile.Pack) && profile.Pack.Gold==4 && h.AttributePoints==2 &&
            !h.RefundAttributes(profile.Pack),"paid early attribute refund");
        Check(h.RefundTalents(profile.Pack,["warrior.training"]) && h.ClassPoints==1 && h.PassivePoints==1 &&
            h.RefundTalents(profile.Pack,["edge"]) && h.ClassPoints==1 && h.PassivePoints==2 && profile.Pack.Gold==0,"independent paid refunds");

        // Simulate a level-three v19 build with both general points in class nodes.
        h.PassivePoints=0;
        h.Ranks.Add("warrior.Might.1",1);
        h.Ranks.Add("warrior.Might.2",1);
        var migrated=Profile.Restore(profile.Capture() with {Version=19});
        Check(migrated.Hero.ClassPoints==0 && migrated.Hero.PassivePoints==2 &&
            migrated.Hero.Spent(TreeKind.Class)==2,"preserve existing class ranks");
        for (int i=0;i<2;i++)
        {
            var run=new SurvivalRun(42+i,new Combatant(0,new(300,240,4,1)),migrated.Hero.CreateSlots(),new("Hollow",1,1));
            var guardian=Bestiary.All.First(e=>e.Region==run.Definition.Region && e.Enemy.Rank==EnemyRank.Guardian);
            migrated.Begin(run.Id);
            run.Start();
            run.Kill(new Enemy { Id=1,Type=guardian.Enemy });
            Check(migrated.Commit(new(run.Id,ExitReason.Completed,[],[],[],0,0,0,0),1,false,run)>=0,"guardian settlement");
            migrated=Profile.Restore(migrated.Capture());
            Check(migrated.Hero.ClassPoints==1 && migrated.Hero.GuardianKills.Count==1 &&
                migrated.Hero.PassivePoints==2,"first kill only, no repeated migration");
        }
        GD.Print("PASS separate talent pools, refunds, legacy ranks and first guardian kills");
    }

    private static void TalentChecks()
    {
        var profile = new Profile("Atlas",calling:Calling.Find("warrior"));
        profile.Pack.Collect(80,6);
        var h = profile.Hero;
        profile.Grant(int.MaxValue);
        Check(h.Level==100 && h.PassivePoints==99 && h.ClassPoints==33 && h.Points==21,"permanent budgets");
        Check(h.ChoosePath("berserker") && h.ChoosePath("juggernaut",true),"paths");
        Check(!h.Train("warrior.Might.3") && h.Train("warrior.Might.1") &&
            h.Train("warrior.Might.2") && h.Train("warrior.Might.2") && !h.Train("warrior.Might.2"),"rank limit");
        Check(!h.RefundTalents(profile.Pack,["warrior.Might.1"]) && profile.Pack.Gold==80,"no orphan");
        Check(h.RefundTalents(profile.Pack,["warrior.Might.2"],true) && profile.Pack.Gold==78,"paid refund");
        foreach (string branch in new[]{"Blood_Rage","Rampage","Fury"})
            for (int i=1;i<=6;i++)
                Check(h.Train($"berserker.{branch}.{i}") == !(branch=="Rampage" && i==6),"keystone exclusion");
        Check(h.Points==2,"compatible keystones");
        h.SkillXp["fireball"]=Hero.XpFor(5);
        for (int i=1;i<=3;i++) Check(h.Train("fireball.Burning."+i),"mastery");
        Check(h.Train("spark") && h.Train("arcane-initiation") && h.Assign(1,"fireball"),"equip");
        var bounds=new CryptBounds(10);
        var sim=new EnemySimulation(10,bounds);
        var body=new Combatant(0,new(300,240,4,1,0,2,25));
        var combat=new CombatSystem(sim,bounds,body);
        var skills=new SkillSystem(sim,combat,body,h.CreateSlots());
        skills.Configure(profile.Pack);
        Check(skills.TryCast(1,Vector2.Zero,Vector2.Right) && combat.Shots[0].Spec.Ground,"inferno");
        combat.Step(default,Weapon.Sword,2,false);
        Check(skills.Fields.Any(f=>f.Anchor!=null),"persistent impact");
        var loaded=Profile.Restore(profile.Capture()).Hero;
        Check(loaded.Rank("fireball.Burning.3")==1 && loaded.Points==2,"saved talents");
        var old=new Profile("Gem",calling:Calling.Find("mage"));
        old.Hero.SkillXp["fireball"]=25;
        var migrated=Profile.Restore(old.Capture() with {Version=15});
        Check(migrated.Hero.SkillProgress("fireball")=="Lv 2   ·   250/2000 XP" &&
            Profile.Restore(migrated.Capture()).Hero.SkillXp["fireball"]==1250,"gem migration runs once");
        var previousCurve=new Profile("Previous curve",calling:Calling.Find("mage"));
        previousCurve.Hero.SkillXp["fireball"]=250;
        var upgraded=Profile.Restore(previousCurve.Capture() with {Version=16});
        Check(upgraded.Hero.SkillProgress("fireball")==migrated.Hero.SkillProgress("fireball") &&
            Hero.XpFor(2)==1000 && Hero.XpFor(Hero.SkillCap)==55000,"preserve v16 gem progress on slower curve");
        var veteran=new Profile("Veteran",calling:Calling.Find("mage"));
        veteran.Hero.SkillXp["fireball"]=1100;
        var fire=TalentGraph.SkillRoots["fireball"];
        foreach (var node in TalentGraph.Nodes.Values.Where(n=>n.Tree=="fireball" && n.Shape!=NodeKind.Keystone))
            veteran.Hero.Ranks[node.Id]=node.MaxRank;
        var saved=Profile.Restore(veteran.Capture() with {Version=15}).Hero;
        Check(saved.Spent(TreeKind.Skill,"fireball")==9 && saved.Available(fire)==0,"preserve previously allocated ranks");
        GD.Print($"PASS {TalentGraph.Nodes.Count} talent definitions, budgets, exclusion, refunds and Inferno");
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
        if (skills.Rule.Name=="Rage")
        {
            Check(skills.Resource.Current==0 && !skills.TryCast(0,origin,aim),"Rage starts empty");
            skills.Resource.SetCurrent(30);
        }
        int before = skills.Resource.Current;
        Check(skills.TryCast(0,origin,aim) && skills.Resource.Current == before-skills.PaymentFor(slots[0]!.Definition).Amount,"class cost");
        var hit = new Damage(0,DamageType.Physical,10,0,2);
        var weapon = skills.Attack(origin,hit);
        skills.Resource.SetCurrent(0);
        combat.Strike(target,weapon,aim);
        combat.Strike(target,weapon,aim);
        Check(skills.Resource.Current == h.Resource.OnWeapon,"one payout");
        if (p.Id is "trapper" or "trickster")
        {
            combat.Strike(target,skills.Attack(origin,hit),aim);
            Check(skills.Trap==null && skills.Resource.Current==0,"two weapon hits");
            combat.Strike(target,skills.Attack(origin,hit),aim);
        }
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
                skills.Resource.SetCurrent(40);
                slots.Equip(4,SkillCatalog.Lightning);
                Check(skills.TryCast(4,origin,aim) && target.Body.SpeedFactor < 1,"lightning chill"); break;
            case "archmage": Check(combat.Shots[0].Payload.Amount.Added > .6f,"high mana"); break;
            case "battlemage":
                slots.Tick(1);
                skills.Resource.SetCurrent(80);
                Check(skills.TryCast(0,origin,aim) && combat.Shots[1].Payload.Amount.Added > .8f,"empower"); break;
            case "assassin":
                target.Body.Restore();
                Check(skills.Against(target,weapon).CritChance == 1,"opener"); break;
            case "trickster": Check(skills.Resource.Current == 20 && slots[0]!.Remaining <= 3,"third hit"); break;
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
                Check(skills.Companions == 1 && skills.Stacks==null,"bound soul"); break;
            case "death-knight":
                body.Receive(new(1,DamageType.Fire,10,0,1),1);
                combat.Strike(target,skills.Attack(origin,hit),aim);
                Check(body.Health == body.Maximum-5,"drain"); break;
            case "templar":
                body.Receive(new(1,DamageType.Fire,100,0,1),1);
                skills.Resource.SetCurrent(26);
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
        account.Pack.Collect(80,6);
        Check(store.Save(account, true) && !store.Save(new("Other"), true), "never overwrite");
        string v4 = File.ReadAllText(store.Path).Replace($"\"Version\": {Profile.Version}","\"Version\": 4");
        File.WriteAllText(store.Path,v4);
        Check(store.Read() is {} migrated && store.Save(migrated) &&
            File.ReadAllText(store.Path+$".v4-{account.Id}.bak")==v4,"v4 archive");
        account.Grant(500);
        var hero = account.Hero;
        Check(hero.Level == 4 && hero.Experience == 80 && hero.AttributePoints == 3 &&
            hero.PassivePoints == 3 && !hero.Train("tempo"), "levels, carry and prerequisite");
        hero.AttributePoints+=3; // Fund all six attributes for the stat calculation below.
        foreach (var stat in Hero.Primary) Check(hero.Allocate(stat), "allocation");
        Check(hero.Train("edge") && hero.Train("tempo") && !hero.Train("tempo"), "passives");
        var pack = account.Pack;
        var totals = pack.Bonuses();
        Check(totals[GearStat.PhysicalDamage] == 19 && totals[GearStat.Health] == 10 &&
            totals[GearStat.AttackSpeed] == 10 && totals[GearStat.Mana] == 6 &&
            totals[GearStat.ManaRegen] == 2 && totals[GearStat.ElementalDamage] == 2, "derived modifiers");
        Check(hero.Assign(1,"whirlwind") && hero.Assign(5,"orbit") && !hero.Assign(3,"nova") &&
            !hero.Assign(6,"aura"), "activation and unlocks");
        var sold = new System.Collections.Generic.Stack<Item>();
        var customer = new Loadout(2,false);
        customer.Collect(80,0);
        Check(customer.Buy("ring"),"merchant stock");
        var exact = customer.At(0)!;
        int balance = customer.Gold;
        Check(customer.Sell(0,exact,sold) && customer.At(0)==null && !exact.Salvaged &&
            customer.BuyBack(sold) && customer.At(0)==exact && customer.Gold==balance && !customer.BuyBack(sold),"buyback once");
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
        vault.Begin(run, 0);
        Check(run.SecureCapacity==1,"minimum secure capacity");
        run.Boost(new(GearStat.Vitality, 6));
        Check(run.Bonuses()[GearStat.Health] == account.Pack.Bonuses()[GearStat.Health] + 30, "temporary attribute");
        var safe = ItemGenerator.Fixed(ItemCatalog.Items.First());
        Check(run.Add(safe) && run.Protect(2) && run.Add(ItemGenerator.Fixed(ItemCatalog.Items.Last())), "secure");
        run.Collect(80, 6);
        Check(store.Read()!.Pack.Gold == before, "interruption");
        var death = vault.Finish(id, run, ExitReason.Death)!;
        Check(account.Commit(death, 50, false) == 0 && account.Commit(death, 50, false) < 0 &&
            account.Pack.Secure.Single().Id == safe.Id && account.Pack.At(2)==null && account.Pack.Gold == before, "death eligibility");
        var second = Guid.NewGuid();
        var clone = account.Begin(second);
        vault = new();
        vault.Begin(clone, 1);
        Check(clone.Secure.Single().Id==safe.Id,"secure survives next entry");
        clone.Collect(32, 4);
        Check(account.Commit(vault.Finish(second, clone, ExitReason.Extracted)!, 8, false) == 0 &&
            store.Save(account), "success");
        account = store.Read()!;
        Check(account.Pack.Secure.Single().Id==safe.Id && account.Pack.Release(0),"secure survives reload and releases");
        Check(account.Pack.Gold == before + 32 && account.Commit(death, 1, false) == -1, "restart protection");
        var data = account.Capture();
        var old=Profile.Restore(data with { Version=8,World=null });
        Check(old.World.Open(Province.Crypt,1) && !new WorldRecord().Open(Province.Woods,1),"v8 defaults");
        old.World.Victories.Add("crypt/Survival");
        old.World.Bosses["woods"]=1;
        old.World.Depth=2;
        var updatedWorld=Profile.Restore(System.Text.Json.JsonSerializer.Deserialize<ProfileData>(
            System.Text.Json.JsonSerializer.Serialize(old.Capture()))!).World;
        Check(updatedWorld.Depth==2 && updatedWorld.Open(Province.Woods,1) && updatedWorld.Open(Province.Depths,1),"world JSON");
        Check(Profile.Restore(data with { Version = 1, Committed = null }).Id == account.Id, "migration");
        string save = File.ReadAllText(store.Path);
        string missing = save.Replace("\"Definition\": \"ring\"", "\"Definition\": \"absent\"");
        File.WriteAllText(store.Path, missing);
        Check(store.Read() == null && !store.Save(account) && File.ReadAllText(store.Path) == missing, "unknown definition");
        File.WriteAllText(store.Path, "{");
        Check(store.Read() == null && store.Read(true) is { } recovered && store.Save(recovered, recover: true) &&
            store.Read()!.Id == account.Id, "backup recovery");
        Check(account.Hero.RefundAttributes(account.Pack),"refund attributes");
        Check(account.Hero.RefundTalents(account.Pack,["edge","tempo"]),"refund passives");
        Check(account.Hero.Ranks.Count == 0 && account.Hero.Allocated.Count == 0, "refund");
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
        last.Award(ItemGenerator.Fixed(ItemCatalog.Items.Last()));
        Check(account.Commit(vault.Finish(final, last, ExitReason.Completed)!, 8, true) == 0 &&
            account.Overflow.Count == 1 && !account.Claim(), "overflow");
        account = Profile.Restore(account.Capture());
        Check(account.Pack.Salvage(3, account.Pack.At(3)!) && account.Claim() && !account.Claim(), "claim once");
    }
    private static void EndgameChecks()
    {
        var migrated=new Profile("Seals",calling:Calling.Find("warrior"));
        var data81=migrated.Capture();
        var legacy81=System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(data81))!;
        legacy81["Version"]=13;
        legacy81["Characters"]![0]!["Journey"]!.AsObject().Remove("Seals");
        var old81=Profile.Restore(System.Text.Json.JsonSerializer.Deserialize<ProfileData>(legacy81.ToJsonString())!);
        Check(old81.Hero.Journey.Seals.Count==0,"v13 migration");
        old81.Hero.Journey.Seals[Province.Crypt.Sovereign]=3;
        Check(Profile.Restore(old81.Capture()).Hero.Journey.Seals[Province.Crypt.Sovereign]==3,"saved seals");
        for(int level=1;level<Hero.Rules.Cap;level++)
            Check(Hero.Rules.Required(level+1)>Hero.Rules.Required(level) &&
                Hero.Rules.Earned(level,ExitReason.Death,100,true,true)==5,"xp curve");
        var rules = Hero.Rules;
        Check(rules.Earned(1,ExitReason.Completed,0,true,true)==0 &&
            rules.Earned(1,ExitReason.Completed,200,false,false)==50 &&
            rules.Earned(1,ExitReason.Completed,800,false,false)==110 &&
            rules.Earned(1,ExitReason.Completed,100000,false,false)==150 &&
            rules.Earned(1,ExitReason.Extracted,200,true,true)==96 &&
            rules.Earned(1,ExitReason.Death,100000,true,true)==25 &&
            rules.Earned(1,ExitReason.Abandoned,100000,true,true)==0,"run XP conversion and caps");
        int Bank(int depth,long xp=100000) => rules.Earned(1,ExitReason.Extracted,xp,false,false,depth);
        Check(Bank(2)==150 && Bank(4)==200 && Bank(10)==350 && Bank(24)==700 &&
            Bank(2,750)==105 && Bank(4,750)==150 && Bank(10,0)==0 &&
            rules.Earned(1,ExitReason.Death,100000,false,false,10)==25 &&
            rules.Earned(1,ExitReason.Abandoned,100000,false,false,10)==0,"Delve depth XP limits");
        GD.Print("PASS 81 legacy journey, saved seals and XP curve");
        var seeds=new Random(676);
        var seen=new System.Collections.Generic.HashSet<string>();
        foreach(var region in Province.All)
        foreach(var card in RouteCard.All)
        for(int tier=1;tier<=20;tier++)
        for(int n=0;n<8;n++)
        {
            int seed=seeds.Next();
            var c=new Contract(region.Id,card.Type,tier,seed);
            var roll=c.Roll(seed);
            Check(roll.Compatible() && roll.Risk>0 && roll.Bonus<=90 && roll.Mods.SequenceEqual(c.Roll(seed).Mods),"roll");
            seen.UnionWith(roll.Mods);
        }
        Check(seen.Count==DungeonMod.Pool.Length,"modifier coverage "+string.Join(",",DungeonMod.Pool.Where(m=>!seen.Contains(m.Id)).Select(m=>m.Id)));
        var plan=new Contract("crypt",DungeonType.Hunt,1,32).Roll(32);
        foreach(var focus in LootFocus.All)
        {
            var generator=new ItemGenerator(47);
            bool found=false;
            var target=plan with { Target=focus.Id };
            for(int i=0;i<70 && !found;i++)
            {
                var item=generator.Generate(20,challenge:target,major:true)!;
                ItemData.Capture(item).Restore(new());
                found=focus.Rune is {} rune ? item.Runes.Contains(rune) :
                    focus.Category!=0 ? item.Definition.Category==focus.Category : item.Mark?.Id==focus.Id;
            }
            Check(found,"attunement "+focus.Id);
        }
        Check(!(plan with { Mods=["force","frail"] }).Compatible() &&
            !(plan with { Mods=["rush","rush"] }).Compatible(),"modifier exclusions");
        var profile=new Profile("Trial",calling:Calling.All[0]);
        var previous=new ProfileStore(Path.Combine(Path.GetTempPath(),"splat-v9-"+Guid.NewGuid()));
        Check(previous.Save(profile,true),"stage v9");
        var json=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(previous.Path))!;
        json["Version"]=9;
        foreach(string key in new[]{"Journey","Builds","Mastery"}) json["Characters"]![0]!.AsObject().Remove(key);
        json["World"]!.AsObject().Remove("Renown");
        string original=json.ToJsonString();
        File.WriteAllText(previous.Path,original);
        var old=previous.Read()!;
        Check(previous.Save(old) && File.ReadAllText(previous.Path+$".v9-{profile.Id}.bak")==original &&
            old.Pack.Worn(GearSlot.Main)!.Id==profile.Pack.Worn(GearSlot.Main)!.Id,"archive and preserve v9");
        Check(old.Hero.Journey.Open(DungeonType.Hunt)==1 && !plan.Allowed(old.Hero,old.World,Province.Crypt,DungeonType.Hunt),"fresh gate");
        profile.Grant(int.MaxValue);
        var h=profile.Hero;
        profile.World.Victories.Add("crypt/Exploration");
        profile.World.Bosses["crypt"]=1;
        Check(plan.Allowed(h,profile.World,Province.Crypt,DungeonType.Hunt) && !(plan with { Tier=2 }).Allowed(h,profile.World,Province.Crypt,DungeonType.Hunt),"tier gate");
        h.Journey.Plan=plan;
        var bag=profile.Pack;
        bag.Collect(100,10);
        int gold=bag.Gold;
        Check(!bag.Fund(12,2,()=>false) && gold==bag.Gold,"failed craft rollback");
        var ring=ItemGenerator.Fixed(ItemCatalog.Items.Single(d=>d.Id=="ring"));
        int index=bag.Free;
        Check(bag.Add(ring) && bag.Equip(index,GearSlot.Ring1),"wear");
        h.Mastery.Experience=1000;
        var build=SavedBuild.Capture("Archive",profile);
        h.Builds.Add(build);
        Check(bag.Unequip(GearSlot.Ring1) && bag.Transfer(index,profile.Stash,0),"stash reference");
        for(int n=0;n<3;n++) Check(h.Mastery.Allocate(Mastery.Nodes[0]),"bounded rank");
        Check(!h.Mastery.Allocate(Mastery.Nodes[0]),"rank cap");
        var next=build.Preview(profile,out int fee);
        Check(fee==6 && next.Pack.Gold==gold-6 && bag.Gold==gold && profile.Stash.At(0)==ring &&
            next.Stash.At(0)==null && next.Pack.Worn(GearSlot.Ring1)?.Id==ring.Id,"transaction preview");
        var store=new ProfileStore(Path.Combine(Path.GetTempPath(),"splat-e-"+Guid.NewGuid()));
        Check(store.Save(next,true),"endgame save");
        var loaded=store.Read()!;
        Check(loaded.Hero.Journey.Plan!.Mods.SequenceEqual(plan.Mods) && loaded.Hero.Builds.Single().Name=="Archive","build roundtrip");
        build.Equipment[GearSlot.Ring1]=Guid.NewGuid();
        try { build.Preview(profile,out _); Check(false,"missing gear"); }
        catch(InvalidDataException) { Check(profile.Stash.At(0)==ring && bag.Gold==gold,"safe failure"); }
        foreach(var path in PathRule.All)
        {
            var account=new Profile("Loadout",calling:Calling.Find(path.ClassId));
            account.Grant(int.MaxValue);
            Check(account.Hero.ChoosePath(path.Id),"path "+path.Id);
            var snapshot=SavedBuild.Capture("Path",account);
            account.Hero.Builds.Add(snapshot);
            Check(snapshot.Preview(account,out _).Hero.PathId==path.Id,"build "+path.Id);
        }
        var common=new EnemyDefinition("Trial",90,30);
        var endless=new Contract("crypt",DungeonType.Survival,20,7) { Endless=true,Mods=["rush","ward"] };
        var def=DungeonDefinition.Create(common,DungeonType.Survival) with { Contract=endless };
        var run=new SurvivalRun(7,new Combatant(0,new(300,240,4,1)),new SkillLoadout(),common,def);
        run.Start();
        for(int round=0;round<3;round++)
        {
            var sim=new EnemySimulation(200,new CryptBounds(10));
            var d=run.Director;
            Check(d.Duration==(round==0 ? 600 : 120),"abyss clock");
            d.Step(d.Duration,sim,new EnemySpawner(sim),default);
            Check(d.GuardianId>0,"abyss ruler");
            d.Killed(d.GuardianId);
            run.AfterCombat(default,.01f);
            Check(run.CanBank,"abyss checkpoint");
            if (round<2) run.Descend();
        }
        Check(run.CurrentPlan!.Mods.Length==3 && run.CurrentPlan.Compatible(),"abyss escalation");
        var capped=new Profile("Endgame",calling:Calling.All[0]);
        capped.Grant(int.MaxValue);
        capped.Hero.Journey.Completed[DungeonType.Survival]=19;
        var vault=new SessionVault();
        var copy=capped.Begin(run.Id);
        vault.Begin(copy,1);
        var result=vault.Finish(run.Id,copy,ExitReason.Extracted)!;
        Check(capped.Commit(result,0,true,run)==0 && capped.Hero.Journey.Seconds==840,"abyss record");
        int earned=capped.Hero.Mastery.Experience;
        Check(earned>0 && capped.Commit(result,0,true,run)<0 && capped.Hero.Mastery.Experience==earned &&
            capped.World.Renown==earned,"single settlement");
        GD.Print($"PASS {Province.All.Count*RouteCard.All.Length*20*8} rolls, {seen.Count} modifiers, gate, paid rollback, mastery, builds and 18 paths");
    }

}
