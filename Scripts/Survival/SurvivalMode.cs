using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class SurvivalMode : Node
{
    [Export] public int FixedSeed { get; set; }
    [Export(PropertyHint.Range, "1,6,1")] public int ChoiceCount { get; set; } = 3;
    [Export] public int InitialXp { get; set; } = 80;
    [Export] public int XpGrowth { get; set; } = 32;
    [Export] public int XpAcceleration { get; set; } = 3;
    [Export] public float PickupRadius { get; set; } = 40;
    [Export] public float AttractionRadius { get; set; } = 130;

    public GameShell? Game { get; init; }
    public Province Region { get; set; } = Province.Crypt;
    public DungeonType Format { get; init; }
    public bool ShortSurvival { get; set; }
    public Contract? Challenge { get; set; }
    public bool Hard { get; init; }
    private bool _abandoned;
    private bool _settled;
    private readonly PackedScene _scene = GD.Load<PackedScene>("res://Scenes/Environment/Crypt.tscn");
    private Crypt _crypt = null!;
    internal bool DebugVisible => _arena.DebugVisible;
    private readonly Label _unlockNotice = new()
    {
        Position = new(380,112), Size = new(520,32), Visible = false,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };
    private double _noticeTime;
    private EnemyArena _arena = null!;
    public SurvivalRun Run { get; private set; } = null!;
    private readonly Label _hud = new();
    private readonly Label _clock = new() { Position = new(270,18), Size = new(136,24), HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ColorRect _shade = new() { Color = new Color("090b1855") };
    private readonly VBoxContainer _menu = new();
    private readonly RichTextLabel _inspect = new() { BbcodeEnabled=true, CustomMinimumSize=new(680,430) };
    private readonly Label _zone = new() { Position=new(29,17) };
    private RunState? _shown;
    private ulong _unlock;
    private double _refresh;
    private double _combatTail;

    public override void _Ready()
    {
        ProcessPhysicsPriority = 100;
        if (Game==null && DisplayServer.GetName()!="headless")
        {
            AddChild(new Sound());
            Sound.SetVolumes([4,2,2,4,4,4,3],8);
        }
        var ui = new CanvasLayer { Layer = 10 };
        AddChild(ui);
        _unlockNotice.AddThemeStyleboxOverride("normal",Art.Frame(Ui.Ink,Ui.Brass));
        _unlockNotice.AddThemeColorOverride("font_color",new(Ui.Jade));
        ui.AddChild(_unlockNotice);
        var bar = new PanelContainer { Position = new(16, 48), CustomMinimumSize = new(392, 52) };
        var header=new Panel { Position=new(16,12),Size=new(392,36),MouseFilter=Control.MouseFilterEnum.Ignore };
        header.AddThemeStyleboxOverride("panel",Art.Frame("111720f2",Ui.Edge));
        ui.AddChild(header);
        _zone.VisibilityChanged+=()=>header.Visible=_zone.Visible;
        _zone.AddThemeFontSizeOverride("font_size",18);
        _zone.AddThemeColorOverride("font_color",new(Ui.Brass));
        _zone.AddThemeColorOverride("font_outline_color",Colors.Black);
        _zone.AddThemeConstantOverride("outline_size",4);
        ui.AddChild(_zone);
        var journal=Art.Frame("10141de3",Ui.Edge);
        journal.SetContentMarginAll(10);
        bar.AddThemeStyleboxOverride("panel",journal);
        ui.AddChild(bar);
        _clock.AddThemeStyleboxOverride("normal",new StyleBoxEmpty());
        _clock.AddThemeColorOverride("font_color",new(Ui.Brass));
        _clock.AddThemeFontSizeOverride("font_size",13);
        ui.AddChild(_clock);
        _shade.Theme = Ui.Theme;
        bar.AddChild(_hud);
        _hud.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _hud.AddThemeFontSizeOverride("font_size",15);
        var details = new PanelContainer { Position = new(285, 112), CustomMinimumSize = new(710, 44), Visible = false };
        var ledger=Art.Frame("101720fa",Ui.Brass);
        ledger.SetContentMarginAll(14);
        details.AddThemeStyleboxOverride("panel",ledger);
        _inspect.Theme=Ui.Theme;
        ui.AddChild(details);
        details.AddChild(_inspect);
        _inspect.AddThemeFontSizeOverride("normal_font_size", 16);
        ui.AddChild(_shade);
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var center = new CenterContainer();
        _shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var popup = new PanelContainer();
        var edge = Art.Frame(Ui.Ink,Ui.Brass);
        edge.SetContentMarginAll(18);
        popup.AddThemeStyleboxOverride("panel",edge);
        center.AddChild(popup);
        popup.AddChild(_menu);
        _menu.AddThemeConstantOverride("separation", 12);
        // Standalone scene only. These arguments never open an account or write a save.
        if (Game==null && OS.IsDebugBuild())
        {
            var args=OS.GetCmdlineUserArgs();
            if (args.Contains("--showcase"))
            {
                _showcase=true;
                GameShell.Veil=1;
                Region=Province.All.FirstOrDefault(p=>p.Id==Option("--region=")) ?? Province.Crypt;
                NewRun(true,DungeonType.Exploration,83);
                WelcomeParty();
                return;
            }
            string? Option(string prefix)=>args.FirstOrDefault(s=>s.StartsWith(prefix,StringComparison.Ordinal))?[prefix.Length..];
            if (Enum.TryParse<DungeonType>(Option("--route="),true,out var route) && Enum.IsDefined(route))
            {
                Region=Province.All.FirstOrDefault(p=>p.Id==Option("--region=")) ?? Province.Crypt;
                int seed=int.TryParse(Option("--seed="),out int specified) ? specified : Random.Shared.Next();
                if (int.TryParse(Option("--tier="),out int tier) && tier>=1 && tier<=Endgame.Last)
                {
                    Challenge=new Contract(Region.Id,route,tier,seed).Roll(seed);
                    if (Option("--mods=") is {} list)
                    {
                        var forced=Challenge with { Mods=list.Split(',') };
                        if (forced.Compatible()) Challenge=forced;
                    }
                    GD.Print($"{Challenge.Label} risk {Challenge.Risk} drops +{Challenge.Bonus}% {string.Join(",",Challenge.Mods)}");
                }
                NewRun(true,route,seed);
                return;
            }
        }
        NewRun(Game != null, Format);
    }

    public void NewRun(bool start, DungeonType type = DungeonType.Survival, int? seed = null)
    {
        if (_trip is { Result: null } || (Game != null && _crypt != null)) return;
        if (!start || Challenge==null || Challenge.Format!=type || Challenge.Region!=Region.Id) Challenge=null;
        _teleport = 0;
        if (_crypt != null)
        {
            Run.Complete();
            RemoveChild(_crypt);
            _crypt.QueueFree();
        }
        _crypt = _scene.Instantiate<Crypt>();
        _crypt.ProcessMode = ProcessModeEnum.Pausable;
        _crypt.Region=Region;
        _crypt.Siege=type==DungeonType.Siege;
        int actualSeed = seed ?? (FixedSeed == 0 ? Random.Shared.Next() : FixedSeed);
        _crypt.DecorSeed=actualSeed;
        _combatTail=0;
        var enemies = _crypt.GetNode<EnemyArena>("Enemies");
        Guid? runId = null;
        var player = _crypt.GetNode<Player>("Player");
        if (_showcase) player.Gear=ShowcaseGear();
        if (Game != null)
        {
            runId = Guid.NewGuid();
            player.Gear = Game.Account.Begin(runId.Value);
            if (Hard && type is DungeonType.Survival or DungeonType.Delve or DungeonType.Siege) enemies.AttackDamage *= 2;
        }
        var definition = DungeonDefinition.Create(enemies.BaseEnemy(), type) with
        {
            Contract=Challenge, Region=Region, Difficulty = Hard ? 2 : 1,
            ShortSurvival = start && type == DungeonType.Survival && ShortSurvival
        };
        definition=Factions.Bind(definition);
        if (Challenge?.Trial is {} trial) definition=trial.Bind(definition);
        if (definition.Layout is { } config)
        {
            _crypt.Bounds.Layout = DungeonLayout.Generate(config, actualSeed);
            _crypt.GetNode<Player>("Player").Position = Vector2.Zero;
        }
        AddChild(_crypt);
        _arena = enemies;
        _crypt.AddChild(new RunPortals { Mode=this });
        if (Game != null && definition.Layout==null) Vault.Begin(player.Gear, definition.Exit.SecureSlots);
        _arena.PrepareRun(actualSeed, definition, Vault, runId);
        _trip = _arena.Expedition;
        Run = _arena.Run!;
        Run.ChoiceCount = Math.Clamp(ChoiceCount, 1, 6);
        Run.BaseXp = Math.Max(1, InitialXp);
        Run.Growth = Math.Max(1, XpGrowth);
        Run.Acceleration = Math.Max(0, XpAcceleration);
        float baseRadius=_arena.Loot.Radius;
        void UpdatePickup(GearBonuses gear)
        {
            Run.Drops.Radius = Math.Max(0, PickupRadius)+Skills.PickupBonus;
            _arena.Loot.Radius = baseRadius+Skills.PickupBonus;
        }
        UpdatePickup(player.Body.Gear);
        player.Gear.Changed+=UpdatePickup;
        Run.Drops.Attraction = Math.Max(0, AttractionRadius);
        if (start) Run.Start();
        _inspect.GetParent<Control>().Hide();
        _shown = null;
        _unlock = 0;
        Refresh();
    }

    public override void _PhysicsProcess(double delta)
    {
        if ((_settled || _trip?.Result != null) && _shown == Run.State) return;
        if (_unlockNotice.Visible && !GetTree().Paused && (_noticeTime -= delta) <= 0)
            _unlockNotice.Hide();
        _refresh -= delta;
        if (_shown != Run.State || _refresh <= 0) Refresh();
    }

    private static string Clock(double seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

    private string Summary()
    {
        var upgrades = Run.Upgrades;
        var lines = upgrades.History.Distinct().Select(u => $"{u.Name} ×{upgrades.Stacks(u)}");
        return $"Seed {Run.Seed}   •   {upgrades.History.Count} upgrades\n" +
            string.Join("\n", lines.Chunk(2).Select(pair => string.Join("    ", pair)));
    }

    private void Refresh()
    {
        _refresh = .15;
        if (Run.State!=RunState.Preparing)
        {
            int count=_arena.Simulation.Count;
            double now=Time.GetTicksMsec()*.001;
            if (count>=5) _combatTail=now+3;
            else if (count>0)
            {
                var position=Actor.Position;
                foreach (var enemy in _arena.Simulation.Active)
                    if (position.DistanceSquaredTo(enemy.Position)<300*300) { _combatTail=now+3; break; }
            }
            Sound.Scene(Run.State==RunState.Defeat ? Score.Defeat :
                Run.State==RunState.Victory || _trip?.Progress>0 ? Score.Escape :
                _arena.BossLive ? Run.CurrentPlan?.Trial!=null ? Score.Pinnacle : Score.King :
                count>=100 || _trip?.Pressure>=4 ? Score.Pressure :
                now<_combatTail ? Score.Horde : Score.Vault);
        }
        var director = Run.Director;
        string objective = director.FinalPhase ? director.Slain ? "Ruler slain" :
            _arena.Simulation.TryGet(director.GuardianId, out var king) ? $"{Region.Sovereign} HP {king.Body.Health}" : "Kill the ruler"
            : "Survive";
        _clock.Text = $"{Clock(director.Elapsed)}   /   {Clock(director.Duration)}";
        string stage=Run.Definition.Type switch
        {
            DungeonType.Siege=>$"Wave {director.Index+1}/3   •   Bell {Run.Bell}/450",
            DungeonType.Delve=>$"Depth {Run.Depth}   •   Exit at {((Run.Depth-1)/Run.Definition.LandingInterval+1)*Run.Definition.LandingInterval}",
            _=>$"Wave {director.Index+1}   {director.Current.Name}"
        };
        if (Run.Definition.Type==DungeonType.Siege && !director.FinalPhase) objective="Protect the bell";
        if (Run.CurrentPlan?.Endless==true) stage=$"Abyssal round {Run.Depth}";
        if (Run.Definition.Type==DungeonType.Delve) objective="Survive until the portals open";
        if (Run.AtLanding) objective="Blue portal • Descend"+(Run.CanBank ? "   •   Gold portal • Extract" : "");
        string difficulty=Run.CurrentPlan is {} plan ? $"Tier {plan.Tier}" : Hard ? "Veteran" : ShortSurvival ? "Easy" : "Standard";
        _zone.Text=Region.Name;
        _hud.Modulate=new Color("d2c7b2");
        _hud.Text = $"{Run.Definition.Type}   •   {difficulty}   •   {stage}\n{objective}     •     {Run.Kills} slain";
        if (_trip != null) ExpeditionHud(_trip);
        if (_trip!=null) _hud.Text=difficulty+"  •  "+_hud.Text;
        if (Run.State==RunState.Active && _arena.EntryRemaining>0)
            _clock.Text=$"Move or wait {Math.Ceiling(_arena.EntryRemaining)}s";
        if (_arena.DebugVisible) _inspect.GetParent<Control>().Hide();
        if (_inspect.GetParent<Control>().Visible)
        {
            var upgrades=Run.Upgrades;
            string Heading(string title) => $"\n[color=#e2bd80]◆   {title}[/color]\n";
            string report=$"Run Level {Run.Level}    •    {Region.Name}    •    Seed {Run.Seed}    •    Tab to close\n";
            foreach (var group in upgrades.History.Distinct().GroupBy(item=>item.Category))
            {
                report+=Heading(group.Key==UpgradeCategory.Stat ? "Character" : group.Key==UpgradeCategory.Skill ? "Skills" : "Weapon");
                foreach (var item in group)
                    report+=$"[color=#{ItemCatalog.Qualities[(int)item.Rarity].Color}]{item.Name} ×{upgrades.Stacks(item)}   •   {item.Rarity}[/color]    {upgrades.Describe(item)} per rank\n";
            }
            if (Run.CurrentPlan is {} contract)
                foreach (var group in contract.Active.GroupBy(m=>m.Group=="player" ? "Restrictions" : "Dungeon Modifiers"))
                    report+=Heading(group.Key)+string.Join("\n",group.Select(m=>m.Name+"    "+m.Description))+"\n";
            report+=Heading("Skill Synergies")+string.Join("\n\n",upgrades.Links.OrderByDescending(link=>upgrades.Progress(link)/(float)link.Needed).Select(upgrades.Explain));
            if (_inspect.Text!=report) _inspect.Text=report;
        }
        bool live=Run.State==RunState.Active && !GetTree().Paused;
        if (_zone.Visible!=live) _zone.Visible=_clock.Visible=_hud.GetParent<Control>().Visible=live;
        if (_shown == Run.State) return;
        _shown = Run.State;
        if (Run.State==RunState.Victory) Sound.Play(Cue.Victory);
        if (Run.State!=RunState.Active) Game?.ClosePicker();
        if (Run.State is RunState.Defeat or RunState.Victory) Skills.Clear();
        GetTree().Paused = Run.State != RunState.Active;
        _shade.Visible = GetTree().Paused;
        foreach (var child in _menu.GetChildren())
        {
            _menu.RemoveChild(child);
            child.QueueFree();
        }
        _zone.Visible = _clock.Visible = _hud.GetParent<Control>().Visible = !_shade.Visible;
        if (!_shade.Visible) return;
        _inspect.GetParent<Control>().Hide();
        bool resultScreen=Run.State is RunState.Defeat or RunState.Victory;
        _menu.AddThemeConstantOverride("separation",resultScreen ? 6 : 12);
        if (Run.State == RunState.Defeat && !_abandoned && Game==null)
        {
            // The world has already stopped. Let the result screen own the final pose.
            var portrait = new TextureRect
            {
                Texture = new AtlasTexture { Atlas = Art.Heroes, Region = Art.HeroFrame(Actor.Gear.Character?.Class) },
                CustomMinimumSize = new(64,80), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                StretchMode = TextureRect.StretchModeEnum.Scale, PivotOffset = new(32,55)
            };
            _menu.AddChild(portrait);
            var fall = portrait.CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
            fall.TweenProperty(portrait,"rotation",1.45f,.35);
        }
        if (Run.State == RunState.Preparing)
        {
            Selection();
        }
        else if (Run.State == RunState.UpgradeSelection)
        {
            Text($"Level {Run.Level}    /    Choose an upgrade", 26);
            Text($"{Run.Pending} {(Run.Pending == 1 ? "choice" : "choices")} remaining    •    Click or press a number", 17);
            Cards();
        }
        else if (_trip != null) Results(_trip);
        else if (Game != null)
        {
            var reason = _abandoned ? ExitReason.Abandoned :
                Run.State == RunState.Victory ? Run.CanBank ? ExitReason.Extracted : ExitReason.Completed : ExitReason.Death;
            var result = Vault.Finish(Run.Id, _crypt.GetNode<Player>("Player").Gear, reason)!;
            _crypt.ProcessMode=ProcessModeEnum.Disabled;
            foreach (var node in _arena.GetChildren())
                if (node is CanvasLayer layer && layer.Layer != BattleHud.HudLayer) layer.Hide();
            _hud.Text = "";
            _inspect.GetParent<Control>().Hide();
            Text(reason.ToString().ToUpperInvariant(), 32);
            Text($"{Region.Name}   /   {Run.Definition.Name}   •   Seed {Run.Seed}",17);
            Text($"{Clock(Run.PreviousTime+director.Elapsed)}   •   {Run.Kills} kills   •   Run level {Run.Level}", 18);
            Text($"{Region.Sovereign}   ×{Run.RulersSlain}   •   "+(Run.Definition.Type==DungeonType.Delve ?
                $"{Run.FloorsCleared} floors cleared" : Run.Definition.Type==DungeonType.Siege ? $"Bell {Run.Bell}/450" : $"Phase {director.Index+1}"),16);
            RewardColumns(result);
            Commit(result);
        }
        else
        {
            Text(Run.State == RunState.Victory ? "VICTORY" : "DEFEAT", 34);
            Text($"{Clock(director.Elapsed)} survived    •    {Run.Kills} {(Run.Kills == 1 ? "kill" : "kills")}    •    Level {Run.Level}    •    {_arena.Combat.Dealt} damage", 18);
            Text(Summary(), 16);
            Button("Esc    Dungeon selection", () => NewRun(false));
            Button("Enter    Start Another Run", () => NewRun(true));
            Button("Y    Open training sandbox", Sandbox);
        }
    }

    private void RewardColumns(RewardResult result)
    {
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation",Ui.Gap);
        _menu.AddChild(columns);
        void Column(string title,System.Collections.Generic.IReadOnlyList<Item> items,string tint,string balance,bool showStock=false)
        {
            var panel = new PanelContainer { CustomMinimumSize = new(256,146) };
            var frame = Art.Frame(Ui.Ink,tint);
            frame.SetContentMarginAll(Ui.Gap);
            panel.AddThemeStyleboxOverride("panel",frame);
            columns.AddChild(panel);
            var content = new VBoxContainer();
            panel.AddChild(content);
            content.AddChild(new Label { Text = $"{title}   •   {items.Count}", Modulate = new(tint) });
            content.AddChild(new Label { Text = balance });
            var scroll = new ScrollContainer { CustomMinimumSize = new(230,74) };
            content.AddChild(scroll);
            var list = new VBoxContainer();
            scroll.AddChild(list);
            if (showStock)
                foreach (var (tier,count) in result.StockFinds)
                    list.AddChild(new Label { Text=$"{Loadout.Materials[tier]}   ×{count}",Modulate=new(Ui.Brass) });
            foreach (var item in items)
                list.AddChild(new Label { Text = (item.Id == result.MerchantPrize ? "Claim at Merchant\n" : "") + $"{item.Quality}   {item.Definition.Name}", Modulate = LootView.Tint(item) });
        }
        Column("Retained",result.Extracted,Ui.Jade,$"{result.Gold} gold   {result.Iron} iron",result.Retained);
        Column("Protected",result.Protected,Ui.Brass,"Secure slots");
        Column("Lost",result.Lost,"e59085",$"{result.LostGold} gold   {result.LostIron} iron",!result.Retained);
    }

    private void Commit(RewardResult result)
    {
        if (_settled || Game == null) return;
        _settled = true;
        int before = Game.Account.Hero.Level;
        var hero = Game.Account.Hero;
        int guardiansBefore=hero.GuardianKills.Count;
        int masteryBefore=hero.Mastery.Experience;
        int previous=hero.Journey.Open(Run.Definition.Type);
        int xp = Game.Account.Commit(result,Run.Kills,Hard || Challenge!=null,Run,_trip);
        if (xp < 0) { Text("Invalid result. Original save preserved.",16); return; }
        if (Run.CurrentPlan is {} contract)
        {
            int open=hero.Journey.Open(contract.Format);
            string record=contract.Format switch
            {
                DungeonType.Delve=>$"Best depth {hero.Journey.Depth}",
                DungeonType.Survival=>$"Best {Clock(hero.Journey.Seconds)}",
                _=>$"Rulers {Run.RulersSlain}"
            };
            string court=contract.Ruler(Region);
            Text($"{contract.Label}   /   "+string.Join(" · ",contract.Active.Select(m=>m.Name))+
                $"   •   {court} seals {hero.Journey.Seals.GetValueOrDefault(court)}/{Journey.SealCost}"+
                (_trip?.BankedReagent(result)==true ? $"   •   +1 {Loadout.Materials[Loadout.CatalystTier]}" : ""),14);
            Text($"+{hero.Mastery.Experience-masteryBefore} mastery XP   •   Account {Game.Account.World.Renown}/900   •   {record}   •   "+
                (open>previous ? $"Unlocked T{open}" : $"Open T{open}"),14);
        }
        if (result.Reason is ExitReason.Completed or ExitReason.Extracted)
        {
            var learned = SkillCatalog.All.Where(s => !hero.Unlocked.Contains(s.Id))
                .OrderByDescending(s => Hero.UnlockAt(s.Id)).Take(_arena.Loot.Tomes).ToArray();
            foreach (var skill in learned) hero.Unlocked.Add(skill.Id);
            if (learned.Length > 0) Text("Permanently Learned   •   "+string.Join(", ",learned.Select(s=>s.Name)),15);
        }
        int firstKills=hero.GuardianKills.Count-guardiansBefore;
        if (firstKills>0) Text($"First guardian kills   •   +{firstKills} class point{(firstKills==1 ? "" : "s")}",16);
        Text($"{Run.TotalExperience:N0} run XP   →   +{xp:N0} permanent XP    •    {hero.Name}    Level {hero.Level}", 18);
        if (before < hero.Class.PrimaryLevel && hero.Level >= hero.Class.PrimaryLevel)
            Text("Primary specialization unlocked in Haven!",17);
        else if (before < hero.Class.SecondaryLevel && hero.Level >= hero.Class.SecondaryLevel)
            Text("Secondary specialization unlocked in Haven!",17);
        Text(Game.Save() ? "Saved" : "Save failed. Return to hub to retry.", 16);
        Button("Enter    Return to Hub", Game.Return);
    }

    private void Text(string text, int size)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        if ((Run.State is RunState.Defeat or RunState.Victory) && ThemeDB.FallbackFont.GetStringSize(text,fontSize:size).X>790)
        {
            label.CustomMinimumSize=new(790,0);
            label.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        }
        label.AddThemeFontSizeOverride("font_size", size);
        if (size >= 28) label.Modulate = new(Ui.Brass);
        _menu.AddChild(label);
    }

    private void Button(string text, Action action, int glyph = -1)
    {
        var button = new Button { Text = text, CustomMinimumSize = new(650, 48), FocusMode = Control.FocusModeEnum.None };
        Art.Dress(button, icon: glyph >= 0 ? Art.Icon(glyph) : null);
        button.Pressed += () => Sound.Play(Cue.Click);
        button.Pressed += () => Callable.From(action).CallDeferred();
        _menu.AddChild(button);
    }

    private void Start()
    {
        Run.Start();
        Refresh();
    }

    private void Sandbox()
    {
        Run.Complete();
        GetTree().Paused = false;
        GetTree().ChangeSceneToPacked(_scene);
    }

    private void Select(System.Collections.Generic.IReadOnlyList<Upgrade> offer, int index)
    {
        if (Time.GetTicksMsec() < _unlock || (uint)index >= offer.Count) return;
        var upgrades = Run.Upgrades;
        var pending = upgrades.Links.Where(rule => upgrades.Progress(rule) < rule.Needed).ToArray();
        if (!Run.Choose(offer, index)) return;
        var unlocked = pending.Where(rule => upgrades.Progress(rule) == rule.Needed).Select(rule => rule.Name);
        string names = string.Join("  •  ", unlocked);
        if (names.Length > 0)
        {
            _unlockNotice.Text = "Activated   /   " + names;
            _unlockNotice.Show();
            _noticeTime = 2;
        }
        _unlock = Time.GetTicksMsec() + 250;
        Sound.Play(Cue.Click);
        _shown = null;
        Refresh();
    }

    internal SkillSystem Skills => _arena.Skills;
    internal Exploration? Trip => _trip;
    internal Player Actor => _crypt.GetNode<Player>("Player");

    internal void Abandon()
    {
        if (_trip != null) _trip.Abandon();
        else { _abandoned = true; Run.Finish(false); }
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (Game != null)
        {
            if (_settled)
            {
                if (key.Keycode is Key.Enter or Key.Escape) Callable.From(Game.Return).CallDeferred();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (Run.State == RunState.Active && GameShell.Shortcut(key,"passives")) return;
            if (key.Keycode == Key.N && Run.State == RunState.Active && !GetTree().Paused)
            {
                if (key.ShiftPressed)
                {
                    Game.ConfirmAbandon();
                }
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        if (Run.State == RunState.Preparing && GetViewport().GuiGetFocusOwner() is LineEdit field)
        {
            if (key.Keycode != Key.D) return;
            field.ReleaseFocus();
        }
        if (Run.State == RunState.Active && GetTree().Paused) return;
        if (Game != null && (!OS.IsDebugBuild() || !_arena.DebugVisible || !OS.GetCmdlineUserArgs().Contains("--playtest")) && Run.State == RunState.Active &&
            (key.Keycode is Key.O or Key.Equal or Key.Bracketright or Key.Bracketleft or Key.Semicolon
                or Key.Comma or Key.End or Key.Backslash or Key.H or Key.M or Key.P or Key.G
                or Key.Key1 or Key.Key2 or Key.Key3 or Key.Key4 or Key.Key5 || (key.Keycode is Key.I or Key.C && key.ShiftPressed)))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Run.State==RunState.Active && GameShell.Shortcut(key,"interact"))
        {
            var player = _crypt.GetNode<Player>("Player");
            if (player.Body.Dead) return;
            if (Run.AtLanding && RunPortals.Near(player.Position,RunPortals.Down)) _arena.Descend();
            else if (Run.CanBank && RunPortals.Near(player.Position,RunPortals.Exit))
            {
                void Leave() { if (Run.CanBank && Run.State==RunState.Active) Run.Finish(true); }
                if (Game!=null) Game.ConfirmExit(Leave); else Leave();
            }
            else if (_trip is { CanInteract:true } trip)
            {
                if (trip.CanExit && Game!=null) Game.ConfirmExit(trip.Request);
                else trip.Request();
            }
            else return;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_trip != null && ExpeditionInput(key, _trip))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Run.State == RunState.UpgradeSelection)
            Select(Run.Choices, (int)key.Keycode - (int)Key.Key1);
        else if (key.Keycode == Key.N) NewRun(true);
        else if (Run.State != RunState.Active)
        {
            if (key.Keycode == Key.D) Explore(_selectedSeed);
            else if (key.Keycode == Key.Escape) NewRun(false);
            else if (key.Keycode == Key.Y) Sandbox();
            else if (key.Keycode == Key.Enter)
            {
                if (Run.State == RunState.Preparing) Start();
                else NewRun(true);
            }
        }
        else
        {
            if (key.Keycode is Key.O or Key.Equal or Key.Bracketright or Key.Backslash or Key.End) Run.Assisted=true;
            switch (key.Keycode)
            {
                case Key.O: Run.Grant(100); break;
                case Key.Equal: Run.Grant(Run.Required - Run.Experience); break;
                case Key.Bracketright: Run.Director.Skip(); break;
                case Key.Backslash:
                    if (_arena.Simulation.TryGet(Run.Director.GuardianId, out var guardian))
                        _arena.Combat.Strike(guardian, new Damage(0, DamageType.Physical, guardian.Body.Maximum, 0, 1), Vector2.Zero);
                    break;
                case Key.End: Run.Finish(false); break;
                case Key.Tab:
                    if (_arena.DebugVisible) return;
                    var panel = _inspect.GetParent<Control>();
                    panel.Visible = !panel.Visible;
                    break;
                default: return;
            }
            Refresh();
        }
        GetViewport().SetInputAsHandled();
    }
}
