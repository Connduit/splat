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
        Text(65,38,"CHARACTERS     /     PROFILE " + _slot,28,"f1cf8f");
        Text(65,84,"Each hero keeps their own pack and balances. The stash and pending rewards are shared.");
        int row = 0;
        foreach (var h in Account.Characters)
        {
            int y = 132 + row++ * 54;
            Button(65,y,910,$"{h.Name}     /     {h.Class.Name}     •     {h.Path?.Name ?? "Unspecialized"}     •     Level {h.Level}",
                () => { if (Account.Select(h.Id) && Save()) Return(); else MainMenu(); },
                selected:h == Account.Hero, glyph:h.Class.Icon);
            Button(992,y,208,"Delete…",() =>
            {
                Clear();
                _back = Roster;
                Text(160,215,$"Delete {h.Name}   /   {h.Class.Name}   •   Level {h.Level}?",25,"ffac91");
                Text(160,276,"This removes this hero, equipped items, pack, gold and iron. Shared stash items remain.");
                Button(160,345,300,"Cancel",Roster);
                Button(485,345,300,"Confirm deletion",() =>
                {
                    if (Account.Delete(h.Id) && Save()) Roster();
                    else MainMenu();
                });
            }, Account.Characters.Count() > 1);
        }
        Button(65,602,400,"Create character",() => Creation(false,Calling.All[0],""), row < Profile.Limit);
        Button(992,602,208,"Back",MainMenu);
        Text(65,660,"Keep at least one hero per profile. Select a hero to enter Haven.");
    }

    private void Creation(bool first, Calling c, string value)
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
                () => Creation(first,entry,name.Text),selected:entry == c,glyph:entry.Icon).Size = new(176,112);

        var preview = new Profile("Preview",calling:c);
        var gear = preview.Pack;
        var g = gear.Bonuses();
        var r = c.Resource;
        var portrait = new TextureRect { Position = new(1100,40), Size = new(96,120),
            Texture = new AtlasTexture { Atlas = Art.Actors, Region = new(c.Portrait*32,0,32,40) } };
        _panel.AddChild(portrait);
        Text(495,48,c.Name,32,"f1cf8f");
        Text(495,105,c.Description,19);
        Text(495,166,$"Health {300+g[GearStat.Health]}     Armor {25+g[GearStat.Armor]}     Innate {c.Innate}",19,"8de6d0");
        Text(495,212,string.Join("     ",Hero.Primary.Select(a => $"{a.ToString()[..3]} {g[a]}")),18);
        int capacity = r.Capacity + g[GearStat.Mana];
        Text(495,256,$"{r.Name}   {(r.Start == r.Capacity ? capacity : r.Start)}/{capacity}     •     {r.Sources}\nRecovery from attributes and equipment   +{g[GearStat.ManaRegen]}/s",16);
        Text(495,327,$"{gear.Worn(GearSlot.Main)?.Definition.Name}    {gear.Worn(GearSlot.Off)?.Definition.Name}\nManual   {SkillCatalog.All.Single(s=>s.Id==c.ManualSkill).Name}     •     Auto   {SkillCatalog.All.Single(s=>s.Id==c.AutoSkill).Name}",18);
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
            if (Save(first)) Return(); else MainMenu();
        });
    }

    private void Paths(Hero h)
    {
        Text(42,85,$"SPECIALIZATIONS    /    {h.Points} points    •    Primary Lv {h.Class.PrimaryLevel}    •    Secondary Lv {h.Class.SecondaryLevel}",22,"f1cf8f");
        Text(42,125,"Gain one point per permanent level. Only the primary grants its innate power. Secondary grants access to Foundation.");
        int column = 0;
        foreach (var p in h.Class.Paths)
        {
            int x = 42 + column++ * 401;
            Ui.Surface(_panel,x-6,164,394,354,h.Path == p ? Ui.Brass : Ui.Edge);
            bool primary = h.Path == p;
            bool secondary = h.Secondary == p;
            bool available = h.Path == null ? h.Level >= h.Class.PrimaryLevel :
                !primary && h.Secondary == null && h.Level >= h.Class.SecondaryLevel;
            Button(x,175,382,p.Name + (primary ? "   •   Primary" : secondary ? "   •   Secondary" :
                !available ? "   •   Locked" : h.Path == null ? "   /   Choose primary" : "   /   Secondary"),
                () => Change(h.ChoosePath(p.Id,h.Path != null)),available,selected:primary || secondary,glyph:p.Icon);
            var description = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Position = new(x,233), Size = new(370,80), Text = p.Effect };
            _panel.AddChild(description);
            description.Size = new(370,80);
            Text(x,312,"Innate   " + p.Innate,16,"8de6d0");
            int row = 0;
            foreach (var node in p.Nodes)
            {
                bool learned = h.Talents.Contains(node.Id);
                Button(x,354+row++*52,382,$"{node.Name}   {node.Bonus}   /   {(learned ? "Owned" : node.Cost+" pt")}",
                    () => Change(h.Train(node.Id)), !learned && h.CanTrain(node) &&
                    (primary || secondary && node.Requires == null) && (node.Requires == null || h.Talents.Contains(node.Requires)),
                    selected:learned);
            }
        }
        Text(42,525,"After Foundation choose Technique or Mastery. Reset refunds all path and class training points.");
        Button(42,588,382,$"Train    {h.Training.Bonus}    /    1 pt",() => Change(h.Train(h.Training.Id)),
            h.Points > 0 && !h.Talents.Contains(h.Training.Id),selected:h.Talents.Contains(h.Training.Id));
        Button(443,588,382,"Reset paths and class training",() => { h.ResetPaths(); Change(true); });
        Button(844,588,382,"Attributes and shared passives",() => { _page = Service.Training; Render(); });
    }
}
