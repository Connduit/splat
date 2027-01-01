using System.Collections.Generic;
using Godot;
using System;
using System.Diagnostics;
using System.Linq;

public partial class ItemTest : Node
{
    private static void Check(bool ok, string test)
    {
        if (!ok) throw new InvalidOperationException(test);
    }

    public override void _Ready()
    {
        try
        {
            AutoPickup();
            Generation();
            SocketLimits();
            Expansion();
            Ownership();
            DragAndBulk();
            var full = new Loadout(2);
            var vault = new SessionVault();
            vault.Begin(full, 1);
            new WorldLoot(5).Reward(EnemyRank.Guardian, default, 1, BossPlan.King.Reward, full);
            var id = Guid.NewGuid();
            Check(vault.Finish(id, full, ExitReason.Completed) is { Extracted.Count: 1, Gold: 20, Iron: 20 }
                && vault.Finish(id, full, ExitReason.Completed) == null, "full-pack prize exactly once");
            var player = GetNode<Player>("Crypt/Player");
            var arena = GetNode<EnemyArena>("Crypt/Enemies");
            arena.PrepareRun(42);
            arena.Run!.Start();
            arena.Skills.Slots.Equip(1, SkillCatalog.Whirlwind);
            Bonuses(player, arena);
            Encounter(player, arena);
            GD.Print("PASS items, ownership, equipment, skill and run modifiers, death loot");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void AutoPickup()
    {
        var defaults=WorldLoot.Options;
        try
        {
            var loot=new WorldLoot(5);
            var bag=new Loadout(2,false);
            var vault=new SessionVault();
            vault.Begin(bag,1);
            var sword=Fixed("sword");
            var helm=Fixed("helm");
            Check(loot.Place(sword,default) && loot.Place(helm,default),"ground items");
            WorldLoot.Options=new(Gear:true,Equip:true,Kinds:ItemCategory.Armor,Range:.5f);
            loot.Sweep(new(60,0),bag);
            Check(loot.Drops.Length==2,"pickup range");
            loot.Filter=new LootFilter { Minimum=Quality.Rare };
            loot.Reveal=true;
            loot.Sweep(default,bag);
            Check(loot.Drops.Length==2,"reveal does not override filter");
            loot.Filter=null;
            loot.Sweep(default,bag);
            Check(loot.Drops.Length==1 && bag.Worn(GearSlot.Helmet)==helm && bag.RiskCount==1,"empty only");
            Check(loot.Pickup(default,bag) && bag.Worn(GearSlot.Main)==sword,"manual equip");
            WorldLoot.Options=new(Gear:true,Equip:true);
            Check(loot.Place(Fixed("helm"),default) && loot.Place(Fixed("bow"),default),"duplicates");
            loot.Sweep(default,bag);
            Check(bag.Worn(GearSlot.Main)==sword && bag.Worn(GearSlot.Helmet)==helm && bag.Free<0,"no displacement");
            Check(loot.Place(Fixed("boots"),default),"boots");
            loot.Sweep(default,bag);
            Check(loot.Drops.Length==1 && bag.Worn(GearSlot.Boots)==null,"pack capacity");
            Check(vault.Finish(Guid.NewGuid(),bag,ExitReason.Death)!.Lost.Count==4,"auto-equipped gear at risk");
            var money=new WorldLoot(1);
            var purse=new Loadout(2,false);
            money.Reward(EnemyRank.Common,default,1,new(0,1,1));
            WorldLoot.Options=new(Iron:false);
            money.Sweep(default,purse);
            Check(money.Notice=="" && money.Nearest(default)>=0,"silent gold pickup leaves nearby iron");
            money.Sweep(default,purse);
            Check(purse.Gold==1 && purse.Iron==0 && money.Pickup(default,purse) && purse.Iron==1 &&
                purse.Gold==1 && money.Drops.Length==0,"split currency without duplication");
            Check(money.Notice=="","silent manual iron pickup");
            GD.Print("PASS auto-loot filters, range, capacity, equip, ownership and split currency");
        }
        finally { WorldLoot.Options=defaults; }
    }

    private static Item Fixed(string id) => ItemGenerator.Fixed(ItemCatalog.Items.Single(d => d.Id == id));

    private static void Expansion()
    {
        var generator=new ItemGenerator(72);
        var marks=Inscription.All;
        Check(marks.Select(m=>m.Id).Distinct().Count()==marks.Count,"stable inscription keys");
        var old=Loadout.Restore(new(new ItemData?[4],new(),0,[0,1,2,3,4,5]),null,new());
        Check(old.MaterialCount(5)==5 && old.MaterialCount(6)==0,"legacy materials");
        foreach(var zone in Province.All)
        foreach(var boss in new[]{zone.Sovereign,zone.Rival,Pinnacle.For(zone.Id).Name})
        {
            var item=Enumerable.Range(0,160).Select(_=>generator.Generate(16,major:true,boss:boss)!)
                .First(i=>i.Mark?.Boss==boss);
            var copy=ItemData.Capture(item).Restore(new());
            int tier=Loadout.CatalystTier;
            var stock=new Loadout(4,false);
            Check(stock.Add(item) && stock.Salvage(0,item),"regional salvage "+boss);
            var reagents=Loadout.Restore(stock.Capture(),null,new());
            Check(reagents.MaterialCount(tier)==1 && reagents.Cost(copy)==(tier,1),"reagent "+boss);
        }
        foreach (var root in ItemCatalog.Items)
        {
            var item=ItemGenerator.Fixed(root);
            Check(ItemData.Capture(item).Restore(new()).Definition==root,"base round trip "+root.Id);
        }
        foreach (var mark in marks.Where(m=>m.Skill!=null))
        {
            var skill=SkillCatalog.All.Single(s=>s.Id==mark.Skill);
            var rule=SupportRule.All.Single(r=>r.Id==mark.Gift);
            Check(rule.Fits(skill),"gift eligibility "+mark.Id);
            var effect=skill.Effect;
            SkillModifiers modifiers=default;
            SupportRule.Apply(skill,mark.Gift,ref effect,ref modifiers);
            Check(effect!=skill.Effect || modifiers!=default,"gift changes cast "+mark.Id);
        }
        foreach (string boss in new[]{"Hollow King","Rootbound Warden","Ashforged Colossus","Eternal Hollow","Ashen Sovereign"})
        {
            var drops=Enumerable.Range(0,120).Select(_=>generator.Generate(16,major:true,boss:boss)!)
                .Where(i=>i.Mark?.Boss!=null).ToArray();
            Check(drops.All(i=>i.Mark!.Boss==boss && i.Quality>=Quality.Rare) &&
                drops.Select(i=>i.Mark!.Id).Distinct().Count()==2,"boss table "+boss);
        }
        foreach (var word in Smithing.Words)
        {
            var root=ItemCatalog.Items.First(d=>d.Category==word.Category);
            var blank=new Item(root,9,Quality.Rare,root.Base,[]){ Sockets=2 };
            Check(Smithing.Prepare(blank,Method.Bind,0,Array.IndexOf(Smithing.Words,word),null,out var data)==null,"bind "+word.Id);
            var item=data.Restore(new());
            var extra=Smithing.Runes.First(r=>r.Stat!=word.First && r.Stat!=word.Second);
            var extended=(data with { Sockets=3, Runes=[word.First,word.Second,extra.Stat] }).Restore(new());
            Check(extended.Word==word && extended.Bonuses().Contains(extra),"third rune keeps word "+word.Id);
            Check(item.Word==word && item.Bonuses().Contains(word.Effect) &&
                (data with { Level=8 }).Restore(new()).Word==null &&
                (data with { Runes=[word.Second,word.First] }).Restore(new()).Word!=word &&
                (data with { Runes=[word.First] }).Restore(new()).Word==null,"ordered activation "+word.Id);
        }
        foreach (var calling in Calling.All)
        {
            var account=new Profile("Traveler",calling:calling);
            var pack=account.Pack;
            var mark=marks.Single(m=>m.Id=="sapwake");
            var pendant=(ItemData.Capture(Fixed("amulet")) with { Mark=mark.Id }).Restore(new());
            Check(pack.Add(pendant) && pack.Equip(0,GearSlot.Amulet),"wear "+calling.Id);
            var plan=new ResourcePlan(pack);
            Check(plan.Extras.Count==0 && plan.Resolve(SkillCatalog.RaiseSkeleton).Fuel=="Mana",
                "relic cannot unlock pools "+calling.Id);
            Check(pack.Unequip(GearSlot.Amulet),"remove pendant");
            var unique=(ItemData.Capture(Fixed("ring")) with { Mark="well" }).Restore(new());
            Check(pack.Add(unique) && pack.Equip(1,GearSlot.Ring1) && new ResourcePlan(pack).HasPool("Mana"),
                "Starwell explicitly grants Mana");
            Check(pack.Unequip(GearSlot.Ring1) && new ResourcePlan(pack).HasPool("Mana")==(calling.Resource.Name=="Mana"),
                "removing Starwell restores native access");
        }
        var p=new Profile("Curator",calling:Calling.All[0]);
        var id=Guid.NewGuid();
        var run=p.Begin(id);
        var drop=generator.Generate(14,quality:Quality.Mythic)!;
        var key="base/"+drop.Definition.Id;
        Check(run.Add(drop) && p.Commit(new(id,ExitReason.Death,[],[],[drop],0,0,0,0),0,false)>=0 &&
            (p.Discoveries.GetValueOrDefault(key)&32)==0,"no discovery for lost items");
        var blade=new Item(Fixed("sword").Definition,12,Quality.Rare,new(GearStat.WeaponDamage,4),[]){ Sockets=2 };
        var pack2=p.Pack;
        while (p.Hero.Level<10) p.Grant(Hero.Rules.Required(p.Hero.Level));
        pack2.Collect(500,500);
        var recipe=Smithing.Recipes.Single(r=>r.Action==Method.Bind);
        foreach (var (quality, materials, dust) in new[] {
            (Quality.Rare,2,1), (Quality.Epic,2,2), (Quality.Legendary,3,3), (Quality.Mythic,3,4) })
        {
            var recycled = new Loadout(6,false);
            var scrap = new ItemGenerator(73).Generate(1,quality:quality)!;
            var totals = new System.Collections.Generic.Dictionary<int,int>();
            int tier = (int)quality;
            Check(recycled.Add(scrap) && recycled.Bulk(Loadout.Batch.Recycle,pack2,true,yields:totals).Count==1 &&
                totals[tier+2]==materials && totals[1]==dust && recycled.Dust==0 &&
                recycled.Bulk(Loadout.Batch.Recycle,pack2).Count==1 && recycled.MaterialCount(tier)==materials &&
                recycled.Dust==dust && recycled.Iron==totals[2], "recycle preview and yield "+quality);
        }
        Check(pack2.Add(blade) && !pack2.Craft(0,blade,recipe,0,0),"iron cannot bind");
        for (int i=0;i<5;i++)
        {
            var scrap=generator.Generate(14,quality:Quality.Epic)!;
            Check(pack2.Add(scrap) && pack2.Salvage(1,scrap),"salvage reagent");
        }
        Check(pack2.Craft(0,blade,recipe,0,0) && pack2.At(0)!.Word==Smithing.Words[0],"paid bind");
        var saved=p.Capture();
        var baseRoll=ItemCatalog.Affixes.Single(a=>a.Stat==GearStat.Area);
        var testBlade=new Item(blade.Definition,14,Quality.Rare,blade.Base,
            [new GearRoll(baseRoll,3,8,16,8)]) { Sockets=2,Runes=[GearStat.PhysicalDamage,GearStat.ArmorPiercing] };
        foreach (var method in new[]{Method.Study,Method.Ward,Method.Infuse,Method.Polish,Method.Recut,Method.Reverse})
        {
            var choice=method==Method.Recut ? 2 : Math.Max(0,Array.FindIndex(Smithing.Imprints(method),
                a=>(a.Categories & ItemCategory.Weapon)!=0 && a.Level<=14));
            var issue=Smithing.Prepare(testBlade,method,0,choice,new Random(7),out var revised);
            Check(issue==null,"special craft "+method+" "+issue);
            var crafted=revised.Restore(new());
            Check(crafted.Id==testBlade.Id && (method switch {
                Method.Recut or Method.Reverse=>crafted.Word==null,
                Method.Polish=>crafted.Rolls[0].Value is >=8 and <=16,
                Method.Study=>new GearBonuses([crafted]).SkillBonus(crafted.Rolls[0].Definition.SkillId!)>0,
                _=>Smithing.ImprintPool(testBlade,method,0).Contains(crafted.Rolls[0].Definition) && crafted.Rolls[0].Tier==3
            }),"special outcome "+method);
        }
        var upgrade=Smithing.Recipes.Single(r=>r.Action==Method.Raise);
        var study=Smithing.Recipes.Single(r=>r.Action==Method.Study);
        var forgeStock=new int[Loadout.Materials.Length];
        forgeStock[3]=10;
        var blankStock=new PackData([ItemData.Capture(testBlade),null],new(),10,forgeStock);
        var smith=Loadout.Restore(blankStock,null,new());
        var input=smith.At(0)!;
        Check(!smith.Craft(0,input,study,0,0) && smith.Dust==10,"recipe locked by level");
        smith.Level=10;
        Check(!smith.Craft(0,input,study,0,0) && smith.Stock(3)==10,"missing forge catalyst");
        forgeStock[study.Catalyst]=1;
        smith=Loadout.Restore(blankStock,null,new());
        input=smith.At(0)!;
        Check(smith.CraftIssue(0,input,study,0,0)!.Contains("level"),"funded recipe still locked");
        smith.Level=10;
        Check(smith.Craft(0,input,study,0,0) && smith.Stock(study.Catalyst)==0 &&
            smith.Stock(3)==8 && smith.Dust==7 && smith.At(0)!.Rolls[0].Definition.SkillId!=null,
            "skill roll spends catalyst, dust and steel without gold or iron");
        var attempt=new Item(blade.Definition,14,Quality.Rare,blade.Base,
            [new GearRoll(baseRoll,4,4,8,4)]);
        var fixedRoll=new Item(blade.Definition,14,Quality.Rare,blade.Base,[new GearRoll(baseRoll,4,4,4,4)]);
        Check(Smithing.Prepare(fixedRoll,Method.Roll,0,0,null,out _)!=null,"reject fixed value reroll");
        var outcomes=new HashSet<int>();
        var lucky=new HashSet<int>();
        var enchants=new HashSet<GearStat?>();
        for (int seed=0;seed<100;seed++)
        {
            var rng=new Random(seed);
            Check(Smithing.Prepare(attempt,upgrade.Action,0,0,rng,out var tier)==null,"tier attempt");
            outcomes.Add(tier.Rolls[0].Tier);
            Smithing.Prepare(testBlade,Method.Polish,0,0,rng,out var polish);
            lucky.Add(polish.Rolls[0].Value);
            Smithing.Prepare(testBlade,Method.Enchant,0,0,rng,out var enchant);
            enchants.Add(enchant.Enchant);
        }
        Check(outcomes.SetEquals([3,4]) && lucky.Count>1 && enchants.Count==Smithing.Enchants.Length,
            "seeded rolls include tier misses, varying lucky rolls and every enchantment");
        var mage=new Profile("Caster",calling:Calling.Find("mage"));
        var gloves=Fixed("gloves/ember");
        Check(mage.Pack.Add(gloves) && !mage.Pack.Equip(0,GearSlot.Gloves),"level gate still applies");
        mage.Grant(25000);
        Check(mage.Pack.Equip(0,GearSlot.Gloves) && !InventoryView.Describe(gloves,mage.Pack,true).Contains("base Dexterity") &&
            Profile.Restore(mage.Capture()).Pack.Worn(GearSlot.Gloves)?.Id==gloves.Id,"caster gloves without Dexterity");
        Check(ItemCatalog.Items.Where(d=>d.Category==ItemCategory.Armor).All(d=>
            d.Requirement?.Stat is not (GearStat.Dexterity or GearStat.Strength)),"armor rolls cannot impose physical attribute gates");
        var warrior=new Profile("Learner",calling:Calling.Find("warrior"));
        warrior.Grant(25000);
        var restricted=Fixed("staff/solstice");
        Check(warrior.Pack.Add(restricted) && !warrior.Pack.Equip(0,GearSlot.Main),"attribute gate");
        for (int n=0;n<8;n++) warrior.Hero.Allocate(GearStat.Willpower);
        Check(warrior.Pack.Equip(0,GearSlot.Main) && Profile.Restore(warrior.Capture()).Pack.Main.Id=="staff/solstice","qualified variant");
        var restored=Profile.Restore(saved with { Version=11,Discoveries=null });
        Check(restored.Pack.Salvage(0,restored.Pack.At(0)!) &&
            Profile.Restore(restored.Capture()).Discoveries.ContainsKey("word/sundering"),"migration and retained word");
        GD.Print($"PASS {ItemCatalog.Items.Count} bases, {ItemCatalog.Affixes.Count} affixes / {ItemCatalog.Affixes.Select(a=>a.Family).Distinct().Count()} families, "+
            $"{marks.Count(m=>m.Kind=="Unique")+1} uniques, {marks.Where(m=>m.Set!=null).Select(m=>m.Set).Distinct().Count()} sets, "+
            $"{marks.Count(m=>m.Kind=="Relic")} relics, {marks.Count(m=>m.Kind=="Curse")} curses, "+
            $"{Smithing.Runes.Length} runes, {Smithing.Words.Length} words, {Smithing.Recipes.Length} recipes");
    }

    private static void SocketLimits()
    {
        foreach (var (id, limit) in new[] { ("ring",0), ("amulet",0), ("belt",0), ("sword",3),
            ("wand",3), ("shield",3), ("staff",6), ("bow",6), ("light",6), ("heavy",6),
            ("helm",4), ("gloves",4), ("boots",4) })
        {
            var item = Fixed(id);
            Check(Loadout.SkillCapacity(item)==limit, "skill cap "+id);
            for (int i=0; i<limit; i++)
            {
                Check(Smithing.Prepare(item,Method.Drill,0,0,null,out var drilled)==null,"drill "+id);
                item=drilled.Restore(new());
                Check(Smithing.Prepare(item,Method.Inlay,0,i,null,out var filled)==null,"inlay "+id);
                item=filled.Restore(new());
            }
            Check(item.Runes.Length==limit && Smithing.Prepare(item,Method.Drill,0,0,null,out _)!=null,"socket cap "+id);
        }
        var gen = new ItemGenerator(123);
        for (int i=0; i<100; i++)
            Check(gen.Generate(15,ItemCategory.Accessory,Quality.Rare) is { Sockets:0, Runes.Length:0 },"socketless jewelry");

        var profile = new Profile("Socket",calling:Calling.Find("mage"));
        var ring = Fixed("ring");
        Check(profile.Pack.Add(ring) && profile.Pack.Equip(0,GearSlot.Ring1) &&
            !profile.Pack.BindSkill(0,"fireball",ring),"cannot bind to ring");
        profile.Hero.SkillHosts["fireball"]=ring.Id;
        var save=profile.Capture() with { Version=17 };
        save.Pack.Worn[GearSlot.Ring1]=save.Pack.Worn[GearSlot.Ring1] with { Sockets=1, Runes=[GearStat.Health] };
        var migrated=Profile.Restore(save);
        var restored=Profile.Restore(migrated.Capture()).Pack;
        Check(restored.Host("fireball")==restored.Worn(GearSlot.Main) &&
            restored.Worn(GearSlot.Ring1) is { Sockets:0, Runes.Length:0 } kept &&
            kept.Bonuses().Contains(new Bonus(GearStat.Health,24)), "legacy ring keeps bonus and relocates skill");
    }

    private static void Generation()
    {
        var first = new ItemGenerator(83);
        var second = new ItemGenerator(83);
        foreach (var quality in Enum.GetValues<Quality>())
        for (int i = 0; i < 500; i++)
        {
            int level = 1 + i % 20;
            var a = first.Generate(level, quality: quality)!;
            var b = second.Generate(level, quality: quality)!;
            var rule = ItemCatalog.Qualities[(int)quality];
            Check(a.Id != b.Id && a.Definition == b.Definition && a.Base == b.Base &&
                a.Rolls.SequenceEqual(b.Rolls), "reproducible rolls with unique identities");
            Check(a.Quality == quality && a.Rolls.Count == rule.Count && a.Definition.RequiredLevel <= level &&
                a.Rolls.Select(r => r.Definition.Family).Distinct().Count() == rule.Count, "count and families");
            foreach (var r in a.Rolls)
            {
                var d = r.Definition;
                Check((a.Definition.Category & d.Categories) != 0 && (a.Definition.Allowed & d.Kind) != 0 &&
                    d.Level <= level && r.Tier >= Math.Max(rule.BestTier, 4 - (level - 1) / 4) && r.Tier <= 4 &&
                    r.Value >= d.Min * (5 - r.Tier) && r.Value <= d.Max * (5 - r.Tier), "affix eligibility");
            }
        }
        Check(first.Generate(10, ItemCategory.Material) == null, "no eligible equipment");
    }

    private static void DragAndBulk()
    {
        var pack = new Loadout(8);
        var stash = new Loadout(2,false);
        var ring = Fixed("ring");
        var other = Fixed("ring");
        var boots = Fixed("boots");
        Check(pack.Add(ring) && pack.Add(other) && pack.Add(boots),"fill pack");
        Check(pack.Equip(2,GearSlot.Ring1) && pack.SwapWorn(GearSlot.Ring1,GearSlot.Ring2),"move worn ring");
        Check(!pack.UnequipTo(GearSlot.Ring2,4) && pack.At(4)==boots,"reject incompatible swap");
        Check(pack.UnequipTo(GearSlot.Ring2,3,true) && pack.At(3)==other,"preview unchanged");
        Check(pack.UnequipTo(GearSlot.Ring2,3) && pack.At(3)==ring && pack.Worn(GearSlot.Ring2)==other,"swap worn");
        Check(pack.UnequipTo(GearSlot.Ring2,7) && pack.At(7)==other,"exact destination");
        Check(pack.Bulk(Loadout.Batch.Stash,stash,true).Count==2 && stash.Free==0,"space preview");
        Check(pack.Bulk(Loadout.Batch.Stash,stash).Count==2 && stash.At(0)==ring && stash.At(1)==boots &&
            pack.At(7)==other && pack.Bulk(Loadout.Batch.Stash,stash).Count==0,"partial stash");
        int gold=Commerce.Offer(other);
        Check(pack.Bulk(Loadout.Batch.Sell,stash,true)==(1,gold) && pack.Gold==0,"sale preview");
        Check(pack.Bulk(Loadout.Batch.Sell,stash)==(1,gold) && pack.Gold==gold && pack.At(7)==null,"sale");
        Check(stash.Transfer(0,pack,2) && pack.Equip(2,GearSlot.Ring1) && stash.Transfer(1,pack,3),"withdraw");
        Check(pack.Bulk(Loadout.Batch.Recycle,stash)==(1,1) && pack.Iron==1 && pack.Worn(GearSlot.Ring1)==ring &&
            pack.Items().Count(i=>i.Starter)==3 && pack.Bulk(Loadout.Batch.Recycle,stash).Count==0,"protected bulk");
        var small = new Loadout(2,false);
        Check(small.Add(Fixed("boots")) && stash.Add(Fixed("ring")) && stash.Add(Fixed("shield")),"prepare withdrawal");
        var first = stash.At(0);
        Check(stash.Bulk(Loadout.Batch.Stash,small,true).Count==1 && stash.At(0)==first &&
            stash.Bulk(Loadout.Batch.Stash,small).Count==1 && small.At(1)==first &&
            stash.At(0)==null && stash.At(1)!=null && stash.Bulk(Loadout.Batch.Stash,small).Count==0,"partial unstash");
        Check(stash.Bulk(Loadout.Batch.Stash,pack).Count==1 && !stash.Items().Any(),"unstash remaining");
        GD.Print("PASS bulk withdrawal, full pack and overflow");
        GD.Print("PASS gear swaps, preview, partial stash, sell and recycle");
    }

    private static void Ownership()
    {
        var gear = new Loadout(3);
        var world = new WorldLoot(41);
        var shield = Fixed("shield");
        var ring = Fixed("ring");
        Check(gear.Add(shield) && !gear.Equip(2, GearSlot.Main) && gear.Equip(2, GearSlot.Off), "shield");
        Check(!gear.Add(shield) && !new Loadout().Add(shield) && gear.Add(ring), "one owner");
        Check(!gear.Switch(Weapon.Bow) && gear.Worn(GearSlot.Off) == shield && gear.Main == Weapon.Sword,
            "atomic rejection at capacity");
        var dagger = Fixed("dagger");
        Check(world.Place(dagger, default) && !gear.Add(dagger) && !world.Place(dagger, default) &&
            !world.Pickup(default, gear) && world.Drops.Length == 1, "retain full pickup");
        Check(gear.Move(2, 0) && !gear.Salvage(2, ring) && gear.Salvage(0, ring) && !gear.Salvage(0, ring)
            && !gear.Add(ring) && gear.Iron == 1, "stale and repeated salvage");
        Check(gear.Switch(Weapon.Bow) && gear.At(0) == shield && !gear.Equip(0, GearSlot.Off), "auto stow");
        Check(gear.Switch(Weapon.Sword) && gear.Equip(0, GearSlot.Off), "restore");
        world.Minimum = Quality.Rare;
        Check(!world.Pickup(default, gear), "filtered");
        world.Minimum = Quality.Common;
        Check(!world.Pickup(new(999, 0), gear) && world.Pickup(default, gear) && !world.Pickup(default, gear),
            "distance and single pickup");
        Check(gear.Equip(0, GearSlot.Off) && gear.Main.MinDamage > Weapon.Sword.MinDamage, "dual wield");
        Check(gear.Salvage(0, shield) && gear.Add(Fixed("guard")) && gear.Equip(0, GearSlot.Off) &&
            !gear.Equip(0, GearSlot.Main), "knot stow needs room");
        Check(!gear.Unequip(GearSlot.Off) && gear.Salvage(0, dagger) && gear.Add(Fixed("heavy")) &&
            !gear.Equip(0, GearSlot.Chest), "level requirement");
    }

    private static void Bonuses(Player player, EnemyArena arena)
    {
        var gear = player.Gear;
        var body = player.Body;
        var skills = arena.Skills;
        var upgrades = arena.Run!.Upgrades;
        Check(gear.Add(Fixed("belt")) && gear.Equip(2, GearSlot.Belt) &&
            body.Maximum == 330 && body.Health == 300, "no free healing");
        Check(upgrades.Apply(Upgrade.Pool.Single(u => u.Id == "life")), "upgrade with gear");
        for (int i = 0; i < 25; i++)
            Check(gear.Unequip(GearSlot.Belt) && body.Maximum == 330 && gear.Equip(2, GearSlot.Belt)
                && body.Maximum == 360, "independent health layers");
        Check(gear.Add(Fixed("amulet")) && gear.Equip(2, GearSlot.Amulet) &&
            skills.Mana.Maximum == 120 && skills.Mana.Current == 100, "mana capacity");
        skills.Mana.Recover(20);
        Check(gear.Unequip(GearSlot.Amulet) && skills.Mana.Current == 100, "clamp mana");
        var root=ItemCatalog.Items.Single(d=>d.Id=="ring");
        GearRoll Roll(GearStat stat)=>Smithing.Roll(ItemCatalog.Affixes.Single(a=>a.Stat==stat),2,new Random(22));
        var ring=new Item(root,20,Quality.Mythic,root.Base,[Roll(GearStat.Area),Roll(GearStat.Cooldown)]);
        Check(gear.Add(ring) && gear.Equip(3, GearSlot.Ring2), "second ring");
        skills.RunBonuses = new(Area: .1f, CooldownReduction: .1f);
        Check(skills.TryCast(1, default, Vector2.Right) &&
            Mathf.IsEqualApprox(skills.Fields[0].Radius, 115 * (1.1f + body.Gear.Percent(GearStat.Area))) &&
            Mathf.IsEqualApprox(skills.Slots[1]!.Remaining, SkillCatalog.Whirlwind.Cooldown * (.9f - body.Gear.Percent(GearStat.Cooldown))),
            "skill modifiers");
    }

    private static void Encounter(Player player, EnemyArena arena)
    {
        arena.Loot.Tables[EnemyRank.Common] = new(1, 1, 1);
        arena.Simulation.Clear(); // Replace the opening wave with a uniform stress fixture.
        int count = arena.Spawner.Spawn(arena.Hollow, player.Position, 1000);
        Check(count == 1000, "stress setup");
        var damage = new Damage(0, DamageType.Physical, 10000, 0, 1);
        var timer = Stopwatch.StartNew();
        foreach (var enemy in arena.Simulation.Active)
        {
            arena.Combat.Strike(enemy, damage, default);
            arena.Combat.Strike(enemy, damage, default);
        }
        double burst = timer.Elapsed.TotalMilliseconds;
        var drops=arena.Loot.Drops.ToArray();
        int stockDrops=drops.Count(d=>d.StockTier>0);
        Check(arena.Run!.Kills==count && drops.Count(d=>d.Item!=null)==count &&
            drops.Count(d=>d.Gold==1 && d.Iron==1)==count && drops.Length==2*count+stockDrops,"single death reward");
        arena.Loot.Radius = 10000;
        arena.Loot.Sweep(player.Position, player.Gear);
        Check(player.Gear.Gold == count && player.Gear.Iron == count && arena.Loot.Drops.Length == count &&
            Enumerable.Range(1,Loadout.Materials.Length-1).Sum(player.Gear.Stock)==stockDrops,
            "auto pickup");
        timer.Restart();
        for (int i = 0; i < 600; i++) arena.Loot.Sweep(player.Position, player.Gear);
        GD.Print($"1000 forced kills with guaranteed equipment and stacks {burst:F2} ms, " +
            $"1000 remaining items sweep mean {timer.Elapsed.TotalMilliseconds / 600:F4} ms");
    }
}
