using Expedition;
using Godot;
using System;
using System.IO;
using System.Linq;

public partial class RefugeTest : Node
{
    private readonly string _save = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
    private Refuge _game = null!;
    private int _stage, _ticks;
    private Vector2 _beforeStick;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        new Profile { XP = 22, Loadout = new CharacterBuild().Capture() with { FieldKit = true } }.Save(_save);
        _game = new Refuge { SavePath = _save, Bindings = _save + ".keys", ProcessMode = ProcessModeEnum.Pausable };
        AddChild(_game);
    }

    private T? Find<T>() where T : Node =>
        _game.FindChildren("*", "", true, false).OfType<T>().FirstOrDefault();

    private void Press(string prefix)
    {
        var button = _game.FindChildren("*", "Button", true, false).OfType<Button>()
            .First(b => b.Text.StartsWith(prefix) && b.IsVisibleInTree() && !b.Disabled);
        button.EmitSignal(Button.SignalName.Pressed);
        _stage++;
    }

    private void Interact(string place)
    {
        var home = Find<Hideout>()!;
        home.Player.Position = home.GetNode<Node2D>(place).Position + Vector2.Down * 50;
        _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Space, Pressed = true });
    }

    private void ClosePanel() =>
        _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            if (++_ticks > 200) throw new InvalidOperationException($"Timeout at {_stage}");
            if (_ticks % 3 != 0) return;
            if (_stage is 0 or 1 or 3 or 5 or 7)
            {
                var xp = _game.FindChildren("Experience", owned: false).OfType<ProgressBar>().Single(b => b.IsVisibleInTree());
                if (xp.Value != (_stage >= 5 ? 6 : 22) || xp.MaxValue != 30)
                    throw new InvalidOperationException("Incorrect HUD XP");
                if (!xp.GetChild<Label>(0).Text.StartsWith($"Player level {(_stage >= 5 ? 3 : 1)} "))
                    throw new InvalidOperationException("Incorrect permanent level on XP bar");
                if (_stage == 1 && _game.FindChild("MobLevel", true, false) is not Label { Text: "Mob level 1" })
                    throw new InvalidOperationException("Missing chamber level");
                var bar = xp.GetParent<Control>();
                var mana = bar.GetNode<Control>("Mana");
                if (xp.Size.X >= bar.Size.X || xp.Size.Y > 10 || xp.Position.X * 2 + xp.Size.X != bar.Size.X || xp.Position.Y < mana.Position.Y + mana.Size.Y ||
                    mana.Position.X < bar.Size.X / 2 || !mana.IsVisibleInTree() ||
                    !xp.GetChild<Label>(0).Text.Contains($"{xp.Value} / {xp.MaxValue}"))
                    throw new InvalidOperationException($"XP {xp.Position} {xp.Size} {bar.Size} {mana.Position} {mana.Size}");
                if (!mana.GetNode<Label>("EnergyShield").IsVisibleInTree())
                    throw new InvalidOperationException("Missing shield overlay");
                for (int i = 0; i < 5; i++)
                    if (!bar.GetNode<Button>($"Flask{i+1}").Text.StartsWith(Keybinds.Label(Command.Flask1 + i)))
                        throw new InvalidOperationException("Missing flask binding");
                var slots = _game.FindChildren("*", owned: false).OfType<SkillSlot>();
                int offset = _stage == 1 ? SkillBook.Keys.Length : 0;
                if (!slots.Where(s => s.IsVisibleInTree()).Select(s => s.Index)
                    .SequenceEqual(Enumerable.Range(offset, SkillBook.Keys.Length)))
                    throw new InvalidOperationException($"Missing HUD slots at stage {_stage}");
            }
            switch (_stage)
            {
                case 0:
                    var home = Find<Hideout>()!;
                    if (Find<FieldView>() != null || home.GetChildren().OfType<Resident>().Count() != 4)
                        throw new InvalidOperationException("Unsafe or incomplete hideout");
                    Interact("Eclipse");
                    if (Find<FieldView>() != null) throw new InvalidOperationException("Bypassed map lock");
                    Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, Pressed = true });
                    home.Player.Position = home.GetNode<Waygate>("Vigil").Position;
                    _stage = -1;
                    break;
                case -1:
                    if (Find<FieldView>() != null || Find<Hideout>() == null)
                        throw new InvalidOperationException("Portal entered without interaction");
                    if (TouchControls.Enabled)
                    {
                        var pad = Find<TouchControls>()!;
                        void Finger(int index, Vector2 point, bool down) => GetViewport().PushInput(
                            new InputEventScreenTouch { Index = index, Position = point, Pressed = down }, true);
                        var input = Find<Walker>()!.GetNode<WalkerInput>("WalkerInput");
                        Finger(0, new(700, 310), true);
                        Finger(0, new(700, 310), false);
                        if (input.Destination == null) throw new InvalidOperationException("Ground tap");
                        var center = pad.GetNode<Control>("Stick").GetGlobalRect().GetCenter();
                        _beforeStick = Find<Walker>()!.Position;
                        Finger(0, center, true);
                        GetViewport().PushInput(new InputEventScreenDrag { Index = 0, Position = center + new Vector2(90, 0) }, true);
                        Finger(1, new(1120, 556), true);
                        GetViewport().PushInput(new InputEventScreenDrag { Index = 1, Position = new(1120, 476) }, true);
                        _stage = -2;
                        break;
                    }
                    Interact("Vigil");
                    _stage = 1;
                    break;
                case -2:
                    var walker = Find<Walker>()!;
                    var mobile = Find<Player>()!.GetNode<MovementInput>("MovementInput");
                    if (walker.Position.X <= _beforeStick.X || !mobile.ConsumeAttack() || mobile.TouchOffset(-1).Y != -80)
                        throw new InvalidOperationException("Joystick did not move the player while aiming");
                    GetViewport().PushInput(new InputEventScreenTouch { Index = 0, Pressed = false }, true);
                    _beforeStick = walker.Position;
                    _stage = -3;
                    break;
                case -3:
                    if (Find<Walker>()!.Position != _beforeStick) throw new InvalidOperationException("Joystick release drift");
                    Find<TouchControls>()!.GetNode<Button>("Interact").EmitSignal(Button.SignalName.Pressed);
                    if (Find<Player>()!.GetNode<MovementInput>("MovementInput").ConsumeAttack())
                        throw new InvalidOperationException("Touch leaked through portal");
                    _stage = 1;
                    break;
                case 1 when TouchControls.Enabled:
                    _beforeStick = Find<Walker>()!.Position;
                    GetViewport().PushInput(new InputEventMouseButton
                        { Position = new(136, 460), ButtonIndex = MouseButton.Left, Pressed = true }, true);
                    _stage = -4;
                    break;
                case -4:
                    if (Find<Walker>()!.Position.Y >= _beforeStick.Y) throw new InvalidOperationException("Expedition pointer joystick");
                    GetViewport().PushInput(new InputEventMouseButton
                        { Position = new(136, 460), ButtonIndex = MouseButton.Left, Pressed = false }, true);
                    _stage = 1;
                    goto case 1;
                case 1:
                    Input.ParseInputEvent(new InputEventKey { Keycode = Key.Ctrl, Pressed = false });
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
                    _stage++;
                    break;
                case 2: Press("Resume"); break;
                case 3:
                    // Fast-forward the fight only. ExpeditionTest exercises the real combat loop.
                    var fight = Find<FieldView>()!.Fight;
                    var sheet = Find<Player>()!;
                    int life = fight.Life.Current;
                    int shield = sheet.Shield.Current;
                    fight.Hurt(5, IncomingDamage.Fire);
                    if (sheet.Shield.Current >= shield || fight.Life.Current != life)
                        throw new InvalidOperationException("Energy shield absorption");
                    int damaged = sheet.Shield.Current;
                    sheet.RechargeShield(4, true);
                    if (sheet.Shield.Current != damaged) throw new InvalidOperationException("Recharge during combat");
                    sheet.RechargeShield(2, false);
                    if (sheet.Shield.Current != damaged) throw new InvalidOperationException("Early shield recharge");
                    sheet.RechargeShield(1, false);
                    if (sheet.Shield.Current <= damaged) throw new InvalidOperationException("Out of combat recharge");
                    var flask = new Gear("Life flask", GearSlot.Flask, new()) { Flask = FlaskKind.Life };
                    sheet.Build.Pickup(flask);
                    fight.Life.SetCurrent(life - 10);
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Key1, Pressed = true });
                    if (fight.Life.Current != life || flask.Charges != Gear.MaxCharges - Gear.ChargeCost)
                        throw new InvalidOperationException("Flask hotkey");
                    fight.Enemies.Clear();
                    fight.Tick(4, Vector2.Zero, Vector2.Up, false);
                    fight.Enemies.Clear();
                    fight.Run.Gold = 40;
                    fight.Run.Kills = 12;
                    fight.Run.Collect(36);
                    var drop = new Gear("Portal ring", GearSlot.Ring, new());
                    fight.Run.Gear.Add(drop);
                    var sale = new Gear("Spare ring", GearSlot.Ring, new());
                    fight.Run.Gear.Add(sale);
                    fight.Run.Gold -= Trade.Value(sale);
                    fight.Run.CurrencyDrops[Currency.Chaos] = 1;
                    fight.Run.CurrencyDrops[Currency.AlterationShard] = 20;
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.I, Pressed = true });
                    var loot = _game.FindChildren("RunLoot", owned: false).OfType<Panel>().Single(p => p.IsVisibleInTree());
                    var icons = loot.FindChildren("*", owned: false).OfType<ItemSocket>().ToArray();
                    if (!icons.Any(i => i.Item == drop) || !icons.Any(i => i.StackOrb == Orb.Chaos) ||
                        icons.Length != 4 || sheet.Build.Items.Contains(drop))
                        throw new InvalidOperationException("Missing or prematurely secured portal loot");
                    icons.Single(i => i.Item == sale).EmitSignal(Button.SignalName.Pressed);
                    if (fight.Run.Gold != 40 || sheet.Build.Gold != 0 || sheet.Build.PendingGear != 1)
                        throw new InvalidOperationException("Unsecured sale");
                    loot = _game.FindChildren("*", owned: false).OfType<Panel>()
                        .Single(p => p.IsVisibleInTree() && p.HasNode("Bank") && p.HasNode("Mara"));
                    loot.GetNode<Button>("Bank").EmitSignal(Button.SignalName.Pressed);
                    var service = Find<ServicePanel>()!;
                    if (!service.Visible || sheet.Build.Bank!.CanDeposit || Find<CharacterPanel>()!.Visible)
                        throw new InvalidOperationException("Remote bank access");
                    service.Hide();
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.I, Pressed = true });
                    var remote = _game.FindChildren("*", owned: false).OfType<Panel>().Single(p => p.IsVisibleInTree() && p.HasNode("Mara"));
                    remote.GetNode<Button>("Mara").EmitSignal(Button.SignalName.Pressed);
                    if (!service.Visible || sheet.Build.PendingGear != 1) throw new InvalidOperationException("Remote trade");
                    service.Hide();
                    if (Profile.Load(_save).XP != 22) throw new InvalidOperationException("Premature XP");

                    Find<Walker>()!.Position = fight.Map.Gate;
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.E, Pressed = true });
                    if (fight.Run.Secured) throw new InvalidOperationException("E activated gate");
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Space, Pressed = true });
                    _stage++;
                    break;
                case 4: Press("Return to refuge"); break;
                case 5:
                    if (Find<Player>()!.Build.Count(Orb.Alteration) != 1 || Profile.Load(_save).XP != 66 || !Find<Player>()!.Build.Items.Any(i => i.Name == "Portal ring"))
                        throw new InvalidOperationException("Lost XP or loot after extraction");
                    if (Find<Hideout>()!.GetNode<Waygate>("Eclipse").Locked)
                        throw new InvalidOperationException("Map still locked");
                    Interact("Vey");
                    Press("Vitality");
                    break;
                case 6:
                    ClosePanel();
                    var loaded = Profile.Load(_save);
                    if (!loaded.Maps || loaded.Vitality != 1 || loaded.Gold != 40 ||
                        loaded.Loadout?.Bag.Any(item => item.Name == "Portal ring") != true)
                        throw new InvalidOperationException("Secured gear or progression lost");
                    Interact("Eclipse");
                    if (Find<FieldView>()?.Fight.Run.Route != Route.Eclipse)
                        throw new InvalidOperationException("Map entry failed");
                    _stage++;
                    break;
                case 7:
                    var owner = Find<Player>()!;
                    var gear = owner.Build.Items[2];
                    var book = owner.Build.Skills;
                    book.Learn(Skill.IronWard);
                    if (!owner.Build.Toggle(gear) || !book.Socket(gear, 0, book.ActiveGem(Skill.IronWard)!))
                        throw new InvalidOperationException("Aura setup");
                    var globe = _game.FindChildren("ActionBar", owned: false).OfType<Control>()
                        .Single(b => b.IsVisibleInTree()).GetNode<Control>("Mana");
                    int total = owner.Build.TotalMana;
                    if (book.Reservation != 0 || owner.Mana.Maximum != total)
                        throw new InvalidOperationException("Socketing enabled an aura");
                    book.Equip(Skill.IronWard, 4);
                    if (TouchControls.Enabled)
                    {
                        Find<TouchControls>()!.GetNode<Button>("Swapbar").EmitSignal(Button.SignalName.Pressed);
                        foreach (bool down in new[] { true, false })
                            GetViewport().PushInput(new InputEventScreenTouch { Index = 2, Position = new(555, 650), Pressed = down }, true);
                    }
                    else _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Q, CtrlPressed = true, Pressed = true });
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Q, CtrlPressed = true, Pressed = true, Echo = true });
                    if (owner.Mana.Maximum != total * 75 / 100 || !globe.TooltipText.Contains("25%") ||
                        globe.GetChild<Label>(0).Text != "MANA" ||
                        globe.GetChild<Label>(1).Text != $"{owner.Mana.Current} / {total}")
                        throw new InvalidOperationException("Missing mana reservation");
                    _stage++;
                    break;
                case 8:
                    var hero = Find<Player>()!;
                    var auras = hero.Build.Skills;
                    auras.Learn(Skill.Windstep);
                    if (!auras.Socket(hero.Build.Worn(GearSlot.Armor)!, 1, auras.ActiveGem(Skill.Windstep)!) ||
                        !auras.ToggleAura(Skill.Windstep) || auras.Reservation != 50 || hero.Mana.Maximum != hero.Build.TotalMana / 2)
                        throw new InvalidOperationException("Stacked aura reservation");
                    auras.ToggleAura(Skill.Windstep);
                    hero.Build.Skills.Remove(hero.Build.Worn(GearSlot.Armor)!, 0);
                    if (hero.Mana.Maximum != hero.Build.TotalMana) throw new InvalidOperationException("Mana still reserved");
                    _stage++;
                    break;
                case 9:
                    ClosePanel();
                    Press("Abandon run");
                    break;
                case 10:
                    Interact("Gauntlet");
                    Press("Enter Gauntlet");
                    break;
                case 11:
                case 12:
                case 13:
                    var challenge = Find<FieldView>()!.Fight;
                    if (challenge.Run.Room != _stage - 11 || !challenge.Hard || Find<Player>()!.Build.Bank!.CanDeposit)
                        throw new InvalidOperationException("Invalid Gauntlet room or early banking");
                    for (int wave = 0; wave < 8 && !challenge.Enemies.Any(e => e.Kind == Kind.Warden); wave++)
                    {
                        challenge.Enemies.Clear();
                        challenge.Tick(4, Vector2.Zero, Vector2.Up, false);
                    }
                    if (!challenge.Enemies.Any(e => e.Kind == Kind.Warden)) throw new Exception("Missing Warden");
                    challenge.Enemies.Clear();
                    Find<Walker>()!.Position = challenge.Map.Gate;
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Space, Pressed = true });
                    _stage++;
                    break;
                case 14: Press("Open bank"); break;
                case 15:
                    var build = Find<Player>()!.Build;
                    var bank = build.Bank!;
                    if (!bank.CanDeposit || bank.CanBankChest || !bank.MoveFunds(Currency.Gold, true, 10) ||
                        !bank.MoveGear(build.Items[0], true)) throw new Exception("Victory bank deposit");
                    Press("Leave");
                    break;
                case 16:
                    var pack = Find<Player>()!.Build;
                    if (pack.Bank!.CanDeposit || pack.Gold != 30 || pack.Bank.Count(Currency.Gold) != 10)
                        throw new Exception("Bank did not close");
                    if (!pack.Transfer(pack.Items[0], true)) throw new Exception("Chest setup");
                    Interact("Gauntlet");
                    Press("Enter Gauntlet");
                    break;
                case 17:
                    Find<FieldView>()!.Fight.Run.Die();
                    _stage++;
                    break;
                case 18: Press("Refuge"); break;
                case 19:
                    var saved = Profile.Load(_save);
                    var survivor = Find<Player>()!.Build;
                    if (saved.Gold != 0 || saved.Loadout!.Bag.Length != 0 || survivor.UsedSlots != 0 ||
                        survivor.Bank!.Items.Count != 1 || survivor.Bank.Count(Currency.Gold) != 10 ||
                        survivor.Stash.Count != 1 || survivor.Worn(GearSlot.Armor)?.Sockets[1]?.Active != Skill.Windstep ||
                        survivor.Skills.Known(Skill.IronWard) || survivor.Bank.CanDeposit)
                        throw new Exception("Gauntlet loss or protected storage");
                    _stage++;
                    break;
                case 20:
                    // Let the portal sound finish before shutting down the audio server.
                    if (Find<Feedback>()!.GetChildren().OfType<AudioStreamPlayer>().Any(p => p.Playing)) return;
                    File.Delete(_save);
                    File.Delete(_save + ".keys.display");
                    GD.Print("PASS hideout, portals, pause, gate, extraction, passive, equip, socket, Gauntlet banking, loss and reload");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"Stage {_stage}: {ex}");
            GetTree().Quit(1);
        }
    }
}
