using System.Collections.Generic;
using Godot;
using System;
using System.Linq;

public partial class GameShell
{
    private void Studio(Loadout gear,Appearance draft,Action<Appearance> apply,Action cancel,bool creating=false)
    {
        Clear();
        _back=cancel;
        var hero=gear.Character!;
        Text(60,37,creating ? "Character Appearance" : "Stylist    /    "+hero.Name,27,Ui.Brass);
        Ui.Surface(_panel,60,108,392,478);
        Ui.Surface(_panel,473,108,744,478);
        Text(87,136,hero.Class.Name,21,Ui.Jade);
        var portrait=Portrait.Add(_panel,gear,draft,255,416,3.35f);
        Button(100,495,145,"Turn Left",()=>Turn(-1));
        Button(265,495,145,"Turn Right",()=>Turn(1));
        void Turn(int by) { portrait.Direction=(portrait.Direction+by+4)%4; portrait.QueueRedraw(); }
        void Show(Appearance style) { draft=portrait.Style=style; portrait.QueueRedraw(); }
        Button(60,622,182,"Cancel",cancel);

        Ui.Primary(Button(952,622,265,creating ? "Keep Appearance" : "Apply Appearance",()=>apply(draft)));
        var area=new Control { Position=new(500,202),Size=new(690,368) };
        _panel.AddChild(area);
        Button(257,622,195,"Reset All",()=>{ Show(new()); Page(0); });
        void Page(int page)
        {
            foreach (var child in area.GetChildren()) { area.RemoveChild(child); child.QueueFree(); }
            int row=0;
            void Field(string title,string[] values,int selected,Action<int> change)
            {
                int x=row%2*350,y=row++/2*73;
                Ui.Caption(area,x,y,323,title,14,Ui.Brass);
                var pick=new OptionButton { Position=new(x,y+21),Size=new(322,40),ClipText=true };
                Art.Dress(pick);
                foreach (var label in values) pick.AddItem(label);
                pick.Selected=Math.Max(0,selected);
                pick.ItemSelected+=i=>change((int)i);
                area.AddChild(pick);
            }
            if (page==0)
            {
                string[] colors=["Original","Ember","Jade","Amethyst"];
                Field("Build",["Regular","Stout","Broad","Brawny"],draft.Body,n=>Show(draft with { Body=n }));
                Field("Skin",["Masked","Sand","Copper","Umber"],draft.Skin,n=>Show(draft with { Skin=n }));
                Field("Hair",["Original","Cropped","Bob","Long"],draft.Hair,n=>Show(draft with { Hair=n }));
                Field("Hair & beard color",["Raven","Russet","Honey","Silver"],draft.Color,n=>Show(draft with { Color=n }));
                Field("Scar",["None","Brow","Eye","Cheek"],draft.Face,n=>Show(draft with { Face=n }));
                Field("Beard",["None","Short","Trimmed","Long"],draft.Beard,n=>Show(draft with { Beard=n }));
                Field("Base palette",colors,draft.Palette,n=>Show(draft with { Palette=n }));
                Field("Pendant",["None","Ember","Jade","Amethyst"],draft.Jewel,n=>Show(draft with { Jewel=n }));
                Field("Chest dye",colors,draft.Dye,n=>Show(draft with { Dye=n }));
                Field("Equipment trim",colors,draft.Trim,n=>Show(draft with { Trim=n }));
            }
            else if (page==1)
            {
                foreach (var slot in Appearance.Visible)
                {
                    var actual=gear.Worn(slot)?.Definition;
                    var choices=ItemCatalog.Items.Where(d=>actual!=null && Appearance.Fits(actual,d,slot)
                        && Account.Discoveries.ContainsKey("base/"+d.Id)).ToArray();
                    string[] ids=["",..(slot is GearSlot.Main or GearSlot.Off ? Array.Empty<string>() : new[]{"hidden"}),..choices.Select(d=>d.Id)];
                    Field(slot+"   /   "+(actual?.Name ?? "Empty"),ids.Select(id=>id switch {
                        ""=>"Use equipped", "hidden"=>"Hide", _=>choices.First(d=>d.Id==id).Name }).ToArray(),
                        Array.IndexOf(ids,draft.Looks.GetValueOrDefault(slot)),n=>Show(draft.Change(slot,n==0 ? null : ids[n])));
                }
                Ui.Caption(area,0,310,686,"Only compatible discoveries appear. Changing weapon type suspends its override.",15,Ui.Muted);
            }
            else
            {
                var name=new LineEdit { Position=new(0,0),Size=new(430,42),MaxLength=20,PlaceholderText="New outfit name" };
                area.AddChild(name);
                void Local(int x,int y,int width,string label,Action action,bool enabled=true)
                {
                    var b=new Button { Position=new(x,y),Size=new(width,40),Text=label,Disabled=!enabled };
                    Art.Dress(b);
                    b.Pressed+=action;
                    area.AddChild(b);
                }
                Local(445,0,224,"Save Preview",()=>{
                    if (name.Text.Trim()=="") { name.GrabFocus(); return; }
                    hero.Outfits.Add(new(Guid.NewGuid(),name.Text.Trim(),draft));
                    Save();
                    Page(2);
                },hero.Outfits.Count<6);
                foreach (var outfit in hero.Outfits)
                {
                    int y=59+row++*49;
                    Local(0,y,430,outfit.Name,()=>Show(outfit.Style));
                    bool linked=hero.Builds.Any(b=>b.OutfitId==outfit.Id);
                    Local(445,y,224,linked ? "Linked to build" : "Delete",()=>
                        Confirm("Delete outfit?",outfit.Name,()=>{ hero.Outfits.Remove(outfit); Save(); Studio(gear,draft,apply,cancel); },()=>Studio(gear,draft,apply,cancel)),!linked);
                }
            }
        }
        Button(500,139,215,"Character",()=>Page(0));
        if (!creating)
        {
            Account.RecordEquipment();
            Button(726,139,215,"Equipment",()=>Page(1));
            Button(952,139,215,"Outfits",()=>Page(2));
        }
        if (!creating) Button(480,622,213,"Reset All Looks",()=>{ Show(draft with { Looks=new() }); Page(1); });
        Page(0);
    }
}
