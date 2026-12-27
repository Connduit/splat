using Godot;
using System;
using System.Linq;

namespace Expedition;

public partial class Refuge : Node
{
    private Profile _hero = new();
    internal string SavePath { get; init; } = ProjectSettings.GlobalizePath("user://expedition-v1.json");
    private readonly Feedback _sound = new();
    private readonly CanvasLayer _canvas = new();
    private Control _panel = null!;
    private Node2D? _world;
    private Walker _walker = null!;
    private WalkerInput _input = null!;
    private Battle? _battle;
    private Label _status = null!, _goal = null!;
    private ProgressBar _xp = null!;
    private Label _xpText = null!;
    private Hideout? _home;
    private bool _visiting;
    private bool _active;
    private const string Gold = "f1c887", Ice = "86e4d4";

    public override void _Ready()
    {
        AddChild(_sound);
        AddChild(_canvas);
        try { _hero = Profile.Load(SavePath); BindMenus(); }
        catch (Exception ex)
        {
            Screen();
            Text("Cannot read expedition save. The file has been preserved.", 100, 200, 25);
            Text(ex.Message, 100, 260);
            Button("Main Menu", 100, 350, 280, () => Leave?.Invoke());
            return;
        }
        Town();
    }

    private void Screen(bool dim = true)
    {
        StopTouch();
        _active = false;
        _visiting = false;
        if (_world != null) _world.ProcessMode = ProcessModeEnum.Disabled;
        _panel?.QueueFree();
        _panel = new Control { Size = new(1280, 720) };
        _canvas.AddChild(_panel);
        if (dim) Box(0, 0, 1280, 720, "0a0912d9", "00000000");
    }

    private void Box(int x, int y, int width, int height, string fill = "171620f7", string edge = "544333")
    {
        var frame = new Panel { Position = new(x, y), Size = new(width, height) };
        frame.AddThemeStyleboxOverride("panel", MenuStyle.Frame(fill, edge));
        _panel.AddChild(frame);
    }

    private Label Text(string value, int x, int y, int size = 17, string color = "e7dfd4")
    {
        var label = new Label { Text = value, Position = new(x, y) };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        _panel.AddChild(label);
        return label;
    }

    private Button Button(string title, int x, int y, int width, Action action, bool primary = false)
    {
        var button = MenuStyle.ActionButton(_panel, title, x, y, width, action, primary);
        button.FocusMode = Control.FocusModeEnum.None;
        return button;
    }

    private void Commit(Profile next, Action success)
    {
        try { next.Save(SavePath); }
        catch (Exception e)
        {
            GD.PushError(e.Message);
            Screen();
            Text("Save failed. Your previous save is intact.", 360, 260, 24);
            Button("Retry", 360, 340, 250, () => Commit(next, success), true);
            return;
        }
        _hero = next;
        SyncProfile();
        success();
    }

    private void Town()
    {
        _world?.QueueFree();
        _battle = null;
        SyncProfile();
        _sheet.Mana.SetCurrent(_sheet.Mana.Maximum);
        _sheet.Shield.SetCurrent(_sheet.Shield.Maximum);
        _home = new Hideout { Maps = _hero.Maps };
        _world = _home;
        AddChild(_home);
        _walker = _home.Player;
        Explore();
    }

    private void Explore()
    {
        Screen(false);
        _home!.ProcessMode = ProcessModeEnum.Inherit;
        _active = true;
        PlayerHud();
        ApplyDisplay();
    }

    private void Approach(bool interact)
    {
        var target = _home!.Target();
        if (target is Waygate gate)
        {
            _goal.Text = gate.Locked ? gate.Hint : $"[{Keybinds.Label(Command.Interact)}] {gate.Hint}";
            if (gate.Locked || !interact) return;
            if (gate.Route == Route.Gauntlet) ConfirmGauntlet();
            else
            {
                _sound.Play("gate");
                _home = null;
                Start(gate.Route);
            }
        }
        else if (target is Resident npc)
        {
            _goal.Text = "";
            if (!interact) return;
            if (npc.Role == Service.Caller) Guide();
            else Edit(() => _services.Open(npc.Role));
        }
        else _goal.Text = "";

    }

    private void ServiceScreen(string title)
    {
        Screen();
        _visiting = true;
        Text(title, 115, 44, 32, Gold);
        Text($"{_hero.Gold} gold", 450, 57, 16, Ice);
        Button("Close    [Esc]", 910, 45, 240, Explore);
    }

    private void Guide()
    {
        ServiceScreen("Vey   /   Guide");
        Box(242, 170, 796, 369);
        Text($"Level {_hero.Level}    •    {_hero.XP % Profile.LevelXP} / 30 XP    •    Mastery {_hero.Mastery}", 287, 205, 22, Gold);
        var a = Build.Stats;
        Text($"STR  {a.Strength}     DEX  {a.Dexterity}     INT  {a.Intelligence}       •       {_hero.Health} life     {_hero.Damage} damage", 287, 251);
        Text($"{_hero.Points} passive points available", 287, 312, 18, Ice);
        Button($"Vitality  {_hero.Vitality}    +10 life", 287, 355, 335, () => Commit(_hero with { Vitality = _hero.Vitality + 1 }, Guide)).Disabled = _hero.Points <= 0;
        Button($"Focus  {_hero.Focus}    +2 damage", 650, 355, 330, () => Commit(_hero with { Focus = _hero.Focus + 1 }, Guide)).Disabled = _hero.Points <= 0;
        bool full = Build.PackSize == CharacterBuild.MaxPack;
        Button(full ? "Backpack full size · 36 slots" : $"+6 slots · {Build.UpgradePrice} gold", 287, 417, 335, () =>
        {
            if (Build.ExpandPack()) Commit(Snapshot(_hero with { Gold = Build.Gold }), Guide);
        }).Disabled = full || Build.Funds < Build.UpgradePrice;
        var kit = Button(Build.FieldKit ? "Field kit owned" : "Buy field kit · Level 20", 650, 417, 330, () =>
        {
            if (Build.BuyFieldKit()) Commit(Snapshot(_hero with { Gold = Build.Gold }), Guide);
        });
        kit.TooltipText = "Clear The Vigil and reach level 20. Opens Mara and bank withdrawals from expedition inventory. Sell portal gear for unsecured gold. Unavailable in the Gauntlet.";
        kit.Disabled = Build.FieldKit || !_hero.Maps || Build.Level < 20 || Build.Funds < 1500 ||
            Build.Supplies.Iron < 50 || Build.Supplies.Dust < 25 || Build.AvailableOrbs(Orb.Chaos) < 3;
        Text($"Backpack · {Build.PackSize} slots", 287, 478);
        Text("1,500 gold · 50 iron · 25 dust · 3 Chaos", 650, 478, 16);
        Button("Skill Tree", 245, 553, 244, () => Edit(() => _character.Open(Key.P)));
        Button("Class & stats", 515, 553, 244, () => Edit(() => _character.Open(Key.C)));
        Button("World buffs", 785, 553, 244, () => Edit(() => _services.Open(Service.Portal))).Disabled = !Build.WorldBuffsUnlocked;
    }

    private void ConfirmGauntlet()
    {
        Screen();
        _visiting = true;
        Box(242, 145, 796, 418);
        Text("The Gauntlet", 282, 177, 32, Gold);
        Text("Three chambers  ·  Three Wardens  ·  50% more incoming damage", 282, 237, 19, Ice);
        Text("Clear the final gate to deposit carried items into the bank.", 282, 276);
        Text("Death destroys everything in your backpack at death.", 282, 327, 21, "ff8877");
        Text("This includes gear, gems, gold, materials, scrolls, orbs and shards.", 282, 363, 17);
        Text("Equipped and reserve gear, chest and bank contents are safe.", 282, 399, 17);
        Button("Back to Refuge", 282, 468, 320, Explore);
        Button("Enter Gauntlet", 674, 468, 320, () =>
        {
            _home = null;
            _sound.Play("gate");
            Start(Route.Gauntlet);
        }, true);
    }

    private void Start(Route route)
    {
        Build.BeginWave();
        _sheet.Health.SetCurrent(_sheet.Health.Maximum);
        _sheet.Shield.SetCurrent(_sheet.Shield.Maximum);
        _sheet.Mana.SetCurrent(_sheet.Mana.Maximum);
        Enter(new(Random.Shared.Next(), route));
    }

    private void Enter(Journey run)
    {
        _world?.QueueFree();
        _battle = new(run, _hero, _sheet.Health, Build)
        {
            Filter = _pause.Filter,
            ReceiveHit = (amount, type) => _sheet.TakeDamage(amount, type == IncomingDamage.Physical, type)
        };
        _battle.Cue += _sound.Play;
        _battle.Swung += (point, offset) => _world!.AddChild(new AttackEffect
        {
            Position = point, Offset = offset, Attack = BasicAttack.Swing, Tint = new Color("ffa947"), ZIndex = 1
        });
        _world = new Node2D { YSortEnabled = true };
        AddChild(_world);
        Courtyard.Populate(_world, false, _battle.Map.Pillars);
        _walker = GD.Load<PackedScene>("res://Scenes/Player/Walker.tscn").Instantiate<Walker>();
        _world.AddChild(_walker);
        _walker.GetNode<Camera2D>("Camera2D").MakeCurrent();
        _input = _walker.GetNode<WalkerInput>("WalkerInput");
        _world.AddChild(new FieldView { Fight = _battle, ZIndex = 2 });
        Resume();
    }

    private void Resume()
    {
        Screen(false);
        _world!.ProcessMode = ProcessModeEnum.Inherit;
        _active = true;
        var b = _battle!;
        var r = b.Run;
        Box(22, 20, 325, 68, "100e1ada");
        string title = r.Route switch { Route.Vigil => "The Vigil", Route.Vault => "Ash Vault", Route.Gauntlet => "Gauntlet", _ => "Eclipse" };
        Text($"{title}   ·   {r.Room + 1} / {r.Rooms}", 39, 28, 18, Gold);
        var mobs = Text($"Mob level {b.MobLevel}", 220, 30, 15, Ice);
        mobs.Name = "MobLevel";
        _status = Text("", 39, 55, 15);

        PlayerHud();
        UpdateHud();
        ApplyDisplay();
    }

    private MovementInput? _mobile;
    private TouchControls? _controls;
    private bool _secondary;
    private bool Secondary => _secondary || Input.IsKeyPressed(Key.Ctrl);

    private void StopTouch()
    {
        if (_controls == null) return;
        _controls.ResetTouches();
        _controls.Hide();
        _controls = null;
        _input.Destination = null;
    }

    private Vector2 TouchAim(Battle fight, int slot)
    {
        var drag = _mobile!.TouchOffset(slot);
        if (drag.LengthSquared() > 256) return (drag * 4).LimitLength(560);
        return fight.FindTarget(_walker.Position, 560, out var offset) && !offset.IsZeroApprox()
            ? offset : _walker.Facing * 400;
    }

    private void PlayerHud()
    {
        var run = _battle?.Run;
        var basic = BasicAttack.For(Build.Origin);
        var bar = new Control { Name = "ActionBar", Position = new(304, 563), Size = new(672, 150) };
        _panel.AddChild(bar);
        bar.Draw += () =>
        {
            bar.DrawRect(new(62, 0, 548, 124), new Color("100e16f2"));
            bar.DrawRect(new(62, 0, 548, 124), new Color("906843"), false, 2);
            DrawSkill(bar, new(172, 58), basic);
        };
        _xp = GameHud.ExperienceBar(560);
        _xp.Position = new((bar.Size.X - _xp.Size.X) / 2, 134);
        _xp.FillMode = (int)ProgressBar.FillModeEnum.BeginToEnd;
        _xpText = GameHud.AddText(_xp, "", -7, 12);
        bar.AddChild(_xp);
        _xp.Size = new(560, 8);
        SetExperience(run);
        GameHud.AddOrb(bar, "Life", _sheet.Health, 0, new Color("d32842"));
        GameHud.AddOrb(bar, "Mana", _sheet.Mana, 548, new Color("237dea"), _sheet);
        _refreshFlasks = GameHud.BindFlasks(bar, _sheet, 230);
        for (int i = 0; i < SkillBook.Keys.Length; i++)
        {
            var slot = new SkillSlot
            {
                Name = $"Skill{i + 1}", Position = new(222 + i * 80, 58),
                Size = new(62, 61), Player = _sheet, Index = i,
                Assigned = () => { if (_home != null) Commit(Snapshot(_hero), () => { }); }
            };
            _skillSlots[i] = slot;
            bar.AddChild(slot);
            _skillKeys[i] = GameHud.AddText(slot, "", 39, 15);
        }
        _attackKey = Text("", 441, 648, 13);
        _attackKey.Size = new(70, 22);
        _attackKey.HorizontalAlignment = HorizontalAlignment.Center;
        _attackKey.TooltipText = basic.Name + " · " + basic.Description;
        _goal = Text("", 400, 514, 17, Ice);
        _goal.Size = new(480, 26);
        _goal.HorizontalAlignment = HorizontalAlignment.Center;
        if (TouchControls.Enabled)
        {
            _panel.MouseFilter = Control.MouseFilterEnum.Ignore;
            _input = _walker.GetNode<WalkerInput>("WalkerInput");
            _mobile = _sheet.GetNode<MovementInput>("MovementInput");
            bar.PivotOffset = new(bar.Size.X / 2, bar.Size.Y);
            bar.Scale = Vector2.One * 1.12f;
            _goal.Position -= new Vector2(0, 14);
            _attackKey.Hide();
            foreach (var label in _skillKeys) label.Hide();
            _controls = new TouchControls();
            _panel.AddChild(_controls);
            _controls.BindExpedition(_input, _mobile, _skillSlots, command => HandleCommand(command, false, Secondary),
                () => { _secondary = !_secondary; SelectSkillBar(Secondary); });
        }
    }

    private static void DrawSkill(Control bar, Vector2 center, BasicAttack basic)
    {
        var tint = new Color(basic == BasicAttack.Swing ? "ffa947" : basic == BasicAttack.Arrow ? "91e296" : "ad8aff");
        bar.DrawCircle(center, 24, new Color("252131"));
        bar.DrawArc(center, 24, 0, Mathf.Tau, 48, tint, 1.5f, true);
        var d = Vector2.Right.Rotated(-.8f);
        if (basic == BasicAttack.Arrow)
            AttackEffect.DrawArrow(bar, center + d * 17, d.Angle(), .75f);
        else if (basic == BasicAttack.Swing)
            AttackEffect.DrawBlade(bar, center + d * 19, d.Angle(), .8f, tint);
        else
        {
            bar.DrawLine(center - d * 13, center + d * 10, tint, 3, true);
            bar.DrawCircle(center + d * 10, 5, tint);
            bar.DrawCircle(center + d * 10, 2, Colors.White);
        }
    }

    private int _shownXP;

    private void SetExperience(Journey? run)
    {
        _shownXP = run?.ShardXP ?? 0;
        int total = _hero.WithExperience(_shownXP);
        int level = Profile.LevelAt(total);
        bool capped = level == CharacterBuild.MaxLevel;
        _xp.MaxValue = Profile.LevelXP;
        _xp.Value = capped ? Profile.LevelXP : total % Profile.LevelXP;
        string progress = capped ? "MAX" : $"XP   {_xp.Value} / {Profile.LevelXP}";
        string pending = _shownXP > 0 && _hero.Level < CharacterBuild.MaxLevel ? "   ·   Secure at exit" : "";
        _xpText.Text = $"Player level {level}    ·    {progress}{pending}";
    }

    private void UpdateHud()
    {
        var b = _battle!;
        var r = b.Run;
        if (_shownXP != r.ShardXP) SetExperience(r);
        var filter = _pause.Filter;
        int shown = r.Gear.Count(g => filter.Includes(g.Quality, Crafting.Base(g.Slot)));
        var loot = filter.Hidden ? "" : (filter.ShowGold ? $"   •   {r.Gold}g" : "") + $"   •   {shown} gear";
        _status.Text = $"{r.Kills} slain{loot}";
        if (!b.Cleared) return;
        var offset = b.Map.Gate - _walker.Position;
        string hint = offset.Length() < 68 ? $"[{Keybinds.Label(Command.Interact)}]" : $"{"→↘↓↙←↖↑↗"[(Mathf.RoundToInt(offset.Angle() * 4 / Mathf.Pi) + 8) % 8]}  {Mathf.RoundToInt(offset.Length())} px";
        _goal.Text = $"{hint}    ·    {(r.Room + 1 == r.Rooms ? "Extract rewards" : "Next chamber")}";
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_active) return;
        SelectSkillBar(Secondary);
        if (_home != null)
        {
            _sheet.Mana.SetCurrent(_sheet.Mana.Maximum);
            Build.Skills.Tick(delta);
            Approach(false);
            return;
        }
        if (_battle == null) return;
        var b = _battle;
        var r = b.Run;
        _walker.Speed = _sheet.MovementSpeed;
        bool touching = _mobile?.ConsumeAttack() == true;
        var aim = touching && b.AttackReady((float)delta) ? TouchAim(b, -1).Normalized() : _walker.AimDirection;
        bool engaged = b.Enemies.Count > 0;
        b.Tick((float)delta, _walker.Position, aim, touching || Keybinds.Held(Command.Attack));
        if (!r.Dead) _sheet.RechargeShield(delta, engaged || b.Enemies.Count > 0);
        if (!r.Dead) TickSkills(b, delta);
        if (r.Dead)
        {
            Build.LoseBlessings();
            var next = _hero.OnDeath();
            int lost = _hero.XP - next.XP;
            if (r.Route == Route.Gauntlet)
            {
                Build.LoseBackpack();
                next = next with { Gold = Build.Gold };
            }
            Commit(Snapshot(next), () => Defeat(r, lost));
        }
        else UpdateHud();
    }

    private void Defeat(Journey r, int lost)
    {
        Screen();
        Box(325, 220, 630, 270);
        bool gauntlet = r.Route == Route.Gauntlet;
        Text(gauntlet ? "Gauntlet failed" : "The vigil ends", 365, 252, 33, Gold);
        if (gauntlet) Text("Your backpack and pending loot were lost.", 365, 354, 17, "ff8877");
        Text($"Lost {lost} character XP, {r.Gold} gold and {r.Gear.Count} gear.", 365, 320);
        if (!gauntlet) Button("Retry", 365, 392, 255, () => Start(r.Route), true);
        Button("Refuge", 640, 392, 260, Town);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key) return;
        HandleCommand(Keybinds.Resolve(key), key.Keycode == Key.Escape, key.CtrlPressed);
    }

    private void UseGate(Battle b)
    {
        var r = b.Run;
        if (!b.EnterGate(_walker.Position)) return;
        _sound.Play("gate");
        if (!r.Secured) { Enter(r); return; }
        var next = _hero.Extract(r);
        int earned = next.XP - _hero.XP;
        foreach (var gear in r.Gear) if (!Build.Pickup(gear)) break;
        bool overflow = false;
        foreach (var (currency, count) in r.CurrencyDrops)
            if (!Build.CollectCurrency(currency, count)) overflow = true;
        Build.Skills.AwardExperience(r.Kills * 10);
        int gearCount = r.Gear.Count;
        if (!Build.BagFull && Build.Store(Build.GuardianDrop(next.Level))) gearCount++;
        Commit(Snapshot(next), () =>
        {
            Screen();
            Box(286, 200, 708, 315);
            Text("Extraction secured", 331, 237, 34, Gold);
            Text($"+{r.Gold} gold     •     +{gearCount} gear     •     +{earned} XP     •     +1 mastery", 331, 311, 20, Ice);
            Text(r.Route == Route.Vigil ? "Eclipse maps available at the Refuge." : "Your rewards are safe.", 331, 350);
            if (overflow) Text("Excess currency went to your chest.", 331, 378, 16, Ice);
            if (r.Route == Route.Gauntlet)
            {
                Button("Open bank and deposit", 331, 414, 610, () =>
                {
                    _bank.OpenGauntlet(r);
                    Edit(() => _services.Open(Service.Chest));
                }, true);
                Button("Skip deposits", 331, 465, 610, Town);
            }
            else Button("Return to refuge", 331, 414, 610, Town, true);
        });
    }
}
