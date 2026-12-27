using Godot;
using System;
using System.Linq;

public partial class SurvivalMode : Node
{
    [Export] public int FixedSeed { get; set; }
    [Export(PropertyHint.Range, "1,6,1")] public int ChoiceCount { get; set; } = 3;
    [Export] public int InitialXp { get; set; } = 60;
    [Export] public int XpGrowth { get; set; } = 24;
    [Export] public int XpAcceleration { get; set; } = 2;
    [Export] public float PickupRadius { get; set; } = 40;
    [Export] public float AttractionRadius { get; set; } = 130;

    public GameShell? Game { get; init; }
    public DungeonType Format { get; init; }
    public bool Hard { get; init; }
    private bool _abandoned;
    private bool _settled;
    private bool _pausedByUser;
    private bool _settingsOpen;
    private readonly PackedScene _scene = GD.Load<PackedScene>("res://Scenes/Environment/Crypt.tscn");
    private Crypt _crypt = null!;
    private EnemyArena _arena = null!;
    public SurvivalRun Run { get; private set; } = null!;
    private readonly Label _hud = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Label _timer = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ColorRect _shade = new() { Color = new Color("090b18dd") };
    private readonly VBoxContainer _menu = new();
    private readonly Label _inspect = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private RunState? _shown;
    private ulong _unlock;
    private double _refresh;

    public override void _Ready()
    {
        ProcessPhysicsPriority = 100;
        var ui = new CanvasLayer { Layer = 10 };
        AddChild(ui);
        var bar = new PanelContainer { Position = new(16, 12), CustomMinimumSize = new(360, 72), Theme = Art.InterfaceTheme };
        bar.AddThemeStyleboxOverride("panel", Art.Frame("101827ee"));
        ui.AddChild(bar);
        bar.AddChild(_hud);
        _hud.AddThemeFontSizeOverride("font_size",15);
        var clock = new PanelContainer { Position = new(468, 12), CustomMinimumSize = new(344, 56), Theme = Art.InterfaceTheme };
        clock.AddThemeStyleboxOverride("panel", Art.Frame("101827ee"));
        ui.AddChild(clock);
        clock.AddChild(_timer);
        _timer.AddThemeFontSizeOverride("font_size",22);
        var details = new PanelContainer { Position = new(285, 150), CustomMinimumSize = new(710, 44), Visible = false, Theme = Art.InterfaceTheme };
        details.AddThemeStyleboxOverride("panel", Art.Frame("101827ee"));
        ui.AddChild(details);
        details.AddChild(_inspect);
        _inspect.AddThemeFontSizeOverride("font_size", 15);
        ui.AddChild(_shade);
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var center = new CenterContainer();
        _shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(_menu);
        _menu.Theme = Art.InterfaceTheme;
        _menu.AddThemeConstantOverride("separation", 12);
        NewRun(Game != null, Format);
    }

    public void NewRun(bool start, DungeonType type = DungeonType.Survival, int? seed = null)
    {
        if (_trip is { Result: null } || (Game != null && _crypt != null)) return;
        _teleport = 0;
        if (_crypt != null)
        {
            Run.Complete();
            RemoveChild(_crypt);
            _crypt.QueueFree();
        }
        _crypt = _scene.Instantiate<Crypt>();
        _crypt.ProcessMode = ProcessModeEnum.Pausable;
        int actualSeed = seed ?? (FixedSeed == 0 ? Random.Shared.Next() : FixedSeed);
        var enemies = _crypt.GetNode<EnemyArena>("Enemies");
        Guid? runId = null;
        var player = _crypt.GetNode<Player>("Player");
        if (Game != null)
        {
            runId = Guid.NewGuid();
            player.Gear = Game.Account.Begin(runId.Value);
            if (Hard && type == DungeonType.Survival) enemies.AttackDamage *= 2;
        }
        var definition = DungeonDefinition.Create(enemies.BaseEnemy(), type) with { Difficulty = Hard ? 2 : 1 };
        if (definition.Layout is { } config)
        {
            _crypt.Bounds.Layout = DungeonLayout.Generate(config, actualSeed);
            _crypt.GetNode<Player>("Player").Position = Vector2.Zero;
        }
        AddChild(_crypt);
        _arena = enemies;
        if (Game != null && type == DungeonType.Survival) Vault.Begin(player.Gear, 1);
        _arena.PrepareRun(actualSeed, definition, Vault, runId);
        _trip = _arena.Expedition;
        Run = _arena.Run!;
        Run.ChoiceCount = Math.Clamp(ChoiceCount, 1, 6);
        Run.BaseXp = Math.Max(1, InitialXp);
        Run.Growth = Math.Max(1, XpGrowth);
        Run.Acceleration = Math.Max(0, XpAcceleration);
        Run.Drops.Radius = Math.Max(0, PickupRadius);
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
        var director = Run.Director;
        string objective = director.FinalPhase ? director.Slain ? "King slain" :
            _arena.Simulation.TryGet(director.GuardianId, out var king) ? $"King HP {king.Body.Health}" : "Kill the King"
            : "Survive";
        _hud.Text = $"{Run.Definition.Name.ToUpperInvariant()}\n{director.Current.Name}  /  {objective}\n{Run.Kills} kills    •    {Run.Upgrades.History.Count} upgrades";
        _timer.Text = Format == DungeonType.Survival
            ? $"{Clock(director.Elapsed)}   /   {Clock(director.Duration)}"
            : $"VAULT   •   {Clock(director.Elapsed)}";
        if (_trip != null) ExpeditionHud(_trip);
        if (_arena.DebugVisible) _inspect.GetParent<Control>().Hide();
        if (_inspect.GetParent<Control>().Visible)
        {
            var lines = Run.Upgrades.History.Distinct().Select(item =>
                $"{item.Name} ×{Run.Upgrades.Stacks(item)}");
            _inspect.Text = $"Seed {Run.Seed}   •   Level {Run.Level}   •   Tab to close\n" +
                string.Join("\n", Run.Upgrades.Links.Select(Run.Upgrades.Explain)) + "\n" +
                string.Join("\n", lines.Chunk(2).Select(pair => string.Join("    |    ", pair)));
        }
        if (_shown == Run.State) return;
        _shown = Run.State;
        GetTree().Paused = Run.State != RunState.Active;
        _shade.Visible = GetTree().Paused;
        foreach (var child in _menu.GetChildren())
        {
            _menu.RemoveChild(child);
            child.QueueFree();
        }
        _hud.GetParent<Control>().Visible = !_shade.Visible;
        _timer.GetParent<Control>().Visible = !_shade.Visible;
        if (!_shade.Visible) return;
        _inspect.GetParent<Control>().Hide();
        if (Run.State == RunState.Defeat && !_abandoned)
        {
            // The world has already stopped. Let the result screen own the final pose.
            var portrait = new TextureRect
            {
                Texture = new AtlasTexture { Atlas = Art.Actors, Region = new Rect2(0,0,32,40) },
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
            Text($"LEVEL {Run.Level}    /    CHOOSE ONE", 30);
            Text($"{Run.Pending} {(Run.Pending == 1 ? "choice" : "choices")} remaining    •    Click or press a number", 17);
            Cards();
        }
        else if (_trip != null) Results(_trip);
        else if (Game != null)
        {
            var reason = _abandoned ? ExitReason.Abandoned :
                Run.State == RunState.Victory ? ExitReason.Completed : ExitReason.Death;
            var result = Vault.Finish(Run.Id, _crypt.GetNode<Player>("Player").Gear, reason)!;
            _crypt.Hide();
            foreach (var node in _arena.GetChildren())
                if (node is CanvasLayer layer) layer.Hide();
            _hud.Text = "";
            _timer.Text = "";
            _inspect.GetParent<Control>().Hide();
            Text(reason.ToString().ToUpperInvariant(), 32);
            Text($"{Clock(director.Elapsed)}   •   {Run.Kills} kills   •   Run level {Run.Level}", 18);
            Text($"Equipment    •    Kept {result.Extracted.Count}    Secured {result.Protected.Count}    Lost {result.Lost.Count}", 17);
            Text($"Kept {result.Gold} gold and {result.Iron} iron   •   Lost {result.LostGold} gold and {result.LostIron} iron", 17);
            Commit(result);
        }
        else
        {
            Text(Run.State == RunState.Victory ? "VICTORY" : "DEFEAT", 34);
            Text($"{Clock(director.Elapsed)} survived    •    {Run.Kills} {(Run.Kills == 1 ? "kill" : "kills")}    •    Level {Run.Level}    •    {_arena.Combat.Dealt} damage", 18);
            Text(Summary(), 16);
            Button("Esc    Dungeon selection", () => NewRun(false));
            Button("Enter    Start another run", () => NewRun(true));
            Button("Y    Open training sandbox", Sandbox);
        }
    }

    private void Commit(RewardResult result)
    {
        if (_settled || Game == null) return;
        _settled = true;
        int xp = Game.Account.Commit(result, Run.Kills, Hard);
        if (xp < 0) { Text("Invalid result. Original save preserved.", 16); return; }
        var hero = Game.Account.Hero;
        Text($"+{xp} permanent XP    •    {hero.Name}    Level {hero.Level}", 18);
        Text(Game.Save() ? "Saved" : "Save failed. Return to hub to retry.", 16);
        Button("Enter    Return to hub", Game.Return);
    }

    private void Text(string text, int size)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        _menu.AddChild(label);
    }

    private void Button(string text, Action action, int glyph = -1)
    {
        var button = new Button { Text = text, CustomMinimumSize = new(650, 66), FocusMode = Control.FocusModeEnum.None };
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
        if (Time.GetTicksMsec() < _unlock || !Run.Choose(offer, index)) return;
        _unlock = Time.GetTicksMsec() + 200;
        _shown = null;
        Refresh();
    }

    private void PauseRun()
    {
        if (Run.State != RunState.Active) return;
        _pausedByUser = true;
        GetTree().Paused = true;
        _shade.Visible = true;
        _hud.GetParent<Control>().Hide();
        _timer.GetParent<Control>().Hide();
        foreach (var child in _menu.GetChildren()) { _menu.RemoveChild(child); child.QueueFree(); }
        Text("PAUSED", 34);
        Text("The expedition is suspended. Your current progress is unchanged.", 16);
        Button("Resume", ResumeRun);
        if (Game != null)
        {
            Button("Settings", () =>
            {
                _settingsOpen = true;
                Game.OpenSettings(() =>
                {
                    _shade.Visible = true;
                    GetTree().Paused = true;
                    Callable.From(() => { _settingsOpen = false; }).CallDeferred();
                });
            });
            Button("Return to Main Menu", ConfirmReturnToMainMenu);
        }
        Text("Esc   Resume     •     I   Inventory     •     U   Character", 14);
    }

    private void ConfirmReturnToMainMenu()
    {
        foreach (var child in _menu.GetChildren()) { _menu.RemoveChild(child); child.QueueFree(); }
        Text("RETURN TO MAIN MENU?", 30);
        Text("Your expedition will end. Your last hub save is preserved.", 16);
        Button("Yes, Return to Main Menu", () => Game?.LeaveToMainMenu());
        Button("Cancel", PauseRun);
    }

    private void ResumeRun()
    {
        _pausedByUser = false;
        _shade.Visible = false;
        GetTree().Paused = false;
        _hud.GetParent<Control>().Show();
        _timer.GetParent<Control>().Show();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        if (Run.State != RunState.Active || _settingsOpen || Game?.IsSettingsOpen == true) return;
        if (_pausedByUser) ResumeRun(); else PauseRun();
        GetViewport().SetInputAsHandled();
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.Escape && _arena != null)
        {
            var inventory = _arena.GetChildren().OfType<InventoryView>().FirstOrDefault();
            if (inventory?.CloseFromEscape() == true)
            {
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        if (Game != null)
        {
            if (_settled)
            {
                if (key.Keycode is Key.Enter or Key.Escape) Callable.From(Game.Return).CallDeferred();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (key.Keycode == Key.N && Run.State == RunState.Active && !GetTree().Paused)
            {
                if (key.ShiftPressed)
                {
                    if (_trip != null) _trip.Abandon();
                    else { _abandoned = true; Run.Finish(false); }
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
        if (Game != null && !OS.IsDebugBuild() && Run.State == RunState.Active &&
            (key.Keycode is Key.O or Key.Equal or Key.Bracketright or Key.Bracketleft or Key.Semicolon
                or Key.Comma or Key.End or Key.Backslash or Key.H or Key.M or Key.P or Key.G
                or Key.Key1 or Key.Key2 or Key.Key3 or Key.Key4 or Key.Key5 || (key.Keycode is Key.I or Key.C && key.ShiftPressed)))
        {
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
