using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class GameShell
{
    private sealed record Entry(string Key,string Title,string Group,string Icon,string Source,string Detail);

    private static string OriginOf(string boss)
    {
        foreach (var zone in Province.All)
        {
            if (zone.Sovereign==boss) return zone.Name+" • Exploration";
            if (zone.Rival==boss) return zone.Name+" • Expedition";
            if (Pinnacle.For(zone.Id).Name==boss) return zone.Name+" • T5+ Hunt";
        }
        return "Ruler";
    }

    private static IEnumerable<Entry> Entries()
    {
        foreach (var d in ItemCatalog.Items)
        {
            string gate=$"Lv {d.RequiredLevel}+"+(d.Requirement is {} req ? $"   •   {req.Value} base {req.Stat}" : "");
            yield return new("base/"+d.Id,d.Name,"Base",d.Id,$"{d.Category}   •   {gate}",
                $"{d.Description}\n{d.Base}   •   {d.Implicit}");
        }
        foreach (var m in Inscription.All)
        {
            var d=ItemCatalog.Items.Single(b=>b.Id==m.BaseId);
            yield return new("mark/"+m.Id,m.Name,m.Kind,d.Id,m.Boss!=null ? OriginOf(m.Boss)+" • "+m.Boss+" • 4 seals" :
                $"Lv {Math.Max(3,d.RequiredLevel)}+ {d.Category} drops or ruler attunement",
                d.Name+"   •   "+d.Category+"\n"+m.Details);
        }
        foreach (var r in Smithing.Runes)
            yield return new("rune/"+r.Stat,Smithing.RuneName(r.Stat),"Rune","orb",
                "Forge and Insert Rune or ruler attunement",r.ToString());
        foreach (var w in Smithing.Words)
            yield return new("word/"+w.Id,w.Name,"Runeword","book","Two sockets in order   •   "+w.Recipe,w.Effect.ToString());
    }

    private void EquipmentCatalog()
    {
        Clear();
        _back=Render;
        Account.RecordEquipment();
        var seen=Account.Discoveries;
        var entries=Entries().OrderBy(e=>e.Title,StringComparer.Ordinal).ToArray();
        Text(46,39,"Equipment Catalog",28,Ui.Brass);
        Text(372,49,$"{entries.Count(e=>seen.ContainsKey(e.Key))} / {entries.Length} discovered",18,Ui.Jade);
        Button(1030,36,194,"Back to Stash",Render);
        var search=new LineEdit { Position=new(46,105),Size=new(370,42),
            PlaceholderText="Search by name, source or effect",ClearButtonEnabled=true };
        _panel.AddChild(search);
        OptionButton Filter(int x,string[] values)
        {
            var control=new OptionButton { Position=new(x,105),Size=new(248,42) };
            Art.Dress(control);
            foreach (string value in values) control.AddItem(value);
            _panel.AddChild(control);
            return control;
        }
        var group=Filter(438,["All Categories","Base","Unique","Set","Relic","Curse","Rune","Runeword"]);
        var rarity=Filter(703,["Any Rarity",..Enum.GetNames<Quality>()]);
        rarity.TooltipText="Filter by rarities you have collected.";
        var state=Filter(968,["All Entries","Discovered","Undiscovered"]);
        var scroll=new ScrollContainer { Position=new(46,169),Size=new(535,436),
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        var list=new VBoxContainer { CustomMinimumSize=new(510,0) };
        scroll.AddChild(list);
        _panel.AddChild(scroll);
        Ui.Surface(_panel,604,169,612,436);
        var icon=new TextureRect { Position=new(634,202),Size=new(68,68),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize };
        var info=new Label { Position=new(634,290),Size=new(548,0),AutowrapMode=TextServer.AutowrapMode.WordSmart };
        var title=new Label { Position=new(722,215),Size=new(466,50),ClipText=true,Modulate=new(Ui.Brass) };
        title.AddThemeFontSizeOverride("font_size",21);
        _panel.AddChild(icon);
        _panel.AddChild(title);
        _panel.AddChild(info);
        Text(46,627,"Shared across characters. Extract gear or acquire it in Haven to record it. Rarity tracks collected copies.",15,Ui.Muted);
        void Refresh()
        {
            foreach (var child in list.GetChildren()) { list.RemoveChild(child); child.QueueFree(); }
            scroll.ScrollVertical=0;
            title.Text="No matches";
            icon.Texture=null;
            info.Text="";
            foreach (var e in entries)
            {
                int mask=seen.GetValueOrDefault(e.Key);
                bool known=mask!=0;
                if (group.Selected>0 && group.Text!=e.Group && !(group.Text=="Unique" && e.Key=="base/oath") || state.Selected==1 && !known || state.Selected==2 && known ||
                    rarity.Selected>0 && (mask & (1<<(rarity.Selected-1)))==0) continue;
                string details=known ? e.Detail : "Undiscovered   •   Collect to reveal effects.";
                if (!$"{e.Title} {e.Source} {details}".Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)) continue;
                var row=new Button { Text=$"{(known ? "◆" : "◇")}   {e.Title}   /   {e.Group}",
                    Alignment=HorizontalAlignment.Left, CustomMinimumSize=new(506,41), ClipText=true };
                Art.Dress(row);
                if (!known) row.AddThemeColorOverride("font_color",new(Ui.Muted));
                void Select()
                {
                    icon.Texture=Art.Icon(Art.Glyph(e.Icon));
                    title.Text=e.Title;
                    var qualities=Enum.GetValues<Quality>().Where(q=>(mask & (1<<(int)q))!=0);
                    info.Text=$"{e.Group}   •   {e.Source}\n\n{details}"+
                        (known ? "\n\nCollected   /   "+string.Join(", ",qualities) : "");
                }
                row.Pressed+=Select;
                list.AddChild(row);
                if (list.GetChildCount()==1) Select();
            }
        }
        search.TextChanged+=_=>Refresh();
        foreach (var control in new[]{group,rarity,state}) control.ItemSelected+=_=>Refresh();
        Refresh();
    }
}
