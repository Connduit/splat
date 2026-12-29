using Godot;
using System;
using System.Linq;

public partial class InventoryView : CanvasLayer
{
    public EnemyArena? Arena { get; init; }
    public GameShell? Hub { get; init; }
    public Player Player { get; init; } = null!;
    private Loadout Gear => Player.Gear;
    private readonly ColorRect _panel = new() { Color = new(Ui.Ink), Theme = Ui.Theme, Size = new(1280, 720) };
    private readonly ItemGenerator _generator = new(Random.Shared.Next());
    private static readonly ItemCategory[] Categories = [ItemCategory.Equipment, ItemCategory.Weapon,
        ItemCategory.Armor, ItemCategory.Shield, ItemCategory.Accessory, ItemCategory.Offhand];
    private int _safeIndex;
    private int _selected = -1, _category, _quality, _page;
    private bool _character, _advanced;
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
        if (GetViewport().GuiGetFocusOwner() is LineEdit && key.Keycode!=Key.Escape) return;
        bool stats = GameShell.Shortcut(key,"character");
        bool pack = GameShell.Shortcut(key,"inventory");
        var shell = Hub ?? GetTree().CurrentScene as GameShell;
        if (_panel.Visible && shell?.IsPanelShortcut(key) == true)
        {
            Toggle();
            return; // Let GameShell open the requested panel on this same input.
        }
        if (!pack && !stats && !(key.Keycode == Key.Escape && _panel.Visible)) return;
        if (!_panel.Visible) shell?.ClosePicker();
        if (!_panel.Visible && Arena?.Run is { State: not RunState.Active }) return;
        if (!_panel.Visible && GetTree().Paused && shell?.LeavePanelForInventory() != true) return;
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
        if (_panel.Visible) { Render(); Ui.Reveal(_panel); }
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
        _message = message;
    }

    private void Text(int x, int y, string text, int size = 16, Color? color = null)
    {
        var label = new Label { Position = new(x, y), Text = text, Modulate = color ?? new Color("dce6fa") };
        label.AddThemeFontSizeOverride("font_size", size);
        _panel.AddChild(label);
    }

    private ItemSlot Button(int x, int y, int width, string text, Action click, Item? item = null, bool selected = false, int emptyIcon = -1, int height = 42)
    {
        var button = new ItemSlot
        {
            Text = text, Position = new(x,y), Size = new(width,height), FocusMode = Control.FocusModeEnum.None,
            Item = item, Gear = Gear, ClipText = true,
            TooltipText = item == null ? "" : emptyIcon >= 0 ? "Equipped" : "Equipment"
        };
        button.AddThemeFontSizeOverride("font_size",Ui.Small);
        if (item != null || emptyIcon >= 0) Ui.Slot(button,item,selected,emptyIcon);
        else Art.Dress(button,selected);
        if (Gear.InDungeon && item != null && !Gear.Owned(item))
            button.AddThemeColorOverride("icon_normal_color", Gear.Secure.Contains(item) ? Colors.Aquamarine : Colors.Orange);
        if (item != null && text.Length == 0) button.IconAlignment = HorizontalAlignment.Center;
        button.Pressed += () =>
        {
            button.ClickAction(click)();
            if (_panel.Visible) Render();
        };
        _panel.AddChild(button);
        return button;
    }

    private void Dropped()
    {
        Reset("Loadout updated");
        Changed();
        Callable.From(Render).CallDeferred();
    }

    internal static bool Fits(Item item,GearSlot slot,Loadout gear)
    {
        if ((slot & item.Definition.Slots) == 0 || item.Starter && slot != GearSlot.Main) return false;
        return slot != GearSlot.Off || Loadout.Fits(gear.Worn(GearSlot.Main)?.Definition.Weapon,item);
    }

    public static string Describe(Item item, Loadout? gear = null)
    {
        var d = item.Definition;
        string text = $"{item.Name}\n{item.Quality} {item.Kind}   {d.Category}   •   Lv {item.Level}\n{d.Description}";
        if (d.Weapon is { } w)
            text += $"\n{w.MinDamage+item.Base.Value}–{w.MaxDamage+item.Base.Value} {w.Type}   {w.Rate:0.#}/s";
        if (!item.Starter)
        {
            if (d.Requirement is {} req) text+=$"\nRequires {req.Value} base {req.Stat} (incl. allocated)";
            if (d.Weapon == null) text += $"\n{item.Base}";
            text += $"\nImplicit   {d.Implicit}";
            foreach (var roll in item.Rolls)
                text += $"\nT{roll.Tier} {roll.Definition.Name}   {new Bonus(roll.Definition.Stat,roll.Value)}" +
                    (Input.IsKeyPressed(Key.Shift) ? $"   {roll.Definition.Kind} [{roll.Minimum}–{roll.Maximum}]" : "");
            if (item.Mark is { } mark)
            {
                text += $"\nBase   {d.Name}";
                if (mark.Set is {} set && gear!=null)
                {
                    int worn = gear.SetCount(set);
                    text += $"\n{set.Name}   {worn}/3\n2   {set.Pair}  ({(worn>=2 ? "active" : "inactive")})\n3   {set.Trio}  ({(worn>=3 ? "active" : "inactive")})";
                }
                else text += "\n"+mark.Details;
                if (mark.Boss!=null) text+="\nSource   "+mark.Boss;
            }
            if (item.Sockets>0) text += $"\nSockets {item.Runes.Length}/{item.Sockets}   {string.Join(" → ",item.Runes.Select(Smithing.RuneName))}";
            foreach (var stat in item.Runes)
                text += $"\n{Smithing.RuneName(stat)}   {Smithing.Runes.Single(r=>r.Stat==stat)}";
            if (item.Word is {} word) text+=$"\n{word.Name}   •   {word.Effect}";
            if (item.Enchant!=null) text += $"\nEnchanted   {Smithing.Enchants.Single(e=>e.Stat==item.Enchant)}";
            if (item.Locked || item.Favorite) text += $"\n{(item.Locked ? "Locked" : "")} {(item.Favorite ? "Favorite" : "")}";
            if (item.Upgrade > 0) text += $"\nTempered +{item.Upgrade}";
        }
        text += $"\nRequires Lv {d.RequiredLevel}   •   {(item.Starter ? "Main" : d.Slots)}";
        return text + (item.Starter ? "\nProtected starter" : gear?.InDungeon != true ? "" :
            gear.Owned(item) ? "\nOwned" : gear.Secure.Contains(item) ? "\nProtected" : "\nAt risk until extraction");
    }

    private void Render()
    {
        foreach (var child in _panel.GetChildren())
        {
            _panel.RemoveChild(child);
            child.QueueFree();
        }
        Button(1100,16,150,"Esc    Close",Toggle);
        if (_character) { Ui.Window(_panel); Stats(); return; }
        var selected = Gear.At(_selected);
        int occupied = Enumerable.Range(0,Gear.Capacity).Count(i=>Gear.At(i)!=null);
        Ui.Surface(_panel,22,80,385,497);
        Ui.Surface(_panel,733,80,526,497);
        Text(32,20,"Equipment",Ui.Heading,Colors.Wheat);
        Text(748,22,$"Pack   {occupied}/{Gear.Capacity}     •     {Gear.Gold} gold    {Gear.Iron} iron",19,Colors.Wheat);
        Button(218,16,180,$"{GameShell.Binding("character")}   Character",()=>{ _character=true; Reset(); });
        _panel.AddChild(new TextureRect { Position = new(163,193),Size = new(102,128),
            Texture = new AtlasTexture { Atlas = Art.Heroes, Region = Art.HeroFrame(Gear.Character?.Class) } });
        var hero=Gear.Character;
        var body=Player.Body;
        var stats=body.Stats;
        var weapon=Arena?.Equipped() ?? Gear.Main;
        var resource=hero?.Resource ?? Arena?.Skills.Rule;
        int capacity=Arena?.Skills.Resource.Maximum ?? (resource?.Capacity ?? SkillSystem.BaseMana)+body.Gear[GearStat.Mana];
        Text(40,406,hero==null ? "Training" : $"{hero.Name}   •   Lv {hero.Level}",16,Colors.Wheat);
        if (hero!=null) Text(40,429,hero.Class.Name+(hero.Path==null ? "" : "   /   "+hero.Path.Name),14,Colors.LightSteelBlue);
        string shield=body.MaxShield>0 ? $"   Shield {body.MaxShield}" : "";
        Text(40,452,$"Life {body.Maximum}{shield}   •   {resource?.Name ?? "Mana"} {capacity}   •   Armor {stats.Armor.Value:0}",14);
        Text(40,475,$"Damage {weapon.MinDamage}–{weapon.MaxDamage}    {weapon.Rate*stats.AttackSpeed.Value*(1+(Arena?.Skills.SpeedBonus ?? 0)):F2}/s    Crit {Math.Clamp(stats.CritChance.Value,0,1):P0}",14);
        Text(40,498,$"Movement {stats.MoveSpeed.Value:0}",14);
        (GearSlot Slot,int X,int Y)[] rack =
        [
            (GearSlot.Helmet,162,119),(GearSlot.Amulet,286,190),(GearSlot.Chest,37,190),
            (GearSlot.Main,37,261),(GearSlot.Off,286,261),(GearSlot.Gloves,37,332),
            (GearSlot.Belt,286,332),(GearSlot.Ring1,37,119),(GearSlot.Ring2,286,119),(GearSlot.Boots,162,351)
        ];
        foreach (var (slot,x,y) in rack)
        {
            var item = Gear.Worn(slot);
            bool match = selected != null && Fits(selected,slot,Gear) && selected.Definition.Meets(Gear.Character) && selected.Definition.RequiredLevel <= Gear.Level;
            Text(x,y-22,slot == GearSlot.Off && Gear.Main.Category==WeaponCategory.Bow ? "Quiver" : slot==GearSlot.Off && Gear.Main.TwoHanded ? "Two hands" : slot switch { GearSlot.Ring1=>"Ring I", GearSlot.Ring2=>"Ring II", _=>slot.ToString() },14,
                match ? Colors.Aquamarine : Colors.LightSteelBlue);
            Button(x,y,104,item == null ? "—" : "", () =>
            {
                bool ok = selected == null ? Gear.Unequip(slot) : Gear.Equip(_selected, slot);
                Reset(ok ? "Loadout updated" : "Check slot, level, hand restrictions and free space.");
                if (ok) Changed();
            }, item, match,
                slot switch { GearSlot.Main => 0, GearSlot.Off => 4, GearSlot.Chest => 5, GearSlot.Helmet => 6,
                    GearSlot.Amulet => 56, GearSlot.Belt => 55, GearSlot.Gloves => 18, GearSlot.Boots => 7, _ => 8 }).EnableDrag(Gear,Dropped,worn:slot);
        }
        var search = new LineEdit { Position=new(751,488), Size=new(490,42), PlaceholderText="Find by name, type or affix" };
        if (!Gear.InDungeon)
        {
            _panel.AddChild(search);
            search.TextChanged+=query=>{
                foreach (var node in _panel.GetChildren())
                    if (node is ItemSlot { Item:{} value } slot && slot.Position.X>=751)
                        slot.Modulate=Describe(value,Gear).Contains(query,StringComparison.OrdinalIgnoreCase)
                            ? Colors.White : new Color(.4f,.4f,.4f);
            };
        }
        else search.Free();
        for (int n = 0; n < PageSize; n++)
        {
            int index = n + _page * PageSize;
            if (index >= Gear.Capacity) break;
            var item = Gear.At(index);
            string badge=item==null ? "" : Gear.InDungeon && !Gear.Owned(item) ? "!" :
                item.Locked ? "Lock" : item.Favorite ? "★" : item.Kind;
            var cell = Button(751 + n % 5 * 100, 100 + n / 5 * 72, 90, badge, () =>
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
                }, item, _selected == index, height:62);
            cell.EnableDrag(Gear,Dropped,index);
            if (item != null) cell.QuickAction = () =>
            {
                // Prefer an empty ring slot, but keep weapons in the main hand.
                var slot = item.Definition.Weapon != null ? GearSlot.Main :
                    Enum.GetValues<GearSlot>().Where(s => Fits(item,s,Gear)).OrderBy(s => Gear.Worn(s)!=null).FirstOrDefault();
                bool ok = Gear.At(index)==item && slot!=0 && Gear.Equip(index,slot);
                Reset(ok ? "Equipped" : "Check level, hand restrictions and free space.");
                if (ok) Changed();
            };
        }
        if (!Gear.InDungeon && selected is { Starter:false })
        {
            Button(1002,394,116,selected.Favorite ? "Unfavorite" : "Favorite",()=>{ selected.Favorite=!selected.Favorite; Changed(); });
            Button(1124,394,110,selected.Locked ? "Unlock" : "Lock",()=>{ selected.Locked=!selected.Locked; Changed(); });
        }
        Button(751, 394, 72, "Sort", () => { Gear.Sort(); Reset(); Changed(); });
        if (Arena != null) Button(831, 394, 164, $"Ground ≥ {Arena.Loot.Minimum}", () =>
        {
            Arena.Loot.Minimum = (Quality)(((int)Arena.Loot.Minimum + 1) % ItemCatalog.Qualities.Count);
            Reset();
        });
        if (Gear.Capacity > PageSize)
            Button(282, 528, 100, "Next Page", () => _page = (_page + 1) % ((Gear.Capacity + PageSize - 1) / PageSize));
        if (!Gear.InDungeon)
        {
            Text(751,444,$"Dust {Gear.Dust}   •   "+Gear.Stock.Replace("   •   Ancient","\nAncient"),13);
        }
        else Text(751,447,"Drag or click items to move, equip or unequip.",15);
        Text(36,518,_message.Replace("hand restrictions and","hand restrictions\nand"),14, Colors.Wheat);
        if (Gear.InDungeon)
        {
            Text(751, 475, $"!   At risk {Gear.RiskCount} + gold and iron    •    Secure {Gear.Secure.Count}/{Gear.SecureCapacity}", 15);
            if (selected != null && !Gear.Owned(selected))
                Button(1006, 514, 235, "Protect Selected Item", () =>
                    Reset(Gear.Protect(_selected) ? "Protected" : "Secure space full"));
            if (selected is { Starter: false } && Gear.Owned(selected) && Arena?.Expedition is { Stored: > 0 } trip)
                Button(1006, 514, 235, $"Swap with next stored item ({trip.Stored})", () =>
                    Reset(trip.Rotate(_selected) ? "Vault swap complete" : "Cannot swap"));
            if (Gear.Secure.Count > 0)
            {
                _safeIndex %= Gear.Secure.Count;
                var safe = Gear.Secure[_safeIndex];
                Button(751, 514, 182, $"Release  {safe.Definition.Name}", () =>
                    Reset(Gear.Release(_safeIndex) ? "Returned to pack at risk" : "Pack full"), safe);
                if (Gear.Secure.Count > 1) Button(938, 514, 61, "Next", () => _safeIndex++);
            }
        }
        if (Arena != null && Arena.Run == null) { Ui.Window(_panel); Training(); }
        else Ui.Pair(_panel,429,600,.91f,rightStart:712);
    }

    private void Stats()
    {
        foreach (var (left,width) in new[]{(22,252),(286,290),(588,270),(870,385)})
            Ui.Surface(_panel,left,132,width,231);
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
        Text(40,82,$"{hero?.AttributePoints ?? 0} attribute points    •    {hero?.PassivePoints ?? 0} passive points    •    {hero?.Mastery.Free ?? 0} mastery points",17);
        if (hero != null)
        {
            Text(728,82,hero.Level >= Hero.Rules.Cap ? "Maximum level" : $"Permanent XP   {hero.Experience} / {Hero.Rules.Required(hero.Level)}",16,Colors.Wheat);
            if (Hub != null) Button(980,73,250,"Allocate Points",()=> { Toggle(); Hub.OpenTraining(); });
        }
        void Group(int x,string title,string content)
        {
            Text(x,150,title,20,Colors.Wheat);
            Text(x,182,content,16);
        }
        Group(40,"Attributes",$"Strength   {a.Strength}\nDexterity   {a.Dexterity}\nIntelligence   {a.Intelligence}\nVitality   {a.Vitality}\nWisdom   {a.Wisdom}\nWillpower   {a.Willpower}\nMovement   {s.MoveSpeed.Value:F0}");
        Group(302,"Offense",$"{w.Name}   {w.MinDamage}–{w.MaxDamage}\nAttacks   {w.Rate*s.AttackSpeed.Value*(1+(Arena?.Skills.SpeedBonus ?? 0)):F2}/s\nCritical   {Math.Clamp(s.CritChance.Value,0,1):P0} ×{s.CritMultiplier.Value:F2}\nPhysical   +{g[GearStat.PhysicalDamage]}%\nElemental   +{g[GearStat.ElementalDamage]}%\nArea damage   +{g[GearStat.AreaDamage]}%");
        Group(608,"Defense",$"Armor   {s.Armor.Value}\nPhysical   {s.Physical.Value:P0}\nFire   {s.Fire.Value:P0}\nCold   {s.Cold.Value:P0}\nLightning   {s.Lightning.Value:P0}\nPoison   {s.Poison.Value:P0}\nHealing   {Arena?.Run?.Upgrades.Regen ?? 0}/s");
        Group(890,"Resources & casting",$"Health   {body.Health}/{body.Maximum}\nEnergy shield   {body.Shield}/{body.MaxShield}\n{rule?.Name}   {Arena?.Skills.Resource.Current ?? (rule?.Start == rule?.Capacity ? mana : rule?.Start)}/{mana}\nRecovery   {(rule?.Regen ?? 10)+g[GearStat.ManaRegen]}/s\nBarrier   {body.Barrier}\nCooldown reduction   {Math.Min(.9f,g.Percent(GearStat.Cooldown)+(Arena?.Run?.Upgrades.Bonuses.CooldownReduction ?? 0)):P0}\nSkill damage   +{Arena?.Run?.Upgrades.Bonuses.Damage ?? 0:P0}");
        Button(40,408,305,_advanced ? "Hide gear and attribute bonuses" : "Show gear and attribute bonuses",()=>_advanced=!_advanced);
        if (hero != null)
        {
            var charge = ChargeRule.For(hero);
            string extras = string.Join("   ",new ResourcePlan(Gear).Extras.Select(r=>$"{r.Name} {r.Capacity} "+(r.OnWeapon>0 ? $"+{r.OnWeapon} hit / +{r.OnHurt} hurt" : $"+{r.Regen}/s")));
            if (charge != null)
            {
                string spend = hero.Class.Id=="rogue" ? "Execution spends all" : "Manual casts spend 3+";
                Text(40,373,$"{charge.Name}   {Arena?.Skills.Stacks?.Count ?? 0}/{charge.Maximum}   •   {charge.Gain}   •   {charge.Lifetime}s decay delay   •   {spend}",15,Colors.LightSteelBlue);
            }
            Text(40,444,extras,15,Colors.LightSteelBlue);
            Text(365,412,$"{hero.Class.Name}   •   {hero.Path?.Name ?? "No primary"}   /   {hero.Secondary?.Name ?? "No secondary"}     {hero.Resource.Sources}",15,Colors.Wheat);
            Text(40,467,$"{(hero.Legacy ? "Legacy Wayfarer" : hero.Class.Innate.ToString())}     {hero.Path?.Innate}    {hero.Path?.Effect}",16);
        }
        if (_advanced)
        {
            void Breakdown(int x,string title,GearBonuses bonuses)
            {
                Text(x,508,title,16,Colors.Wheat);
                var rows = Enum.GetValues<GearStat>().Where(k => bonuses[k] != 0).Select(k => new Bonus(k,bonuses[k]).ToString());
                var scroll=new ScrollContainer { Position=new(x,536), Size=new(412,152) };
                var label=new Label { Text=string.Join("\n",rows), Modulate=Colors.LightSteelBlue };
                label.AddThemeFontSizeOverride("font_size",14);
                scroll.AddChild(label);
                _panel.AddChild(scroll);
            }
            Breakdown(40,"Permanent bonuses over base",new GearBonuses([],hero));
            Breakdown(488,"Equipment before attribute scaling",new GearBonuses(Enum.GetValues<GearSlot>().Select(Gear.Worn).OfType<Item>()));
            Text(912,508,"Temporary upgrades",16,Colors.Wheat);
            var picks = Arena?.Run?.Upgrades.History.GroupBy(u=>u.Name).Select(group=>$"{group.Key} ×{group.Count()}");
            Text(912,536,picks == null ? "Outside a run" : string.Join("\n",picks.Take(7)),14);
        }
    }

    private void Training()
    {
        Text(310, 598, "TRAINING   /   Generate non-starter pack items", 14);
        Button(310, 625, 147, Categories[_category].ToString(), () => _category = (_category + 1) % Categories.Length);
        Button(464, 625, 140, _quality == 0 ? "Random" : ((Quality)(_quality - 1)).ToString(),
            () => _quality = (_quality + 1) % (ItemCatalog.Qualities.Count + 1));
        Item Generate() => _generator.Generate(Gear.Level, Categories[_category], _quality == 0 ? null : (Quality)(_quality - 1))!;
        Button(612, 625, 95, "Add", () => Reset(Gear.Add(Generate()) ? "Added" : "Pack full"));
        Button(714, 625, 95, "Drop", () => { Arena!.Loot.Place(Generate(), Player.Position); Reset("Dropped at feet"); });
    }
}
