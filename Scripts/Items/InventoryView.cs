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
    private bool _character, _advanced, _regional;
    private string _message = "", _query = "";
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
        _query="";
        _panel.Visible = !_panel.Visible;
        GetTree().Paused = _panel.Visible;
        Reset();
        if (_panel.Visible) { Sound.Play(Cue.Open); Render(); Ui.Reveal(_panel); }
    }

    private void Changed()
    {
        Sound.Play(Cue.Equip);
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

    public static string Describe(Item item, Loadout? gear = null,bool expanded=false)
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
            if (gear?.Character is {} owner)
            {
                var gems=owner.SkillHosts.Where(p=>p.Value==item.Id)
                    .Select(p=>SkillCatalog.All.Single(s=>s.Id==p.Key).Name).ToArray();
                text+=$"\nSkill sockets {gems.Length}/{Loadout.SkillCapacity(item)}   {string.Join(" · ",gems)}";
            }
            if (expanded)
            {
                var quality=ItemCatalog.Qualities[(int)item.Quality];
                text+=$"\n  Affixes {item.Rolls.Count}/{quality.Count}   •   Best possible tier T{Smithing.Best(item.Level,item.Quality)}";
            }
            foreach (var roll in item.Rolls)
            {
                text += $"\nT{roll.Tier} {roll.Definition.Name}   {new Bonus(roll.Definition.Stat,roll.Value)}";
                if (!expanded) continue;
                string range=roll.Minimum==roll.Maximum ? "Fixed" : $"Range {roll.Minimum}–{roll.Maximum}";
                text+=$"\n  {roll.Definition.Kind}   •   {range}   •   Item level {roll.Definition.Level}+";
            }
            if (expanded)
                text+=$"\n  Temper {item.Upgrade}/{Commerce.Temper.Limit}   •   Salvage {ItemCatalog.Qualities[(int)item.Quality].Salvage} iron"+(item.Quality>=Quality.Rare ? " + 1 dust" : "");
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
        if (_character) { Ui.Window(_panel); Stats(); return; }
        var selected = Gear.At(_selected);
        int occupied = Gear.Capacity-Gear.Room;
        Ui.PanelTitle(_panel,26,376,"Equipment",5);
        Ui.PanelTitle(_panel,745,504,"Inventory",21);
        Ui.Caption(_panel,1125,29,125,$"{occupied}/{Gear.Capacity} slots",15,Ui.Muted,HorizontalAlignment.Right);
        var halo=new Control { Position=new(151,195), Size=new(126,132),MouseFilter=Control.MouseFilterEnum.Ignore };
        halo.Draw+=()=>
        {
            var center=new Vector2(63,65);
            halo.DrawCircle(center,60,new Color("17222e"));
            halo.DrawArc(center,60,0,Mathf.Tau,64,new Color(Ui.Edge),1,true);
            halo.DrawArc(center,53,0,Mathf.Tau,64,new Color("394552"),1,true);
            for (int i=0;i<12;i++)
            {
                var dir=Vector2.FromAngle(i*Mathf.Tau/12);
                halo.DrawLine(center+dir*53,center+dir*60,new Color(Ui.Edge),2);
            }
        };
        _panel.AddChild(halo);
        Portrait.Add(_panel,Gear,Gear.Character?.Style ?? new(),214,302,1.55f);
        var hero=Gear.Character;
        var body=Player.Body;
        var stats=body.Stats;
        var weapon=Arena?.Equipped() ?? Gear.Main;
        var resource=hero?.Resource ?? Arena?.Skills.Rule;
        int capacity=Arena?.Skills.Resource.Maximum ?? resource?.Maximum(body.Gear[GearStat.Mana]) ?? SkillSystem.BaseMana+body.Gear[GearStat.Mana];
        Ui.Rule(_panel,26,406,376,Ui.Edge);
        Ui.Caption(_panel,32,416,288,hero?.Name ?? "Training",19,Ui.Brass);
        if (hero!=null)
        {
            Ui.Caption(_panel,320,419,78,$"Lv. {hero.Level}",15,Ui.Muted,HorizontalAlignment.Right);
            Ui.Caption(_panel,32,444,360,hero.Class.Name+(hero.Path==null ? "" : "   /   "+hero.Path.Name),14);
        }
        void Stat(int column,int row,string name,string value,string tint=Ui.Paper)
        {
            int x=32+column*192, y=475+row*25;
            Ui.Caption(_panel,x,y,93,name,14);
            Ui.Caption(_panel,x+92,y,79,value,15,tint,HorizontalAlignment.Right);
        }
        Stat(0,0,"Life",body.Maximum.ToString(),"ffac9f");
        Stat(0,1,resource?.Name ?? "Mana",capacity.ToString(),"9dcafa");
        Stat(0,2,"Armor",$"{stats.Armor.Value:0}");
        if (body.MaxShield>0) Stat(0,3,"Shield",body.MaxShield.ToString(),Ui.Jade);
        Stat(1,0,"Basic hit",weapon.BasicRange);
        Stat(1,1,"Attacks/s",$"{weapon.Rate*stats.AttackSpeed.Value*(1+(Arena?.Skills.SpeedBonus ?? 0)):F2}");
        Stat(1,2,"Critical",$"{Math.Clamp(stats.CritChance.Value,0,1):P0}");
        Stat(1,3,"Movement",$"{stats.MoveSpeed.Value:0}");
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
            Ui.Caption(_panel,x,y-22,104,slot == GearSlot.Off && Gear.Main.Category==WeaponCategory.Bow ? "Quiver" : slot==GearSlot.Off && Gear.Main.TwoHanded ? "Two hands" : slot switch { GearSlot.Ring1=>"Ring I", GearSlot.Ring2=>"Ring II", _=>slot.ToString() },14,
                match ? Ui.Jade : Ui.Muted,HorizontalAlignment.Center);
            var rackCell=Button(x+31,y,42,"", () =>
            {
                bool ok = selected == null ? Gear.Unequip(slot) : Gear.Equip(_selected, slot);
                Reset(ok ? "Loadout updated" : "Check slot, level, attributes, hands and space.");
                if (ok) Changed();
            }, item, match,
                slot switch { GearSlot.Main => Art.Glyph("sword"), GearSlot.Off => Art.Glyph(Gear.Main.Category==WeaponCategory.Bow ? "quiver" : "shield"), GearSlot.Chest => 5, GearSlot.Helmet => 6,
                    GearSlot.Amulet => Art.Glyph("amulet"), GearSlot.Ring1 or GearSlot.Ring2 => Art.Glyph("ring"), GearSlot.Belt => 55, GearSlot.Gloves => 18, GearSlot.Boots => 7, _ => 8 });
            if (item==null) rackCell.TooltipText=match ? "Equip selected item" :
                selected==null ? $"Empty  •  {slot}" : "Unavailable  •  Check slot, level, attributes and weapon requirements";
            rackCell.IconAlignment=HorizontalAlignment.Center;
            rackCell.TextureFilter=CanvasItem.TextureFilterEnum.Nearest;
            if (item!=null) rackCell.QuickAction=()=>{
                bool ok=Gear.Worn(slot)==item && Gear.Unequip(slot);
                Reset(ok ? "Unequipped" : "Check inventory space and offhand.");
                if (ok) Changed();
            };
            rackCell.EnableDrag(Gear,Dropped,worn:slot);
        }
        var cells=new System.Collections.Generic.List<ItemSlot>(PageSize);
        void Filter(string query)
        {
            _query=query;
            foreach (var cell in cells)
                if (cell.Item is {} value)
                    cell.Modulate=query=="" || Describe(value,Gear).Contains(query,StringComparison.OrdinalIgnoreCase)
                        ? Colors.White : new Color(.4f,.4f,.4f);
        }
        if (!Gear.InDungeon)
        {
            var search=new LineEdit { Position=new(751,293),Size=new(490,40),ClearButtonEnabled=true,
                Text=_query,PlaceholderText="Search by name, type or affix" };
            _panel.AddChild(search);
            search.TextChanged+=Filter;
        }
        const string hint="Double-click to equip or drag to a matching slot.";
        var inspect=Ui.Inspection(_panel,751,194,490,selected,hint);
        for (int n = 0; n < PageSize; n++)
        {
            int index = n + _page * PageSize;
            if (index >= Gear.Capacity) break;
            var item = Gear.At(index);
            var cell = Button(753+n%Ui.PackColumns*49,92+n/Ui.PackColumns*49,45, "", () =>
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
                }, item, _selected == index, height:45);
            cells.Add(cell);
            int stack=Gear.StackAt(index);
            if (stack>=0)
            {
                Ui.StackSlot(cell,stack,Gear.Currency(stack));
                if (Hub!=null) cell.EnableOrb(_panel,Gear,stack,message=>{
                    Reset(message);
                    if (!Hub.Save()) _message="Save failed. Retry in Haven.";
                    Render();
                });
            }
            else Ui.PackSlot(cell,_selected==index,Gear.InDungeon && item!=null && !Gear.Owned(item));
            Ui.Track(cell,inspect,selected,hint);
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
            Button(Arena==null ? 841 : 1002,229,116,selected.Favorite ? "Unfavorite" : "Favorite",()=>{ selected.Favorite=!selected.Favorite; Changed(); });
            Button(Arena==null ? 965 : 1124,229,110,selected.Locked ? "Unlock" : "Lock",()=>{ selected.Locked=!selected.Locked; Changed(); });
        }
        Button(751, 229, 72, "Sort", () => { Gear.Sort(); Reset(); Changed(); });
        if (Arena != null) Button(831, 229, 164, $"Ground ≥ {Arena.Loot.Minimum}", () =>
        {
            Arena.Loot.Minimum = (Quality)(((int)Arena.Loot.Minimum + 1) % ItemCatalog.Qualities.Count);
            Reset();
        });
        if (Gear.Capacity > PageSize)
            Button(1138, 229, 100, "Next Page", () => _page = (_page + 1) % ((Gear.Capacity + PageSize - 1) / PageSize));
        if (!Gear.InDungeon)
        {
            Filter(_query);
            Button(1042,333,197,(_regional ? "Base" : "Regional") + $"  •  Star Ash {Gear.MaterialCount(12)}",()=>_regional=!_regional,height:32);
            for (int cell=0;cell<6;cell++)
            {
                int n=cell+(_regional ? 6 : 0);
                int x=751+cell%3*167,y=371+cell/3*25;
                Ui.Caption(_panel,x,y,118,n==0 ? "Dust" : Loadout.Materials[n],13);
                Ui.Caption(_panel,x+115,y,41,(n==0 ? Gear.Dust : Gear.MaterialCount(n)).ToString(),
                    14,Ui.Paper,HorizontalAlignment.Right);
            }
        }
        Ui.Rule(_panel,751,283,490);
        Ui.Caption(_panel,751,Gear.InDungeon ? 287 : 341,490,$"{Gear.Gold} gold       {Gear.Iron} iron"+(Gear.InDungeon ? $"       {Gear.Dust} dust" : ""),15,Ui.Brass);
        Ui.Caption(_panel,26,583,376,_message,13,Ui.Brass).TooltipText=_message;
        if (Gear.InDungeon)
        {
            Text(751, 320, $"!   At risk {Gear.RiskCount} + gold and iron    •    Secure {Gear.Secure.Count}/{Gear.SecureCapacity}", 15);
            if (selected != null && !Gear.Owned(selected))
                Button(1006, 359, 235, "Protect Selected Item", () =>
                    Reset(Gear.Protect(_selected) ? "Protected" : "Secure space full"));
            if (selected is { Starter: false } && Gear.Owned(selected) && Arena?.Expedition is { Stored: > 0 } trip)
                Button(1006, 359, 235, $"Swap with next stored item ({trip.Stored})", () =>
                    Reset(trip.Rotate(_selected) ? "Vault swap complete" : "Cannot swap"));
            if (Gear.Secure.Count > 0)
            {
                _safeIndex %= Gear.Secure.Count;
                var safe = Gear.Secure[_safeIndex];
                Button(751, 359, 182, $"Release  {safe.Definition.Name}", () =>
                    Reset(Gear.Release(_safeIndex) ? "Returned to pack at risk" : "Pack full"), safe);
                if (Gear.Secure.Count > 1) Button(938, 359, 61, "Next", () => _safeIndex++);
            }
        }
        if (hero!=null)
        {
            Ui.Rule(_panel,751,441,490);
            Ui.Caption(_panel,751,452,490,"SKILL SOCKETS    ·    "+GameShell.Binding("skills")+" to assign in Haven",14,Ui.Brass);
            for (int i=0;i<hero.Skills.Length;i++)
            {
                if (hero.Skills[i] is not {} id) continue;
                var host=Gear.Host(id);
                var skill=SkillCatalog.All.Single(s=>s.Id==id);
                Ui.Caption(_panel,751,482+i*26,240,$"{skill.Name}   ·   Lv {hero.SkillLevel(id)}",14,Ui.Paper);
                Ui.Caption(_panel,997,482+i*26,244,host?.Name ?? "Needs socket",14,host==null ? "ffaf95" : Ui.Jade);
            }
        }
        if (Arena != null && Arena.Run == null) { Ui.Window(_panel); Training(); }
        else
        {
            foreach (Control child in _panel.GetChildren())
                if (child.Position.X>=712) child.Position-=new Vector2(36,0);
            Ui.Pair(_panel,429,720,.84f,rightStart:640,leftHeight:620);
        }
    }

    private void Stats()
    {
        var body = Player.Body;
        var s = body.Stats;
        var a = s.Attributes;
        var g = body.Gear;
        var w = Arena?.Equipped() ?? Gear.Main;
        var rule = Gear.Character?.Resource ?? Arena?.Skills.Rule;
        int mana = Arena?.Skills.Resource.Maximum ?? rule?.Maximum(g[GearStat.Mana]) ?? SkillSystem.BaseMana+g[GearStat.Mana];
        var hero = Gear.Character;
        Text(40,25, hero == null ? "Training character" : $"{hero.Name}   /   {hero.Archetype}    •    Level {hero.Level}",25,Colors.Wheat);
        Text(40,82,$"{hero?.AttributePoints ?? 0} attribute points    •    {hero?.PassivePoints ?? 0} passive points    •    {hero?.Mastery.Free ?? 0} mastery points",17);
        if (hero != null)
        {
            Text(728,82,hero.Level >= Hero.Rules.Cap ? "Maximum level" : $"Permanent XP   {hero.Experience} / {Hero.Rules.Required(hero.Level)}",16,Colors.Wheat);
            if (Hub != null) Button(980,73,250,"Allocate Points",()=> { Toggle(); Hub.OpenTraining(); });
        }
        const string red="ff9b91", green="a1df99", blue="93caff", gold="ffda85", violet="cfafff";
        void Group(int x,int width,string title,string accent,params (string Name,string Value,string Tint)[] rows)
        {
            var panel=Ui.Surface(_panel,x,132,width,231);
            Ui.Caption(panel,16,9,width-32,title,20,accent);
            Ui.Rule(panel,16,42,width-32,accent);
            int y=48;
            foreach (var (name,value,tint) in rows)
            {
                int valueWidth=Math.Max(76,Mathf.CeilToInt(ThemeDB.FallbackFont.GetStringSize(value,fontSize:17).X)+8);
                Ui.Caption(panel,16,y,width-36-valueWidth,name,16,"d0d9e4");
                Ui.Caption(panel,width-16-valueWidth,y,valueWidth,value,17,
                    value.StartsWith('-') ? red : tint,HorizontalAlignment.Right);
                y+=25;
            }
        }
        Group(22,252,"Attributes",Ui.Brass,
            ("Strength",$"{a.Strength}",red),
            ("Dexterity",$"{a.Dexterity}",green),
            ("Intelligence",$"{a.Intelligence}",blue),
            ("Vitality",$"{a.Vitality}",red),
            ("Wisdom",$"{a.Wisdom}",blue),
            ("Willpower",$"{a.Willpower}",violet),
            ("Movement speed",$"{s.MoveSpeed.Value:F0}",Ui.Jade));
        Group(286,290,"Offense",gold,
            (w.Name+" hit",w.BasicRange,gold),
            ("Attacks per second",$"{w.Rate*s.AttackSpeed.Value*(1+(Arena?.Skills.SpeedBonus ?? 0)):F2}",gold),
            ("Critical chance",$"{Math.Clamp(s.CritChance.Value,0,1):P0}",gold),
            ("Critical multiplier",$"×{s.CritMultiplier.Value:F2}",gold),
            ("Physical damage",$"{g[GearStat.PhysicalDamage]:+0;-0;0}%",gold),
            ("Elemental damage",$"{g[GearStat.ElementalDamage]:+0;-0;0}%",gold),
            ("Area damage",$"{g[GearStat.AreaDamage]:+0;-0;0}%",gold));
        Group(588,270,"Defense",Ui.Jade,
            ("Armor",$"{s.Armor.Value:0.#}",Ui.Paper),
            ("Physical resist",$"{s.Physical.Value:P0}",Ui.Paper),
            ("Fire resist",$"{s.Fire.Value:P0}",red),
            ("Cold resist",$"{s.Cold.Value:P0}",blue),
            ("Lightning resist",$"{s.Lightning.Value:P0}",gold),
            ("Poison resist",$"{s.Poison.Value:P0}",green),
            ("Healing",$"{Arena?.Run?.Upgrades.Regen ?? 0}/s",Ui.Jade));
        string resourceTint=rule?.Name switch { "Rage"=>red, "Energy"=>gold, _=>blue };
        int current=Arena?.Skills.Resource.Current ?? (rule?.Start==rule?.Capacity ? mana : rule?.Start ?? mana);
        Group(870,385,"Resources & casting",violet,
            ("Health",$"{body.Health} / {body.Maximum}",red),
            ("Energy shield",$"{body.Shield} / {body.MaxShield}",blue),
            (rule?.Name ?? "Mana",$"{current} / {mana}",resourceTint),
            ("Resource recovery",$"{(rule?.Regen ?? 10)+g[GearStat.ManaRegen]}/s",resourceTint),
            ("Barrier",$"{body.Barrier}",Ui.Jade),
            ("Cooldown reduction",$"{Math.Min(.9f,g.Percent(GearStat.Cooldown)+(Arena?.Run?.Upgrades.Bonuses.CooldownReduction ?? 0)):P0}",violet),
            ("Run skill damage",$"{Arena?.Run?.Upgrades.Bonuses.Damage ?? 0:+0%;-0%;0%}",violet));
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
            Text(40,449,extras,15,Colors.LightSteelBlue);
            Text(365,412,$"{hero.Class.Name}   •   {hero.Path?.Name ?? "No primary"}   /   {hero.Secondary?.Name ?? "No secondary"}     {hero.Resource.Sources}",15,Colors.Wheat);
            Text(40,467,$"{(hero.Legacy ? "Legacy Wayfarer" : hero.Class.Innate.ToString())}     {hero.Path?.Innate}    {hero.Path?.Effect}",16);
        }
        if (_advanced)
        {
            void Breakdown(int x,string title,GearBonuses bonuses)
            {
                Text(x,508,title,16,Colors.Wheat);
                var scroll=new ScrollContainer { Position=new(x,536), Size=new(412,152) };
                var list=new VBoxContainer();
                scroll.AddChild(list);
                foreach (var stat in Enum.GetValues<GearStat>())
                {
                    int amount=bonuses[stat];
                    if (amount==0) continue;
                    var label=new Label { Text=new Bonus(stat,amount).ToString(),
                        Modulate=new Color(amount<0 ? red : Ui.Jade) };
                    label.AddThemeFontSizeOverride("font_size",15);
                    list.AddChild(label);
                }
                if (list.GetChildCount()==0) list.AddChild(new Label { Text="No bonuses", Modulate=new Color(Ui.Muted) });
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
