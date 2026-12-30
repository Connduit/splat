using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class GameShell
{
    private void Archive()=>Journal(0);
    private void Journal(int page)
    {
        Clear();
        _back=Resume;
        var history=Account.History;
        Text(53,38,"The Haven Archive",27,Ui.Brass);
        Button(1025,34,192,"Esc   Return",Resume);
        Button(54,108,275,"Collections",EquipmentCatalog);
        Button(345,108,275,"Achievements",Archive,selected:page==0);
        Button(636,108,275,"Character Records",()=>Journal(1),selected:page==1);
        Button(927,108,275,"Profile Records",()=>Journal(2),selected:page==2);
        if (page==0)
        {
            Text(55,188,$"{Feat.All.Count(f=>history.Titles.Contains(f.Id))} / {Feat.All.Length} titles earned    ·    Shared by all characters",18,Ui.Jade);
            int i=0;
            foreach (var f in Feat.All)
            {
                bool earned=history.Titles.Contains(f.Id);
                int x=54+i%2*582, y=241+i++/2*84;
                Ui.Surface(_panel,x,y,566,76,earned ? Ui.Brass : Ui.Edge);
                Text(x+17,y+9,(earned ? "◆   " : "◇   ")+f.Title,18,earned ? Ui.Brass : Ui.Paper);
                Ui.Caption(_panel,x+283,y+11,260,f.Group,14,Ui.Muted,HorizontalAlignment.Right);
                Ui.Caption(_panel,x+17,y+41,537,f.Goal,14,Ui.Muted);
            }
            return;
        }
        var ledger=page==1 ? Account.Hero.Records : Account.Totals();
        Text(55,188,$"{(page==1 ? Account.Hero.Name : "All characters, including retired heroes")}    /    {TimeSpan.FromSeconds(ledger.Seconds):d\\d\\ hh\\h\\ mm\\m} active",18,Ui.Jade);
        void Group(int x,string title,params string[] keys)
        {
            Ui.Surface(_panel,x,241,365,395);
            Text(x+22,268,title,20,Ui.Brass);
            int row=0;
            foreach (string key in keys)
            {
                int y=329+row++*44;
                Text(x+22,y,key,16);
                string amount=ledger.Read(key).ToString("N0")+(key=="Best duration" ? " s" : "");
                Ui.Caption(_panel,x+167,y,175,amount,16,Ui.Jade,HorizontalAlignment.Right);
            }
        }
        Group(54,"Combat","Kills","Elites","Bosses","Damage","Taken","Absorbed","Healing");
        Group(445,"Expeditions","Completions","Extractions","Deaths","Abandoned","Best tier","Best depth");
        Group(836,"Spoils & workshop","Items","Gold","Iron","Crafts","Salvaged");
        Text(55,647,$"Most kills   {ledger.Read("Best kills")}      /      Highest hit   {ledger.Read("Best hit")}      /      Longest run   {ledger.Read("Best duration")} s      ·      Records since v0.8.2",16,Ui.Muted);
    }

    private IEnumerable<Entry> LibraryEntries(HashSet<string> known)
    {
        var history=Account.History;
        known.UnionWith(history.Library);
        foreach (var d in ItemCatalog.Items.Where(d=>Appearance.Visible.Any(slot=>d.Slots.HasFlag(slot))))
        {
            if (Account.Discoveries.ContainsKey("base/"+d.Id)) known.Add("look/"+d.Id);
            yield return new("look/"+d.Id,d.Name,"Appearance",d.Id,"Stylist  ·  "+d.Slots,"Acquire the base equipment to unlock this appearance. "+d.Description);
        }
        foreach (var r in Smithing.Recipes)
        {
            if (Account.Hero.Level>=r.Level) known.Add("recipe/"+r.Action);
            yield return new("recipe/"+r.Action,r.Name,"Recipe","hammer",$"Blacksmith  ·  Lv {r.Level}",r.Cost+" plus applicable reagents. Inspect the item at the forge for the exact cost.");
        }
        foreach (var s in SkillCatalog.All)
            yield return new("skill/"+s.Id,s.Name,"Skill",s.Id,s.Activation+"  ·  "+s.Requirement,s.Description+"\n"+s.Tags);
        foreach (var s in SupportRule.All)
            yield return new("support/"+s.Id,s.Id.ToString(),"Support","book","Equip in Skill Loadout",s.Description);
        foreach (var zone in Province.All)
        {
            if (Account.World.Open(zone,Account.Hero.Level)) known.Add("region/"+zone.Id);
            if (Account.World.Fragments.Contains(zone.Id)) known.Add("lore/"+zone.Id);
            yield return new("region/"+zone.Id,zone.Name,"Region","orb","Gate   ·   Lv "+zone.Level,zone.Faction+"   /   "+zone.Hazard);
            yield return new("lore/"+zone.Id,zone.Name,"Lore","book","Return safely",zone.Story);
        }
        foreach (var e in SideEvent.Pool)
        {
            if (Province.All.Any(z=>Account.World.Fragments.Contains(z.Id+"/"+e.Id))) known.Add("event/"+e.Id);
            yield return new("event/"+e.Id,e.Name,"Event","book",e.Objective,e.Fragment);
        }
        foreach (var entry in Bestiary.All)
        {
            var unit=entry.Enemy;
            var region=entry.Region;
            bool seen=history.Defeats.TryGetValue(entry.Id,out int kills);
            if (seen) known.Add(entry.Id);
            string detail=$"{unit.Rank}   /   {unit.Role}   ·   Defeated {kills}";
            if (kills==0) detail+="\nDefeat to study attacks.";
            else
            {
                var moves=unit.Boss?.Phases.SelectMany(p=>p.Moves).Distinct();
                string tactics=moves!=null ? string.Join(", ",moves) : unit.Tactic==Tactic.None ? "Direct pursuit" : unit.Tactic.ToString();
                detail+=$"   ·   Highest tier {history.Tiers.GetValueOrDefault(entry.Id)}\n{tactics}\nAttacks   {(unit.Boss==null && unit.Role==Role.Melee && unit.Tactic!=Tactic.Charge ? "Physical" : "Physical / "+region.Element)}   ·   No innate resistance";
                if (unit.Tactic==Tactic.Ward) detail+="\nProtected by a ward at spawn.";
                var rewards=Inscription.All.Where(m=>m.Boss==unit.Name).Select(m=>m.Name);
                if (rewards.Any()) detail+="\nSeals   /   "+string.Join(", ",rewards);
            }
            yield return new(entry.Id,unit.Name,unit.Rank==EnemyRank.Guardian ? "Boss" : "Enemy","orb",region.Name+"   /   "+region.Faction,detail);
        }
    }
}
