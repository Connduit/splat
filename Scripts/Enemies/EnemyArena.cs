using Godot;
using System.Collections.Generic;
using System.Diagnostics;

public partial class EnemyArena : Node2D
{
    [Export] public int ActiveLimit { get; set; } = 1000;
    [Export] public float Speed { get; set; } = 90;
    [Export] public int MaxHealth { get; set; } = 30;
    [Export] public int SpawnCount { get; set; } = 10;
    [Export] public float SpawnInterval { get; set; } = 1;
    [Export] public float Spacing { get; set; } = 24;
    [Export] public float SeparationStrength { get; set; } = 18;

    [Export] public int AttackDamage { get; set; } = 5;
    [Export] public float AttackRange { get; set; } = 38;
    [Export] public float AttackRate { get; set; } = 1;
    [Export] public float FeedbackSeconds { get; set; } = .38f;
    public WorldLoot Loot { get; private set; } = new(System.Random.Shared.Next());
    public SurvivalRun? Run { get; private set; }
    private Weapon? _original, _enhanced;
    private int _upgradeCount = -1;

    public double EntryRemaining { get; private set; }
    private Vector2 _entryPosition;
    private void BeginEntry()
    {
        _entryPosition=_player.Position;
        EntryRemaining=15;
        // Place the opening wave without advancing the encounter clock.
        var run=Run!;
        Simulation.StartTraits(unchecked(run.Seed+run.FloorsCleared*7919),
            run.Definition.Region.Level+(run.CurrentPlan?.LevelBonus ?? 0)+run.FloorsCleared*2);
        if (Expedition == null) run.Director.Step(0, Simulation, Spawner, _entryPosition);
    }

    public Exploration? Expedition { get; private set; }
    public void PrepareRun(int seed, DungeonDefinition? definition = null, SessionVault? vault = null, System.Guid? runId = null)
    {
        Spawner.Seed(seed);
        Loot = new(seed ^ 0x2849) { Filter=_player.Gear.Character?.Filter };
        _player.Gear.Level = _player.Gear.Character?.Level ?? 1;
        Skills.Training = false;
        var slots = Skills.Slots;
        for (int i = 0; i < slots.Count; i++)
            if (_player.Gear.Character == null && slots[i]?.Definition != SkillCatalog.Fireball && slots[i]?.Definition != SkillCatalog.Lightning)
                slots.Equip(i, null);
        Run = new(seed, _player.Body, slots, Hollow, definition, runId);
        _player.Body.Records=Run.Tally;
        _field.QueueRedraw();
        Sound.Climate(Run.Definition.Region);
        Simulation.Siege=Run.Definition.Type==DungeonType.Siege;
        _bell.QueueRedraw();
        Spawner.AssaultRoutes=Simulation.Siege ? [new(-840,0),new(840,0),new(0,435),new(0,-435)] : [];
        Run.ExperienceCollected += () => Sound.Play(Cue.Experience);
        Run.Leveled += () =>
        {
            Skills.RefillOnLevel();
            Sound.Play(Cue.Level);
            _feedback.Ring(_player.Position, 75, Colors.Gold);
        };
        Loot.Collected += () =>
        {
            Sound.Play(Cue.Pickup);
            _feedback.Ring(_player.Position,18,Colors.Wheat);
        };
        Run.Upgrades.Gear = _player.Gear;
        Skills.Build = Run.Upgrades;
        Loot.Region=Run.Definition.Region;
        Simulation.Challenge=Loot.Challenge=_player.Body.Challenge=Run.Definition.Contract;
        Loot.Tables[EnemyRank.Common] = Run.Definition.Rewards;
        if (Run.Definition.ShortSurvival)
        {
            foreach (var rank in new[] { EnemyRank.Common, EnemyRank.Runner })
                Loot.Tables[rank] = Loot.Tables[rank] with { Weights = [640, 280, 55, 19, 5, 1] };
            Loot.Tables[EnemyRank.Elite] = Loot.Tables[EnemyRank.Elite] with { Weights = [260, 470, 200, 55, 14, 1] };
            Loot.Tables[EnemyRank.Guardian] = Run.Director.Guardian.Boss!.Reward;
        }
        if (GetParent<Crypt>().Bounds.Layout is { } map)
        {
            Expedition = new(map, this, _player, vault!);
            Combat.Summoned += Expedition.TrackGuard;
            var layer = new CanvasLayer();
            AddChild(layer);
            layer.AddChild(new DungeonMap { Run = Expedition, Player = _player, Position = new(1144, 98) });
        }
        AddChild(new PickupView { Drops = Run.Drops, ZIndex = Depth.Pickup });
        BeginEntry();
    }

    internal Weapon Equipped()
    {
        var weapon = _player.Gear.Main;
        if (Run == null) return weapon;
        var upgrades = Run.Upgrades;
        if (_original != weapon || _upgradeCount != upgrades.History.Count)
        {
            _original = weapon;
            _upgradeCount = upgrades.History.Count;
            _enhanced = weapon with
            {
                MinDamage = weapon.MinDamage + (int)upgrades.WeaponDamage,
                MaxDamage = weapon.MaxDamage + (int)upgrades.WeaponDamage,
                Rate = weapon.Rate * (1 + upgrades.WeaponRate),
                Range = weapon.Range * (1 + upgrades.WeaponRange),
                Lifetime = weapon.Lifetime * (1 + upgrades.WeaponRange)
            };
        }
        return _enhanced!;
    }

    public SkillSystem Skills { get; private set; } = null!;
    public CombatSystem Combat { get; private set; } = null!;
    public EnemySimulation Simulation { get; private set; } = null!;
    public EnemySpawner Spawner { get; private set; } = null!;
    public EnemyDefinition Hollow { get; private set; } = null!;
    public double SimulationMs { get; private set; }
    public bool Paused { get; private set; }
    private Player _player = null!;
    private readonly List<HollowView> _views = new();
    private CombatView _feedback = null!;
    internal bool BossLive => _boss.Visible;
    private int _lastPhase = -1;
    private readonly ProgressBar _bar = new() { Position = new(0,34), Size = new(400,7), ShowPercentage = false };
    private readonly CanvasLayer _debug = new() { Visible = false, Layer = 3 };
    private readonly PanelContainer _metrics = new() { Position = new(12,194) };
    public bool DebugVisible => _debug.Visible;
    private readonly Label _boss = new() { Position = new(440,14), Size = new(400,40),
        HorizontalAlignment = HorizontalAlignment.Center, Visible = false };
    private readonly Label _stats = new();
    private bool _grid;
    private double _elapsed;
    private int _frames;
    private int _visibleCount;

    public EnemyDefinition BaseEnemy() => new("Hollow", Speed, MaxHealth, AttackDamage, AttackRange, AttackRate);

    public override void _Ready()
    {
        var crypt = GetParent<Crypt>();

        _player = crypt.GetNode<Player>("Player");
        Simulation = new(ActiveLimit, crypt.Bounds) { Spacing = Spacing, SeparationStrength = SeparationStrength };
        Spawner = new(Simulation) { Batch = SpawnCount, Interval = SpawnInterval };
        Hollow = BaseEnemy();
        Combat = new(Simulation, crypt.Bounds, _player.Body);
        Combat.Attacked += () => Sound.Play(Relic.For(Equipped().Id).Grip switch
        {
            Grip.Draw or Grip.Shoot=>Cue.Bow, Grip.Staff or Grip.Flick=>Cue.Staff,
            Grip.Crush or Grip.Sweep=>Cue.Heavy, Grip.Chop=>Cue.Axe,
            Grip.Stab or Grip.Thrust=>Cue.Dagger, _=>Cue.Attack
        });
        var feedback = new CombatView { Duration = FeedbackSeconds };
        _feedback = feedback;
        _bell.Draw+=DrawBell;
        AddChild(_bell);
        _field.Draw+=DrawField;
        AddChild(_field);
        feedback.Bind(Combat);
        AddChild(feedback);
        YSortEnabled = true;
        var hud = new CanvasLayer();
        AddChild(hud);
        Skills = new(Simulation, Combat, _player.Body, _player.Gear.Character?.CreateSlots());
        _player.GetNode<Adventurer>("Adventurer").Bind(Combat, Skills);
        _player.Gear.Level = _player.Gear.Character?.Level ?? 20;
        void UpdateGear(GearBonuses gear)
        {
            _player.Body.SetGear(gear);
            Skills.RefreshPools();
            Skills.Resource.Resize(Skills.Rule.Maximum(gear[GearStat.Mana]));
        }
        _player.Gear.Changed += UpdateGear;
        if (_player.Gear.Character != null)
        {
            UpdateGear(_player.Gear.Bonuses());
            _player.Body.Restore();
            Skills.Configure(_player.Gear);
        }
        Combat.HitResolved += (hit, _) =>
        {
            Run?.Observe(hit,Simulation);
            if (hit.Target == 0 && _player.Gear.Worn(GearSlot.Off)?.Definition.Category == ItemCategory.Shield)
                feedback.Ring(_player.Position, 30, Colors.PowderBlue);
            if (!hit.Killed || !Simulation.TryGet(hit.Target, out var enemy)) return;
            feedback.Fall(enemy);
            if (enemy.Type.Boss != null) feedback.Ring(enemy.Position, 150, Colors.Gold);
            Run?.Kill(enemy);
            Expedition?.Killed(enemy);
            Loot.Reward(enemy.Type.Rank, enemy.Position, Run?.Level ?? 20, enemy.Type.Boss?.Reward,
                enemy.Type.Rank==EnemyRank.Guardian && Expedition == null && Run?.Definition.Type!=DungeonType.Delve && Run?.CurrentPlan?.Endless!=true && _player.Gear.InDungeon ? _player.Gear : null, enemy.Type.Name);
        };
        var hint = new Label { Position = new(16, 486) };
        BattleHud.Attach(this,_player,Skills,this);
        hint.AddThemeColorOverride("font_outline_color", Colors.Black);
        hint.AddThemeConstantOverride("outline_size", 3);
        hint.AddThemeFontSizeOverride("font_size",14);
        hud.AddChild(hint);
        hud.AddChild(_boss);
        _boss.AddChild(_bar);
        _bar.AddThemeStyleboxOverride("background", Art.Frame("160f20"));
        _bar.AddThemeStyleboxOverride("fill", Art.Frame("b33749", "ffd481"));
        _boss.AddThemeStyleboxOverride("normal", Art.Frame("21152eee"));
        AddChild(new ThreatView { Combat = Combat, Actor = _player });
        AddChild(new LootView { Arena = this, Player = _player, Hint = hint, ZIndex = Depth.Loot });
        AddChild(new InventoryView { Arena = this, Player = _player });
        Skills.Cast += (_,effect) =>
        {
            Sound.Play(effect.Kind switch
            {
                EffectKind.Step=>Cue.Dodge, EffectKind.Summon=>Cue.Summon, EffectKind.Shield=>Cue.Ward,
                EffectKind.Heal=>Cue.Heal, EffectKind.Chain=>Cue.Bolt,
                _=>effect.Type switch
                {
                    DamageType.Fire=>Cue.Fire, DamageType.Cold=>Cue.Ice,
                    DamageType.Lightning=>Cue.Bolt, DamageType.Poison=>Cue.Poison,
                    DamageType.Holy=>Cue.Holy, DamageType.Arcane=>Cue.Arcane,
                    DamageType.Shadow=>Cue.Shadow, DamageType.Physical=>Cue.Heavy, _=>Cue.Cast
                }
            });
        };
        Skills.Ring += feedback.Ring;
        Skills.Reposition += point => _player.Position = point;
        var skillView = new SkillView();
        AddChild(_debug);
        skillView.Bind(Skills, _debug);
        AddChild(skillView);
        var panel = _metrics;
        _debug.AddChild(panel);
        _stats.AddThemeFontSizeOverride("font_size",14);
        panel.AddChild(_stats);
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("101321e8"), ContentMarginLeft = 12, ContentMarginRight = 12,
            ContentMarginTop = 8, ContentMarginBottom = 8
        });
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (GameShell.Shortcut(key,"debug_hud") || (key.CtrlPressed && key.Keycode == Key.F))
        {
            _debug.Visible = !_debug.Visible;
            Combat.Meter=Skills.Resource.Meter=Skills.Triggers.Meter=Loot.Meter=_debug.Visible ? new CombatMeter() : null;
            if (Run!=null) Run.Meter=Combat.Meter;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_debug.Visible && key.CtrlPressed && key.Keycode is Key.Key1 or Key.Key2)
        {
            var panel = key.Keycode == Key.Key1 ? _metrics : _debug.GetChild<Control>(0);
            panel.Visible = !panel.Visible;
            GetViewport().SetInputAsHandled();
            return;
        }
        switch (key.Keycode)
        {
            case Key.Q: _player.Gear.Switch(Weapon.Sword); break;
            case Key.E: _player.Gear.Switch(Weapon.Bow); break;
            case Key.R: _player.Gear.Switch(Weapon.Staff); break;
            case Key.H: if (Run!=null) Run.Assisted=true; _player.Body.Restore(); break;
            case Key.N when Run == null:
                GetTree().ChangeSceneToFile("res://Scenes/Survival.tscn");
                break;
            case Key.C when key.ShiftPressed:
                if (Run!=null) Run.Assisted=true;
                Skills.Clear();
                Combat.Clear(Run == null);
                Spawner.Continuous = false;
                if (Expedition != null) Expedition.ClearEnemies();
                else Simulation.Clear();
                break;
            case Key.P: Paused = !Paused; break;
            case var _ when GameShell.Shortcut(key,"interact"): Loot.Pickup(_player.Position, _player.Gear); break;
            case Key.F when key.ShiftPressed && Run == null: Spawner.Continuous = !Spawner.Continuous; break;
            case Key.G:
                _grid = !_grid;
                QueueRedraw();
                break;
            default:
                int amount = key.Keycode switch
                {
                    Key.Key1 => 50, Key.Key2 => 100, Key.Key3 => 200,
                    Key.Key4 => 500, Key.Key5 => 1000, _ => 0
                };
                if (amount == 0) return;
                if (Run!=null) Run.Assisted=true;
                var unit=Run?.Definition.Pool[EnemyRank.Common] ?? Hollow;
                if (key.AltPressed && Run!=null)
                    unit=Factions.Modify(Run.Definition.Pool[EnemyRank.Elite] with { Boss=null,AttackRange=75,Preferred=0 },amount%Factions.Rolls);
                Spawner.Spawn(unit, _player.Position, amount);
                break;
        }
        GetViewport().SetInputAsHandled();
    }

    private readonly System.Collections.Generic.List<long> _siegeNear=new();

    public bool Descend()
    {
        if (Run is not { AtLanding:true,State:RunState.Active } run || _player.Body.Dead) return false;
        Simulation.Clear();
        Combat.Clear(false);
        Skills.Clear();
        run.Drops.Clear();
        Loot.Clear();
        run.Descend();
        Simulation.Challenge=Loot.Challenge=_player.Body.Challenge=run.CurrentPlan;
        Spawner.Seed(unchecked(run.Seed+run.FloorsCleared*7919));
        _player.Position=new(0,96);
        BeginEntry();
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Run != null && Run.State != RunState.Active) return;
        if (EntryRemaining>0)
        {
            if (_player.Position.IsEqualApprox(_entryPosition))
            {
                double wait=System.Math.Min(delta,EntryRemaining);
                EntryRemaining-=wait;
                delta-=wait;
                if (delta<=0) return;
            }
            EntryRemaining=0;
        }
        long start = Stopwatch.GetTimestamp();
        var target = _player.Position;
        if (!Paused)
        {
            if (Run == null) Spawner.Update(Hollow, target, (float)delta);
            else if (Expedition == null && !Run.AtLanding) Run.Director.Step((float)delta, Simulation, Spawner, target);
            Pulse((float)delta,target);
            Simulation.Step(target, (float)delta);
            if (Simulation.Siege)
            {
                Simulation.QueryRadius(Vector2.Zero,50,_siegeNear);
                foreach (long id in _siegeNear)
                    if (Simulation.TryGet(id,out var e) && Simulation.Raiding(e) && Simulation.ReadyToAttack(id))
                        { Run!.HitBell(e.Type.Damage); _bell.QueueRedraw(); }
            }
        }
        if (Run != null) Skills.RunBonuses = Run.Upgrades.Bonuses;
        Combat.Meter?.Tick(delta,Skills.Statuses.Count>0);
        bool basic=Skills.StepWithAttack(_player,(float)delta);
        target = _player.Position;
        Combat.Step(new(target, _player.Facing, basic), Equipped(), (float)delta, !Paused);
        Skills.Triggers.Flush((float)delta);
        if (Run!=null && _player.Gear.TryTonic(_player.Body))
        {
            _feedback.Ring(_player.Position,56,Colors.Aquamarine);
            Sound.Play(Cue.Pickup);
        }
        Loot.Reveal = Input.IsKeyPressed(Key.Alt);
        Loot.Sweep(target, _player.Gear);
        Expedition?.Step((float)delta);
        bool landing=Run?.AtLanding==true;
        Run?.AfterCombat(target, (float)delta);
        if (!landing && Run?.AtLanding==true && Run.Definition.Type!=DungeonType.Delve)
        {
            Simulation.Clear();
            Combat.Clear(false);
            Skills.Clear();
        }
        _player.Gear.Level = _player.Gear.Character?.Level ?? Run?.Level ?? 20;
        SimulationMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    public override void _Process(double delta)
    {
        int count = Simulation.Count;
        while (_views.Count < count)
        {
            var view = new HollowView { Texture = Art.Actors, Hframes = 4, Vframes = Sheets.Actors.Height/40, Offset = new(0,-14) };
            _views.Add(view);
            AddChild(view);
        }
        for (int i = count; i < _visibleCount; i++) _views[i].Hide();
        for (int i = _visibleCount; i < count; i++) _views[i].Show();
        bool hasBoss = false;
        int tick = (int)(Time.GetTicksMsec() / 85 % 1000000);
        for (int i = 0; i < count; i++)
        {
            ref readonly var enemy = ref Simulation.Active[i];
            _views[i].Position = enemy.Position;
            Pattern? tell = null;
            if (enemy.Type.Boss!=null && enemy.Windup>0)
                for (int w=0;w<Combat.Warnings.Count;w++)
                    if (Combat.Warnings[w].Owner==enemy.Id) tell=Combat.Warnings[w].Move;
            _views[i].Present(enemy,tick,tell,EntryRemaining>0);
            if (EntryRemaining<=0 && i==tick%count) Sound.Nearby(enemy,_player.Position);
            if (enemy.Type.Boss != null)
            {
                hasBoss = true;
                if (enemy.Phase != _lastPhase)
                {
                    Sound.Play(Cue.Boss);
                    _feedback.Ring(enemy.Position,120,Colors.Gold);
                }
                _lastPhase = enemy.Phase;
                _bar.MaxValue = enemy.Body.Maximum;
                _bar.Value = enemy.Body.Health;
                _boss.Text = $"{enemy.Type.Name}    •    Phase {enemy.Phase+1}    •    {enemy.Body.Health} / {enemy.Body.Maximum}";
            }
        }
        if (!hasBoss) _lastPhase=-1;
        _boss.Visible = hasBoss;
        _visibleCount = count;

        if (!_debug.Visible) return;
        _frames++;
        _elapsed += delta;
        if (_elapsed < .15) return;
        var body = _player.Body;
        var weapon = Equipped();
        string health = body.Dead && Run == null ? "DEFEATED   H to revive" : $"HP  {body.Health} / {body.Maximum}";
        _stats.Text = $"{health}     Damage dealt  {Combat.Dealt}     Shots  {Combat.Shots.Count}\n" +
            $"{weapon.Name}   {weapon.MinDamage}–{weapon.MaxDamage} {weapon.Type}   {weapon.Rate * body.Stats.AttackSpeed.Value:F1}/s   Range {weapon.Range}\n" +
            $"Q Sword    E Bow    R Staff    H Heal    {GameShell.Binding("attack")} Attack\n" +
            $"Enemies  {count} / {ActiveLimit}    {(_frames / _elapsed):F0} FPS    {_elapsed * 1000 / _frames:F1} ms/frame\n" +
            $"Sim {SimulationMs:F2} ms    AI {(Paused ? 0 : Simulation.AiMilliseconds):F3} ms    Heap {System.GC.GetTotalMemory(false) / 1048576f:F1} MiB\n" +
            "1–5   +50 / 100 / 200 / 500 / 1000   Shift+C clear\n" +
            (Run == null ? $"P pause   Shift+F auto {(Spawner.Continuous ? "ON" : "OFF")}   G grid   N survival" :
                $"P enemies {(Paused ? "paused" : "active")}    G grid    {GameShell.Binding("debug_hud")} hide");
        if (Combat.Meter!=null) _stats.Text+="\n"+Combat.Meter.Report();
        _frames = 0;
        _elapsed = 0;
    }

    public override void _Draw()
    {
        if (!_grid) return;
        var color = new Color("6fe8fe55");
        for (int x = -1280; x <= 1280; x += EnemyGrid.Size)
            DrawLine(new(x, -640), new(x, 640), color);
        for (int y = -640; y <= 640; y += EnemyGrid.Size)
            DrawLine(new(-1280, y), new(1280, y), color);
    }
}
