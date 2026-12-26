using Godot;
using System;
using System.Linq;
using static MenuStyle;

public partial class GemView : Panel
{
    private Player _player = null!;
    private SkillBook Book => _player.Build.Skills;
    private Gem? _selected;
    private int _gearPage;
    private string _supportQuery = "";
    private Control _page = null!;
    private Label _hint = null!;

    public void Bind(Player player, Action close)
    {
        _player = player;
        Size = new(1120, 650);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        AddThemeStyleboxOverride("panel", Frame("15121c", "bd9058"));
        LabelAt(this, "LINKED GEMS", 32, 26, 24);
        LabelAt(this, "Drag or select a gem to socket it. Right-click to remove.", 240, 34);
        ActionButton(this, "Close", 980, 15, 110, close);
        _hint = LabelAt(this, "", 32, 600);
        Refresh();
    }

    private static Label LabelAt(Control page, string text, int x, int y, int size = 15)
    {
        var label = new Label { Text = text, Position = new(x,y), Modulate = new Color("edc68e") };
        label.AddThemeFontSizeOverride("font_size", size);
        page.AddChild(label);
        return label;
    }

    private Button Choice(string id, string title, int x, int y, int width, Action action, bool active = false)
    {
        var button = ActionButton(_page, id, x, y, width, action, active);
        button.ClipText = true;
        button.Text = title;
        button.AddThemeFontSizeOverride("font_size", 14);
        button.Size = new(width,52);
        return button;
    }

    private static void Bound(Label label, int width)
    {
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        label.Size = new(width, label.Size.Y);
        label.TooltipText = label.Text;
    }

    private static void Drag(Button button, Gem gem)
    {
        button.SetDragForwarding(Callable.From<Vector2, Variant>(_ =>
        {
            var preview = new ItemSocket { Size = new(58,58), Flat = true, Preview = true };
            preview.DisplayGem(gem);
            button.SetDragPreview(preview);
            return button;
        }), default, default);
    }

    private readonly System.Collections.Generic.Dictionary<Button, Gem> _loose = new();
    private void Offer(Button button, Gem gem)
    {
        _loose.Add(button, gem);
        Drag(button, gem);
    }

    private void Accept(Button button, Gear gear, int index)
    {
        Gem? Dragged(Variant data) => data.VariantType == Variant.Type.Object &&
            data.AsGodotObject() is Button source && _loose.TryGetValue(source, out var gem) ? gem : null;
        button.SetDragForwarding(default,
            Callable.From<Vector2, Variant, bool>((_, data) => Dragged(data) is Gem gem && Book.CanSocket(gear, index, gem)),
            Callable.From<Vector2, Variant>((_, data) =>
            {
                if (Dragged(data) is Gem gem && Book.Socket(gear, index, gem)) Refresh();
            }));
    }

    public void Refresh()
    {
        _selected = null;
        Render("Buy gems from Mara. Socketed gems earn full kill XP. Removing a gem keeps its level and XP.");
    }

    internal void Select(Gem gem)
    {
        _selected = gem;
        Render(gem.Active == null ? $"{gem.Name}   ·   {SkillBook.Description(gem.Modifier, gem.Level)}   ·   Choose an empty socket."
            : $"{gem.Name}   ·   Choose an empty socket on equipped gear.");
    }

    private void Render(string message)
    {
        _loose.Clear();
        if (_page != null)
        {
            RemoveChild(_page);
            _page.QueueFree();
        }
        _page = new Control { Position = new(0,76), Size = new(1120,510), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_page);
        _hint.Text = message;
        Bound(_hint, 1056);
        var slots = Enum.GetValues<GearSlot>().Where(slot => _player.Build.Worn(slot)?.SocketCount > 0).ToArray();
        const int rows = 3;
        int pages = Math.Max(1, (slots.Length + rows - 1) / rows);
        _gearPage = Math.Min(_gearPage, pages - 1);
        if (slots.Length == 0) LabelAt(_page, "Equip a weapon or armor in your inventory to start socketing gems.", 32, 70);
        if (pages > 1)
            Choice("GemPage", $"Gear {_gearPage + 1}/{pages}  →", 805, -61, 160, () =>
            {
                _gearPage = (_gearPage + 1) % pages;
                Render(message);
            });
        int gearRow = 0;
        foreach (var slot in slots.Skip(rows * _gearPage).Take(rows))
        {
            int y = gearRow++ * 73;
            var gear = _player.Build.Worn(slot)!;
            Bound(LabelAt(_page, $"{Crafting.Label(slot)}\n{gear.Name}", 32, y + 3), 176);
            for (int i = 0; i < gear.SocketCount; i++)
            {
                int index = i;
                int x = 218 + 147 * i;
                var gem = gear.Sockets[i];
                if (i > 0) _page.AddChild(new ColorRect { Color = new("bb935f"), Position = new(x-12,y+25), Size = new(12,3) });
                var button = Choice($"Socket{slot}{i}", gem == null ? "+ Empty" : $"{(gem.Modifier == Support.GreaterMultipleProjectiles ? "GMP" : gem.Modifier == Support.MeleePhysical ? "Melee Physical" : gem.Name)}\n{gem.Progress}", x, y, 135, () =>
                {
                    if (gem != null && _player.Build.BagFull)
                    {
                        _hint.Text = "Free a backpack slot before removing a gem.";
                        return;
                    }
                    if (gem != null) Book.Remove(gear, index);
                    else if (_selected == null || !Book.Socket(gear, index, _selected))
                    {
                        _hint.Text = "Select a gem first. Each support can appear once per item.";
                        return;
                    }
                    Refresh();
                }, false);
                if (gem != null)
                {
                    button.ButtonMask = MouseButtonMask.Left | MouseButtonMask.Right;
                    button.Modulate = SupportGrid.Tint(gem.Attribute);
                }
                else Accept(button, gear, index);
                button.AddThemeFontSizeOverride("font_size", 11);
                if (gem?.Active is Skill skill) button.TooltipText = $"{gem.Name} · {gem.Progress}\n" + (SkillBook.IsAura(skill) ? (Book.AuraEnabled(skill) ? "On · 25% mana reserved" : "Off · no mana reserved") : $"Supports · {Book.Linked(skill)}");
                else if (gem != null)
                {
                    bool linked = gear.Sockets.Any(g => g?.Active is Skill s && SkillBook.Compatible(s, gem.Modifier));
                    button.TooltipText = $"{gem.Name} · {gem.Progress}\n" + SkillBook.Description(gem.Modifier, gem.Level) + (linked ? "" : "\nNo compatible active gem in this row.");
                }
            }
        }
        LabelAt(_page, "ACTIVE GEMS   /   Select a stored gem or assign a key", 32, 217);
        int row = 0;
        foreach (var skill in SkillBook.SortedSkills)
        {
            int y = 245 + row++ * 27;
            var info = Book.Effective(skill);
            var gem = Book.ActiveGem(skill);
            var source = Book.Source(skill);
            var pick = Choice("Gem" + skill, gem == null ? info.Name : $"{info.Name} · {gem.Level}", 32, y, 142, () => Select(gem!), gem != null && _selected == gem);
            pick.Modulate = SupportGrid.Tint(SkillBook.AttributeOf(skill));
            pick.AddThemeFontSizeOverride("font_size", 12);
            pick.Size = new(142,25);
            pick.TooltipText = $"{info.Description} {Book.Preview(skill, _player.Stats, _player.Build.DamageFor(skill))}";
            pick.Disabled = gem == null || Book.Socketed(gem);
            if (!pick.Disabled) Offer(pick, gem!);
            Bound(LabelAt(_page, !Book.Known(skill) ? $"Mara   ·   {info.Price} gold" : source == null ? (Book.Socketed(gem!) ? "In unequipped gear" : gem!.Progress) :
                SkillBook.IsAura(skill) ? (Book.AuraEnabled(skill) ? "On · 25% reserved" : "Off · reserves 25%") :
                $"{_player.Build.Target(source)} · {info.Mana} MP · {info.Cooldown:0.##}s", 187, y + 3, 12), 178);
            if (source == null) continue;
            if (SkillBook.IsAura(skill))
            {
                bool active = Book.AuraEnabled(skill);
                var toggle = Choice("Toggle" + skill, active ? "Turn off" : "Turn on", 370, y, 190,
                    () => { Book.ToggleAura(skill); Refresh(); }, active);
                toggle.Size = new(190, 25);
                toggle.TooltipText = info.Description;
                continue;
            }
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int key = i;
                var bind = Choice($"Bind{skill}{i}", Keybinds.Label(Command.Skill1 + i), 370 + i*49, y, 44,
                    () =>
                    {
                        int offset = Book.UseSecondaryBar && Input.IsKeyPressed(Key.Ctrl) ? SkillBook.Keys.Length : 0;
                        Book.Equip(skill, key + offset);
                        Refresh();
                    }, Book[i] == skill);
                if (Book.UseSecondaryBar && Book[i + SkillBook.Keys.Length] == skill)
                    bind.Text = "Ctrl+" + bind.Text;
                bind.TooltipText = Book.UseSecondaryBar ? "Click to assign or Ctrl-click for the second bar." : bind.Text;
                bind.AddThemeFontSizeOverride("font_size", bind.Text.Length > 2 ? 10 : 12);
                bind.Size = new(44,25);
            }
        }
        LabelAt(_page, "SUPPORTS   /   Red STR   ·   Green DEX   ·   Blue INT", 600, 217);
        SupportGrid.Populate(_page, new(600,247), 492, 264, _supportQuery, value => _supportQuery = value, (row, support) =>
        {
            var gem = Book.Stored(support);
            int count = Book.Copies(support).Count(g => !Book.Socketed(g));
            var shown = gem ?? Book.Copies(support).FirstOrDefault();
            var pick = SupportGrid.Icon(row, "Support", support, count, () => Select(gem!), shown, gem != null && _selected == gem);
            pick.Disabled = gem == null;
            if (gem != null) Offer(pick, gem);
        });
    }
}
