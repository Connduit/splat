using Godot;
using System;
using System.Linq;

public partial class InventoryView : CanvasLayer
{
    public EnemyArena? Arena { get; init; }
    public GameShell? Hub { get; init; }
    public Player Player { get; init; } = null!;
    private Loadout Gear => Player.Gear;
    private readonly ColorRect _panel = new() { Color = new("101523fa"), Size = new(1280, 720) };
    private readonly ItemGenerator _generator = new(Random.Shared.Next());
    private static readonly ItemCategory[] Categories = [ItemCategory.Equipment, ItemCategory.Weapon,
        ItemCategory.Armor, ItemCategory.Shield, ItemCategory.Accessory, ItemCategory.Offhand];
    private int _safeIndex;
    private int _selected = -1, _category, _quality, _page;
    private Item? _confirm;
    private bool _clear;
    private string _message = "";
    private const int PageSize = 20;

    public override void _Ready()
    {
        Layer = 20;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_panel);
        _panel.Hide();
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        if ((key.Keycode != Key.I || key.ShiftPressed) && !(key.Keycode == Key.Escape && _panel.Visible)) return;
        if (!_panel.Visible && (GetTree().Paused || Arena?.Run is { State: not RunState.Active })) return;
        Toggle();
        GetViewport().SetInputAsHandled();
    }

    private void Toggle()
    {
        _panel.Visible = !_panel.Visible;
        GetTree().Paused = _panel.Visible;
        Reset();
        if (_panel.Visible) Render();
    }

    private void Changed()
    {
        if (Hub == null) return;
        Hub.RefreshActor();
        if (!Hub.Save()) _message = "Save failed. Retry in Haven.";
    }

    private void Reset(string message = "")
    {
        _selected = -1;
        _confirm = null;
        _clear = false;
        _message = message;
    }

    private void Text(int x, int y, string text, int size = 16, Color? color = null)
    {
        var label = new Label { Position = new(x, y), Text = text, Modulate = color ?? new Color("dce6fa") };
        label.AddThemeFontSizeOverride("font_size", size);
        _panel.AddChild(label);
    }

    private void Button(int x, int y, int width, string text, Action click, Item? item = null, bool selected = false)
    {
        var button = new Button
        {
            Text = text, Position = new(x, y), Size = new(width, 42), FocusMode = Control.FocusModeEnum.None,
            TooltipText = item == null ? "" : Describe(item, Gear), ClipText = true
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.AddThemeColorOverride("font_color", item == null ? Colors.LightSteelBlue : LootView.Tint(item));
        button.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color(selected ? "56669b" : item == null ? "1c2437" : "303d57")
        });
        button.Pressed += () =>
        {
            click();
            if (_panel.Visible) Render();
        };
        _panel.AddChild(button);
    }

    public static string Describe(Item item, Loadout? gear = null)
    {
        var d = item.Definition;
        string text = $"{d.Name}   •   {item.Quality}   Lv {item.Level}\n{d.Description}\nRequires Lv {d.RequiredLevel}   •   {(item.Starter ? "Main" : d.Slots)}";
        if (d.Weapon is { } w)
            text += $"\n{w.MinDamage}–{w.MaxDamage} {w.Type}   {w.Rate:0.#}/s";
        if (item.Starter) return text + "\nStarter   •   protected";
        text += $"\nBase   {item.Base}\nImplicit   {d.Implicit}";
        foreach (var r in item.Rolls)
            text += $"\nT{r.Tier} {r.Definition.Name}   {new Bonus(r.Definition.Stat, r.Value)}";
        return text + (gear?.InDungeon != true ? "" : gear.Owned(item) ? "\nOwned" : gear.Secure.Contains(item) ? "\nProtected" : "\nAt risk");
    }

    private void Render()
    {
        foreach (var child in _panel.GetChildren())
        {
            ((Control)child).Hide();
            child.QueueFree();
        }
        var selected = Gear.At(_selected);
        Text(30, 19, $"Loadout    /    Level {Gear.Level}", 23);
        Text(312, 20, $"{(Hub == null ? "Run pack" : "Pack")}    •    {Gear.Gold} gold    {Gear.Iron} iron", 21, Colors.Wheat);
        Button(1100, 16, 150, "Resume   [ I ]", Toggle);
        int row = 0;
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            var item = Gear.Worn(slot);
            string name = item?.Definition.Name ?? (slot == GearSlot.Off && Gear.Main.TwoHanded ? "Two-handed" : "—");
            Button(30, 80 + row++ * 48, 255, $"{slot}    /    {name}", () =>
            {
                bool ok = selected == null ? Gear.Unequip(slot) : Gear.Equip(_selected, slot);
                Reset(ok ? "Loadout updated" : "Check slot, level, hand restrictions and free space.");
                if (ok) Changed();
            }, item, selected != null && (selected.Definition.Slots & slot) != 0 && (!selected.Starter || slot == GearSlot.Main));
        }
        for (int n = 0; n < PageSize; n++)
        {
            int index = n + _page * PageSize;
            if (index >= Gear.Capacity) break;
            var item = Gear.At(index);
            Button(310 + n % 4 * 140, 80 + n / 4 * 48, 134, item == null ? $"·  {index + 1}" :
                $"◆ {item.Definition.Name}", () =>
                {
                    if (selected != null)
                    {
                        bool moved = _selected != index && Gear.Move(_selected, index);
                        Reset();
                        if (moved) Changed();
                    }
                    else
                    {
                        Reset();
                        if (item != null) _selected = index;
                    }
                }, item, _selected == index);
        }
        Button(310, 330, 105, "Sort", () => { Gear.Sort(); Reset(); Changed(); });
        if (Arena != null) Button(425, 330, 210, $"Show ≥ {Arena.Loot.Minimum}", () =>
        {
            Arena.Loot.Minimum = (Quality)(((int)Arena.Loot.Minimum + 1) % ItemCatalog.Qualities.Count);
            Reset();
        });
        if (Gear.Capacity > PageSize)
            Button(645, 330, 130, "Next page", () => _page = (_page + 1) % ((Gear.Capacity + PageSize - 1) / PageSize));
        Text(310, 391, "Select an item, then a slot to equip or move it.\nClick it again to cancel. Click worn gear alone to remove.");
        Text(310, 454, _message, 16, Colors.Wheat);
        Text(895, 75, selected == null ? "Inspect gear" : Describe(selected), 16,
            selected == null ? Colors.White : LootView.Tint(selected));
        if (selected == null) Text(895, 110, "Hover for details.\nSelect a pack item to compare.");
        else
        {
            var comparison = Enum.GetValues<GearSlot>().Where(s => (s & selected.Definition.Slots) != 0)
                .Select(s => $"{s}   /   {Gear.Worn(s)?.Definition.Name ?? "—"}");
            Text(895, 341, string.Join("\n", comparison));
            if (!Gear.Owned(selected))
                Button(895, 400, 297, _confirm == selected ? "Confirm salvage" :
                    $"Salvage   +{ItemCatalog.Qualities[(int)selected.Quality].Salvage} iron", () =>
                    {
                        if (_confirm == selected)
                        {
                            bool ok = Gear.Salvage(_selected, selected);
                            Reset(ok ? "Salvaged" : "Item changed");
                            if (ok) Changed();
                        }
                        else _confirm = selected;
                    });
        }
        if (Gear.InDungeon)
        {
            Text(310, 488, $"At risk {Gear.RiskCount} + gold and iron    •    Secure {Gear.Secure.Count}/{Gear.SecureCapacity}", 15);
            if (selected != null && !Gear.Owned(selected))
                Button(895, 459, 297, "Protect selected item", () =>
                    Reset(Gear.Protect(_selected) ? "Protected" : "Secure space full"));
            if (selected is { Starter: false } && Gear.Owned(selected) && Arena?.Expedition is { Stored: > 0 } trip)
                Button(895, 459, 297, $"Swap with next stored item ({trip.Stored})", () =>
                    Reset(trip.Rotate(_selected) ? "Vault swap complete" : "Cannot swap"));
            if (Gear.Secure.Count > 0)
            {
                _safeIndex %= Gear.Secure.Count;
                var safe = Gear.Secure[_safeIndex];
                Button(310, 515, 310, $"Release   /   {safe.Definition.Name}", () =>
                    Reset(Gear.Release(_safeIndex) ? "Returned to pack at risk" : "Pack full"), safe);
                if (Gear.Secure.Count > 1) Button(625, 515, 120, "Next", () => _safeIndex++);
            }
        }
        Stats();
        if (Arena != null && Arena.Run == null) Training();
    }

    private void Stats()
    {
        var body = Player.Body;
        var s = body.Stats;
        var a = s.Attributes;
        var g = body.Gear;
        var w = Arena?.Equipped() ?? Gear.Main;
        int mana = Arena?.Skills.Mana.Maximum ?? SkillSystem.BaseMana + g[GearStat.Mana];
        Text(30, 567, $"HP {body.Health}/{body.Maximum}    Mana {Arena?.Skills.Mana.Current ?? mana}/{mana} (+{(Arena?.Skills.RegenPerSecond ?? 10) + g[GearStat.ManaRegen]}/s)    Armor {s.Armor.Value}    Move {s.MoveSpeed.Value:F0}    Fire / Cold / Lightning {s.Fire.Value:P0} / {s.Cold.Value:P0} / {s.Lightning.Value:P0}\n" +
            $"{w.Name} {w.MinDamage}–{w.MaxDamage}    {w.Rate * s.AttackSpeed.Value:F2}/s    Crit {s.CritChance.Value:P0} ×{s.CritMultiplier.Value:F2}    STR {a.Strength}   DEX {a.Dexterity}   INT {a.Intelligence}   VIT {a.Vitality}   WIS {a.Wisdom}   WILL {a.Willpower}");
        var lines = Enum.GetValues<GearStat>().Where(k => g[k] != 0).Select(k => new Bonus(k, g[k]).ToString()).Chunk(6);
        Text(30, 620, "Bonuses    " + string.Join("\n", lines.Select(line => string.Join("    ", line))), 14, Colors.LightSkyBlue);
    }

    private void Training()
    {
        Text(310, 492, "TRAINING   /   Generate or clear non-starter pack items", 14);
        Button(310, 515, 147, Categories[_category].ToString(), () => _category = (_category + 1) % Categories.Length);
        Button(464, 515, 140, _quality == 0 ? "Random" : ((Quality)(_quality - 1)).ToString(),
            () => _quality = (_quality + 1) % (ItemCatalog.Qualities.Count + 1));
        Item Generate() => _generator.Generate(Gear.Level, Categories[_category], _quality == 0 ? null : (Quality)(_quality - 1))!;
        Button(612, 515, 95, "Add", () => Reset(Gear.Add(Generate()) ? "Added" : "Pack full"));
        Button(714, 515, 95, "Drop", () => { Arena!.Loot.Place(Generate(), Player.Position); Reset("Dropped at feet"); });
        Button(816, 515, 175, _clear ? "Confirm salvage all" : "Clear pack", () =>
        {
            if (_clear)
            {
                for (int i = 0; i < Gear.Capacity; i++)
                    if (Gear.At(i) is { } item) Gear.Salvage(i, item);
                Reset("Pack cleared");
            }
            else { Reset(); _clear = true; }
        });
    }
}
