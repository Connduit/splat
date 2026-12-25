using Godot;
using System;
using System.Linq;
using static MenuStyle;

public partial class GemView : Panel
{
    private Player _player = null!;
    private SkillBook Book => _player.Build.Skills;
    private Gem? _selected;
    private int _rack;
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
        LabelAt(this, "Select a gem, then an empty socket. Click a filled socket to remove its gem.", 240, 34);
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

    private void Select(Gem gem)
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
        var slots = Enum.GetValues<GearSlot>().Where(s => Crafting.Base(s) != GearSlot.Flask).ToArray();
        var pages = (slots.Length + 2) / 3;
        var cycle = Choice("GemPage", $"Gear {_rack + 1}/{pages}  →", 890, 209, 170, () =>
        {
            _rack = (_rack + 1) % pages;
            Render(message);
        });
        cycle.Size = new(170,32);
        int gearRow = 0;
        foreach (var slot in slots.Skip(3 * _rack).Take(3))
        {
            int y = gearRow++ * 73;
            var gear = _player.Build.Worn(slot);
            LabelAt(_page, $"{Crafting.Label(slot)}\n{gear?.Name ?? "Equip with I"}", 32, y + 3);
            if (gear == null) continue;
            for (int i = 0; i < gear.SocketCount; i++)
            {
                int index = i;
                int x = 235 + 172 * i;
                var gem = gear.Sockets[i];
                if (i > 0) _page.AddChild(new ColorRect { Color = new("bb935f"), Position = new(x-22,y+25), Size = new(22,3) });
                var button = Choice($"Socket{slot}{i}", gem == null ? "+ Empty" : $"{gem.Name}\n{gem.Progress}", x, y, 150, () =>
                {
                    if (gem != null) Book.Remove(gear, index);
                    else if (_selected == null || !Book.Socket(gear, index, _selected))
                    {
                        _hint.Text = "Select a gem first. Each support can appear once per item.";
                        return;
                    }
                    Refresh();
                }, gem?.Active != null);
                button.AddThemeFontSizeOverride("font_size", 12);
                if (gem?.Active is Skill skill) button.TooltipText = $"Supports · {Book.Linked(skill)}";
                else if (gem != null)
                {
                    bool linked = gear.Sockets.Any(g => g?.Active is Skill s && SkillBook.Compatible(s, gem.Modifier));
                    button.Modulate = new Color(linked ? "92e9c6" : "d49a8a");
                    button.TooltipText = SkillBook.Description(gem.Modifier, gem.Level) + (linked ? "" : "\nNo compatible active gem in this row.");
                }
            }
        }
        LabelAt(_page, "ACTIVE GEMS   /   Select a stored gem or assign a key", 32, 217);
        foreach (var skill in Enum.GetValues<Skill>())
        {
            int y = 248 + (int)skill * 52;
            var info = Book.Effective(skill);
            var gem = Book.ActiveGem(skill);
            var source = Book.Source(skill);
            var pick = Choice("Gem" + skill, gem == null ? info.Name : $"{info.Name} · {gem.Level}", 32, y, 142, () => Select(gem!), gem != null && _selected == gem);
            pick.Size = new(142,44);
            pick.AddThemeFontSizeOverride("font_size", 12);
            pick.Disabled = !Book.Known(skill) || source != null;
            LabelAt(_page, !Book.Known(skill) ? $"Mara   ·   {info.Price} gold" : source == null ? gem!.Progress :
                $"{_player.Build.Target(source)}   ·   {info.Mana} MP   ·   {info.Cooldown:0.##}s\n{Book.Preview(skill, _player.Stats, _player.Build.Damage)}", 187, y+2, 13);
            if (source == null) continue;
            for (int i = 0; i < SkillBook.Keys.Length; i++)
            {
                int key = i;
                var bind = Choice($"Bind{skill}{i}", SkillBook.Keys[i].ToString(), 370 + i*49, y, 44,
                    () => { Book.Equip(skill, key); Refresh(); }, Book[i] == skill);
                bind.Size = new(44,44);
            }
        }
        LabelAt(_page, "SUPPORTS   /   Green links are active", 600, 217);
        SupportList(_page, new(600,247), 492, 264, _supportQuery, value => _supportQuery = value, (row, support) =>
        {
            var gem = Book.Stored(support);
            int count = Book.Copies(support).Count(g => !Book.Socketed(g));
            var pick = ActionButton(row, "Support" + support, 0, 0, 112, () => Select(gem!), gem != null && _selected == gem);
            pick.Text = $"{support} ×{count}";
            pick.AddThemeFontSizeOverride("font_size", 14);
            pick.Size = new(112,40);
            pick.Disabled = gem == null;
            var shown = gem ?? Book.Copies(support).FirstOrDefault();
            string state = shown?.Progress ?? $"Mara · {SkillBook.Price(support)} gold";
            LabelAt(row, $"{state}\n{SkillBook.Description(support, shown?.Level ?? 1)}", 122, 1, 12);
        });
    }
}
