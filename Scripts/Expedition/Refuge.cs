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
    private Relic? _stock;
    private bool _active;
    private int _page;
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
        _stock = Relic.Make(Random.Shared, _hero.Level);
        Explore();
    }

    private void Explore()
    {
        Screen(false);
        _home!.ProcessMode = ProcessModeEnum.Inherit;
        _active = true;
        PlayerHud();
        _page = 0;
        ApplyDisplay();
    }

    private void Approach(bool interact)
    {
        var target = _home!.Target();
        if (target is Waygate gate)
        {
            _goal.Text = gate.Locked ? gate.Hint : "";
            if (!gate.Locked && (interact || gate.Position.DistanceTo(_walker.Position) < 28))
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
        Text($"{_hero.Gold} gold    ·    {_hero.Shards} shards", 450, 57, 16, Ice);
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
        Text($"Clear each chamber, then press {Keybinds.Label(Command.Interact)} at the gate to secure your haul.", 287, 447);
        Text(EvolutionText, 287, 479);
        Button("Skill Tree", 245, 553, 244, () => Edit(() => _character.Open(Key.P)));
        Button("Class & stats", 515, 553, 244, () => Edit(() => _character.Open(Key.C)));
        Button("World buffs", 785, 553, 244, () => Edit(() => _services.Open(Service.Portal))).Disabled = !Build.WorldBuffsUnlocked;
    }

    private void Shop(bool sell)
    {
        ServiceScreen(sell ? "Mara   /   Trade" : "Bram   /   Forge");
        if (!_hero.KnowsWand)
            Text("Extract a Cinder wand to unlock buying and forging it.", 115, 100, 16, Gold);
        if (sell)
        {
            var offer = _stock!;
            Text(offer.ToString(), 115, 143, 18, Ice);
            Button($"Buy    {Profile.Price(offer)}g", 910, 130, 240, () => Commit(_hero.Buy(offer), () =>
            {
                _stock = Relic.Make(Random.Shared, _hero.Level);
                Shop(true);
            }), true).Disabled = !_hero.KnowsWand || _hero.Gold < Profile.Price(offer);
        }
        else
        {
            Button("Forge a wand   ·   25 gold", 115, 130, 500, () => Commit(_hero.Forge(Random.Shared), () => Shop(false)), true).Disabled = !_hero.KnowsWand || _hero.Gold < 25;
            Button("Forge a wand   ·   3 shards", 650, 130, 500, () => Commit(_hero.Forge(Random.Shared, true), () => Shop(false))).Disabled = !_hero.KnowsWand || _hero.Shards < 3;
        }
        Text(sell ? "SELL FROM PACK" : "RECYCLE FROM PACK", 115, 218, 16, Gold);
        Text("Equipped and socketed gear is protected.", 465, 218, 16);
        _page = Math.Clamp(_page, 0, Math.Max(0, (_hero.Pack.Length - 1) / 5));
        int y = 261;
        foreach (var item in _hero.Pack.Skip(_page * 5).Take(5))
        {
            Box(115, y, 1035, 62);
            Text(item.ToString(), 135, y + 18, 17, item.Unique ? Gold : Ice);
            bool locked = item.Id == _hero.Equipped || item.Socket != Support.None;
            string action = sell ? $"Sell   +{Profile.Price(item) / 2}g" : $"Recycle   +{(item.Unique ? 2 : 1)} shard";
            Button(locked ? "Protected" : action, 910, y + 5, 220, () => Commit(_hero.Salvage(item.Id, sell), () => Shop(sell))).Disabled = locked;
            y += 66;
        }
        if (_hero.Pack.Length == 0) Text("Your pack is empty.", 115, 280);
        Button("Previous", 115, 617, 220, () => { _page--; Shop(sell); }).Disabled = _page == 0;
        Button("Next", 930, 617, 220, () => { _page++; Shop(sell); }).Disabled = _hero.Pack.Length <= 5 * (_page + 1);
    }

    private void Inventory(bool bank)
    {
        ServiceScreen(bank ? "Bank" : "Armory");
        var items = bank ? _hero.Bank : _hero.Pack;
        _page = Math.Clamp(_page, 0, Math.Max(0, (items.Length - 1) / 7));
        Text(_hero.Weapon is Relic held ? $"Equipped   •   {held}   /   Socket   {held.Socket}" : "Equipped   •   Apprentice focus", 115, 101, 15, Ice);
        Button(bank ? "Show pack" : "Show bank", 680, 45, 205, () => { _page = 0; Inventory(!bank); });

        int y = 137;
        foreach (var item in items.Skip(_page * 7).Take(7))
        {
            Box(115, y, 1035, 62);
            Text(item.ToString(), 135, y + 18, 17, item.Unique ? Gold : Ice);
            if (!bank)
                Button(item.Id == _hero.Equipped ? "Unequip" : "Equip", 720, y + 5, 175,
                    () => Commit(_hero with { Equipped = item.Id == _hero.Equipped ? null : item.Id }, () => Inventory(false)));
            Button(bank ? "Withdraw" : "Deposit", 910, y + 5, 220, () => Commit(_hero.Move(item.Id, !bank), () => Inventory(bank)));
            y += 66;
        }
        if (items.Length == 0) Text("Empty. Extract gear from a run or forge a wand.", 118, 154);
        Button("Previous", 115, 617, 220, () => { _page--; Inventory(bank); }).Disabled = _page == 0;
        if (_hero.Weapon is Relic wand)
        {
            Text("Equipped socket  /  Replace support for gold", 370, 604, 14, Gold);
            int x = 370;
            foreach (var support in new[] { Support.SpellPower, Support.FasterCasting, Support.None })
            {
                int price = support == Support.None ? 0 : SkillBook.Price(support);
                var option = Button(price == 0 ? "Clear" : $"{SkillBook.SupportName(support)}  {price}g", x, 630, 170,
                    () => Commit(_hero.Link(support), () => Inventory(bank)));
                option.Disabled = _hero.Gold < price || wand.Socket == support;
                option.TooltipText = support switch
                {
                    Support.SpellPower => "25% more base attack damage",
                    Support.FasterCasting => "20% faster manual fire",
                    _ => "Destroy the support and leave the socket empty"
                };
                x += 177;
            }
        }
        Button("Next", 930, 617, 220, () => { _page++; Inventory(bank); }).Disabled = items.Length <= 7 * (_page + 1);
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
        string title = r.Route switch { Route.Vigil => "The Vigil", Route.Vault => "Ash Vault", _ => "Eclipse" };
        Text($"{title}   ·   {r.Room + 1} / {r.Rooms}", 39, 28, 18, Gold);
        var mobs = Text($"Mob level {b.MobLevel}", 220, 30, 15, Ice);
        mobs.Name = "MobLevel";
        _status = Text("", 39, 55, 15);

        PlayerHud();
        UpdateHud();
        ApplyDisplay();
    }

    private void PlayerHud()
    {
        var run = _battle?.Run;
        var basic = BasicAttack.For(Build.Origin);
        bool evolved = run?.Evolved == true;
        var bar = new Control { Name = "ActionBar", Position = new(304, 563), Size = new(672, 150) };
        _panel.AddChild(bar);
        bar.Draw += () =>
        {
            bar.DrawRect(new(62, 0, 548, 124), new Color("100e16f2"));
            bar.DrawRect(new(62, 0, 548, 124), new Color("906843"), false, 2);
            DrawSkill(bar, new(172, 58), basic, evolved);
        };
        _xp = GameHud.ExperienceBar((int)bar.Size.X);
        _xp.Size = new(bar.Size.X, 22);
        _xp.FillMode = (int)ProgressBar.FillModeEnum.BeginToEnd;
        _xpText = GameHud.AddText(_xp, "", 0, 13);
        bar.AddChild(_xp);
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
        _attackKey.TooltipText = basic.Name + " · " + basic.Description + (evolved ? " · Triad" : "");
        _goal = Text("", 400, 514, 17, Ice);
        _goal.Size = new(480, 26);
        _goal.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private const string EvolutionText = "Ember + Echo triples basic attack damage.";

    private static void DrawSkill(Control bar, Vector2 center, BasicAttack basic, bool evolved)
    {
        var tint = new Color(basic == BasicAttack.Swing ? "ffa947" : basic == BasicAttack.Arrow ? "91e296" : "ad8aff");
        bar.DrawCircle(center, 24, new Color("252131"));
        bar.DrawArc(center, 24, 0, Mathf.Tau, 48, tint, 1.5f, true);
        if (evolved) bar.DrawArc(center, 27, 0, Mathf.Tau, 48, new Color("edcb82"), 2, true);
        var d = Vector2.Right.Rotated(-.8f);
        if (basic == BasicAttack.Arrow)
            AttackEffect.DrawArrow(bar, center + d * 17, d.Angle(), .75f);
        else if (basic == BasicAttack.Swing)
            bar.DrawArc(center, 17, -1.85f, .25f, 32, tint, 4, true);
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
        string gift = run == null ? "" : $"   ·   Next gift   {run.XP} / {run.Threshold}";
        _xpText.Text = $"Player level {level}    ·    {progress}{pending}{gift}";
    }

    private void UpdateHud()
    {
        var b = _battle!;
        var r = b.Run;
        if (_shownXP != r.ShardXP) SetExperience(r);
        var filter = _pause.Filter;
        int shown = r.Loot.Count + r.Gear.Count(g => filter.Includes(g.Quality, Crafting.Base(g.Slot)));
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
        SelectSkillBar(Input.IsKeyPressed(Key.Ctrl));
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
        b.Tick((float)delta, _walker.Position, _walker.AimDirection, Keybinds.Held(Command.Attack));
        if (!r.Dead) _sheet.RechargeShield(delta, b.Enemies.Count > 0);
        if (!r.Dead && r.Choices == 0) TickSkills(b, delta);
        if (r.Dead)
        {
            Build.LoseBlessings();
            var next = _hero.OnDeath();
            int lost = _hero.XP - next.XP;
            Commit(Snapshot(next), () => Defeat(r, lost));
        }
        else if (r.Choices > 0) Draft(r);
        else UpdateHud();
    }

    private void Defeat(Journey r, int lost)
    {
        Screen();
        Box(325, 220, 630, 270);
        Text("The vigil ends", 365, 252, 33, Gold);
        Text($"Lost {lost} character XP, {r.Gold} gold and {r.Loot.Count + r.Gear.Count} gear.", 365, 320);
        Button("Retry", 365, 392, 255, () => Start(r.Route), true);
        Button("Refuge", 640, 392, 260, Town);
    }

    private void Draft(Journey run)
    {
        Screen();
        Box(278, 119, 724, 490);
        Text("Choose a gift for this run", 321, 153, 29, Gold);
        int y = 225;
        foreach (var gift in run.Draft())
        {
            string detail = gift switch
            {
                Gift.Ember => "+6 basic attack damage",
                Gift.Echo => "+2 mana per second",
                Gift.Ward => "Reduce each hit by 2",
                Gift.Haste => "Faster manual fire",
                _ => "+70 pickup radius"
            };
            Button($"{gift}    •    {detail}    /    Rank {run.Rank(gift) + 1}", 321, y, 638, () =>
            {
                run.Choose(gift);
                if (run.Choices > 0) Draft(run); else Resume();
            });
            y += 86;
        }
        Text(EvolutionText, 321, 511, 18, Ice);
        Text("All choices expire when you leave.", 321, 548);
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
        int gearCount = r.Loot.Count + r.Gear.Count;
        if (!Build.BagFull && Build.Store(Build.GuardianDrop(next.Level))) gearCount++;
        Commit(Snapshot(next), () =>
        {
            Screen();
            Box(286, 200, 708, 315);
            Text("Extraction secured", 331, 237, 34, Gold);
            Text($"+{r.Gold} gold     •     +{gearCount} gear     •     +{earned} XP     •     +1 mastery", 331, 311, 20, Ice);
            Text(r.Route == Route.Vigil ? "Eclipse maps available at the Refuge." : "Your rewards are safe.", 331, 350);
            if (overflow) Text("Excess currency went to your chest.", 331, 378, 16, Ice);
            Button("Return to refuge", 331, 414, 610, Town, true);
        });
    }
}
