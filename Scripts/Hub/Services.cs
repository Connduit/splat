using Godot;
using System;
using System.Linq;

public partial class GameShell
{
    private int _selected = -1;
    private int _stashPage;
    private bool _fromStash;
    private readonly ItemGenerator _generator = new(Random.Shared.Next());

    private void Change(bool success, string message = "Updated")
    {
        _message = success ? message : "Action unavailable. Check space, costs and requirements.";
        _selected = -1;
        if (success)
        {
            RefreshActor();
            Save();
        }
        Render();
    }

    private void Render()
    {
        Clear();
        var h = Account.Hero;
        var pack = Account.Pack;
        Text(42, 25, $"{h.Name}    /    {h.Archetype}    Lv {h.Level}", 24, "f3ce89");
        Text(620, 32, $"{pack.Gold} gold      {pack.Iron} iron     •     {Account.Overflow.Count} pending");
        Button(1060, 20, 174, "Close", Resume);
        switch (_page)
        {
            case Key.G: Gate(); break;
            case Key.C: Progression(h); break;
            case Key.Tab: Paths(h); break;
            case Key.J: Skills(h); break;
            case Key.B: case Key.M: case Key.K: Items(pack); break;
            case Key.P: Development(); break;
        }
        Text(42, 666, Short(_message), 16, "f4cd91");
    }

    private void Gate()
    {
        Surface(58, 145, 540, 370);
        Surface(626, 145, 590, 370);
        Text(80, 110, "CHOOSE AN EXPEDITION", 28);
        CenterText(58, 180, 540, "Survival    /    Arena", 22, "86e5cb");
        Text(80, 224, "Survive ten minutes and slay the Ash King.\nVictory keeps carried equipment, gold and iron.\nComplete for 200 XP plus up to 100 kills.");
        CenterText(626, 180, 590, "Sunken Vault    /    Exploration", 22, "86e5cb");
        Text(666, 224, "Clear a battle, then extract at X or finish at F.\nKeep carried loot. Fight deeper for rarer equipment.\n100 XP on exit or 200 on completion plus kills.");
        var seed = new SpinBox { Position = new(666,325), Size = new(455,45),
            Prefix = "Seed", Suffix = "(0 random)", MinValue = 0, MaxValue = int.MaxValue, Value = _seed };
        seed.ValueChanged += value => _seed = (int)value;
        _content.AddChild(seed);
        Button(80, 325, 455, _hard ? "Veteran    /    Double mob damage and win XP" :
            "Standard    /    Click for Veteran", () => { _hard = !_hard; Render(); });
        Button(80, 410, 455, "Enter Survival", () => Enter(DungeonType.Survival), Account.Unlocks.Contains("crypt"));
        Button(666, 410, 455, "Enter Sunken Vault", () => { seed.Apply(); Enter(DungeonType.Exploration); },
            Account.Unlocks.Contains("vault"));
        Text(80, 510, "Death keeps owned gear, one secured find and up to 25 kill XP.\nUse I to secure an item. Shift+N abandons the run.\nClosing during a run restores your last hub save.", 18);
    }

    private void Enter(DungeonType format)
    {
        if (!Save()) { Render(); return; }
        LeaveHub();
        _panel.Hide();
        GetTree().Paused = false;
        _mode = new SurvivalMode { Game = this, Format = format, Hard = _hard,
            FixedSeed = format == DungeonType.Exploration ? _seed : 0, ProcessMode = ProcessModeEnum.Always };
        AddChild(_mode);
    }

    private void Progression(Hero h)
    {
        Surface(25, 72, 415, 510);
        Surface(455, 72, 760, 510);
        string xp = h.Level >= Hero.Rules.Cap ? "MAX" : $"{h.Experience}/{Hero.Rules.Required(h.Level)} XP";
        Text(42, 87, $"{xp}    •    {h.AttributePoints} attribute points    •    {h.PassivePoints} passive points", 21);
        var body = _haven!.Actor.Body;
        var g = body.Gear;
        Button(42,530,388,"Specializations   /   " + h.Points + " points",() => { _page = Key.Tab; Render(); });
        string[] effects = ["1% physical", "1% attack speed", "1% elemental", "5 health", "3 capacity", "1 recovery/s"];
        for (int i = 0; i < Hero.Primary.Length; i++)
        {
            var stat = Hero.Primary[i];
            Button(42, 145 + i * 53, 388, $"+   {stat}    {g[stat]}     /    {effects[i]}",
                () => Change(h.Allocate(stat)), h.AttributePoints > 0);
        }
        Button(42, 476, 388, "Refund attributes and passives", () => { h.Refund(); Change(true); });
        for (int i = 0; i < Hero.Tree.Length; i++)
        {
            var p = Hero.Tree[i];
            bool learned = h.Learned.Contains(p.Id);
            string requires = p.Requires == null ? "" : $"    after {p.Requires}";
            Button(475, 145 + i * 48, 708, $"{p.Name}    {p.Description}{requires}    /    {(learned ? "Learned" : $"{p.Cost} pt")}",
                () => Change(h.Learn(p)), !learned && h.PassivePoints >= p.Cost &&
                (p.Requires == null || h.Learned.Contains(p.Requires)));
        }
        var s = body.Stats;
        Text(42, 591, $"Health {body.Maximum}   Armor {s.Armor.Value}   Move {s.MoveSpeed.Value:F0}   Attack ×{s.AttackSpeed.Value:F2}   Crit {s.CritChance.Value:P0}   {h.Resource.Name} {h.Resource.Capacity + g[GearStat.Mana]} (+{h.Resource.Regen + g[GearStat.ManaRegen]}/s)\nPhysical +{g[GearStat.PhysicalDamage]}%   Elemental +{g[GearStat.ElementalDamage]}%   Area skill damage +{g[GearStat.AreaDamage]}%", 17);
    }

    private void Skills(Hero h)
    {
        Surface(45, 78, 440, 480);
        Surface(500, 78, 735, 480);
        CenterText(45, 95, 1190, "Select a slot, then a skill. Choosing an equipped skill swaps slots.", 20);
        for (int i = 0; i < h.Skills.Length; i++)
        {
            int index = i;
            string name = SkillCatalog.All.FirstOrDefault(s => s.Id == h.Skills[index])?.Name ?? "Empty";
            if (h.Favored != null && h.Favored == h.Skills[index]) name += "  ★";
            string slot = i < h.Manual ? $"Manual   {GameShell.Binding($"skill_{i+1}")}" : $"Auto   {i - h.Manual + 1}";
            Button(65, 160 + i * 52, 400, $"{slot}     /     {name}",
                () => { _selected = index; Render(); }, selected: i == _selected, glyph: h.Skills[i] is { } id ? Art.Glyph(id) : -1);
        }
        int row = 0;
        foreach (var skill in SkillCatalog.All)
        {
            bool unlocked = h.Unlocked.Contains(skill.Id);
            Button(526, 160 + row++ * 60, 682,
                $"{skill.Name}   •   {skill.Activation} {skill.Cost} {h.Resource.Short}   •   {(unlocked ? skill.Description : $"Level {Hero.UnlockAt(skill.Id)}")}",
                () => Change(h.Assign(_selected, skill.Id)), unlocked && _selected >= 0 &&
                (_selected < h.Manual) == (skill.Activation == Activation.Manual), glyph: Art.Glyph(skill.Id));
        }
        CenterText(45,610,1190,$"{h.Class.Name}    •    {h.Path?.Effect ?? h.Class.Description}    •    All paid skills use {h.Resource.Name}.",16);
        CenterText(45,581,1190,$"Class training    •    {string.Join(" + ",Synergy.Signature(h.Class).Skills.Select(s => s.Name))}    •    +20% damage to the paired manual skill",16,"8de6d0");
        Button(822,530,386,"Toggle favorite   /   −10% cooldown",() => Change(h.Favor(_selected)),
            _selected >= 0 && h.Skills[_selected] != null);
        Button(526, 530, 280, "Clear selected slot", () => Change(h.Assign(_selected, null)), _selected >= 0);
    }

    private void Items(Loadout pack)
    {
        Surface(25, 82, 560, 450);
        Surface(610, 82, 600, 450);
        Text(42, 100, "Character pack", 22);
        Grid(pack, false, 42, 0);
        Button(42, 420, 178, "Sort pack", () => { pack.Sort(); Change(true); });
        Button(230, 420, 326, $"Claim pending reward ({Account.Overflow.Count})",
            () => Change(Account.Claim()), Account.Overflow.Count > 0);
        if (_page == Key.B)
        {
            CenterText(610, 100, 600, $"Shared stash    •    Page {_stashPage + 1}", 22);
            Grid(Account.Stash, true, 626, _stashPage);
            Button(700, 420, 200, "Sort stash", () => { Account.Stash.Sort(); Change(true); });
            if (Account.Stash.Capacity > 20)
                Button(916, 420, 200, "Next page", () =>
                {
                    _stashPage = (_stashPage + 1) % ((Account.Stash.Capacity + 19) / 20);
                    Render();
                });
            Text(42, 510, "Select an item and click its destination to move or swap. Starter weapons stay with you.\nGold and iron are shared account balances. Hover for item details.");
            return;
        }
        var chosen = pack.At(_selected);
        if (_page == Key.M)
        {
            Text(644, 100, "Merchant    /    Unlimited stock", 22);
            int row = 0;
            foreach (var id in Commerce.Stock)
            {
                var def = ItemCatalog.Items.Single(d => d.Id == id);
                Button(644, 155 + row++ * 50, 535, $"Buy   {def.Name}    /    {Commerce.Price(def)} gold",
                    () => Change(pack.Buy(id), "Purchased"), item: ItemGenerator.Fixed(def));
            }
            if (chosen is { Starter: false })
                Button(42, 511, 515, $"Sell {chosen.Definition.Name} for {Commerce.Offer(chosen)} gold",
                    () => Change(pack.Sell(_selected, chosen), "Sold"));
            else Text(42, 511, "Select a non-starter item to sell.");
        }
        else
        {
            var recipe = Commerce.Temper;
            CenterText(610, 100, 600, "Forge    /    Temper equipment", 22);
            CenterText(632, 156, 556, $"Select an unequipped non-starter item.\nEach rank costs {recipe.Gold} gold and {recipe.Iron} iron.\nAffixes and item identity stay unchanged.", 17);
            if (chosen is not { Starter: false }) return;
            CenterText(632, 265, 556, $"{chosen.Definition.Name}    •    Rank {chosen.Upgrade}/{recipe.Limit}\n{chosen.Base}    →    {chosen.Base with { Value = chosen.Base.Value + recipe.Increase }}", 19);
            Button(685, 340, 450, "Temper selected item", () => Change(pack.UpgradeItem(_selected, chosen)),
                chosen.Upgrade < recipe.Limit);
            Button(685, 410, 450, $"Salvage permanently    /    +{ItemCatalog.Qualities[(int)chosen.Quality].Salvage} iron",
                () => Change(pack.Salvage(_selected, chosen), "Salvaged"));
        }
    }

    private void Grid(Loadout bag, bool stash, int x, int page)
    {
        for (int i = 0; i < 20; i++)
        {
            int index = i + page * 20;
            if (index >= bag.Capacity) break;
            var item = bag.At(index);
            Button(x + i % 4 * 143, 155 + i / 4 * 49, 138, item?.Definition.Name ?? $"· {index + 1}", () =>
            {
                if (_page == Key.B && _selected >= 0)
                {
                    var source = _fromStash ? Account.Stash : Account.Pack;
                    Change(source.Transfer(_selected, bag, index));
                }
                else
                {
                    _selected = item == null ? -1 : index;
                    _fromStash = stash;
                    Render();
                }
            }, item: item, selected: _fromStash == stash && _selected == index);
        }
    }

    private void Development()
    {
        Text(42, 110, "DEVELOPMENT    /    Changes affect the selected profile", 23);
        Text(42, 166, $"{_store.Path}\nAccount {Account.Id}    Character {Account.Hero.Id}\nVersion {Profile.Version}    XP {Account.Hero.Experience}    Stash {Account.Stash.Items().Count()}    Pack {Account.Pack.Items().Count()}");
        var h = Account.Hero;
        Button(42, 298, 300, "+500 permanent XP", () => { Account.Grant(500); Change(true); });
        Button(360, 298, 300, "+5 attribute points", () => { h.AttributePoints += 5; Change(true); });
        Button(678, 298, 300, "+5 passive points", () => { h.PassivePoints += 5; Change(true); });
        Button(42, 355, 300, "Unlock skills", () => { h.Unlocked.UnionWith(SkillCatalog.All.Select(s => s.Id)); Change(true); });
        Button(360, 355, 300, "+500 gold and 50 iron", () => { Account.Pack.Collect(500,50); Change(true); });
        Button(678, 355, 300, "Generate equipment", () => Change(Account.Pack.Add(_generator.Generate(h.Level)!)));
        Button(42, 413, 300, "Save", () => { _message = Save() ? "Saved" : _message; Render(); });
        Button(42,470,300,"Unlock both path tiers",() => { while(h.Level < h.Class.SecondaryLevel) Account.Grant(Hero.Rules.Required(h.Level)-h.Experience); Change(true); });
        Button(360,470,300,"+3 path points",() => { h.ExtraPoints += 3; Change(true); },h.ExtraPoints <= 9997);
        Button(678,470,300,"Reset paths",() => { h.ResetPaths(); Change(true); });
        Button(42,527,300,"Development roster",() => { if (Save()) { LeaveHub(); Roster(); } });
        Text(42,590,$"{h.Class.Name}    {h.Resource.Name}    {h.Resource.Sources}    •    {h.Path?.Effect}\n{string.Join("    ",h.Bonuses())}",14);
        Button(360, 413, 300, "Reload", () => Load(false), !_unsaved);
    }
}
