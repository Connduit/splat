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
    private ProgressBar _life = null!, _xp = null!;
    private bool _active;
    private int _page;
    private const string Gold = "f1c887", Ice = "86e4d4";

    public override void _Ready()
    {
        AddChild(_sound);
        AddChild(_canvas);
        try { _hero = Profile.Load(SavePath); }
        catch (Exception ex)
        {
            Screen();
            Text("Cannot read expedition save. The file has been preserved.", 100, 200, 25);
            Text(ex.Message, 100, 260);
            return;
        }
        Town();
    }

    private void Screen(bool dim = true)
    {
        _active = false;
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
        success();
    }

    private void Town()
    {
        _world?.QueueFree();
        _world = null;
        _battle = null;
        Screen();
        _panel.Draw += DrawSky;
        Text("D A R K   /   A R P G       •       T H E   R E F U G E", 65, 36, 15, Gold);
        Text("The Hollow Vigil", 60, 63, 47);
        Text($"LEVEL  {_hero.Level}     •     {_hero.XP % 30} / 30 XP     •     MASTERY  {_hero.Mastery}", 705, 63, 17, Ice);
        Text($"{_hero.Gold}   GOLD", 1090, 63, 18, Gold);
        Box(62, 155, 503, 502);
        Text("01     /     EXPEDITIONS", 90, 181, 17, Gold);
        Text("Clear each room and reach the blue gate.", 90, 218);
        Text("Death forfeits the haul. Secured gear stays.", 90, 244);
        Button("The Vigil    ·    Campaign", 90, 295, 445, () => Start(Route.Vigil), true);
        Text("One arena   /   Defeat the Warden to unlock maps", 92, 355, 15);
        Button("Ash Vault    ·    Dungeon", 90, 403, 445, () => Start(Route.Vault));
        Text("2–4 chambers   /   Shifting pillars and exits", 92, 463, 15);
        Button(_hero.Maps ? "Eclipse    ·    Endgame map" : "Eclipse    ·    Locked", 90, 511, 445, () => Start(Route.Eclipse)).Disabled = !_hero.Maps;
        Text("+50% damage taken   /   Double gold   /   Extra packs", 92, 571, 15);
        Box(588, 155, 630, 502);
        Text("02     /     LOADOUT", 616, 181, 17, Gold);
        var a = _hero.Stats;
        Text($"STR  {a.Strength}     DEX  {a.Dexterity}     INT  {a.Intelligence}       •       {_hero.Health} life     {_hero.Damage} damage", 616, 220);
        Text(_hero.Weapon?.ToString() ?? "Apprentice focus   •   Arcane bolt + auto seeker", 616, 257, 18, Ice);
        if (_hero.Weapon is Relic wand)
            Text($"Socket   /   {(wand.Socket == Support.None ? "Empty" : SkillBook.SupportName(wand.Socket))}    •    Modify in armory", 616, 289, 15, Gold);
        Text($"PASSIVES     /     {_hero.Points} available", 616, 327, 16, Gold);
        Button($"Vitality  {_hero.Vitality}    +10 life", 616, 367, 275, () => Commit(_hero with { Vitality = _hero.Vitality + 1 }, Town)).Disabled = _hero.Points <= 0;
        Button($"Focus  {_hero.Focus}    +2 damage", 905, 367, 280, () => Commit(_hero with { Focus = _hero.Focus + 1 }, Town)).Disabled = _hero.Points <= 0;
        Button($"Armory    ·    {_hero.Pack.Length} carried    /    {_hero.Bank.Length} stored", 616, 465, 569, () => Inventory(false));
        Button("Forge a rolled wand    ·    25 gold", 616, 536, 569, () => Commit(_hero.Forge(Random.Shared), Town)).Disabled = _hero.Gold < 25;
        Text("WASD   Move       /       Mouse   Aim       /       Hold RMB   Fire       /       E   Enter gate       /       Esc   Pause", 65, 676, 15);
    }

    private void DrawSky()
    {
        var rng = new Random(141);
        for (int i = 0; i < 70; i++)
        {
            float x = rng.Next(1280), h = rng.Next(40, 400);
            _panel.DrawColoredPolygon([new(x - 80, 720), new(x, h + 40), new(x + 16, h), new(x + 60, 720)], new Color("55314222"));
        }
        for (int i = 0; i < 180; i++)
            _panel.DrawCircle(new(rng.Next(1280), rng.Next(720)), rng.Next(1, 3), new Color("eda96850"));
    }

    private void Inventory(bool bank)
    {
        Screen();
        var items = bank ? _hero.Bank : _hero.Pack;
        _page = Math.Clamp(_page, 0, Math.Max(0, (items.Length - 1) / 7));
        Text(bank ? "Bank" : "Armory", 115, 44, 36, Gold);
        Button(bank ? "Show pack" : "Show bank", 680, 45, 205, () => { _page = 0; Inventory(!bank); });
        Button("Back to refuge", 910, 45, 240, Town);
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
                    Support.SpellPower => "25% more base spell damage",
                    Support.FasterCasting => "20% faster manual fire and automatic seekers",
                    _ => "Destroy the support and leave the socket empty"
                };
                x += 177;
            }
        }
        Button("Next", 930, 617, 220, () => { _page++; Inventory(bank); }).Disabled = items.Length <= 7 * (_page + 1);
    }

    private void Start(Route route) => Enter(new(Random.Shared.Next(), route));

    private void Enter(Journey run, ResourcePool? life = null)
    {
        _world?.QueueFree();
        _battle = new(run, _hero, life);
        _battle.Cue += _sound.Play;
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

    private ProgressBar Bar(int x, int y, int width, string color)
    {
        var bar = new ProgressBar { Position = new(x, y), Size = new(width, 9), ShowPercentage = false };
        bar.AddThemeStyleboxOverride("fill", MenuStyle.Frame(color, color));
        bar.AddThemeStyleboxOverride("background", MenuStyle.Frame("322838", "322838"));
        _panel.AddChild(bar);
        return bar;
    }

    private void Resume()
    {
        Screen(false);
        _world!.ProcessMode = ProcessModeEnum.Inherit;
        _active = true;
        Box(22, 18, 1236, 80, "100e1ae8");
        _status = Text("", 43, 29, 17, Gold);

        _life = Bar(43, 65, 290, "dc5563");
        _xp = Bar(355, 65, 290, "62d4bf");
        Box(203, 650, 874, 46, "100e1ae8");
        _goal = Text("", 222, 661, 16, Ice);
        UpdateHud();
    }

    private void UpdateHud()
    {
        var b = _battle!;
        var r = b.Run;
        _life.MaxValue = b.Life.Maximum;
        _life.Value = b.Life.Current;
        _xp.MaxValue = r.Threshold;
        _xp.Value = r.XP;
        _status.Text = $"LIFE   {b.Life.Current} / {b.Life.Maximum}         RUN   {r.Level}     XP   {r.XP}/{r.Threshold}          {r.Route}   {r.Room + 1}/{r.Rooms}       •       {r.Kills} slain       •       Pending   {r.Gold} gold   /   {r.Loot.Count} gear";
        var delta = b.Map.Gate - _walker.Position;
        _goal.Text = b.Cleared
            ? $"GATE    {(delta.Length() < 68 ? "Press E" : $"Walk {Mathf.RoundToInt(delta.Length())} px  {"→↘↓↙←↖↑↗"[(Mathf.RoundToInt(delta.Angle() * 4 / Mathf.Pi) + 8) % 8]}")}    /    {(r.Room + 1 == r.Rooms ? "Extract rewards" : "Next chamber")}     •     Collect green shards for XP"
            : $"Hold RMB to shoot     /     Dodge red circles     /     {(r.Evolved ? "TRIAD active" : "Ember + Echo → Triad")}     /     Esc  Pause";
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_active || _battle == null) return;
        var b = _battle;
        var r = b.Run;
        b.Tick((float)delta, _walker.Position, _walker.AimDirection, _input.Fire);
        if (r.Dead)
        {
            Screen();
            Box(325, 220, 630, 270);
            Text("The vigil ends", 365, 252, 33, Gold);
            Text($"Lost {r.Gold} gold and {r.Loot.Count} gear. Your secured loadout is safe.", 365, 320);
            Button("Retry", 365, 392, 255, () => Start(r.Route), true);
            Button("Refuge", 640, 392, 260, Town);
        }
        else if (r.Choices > 0) Draft(r);
        else UpdateHud();
    }

    private void Draft(Journey run)
    {
        Screen();
        Box(278, 119, 724, 490);
        Text($"Run level {run.Level}    /    Choose one", 321, 153, 29, Gold);
        int y = 225;
        foreach (var gift in run.Draft())
        {
            string detail = gift switch
            {
                Gift.Ember => "+6 spell damage",
                Gift.Echo => "Faster automatic seekers",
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
        Text("Ember + Echo evolves your bolt into three shots.", 321, 511, 18, Ice);
        Text("All choices expire when you leave.", 321, 548);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!_active || _battle == null || @event is not InputEventKey { Pressed: true, Echo: false } key) return;
        var b = _battle;
        var r = b.Run;
        if (key.Keycode == Key.Escape)
        {
            Screen();
            Box(340, 220, 600, 255);
            Text($"Paused    /    Seed {r.Seed}", 378, 262, 24, Gold);
            Text("Leaving forfeits this expedition's pending haul.", 378, 310);
            Button("Resume", 378, 375, 244, Resume, true);
            Button("Abandon run", 640, 375, 255, Town);
        }
        if (key.Keycode != Key.E || !b.EnterGate(_walker.Position)) return;
        _sound.Play("gate");
        if (!r.Secured) { Enter(r, b.Life); return; }
        Commit(_hero.Extract(r), () =>
        {
            Screen();
            Box(286, 200, 708, 315);
            Text("Extraction secured", 331, 237, 34, Gold);
            Text($"+{r.Gold} gold     •     +{r.Loot.Count} gear     •     +{r.Kills + 20} XP     •     +1 mastery", 331, 311, 20, Ice);
            Text(r.Route == Route.Vigil ? "Eclipse maps available at the Refuge." : "Your rewards are safe.", 331, 358);
            Button("Return to refuge", 331, 414, 610, Town, true);
        });
    }
}
