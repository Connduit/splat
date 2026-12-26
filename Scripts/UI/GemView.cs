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
        LabelAt(this, "Select a gem, then an empty socket. Right-click a gem to remove it.", 240, 34);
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
        button.Text = title;
        button.Size = new(width,52);
        button.AddThemeFontSizeOverride("font_size", 14);
        return button;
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
        if (_page != null)
        {
            RemoveChild(_page);
            _page.QueueFree();
        }
        _page = new Control { Position = new(0,76), Size = new(1120,510), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_page);
        _hint.Text = message;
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
            LabelAt(_page, $"{Crafting.Label(slot)}\n{gear.Name}", 32, y + 3);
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
                button.AddThemeFontSizeOverride("font_size", 11);
                if (gem?.Active is Skill skill) button.TooltipText = $"Supports · {Book.Linked(skill)}";
                else if (gem != null)
                {
                    bool linked = gear.Sockets.Any(g => g?.Active is Skill s && SkillBook.Compatible(s, gem.Modifier));
                    button.TooltipText = SkillBook.Description(gem.Modifier, gem.Level) + (linked ? "" : "\nNo compatible active gem in this row.");
                }
            }
        }
        LabelAt(_page, "ACTIVE GEMS   /   Select a stored gem or assign a key", 32, 217);
        int row = 0;
        foreach (var skill in SkillBook.SortedSkills)
        {
            int y = 248 + row++ * 38;
            var info = Book.Effective(skill);
            var gem = Book.ActiveGem(skill);
            var source = Book.Source(skill);
            var pick = Choice("Gem" + skill, gem == null ? info.Name : $"{info.Name} · {gem.Level}", 32, y, 142, () => Select(gem!), gem != null && _selected == gem);
            pick.Modulate = SupportGrid.Tint(SkillBook.AttributeOf(skill));
            pick.Size = new(142,36);
            pick.TooltipText = $"{info.Description} {Book.Preview(skill, _player.Stats, _player.Build.DamageFor(skill))}";
            pick.AddThemeFontSizeOverride("font_size", 12);
            pick.Disabled = gem == null || Book.Socketed(gem);
            LabelAt(_page, !Book.Known(skill) ? $"Mara   ·   {info.Price} gold" : source == null ? (Book.Socketed(gem!) ? "In unequipped gear" : gem!.Progress) :
                $"{_player.Build.Target(source)}   ·   {info.Mana} MP   ·   {info.Cooldown:0.##}s\n{Book.Preview(skill, _player.Stats, _player.Build.DamageFor(skill))}", 187, y, 12);
            if (source == null) continue;
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int key = i;
                var bind = Choice($"Bind{skill}{i}", Keybinds.Label(Command.Skill1 + i), 370 + i*49, y, 44,
                    () => { Book.Equip(skill, key); Refresh(); }, Book[i] == skill);
                bind.ClipText = true;
                bind.TooltipText = bind.Text;
                if (bind.Text.Length > 2) bind.AddThemeFontSizeOverride("font_size", 10);
                bind.Size = new(44,36);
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
        });
    }
}
