using Godot;
using System;
using System.Linq;

public partial class InventoryView : CanvasLayer
{
    public EnemyArena? Arena { get; init; }
    public GameShell? Hub { get; init; }
    public Player Player { get; init; } = null!;
    private Loadout Gear => Player.Gear;
    private readonly ColorRect _panel = new() { Color = new("080c16b8"), MouseFilter = Control.MouseFilterEnum.Stop };
    private readonly Panel _window = new()
    {
        Position = new(100, 55), Size = new(1080, 610), Theme = Art.InterfaceTheme,
        MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true
    };
    private readonly Control _content = new() { Size = new(1280, 720), MouseFilter = Control.MouseFilterEnum.Pass };
    private readonly ItemGenerator _generator = new(Random.Shared.Next());
    private static readonly ItemCategory[] Categories = [ItemCategory.Equipment, ItemCategory.Weapon,
        ItemCategory.Armor, ItemCategory.Shield, ItemCategory.Accessory, ItemCategory.Offhand];
    private int _safeIndex;
    private int _selected = -1, _category, _quality, _page;
    private Item? _confirm;
    private bool _clear, _character, _advanced;
    private string _message = "";
    private const int PageSize = 24;
    public bool IsOpen => _panel.Visible;

    public override void _Ready()
    {
        Layer = 20;
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _panel.AddChild(_window);
        _window.AddThemeStyleboxOverride("panel", Art.Frame("111925f5", "806b50"));
        _content.Position = new(2, 2);
        _content.Scale = new(.84f, .84f);
        _window.AddChild(_content);
        _panel.Hide();
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        bool stats = GameShell.Shortcut(key,"character");
        bool pack = GameShell.Shortcut(key,"inventory");
        if (!pack && !stats && !(key.Keycode == Key.Escape && _panel.Visible)) return;
        if (!_panel.Visible && (GetTree().Paused || Arena?.Run is { State: not RunState.Active })) return;
        if (_panel.Visible && (stats || pack) && stats != _character)
        {
            _character = stats;
            Reset();
            Render();
            GetViewport().SetInputAsHandled();
            return;
        }
        _character = stats;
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

    public bool CloseFromEscape()
    {
        if (!_panel.Visible) return false;
        _panel.Hide();
        GetTree().Paused = false;
        Reset();
        return true;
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
        _content.AddChild(label);
    }

    private void CenterText(int x, int y, int width, string text, int size = 17, Color? color = null)
    {
        var label = new Label
        {
            Position = new(x, y), Size = new(width, size + 14), Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Modulate = color ?? new Color("dce6fa")
        };
        label.AddThemeFontSizeOverride("font_size", size);
        _content.AddChild(label);
    }

    private void Surface(int x, int y, int width, int height)
    {
        var surface = new PanelContainer
        {
            Position = new(x, y), Size = new(width, height), Theme = Art.InterfaceTheme,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        surface.AddThemeStyleboxOverride("panel", Art.Frame("111925ed", "554a3d"));
        _content.AddChild(surface);
    }

    private void Button(int x, int y, int width, string text, Action click, Item? item = null, bool selected = false, int emptyIcon = -1, int height = 42)
    {
        var button = new Button
        {
            Text = text, Position = new(x, y), Size = new(width, height), FocusMode = Control.FocusModeEnum.None,
            TooltipText = item == null ? "" : Tooltip(item), ClipText = true
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.Alignment = HorizontalAlignment.Center;
        button.AddThemeColorOverride("font_color", item == null ? Colors.LightSteelBlue : LootView.Tint(item));
        Art.Dress(button, selected, item != null ? Art.Icon(Art.Glyph(item.Definition.Id)) : emptyIcon >= 0 ? Art.Icon(emptyIcon) : null);
        if (item != null && !selected)
            button.AddThemeStyleboxOverride("normal",Art.Frame("192332",LootView.Tint(item).ToHtml(false)));
        if (item == null && emptyIcon >= 0) button.AddThemeColorOverride("icon_normal_color",Colors.DimGray);
        button.Pressed += () =>
        {
            click();
            if (_panel.Visible) Render();
        };
        _content.AddChild(button);
    }

    private string Tooltip(Item item)
    {
        string text = Describe(item, Gear);
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            if ((slot & item.Definition.Slots) == 0 || (item.Starter && slot != GearSlot.Main)) continue;
            if (Gear.Worn(slot) is { } worn && worn != item)
                text += $"\n\nEquipped • {slot}\n{Describe(worn, Gear)}";
        }
        return text;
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
        foreach (var child in _content.GetChildren())
        {
            _content.RemoveChild(child);
            child.QueueFree();
        }
        Surface(18, 56, 270, 500);
        Surface(298, 56, 914, 500);
        Button(1100,16,150,"Esc    Close",Toggle);
        if (_character) { Stats(); return; }
        var selected = Gear.At(_selected);
        int occupied = Enumerable.Range(0,Gear.Capacity).Count(i=>Gear.At(i)!=null);
        CenterText(18,19,270,"EQUIPMENT",22,Colors.Wheat);
        CenterText(298,55,914,"PACK CONTENTS",13,Colors.Silver);
        Text(310,20,$"PACK    {occupied}/{Gear.Capacity}     •     {Gear.Gold} gold    {Gear.Iron} iron",19,Colors.Wheat);
        Button(895,16,180,$"{GameShell.Binding("character")}   Character",()=>{ _character=true; Reset(); });
        var portrait = new TextureRect { Position = new(104,72),Size = new(96,120),
            Texture = new AtlasTexture { Atlas = Art.Actors, Region = new((Gear.Character?.Class.Portrait ?? 0) * 32,0,32,40) },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale };
        _content.AddChild(portrait);
        Text(92,194,"WAYFARER",13,Colors.Silver);
        var equipment = Enum.GetValues<GearSlot>();
        for (int row = 0; row < 5; row++)
        for (int column = 0; column < 2; column++)
        {
            int index = row + column * 5;
            if (index >= equipment.Length) continue;
            var slot = equipment[index];
            var item = Gear.Worn(slot);
            string slotName = slot switch
            {
                GearSlot.Main => "Main hand", GearSlot.Off => "Offhand", GearSlot.Helmet => "Helmet",
                GearSlot.Chest => "Chest", GearSlot.Gloves => "Gloves", GearSlot.Boots => "Boots",
                GearSlot.Belt => "Belt", GearSlot.Amulet => "Amulet", GearSlot.Ring1 => "Ring I", _ => "Ring II"
            };
            string name = item?.Definition.Name ?? (slot == GearSlot.Off && Gear.Main.TwoHanded ? "Occupied" : "Empty");
            int x = column == 0 ? 24 : 158;
            Button(x, 228 + row * 49, 126, $"{slotName}\n{name}", () =>
            {
                bool ok = selected == null ? Gear.Unequip(slot) : Gear.Equip(_selected, slot);
                Reset(ok ? "Loadout updated" : "Check slot, level, hand restrictions and free space.");
                if (ok) Changed();
            }, item, selected != null && (selected.Definition.Slots & slot) != 0 && (!selected.Starter || slot == GearSlot.Main),
                slot switch { GearSlot.Main => 0, GearSlot.Off => 4, GearSlot.Chest => 5, GearSlot.Helmet => 6,
                    GearSlot.Gloves => 18, GearSlot.Boots => 7, GearSlot.Belt => 17, GearSlot.Amulet => 19,
                    GearSlot.Ring1 or GearSlot.Ring2 => 8, _ => 8 }, height:46);
        }
        for (int n = 0; n < PageSize; n++)
        {
            int index = n + _page * PageSize;
            if (index >= Gear.Capacity) break;
            var item = Gear.At(index);
            Button(310 + n % 6 * 124, 80 + n / 6 * 48, 120, item == null ? $"·  {index + 1}" :
                item.Definition.Name, () =>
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
        Button(310, 280, 105, "Sort", () => { Gear.Sort(); Reset(); Changed(); });
        if (Arena != null) Button(425, 280, 210, $"Show ≥ {Arena.Loot.Minimum}", () =>
        {
            Arena.Loot.Minimum = (Quality)(((int)Arena.Loot.Minimum + 1) % ItemCatalog.Qualities.Count);
            Reset();
        });
        if (Gear.Capacity > PageSize)
            Button(645, 280, 130, "Next page", () => _page = (_page + 1) % ((Gear.Capacity + PageSize - 1) / PageSize));
        Text(310, 338, "Select an item, then a slot to equip or move it. Hover over any item for its details and equipped-item comparison.");
        Text(310, 376, _message, 16, Colors.Wheat);
        if (selected != null && !Gear.Owned(selected))
            Button(310, 410, 250, _confirm == selected ? "Confirm salvage" :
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
        if (Gear.InDungeon)
        {
            Text(310, 458, $"At risk {Gear.RiskCount} + gold and iron    •    Secure {Gear.Secure.Count}/{Gear.SecureCapacity}", 15);
            if (selected != null && !Gear.Owned(selected))
                Button(575, 410, 250, "Protect selected item", () =>
                    Reset(Gear.Protect(_selected) ? "Protected" : "Secure space full"));
            if (selected is { Starter: false } && Gear.Owned(selected) && Arena?.Expedition is { Stored: > 0 } trip)
                Button(575, 410, 290, $"Swap with next stored item ({trip.Stored})", () =>
                    Reset(trip.Rotate(_selected) ? "Vault swap complete" : "Cannot swap"));
            if (Gear.Secure.Count > 0)
            {
                _safeIndex %= Gear.Secure.Count;
                var safe = Gear.Secure[_safeIndex];
                Button(310, 488, 310, $"Release   /   {safe.Definition.Name}", () =>
                    Reset(Gear.Release(_safeIndex) ? "Returned to pack at risk" : "Pack full"), safe);
                if (Gear.Secure.Count > 1) Button(625, 488, 120, "Next", () => _safeIndex++);
            }
        }
        if (Arena != null && Arena.Run == null) Training();
    }

    private void Stats()
    {
        var body = Player.Body;
        var s = body.Stats;
        var a = s.Attributes;
        var g = body.Gear;
        var w = Arena?.Equipped() ?? Gear.Main;
        var rule = Gear.Character?.Resource ?? Arena?.Skills.Rule;
        int mana = Arena?.Skills.Resource.Maximum ?? (rule?.Capacity ?? SkillSystem.BaseMana) + g[GearStat.Mana];
        var hero = Gear.Character;
        Text(40,25, hero == null ? "Training character" : $"{hero.Name}   /   {hero.Archetype}    •    Level {hero.Level}",25,Colors.Wheat);
        Button(875,16,190,$"{GameShell.Binding("inventory")}   Inventory",()=>_character=false);
        Text(40,82,$"{hero?.AttributePoints ?? 0} attribute points    •    {hero?.PassivePoints ?? 0} passive points    •    Allocate in Haven with {GameShell.Binding("passives")}",17);
        void Group(int x,string title,string content)
        {
            Text(x,150,title,20,Colors.Wheat);
            Text(x,192,content,17);
        }
        Group(40,"Attributes",$"Strength   {a.Strength}\nDexterity   {a.Dexterity}\nIntelligence   {a.Intelligence}\nVitality   {a.Vitality}\nWisdom   {a.Wisdom}\nWillpower   {a.Willpower}\nMovement   {s.MoveSpeed.Value:F0}");
        Group(302,"Offense",$"{w.Name}   {w.MinDamage}–{w.MaxDamage}\nAttacks   {w.Rate*s.AttackSpeed.Value*(1+(Arena?.Skills.SpeedBonus ?? 0)):F2}/s\nCritical   {Math.Clamp(s.CritChance.Value,0,1):P0} ×{s.CritMultiplier.Value:F2}\nPhysical   +{g[GearStat.PhysicalDamage]}%\nElemental   +{g[GearStat.ElementalDamage]}%\nArea damage   +{g[GearStat.AreaDamage]}%");
        Group(608,"Defense",$"Armor   {s.Armor.Value}\nPhysical   {s.Physical.Value:P0}\nFire   {s.Fire.Value:P0}\nCold   {s.Cold.Value:P0}\nLightning   {s.Lightning.Value:P0}\nPoison   {s.Poison.Value:P0}");
        Group(890,"Resources & casting",$"Health   {body.Health}/{body.Maximum}\nEnergy shield   {body.Shield}/{body.MaxShield}\n{rule?.Name}   {Arena?.Skills.Resource.Current ?? (rule?.Start == rule?.Capacity ? mana : rule?.Start)}/{mana}\nRecovery   {(rule?.Regen ?? 10)+g[GearStat.ManaRegen]}/s\nInstant casts\nCooldown reduction   {Math.Min(.9f,g.Percent(GearStat.Cooldown)+(Arena?.Run?.Upgrades.Bonuses.CooldownReduction ?? 0)):P0}\nSkill damage   +{Arena?.Run?.Upgrades.Bonuses.Damage ?? 0:P0}");
        Button(40,408,305,_advanced ? "Hide gear and attribute bonuses" : "Show gear and attribute bonuses",()=>_advanced=!_advanced);
        if (hero != null)
        {
            Text(365,412,$"{hero.Class.Name}   •   {hero.Path?.Name ?? "No primary"}   /   {hero.Secondary?.Name ?? "No secondary"}     {hero.Resource.Sources}",15,Colors.Wheat);
            Text(40,467,$"{(hero.Legacy ? "Legacy Wayfarer" : hero.Class.Innate.ToString())}     {hero.Path?.Innate}    {hero.Path?.Effect}",16);
        }
        if (_advanced)
        {
            var lines = Enum.GetValues<GearStat>().Where(k => g[k] != 0).Select(k => new Bonus(k, g[k]).ToString()).Chunk(4);
            Text(40,510,string.Join("\n", lines.Select(line => string.Join("    ", line))),16,Colors.LightSkyBlue);
        }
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
