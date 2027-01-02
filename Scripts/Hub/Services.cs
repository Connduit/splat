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
            Sound.Play(_page switch {
                Service.Forge=>Cue.Forge, Service.Merchant or Service.Alchemist=>Cue.Trade,
                Service.Talents or Service.Skills or Service.Paths or Service.Training=>Cue.Allocate,
                _=>Cue.Equip
            });
            if (_mode!=null && _page==Service.Skills)
                Account.Hero.ApplySlots(_mode.Skills.Slots);
            else
            {
                RefreshActor();
                Save();
            }
        }
        Render();
    }

    private void Render()
    {
        bool trade = _page is Service.Merchant or Service.Stash or Service.Forge;
        Clear(!trade && _page is not (Service.Gate or Service.Skills or Service.Range));
        if (_mode != null) _back = ContinuePlay;
        var h = Account.Hero;
        if (_mode==null && _haven!=null)
        {
            if (_page==Service.Stylist) { Studio(Account.Pack,h.Style,style=>{ h.Style=style; Save(); Resume(); },Resume); return; }
            if (_page==Service.Archive) { Archive(); return; }
            if (_page==Service.Alchemist) { Materials(); return; }
            if (_page==Service.Range) { RangeMenu(); return; }
        }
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
            Service.Stash => "Stash", Service.Forge => "Blacksmith",
            Service.Merchant => "Merchant", Service.Skills => "Skill Loadout",
            _ => "Development"
        };
        if (trade)
        {
            Ui.InventoryHeader(_panel,pack,32);
            Ui.PanelTitle(_panel,660,580,title,
                _page==Service.Forge ? 22 : _page==Service.Stash ? 21 : 17);
            if (_page!=Service.Stash) Ui.Caption(_panel,310,30,286,$"{pack.Gold} gold     {pack.Iron} iron     {pack.Dust} dust",16,Ui.Brass,HorizontalAlignment.Right);
        }
        else
        {
            Text(42,22,title,28,Ui.Brass);
            Text(_page==Service.Skills ? 726 : 564,32,$"{h.Name}   /   {h.Class.Name}   •   Lv {h.Level}",16,Ui.Muted);
        }
        switch (_page)
        {
            case Service.Skills: Skills(h); break;
            case Service.Stash: case Service.Merchant: case Service.Forge: Items(pack); break;
            case Service.Debug: Development(); break;
        }
        bool currency=_page==Service.Stash && _currencyTab;
        if (currency) Ui.Caption(_panel,32,399,564,Short(_message),15,Ui.Brass);
        else Wrap(42, trade ? (_page==Service.Stash ? 530 : 492) : 658, 560, Short(_message), "f4cd91");
        // With swapped sides the first frame is the player's inventory.
        if (trade) Ui.InventoryPair(_panel,swapSides:true);
        if (_page==Service.Skills) Ui.Pair(_panel,698);
    }

    private Province _region=Province.Crypt;
    private int _fragment;
    private RouteCard _route=RouteCard.All[0];

    private void Gate()
    {
        Ui.Window(_panel,890,720,.87f,left:true);
        var world=Account.World;
        bool Open(Province p)=>Account.Hero.CanEnter(p,_route.Type,world);
        Text(28,20,"Dungeon Gate    /    World Routes",26,Ui.Brass);
        Button(515,18,185,"Endgame",ConfigureGate,Open(_region));
        foreach (var place in Province.All)
        {
            Button(26+place.Index%3*284,70+place.Index/3*48,270,place.Name+(Open(place) ? $"   •   Lv {place.Level}" : $"   /   Lv {place.Level} locked"),()=>{
                _region=place;
                _fragment=0;
                Render();
            },selected:place==_region).AddThemeFontSizeOverride("font_size",15);
        }
        Ui.Surface(_panel,26,174,270,344);
        int y=186;
        foreach (var route in RouteCard.All)
        {
            Button(40,y,242,route.Name+(Account.Hero.Clears.Contains(_region.Id+"/"+route.Type+"/high-risk") ? "   ◆" : Account.Hero.Clears.Contains(_region.Id+"/"+route.Type) ? "   ✓" : ""),()=>{ _route=route; Render(); },selected:route==_route);
            y+=54;
        }
        Ui.Surface(_panel,310,174,554,344);
        var crest=new Control { Position=new(824,204),MouseFilter=Control.MouseFilterEnum.Ignore };
        crest.Draw+=()=>Art.ProvinceProp(crest,_region.Index,new Vector2(0,28),62);
        _panel.AddChild(crest);
        bool rival=_route.Type==DungeonType.Expedition;
        string boss=rival ? _region.Rival : _region.Sovereign;
        Ui.Caption(_panel,330,184,456,_region.Faction+"    /    "+boss,19,_region.Tint);
        Text(330,214,$"Suggested Lv {_region.Level}   ·   {_region.Element}   ·   {_region.ExperiencePercent(Account.Hero.Level)}% XP   ·   {_region.Hazard}",14);
        Ui.Caption(_panel,330,236,514,$"Drops   ·   Lv {_region.Level} gear   ·   {_region.Focus} focus   ·   Orbs   ·   {WorldLoot.MaterialPreview(_region.Level)}",14,Ui.Jade);
        Wrap(330,262,506,_route.Aim,Ui.Brass,16);
        Wrap(330,297,506,_route.Exit,Ui.Jade,15);
        Text(330,328,$"T5 Hunt   •   {Pinnacle.For(_region.Id).Name}    /    "+(Endgame.Eligible(Account.Hero,world,_region) ? "Endgame open" : "Lv 50 + ruler + return"),14,Ui.Muted);
        string key=_region.Id+"/"+_route.Type;
        Text(330,350,$"Kills   {world.BestKills.GetValueOrDefault(key)}   •   Rulers   {world.Bosses.GetValueOrDefault(_region.Id)}   •   Depth   {world.Depth}   •   Region mastery   {world.Mastered(_region)}/12",15);
        bool available=Open(_region);
        if (!available && _region.Index>0 && !Account.Hero.Clears.Contains(Province.All[_region.Index-1].Id+"/"+_route.Type))
            Wrap(330,392,506,$"Clear {Province.All[_region.Index-1].Name} on {_route.Name} with this character first.",Ui.Brass);
        else if (!available)
            Wrap(330,392,506,_region==Province.Woods ? "Reach level 6 or return successfully from a run." :
                _region==Province.Depths ? "Reach level 13 or defeat a Woods ruler." : $"Reach level {_region.Level} to unlock {_region.Name}.",Ui.Brass);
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
                rival ? $"Guarded by {_region.Lieutenant}. Raid cleared rooms for Epic gear." :
                $"Salvage {boss} gear for {Loadout.Materials[Loadout.CatalystTier]}.",Ui.Muted);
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

    private void Enter(DungeonType format, bool shortSurvival = false,Contract? challenge=null,string? exclusive=null)
    {
        if (!Account.Hero.CanEnter(_region,format,Account.World)) return;
        var journey=Account.Hero.Journey;
        if (challenge!=null)
        {
            if (!challenge.Allowed(Account.Hero,Account.World,_region,format)) return;
            var old=journey.Plan;
            string ruler=challenge.Ruler(_region);
            if (exclusive!=null)
            {
                if (!journey.CanFocus(challenge,_region,exclusive)) return;
                journey.Seals[ruler]=0;
            }
            if (old!=null && old==(challenge with { Endless=false })) journey.Plan=null;
            journey.Sequence++;
            if (!Save())
            {
                journey.Sequence--;
                journey.Plan=old;
                if (exclusive!=null) journey.Seals[ruler]=Journey.SealCost;
                Render();
                return;
            }
            if (exclusive!=null) challenge=challenge with { Exclusive=exclusive };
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
        Text(42, 87, $"{xp}    •    {h.AttributePoints} attribute points    •    {h.PassivePoints} shared   •   {h.ClassPoints} class", 17);
        var body = (_haven?.Actor ?? _mode!.Actor).Body;
        var g = body.Gear;
        string[] effects = ["1% physical", "1% attack speed", "1% elemental", "5 health", h.Resource.Name=="Rage" ? $"Rage capped at {h.Resource.Capacity}" : $"3 Maximum {h.Resource.Name}", "1 recovery/s"];
        for (int i = 0; i < Hero.Primary.Length; i++)
        {
            var stat = Hero.Primary[i];
            Button(42, 145 + i * 53, 544, $"+   {stat}    {g[stat]}     /    {effects[i]}",
                () => Change(h.Allocate(stat)), _mode==null && h.AttributePoints > 0);
        }
        var dependent=Enum.GetValues<GearSlot>().Select(Account.Pack.Worn)
            .FirstOrDefault(i=>i!=null && !i.Definition.Meets(h,includeAllocated:false));
        int fee=h.AttributeRefundCost;
        var refund=Button(42,476,544,fee>0 ? $"Refund Attributes   /   {fee} gold" : "Refund Attributes",
            ()=>Change(h.RefundAttributes(Account.Pack)),
            _mode==null && dependent==null && fee>0 && Account.Pack.Gold>=fee);
        if (dependent!=null) refund.TooltipText=$"Unequip {dependent.Name} before refunding its required attributes.";
        Ui.Surface(_panel,652,128,604,462);
        Text(674,156,"Training",26,Ui.Brass);
        Text(674,206,$"{h.PassivePoints} shared   •   {h.ClassPoints} class   •   {h.Points} specialization");
        Text(674,261,$"Health   {body.Maximum}     •     Armor   {body.Stats.Armor.Value}",18);
        Text(674,303,$"{h.Resource.Name}   {h.Resource.Maximum(g[GearStat.Mana])}     •     Recovery   {h.Resource.Recovery(h.Resource.Maximum(g[GearStat.Mana]))+g[GearStat.ManaRegen]:0.##}/s",18);
        Text(674,345,$"{h.Points} specialization points",18,Ui.Jade);
        Text(674,403,$"Primary at level {h.Class.PrimaryLevel}    •    Secondary at level {h.Class.SecondaryLevel}\nSocketed skills earn mastery from monster XP.");
        Text(674,481,$"Refunds cost {h.Price} gold per point. Available gold   {Account.Pack.Gold}",16,Ui.Jade);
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
        bool mouse=index==8;
        bool manual = mouse || index < slots.ManualCount;
        var gear=_mode?.Actor.Gear ?? Account.Pack;
        string binding = mouse ? Binding("attack") : manual ? Binding($"skill_{index+1}") : $"Auto {index-slots.ManualCount+1}";
        var choices = SkillCatalog.All.Where(s => manual == (s.Activation==Activation.Manual) &&
            gear.Socketed(s.Id) && (!mouse || slots.Contains(s.Id))).ToArray();
        Clear(framed:false,pause:false);
        _back = ContinuePlay;
        if (_haven != null) _hint.Show();
        _selected = index;
        bool occupied = mouse ? h.MouseSkill!=null : slots[index]!=null;
        int count = choices.Length + (occupied ? 1 : 0);
        int columns = Math.Clamp(count,1,10);
        int width = count==0 ? 204 : columns*48+12;
        int height = 12+48*Math.Max(1,(count+columns-1)/columns);
        int x = Math.Clamp(center-width/2,8,1272-width);
        int y = Mathf.RoundToInt(705-101*Ui.Scale)-height;
        _ui.Layer = BattleHud.HudLayer+1;
        _pickerBounds = new Rect2(x,y,width,height);
        Ui.Surface(_panel,x,y,width,height,Ui.Brass);

        void Assign(SkillDefinition? choice)
        {
            if (PickingSlot!=index || GetTree().Paused) return;
            if (choice!=null && !gear.Socketed(choice.Id)) return;
            if (mouse)
            {
                h.MouseSkill=choice?.Id;
                if (_mode==null) { RefreshActor(); Save(); }
            }
            else if (_mode==null)
            {
                if (!gear.BindSkill(index,choice?.Id)) return;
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
                ()=>Assign(skill),selected:skill!=null && (mouse ? h.MouseSkill : slots[index]?.Definition.Id)==skill.Id,
                glyph:skill==null ? -1 : Art.Glyph(skill.Id));
            button.IconAlignment = HorizontalAlignment.Center;
            string scope = _mode==null ? "Saved" : "This run";
            button.SkillTip=true;
            button.TooltipText = mouse && skill==null ? "Restore basic attack" : skill==null ? $"Clear {binding}    •    {scope}" :
                $"{skill.Name}    •    {binding}    •    {scope}\n{skill.Description}\n{skills.PaymentFor(skill).Summary(skill)}\n{skills.Scaling(skill,compact:true)}";
        }
        if (count==0) Text(x+14,y+16,Binding("skills")+"  ·  Assign sockets",15,Ui.Muted);
    }

    private bool _supports;
    private string _query="";
    private readonly HashSet<string> _filters=new();
    private void ResetLibrary(bool supports=false)
    {
        _supports=supports;
        _query="";
        _filters.Clear();
        if (supports) _filters.Add("Compatible");
    }

    internal static bool MatchesSkillFilters(HashSet<string> filters, int level, SkillDefinition skill,
        bool known, bool compatible, bool equipped, int points, string tags)
    {
        bool available=filters.Contains("Available");
        if (available && (skill.UnlockLevel>level || !known || !compatible)) return false;
        if (filters.Count==(available ? 1 : 0)) return true;
        return filters.Any(filter=>filter switch {
            "Available"=>false, "Unspent Points"=>known && points>0,
            "Locked"=>!known, "Equipped"=>equipped, "Compatible"=>compatible,
            _=>tags.Split(", ").Contains(filter) });
    }

    private void OpenSkills()
    {
        ResetLibrary();
        _preview=SkillCatalog.All.Single(s=>s.Id==Account.Hero.Class.ManualSkill);
        _page=Service.Skills;
        _selected=-1;
        if (!_unsaved) _message="";
        Render();
    }

    private Loadout SkillGear => _mode?.Actor.Gear ?? Account.Pack;

    private void Library(Hero h,SkillSystem preview)
    {
        Button(370,105,145,"Skills",()=>{ ResetLibrary(); Render(); },selected:!_supports);
        Button(520,105,150,"Supports",()=>{ ResetLibrary(true); Render(); },selected:_supports);
        var search = new LineEdit { Position=new(370,155),Size=new(300,39),Text=_query,
            PlaceholderText="Search name, tag or resource",ClearButtonEnabled=true };
        _panel.AddChild(search);
        var filters = new MenuButton { ClipText=true, Position=new(370,201),Size=new(300,38) };
        Art.Dress(filters,false);
        _panel.AddChild(filters);
        string[] choices = _supports ?
            ["All Supports","Compatible","Available","Resource","Damage","Defense"] :
            ["All Skills","Available","Equipped","Unspent Points","Manual","Automatic","Damage","Defense","Summon","Healing"];
        var menu=filters.GetPopup();
        menu.HideOnCheckableItemSelection=false;
        foreach (var name in choices.Distinct()) menu.AddCheckItem(name);
        void SyncFilters()
        {
            for (int i=0;i<menu.ItemCount;i++)
                menu.SetItemChecked(i,i==0 ? _filters.Count==0 : _filters.Contains(menu.GetItemText(i)));
            string title=_filters.Count switch {
                0=>choices[0], 1=>_filters.First(), _=>$"{_filters.Count} categories" };
            filters.Text=title+"   ▾";
            if (_supports && _filters.Contains("Compatible") && _filters.Count>1)
                filters.TooltipText="Compatible supports matching any of "+string.Join(", ",_filters.Where(f=>f!="Compatible"));
            else if (!_supports && _filters.Contains("Available") && _filters.Count>1)
                filters.TooltipText="Available skills matching any of "+string.Join(", ",_filters.Where(f=>f!="Available"));
            else filters.TooltipText=_filters.Count==0 ? choices[0] : "Matches any of "+string.Join(", ",_filters);
        }
        SyncFilters();
        var scroll=new ScrollContainer { Position=new(370,249), Size=new(305,303),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        var rows=new VBoxContainer { CustomMinimumSize=new(280,0) };
        scroll.AddChild(rows);
        _panel.AddChild(scroll);
        void Row(string name,string tip,int glyph,bool selected,Action action,bool enabled=true)
        {
            var button=new ItemSlot { SkillTip=true, Text=name, TooltipText=tip, ClipText=true, Disabled=!enabled,
                CustomMinimumSize=new(277,44), Alignment=HorizontalAlignment.Left };
            Art.Dress(button,selected,Art.Icon(glyph));
            button.AddThemeFontSizeOverride("font_size",15);
            button.Pressed+=()=>{ Sound.Play(Cue.Click); Callable.From(action).CallDeferred(); };
            rows.AddChild(button);
        }
        bool Match(string text) => text.Contains(_query.Trim(),StringComparison.OrdinalIgnoreCase);
        bool Compatible(SkillDefinition skill)
        {
            var cost=preview.PaymentFor(skill);
            return (skill.RequiredStack==null || ChargeRule.For(h)?.Name==skill.RequiredStack) &&
                (cost.Amount==0 || preview.Pool(cost.Fuel)?.Maximum>=cost.Amount+cost.Reserve);
        }
        void RefreshRows()
        {
            foreach (Node row in rows.GetChildren()) { rows.RemoveChild(row); row.QueueFree(); }
            if (_supports)
            {
                var pick=_preview;
                var resources=new ResourcePlan(SkillGear);
                var linked=h.Attached(pick.Id);
                var host=SkillGear.Host(pick.Id);
                bool free=host!=null && SkillGear.UsedSockets(host)<Loadout.SkillCapacity(host);
                foreach (var rule in SupportRule.All.OrderByDescending(r=>linked.Contains(r.Id)).ThenBy(r=>r.Id.ToString()))
                {
                    bool known=h.Unlocked.Contains(pick.Id);
                    bool fits=rule.Fits(pick) && (ResourcePlan.Transfer(rule.Id) is not {} transfer || resources.CanConvert(pick) && preview.Pool(transfer.To)!=null);
                    bool selected=linked.Contains(rule.Id);
                    var conflict=linked.FirstOrDefault(s=>SupportRule.Conflicts(s,rule.Id));
                    fits &= conflict==Support.None;
                    string name=System.Text.RegularExpressions.Regex.Replace(rule.Id.ToString(),"([a-z])([A-Z])","$1 $2");
                    string tags=rule.Tags==0 ? "Paid skills" : rule.Tags.ToString();
                    if (ResourcePlan.Transfer(rule.Id) is {} conversion) tags+=$", {conversion.From} → {conversion.To}";
                    if (!Match($"{name} {rule.Id} {tags} {rule.Kind} {rule.Description}")) continue;
                    bool compatibleOnly=_filters.Contains("Compatible");
                    if (compatibleOnly && !selected && !fits) continue;
                    if (_filters.Count>(compatibleOnly ? 1 : 0) && !_filters.Any(filter=>filter switch {
                        "Available"=>selected || known && fits && free, "Locked"=>!known,
                        "Compatible"=>false,"Resource"=>rule.Id==Support.Efficiency || ResourcePlan.Transfer(rule.Id)!=null,
                        _=>tags.Split(", ").Contains(filter) })) continue;
                    string action=selected ? "Remove" : !known ? "Unlock skill first" : conflict!=Support.None ? $"Conflicts with {conflict}" : !fits ? "Incompatible" : host==null ? "Socket skill first" : !free ? "Item full" : "Attach";
                    Row(name+(selected ? "   ✓" : ""),$"{action}  •  {pick.Name}\n{rule.Description}\nRequires {tags} {rule.Kind}",
                        Art.SupportGlyph(rule),selected,()=>Change(selected ? h.Detach(pick.Id,rule.Id) : SkillGear.AttachSupport(pick.Id,rule.Id)),
                        selected || free && fits && h.CanSupport(pick.Id,rule.Id));
                }
            }
            else foreach (var skill in SkillCatalog.All.OrderByDescending(s=>h.Unlocked.Contains(s.Id)).ThenBy(s=>s.Name))
            {
                bool known=h.Unlocked.Contains(skill.Id);
                var payment=preview.PaymentFor(skill);
                string tags=$"{skill.Tags}, {skill.Effect.Kind}, {skill.Activation}, {skill.Fuel}, {payment.Fuel}, {skill.School}";
                if (skill.Tags.HasFlag(SkillTags.Damage)) tags+=", "+skill.Effect.Type;
                if (!Match($"{skill.Name} {tags} {skill.Description}")) continue;
                int points=h.Available(TalentGraph.SkillRoots[skill.Id]);
                if (!MatchesSkillFilters(_filters,h.Level,skill,known,Compatible(skill),
                    h.Skills.Contains(skill.Id),points,tags)) continue;
                string state=h.Skills.Contains(skill.Id) ? "   ✓" : known ? points>0 ? $"   • {points} pt" : "" : $"   Lv {Hero.UnlockAt(skill.Id)}";
                Row(skill.Name+state,$"{skill.Name}  •  {skill.Activation}  •  {payment.Summary(skill)}\n{skill.Description}\n{preview.Scaling(skill,compact:true)}",
                    Art.Glyph(skill.Id),skill==_preview,()=>{ _preview=skill; Render(); });
            }
            if (rows.GetChildCount()==0) rows.AddChild(new Label { Text="No matches",Modulate=new(Ui.Muted) });
        }
        menu.IndexPressed+=i=>
        {
            string name=menu.GetItemText((int)i);
            if (i==0) _filters.Clear();
            else if (!_filters.Add(name)) _filters.Remove(name);
            SyncFilters();
            scroll.ScrollVertical=0;
            RefreshRows();
        };
        search.TextChanged+=q=>{ _query=q; scroll.ScrollVertical=0; RefreshRows(); };
        RefreshRows();
    }

    private void Skills(Hero h)
    {
        Ui.Surface(_panel,26,95,308,535);
        Ui.Surface(_panel,355,95,332,535);
        Ui.Surface(_panel,708,95,538,535);
        Text(44,111,"Manual",20,Ui.Brass);
        var preview = _mode?.Skills ?? _haven!.Hud.Skills;
        Text(44,362,"Automatic",20,Ui.Jade);
        for (int i = 0; i < h.Skills.Length; i++)
        {
            int index = i;
            bool manual = i < h.Manual;
            string key = manual ? Binding($"skill_{i+1}") : $"A{i-h.Manual+1}";
            var def = SkillCatalog.All.FirstOrDefault(s => s.Id == h.Skills[index]);
            var slot=Button(44,153+(manual ? i*49 : 250+(i-h.Manual)*49),268,
                $"{key}     {def?.Name ?? "Empty"}{(def!=null && h.Attached(def.Id).Length>0 ? "  ◆" : "")}{(def != null && h.Favored == def.Id ? "   ★" : "")}",
                () => { _selected = index; _preview = def ?? _preview; Render(); },selected:i==_selected,
                glyph:def == null ? -1 : Art.Glyph(def.Id));
            if (def!=null)
            {
                slot.SkillTip=true;
                slot.TooltipText=def.Name+"\n"+preview.Scaling(def,compact:true);
                foreach (var support in SupportRule.All.Where(r=>h.Attached(def.Id).Contains(r.Id)))
                    slot.TooltipText+=$"\n{support.Id}   •   {support.Description}";
            }
        }
        string Details(SkillDefinition skill)
        {
            var instance = new SkillInstance(skill);
            if (h.Favored == skill.Id) instance.Modify(new(CooldownReduction:.1f));
            return preview.Describe(instance);
        }
        Library(h,preview);
        Button(374,565,294,"Clear Slot",()=>Change(SkillGear.BindSkill(_selected,null)),_selected >= 0 && h.Skills[_selected]!=null);
        var pick = _preview;
        bool known = h.Unlocked.Contains(pick.Id);
        bool fits = _selected >= 0 && (_selected < h.Manual) == (pick.Activation == Activation.Manual);
        _panel.AddChild(new TextureRect { Texture=Art.Icon(Art.Glyph(pick.Id)),Position=new(730,110),Size=new(27,27) });
        Text(766,113,$"{pick.Name}   •   {h.SkillProgress(pick.Id)}",16,Ui.Brass);
        Wrap(731,142,488,SkillSystem.CastSummary(pick),Ui.Paper,14);
        var plan = new ResourcePlan(SkillGear);
        var payment = plan.Resolve(pick);
        int max = h.Resource.Name==payment.Fuel ? h.Resource.Maximum(SkillGear.Bonuses()[GearStat.Mana]) :
            plan.Extras.Find(r=>r.Name==payment.Fuel)?.Capacity ?? 0;
        string stateText = !known ? "Locked" : pick.RequiredStack != null && pick.RequiredStack != ChargeRule.For(h)?.Name ? "Requires "+pick.RequiredStack : max==0 && payment.Amount>0 ? $"No {payment.Fuel} pool" :
            max<payment.Amount+payment.Reserve ? "Capacity too low" : "Available";
        Text(731,177,payment.Summary(pick),14);
        Text(731,201,$"{stateText}   •   {pick.Activation}   •   {pick.Tags}",13,Ui.Brass);
        Wrap(731,224,490,Details(pick),Ui.Jade,13);
        Text(731,275,"Mastery   •   "+string.Join(" / ",Branches(pick.Id)),14);
        Text(731,298,h.Favored==pick.Id ? "Favorite   •   −10% cooldown" : "No favorite bonus",14,Ui.Muted);
        var links=new ScrollContainer { Position=new(731,326), Size=new(496,104),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        var connections=new VBoxContainer { CustomMinimumSize=new(468,0) };
        links.AddChild(connections);
        _panel.AddChild(links);
        foreach (var link in Synergy.All.Concat(Synergy.Resonances(h.Class)).Append(Synergy.Signature(h.Class)).Where(s=>s.Skills.Contains(pick)))
        {
            var label=new Label { Text=link.Name+"   •   "+string.Join(" + ",link.Skills.Select(s=>s.Name))+
                (link.Rank>1 ? $" (rank {link.Rank})" : "")+(link.Support==null ? "" : " + Quick Hands ×2")+
                "\n"+link.Description, Modulate=new Color(Ui.Jade), AutowrapMode=TextServer.AutowrapMode.WordSmart };
            label.AddThemeFontSizeOverride("font_size",14);
            connections.AddChild(label);
        }
        var attached=h.Attached(pick.Id);
        Text(731,439,$"Supports   {attached.Length}   •   Base {pick.Effect.Type}   •   {pick.Cooldown:0.##}s   •   {pick.GemBonus(h.SkillLevel(pick.Id))}",14,Ui.Brass);
        if (_supports) Text(731,474,SkillGear.Host(pick.Id) is {} current
            ? $"{Loadout.SkillCapacity(current)-SkillGear.UsedSockets(current)} free sockets on item" : "Socket skill first",15,Ui.Brass);
        else Button(731,464,240,"Browse Supports",()=>{ ResetLibrary(true); Render(); });
        Button(980,464,247,"Skill Talents",()=>OpenTree(pick.Id),known);
        var hosts=SkillGear.Hosts.ToArray();
        var socket=new OptionButton { Position=new(731,516),Size=new(496,39),FitToLongestItem=false };
        socket.AddItem("Skill socket   ·   Automatic");
        foreach (var host in hosts)
        {
            int used=SkillGear.UsedSockets(host);
            socket.AddItem($"{host.Name}   ·   {used}/{Loadout.SkillCapacity(host)} sockets");
            if (SkillGear.Host(pick.Id)==host) socket.Selected=socket.ItemCount-1;
        }
        _panel.AddChild(socket);
        Button(731,565,252,!known ? $"Unlock at Lv {Hero.UnlockAt(pick.Id)}" : _selected < 0 ? "Choose a slot" :
            !fits ? "Incompatible slot" : "Socket & equip",()=>{
                if (!SkillGear.BindSkill(_selected,pick.Id,socket.Selected>0 ? hosts[socket.Selected-1] : null))
                { _message="No free skill socket on that gear."; Render(); return; }
                Change(true);
            },known && fits);
        Button(994,565,233,"Toggle Favorite",()=>Change(h.Favor(_selected)),_selected>=0 && h.Skills[_selected]==pick.Id);
        Button(44,565,268,"Restore Class Starters",()=>
        {
            h.EquipClassPair();
            SkillGear.SocketDefaults();
            ResetLibrary();
            _preview=SkillCatalog.All.Single(s=>s.Id==h.Class.ManualSkill);
            Change(true);
        }).TooltipText = "Reset the first manual and automatic slots. Other learned skills stay unlocked.";
        Text(42,640,"Choose a bar slot, skill and equipped item. Skills and supports share the item’s sockets.",15);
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

    private void Confirm(string title,string details,Action action,Action? cancel=null)
    {
        Clear(framed:false);
        _back = cancel ?? Render;
        Ui.Surface(_panel,310,86,660,549);
        Text(351,126,title,24,Ui.Brass);
        var scroll=new ScrollContainer { Position=new(351,182), Size=new(566,348),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(new Label { Text=details, AutowrapMode=TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize=new(540,0) });
        _panel.AddChild(scroll);
        Button(351,550,264,"Cancel",_back);
        Button(636,550,284,"Confirm",action,selected:true);
    }

    private void BulkAction(Loadout pack)
    {
        var action = _page switch
        {
            Service.Merchant => Loadout.Batch.Sell,
            Service.Forge => Loadout.Batch.Recycle,
            _ => throw new InvalidOperationException("Unknown item service")
        };
        var stash = Account.Stash;
        var yields = new Dictionary<int,int>();
        var quote = pack.Bulk(action,stash,preview:true,yields:yields);
        string breakdown = string.Join("\n", yields.Select(x => $"+{x.Value} {Ui.CurrencyNames[x.Key]}"));
        string label = action+" All";
        string reward = action==Loadout.Batch.Sell ? $"{quote.Reward} gold" :
            $"{quote.Reward} iron" + (yields.Count > 1 ? $" + {yields.Values.Sum()-quote.Reward} materials" : "");
        string quantity = quote.Count==1 ? "1 item" : $"{quote.Count} items";
        string summary = $"{quantity}    /    {reward}";
        void Apply()
        {
            var result = pack.Bulk(action,stash);
            Change(result.Count>0, $"{quantity}    •    Received {reward}");
        }
        var bulk=Button(32,385,564,label+"    ·    "+summary,()=>
        {
            if (action!=Loadout.Batch.Sell) Apply();
            else Confirm($"{action} {quantity}?",
                $"You will receive {reward}.\n\nAll eligible items in your pack will be permanently removed,\nincluding rare and upgraded gear. Equipped, starter, locked and\nfavorite items stay with you.",Apply);
        },quote.Count>0);
        if (yields.Count>0) bulk.TooltipText=breakdown;
        if (quote.Count>0) Ui.Primary(bulk);
        Ui.Rule(_panel,32,433,564);
        if (_page==Service.Forge && pack.At(_selected) is {} gear)
            Ui.Caption(_panel,32,440,564,$"{gear.Base.Describe(Account.Hero.Resource)}    ·    {gear.Rolls.Count} affixes    ·    {gear.Sockets}/{Smithing.Limit(gear.Definition)} sockets",15,Ui.Jade);
        else Text(32,440,"Bulk actions leave equipped gear in place.",15,Ui.Muted);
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
            int x=286+i%2*356,y=146+i/2*54;
            if (options.Length>8)
            {
                var menu=new OptionButton { Position=new(x,y), Size=new(344,42),FitToLongestItem=false,ClipText=true };
                Art.Dress(menu);
                foreach (var option in options)
                {
                    string caption=option?.ToString() ?? "";
                    if (label=="Base" && caption!="") caption=ItemCatalog.Items.Single(d=>d.Id==caption).Name;
                    menu.AddItem(label+"   /   "+(caption=="" ? "Any" : caption));
                }
                menu.Selected=Array.IndexOf(options,value);
                menu.ItemSelected+=index=>Callable.From(()=>Edit(()=>apply(options[(int)index]))).CallDeferred();
                _panel.AddChild(menu);
                return;
            }
            Button(x,y,344,label+"   /   "+(shown=="" ? "Any" : shown),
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
        Field(5,"Affix",f.Affix,ItemCatalog.Affixes.Select(a=>(GearStat?)a.Stat).Distinct().Prepend(null).ToArray(),v=>f.Affix=v);
        Field(6,"Tier or better",f.Tier,new[]{4,3,2,1},v=>f.Tier=v);
        Field(7,"Open socket",f.Socket,new[]{false,true},v=>f.Socket=v);
        Button(286,376,344,f.Highlight ? "Highlight matches" : "Hide other drops",()=>Edit(()=>f.Highlight=!f.Highlight));
        Button(642,376,344,f.Notify ? "Sound on matches" : "Silent",()=>Edit(()=>f.Notify=!f.Notify));
        Button(286,435,700,f.Recycle ? "Auto-recycle ON   /   Disable" : "Auto-recycle OFF   /   Enable",
            ()=>Edit(()=>f.Recycle=!f.Recycle));
        Text(286,506,"All rules must match. Hold Alt to reveal hidden drops.\nTier 4 accepts items without affixes unless an affix is selected.\nAuto-recycling applies only to fresh, ordinary low-tier drops at the forge.",16,Ui.Muted);
        Ui.Window(_panel);
    }

    private string _forgeSearch="";
    private int _forgeScroll;
    private static int ForgeTab(Method action) => Smithing.Orb(action)!=null ? 0 :
        action is Method.Drill or Method.Inlay or Method.Extract or Method.Bind or Method.Reverse or Method.Recut ? 2 : 1;

    private void SelectCraft(PatternRecipe recipe,bool reset=false)
    {
        _recipe=Array.IndexOf(Smithing.Recipes,recipe);
        _choice=_target=0;
        if (reset) { _forgeSearch=""; _forgeScroll=0; }
        Render();
    }

    private void Bench(Loadout pack,PatternRecipe current)
    {
        int active=ForgeTab(current.Action);
        string[] tabs=["Currency","Workbench","Sockets & Runes"];
        for (int i=0;i<tabs.Length;i++)
        {
            int tab=i;
            Button(660+i*196,89,188,tabs[i],()=>SelectCraft(Smithing.Recipes
                .Where(r=>ForgeTab(r.Action)==tab).OrderBy(r=>r.Level).First(),true),selected:i==active);
        }
        var search=new LineEdit { Position=new(660,139),Size=new(580,36),Text=_forgeSearch,
            PlaceholderText="Search crafts or materials",ClearButtonEnabled=true };
        _panel.AddChild(search);
        var scroll=new ScrollContainer { Position=new(660,183),Size=new(580,164),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        _panel.AddChild(scroll);
        var list=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        scroll.AddChild(list);
        var rows=new List<(Control Row,string Terms)>();
        foreach (var recipe in Smithing.Recipes.Where(r=>ForgeTab(r.Action)==active).OrderBy(r=>r.Level))
        {
            var orb=Smithing.Orb(recipe.Action);
            bool locked=pack.Level<recipe.Level, selected=current==recipe;
            var row=Button(0,0,554,"",()=>SelectCraft(recipe),selected:selected);
            row.CustomMinimumSize=new(0,38);
            row.Reparent(list,false);
            string price=orb==null ? recipe.Cost : $"{orb.Name}   ×{pack.OrbCount(orb)}";
            Ui.Caption(row,10,8,52,$"Lv {recipe.Level}",14,locked ? "ffaf95" : Ui.Muted);
            if (orb!=null) row.AddChild(new TextureRect { Texture=Ui.CurrencyIcon(orb.Tier+2),
                Position=new(60,7),MouseFilter=Control.MouseFilterEnum.Ignore });
            Ui.Caption(row,orb==null ? 64 : 91,7,orb==null ? 292 : 265,recipe.Name,15,selected ? Ui.Brass : locked ? Ui.Muted : Ui.Paper);
            Ui.Caption(row,357,8,194,price,14,orb!=null && pack.OrbCount(orb)==0 ? Ui.Muted : Ui.Jade,HorizontalAlignment.Right);
            row.TooltipText=$"{recipe.Name}   ·   {recipe.Cost}";
            if (orb!=null) row.EnableOrb(_panel,pack,orb.Tier+2,OrbApplied);
            rows.Add((row,recipe.Name+" "+recipe.Cost));
        }
        var empty=Ui.Caption(list,0,0,550,"No matching crafts in this tab.",15);
        void Filter(string query)
        {
            foreach (var (row,terms) in rows) row.Visible=terms.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase);
            empty.Visible=rows.All(e=>!e.Row.Visible);
        }
        Filter(_forgeSearch);
        search.TextChanged+=query=>{ _forgeSearch=query; Filter(query); scroll.ScrollVertical=0; };
        scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical,_forgeScroll);
        scroll.GetVScrollBar().ValueChanged+=value=>_forgeScroll=(int)value;
        Ui.Rule(_panel,660,355,580);
        if (Smithing.Orb(current.Action) is {} currency)
        {
            Ui.Caption(_panel,660,366,308,$"1 {currency.Name}    ·    {pack.OrbCount(currency)} available",16,Ui.Brass);
            var mint=Button(974,360,266,$"Make 1   ·   {currency.Price}",()=>{
                if (!pack.Mint(currency)) return;
                _message=currency.Name+" added to Stash";
                Save();
                Render();
            },pack.CanMint(currency));
            mint.Size=new(266,36);
            mint.TooltipText=$"Spend {currency.Price} from pack, then stash. Store one {currency.Name} in the stash.";
        }
    }

    private int _recipe=Array.FindIndex(Smithing.Recipes,r=>r.Action==Method.Roll), _target, _choice;
    private void Forge(Loadout pack,Item? item)
    {
        int index=_selected;
        var r=Smithing.Recipes[_recipe];
        Bench(pack,r);
        if (item is { Rolls.Count:>0 }) _target%=item.Rolls.Count;
        if (Smithing.Orb(r.Action)==null) Text(660,366,$"{r.Cost}{pack.Reagent(item,r.Action,_target)}",15,Ui.Jade);

        if (r.Action==Method.Create)
        {
            Ui.Caption(_panel,660,446,580,"Uncommon equipment",20,Ui.Paper,HorizontalAlignment.Center);
            Ui.Caption(_panel,660,484,580,"Random base and affix at your level. Requires one free slot.",15,Ui.Muted,HorizontalAlignment.Center);
        }
        else if (item==null)
        {
            Ui.Caption(_panel,660,446,580,"Select an item from your pack",20,Ui.Paper,HorizontalAlignment.Center);
            Ui.Caption(_panel,660,484,580,"Unequip worn gear before crafting.",15,Ui.Muted,HorizontalAlignment.Center);
        }
        if (item!=null && r.Action!=Method.Create)
        {
            Button(660,400,580,item.Name+"    ·    "+item.Quality,()=>{},item:item);
            if (item.Rolls.Count>0 && r.Action is Method.Roll or Method.Preserve or Method.Raise or Method.Polish or Method.Study or Method.Ward or Method.Infuse)
            {
                var roll=item.Rolls[_target];
                Button(660,452,580,$"Target   T{roll.Tier} {roll.Definition.Name}   {roll.Value} [{roll.Minimum}–{roll.Maximum}]",
                    ()=>{ _target++; Render(); });
            }
            else
            {
                string summary=r.Action switch
                {
                    Method.Inlay or Method.Extract or Method.Recut or Method.Reverse or Method.Bind =>
                        $"SOCKETS    {item.Runes.Length} / {item.Sockets}     {string.Join(" → ",item.Runes.Select(Smithing.RuneName))}",
                    Method.Cleanse or Method.Enchant => "ENCHANTMENT    "+(item.Enchant?.ToString() ?? "None"),
                    _ => $"EXPLICIT    {item.Rolls.Count} / {ItemCatalog.Qualities[(int)item.Quality].Count}     ·     Implicit stays unchanged"
                };
                Ui.Caption(_panel,660,462,580,summary,14);
            }
            string[] choices=r.Action switch
            {
                Method.Bind=>Smithing.Words.Select(w=>w.Name+"   /   "+w.Recipe).ToArray(),
                Method.Inlay or Method.Recut=>Smithing.Runes.Select(b=>Smithing.RuneName(b.Stat)+"   "+b.Describe(Account.Hero.Resource)).ToArray(),
                Method.Add=>["Prefix","Suffix"],
                _=>[]
            };
            if (choices.Length>3)
            {
                var picker=new OptionButton { Position=new(660,504), Size=new(580,41), FitToLongestItem=false, ClipText=true };
                Art.Dress(picker);
                foreach (var label in choices) picker.AddItem(label);
                picker.Selected=_choice;
                picker.ItemSelected+=i=>{ _choice=(int)i; Callable.From(Render).CallDeferred(); };
                _panel.AddChild(picker);
            }
            else if (choices.Length>0) Button(660,504,580,"Choose   /   "+choices[_choice],()=>{ _choice=(_choice+1)%choices.Length; Render(); });
        }
        int target=_target, choice=_choice;
        var issue=pack.CraftIssue(index,item,r,target,choice);
        string risk=r.Action switch {
            Method.Raise=>$"{Smithing.RaiseChance}% tier upgrade. Both outcomes reroll the value.",
            Method.Polish=>"Keep the higher of two new rolls. The old value can be lost.",
            Method.Remove=>"Any explicit affix can be lost, including the strongest.",
            Method.Study or Method.Ward or Method.Infuse=>"Random compatible affix and value. Hover Craft for odds.",
            Method.Enchant=>"Random enchantment. The current enchantment is excluded.",
            Method.Roll=>"The new value can be lower, equal or higher.",
            _=>""
        };
        if (item!=null && r.Action!=Method.Create && risk!="")
            Ui.Caption(_panel,660,513,580,risk,15,Ui.Brass);
        if (item!=null || r.Action==Method.Create || pack.Level<r.Level)
            Text(660,558,issue ?? "Ready to craft",15,issue==null ? Ui.Jade : "ffaf95");
        string Preview()
        {
            var details=r.Action==Method.Create ? "One random Uncommon item" : item!.Name;
            string Target() => item!.Rolls[target].Definition.Name;
            string ImprintPreview()
            {
                var pool=Smithing.ImprintPool(item!,r.Action,target);
                int total=pool.Sum(a=>a.Weight);
                int tier=item!.Rolls[target].Tier;
                var lines=pool.Select(a=>{
                    var (min,max)=Smithing.Range(a,tier);
                    return $"{100.0*a.Weight/total:0.#}%   {a.Name}    [{min}–{max}]";
                });
                return $"Replace {Target()} with a random T{tier} affix.\n"+string.Join("\n",lines);
            }
            string TierPreview()
            {
                var roll=item!.Rolls[target];
                var (min,max)=Smithing.Range(roll.Definition,roll.Tier-1);
                return $"{Target()}   •   T{roll.Tier}   {roll.Value}\n"+
                    $"{Smithing.RaiseChance}%   T{roll.Tier-1}   [{min}–{max}]\n"+
                    $"{100-Smithing.RaiseChance}%   T{roll.Tier}   [{roll.Minimum}–{roll.Maximum}]\n"+
                    "Both outcomes spend the full cost and replace the current value.";
            }
            string effect=r.Action switch
            {
                Method.Replace => "Randomly replace all explicit modifiers. The implicit stays unchanged.",
                Method.Add => $"Roll one random {(AffixKind)(choice+1)}.",
                Method.Roll => $"Reroll {Target()} in [{item!.Rolls[target].Minimum}–{item.Rolls[target].Maximum}].",
                Method.Raise => TierPreview(),
                Method.Reforge => "Lose every explicit roll. Generate the same number of new affixes.",
                Method.Preserve => $"Keep {Target()}. Replace the other affixes randomly.",
                Method.Remove => $"Remove one random affix. Each has a 1 in {item!.Rolls.Count} chance.\n"+string.Join("\n",item.Rolls.Select(x=>x.Definition.Name)),
                Method.Drill => $"Socket count   {item!.Sockets} → {item.Sockets+1}   /   {Smithing.Limit(item.Definition)}",
                Method.Polish => $"{Target()}   [{item!.Rolls[target].Minimum}–{item.Rolls[target].Maximum}]\n{risk}",
                Method.Study or Method.Ward or Method.Infuse =>
                    ImprintPreview(),
                Method.Bind => $"Fill both sockets   •   {Smithing.Words[choice].Recipe}",
                Method.Recut => $"Destroy the last rune and add {Smithing.RuneName(Smithing.Runes[choice].Stat)}.",
                Method.Reverse => "Reverse all runes. The first two determine the runeword.",
                Method.Inlay => $"Add rune   {Smithing.Runes[choice].Describe(Account.Hero.Resource)}",
                Method.Extract => $"Destroy rune   {item!.Runes[^1]}",
                Method.Enchant => "Roll one with equal odds:\n"+string.Join("\n",Smithing.Enchants.Where(e=>e.Stat!=item!.Enchant).Select(e=>e.Describe(Account.Hero.Resource))),
                Method.Cleanse => $"Remove {item!.Enchant}",
                _ => "The base and affix are random."
            };
            if (r.Action is Method.Bind or Method.Recut or Method.Reverse or Method.Inlay or Method.Extract &&
                Smithing.Prepare(item!,r.Action,target,choice,null,out var preview)==null)
            {
                var word=preview.Restore(new()).Word;
                effect+=$"\nRuneword   {item!.Word?.Name ?? "none"} → {word?.Name ?? "none"} {word?.Effect.Describe(Account.Hero.Resource)}";
            }
            return $"{details}\n{pack.ForgePayment(item,r,target)}\n{effect}";
        }
        var craft=Button(660,588,580,"Craft   ·   "+r.Name,()=>
        {
            if (!pack.Craft(index,item,r,target,choice)) { Change(false); return; }
            var crafted=pack.At(index);
            _message=r.Action switch {
                Method.Roll or Method.Polish or Method.Raise or Method.Study or Method.Ward or Method.Infuse =>
                    $"T{item!.Rolls[target].Tier} {item.Rolls[target].Definition.Name} {item.Rolls[target].Value} → "+
                    $"T{crafted!.Rolls[target].Tier} {crafted.Rolls[target].Definition.Name} {crafted.Rolls[target].Value}",
                Method.Enchant=>"Enchanted   •   "+crafted!.Enchant,
                Method.Remove=>"Removed   •   "+item!.Rolls.Except(crafted!.Rolls).Single().Definition.Name,
                Method.Add=>"Rolled   •   "+crafted!.Rolls[^1].Definition.Name+" "+crafted.Rolls[^1].Value,
                _=>"Crafted   •   "+r.Name
            };
            Save();
            Render();
        },issue==null);
        if (issue==null) { Ui.Primary(craft); craft.TooltipText=Preview(); }
    }

    private void Items(Loadout pack)
    {
        if (_page==Service.Stash)
        {
            void Tab(bool currency)
            {
                _currencyTab=currency;
                _selected=-1;
                _message="";
                Render();
            }
            Button(1000,20,110,"Items",()=>Tab(false),selected:!_currencyTab);
            Button(1118,20,122,"Currency",()=>Tab(true),selected:_currencyTab);
        }
        _vaultCells.Clear();
        Grid(pack,false,32,0);
        if (_page==Service.Stash && _currencyTab) { CurrencyTab(); return; }
        if (_page == Service.Stash)
        {
            var available = Account.DepositAll(_stashPage, preview:true);
            var deposit = Button(32,385,564,"Deposit All",()=>{
                var moved = Account.DepositAll(_stashPage);
                Change(moved != default, $"Deposited {moved.Items} items and {moved.Stacks} currency stacks");
            },available != default);
            deposit.TooltipText = $"Store {available.Items} items and {available.Stacks} currency stacks. Equipped and secure gear stays with you.";
            if (available != default) Ui.Primary(deposit);
            Ui.Rule(_panel,32,433,564);
            Text(32,440,"Includes equipment, currency and crafting materials.",15,Ui.Muted);
        }
        else BulkAction(pack);
        Button(32,337,178,"Sort Pack",()=>{ pack.Sort(); Change(true); });
        if (_page == Service.Merchant && Account.Overflow.Count > 0)
        {
            bool space = pack.Free >= 0;
            Button(220,337,183,$"Claim One ({Account.Overflow.Count})",()=>Change(Account.Claim()),space)
                .TooltipText = space ? $"Collect {Account.Overflow[0].Definition.Name}" : "Free an inventory slot first.";
            Button(413,337,183,"Claim All",()=>{
                int claimed=0;
                while (Account.Claim()) claimed++;
                Change(claimed>0,$"Claimed {claimed}   ·   {Account.Overflow.Count} pending");
            },space).TooltipText="Collect guardian rewards and overflow items until your inventory is full.";
        }
        if (_page == Service.Stash)
        {
            VaultControls();
            Grid(Account.Stash,true,660,_stashPage);
            HighlightVault();
            int available = Account.Stash.Bulk(Loadout.Batch.Stash,pack,preview:true).Count;
            Button(947,342,277,$"Withdraw All   ·   {available}",() =>
            {
                int moved = Account.Stash.Bulk(Loadout.Batch.Stash,pack).Count;
                Change(moved>0,moved==1 ? "Withdrew 1 item" : $"Withdrew {moved} items");
            },available>0);
            Button(660,342,277,$"Highlight ≥ {_minimum}",()=>{
                _minimum = (Quality)(((int)_minimum+1)%ItemCatalog.Qualities.Count);
                Render();
            });
            Text(32,488,"Double-click for auto-routing. Drag for exact placement.",15,Ui.Muted);
            Ui.Rule(_panel,660,404,564);
            Button(660,422,564,"Loot Filters   /   "+Account.Hero.Filter.Name,Filters);
            return;
        }
        var chosen = pack.At(_selected);
        if (_page == Service.Merchant)
        {
            Text(32,465,$"Available gold   {pack.ShoppingGold:N0}   ·   Inventory first, then stash.",15,Ui.Muted);
            if (_buyback.TryPeek(out var last))
            {
                // The first click restores one item. Ignore the second click if it lands on the next sale.
                void Undo() => Change(pack.BuyBack(_buyback),"Bought back "+last.Name);
                Button(660,601,580,$"Buy back   /   {last.Name}   •   {Commerce.Offer(last)} gold",
                    Undo,pack.Free>=0 && pack.ShoppingGold>=Commerce.Offer(last),item:last).QuickAction = () => { };
            }
            void Switch(bool sell) { _selling = sell; _selected = -1; Render(); }
            Button(660,96,144,"Buy",()=>Switch(false),selected:!_selling);
            Button(814,96,144,"Sell",()=>Switch(true),selected:_selling);
            if (!_selling)
            {
                int row = 0;
                Button(968,96,272,$"Refresh   •   {Commerce.RefreshPrice} gold",()=>{
                    _stock=null;
                    Change(pack.RefreshVendor(),"Merchant stock refreshed");
                },pack.ShoppingGold>=Commerce.RefreshPrice);
                foreach (var id in pack.Vendor)
                {
                    var def = ItemCatalog.Items.Single(d=>d.Id==id);
                    var stock = ItemGenerator.Fixed(def);
                    int price = Commerce.Price(def);
                    void Purchase() => Change(pack.Buy(id),"Purchased");
                    bool available = pack.ShoppingGold >= price && pack.Free >= 0 && pack.Level >= def.RequiredLevel;
                    int y=157+row++*56;
                    var entry=Button(660,y,580,"",()=>{ _stock=id; Render(); },available,item:stock,selected:_stock==id);
                    entry.Size=new(580,49);
                    entry.IconAlignment=HorizontalAlignment.Left;
                    entry.AddThemeStyleboxOverride("normal",Art.Frame(_stock==id ? "393024" : "161f2c",_stock==id ? Ui.Brass : "303c4a"));
                    Ui.Caption(entry,45,12,290,def.Name,17,available ? Ui.Paper : Ui.Muted);
                    Ui.Caption(entry,340,14,120,def.Category.ToString(),14,Ui.Muted);
                    Ui.Caption(entry,462,12,100,$"{price} gold",16,available ? Ui.Brass : Ui.Muted,HorizontalAlignment.Right);
                    entry.QuickAction = Purchase;
                    if (_stock==id)
                        Ui.Primary(Button(660,516,580,$"Purchase {def.Name}    ·    {price} gold",Purchase,available));
                }
                if (_stock==null) Text(660,524,pack.Free < 0 ? "Pack full" : "Hover for details. Double-click to buy.",17,Ui.Muted);
            }
            else if (chosen is { Starter:false })
            {
                Button(660,164,580,chosen.Name,()=>{},item:chosen);
                Wrap(665,228,563,$"{chosen.Quality} {chosen.Kind}   ·   Level {chosen.Level}   ·   {chosen.Definition.Category}\n\n{chosen.Definition.Description}\n{chosen.Definition.DescribeStats(Account.Hero.Resource, chosen.Base)}",Ui.Paper,17);
                if (chosen.Locked || chosen.Favorite) Text(660,467,"Unlock or clear favorite before selling.",15,"ffaf95");
                string sale = $"Sell {chosen.Name} for {Commerce.Offer(chosen)} gold";
                Button(660,516,580,sale,()=>SellOne(pack,_selected,chosen),!chosen.Locked && !chosen.Favorite);
            }
            else Ui.Caption(_panel,660,299,580,"Select gear from your pack to see its sale price.",18,Ui.Muted,HorizontalAlignment.Center);
            return;
        }
        Text(32,465,"Double-click to recycle immediately. Lock gear to protect it.",15,Ui.Muted);
        var recipe = Commerce.Temper;
        Forge(pack,chosen);
        Ui.Rule(_panel,32,526,564);
        Ui.Caption(_panel,32,538,564,"CRAFTING ORBS    ·    Pack + stash",14,Ui.Brass);
        for (int i=0;i<Smithing.Orbs.Length;i++)
        {
            var orb=Smithing.Orbs[i];
            var recipeRow=Smithing.Recipes.Single(r=>r.Action==orb.Action);
            var slot=Button(32+i*114,572,108,"",()=>SelectCraft(recipeRow,true));
            slot.Size=new(108,66);
            Ui.StackSlot(slot,orb.Tier+2,(int)pack.OrbCount(orb));
            Ui.Caption(slot,0,26,108,orb.Name.Replace(" Orb",""),13,Ui.Paper,HorizontalAlignment.Center);
            slot.EnableOrb(_panel,pack,orb.Tier+2,OrbApplied);
        }
        Ui.Caption(_panel,32,650,564,"Right-click an orb, then left-click gear to roll immediately.",15);
        Ui.Caption(_panel,32,675,564,"Right-click or Esc cancels. Alteration rerolls all explicit modifiers.",14,Ui.Muted);
        Ui.Rule(_panel,660,640,580);
        if (chosen is not { Starter: false })
        {
            Ui.Caption(_panel,660,660,580,"Select pack gear to temper or salvage.    ·    Pack first, then Stash",15);
            return;
        }

        string preview = chosen.Upgrade >= recipe.Limit ? "Maximum rank" :
            $"{chosen.Base.Describe(Account.Hero.Resource)}   →   {(chosen.Base with { Value = chosen.Base.Value + recipe.Increase }).Describe(Account.Hero.Resource)}";

        Button(660,651,286,$"Temper   ·   Rank {chosen.Upgrade}/{recipe.Limit}",()=>Change(pack.UpgradeItem(_selected,chosen)),
            !chosen.Locked && chosen.Upgrade < recipe.Limit && pack.Funded(chosen)).TooltipText=preview+$"\n{recipe.Gold} gold   {recipe.Iron} iron{pack.Reagent(chosen)}";
        string salvage = "Salvage    /    "+Loadout.SalvageSummary(chosen);
        Button(954,651,286,pack.FitsSalvage(chosen) ? "Salvage Selected" : "Free space for salvage",()=>Change(pack.Salvage(_selected,chosen),"Salvaged"),!chosen.Locked && !chosen.Favorite && pack.FitsSalvage(chosen)).TooltipText=salvage;
    }

    private void OrbApplied(string message)
    {
        _message=Save() ? message : "Save failed. Retry in Haven.";
        Render();
    }

    private void Grid(Loadout bag, bool stash, int x, int page)
    {
        var selected=_fromStash==stash ? bag.At(_selected) : null;
        const string hint="Hover to inspect gear and compare equipped items.";
        var caption=Ui.Inspection(_panel,x,stash ? 241 : 298,564,selected,hint);
        int count=stash ? 20 : bag.Capacity;
        for (int i = 0; i < count; i++)
        {
            int index = i + page * 20;
            if (index >= bag.Capacity) break;
            var item = bag.At(index);
            int stack=bag.StackAt(index);
            if (stack>=0)
            {
                var coin=Button(x+i%Ui.PackColumns*Ui.PackPitch,126+i/Ui.PackColumns*Ui.PackPitch,Ui.PackSize,"",()=>{
                    if (_page==Service.Forge && Smithing.Orbs.FirstOrDefault(o=>o.Tier+2==stack) is {} orb)
                        SelectCraft(Smithing.Recipes.Single(r=>r.Action==orb.Action),true);
                    if (_page!=Service.Stash) return;
                    _selected=-1;
                    _currencyTab=true;
                    _currencySlot=stack;
                    _message="";
                    Render();
                });
                coin.Size=new(Ui.PackSize,Ui.PackSize);
                Ui.StackSlot(coin,stack,bag.Currency(stack),_page==Service.Stash && _currencyTab && _currencySlot==stack);
                coin.EnableOrb(_panel,Account.Pack,stack,OrbApplied);
                coin.EnableDrag(bag,()=>Callable.From(()=>Change(true)).CallDeferred(),index);
                if (_page==Service.Stash) coin.QuickAction=()=>Change(Account.MoveCurrency(stack,bag.Currency(stack),true),"Stack deposited");
                continue;
            }
            var cell = Button(x+i%Ui.PackColumns*Ui.PackPitch,126+i/Ui.PackColumns*Ui.PackPitch,Ui.PackSize, "", () =>
            {
                if (_page==Service.Stash && _currencyTab) return;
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
            cell.Size=new(Ui.PackSize,Ui.PackSize);
            Ui.PackSlot(cell,_fromStash==stash && _selected==index);
            Ui.Track(cell,caption,selected,hint);
            cell.EnableDrag(bag,()=>Callable.From(()=>Change(true)).CallDeferred(),index);
            if (item is { Starter:false } && !(_page==Service.Stash && _currencyTab))
                cell.QuickAction = () =>
                {
                    if (bag.At(index)!=item || _selected!=index || _fromStash!=stash) return;
                    if (_page==Service.Stash)
                    {
                        var destination = stash ? Account.Pack : Account.Stash;
                        Change(bag.Transfer(index,destination,stash ? destination.Free : Account.Destination(item,_stashPage)),stash ? "Withdrawn" : "Stashed");
                    }
                    else if (_page==Service.Merchant) SellOne(bag,index,item);
                    else if (_page==Service.Forge && !item.Locked && !item.Favorite)
                        Change(bag.Salvage(index,item),"Salvaged");
                };
            if (_page==Service.Stash && item!=null) _vaultCells.Add((cell,item));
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
        Button(678, 298, 300, "+5 shared points", () => { h.PassivePoints += 5; Change(true); });
        Button(42, 355, 300, "Unlock Skills", () => { h.Unlocked.UnionWith(SkillCatalog.All.Select(s => s.Id)); Change(true); });
        Button(360, 355, 300, "+500 gold and 50 iron", () => { Account.Pack.Collect(500,50); Change(true); });
        Button(678, 355, 300, "Generate Equipment", () => Change(Account.Pack.Add(_generator.Generate(h.Level)!)));
        Button(42, 413, 300, "Save", () => { _message = Save() ? "Saved" : _message; Render(); });
        Button(42,470,300,"Unlock Both Path Tiers",() => { while(h.Level < h.Class.SecondaryLevel) Account.Grant(Hero.Rules.Required(h.Level)-h.Experience); Change(true); });
        Button(360,470,300,"+3 path points",() => { h.ExtraPoints += 3; Change(true); },h.ExtraPoints <= 9997);
        Button(678,470,300,"Reset Paths",() => { ResetPaths(h); });
        Button(42,527,300,"Development Roster",() => { if (Save()) { LeaveHub(); Roster(); } });
        Button(360,527,300,"+3 mastery per skill",()=> {
            foreach (var s in SkillCatalog.All) h.ExtraMastery[s.Id] = Math.Min(10000,h.ExtraMastery.GetValueOrDefault(s.Id)+3);
            Change(true);
        });
        Button(678,527,300,"Inspect Talents",()=>OpenTree(h.Class.Id,true));
        Text(42,590,$"{h.Class.Name}    {h.Resource.Name}    {h.Resource.Sources}    •    {h.Path?.Effect}\n{string.Join("    ",h.Bonuses())}",14);
        Button(360, 413, 300, "Reload", Load, !_unsaved);
    }
}
