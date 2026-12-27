using Godot;
using System;

namespace Expedition;

public partial class Refuge
{
    internal string Bindings { get; init; } = "user://expedition-keys.cfg";
    internal event Action? Leave;
    private readonly PauseMenu _pause = new() { ExpeditionMode = true };
    private readonly CharacterPanel _character = new();
    private readonly ServicePanel _services = new();
    private Player _sheet = null!;
    private CharacterBuild Build => _sheet.Build;
    private SharedChest _bank = null!;
    private bool _editing;
    private bool _closing;
    private Action? _refreshFlasks;
    private Label? _attackKey;
    private int _skillOffset;
    private readonly SkillSlot[] _skillSlots = new SkillSlot[SkillBook.Keys.Length];
    private readonly Label[] _skillKeys = new Label[SkillBook.Keys.Length];

    private void BindMenus()
    {
        // The original panels share one equipment model. Only Walker moves in the world.
        _sheet = GD.Load<PackedScene>("res://Scenes/Player/Player.tscn").Instantiate<Player>();
        _sheet.ProcessMode = ProcessModeEnum.Disabled;
        _sheet.Hide();
        _sheet.CollisionLayer = _sheet.CollisionMask = 0;
        _sheet.GetNode<Camera2D>("Camera2D").Enabled = false;
        _sheet.Configure(new Hero(_hero.Name, _hero.Origin ?? Archetype.Mage, Hero.Default.Mantle, _hero.Difficulty));
        AddChild(_sheet);
        _bank = new SharedChest(null, Build, "", _hero.Vault);
        if (!_bank.Available) throw new InvalidOperationException(_bank.Error);
        Build.Bank = _bank;
        if (_hero.Loadout != null)
        {
            Build.SyncExpedition(_hero.Level, _hero.XP, _hero.Mastery, _hero.Maps, _hero.Stats);
            Build.Restore(_hero.Loadout, _hero.Mastery);
        }
        SyncProfile();

        var menus = new CanvasLayer { Layer = 8 };
        AddChild(menus);
        menus.AddChild(_character);
        _character.Bind(_sheet);
        _character.Backpack.VisibilityChanged += ShowRunLoot;
        menus.AddChild(_services);
        _services.BindInventory(_sheet, _bank);
        _character.VisibilityChanged += EndEdit;
        _services.VisibilityChanged += EndEdit;
        _pause.BindingPath = Bindings;
        _pause.SaveRun = () => true; // Only secured progress survives leaving an expedition.
        _pause.ExitToTitle += () => { _closing = true; Leave?.Invoke(); };
        _pause.ReturnToRefuge = Town;
        _pause.SettingsChanged += ApplyDisplay;
        menus.AddChild(_pause);
    }

    private Panel? _runLoot;

    private void ShowRunLoot()
    {
        _runLoot?.Hide();
        _runLoot?.QueueFree();
        _runLoot = null;
        var bag = _character.Backpack;
        if (!bag.IsVisibleInTree() || _battle == null) return;
        var run = _battle.Run;
        var panel = new Panel { Name = "RunLoot", Position = new(-706, 0), Size = new(230, 688) };
        _runLoot = panel;
        panel.AddThemeStyleboxOverride("panel", MenuStyle.Frame("141218", "967044"));
        bag.AddChild(panel);
        InventoryView.TextLine(panel, "Portal loot", 16, 21);
        InventoryView.TextLine(panel, "Extract to keep and use", 52, 14);
        InventoryView.TextLine(panel, $"{run.Gold} gold   ·   {run.Gear.Count} gear", 82, 15);
        bool portable = Build.FieldKit && run.Route != Route.Gauntlet;
        if (portable)
        {
            void OpenService(Service role)
            {
                _services.Open(role, role == Service.Chest);
                _character.Hide();
            }
            MenuStyle.ActionButton(panel, "Mara", 8, 114, 102, () => OpenService(Service.Merchant));
            MenuStyle.ActionButton(panel, "Bank", 118, 114, 102, () => OpenService(Service.Chest));
            InventoryView.TextLine(panel, "Click gear to sell · Gold at risk", 165, 13);
        }
        var scroll = new ScrollContainer
        {
            Position = new(12, portable ? 200 : 120), Size = new(208, portable ? 470 : 550),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        panel.AddChild(scroll);
        var grid = new GridContainer { Columns = 3 };
        scroll.AddChild(grid);
        ItemSocket Icon()
        {
            var icon = new ItemSocket { CustomMinimumSize = new(59, 59), Size = new(59, 59),
                FocusMode = Control.FocusModeEnum.None };
            grid.AddChild(icon);
            return icon;
        }
        foreach (var gear in run.Gear)
        {
            var icon = Icon();
            icon.Display(gear, false);
            icon.MouseDefaultCursorShape = Control.CursorShape.Arrow;
            icon.TooltipText = gear.Details;
            if (portable)
            {
                icon.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
                icon.TooltipText += $"\nSell for {Trade.Value(gear)} portal gold";
                icon.Pressed += () =>
                {
                    if (!run.Gear.Remove(gear)) return;
                    run.Gold += Trade.Value(gear);
                    Build.PendingGear = run.Gear.Count;
                    bag.Refresh();
                    ShowRunLoot();
                };
            }
        }
        foreach (var (currency, count) in run.CurrencyDrops)
        {
            var icon = Icon();
            icon.DisplayStack(currency, count);
            if (icon.StackOrb is Orb orb) icon.TooltipText += "\n" + Crafting.OrbEffect(orb);
        }
    }

    private void SyncProfile()
    {
        Build.ChangeCurrency(Currency.Gold, _hero.Gold - Build.Gold, false);
        _sheet.ExtraLife = 7 * _hero.Vitality;
        Build.SyncExpedition(_hero.Level, _hero.XP, _hero.Mastery, _hero.Maps, _hero.Stats);
        if (_battle == null) _sheet.Health.SetCurrent(_sheet.Health.Maximum);
    }

    private Profile Snapshot(Profile hero) => hero with
    {
        Loadout = Build.Capture(),
        Vault = _bank.Snapshot()
    };

    private void ApplyDisplay()
    {
        if (_world == null) return;
        _walker.GetNode<Camera2D>("Camera2D").Zoom = Vector2.One * _pause.Zoom;
        if (_active) _panel.Visible = TouchControls.Enabled || _pause.ShowHud;
        if (_active && GodotObject.IsInstanceValid(_attackKey))
        {
            _refreshFlasks?.Invoke();
            _attackKey!.Text = Keybinds.Label(Command.Attack);
            SelectSkillBar(Secondary, true);
        }
    }

    private void SelectSkillBar(bool secondary, bool refresh = false)
    {
        int offset = secondary ? SkillBook.Keys.Length : 0;
        if (!refresh && _skillOffset == offset) return;
        _skillOffset = offset;
        for (int i = 0; i < _skillKeys.Length; i++)
        {
            _skillSlots[i].Index = offset + i;
            var label = _skillKeys[i];
            label.Text = (secondary ? "Ctrl+" : "") + Keybinds.Label(Command.Skill1 + i);
            label.AddThemeFontSizeOverride("font_size", label.Text.Length > 5 ? 10 : 15);
            label.Modulate = secondary ? Colors.LightSkyBlue : Colors.White;
        }
    }

    private void Edit(Action open)
    {
        StopTouch();
        _active = _visiting = false;
        _world!.ProcessMode = ProcessModeEnum.Disabled;
        Build.PendingGear = _battle?.Run is { Secured: false } run ? run.Gear.Count : 0;
        _editing = true;
        open();
    }

    private void EndEdit()
    {
        if (!_editing || _closing || _services.Visible || _character.Visible || !IsInsideTree() || IsQueuedForDeletion()) return;
        Build.PendingGear = 0;
        _editing = false;
        bool leavingBank = _bank.GauntletOpen;
        _bank.CloseGauntlet();
        Commit(Snapshot(_hero with { Gold = Build.Gold }), () =>
        {
            if (leavingBank) Town();
            else if (_home != null) Explore();
            else
            {
                _battle!.RefreshStats();
                Resume();
            }
        });
    }

    public override void _Notification(int what)
    {
        if (TouchControls.Enabled && what == NotificationWMGoBackRequest)
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = down }, true);
        if (TouchControls.Enabled && (what == NotificationApplicationFocusOut || what == NotificationApplicationPaused) && _active && !GetTree().Paused)
            HandleCommand(Command.Pause, false, false);
        if (what != NotificationWMCloseRequest) return;
        _closing = true;
        if (_editing) Snapshot(_hero with { Gold = Build.Gold }).Save(SavePath);
    }

    private void HandleCommand(Command command, bool escape, bool ctrl)
    {
        if (_closing || _pause.Visible || _editing) return;
        if (_visiting && escape) { Explore(); return; }
        if (!_active) return;
        if (escape || command == Command.Pause)
        {
            _controls?.ResetTouches();
            if (_mobile != null) _input.Destination = null;
            _pause.InRun = _battle != null;
            _pause.Open();
            return;
        }
        if (command is >= Command.Skill1 and <= Command.Skill4)
        {
            int slot = command - Command.Skill1 + (ctrl ? SkillBook.Keys.Length : 0);
            if (Build.Skills[slot] is Skill skill && Build.Skills.ToggleAura(skill) && _home != null)
                Commit(Snapshot(_hero), () => { });
            return;
        }
        var page = Keybinds.Page(command);
        if (page != Key.None) { Edit(() => _character.Open(page)); return; }
        if (command == Command.Filter) { _pause.OpenFilter(); GetTree().Paused = true; return; }
        if (command == Command.Loot) { _pause.Filter.ToggleVisibility(); return; }
        if (_home != null)
        {
            if (command == Command.Interact) Approach(true);
            return;
        }
        if (_battle == null) return;
        if (command is >= Command.Flask1 and <= Command.Flask5)
            Build.UseFlask(command - Command.Flask1, _battle.Life, _sheet.Mana);
        if (command is Command.Trinket1 or Command.Trinket2)
            Build.UseTrinket(command - Command.Trinket1);
        if (command == Command.Interact) UseGate(_battle);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_controls != null && _active && input is InputEventScreenTouch { Pressed: true, Canceled: false } tap)
            _input.Destination = _walker.GetCanvasTransform().AffineInverse() * tap.Position;
        if (input is InputEventMouseButton { Pressed: true }) HandleCommand(Keybinds.Resolve(input), false, ((InputEventMouseButton)input).CtrlPressed);
    }
}
