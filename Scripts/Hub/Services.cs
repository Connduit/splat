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
        string title = _page switch
        {
            Key.G => "Dungeon gate", Key.B => "Shared stash", Key.K => "The forge",
            Key.M => "Merchant", Key.J => "Skill loadout", Key.Tab => h.Class.Name+" paths",
            Key.C => "Training", _ => "Development"
        };
        Text(42,22,title,28,Ui.Brass);
        if (_page is Key.M or Key.B or Key.K)
            Text(580,32,$"{pack.Gold} gold    •    {pack.Iron} iron    •    {Account.Overflow.Count} pending");
        else if (_page != Key.G) Text(564,32,$"{h.Name}   /   {h.Class.Name}   •   Lv {h.Level}",16,Ui.Muted);
        Button(1060, 20, 174, "Esc    Return", Resume);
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
        Text(80, 110, "Dungeon gate", 32);
        Text(80, 180, "Survival    /    Arena", 22, "86e5cb");
        Text(80, 224, "Survive ten minutes and slay the Ash King.\nVictory keeps carried equipment, gold and iron.\nComplete for 200 XP plus up to 100 kills.");
        Text(666, 180, "Sunken Vault    /    Exploration", 22, "86e5cb");
        Text(666, 224, "Clear a battle, then extract at X or finish at F.\nKeep carried loot. Fight deeper for rarer equipment.\n100 XP on exit or 200 on completion plus kills.");
        var seed = new SpinBox { Position = new(666,325), Size = new(455,45),
            Prefix = "Seed", Suffix = "(0 random)", MinValue = 0, MaxValue = int.MaxValue, Value = _seed };
        seed.ValueChanged += value => _seed = (int)value;
        _panel.AddChild(seed);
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

    internal void OpenTraining() { _page = Key.C; Render(); }

    private void Progression(Hero h)
    {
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
        Ui.Surface(_panel,458,128,767,442);
        string[] schools = ["Steel","Arcana","Endurance"];
        for (int column = 0; column < 3; column++)
        {
            int x = 478 + column*246;
            Text(x,148,schools[column],20,Ui.Brass);
            Ui.Surface(_panel,x+107,205,2,284,Ui.Brass);
        }
        for (int i = 0; i < Hero.Tree.Length; i++)
        {
            var p = Hero.Tree[i];
            bool learned = h.Learned.Contains(p.Id);
            string requires = p.Requires == null ? "" : $"    after {p.Requires}";
            bool ready = h.PassivePoints >= p.Cost && (p.Requires == null || h.Learned.Contains(p.Requires));
            var node = Button(478+i/3*246,194+i%3*126,218,
                $"{p.Name}   •   {(learned ? "Owned" : ready ? "1 pt" : "Locked")}\n{p.Description}",
                () => Change(h.Learn(p)),!learned && ready,selected:learned);
            node.Size = new(218,83);
            node.AddThemeFontSizeOverride("font_size",15);
            node.TooltipText = $"{p.Name}    /    {p.Cost} point{requires}\n{p.Description}";
        }
        var s = body.Stats;
        Text(42, 591, $"Health {body.Maximum}   Armor {s.Armor.Value}   Move {s.MoveSpeed.Value:F0}   Attack ×{s.AttackSpeed.Value:F2}   Crit {s.CritChance.Value:P0}   {h.Resource.Name} {h.Resource.Capacity + g[GearStat.Mana]} (+{h.Resource.Regen + g[GearStat.ManaRegen]}/s)\nPhysical +{g[GearStat.PhysicalDamage]}%   Elemental +{g[GearStat.ElementalDamage]}%   Area skill damage +{g[GearStat.AreaDamage]}%", 17);
    }

    private void Skills(Hero h)
    {
        Ui.Surface(_panel,26,95,308,535);
        Ui.Surface(_panel,355,95,332,535);
        Ui.Surface(_panel,708,95,538,535);
        Text(44,111,"Manual",20,Ui.Brass);
        Text(44,362,"Automatic",20,Ui.Jade);
        for (int i = 0; i < h.Skills.Length; i++)
        {
            int index = i;
            bool manual = i < h.Manual;
            string key = manual ? Binding($"skill_{i+1}") : $"A{i-h.Manual+1}";
            var def = SkillCatalog.All.FirstOrDefault(s => s.Id == h.Skills[index]);
            Button(44,153+(manual ? i*49 : 250+(i-h.Manual)*49),268,
                $"{key}     {def?.Name ?? "Empty"}{(def != null && h.Favored == def.Id ? "   ★" : "")}",
                () => { _selected = index; _preview = def ?? _preview; Render(); },selected:i==_selected,
                glyph:def == null ? -1 : Art.Glyph(def.Id));
        }
        Text(374,111,"Skill library",20,Ui.Brass);
        int row = 0;
        foreach (var skill in SkillCatalog.All.OrderByDescending(s=>h.Unlocked.Contains(s.Id)))
        {
            string state = h.Unlocked.Contains(skill.Id) ? skill.Activation.ToString() : $"Lv {Hero.UnlockAt(skill.Id)}";
            Button(374,153+row++*63,294,$"{skill.Name}    •    {state}",
                () => { _preview = skill; Render(); },selected:skill == _preview,glyph:Art.Glyph(skill.Id));
        }
        Button(374,565,294,"Clear slot",()=>Change(h.Assign(_selected,null)),_selected >= 0 && h.Skills[_selected]!=null);
        var pick = _preview;
        bool known = h.Unlocked.Contains(pick.Id);
        bool fits = _selected >= 0 && (_selected < h.Manual) == (pick.Activation == Activation.Manual);
        Text(731,113,pick.Name,25,Ui.Brass);
        Text(731,158,pick.Description);
        Text(731,201,$"Rank 1   •   {pick.Activation}   •   {pick.Cost} {h.Resource.Name}   •   {pick.Cooldown:0.##}s base",16);
        Text(731,235,$"{(pick.Effect.Kind == EffectKind.Heal ? "Heal" : pick.Effect.Type)}   /   {pick.Tags}",15,Ui.Muted);
        Text(731,270,h.Favored == pick.Id ? "Favorite   •   −10% cooldown" : "Standard cooldown",16,Ui.Jade);
        Text(731,313,"Run synergies",18,Ui.Brass);
        int y = 348;
        foreach (var link in Synergy.All.Append(Synergy.Signature(h.Class)).Where(s=>s.Skills.Contains(pick)))
        {
            Text(731,y,link.Name+"   •   "+string.Join(" + ",link.Skills.Select(s=>s.Name))+
                (link.Support == null ? "" : " + Quick hands ×2"),15,Ui.Jade);
            Text(731,y+22,link.Description,14);
            y += 51;
        }
        Button(731,565,252,!known ? $"Unlock at Lv {Hero.UnlockAt(pick.Id)}" : _selected < 0 ? "Choose a slot" :
            !fits ? "Incompatible slot" : "Equip skill",()=>Change(h.Assign(_selected,pick.Id)),known && fits);
        Button(994,565,233,"Toggle favorite",()=>Change(h.Favor(_selected)),_selected>=0 && h.Skills[_selected]==pick.Id);
        Text(42,640,"Choose a slot and a skill. One favorite gains 10% cooldown reduction. Run-only skills expire on return.",15);
    }

    private SkillDefinition _preview = SkillCatalog.Fireball;

    private void Items(Loadout pack)
    {
        Text(42, 100, "Character pack", 22);
        Grid(pack, false, 42, 0);
        Button(42, 420, 178, "Sort pack", () => { pack.Sort(); Change(true); });
        Button(230, 420, 326, $"Claim pending reward ({Account.Overflow.Count})",
            () => Change(Account.Claim()), Account.Overflow.Count > 0);
        if (_page == Key.B)
        {
            Text(644, 100, $"Shared stash    •    Page {_stashPage + 1}", 22);
            Grid(Account.Stash, true, 644, _stashPage);
            Button(644, 420, 200, "Sort stash", () => { Account.Stash.Sort(); Change(true); });
            if (Account.Stash.Capacity > 20)
                Button(860, 420, 200, "Next page", () =>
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
            Text(644, 100, "Forge    /    Temper equipment", 22);
            Text(644, 156, $"Select an unequipped non-starter item.\nEach rank costs {recipe.Gold} gold and {recipe.Iron} iron.\nAffixes and item identity stay unchanged.");
            if (chosen is not { Starter: false }) return;
            Text(644, 265, $"{chosen.Definition.Name}    •    Rank {chosen.Upgrade}/{recipe.Limit}\n{chosen.Base}    →    {chosen.Base with { Value = chosen.Base.Value + recipe.Increase }}", 19);
            Button(644, 340, 450, "Temper selected item", () => Change(pack.UpgradeItem(_selected, chosen)),
                chosen.Upgrade < recipe.Limit);
            Button(644, 410, 450, $"Salvage permanently    /    +{ItemCatalog.Qualities[(int)chosen.Quality].Salvage} iron",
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
