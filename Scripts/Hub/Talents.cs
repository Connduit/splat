using Godot;
using System;
using System.Linq;

public partial class GameShell
{
    private string _focusTree="",_focusQuery="";
    private Talent _node = null!;
    private TalentCanvas? _canvas;
    private bool _inspectTalents;
    private void Wrap(int x,int y,int width,string text,string color=Ui.Paper,int size=16)
    {
        var label = new Label { Position=new(x,y), Size=new(width,0), Text=text,
            AutowrapMode=TextServer.AutowrapMode.WordSmart, Modulate=new Color(color) };
        label.AddThemeFontSizeOverride("font_size",size);
        _panel.AddChild(label);
    }
    private static string[] Branches(string tree) => TalentGraph.Nodes.Values.Where(n=>n.Tree==tree)
        .Select(n=>n.Branch).Distinct().ToArray();

    private void OpenTree(string id,bool inspect=false)
    {
        _page=Service.Talents;
        _node=TalentGraph.Nodes.Values.First(n=>n.Tree==id);
        _canvas=null;
        _inspectTalents=inspect;
        _message="";
        Render();
    }

    private void ResetPaths(Hero h)
    {
        var nodes=h.Active.Where(n=>n.Kind==TreeKind.Path).ToArray();
        int fee=(5+nodes.Sum(n=>n.Cost*h.Rank(n.Id)))*h.Price;
        Confirm("Reset both specializations?", $"Return all specialization points and remove both choices.\nCost   {fee} gold",
            ()=>Change(h.RefundTalents(Account.Pack,nodes.Select(n=>n.Id).ToArray(),clearPaths:true)));
    }

    private void ShowPaths()
    {
        _page=Service.Paths;
        Render();
    }

    private static int SkillPoints(Hero h) => TalentGraph.SkillRoots.Values
        .Where(n=>h.Unlocked.Contains(n.Tree)).Sum(n=>h.Available(n));

    private void AtlasTabs(Hero h)
    {
        var node = _page==Service.Talents ? _node : null;
        bool preview = node?.Kind==TreeKind.Path;
        _back = preview ? ShowPaths : _mode==null ? Resume : ContinuePlay;
        string Badge(int count) => count>0 ? $"  • {count}" : "";
        int skillPoints = SkillPoints(h);
        Button(26,18,162,"Shared"+Badge(h.PassivePoints),()=>OpenTree("shared"),selected:node?.Kind==TreeKind.Shared);
        Button(196,18,162,h.Class.Name,()=>OpenTree(h.Class.Id),selected:node?.Kind==TreeKind.Class);
        Button(366,18,190,"Specializations"+Badge(h.Level>=h.Class.PrimaryLevel ? h.Points : 0),ShowPaths,selected:_page==Service.Paths || preview);
        Button(564,18,164,"Skill Mastery"+Badge(skillPoints),()=>OpenTree(h.Class.ManualSkill),selected:node?.Kind==TreeKind.Skill);
        Button(736,18,142,"Training"+Badge(h.AttributePoints),OpenTraining,selected:_page==Service.Training);
        Button(886,18,100,"Mastery"+Badge(h.Mastery.Free),()=>{ _page=Service.Honours; Render(); },selected:_page==Service.Honours).AddThemeFontSizeOverride("font_size",h.Mastery.Free>0 ? 12 : 16);
        Button(993,18,101,"Builds",()=>{ _page=Service.Builds; Render(); },_mode==null,selected:_page==Service.Builds);
    }

    private void TalentWindow(Hero h)
    {
        var n=_node;
        var path=PathRule.All.SingleOrDefault(p=>p.Id==n.Tree);
        var nodes=TalentGraph.Nodes.Values.Where(t=>t.Tree==n.Tree).ToArray();
        void Navigate(string tree) => OpenTree(tree,_inspectTalents);
        if (n.Kind==TreeKind.Skill)
        {
            var search=new LineEdit { Position=new(26,74),Size=new(242,40),PlaceholderText="Find a skill",ClearButtonEnabled=true };
            _panel.AddChild(search);
            var library=SkillCatalog.All.OrderByDescending(s=>s.Id==n.Tree).ThenByDescending(s=>h.Skills.Contains(s.Id))
                .ThenByDescending(s=>h.Unlocked.Contains(s.Id)).ThenBy(s=>s.Name).ToArray();
            var list=new ScrollContainer { Position=new(280,74),Size=new(972,51),VerticalScrollMode=ScrollContainer.ScrollMode.Disabled };
            _panel.AddChild(list);
            var line=new HBoxContainer();
            list.AddChild(line);
            var buttons=new System.Collections.Generic.List<Button>();
            foreach (var skill in library)
            {
                var entry=Button(0,0,172,skill.Name,()=>Navigate(skill.Id),selected:n.Tree==skill.Id,glyph:Art.Glyph(skill.Id));
                entry.CustomMinimumSize=new(172,32);
                entry.TooltipText=skill.Name+"   ·   "+h.SkillProgress(skill.Id);
                entry.Reparent(line,false);
                buttons.Add(entry);
            }
            search.TextChanged+=q=>{
                foreach(var entry in buttons) entry.Visible=entry.Text.Contains(q.Trim(),StringComparison.OrdinalIgnoreCase);
                list.ScrollHorizontal=0;
            };
            search.TextSubmitted+=_=>{
                int i=buttons.FindIndex(b=>b.Visible);
                if (i>=0) Callable.From(()=>Navigate(library[i].Id)).CallDeferred();
            };
        }
        else if (path!=null)
        {
            bool secondary=h.Path!=null;
            int level=secondary ? h.Class.SecondaryLevel : h.Class.PrimaryLevel;
            Text(30,77,path.Name,24,Ui.Brass);
            Wrap(248,75,635,path.Effect,Ui.Muted);
            bool chosen=h.Path==path || h.Secondary==path;
            Button(898,74,354,chosen ? h.Path==path ? "Primary" : "Secondary   /   4 point limit" :
                $"Choose {(secondary ? "secondary" : "primary")}    •    Lv {level}",
                ()=>Change(h.ChoosePath(path.Id,secondary)),_mode==null && !chosen && h.Level>=level && h.Secondary==null);
        }
        else Text(30,82,$"{h.Name}    /    Level {h.Level}     •     Shared and class talents use general points.",18,Ui.Brass);
        Ui.Surface(_panel,26,127,838,473);
        var previous=_canvas;
        _canvas=new TalentCanvas { Position=new(30,131), Size=new(830,465), ClipContents=true,
            Hero=h, Nodes=nodes, Selected=n, Root=path==null ? "" : path.Id=="berserker" ? "Battle Frenzy" : path.Name,
            Pick=pick=> { _node=pick; Render(); } };
        _panel.AddChild(_canvas);
        if (previous==null) _canvas.Fit();
        else { _canvas.Offset=previous.Offset; _canvas.Zoom=previous.Zoom; }
        Button(26,611,140,"Reset View",_canvas.Fit);
        var find=new LineEdit { Position=new(180,611),Size=new(376,42),PlaceholderText="Find node, major, branch or effect",ClearButtonEnabled=true };
        _panel.AddChild(find);
        var matches=Array.Empty<Talent>();
        int cursor=-1;
        void Jump(int step)
        {
            if (matches.Length==0) return;
            _node=matches[(cursor+step+matches.Length)%matches.Length];
            _focusQuery=find.Text;
            _focusTree=n.Tree;
            _canvas.Zoom=1.15f;
            _canvas.Offset=_canvas.Size/2-_node.Position*_canvas.Zoom;
            Callable.From(Render).CallDeferred();
        }
        if (_focusTree==n.Tree) find.Text=_focusQuery;
        Button(568,611,56,"‹",()=>Jump(-1));
        var next=Button(632,611,224,"Find next",()=>Jump(1));
        void Match(string q)
        {
            _focusQuery=q;
            _focusTree=n.Tree;
            matches=string.IsNullOrWhiteSpace(q) ? [] : nodes.Where(t=>
                $"{t.Name} {t.Shape} {t.Branch} {t.Describe(1)}".Contains(q.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            cursor=Array.IndexOf(matches,n);
            next.Text=matches.Length==0 ? q=="" ? "Find next" : "No matches" : $"Next   {cursor+1}/{matches.Length}   ›";
        }
        Match(find.Text);
        find.TextChanged+=Match;
        find.TextSubmitted+=_=>Jump(1);
        Text(26,670,Short(_message),15,Ui.Brass);
        Ui.Surface(_panel,880,127,372,550);
        string pool=n.Kind switch { TreeKind.Path=>"Specialization",TreeKind.Skill=>"Skill",_=>"General" };
        int rank=h.Rank(n.Id);
        string? locked=h.Lock(n);
        Text(897,141,$"{pool}   {h.Available(n)} free    /    {nodes.Sum(p=>h.Rank(p.Id)*p.Cost)} spent here",16,Ui.Jade);
        _panel.AddChild(new TextureRect { Position=new(898,179), Size=new(38,38),Texture=Art.Icon(n.Icon) });
        Text(946,181,n.Name,20,Ui.Brass);
        string requires=n.Routes.Length==0 ? "Start" : string.Join(" or ",n.Routes.Select(id=>TalentGraph.Nodes[id].Name));
        string detail=$"{n.Branch}    /    {n.Shape}    •    {rank}/{n.MaxRank}    •    {n.Cost} pt\nCurrent   {n.Describe(rank)}";
        if (rank<n.MaxRank) detail+="\nNext   "+n.Describe(rank+1);
        detail+="\nRequires   "+requires;
        if (n.Investment>0) detail+=$" + {n.Investment} earlier branch points";
        if (n.Exclusion!=null) detail+="\nExcludes   "+nodes.Single(p=>p!=n && p.Exclusion==n.Exclusion).Name;
        if (n.Kind==TreeKind.Skill) detail+="\n"+h.SkillProgress(n.Tree)+"   ·   +1 mastery per level";
        foreach (var link in Synergy.Resonances(h.Class).Append(Synergy.Signature(h.Class)))
            if (link.Condition?.Passive == n.Id)
                detail+="\n"+link.Name+"   •   "+string.Join(" + ",link.Skills.Select(s=>s.Name))+
                    (link.Condition.TalentRank>1 ? " (rank 2)" : "")+"\n"+link.Description;
        if (_inspectTalents) detail+="\n"+n.Id;
        Wrap(897,226,337,detail,Ui.Paper,15);
        void Refund(Talent[] list,bool one=false)
        {
            int fee=h.Price*list.Sum(t=>t.Cost*(one ? 1 : h.Rank(t.Id)));
            void Apply()=>Change(h.RefundTalents(Account.Pack,list.Select(t=>t.Id).ToArray(),one));
            if (!one || fee>0) Confirm("Refund talents?", $"{list.Length} nodes    •    {fee} gold    •    Balance {Account.Pack.Gold}\nAll remaining talents must stay connected.",Apply);
            else Apply();
        }
        bool refund=_mode==null && rank>0 && h.RefundTalents(Account.Pack,[n.Id],true,true);
        if (_mode!=null) locked="Preview only. Train in Haven.";
        Wrap(897,434,338,(locked ?? "Ready to allocate")+(rank>0 && !refund ? "\nRefund blocked by cost or dependencies" : ""),Ui.Brass,14);
        Button(897,487,338,"Allocate   /   "+n.Cost+" pt",()=>Change(h.Train(n.Id)),locked==null,selected:locked==null);
        Button(897,537,338,$"Refund rank   /   {h.Price*n.Cost} gold",()=>Refund([n],true),refund);
        var owned=nodes.Where(t=>h.Rank(t.Id)>0).ToArray();
        var branch=owned.Where(t=>t.Branch==n.Branch).ToArray();
        Button(897,596,164,"Reset Branch",()=>Refund(branch),_mode==null && branch.Length>0);
        Button(1070,596,165,"Reset Tree",()=>Refund(owned),_mode==null && owned.Length>0);
        Text(898,645,$"{Account.Pack.Gold} gold    •    {h.Price} per refunded point",14,Ui.Muted);
    }
}
