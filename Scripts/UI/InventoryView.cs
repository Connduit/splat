using Godot;
using System;
using System.Linq;
using static MenuStyle;

public partial class InventoryView : Panel
{
    private readonly ItemSocket[] _bag = new ItemSocket[CharacterBuild.MaxPack];
    private readonly ItemSocket[] _rack = new ItemSocket[Enum.GetValues<GearSlot>().Length];
    private readonly Panel _card = new() { Size = new(442,322), Position = new(-458,346), Visible = false };
    private Player _player = null!;
    private CharacterBuild Build => _player.Build;
    private Button _swap = null!;
    private Button _ranges = null!;
    private bool _shift;
    private Button? _scroll;
    private Label _level = null!, _space = null!, _stats = null!, _title = null!, _detail = null!;
    private ItemSocket? _inspected;
    private Orb? _selectedOrb;
    private static readonly Color Gold = new("e4bd80");

    internal bool EquipOnClick { get; set; }
    private Action<int>? _deposit;
    public Action<Gem>? OpenGems { get; set; }
    public Action? EquipmentChanged { get; set; }

    public void Bind(Player player, Action close, Action? passives, Action<int>? deposit = null)
    {
        _player = player;
        _deposit = deposit;
        Size = new(536,688);
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight, LayoutPresetMode.KeepSize);
        Position -= new Vector2(16,0);
        AddThemeStyleboxOverride("panel", Frame("141218","967044"));
        var hero = player.GetNode<Adventurer>("Adventurer").Appearance;
        TextLine(this, "I N V E N T O R Y", 16, 23);
        _level = TextLine(this, "", 50, 15);
        var exit = ActionButton(this, "×", 472, 16, 42, close);
        exit.Size = new(42,38);
        exit.Name = "CloseBag";
        exit.TooltipText = "Close (Esc)";
        void Wear(GearSlot slot, int center, int top, int width, int height)
        {
            var socket = Socket("Worn" + slot, center - width / 2, top, width);
            socket.Size = new(width,height);
            socket.Placeholder = slot;
            _rack[(int)slot] = socket;
            if (Crafting.Base(slot) == GearSlot.Flask) return;
            var caption = TextLine(this, Crafting.Label(slot), top + height, 12);
            caption.Size = new(92,18);
            caption.Position = new(center - 46, top + height);
        }
        Wear(GearSlot.Helmet, 268, 76, 58, 48);
        Wear(GearSlot.Armor, 268, 144, 82, 70);
        Wear(GearSlot.Belt, 268, 234, 96, 36);
        Wear(GearSlot.Charm, 356, 88, 44, 44);
        Wear(GearSlot.Weapon, 71, 98, 76, 132);
        Wear(GearSlot.Offhand, 465, 98, 76, 132);
        Wear(GearSlot.Ring, 174, 151, 44, 44);
        Wear(GearSlot.Ring2, 362, 151, 44, 44);
        Wear(GearSlot.Gloves, 153, 220, 60, 56);
        Wear(GearSlot.Boots, 383, 220, 60, 56);
        Wear(GearSlot.Trinket, 71, 252, 42, 42);
        Wear(GearSlot.Trinket2, 465, 252, 42, 42);
        var flasks = CharacterBuild.FlaskSlots;
        for (int i = 0; i < flasks.Length; i++) Wear(flasks[i], 164 + i * 52, 300, 46, 46);
        var flaskLabel = TextLine(this, "FLASKS", 314, 12);
        flaskLabel.Position = new(34,314);
        flaskLabel.Size = new(90,20);
        _swap = ActionButton(this, "SwapHands", 18, 14, 136, () => { Build.SwapHands(); RefreshEquipment(); });
        _swap.Size = new(136,34);
        _swap.AddThemeFontSizeOverride("font_size", 13);
        _ranges = ActionButton(this, "Ranges", 368, 14, 92, null);
        _ranges.Size = new(92,34);
        _ranges.ToggleMode = true;
        _ranges.TooltipText = "Inspect roll ranges without equipping. Hold the Inspect rolls binding for a quick look.";
        _ranges.Toggled += on =>
        {
            _ranges.Text = on ? "Inspecting" : "Ranges";
            if (_inspected != null) Inspect(_inspected);
        };
        _stats = TextLine(this, "", 351, 15);
        _space = TextLine(this, "", 382, 15);
        for (int i = 0; i < _bag.Length; i++)
            _bag[i] = Socket((deposit == null ? "Gear" : "Deposit") + i, 22 + i%12*41, 420 + i/12*44, 39);

        if (passives != null)
        {
            var flaskHint = TextLine(this, "Flasks   ·   Use hotkeys or HUD", 586, 14);
            flaskHint.Position = new(20,586);
            flaskHint.Size = new(270,22);
            ShortcutButton(this, "Skill Tree", Command.Passives, 296, 570, 218, passives);
            _scroll = ActionButton(this, "MakeScroll", 22, 633, 266, () =>
            {
                Build.MakeScroll();
                Refresh();
            });
            _scroll.Size = new(266,36);
            _scroll.AddThemeFontSizeOverride("font_size", 14);
            var hint = TextLine(this, "Right-click gems to remove", 640, 14);
            hint.Position = new(296,640);
            hint.Size = new(218,22);
        }
        _card.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_card);
        _title = TextLine(_card, "", 16, 20);
        _detail = TextLine(_card, "", 52, 15);
        _detail.Name = "ItemDetails";
        _detail.AddThemeConstantOverride("line_spacing", 6);
        VisibilityChanged += () =>
        {
            if (!IsVisibleInTree())
            {
                _selectedOrb = null;
                _shift = false;
                _inspected = null;
                _ranges.ButtonPressed = false;
                _card.Hide();
            }
        };
        Refresh();
    }

    internal static Label TextLine(Control parent, string text, int y, int size)
    {
        var label = new Label { Text = text, Position = new(0,y), Size = new(parent.Size.X,22),
            HorizontalAlignment = HorizontalAlignment.Center, Modulate = Gold, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(label);
        return label;
    }

    private ItemSocket Socket(string name, int x, int y, int size)
    {
        var socket = new ItemSocket { Name = name, Position = new(x,y), Size = new(size,size), Flat = true };
        AddChild(socket);
        socket.Pressed += () =>
        {
            if (!EquipOnClick && _selectedOrb == null && _deposit != null && socket.Placeholder == null)
            {
                _deposit(Array.IndexOf(_bag, socket));
                return;
            }
            if (socket.Item == null)
            {
                if (Build.GemAt(Array.IndexOf(_bag, socket)) is Gem gem) OpenGems?.Invoke(gem);
                return;
            }
            if (_selectedOrb is Orb orb)
            {
                var target = socket.Item;
                if (Build.Equipped(target)) _space.Text = "Unequip the item first. Choose a backpack item.";
                else if (!target.Identified) _space.Text = "Identify the item before applying an orb.";
                else if (!Build.ApplyOrb(orb, target)) _space.Text = $"Choose a {Crafting.Requires(orb)} item for the {orb} orb.";
                else
                {
                    _selectedOrb = null;
                    RefreshEquipment();
                    Inspect(socket);
                }
                return;
            }
            if (_ranges.ButtonPressed)
            {
                Inspect(socket);
                return;
            }
            var item = socket.Item;
            if (!item.Identified)
            {
                if (Build.Identify(item))
                {
                    RefreshEquipment();
                    Inspect(socket);
                }
                else _space.Text = "Craft a scroll for 2 iron or buy one from Mara for 2 gold.";
                return;
            }
            bool changed = Build.Toggle(item);
            RefreshEquipment();
            if (!changed) _space.Text = item.Slot == GearSlot.Offhand && Build.HandsFull ? "Remove the two-handed weapon first." : !Build.MeetsRequirements(item) ? $"Requires {item.Requirements}" : "Free backpack space for returning gear.";
        };
        socket.MouseEntered += () => Inspect(socket);
        socket.FocusEntered += () => Inspect(socket);
        socket.MouseExited += () => Dismiss(socket);
        socket.FocusExited += () => Dismiss(socket);
        return socket;
    }

    internal bool CanSocket(Gear item, int index, Gem gem) => CanDrag && Build.Skills.CanSocket(item, index, gem);

    internal void SocketGem(Gear item, int index, Gem gem)
    {
        if (Build.Skills.Socket(item, index, gem)) RefreshEquipment();
    }

    internal bool CanDrag => _selectedOrb == null && !_ranges.ButtonPressed;

    internal bool CanDrop(Gear item, GearSlot? slot) => CanDrag &&
        (slot is GearSlot target ? Build.CanEquip(item, target) : Build.CanUnequip(item));

    internal void Drop(Gear item, GearSlot? slot)
    {
        if (Build.Toggle(item, slot)) RefreshEquipment();
    }

    private void Dismiss(ItemSocket socket)
    {
        if (_inspected != socket) return;
        _inspected = null;
        _card.Hide();
    }

    private void Inspect(ItemSocket socket)
    {
        if (socket.StackOrb is Orb orb)
        {
            _inspected = socket;
            _title.Text = socket.AccessibilityName;
            _title.Modulate = Gold;
            _card.AddThemeStyleboxOverride("panel", Frame("100f16", "e4bd80"));
            _detail.Text = $"{Crafting.OrbEffect(orb)}\n\nRight-click to select this orb.\nLeft-click identified {Crafting.Requires(orb)} gear in your bag.\n\nEsc cancels targeting.";
            ShowDetails();
            return;
        }
        if (socket.Item is not Gear item)
        {
            Dismiss(socket);
            return;
        }
        if (Keybinds.Held(Command.Ranges)) _shift = true;
        _inspected = socket;
        var tint = LootDrop.Tint(item.Quality);
        _card.AddThemeStyleboxOverride("panel", Frame("100f16", tint.ToHtml(false)));
        _title.Text = item.Name;
        _title.Modulate = tint;
        string properties = item.Modifiers(_shift || _ranges.ButtonPressed);
        if (_shift && item.Identified && !Build.Equipped(item))
        {
            var replaced = new[] { Build.Worn(Build.Target(item)) ?? Build.Worn(Crafting.Base(item.Slot)), item.TwoHanded ? Build.Worn(GearSlot.Offhand) : null }
                .OfType<Gear>().ToArray();
            if (replaced.Length > 0)
            {
                var next = GearRoll.FromBonus(item.EffectiveBonus(Build.Stats));
                var old = replaced.SelectMany(g => GearRoll.FromBonus(g.EffectiveBonus(Build.Stats))).ToArray();
                var changes = Enum.GetValues<GearStat>().Select(stat =>
                {
                    int delta = next.Where(r => r.Stat == stat).Sum(r => r.Value) - old.Where(r => r.Stat == stat).Sum(r => r.Value);
                    string unit = GearRoll.IsPercent(stat) ? "%" : "";
                    return delta == 0 ? "" : $"{GearRoll.Label(stat)} {delta:+0;-0}{unit}";
                }).Where(s => s != "").ToArray();
                properties += "\n\nCompared with " + string.Join(" + ", replaced.Select(g => g.Name)) +
                    "\n" + (changes.Length == 0 ? "Same stats" : string.Join("\n", changes.Chunk(2).Select(row => string.Join("   ", row))));
            }
        }
        string sockets = Crafting.Base(item.Slot) == GearSlot.Flask
            ? $"{item.FlaskEffect} · {item.Charges}/{Gear.MaxCharges} charges"
            : item.SocketCount > 0 ? $"{item.SocketCount} linked sockets" : "";
        _detail.Text = $"{item.TypeLabel}   ·   {item.Requirements}{(sockets == "" ? "" : "\n" + sockets)}\n\n{properties}";
        ShowDetails();
    }

    private void ShowDetails()
    {
        _detail.Size = new(_card.Size.X, _detail.GetMinimumSize().Y);
        _card.Size = new(_card.Size.X, _detail.Position.Y + _detail.Size.Y + 18);
        _card.Position = new(-458, Mathf.Min(346, Size.Y - _card.Size.Y - 14));
        _card.Show();
    }

    public bool HandleTargeting(InputEvent input)
    {
        if (input.IsActionPressed("ui_cancel") && _selectedOrb != null)
            _selectedOrb = null;
        else if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click)
        {
            if (_selectedOrb == null)
            {
                foreach (var rack in _rack.Concat(_bag))
                {
                    if (rack.Item is not Gear item || !rack.GetGlobalRect().HasPoint(click.Position)) continue;
                    for (int i = 0; i < item.SocketCount; i++)
                    {
                        if (item.Sockets[i] is not Gem gem ||
                            click.Position.DistanceTo(rack.GlobalPosition + rack.GemPosition(i)) > 10) continue;
                        if (Build.BagFull) _space.Text = "Free a backpack slot before removing a gem.";
                        else
                        {
                            Build.Skills.Remove(item, i);
                            Refresh();
                            _space.Text = $"{gem.Name} returned to backpack.";
                        }
                        return true;
                    }
                }
            }
            var hit = _bag.FirstOrDefault(slot => slot.GetGlobalRect().HasPoint(click.Position));
            if (hit?.StackOrb == null && _selectedOrb == null) return false;
            _selectedOrb = hit?.StackOrb == _selectedOrb ? null : hit?.StackOrb;
        }
        else return false;
        Refresh();
        return true;
    }

    private void RefreshEquipment()
    {
        if (EquipmentChanged != null) EquipmentChanged();
        else Refresh();
    }

    internal void MarkOffered(System.Collections.Generic.List<Gear> offered)
    {
        foreach (var slot in _bag)
            if (slot.Item is Gear gear && offered.Contains(gear)) slot.Modulate = new Color("81776c");
    }

    public void Refresh(bool canDeposit = true)
    {
        var hero = _player.GetNode<Adventurer>("Adventurer").Appearance;
        _swap.Text = Build.SecondSet ? "Set II  →  Swap I" : "Set I  →  Swap II";
        _swap.TooltipText = $"Reserve: {Build.Reserve(GearSlot.Weapon)?.Name ?? "empty"} / {Build.Reserve(GearSlot.Offhand)?.Name ?? "empty"}\nGems stay in their weapons.";
        _swap.Disabled = Build.BlockedReserve != null;
        if (Build.BlockedReserve is Gear blocked) _swap.TooltipText += $"\n{blocked.Name} requires {blocked.Requirements}";
        _level.Text = $"{hero.Name}   ·   {hero.Class}   ·   {Build.Progress}";
        _stats.Text = $"Phys dmg {Build.PhysicalDamage} · Spell dmg {Build.SpellDamage} · Armor {Build.Armor} · Move speed {_player.MovementSpeed:0} · HP {_player.Health.Current}/{_player.Health.Maximum}";
        _space.Text = $"B A C K P A C K     {Build.UsedSlots} / {Build.PackSize}    ·    {Build.Gold} gold    ·    {Build.Materials}";
        if (_selectedOrb is Orb selected)
            _space.Text = $"{selected}   ·   Left-click {Crafting.Requires(selected)} gear in your bag   ·   Esc cancels";
        if (_scroll != null)
        {
            _scroll.Text = $"Make scroll · 2 iron     Owned ×{Build.Scrolls}";
            _scroll.Disabled = !Build.CanCarry(Currency.Scroll) || !Build.Supplies.Covers(CharacterBuild.ScrollCost);
        }
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            var rack = _rack[(int)slot];
            var item = Build.Worn(slot);
            rack.Display(item, false);
            rack.TooltipText = item == null ? "" : string.Join("\n", item.Sockets.Select((gem, i) =>
                gem == null ? "" : $"{i + 1} · {gem.Name} · {gem.Progress}").Where(line => line != ""));
        }
        _rack[(int)GearSlot.Offhand].Text = Build.HandsFull ? "2H" : "";
        for (int i = 0; i < _bag.Length; i++)
        {
            _bag[i].Visible = i < Build.PackSize - Build.PendingGear;
            var item = Build.Items.ElementAtOrDefault(i);
            _bag[i].Display(item, false);
            _bag[i].TooltipText = item?.HasGems == true ? string.Join("\n", item.Sockets.OfType<Gem>()
                .Select(g => $"{g.Name} · {g.Progress}")) : "";
            if (Build.StackAt(i) is Currency stack) _bag[i].DisplayStack(stack, Build.Amount(stack));
            var slot = _bag[i];
            var gem = Build.GemAt(i);
            if (gem != null) slot.DisplayGem(gem);
            if (_deposit != null)
            {
                slot.Disabled = (_selectedOrb == null && !canDeposit) || (item == null && gem == null && Build.StackAt(i) == null);
                slot.MouseDefaultCursorShape = slot.Disabled ? CursorShape.Arrow : CursorShape.PointingHand;
            }
            if (slot.StackOrb is Orb orb)
            {
                slot.Disabled = false;
                slot.TooltipText += $"\n{Crafting.OrbEffect(orb)}\nRight-click, then left-click unequipped {Crafting.Requires(orb)} gear.";
            }
            slot.Modulate = _selectedOrb is Orb pending
                ? slot.StackOrb == pending || (item is { Identified: true } && item.Quality == Crafting.Requires(pending))
                    ? Colors.White : new Color("777777")
                : item != null && !Build.MeetsRequirements(item) ? new Color("ff8888") : Colors.White;
        }
        if (_inspected != null) Inspect(_inspected);
    }

    internal Vector2 Pointer { get; private set; }
    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouse mouse) Pointer = mouse.Position;
        if (!IsVisibleInTree() || input.IsEcho() || Keybinds.Resolve(input) != Command.Ranges) return;
        _shift = input.IsPressed();
        if (_inspected != null) Inspect(_inspected);
    }

    public override void _Draw()
    {
        var brass = new Color("80603f");
        DrawRect(new Rect2(7,7,522,674),brass,false);
        DrawCircle(new(268,185), 105, new Color("211b24"));
        DrawArc(new(268,185), 105, 0, Mathf.Tau, 96, new Color("564330"), 1, true);
        foreach (int side in new[] {-1,1})
        {
            DrawPolyline([new(268,105),new(268+side*110,174),new(268+side*115,245)],
                new Color("684d35"),2,true);
            DrawLine(new(268+side*110,174), new(268+side*196,174), brass);
        }
        foreach (int y in new[] { 375, 554 })
        {
            DrawLine(new(24,y),new(206,y),brass);
            DrawLine(new(330,y),new(512,y),brass);
        }
    }
}
