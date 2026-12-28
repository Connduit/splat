using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class GameShell
{
    private int _selected = -1;
    private int _stashPage;
    private bool _fromStash;
    private readonly ItemGenerator _generator = new(Random.Shared.Next());

    private void Change(bool success, string message = "Updated")
    {
        _message = success ? message : "Action unavailable. Check space, costs and requirements.";
        _selected = -1;
        if (success)
        {
            RefreshActor();
            Save();
        }
        Render();
    }

    private void Render()
    {
        bool trade = _page is Service.Merchant or Service.Stash or Service.Forge;
        Clear(!trade && _page is not (Service.Gate or Service.Skills));
        if (_mode != null) _back = ContinuePlay;
        var h = Account.Hero;
        if (_page==Service.Builds && _mode==null) { BuildMenu(h); return; }
        if (_page==Service.Honours) { AtlasTabs(h); Honours(h); return; }
        if (_page is Service.Training or Service.Paths or Service.Talents)
        {
            AtlasTabs(h);
            if (_page==Service.Talents) TalentWindow(h);
            else
            {
                if (_page==Service.Paths) Paths(h);
                else Progression(h);
                Wrap(42,658,760,Short(_message),Ui.Brass);
            }
            return;
        }
        if (_page==Service.Contracts) { Contracts(); return; }
        if (_page==Service.Gate) { Gate(); return; }
        var pack = Account.Pack;
        string title = _page switch
        {
            Service.Stash => "Shared stash", Service.Forge => "The forge",
            Service.Merchant => "Merchant", Service.Skills => "Skill loadout",
            _ => "Development"
        };
        Text(42,22,title,28,Ui.Brass);
        if (trade)
            Text(653,32,$"{pack.Gold} gold    •    {pack.Iron} iron    •    {Account.Overflow.Count} pending");
        else Text(_page==Service.Skills ? 726 : 564,32,$"{h.Name}   /   {h.Class.Name}   •   Lv {h.Level}",16,Ui.Muted);
        Button(1060, 20, 174, "Esc    Return", _mode==null ? Resume : ContinuePlay);
        switch (_page)
        {
            case Service.Skills: Skills(h); break;
            case Service.Stash: case Service.Merchant: case Service.Forge: Items(pack); break;
            case Service.Debug: Development(); break;
        }
        Wrap(42, 658, 560, Short(_message), "f4cd91");
        if (trade) Ui.Pair(_panel,628);
        if (_page==Service.Skills) Ui.Pair(_panel,698);
    }

    private Province _region=Province.Crypt;
    private int _fragment;
    private RouteCard _route=RouteCard.All[0];

    private void Gate()
    {
        Ui.Window(_panel,890,720,.87f,left:true);
        var world=Account.World;
        bool Open(Province p)=>world.Open(p,Account.Hero.Level);
        Text(28,20,"Dungeon gate    /    World routes",26,Ui.Brass);
        Button(718,18,146,"Return",Resume);
        Button(515,18,185,"Endgame",ConfigureGate);
        int x=26;
        foreach (var place in Province.All)
        {
            Button(x,82,270,place.Name+(Open(place) ? "" : $"   •   Lv {place.Level}"),()=>{
                _region=place;
                _fragment=0;
                Render();
            },selected:place==_region);
            x+=284;
        }
        Ui.Surface(_panel,26,142,270,376);
        int y=160;
        foreach (var route in RouteCard.All)
        {
            Button(40,y,242,route.Name,()=>{ _route=route; Render(); },selected:route==_route);
            y+=57;
        }
        Ui.Surface(_panel,310,142,554,376);
        Text(330,156,_region.Faction+"    /    "+_region.Sovereign,21,_region.Tint);
        Text(330,197,$"{_region.Hazard}   •   {_region.Element}   /   Loot focus   •   {_region.Focus}",16);
        Wrap(330,237,506,_route.Aim,Ui.Brass,18);
        Wrap(330,294,506,_route.Exit,Ui.Jade);
        string key=_region.Id+"/"+_route.Type;
        Text(330,350,$"Best kills   {world.BestKills.GetValueOrDefault(key)}    •    Rulers defeated   {world.Bosses.GetValueOrDefault(_region.Id)}    •    Best depth   {world.Depth}",15);
        bool available=Open(_region);
        if (!available)
            Wrap(330,392,506,_region==Province.Woods ? "Reach level 3 or return successfully from a run." :
                "Reach level 6 or defeat the Rootbound Warden.",Ui.Brass);
        else if (_route.Type==DungeonType.Survival)
        {
            Text(330,392,"Easy has lighter waves and fewer rare drops.",16,Ui.Muted);
            Button(330,446,244,"5 min   /   Easy",()=>Enter(DungeonType.Survival,true));
            Button(588,446,252,"10 min   /   Classic",()=>Enter(DungeonType.Survival));
        }
        else
        {
            Wrap(330,392,505,_route.Type==DungeonType.Hunt ?
                $"Defeat {_region.Captain} and "+(_region==Province.Woods ? "clear a combat room." : "take the seal.") :
                "Pick up ground loot before leaving. Uncollected items stay behind.",Ui.Muted);
            Button(330,446,510,"Enter "+_route.Name,()=>Enter(_route.Type));
        }
        Button(26,536,270,_hard ? "Veteran" : "Standard",()=>{ _hard=!_hard; Render(); });
        Wrap(310,536,546,"Veteran doubles enemy damage and victory XP. Death keeps owned gear and one secured find.",Ui.Muted);
        var journal=SideEvent.Pool.Where(e=>world.Fragments.Contains(_region.Id+"/"+e.Id))
            .Select(e=>e.Name+"   /   "+e.Fragment).Prepend(_region.Story).ToArray();
        _fragment%=journal.Length;
        Wrap(30,607,682,world.Fragments.Contains(_region.Id) ? journal[_fragment] :
            "Return with loot to uncover this region’s history.",_region.Tint);
        if (journal.Length>1)
            Button(726,603,138,$"Lore  {_fragment+1}/{journal.Length}  ›",()=>{ _fragment++; Render(); });
        Wrap(30,666,816,Short(_message),Ui.Brass);
    }

    private void Enter(DungeonType format, bool shortSurvival = false,Contract? challenge=null)
    {
        if (!Account.World.Open(_region,Account.Hero.Level)) return;
        var journey=Account.Hero.Journey;
        if (challenge!=null)
        {
            if (!challenge.Allowed(Account.Hero,Account.World,_region,format)) return;
            var old=journey.Plan;
            if (old!=null && old==(challenge with { Endless=false })) journey.Plan=null;
            journey.Sequence++;
            if (!Save()) { journey.Sequence--; journey.Plan=old; Render(); return; }
        }
        else if (!Save()) { Render(); return; }
        LeaveHub();
        _panel.Hide();
        GetTree().Paused = false;
        _mode = new SurvivalMode { Game = this, Region=_region, Format = format, Challenge=challenge, Hard = challenge==null && _hard, ShortSurvival = shortSurvival,
            ProcessMode = ProcessModeEnum.Always };
        AddChild(_mode);
    }

    internal void OpenTraining() { _page = Service.Training; Render(); }

    private void Progression(Hero h)
    {
        string xp = h.Level >= Hero.Rules.Cap ? "MAX" : $"{h.Experience}/{Hero.Rules.Required(h.Level)} XP";
        if (_mode!=null) Text(673,92,"Preview only. Train in Haven.",16,Ui.Brass);
        Text(42, 87, $"{xp}    •    {h.AttributePoints} attribute points    •    {h.PassivePoints} passive points", 17);
        var body = (_haven?.Actor ?? _mode!.Actor).Body;
        var g = body.Gear;
        string[] effects = ["1% physical", "1% attack speed", "1% elemental", "5 health", "3 capacity", "1 recovery/s"];
        for (int i = 0; i < Hero.Primary.Length; i++)
        {
            var stat = Hero.Primary[i];
            Button(42, 145 + i * 53, 544, $"+   {stat}    {g[stat]}     /    {effects[i]}",
                () => Change(h.Allocate(stat)), _mode==null && h.AttributePoints > 0);
        }
        Button(42, 476, 544, "Refund attributes", () => { h.RefundAttributes(); Change(true); },_mode==null);
        Ui.Surface(_panel,652,128,604,462);
        Text(674,156,"Training",26,Ui.Brass);
        Text(674,206,$"{h.PassivePoints} general points    •    {h.Points} specialization points");
        Text(674,261,$"Health   {body.Maximum}     •     Armor   {body.Stats.Armor.Value}",18);
        Text(674,303,$"{h.Resource.Name}   {h.Resource.Capacity+g[GearStat.Mana]}     •     Recovery   {h.Resource.Regen+g[GearStat.ManaRegen]}/s",18);
        Text(674,345,$"{h.Points} specialization points",18,Ui.Jade);
        Text(674,403,$"Primary at level {h.Class.PrimaryLevel}    •    Secondary at level {h.Class.SecondaryLevel}\nSkill points every {Hero.SkillInterval} permanent levels per unlocked skill.");
        Text(674,481,$"Refunds cost {h.Price} gold per point. Free before level {Hero.PaidLevel}.",16,Ui.Jade);
        if (h.PreviousPaths.Length > 0)
            Wrap(674,522,535,"Prior build   "+Short(string.Join("  ",h.PreviousPaths)),Ui.Muted,13);
    }

    private Rect2? _pickerBounds;
    internal int PickingSlot => _panel.Visible && _pickerBounds.HasValue ? _selected : -1;

    internal void PickSkill(int index,int center)
    {
        if (_mode != null && _mode.Run.State != RunState.Active) return;
        var h = Account.Hero;
        var skills = _mode?.Skills ?? _haven!.Hud.Skills;
        var slots = skills.Slots;
        bool manual = index < slots.ManualCount;
        string binding = manual ? Binding($"skill_{index+1}") : $"Auto {index-slots.ManualCount+1}";
        var choices = SkillCatalog.All.Where(s => manual == (s.Activation==Activation.Manual) &&
            (h.Unlocked.Contains(s.Id) || _mode?.Run.Upgrades.History.Any(u=>u.Learn==s)==true)).ToArray();
        Clear(framed:false);
        _back = ContinuePlay;
        if (_haven != null) _hint.Show();
        _selected = index;
        bool occupied = slots[index]!=null;
        int count = choices.Length + (occupied ? 1 : 0);
        int columns = Math.Clamp(count,1,6);
        int width = columns*48+12;
        int height = 12+48*Math.Max(1,(count+columns-1)/columns);
        int x = center-width/2;
        int y = Mathf.RoundToInt(705-101*Ui.Scale)-height;
        _ui.Layer = BattleHud.HudLayer+1;
        _pickerBounds = new Rect2(x,y,width,height);
        Ui.Surface(_panel,x,y,width,height,Ui.Brass);

        void Assign(SkillDefinition? choice)
        {
            if (_mode==null)
            {
                if (!h.Assign(index,choice?.Id)) return;
                RefreshActor();
                Save();
            }
            else
            {
                if (!slots.Equip(index,choice)) return;
                if (choice!=null && choice.Id==h.Favored)
                    slots[index]!.Modify(new(CooldownReduction:.1f));
            }
            ContinuePlay();
        }
        for (int i=0;i<count;i++)
        {
            var skill = i<choices.Length ? choices[i] : null;
            var button = Button(x+9+i%columns*48,y+9+i/columns*48,42,skill==null ? "×" : "",
                ()=>Assign(skill),selected:skill!=null && slots[index]?.Definition.Id==skill.Id,
                glyph:skill==null ? -1 : Art.Glyph(skill.Id));
            button.IconAlignment = HorizontalAlignment.Center;
            string scope = _mode==null ? "Saved" : "This run";
            button.TooltipText = skill==null ? $"Clear {binding}    •    {scope}" :
                $"{skill.Name}    •    {binding}    •    {scope}\n{skill.Description}\n{skills.PaymentFor(skill).Summary(skill)}";
        }
        if (count==0) Text(x+18,y+16,"—",18,Ui.Muted);
    }

    private int _supportIndex;
    private int _skillPage;
    private void Skills(Hero h)
    {
        Ui.Surface(_panel,26,95,308,535);
        Ui.Surface(_panel,355,95,332,535);
        Ui.Surface(_panel,708,95,538,535);
        Text(44,111,"Manual",20,Ui.Brass);
        Text(44,362,"Automatic",20,Ui.Jade);
        for (int i = 0; i < h.Skills.Length; i++)
        {
            int index = i;
            bool manual = i < h.Manual;
            string key = manual ? Binding($"skill_{i+1}") : $"A{i-h.Manual+1}";
            var def = SkillCatalog.All.FirstOrDefault(s => s.Id == h.Skills[index]);
            Button(44,153+(manual ? i*49 : 250+(i-h.Manual)*49),268,
                $"{key}     {def?.Name ?? "Empty"}{(def != null && h.Favored == def.Id ? "   ★" : "")}",
                () => { _selected = index; _preview = def ?? _preview; Render(); },selected:i==_selected,
                glyph:def == null ? -1 : Art.Glyph(def.Id));
        }
        Button(374,104,68,"‹",()=>{ _skillPage=(_skillPage+5)%6; Render(); });
        Text(463,111,$"Library  {_skillPage+1}/6",18,Ui.Brass);
        Button(600,104,68,"›",()=>{ _skillPage=(_skillPage+1)%6; Render(); });
        var preview = _haven!.Hud.Skills;
        string Details(SkillDefinition skill)
        {
            var instance = new SkillInstance(skill);
            if (h.Favored == skill.Id) instance.Modify(new(CooldownReduction:.1f));
            return preview.Describe(instance);
        }
        int row = 0;
        foreach (var skill in SkillCatalog.All.OrderByDescending(s=>h.Unlocked.Contains(s.Id)).Skip(6*_skillPage).Take(6))
        {
            string state = h.Unlocked.Contains(skill.Id) ? skill.Activation.ToString() : $"Lv {Hero.UnlockAt(skill.Id)}";
            Button(374,153+row++*63,294,$"{skill.Name}    •    {state}",
                () => { _preview = skill; _supportIndex=0; Render(); },selected:skill == _preview,glyph:Art.Glyph(skill.Id)).TooltipText =
                $"{skill.Name}   •   {skill.Activation}   •   {preview.PaymentFor(skill).Summary(skill)}\n{skill.Description}\n{Details(skill)}\n{skill.Tags}";
        }
        Button(374,565,294,"Clear slot",()=>Change(h.Assign(_selected,null)),_selected >= 0 && h.Skills[_selected]!=null);
        var pick = _preview;
        bool known = h.Unlocked.Contains(pick.Id);
        bool fits = _selected >= 0 && (_selected < h.Manual) == (pick.Activation == Activation.Manual);
        Text(731,113,pick.Name+"   •   "+pick.School+"   •   Rank 1",19,Ui.Brass);
        Text(731,150,pick.Description,15);
        var plan = new ResourcePlan(Account.Pack);
        var payment = plan.Resolve(pick);
        int max = h.Resource.Name==payment.Fuel ? h.Resource.Capacity+Account.Pack.Bonuses()[GearStat.Mana] :
            plan.Extras.Find(r=>r.Name==payment.Fuel)?.Capacity ?? 0;
        string stateText = !known ? "Locked" : pick.RequiredStack != null && pick.RequiredStack != ChargeRule.For(h)?.Name ? "Requires "+pick.RequiredStack : max==0 && payment.Amount>0 ? $"No {payment.Fuel} pool" :
            max<payment.Amount+payment.Reserve ? "Capacity too low" : "Available";
        Text(731,177,payment.Summary(pick),14);
        Text(731,201,$"{stateText}   •   {pick.Activation}   •   {pick.Tags}",13,Ui.Brass);
        Text(731,226,Details(pick),14,Ui.Jade);
        Text(731,275,"Mastery   •   "+string.Join(" / ",Branches(pick.Id)),14);
        Text(731,298,h.Favored==pick.Id ? "Favorite   •   −10% cooldown" : "No favorite bonus",14,Ui.Muted);
        var links=new ScrollContainer { Position=new(731,326), Size=new(496,104),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        var connections=new VBoxContainer { CustomMinimumSize=new(468,0) };
        links.AddChild(connections);
        _panel.AddChild(links);
        foreach (var link in Synergy.All.Append(Synergy.Signature(h.Class)).Where(s=>s.Skills.Contains(pick)))
        {
            var label=new Label { Text=link.Name+"   •   "+string.Join(" + ",link.Skills.Select(s=>s.Name))+
                (link.Rank>1 ? $" (rank {link.Rank})" : "")+(link.Support==null ? "" : " + Quick hands ×2")+
                "\n"+link.Description, Modulate=new Color(Ui.Jade), AutowrapMode=TextServer.AutowrapMode.WordSmart };
            label.AddThemeFontSizeOverride("font_size",14);
            connections.AddChild(label);
        }
        var options=SupportRule.All.Where(r=>r.Fits(pick)).ToArray();
        if (options.Length>0)
        {
            _supportIndex%=options.Length;
            var option=options[_supportIndex];
            var attached=h.Attached(pick.Id);
            Text(731,439,$"Support   {attached}    •    One per skill",15,Ui.Brass);
            Button(731,464,240,$"{option.Id}    ›",()=>{ _supportIndex++; Render(); })
                .TooltipText=$"{option.Id}\n{option.Description}\nCompatible with {pick.Name}";
            Button(980,464,247,attached==option.Id ? "Remove support" : attached==Support.None ? "Attach" : "Replace "+attached,
                ()=>Change(h.Attach(pick.Id,attached==option.Id ? Support.None : option.Id)),known);
            Text(731,514,option.Description,14,Ui.Jade);
        }
        Button(731,565,252,!known ? $"Unlock at Lv {Hero.UnlockAt(pick.Id)}" : _selected < 0 ? "Choose a slot" :
            !fits ? "Incompatible slot" : "Equip skill",()=>Change(h.Assign(_selected,pick.Id)),known && fits);
        Button(994,565,233,"Toggle favorite",()=>Change(h.Favor(_selected)),_selected>=0 && h.Skills[_selected]==pick.Id);
        Button(44,565,268,"Restore class starters",()=>
        {
            h.EquipClassPair();
            _skillPage=0;
            _preview=SkillCatalog.All.Single(s=>s.Id==h.Class.ManualSkill);
            Change(true);
        }).TooltipText = "Reset the first manual and automatic slots. Other learned skills stay unlocked.";
        Text(42,640,"Choose a slot and skill. Learn through levels, training, paths, weapons and tomes.",15);
    }

    private SkillDefinition _preview = SkillCatalog.Fireball;

    private Quality _minimum;
    private bool _selling;
    private string? _stock;
    private readonly Stack<Item> _buyback = new();

    private void SellOne(Loadout pack,int index,Item item)
    {
        _selling = true;
        Change(pack.Sell(index,item,_buyback),$"Sold for {Commerce.Offer(item)} gold");
    }

    private void Confirm(string title,string details,Action action)
    {
        Clear(framed:false);
        _back = Render;
        Ui.Surface(_panel,310,86,660,549);
        Text(351,126,title,24,Ui.Brass);
        var scroll=new ScrollContainer { Position=new(351,182), Size=new(566,348),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(new Label { Text=details, AutowrapMode=TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize=new(540,0) });
        _panel.AddChild(scroll);
        Button(351,550,264,"Cancel",Render);
        Button(636,550,284,"Confirm",action,selected:true);
    }

    private void BulkAction(Loadout pack)
    {
        var action = _page switch
        {
            Service.Stash => Loadout.Batch.Stash,
            Service.Merchant => Loadout.Batch.Sell,
            Service.Forge => Loadout.Batch.Recycle,
            _ => throw new InvalidOperationException("Unknown item service")
        };
        var stash = Account.Stash;
        var quote = pack.Bulk(action,stash,preview:true);
        string label = action+" all";
        string reward = quote.Reward+(action==Loadout.Batch.Sell ? " gold" : " iron");
        bool storing = action==Loadout.Batch.Stash;
        string quantity = quote.Count==1 ? "1 item" : $"{quote.Count} items";
        string summary = storing ? quantity : $"{quantity}    /    {reward}";
        void Apply()
        {
            var result = pack.Bulk(action,stash);
            Change(result.Count>0,storing ? $"Stashed {quantity}" : $"{quantity}    •    Received {reward}");
        }
        Button(42,499,540,label+"    /    "+summary,()=>
        {
            if (storing) Apply();
            else Confirm($"{action} {quantity}?",
                $"You will receive {reward}.\n\nAll eligible items in your pack will be permanently removed,\nincluding rare and upgraded gear. Equipped items and\nprotected starters stay with you.",Apply);
        },quote.Count>0);
        Text(42,557,"Applies to pack items only. Equipped gear and starters stay put.",15,Ui.Muted);
    }

    private void Filters()
    {
        Clear(framed:false);
        _back=Render;
        var hero=Account.Hero;
        var f=hero.Filter;
        Ui.Surface(_panel,260,52,760,610);
        void Edit(Action change) { change(); Save(); Filters(); }
        void Field<T>(int i,string label,T value,T[] options,Action<T> apply)
        {
            string shown=value?.ToString() ?? "";
            Button(286+i%2*356,146+i/2*54,344,label+"   /   "+(shown=="" ? "Any" : shown),
                ()=>Edit(()=>apply(options[(Array.IndexOf(options,value)+1)%options.Length])));
        }
        Button(286,78,344,$"Profile {hero.FilterIndex+1}   /   {f.Name}",
            ()=>Edit(()=>hero.FilterIndex=(hero.FilterIndex+1)%hero.Filters.Count));
        Button(642,78,162,"New",()=>Edit(()=>{
            hero.Filters.Add(new(){Name="Custom "+(hero.Filters.Count+1)});
            hero.FilterIndex=hero.Filters.Count-1;
        }),hero.Filters.Count<12);
        Button(818,78,168,"Done",Render);
        Field(0,"Minimum",f.Minimum,Enum.GetValues<Quality>(),v=>f.Minimum=v);
        Field(1,"Category",f.Category,new[]{ItemCategory.Equipment,ItemCategory.Weapon,ItemCategory.Armor,ItemCategory.Shield,ItemCategory.Accessory,ItemCategory.Offhand},v=>f.Category=v);
        Field(2,"Level ≥",f.Level,new[]{1,3,5,8,10,13,15,20},v=>f.Level=v);
        Field(3,"Class",f.Kind,LootFilter.Kinds,v=>f.Kind=v);
        Field(4,"Base",f.BaseId,ItemCatalog.Items.Select(d=>d.Id).Prepend("").ToArray(),v=>f.BaseId=v);
        Field(5,"Affix",f.Affix,ItemCatalog.Affixes.Select(a=>(GearStat?)a.Stat).Prepend(null).ToArray(),v=>f.Affix=v);
        Field(6,"Tier or better",f.Tier,new[]{4,3,2,1},v=>f.Tier=v);
        Field(7,"Open socket",f.Socket,new[]{false,true},v=>f.Socket=v);
        Button(286,376,344,f.Highlight ? "Highlight matches" : "Hide other drops",()=>Edit(()=>f.Highlight=!f.Highlight));
        Button(642,376,344,f.Notify ? "Sound on matches" : "Silent",()=>Edit(()=>f.Notify=!f.Notify));
        Button(286,435,700,f.Recycle ? "Auto-recycle ON   /   Disable" : "Auto-recycle off   /   Configure",()=>{
            if (f.Recycle) Edit(()=>f.Recycle=false);
            else Confirm("Enable auto-recycling?", "At the blacksmith, destroy newly extracted Common and\nUncommon pack items outside this filter for iron.\nSpecial, protected and modified gear is excluded.",
                ()=>Edit(()=>f.Recycle=true));
        });
        Text(286,506,"All rules must match. Hold Alt to reveal hidden drops.\nTier 4 accepts items without affixes unless an affix is selected.\nAuto-recycling applies only to fresh, ordinary low-tier drops at the forge.",16,Ui.Muted);
        Ui.Window(_panel);
    }

    private int _recipe, _target, _choice;
    private void Forge(Loadout pack,Item? item)
    {
        int index=_selected;
        var r=Smithing.Recipes[_recipe];
        Button(660,100,60,"‹",()=>Cycle(-1));
        Button(728,100,422,r.Name,()=>Cycle(1));
        Button(1158,100,60,"›",()=>Cycle(1));
        void Cycle(int step)
        {
            _recipe=(_recipe+step+Smithing.Recipes.Length)%Smithing.Recipes.Length;
            _choice=_target=0;
            Render();
        }
        Text(660,160,$"Cost   {r.Cost}     •     Owned dust   {pack.Dust}",16);
        if (item!=null && r.Action!=Method.Create)
        {
            Button(660,196,554,item.Name+"    •    Hover for details",()=>{},item:item);
            if (item.Rolls.Count>0 && r.Action is Method.Remove or Method.Replace or Method.Roll or Method.Preserve or Method.Raise)
            {
                _target%=item.Rolls.Count;
                var roll=item.Rolls[_target];
                Button(660,248,554,$"Target   T{roll.Tier} {roll.Definition.Name}   {roll.Value} [{roll.Minimum}–{roll.Maximum}]",
                    ()=>{ _target++; Render(); });
            }
            string[] choices=r.Action switch
            {
                Method.Inlay=>Smithing.Runes.Select(b=>b.ToString()).ToArray(),
                Method.Enchant=>Smithing.Enchants.Select(b=>b.ToString()).ToArray(),
                Method.Add or Method.Replace=>["Prefix","Suffix"],
                _=>[]
            };
            if (choices.Length>0) Button(660,302,554,"Choose   /   "+choices[_choice],()=>{ _choice=(_choice+1)%choices.Length; Render(); });
        }
        int target=_target, choice=_choice;
        var issue=pack.CraftIssue(index,item,r,target,choice);
        Text(660,360,issue ?? "Ready   •   Review before applying",16,issue==null ? Ui.Jade : "ff9381");
        Button(660,396,554,"Review craft",()=>
        {
            var details=r.Action==Method.Create ? "One random Uncommon item" : item!.Name;
            string Target() => item!.Rolls[target].Definition.Name;
            string effect=r.Action switch
            {
                Method.Replace => $"Lose {Target()} and roll a random {(AffixKind)(choice+1)}.",
                Method.Add => $"Roll one random {(AffixKind)(choice+1)}.",
                Method.Roll => $"Reroll {Target()} in [{item!.Rolls[target].Minimum}–{item.Rolls[target].Maximum}].",
                Method.Raise => $"{Target()} becomes T{item!.Rolls[target].Tier-1}. The value rolls again.",
                Method.Reforge => "Lose every explicit roll. Generate the same number of new affixes.",
                Method.Preserve => $"Keep {Target()}. Replace the other affixes randomly.",
                Method.Remove => $"Remove {Target()} and leave an empty affix slot.",
                Method.Drill => $"Socket count   {item!.Sockets} → {item.Sockets+1}",
                Method.Inlay => $"Add rune   {Smithing.Runes[choice]}",
                Method.Extract => $"Destroy rune   {item!.Runes[^1]}",
                Method.Enchant => $"Replace {item!.Enchant?.ToString() ?? "empty enchantment"} with {Smithing.Enchants[choice]}",
                Method.Cleanse => $"Remove {item!.Enchant}",
                _ => "The base and affix are random."
            };
            Confirm(r.Name,$"{details}\n{r.Cost}\n\n{effect}",()=>
            {
                if (!pack.Craft(index,item,r,target,choice)) { Change(false); return; }
                _message="Crafted   •   "+r.Name;
                Save();
                Render();
            });
        },issue==null);
    }

    private void Items(Loadout pack)
    {
        static string Space(Loadout bag) => $"{Enumerable.Range(0,bag.Capacity).Count(i=>bag.At(i)!=null)}/{bag.Capacity}";
        Ui.Surface(_panel,18,80,594,400);
        Ui.Surface(_panel,639,80,619,552);
        Text(42, 100, $"Character pack    •    {Space(pack)}", 22,Ui.Brass);
        Grid(pack, false, 42, 0);
        BulkAction(pack);
        Button(42, 420, 178, "Sort pack", () => { pack.Sort(); Change(true); });
        Button(230, 420, 326, $"Claim pending reward ({Account.Overflow.Count})",
            () => Change(Account.Claim()), Account.Overflow.Count > 0);
        if (_page == Service.Stash)
        {
            Text(656, 100, $"Shared stash    {Space(Account.Stash)}    •    Page {_stashPage + 1}", 22);
            Grid(Account.Stash, true, 656, _stashPage);
            Button(656, 420, 200, "Sort stash", () => { Account.Stash.Sort(); Change(true); });
            if (Account.Stash.Capacity > 20)
                Button(860, 420, 200, "Next page", () =>
                {
                    _stashPage = (_stashPage + 1) % ((Account.Stash.Capacity + 19) / 20);
                    Render();
                });
            int available = Account.Stash.Bulk(Loadout.Batch.Stash,pack,preview:true).Count;
            Button(986,490,246,$"Unstash all    /    {available}",() =>
            {
                int moved = Account.Stash.Bulk(Loadout.Batch.Stash,pack).Count;
                Change(moved>0,moved==1 ? "Withdrew 1 item" : $"Withdrew {moved} items");
            },available>0);
            Button(656,490,315,$"Highlight ≥ {_minimum}",()=>{
                _minimum = (Quality)(((int)_minimum+1)%ItemCatalog.Qualities.Count);
                Render();
            });
            Text(42,594,"Double-click or drag to transfer in either direction.",15);
            Button(656,554,576,"Loot filters   /   "+Account.Hero.Filter.Name,Filters);
            return;
        }
        var chosen = pack.At(_selected);
        if (_page == Service.Merchant)
        {
            Text(42,594,"Double-click to buy or sell. Buyback lasts until you leave.",15);
            if (_buyback.TryPeek(out var last))
            {
                // The first click restores one item. Ignore the second click if it lands on the next sale.
                void Undo() => Change(pack.BuyBack(_buyback),"Bought back "+last.Name);
                Button(656,574,565,$"Buy back   /   {last.Name}   •   {Commerce.Offer(last)} gold",
                    Undo,pack.Free>=0 && pack.Gold>=Commerce.Offer(last),item:last).QuickAction = () => { };
            }
            void Switch(bool sell) { _selling = sell; _selected = -1; Render(); }
            Button(656,102,263,"Buy",()=>Switch(false),selected:!_selling);
            Button(935,102,263,"Sell",()=>Switch(true),selected:_selling);
            if (!_selling)
            {
                int row = 0;
                foreach (var id in Commerce.Stock)
                {
                    var def = ItemCatalog.Items.Single(d=>d.Id==id);
                    var stock = ItemGenerator.Fixed(def);
                    int price = Commerce.Price(def);
                    void Purchase() => Change(pack.Buy(id),"Purchased");
                    bool available = pack.Gold >= price && pack.Free >= 0 && pack.Level >= def.RequiredLevel;
                    var entry = Button(656,160+row++*56,580,$"{def.Name}     /     {price} gold",
                        ()=>{ _stock=id; Render(); },available,item:stock,selected:_stock==id);
                    entry.QuickAction = Purchase;
                    if (_stock==id)
                        Button(656,506,565,$"Confirm purchase    /    {price} gold",Purchase,available);
                }
                if (_stock==null) Text(656,514,pack.Free < 0 ? "Pack full" : "Hover for details. Double-click to buy.",17,Ui.Muted);
            }
            else if (chosen is { Starter:false })
            {
                Button(656,174,540,chosen.Name+"   •   Hover to inspect",()=>{},item:chosen);
                Text(656,245,chosen.Locked || chosen.Favorite ? "Unlock or clear favorite before selling." : chosen.Definition.Description,15);
                string sale = $"Sell {chosen.Name} for {Commerce.Offer(chosen)} gold";
                Button(656,510,520,sale,()=>Confirm(sale,InventoryView.Describe(chosen),
                    ()=>SellOne(pack,_selected,chosen)),!chosen.Locked && !chosen.Favorite);
            }
            else Text(656,177,"Choose a non-starter item in your pack.");
            return;
        }
        Text(42,594,"Double-click an item to review recycling.",15);
        var recipe = Commerce.Temper;
        Forge(pack,chosen);
        if (chosen is not { Starter: false }) return;
        string description = InventoryView.Describe(chosen);

        string preview = chosen.Upgrade >= recipe.Limit ? "Maximum rank" :
            $"{chosen.Base}   →   {chosen.Base with { Value = chosen.Base.Value + recipe.Increase }}";
        Text(658,470,$"Rank {chosen.Upgrade}/{recipe.Limit}   •   {preview}",16,Ui.Jade);
        Button(658,520,520,"Temper selected item",()=>Confirm("Confirm tempering",description+"\n"+preview+
            $"\nCost    {recipe.Gold} gold   {recipe.Iron} iron",()=>Change(pack.UpgradeItem(_selected,chosen))),
            !chosen.Locked && chosen.Upgrade < recipe.Limit && pack.Gold >= recipe.Gold && pack.Iron >= recipe.Iron);
        string salvage = $"Salvage permanently    /    +{ItemCatalog.Qualities[(int)chosen.Quality].Salvage} iron"+(chosen.Quality>=Quality.Rare ? "   +1 dust" : "");
        Button(658,573,520,salvage,()=>Confirm(salvage,description,()=>Change(pack.Salvage(_selected,chosen),"Salvaged")),!chosen.Locked && !chosen.Favorite);
    }

    private void Grid(Loadout bag, bool stash, int x, int page)
    {
        for (int i = 0; i < 20; i++)
        {
            int index = i + page * 20;
            if (index >= bag.Capacity) break;
            var item = bag.At(index);
            var cell = Button(x + i % 4 * 143, 155 + i / 4 * 49, 138, item?.Name ?? "", () =>
            {
                if (_page == Service.Stash && _selected >= 0)
                {
                    var source = _fromStash ? Account.Stash : Account.Pack;
                    Change(source.Transfer(_selected, bag, index));
                }
                else
                {
                    _selected = item == null ? -1 : index;
                    _fromStash = stash;
                    if (_page == Service.Merchant) _selling = true;
                    Render();
                }
            }, item: item, selected: _fromStash == stash && _selected == index);
            cell.EnableDrag(bag,()=>Callable.From(()=>Change(true)).CallDeferred(),index);
            if (item is { Starter:false })
                cell.QuickAction = () =>
                {
                    if (bag.At(index)!=item || _selected!=index || _fromStash!=stash) return;
                    if (_page==Service.Stash)
                    {
                        var destination = stash ? Account.Pack : Account.Stash;
                        Change(bag.Transfer(index,destination,destination.Free),stash ? "Withdrawn" : "Stashed");
                    }
                    else if (_page==Service.Merchant) SellOne(bag,index,item);
                    else if (_page==Service.Forge && !item.Locked && !item.Favorite)
                        Confirm($"Recycle {item.Name} for {ItemCatalog.Qualities[(int)item.Quality].Salvage} iron?",
                            InventoryView.Describe(item),()=>Change(bag.Salvage(index,item),"Salvaged"));
                };
            if (stash && item != null && item.Quality < _minimum) cell.Modulate = new Color(1,1,1,.38f);
        }
    }

    private void Development()
    {
        Text(42, 110, "DEVELOPMENT    /    Changes affect the selected profile", 23);
        Text(42, 166, $"{_store.Path}\nAccount {Account.Id}    Character {Account.Hero.Id}\nVersion {Profile.Version}    XP {Account.Hero.Experience}    Stash {Account.Stash.Items().Count()}    Pack {Account.Pack.Items().Count()}");
        var h = Account.Hero;
        if (OS.IsDebugBuild() && OS.GetCmdlineUserArgs().Contains("--playtest"))
            Button(42,235,540,"Endgame test   /   cap, routes, mastery, funds",()=>{
                Account.Grant(int.MaxValue);
                Account.Pack.Collect(500,100);
                foreach(var region in Province.All)
                {
                    Account.World.Victories.Add(region.Id+"/Hunt");
                    Account.World.Bosses[region.Id]=1;
                }
                foreach(var card in RouteCard.All) h.Journey.Completed[card.Type]=Endgame.Last;
                h.Mastery.Experience=Mastery.Max*Mastery.Step;
                Account.World.Renown=900;
                Change(true);
            });
        Button(42, 298, 300, "+500 permanent XP", () => { Account.Grant(500); Change(true); });
        Button(360, 298, 300, "+5 attribute points", () => { h.AttributePoints += 5; Change(true); });
        Button(678, 298, 300, "+5 passive points", () => { h.PassivePoints += 5; Change(true); });
        Button(42, 355, 300, "Unlock skills", () => { h.Unlocked.UnionWith(SkillCatalog.All.Select(s => s.Id)); Change(true); });
        Button(360, 355, 300, "+500 gold and 50 iron", () => { Account.Pack.Collect(500,50); Change(true); });
        Button(678, 355, 300, "Generate equipment", () => Change(Account.Pack.Add(_generator.Generate(h.Level)!)));
        Button(42, 413, 300, "Save", () => { _message = Save() ? "Saved" : _message; Render(); });
        Button(42,470,300,"Unlock both path tiers",() => { while(h.Level < h.Class.SecondaryLevel) Account.Grant(Hero.Rules.Required(h.Level)-h.Experience); Change(true); });
        Button(360,470,300,"+3 path points",() => { h.ExtraPoints += 3; Change(true); },h.ExtraPoints <= 9997);
        Button(678,470,300,"Reset paths",() => { ResetPaths(h); });
        Button(42,527,300,"Development roster",() => { if (Save()) { LeaveHub(); Roster(); } });
        Button(360,527,300,"+3 mastery per skill",()=> {
            foreach (var s in SkillCatalog.All) h.ExtraMastery[s.Id] = Math.Min(10000,h.ExtraMastery.GetValueOrDefault(s.Id)+3);
            Change(true);
        });
        Button(678,527,300,"Inspect talents",()=>OpenTree(h.Class.Id,true));
        Text(42,590,$"{h.Class.Name}    {h.Resource.Name}    {h.Resource.Sources}    •    {h.Path?.Effect}\n{string.Join("    ",h.Bonuses())}",14);
        Button(360, 413, 300, "Reload", Load, !_unsaved);
    }
}
