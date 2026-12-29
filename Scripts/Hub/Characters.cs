using Godot;
using System;
using System.Linq;

public partial class GameShell
{
    private void Roster()
    {
        Clear();
        _back = MainMenu;
        Ui.Surface(_panel,42,114,1178,466);
        Text(65,38,"CHARACTERS",28,"f1cf8f");
        Text(65,84,"Each hero keeps their own pack and balances. The stash and pending rewards are shared.");
        int row = 0;
        foreach (var h in Account.Characters)
        {
            int y = 132 + row++ * 54;
            Portrait.Add(_panel,Account.GearOf(h),h.Style,88,y+36,.56f);
            Button(120,y,855,$"{h.Name}   /   {h.Class.Name}   ·   {h.Path?.Name ?? "Unspecialized"}   ·   Lv {h.Level}   ·   {(int)h.Records.Seconds/3600}h {(int)h.Records.Seconds/60%60}m   ·   {h.Records.Activity}",
                () => { if (Account.Select(h.Id) && Save()) Return(); else MainMenu(); },
                selected:h == Account.Hero, glyph:h.Class.Icon);
            Button(992,y,208,"Delete…",()=>ConfirmDelete(h));
        }
        if (row == 0) Text(65,146,"No characters yet. Create a hero to enter Haven.",20,Ui.Muted);
        Button(65,602,400,"Create Character",() => Creation(false,Calling.All[0],""), row < Profile.Limit);
        Button(992,602,208,"Back",MainMenu);
    }

    private void ConfirmDelete(Hero hero)
    {
        var dialog = new ConfirmationDialog
        {
            Title = "Delete character?",
            DialogText = $"{hero.Name}   •   {hero.Class.Name}   •   Level {hero.Level}\n\n" +
                "This removes the character, gear, gold and iron.\nShared stash and pending rewards stay available.",
            OkButtonText = "Delete character", CancelButtonText = "Cancel",
            Exclusive = true, Theme = Ui.Theme, ProcessMode = ProcessModeEnum.Always
        };
        Art.Dress(dialog.GetCancelButton(),selected:true);
        Art.Dress(dialog.GetOkButton());
        dialog.GetCancelButton().CustomMinimumSize = new(190,42);
        dialog.GetOkButton().CustomMinimumSize = new(190,42);
        _panel.AddChild(dialog);
        dialog.Canceled += dialog.QueueFree;
        dialog.Confirmed += () => Callable.From(() =>
        {
            if (Account.Delete(hero.Id) && Save()) Roster();
            else MainMenu();
        }).CallDeferred();
        dialog.PopupCentered(new Vector2I(500,210));
        dialog.GetCancelButton().GrabFocus();
    }

    private void Creation(bool first, Calling c, string value, Appearance? style=null)
    {
        Clear();
        _back = first ? MainMenu : Roster;
        Ui.Surface(_panel,460,26,776,552);
        Text(60,36,"CHOOSE YOUR CLASS",28,"f1cf8f");
        var name = new LineEdit { Position = new(60,98), Size = new(360,44), MaxLength = 24,
            Text = value, PlaceholderText = "Character name" };
        _panel.AddChild(name);
        int row = 0;
        foreach (var entry in Calling.All)
            Button(60+row%2*188,177+row++/2*130,176,entry.Name+"\n"+entry.Resource.Name,
                () => Creation(first,entry,name.Text,style),selected:entry == c,glyph:entry.Icon).Size = new(176,112);

        var preview = new Profile("Preview",calling:c);
        var gear = preview.Pack;
        var g = gear.Bonuses();
        var r = c.Resource;
        style ??= new();
        Portrait.Add(_panel,gear,style,1146,134,1.4f);
        Button(910,613,300,"Customize Appearance",()=>{
            string entered=name.Text;
            Studio(gear,style,next=>Creation(first,c,entered,next),()=>Creation(first,c,entered,style),true);
        });
        Text(495,48,c.Name,32,"f1cf8f");
        Text(495,105,c.Description,19);
        Text(495,166,$"Health {300+g[GearStat.Health]}     Armor {25+g[GearStat.Armor]}     Innate {c.Innate}",19,"8de6d0");
        Text(495,212,string.Join("     ",Hero.Primary.Select(a => $"{a.ToString()[..3]} {g[a]}")),18);
        int capacity = r.Capacity + g[GearStat.Mana];
        string extra = ChargeRule.For(preview.Hero) is { } rule ? $"    •    {rule.Name} from {rule.Gain}" : "";
        Text(495,256,$"{r.Name}   {(r.Start == r.Capacity ? capacity : r.Start)}/{capacity}     •     {r.Sources}\n+{g[GearStat.ManaRegen]}/s from stats{extra}",16);
        Text(495,327,$"{gear.Worn(GearSlot.Main)?.Name}    {gear.Worn(GearSlot.Off)?.Name}\nManual   {SkillCatalog.All.Single(s=>s.Id==c.ManualSkill).Name}     •     Auto   {SkillCatalog.All.Single(s=>s.Id==c.AutoSkill).Name}",18);
        Text(495,410,$"Specializations    /    Permanent level {c.PrimaryLevel}",20,"f1cf8f");
        row = 0;
        foreach (var path in c.Paths)
            Text(495,457+row++*39,$"{path.Name}    •    {path.Effect}",15);
        Button(60,613,360,"Back",() => { if (first) MainMenu(); else Roster(); });
        Button(495,613,400,"Confirm   /   Create " + c.Name,() =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { name.PlaceholderText = "Enter a name first"; name.Clear(); name.GrabFocus(); return; }
            if (first) Account = new Profile(name.Text,calling:c);
            else if (!Account.Create(name.Text,c)) { Roster(); return; }
            Account.Hero.Style=style;
            if (Save(first)) Return(); else MainMenu();
        });
    }

    private void Paths(Hero h)
    {
        Text(42,84,$"Primary   Lv {h.Class.PrimaryLevel}     /     Secondary   Lv {h.Class.SecondaryLevel}     •     {h.Points} points     •     Only primary grants the innate.",18);
        int i = 0;
        foreach (var path in h.Class.Paths)
        {
            int x = 42+i++*402;
            bool owned = h.Path == path || h.Secondary == path;
            Ui.Surface(_panel,x,130,388,439,owned ? Ui.Brass : Ui.Edge);
            int portrait = Array.IndexOf(PathRule.All,path)%3;
            string tint = portrait switch { 0=>"ffbb83", 1=>"92ebde", _=>"c5afff" };
            var badge = new Control { Position=new(x+194,202), MouseFilter=Control.MouseFilterEnum.Ignore };
            badge.Draw += () =>
            {
                badge.DrawCircle(default,50,new Color("0a111c"));
                badge.DrawArc(default,51,.22f,Mathf.Tau-.22f,64,new Color(tint),2,true);
                badge.DrawTextureRectRegion(Art.Heroes,new(-48,-66,96,120),
                    Art.HeroFrame(h.Class,new[]{1,0,3}[portrait]),new Color(tint));
                badge.DrawTextureRect(Art.Icon(path.Icon),new(22,11,36,36),false);
            };
            _panel.AddChild(badge);
            Text(x+20,256,path.Name,24,Ui.Brass);
            Text(x+20,295,h.Resource.Name+"    •    "+path.Innate,16,Ui.Jade);
            Wrap(x+20,327,350,path.Effect);
            Wrap(x+20,399,350,string.Join("   /   ",Branches(path.Id)),Ui.Brass);
            if (PathImprint.For(path.Id) is {} imprint)
                Wrap(x+20,450,350,"Run choice • "+imprint.Hint,Ui.Jade,14);
            bool available = h.Level >= (h.Path == null ? h.Class.PrimaryLevel : h.Class.SecondaryLevel) && h.Secondary == null;
            string state = h.Path == path ? "Primary" : h.Secondary == path ? "Secondary" : available ? "Available" : "Locked";
            Button(x+20,500,348,state+"    /    Preview",()=>OpenTree(path.Id),selected:owned);
        }
        Button(449,596,372,"Reset Specializations",()=>ResetPaths(h),_mode==null && h.Path != null);
        Text(850,595,"Secondary permits tiers 1–2 only.\nFour points maximum.",16);
    }
}
