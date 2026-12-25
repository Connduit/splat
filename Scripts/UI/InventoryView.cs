using Godot;
using System;
using System.Linq;
using static MenuStyle;

public partial class InventoryView : Panel
{
    private readonly ItemSocket[] _bag = new ItemSocket[CharacterBuild.Capacity];
    private readonly ItemSocket[] _rack = new ItemSocket[Enum.GetValues<GearSlot>().Length];
    private readonly Panel _card = new() { Size = new(442,284), Position = new(-458,346), Visible = false };
    private Player _player = null!;
    private CharacterBuild Build => _player.Build;
    private Button _swap = null!;
    private Button _drink = null!;
    private Label _level = null!, _space = null!, _stats = null!, _title = null!, _detail = null!;
    private ItemSocket? _inspected;
    private static readonly Color Gold = new("e4bd80");

    public void Bind(Player player, Action close, Action passives)
    {
        _player = player;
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
        GearSlot[] layout = [
            GearSlot.Weapon, GearSlot.Helmet, GearSlot.Armor, GearSlot.Charm, GearSlot.Offhand,
            GearSlot.Gloves, GearSlot.Ring, GearSlot.Belt, GearSlot.Ring2, GearSlot.Boots,
            GearSlot.Flask, GearSlot.Flask2, GearSlot.Flask3, GearSlot.Flask4, GearSlot.Flask5
        ];
        for (int i = 0; i < layout.Length; i++)
        {
            var type = layout[i];
            int x = 47 + i % 5 * 98, y = 89 + i / 5 * 78;
            _rack[(int)type] = Socket("Worn" + type, x, y, 50);
            var caption = TextLine(this, Crafting.Label(type), y + 50, 13);
            caption.Size = new(96,20);
            caption.Position = new(x - 23, y + 50);
        }
        _swap = ActionButton(this, "SwapHands", 18, 14, 136, () => { Build.SwapHands(); Refresh(); });
        _swap.Size = new(136,34);
        _swap.AddThemeFontSizeOverride("font_size", 13);
        _stats = TextLine(this, "", 333, 15);
        _space = TextLine(this, "", 382, 15);
        for (int i = 0; i < _bag.Length; i++)
            _bag[i] = Socket("Gear" + i, 22 + i%8*62, 420 + i/8*62, 58);

        _drink = ActionButton(this, "Drink", 22, 570, 260, () =>
        {
            Build.Drink(_player.Health);
            Refresh();
        }, true);
        ActionButton(this, "Passives [P]", 296, 570, 218, passives);
        TextLine(this, "Hover to compare   ·   Click to equip or remove", 636, 14);
        AddChild(_card);
        _title = TextLine(_card, "", 16, 20);
        _detail = TextLine(_card, "", 52, 15);
        _detail.Name = "Comparison";
        _detail.AddThemeConstantOverride("line_spacing", 6);
        VisibilityChanged += () =>
        {
            if (!IsVisibleInTree())
            {
                _inspected = null;
                _card.Hide();
            }
        };
        Refresh();
    }

    private static Label TextLine(Control parent, string text, int y, int size)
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
            if (socket.Item == null) return;
            var item = socket.Item;
            bool changed = Build.Toggle(item);
            Refresh();
            if (!changed) _space.Text = Build.Level < item.RequiredLevel ? $"Requires level {item.RequiredLevel}" : "Backpack full. Free a slot or swap gear directly.";
        };
        socket.MouseEntered += () => Inspect(socket);
        socket.FocusEntered += () => Inspect(socket);
        socket.MouseExited += () => Dismiss(socket);
        socket.FocusExited += () => Dismiss(socket);
        return socket;
    }

    private void Dismiss(ItemSocket socket)
    {
        if (_inspected != socket) return;
        _inspected = null;
        _card.Hide();
    }

    private void Inspect(ItemSocket socket)
    {
        if (socket.Item is not Gear item)
        {
            Dismiss(socket);
            return;
        }
        _inspected = socket;
        var tint = LootDrop.Tint(item.Quality);
        _card.AddThemeStyleboxOverride("panel", Frame("100f16", tint.ToHtml(false)));
        _title.Text = item.Name;
        _title.Modulate = tint;
        var worn = Build.Worn(Build.Target(item));
        bool active = worn == item;
        var before = worn?.Bonus ?? new Bonus();
        var after = active ? new Bonus() : item.Bonus;
        var changes = new Bonus(after.Power-before.Power, after.Guard-before.Guard, after.Haste-before.Haste);
        string sockets = item.SocketCount == 0 ? "Passive ward flask" : $"{item.SocketCount} linked sockets   [G]";
        string action = Build.Level < item.RequiredLevel ? $"Locked until level {item.RequiredLevel}" :
            active ? "Click to remove" : "Click to equip";
        _detail.Text = $"{item.Quality} {Crafting.Label(item.Slot)}   ·   Requires level {item.RequiredLevel}   ·   {Trade.Value(item)} gold\n{item.Bonus.Description}\n\n" +
            (active ? "On removal" : $"Replacing   {worn?.Name ?? "empty slot"}") +
            $"\n{changes.Power:+0;-0;0} damage   {changes.Guard:+0;-0;0} armor   {changes.Haste:+0;-0;0}% speed\n" +
            $"Resistance   {after.Fire-before.Fire:+0;-0;0}% fire   {after.Lightning-before.Lightning:+0;-0;0}% lightning   " +
            $"{after.Cold-before.Cold:+0;-0;0}% cold   {after.Chaos-before.Chaos:+0;-0;0}% chaos\n{sockets}\n{action}";
        _card.Show();
    }

    public void Refresh()
    {
        var hero = _player.GetNode<Adventurer>("Adventurer").Appearance;
        _swap.Text = Build.SecondSet ? "Set II  →  Swap I" : "Set I  →  Swap II";
        _swap.TooltipText = $"Reserve: {Build.Reserve(GearSlot.Weapon)?.Name ?? "empty"} / {Build.Reserve(GearSlot.Offhand)?.Name ?? "empty"}\nSwapping returns hand gems to storage.";
        _level.Text = $"{hero.Name}   ·   {hero.Class}   ·   Level {Build.Level}   ·   {Build.Experience}/{Build.NextLevel} XP";
        _stats.Text = $"Damage  {_player.AttackDamage:0.##}     /     Armor  {Build.Armor}     /     Speed  {_player.MovementSpeed:0}     /     HP  {_player.Health.Current}/{_player.Health.Maximum}";
        _space.Text = $"B A C K P A C K     {Build.Items.Count} / {_bag.Length}    ·    {Build.Gold} gold    ·    {Build.Materials}";
        _drink.Text = $"Health potion   ×{Build.Potions}    (+35)";
        _drink.Disabled = Build.Potions == 0 || _player.Health.Current == _player.Health.Maximum;
        foreach (var slot in Enum.GetValues<GearSlot>())
            _rack[(int)slot].Display(Build.Worn(slot), false);
        for (int i = 0; i < _bag.Length; i++)
        {
            var item = Build.Items.ElementAtOrDefault(i);
            _bag[i].Display(item, false);
            _bag[i].Modulate = item?.RequiredLevel > Build.Level ? new Color("ff8888") : Colors.White;
        }
        if (_inspected != null) Inspect(_inspected);
    }

    public override void _Draw()
    {
        var brass = new Color("80603f");
        DrawRect(new Rect2(7,7,522,674),brass,false);
        foreach (int y in new[] { 83, 319, 368, 554 })
        {
            DrawLine(new(24,y),new(206,y),brass);
            DrawLine(new(330,y),new(512,y),brass);
        }
    }
}
