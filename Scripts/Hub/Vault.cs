using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class GameShell
{
    private readonly List<(ItemSlot Cell,Item Item)> _vaultCells=new();
    private string _vaultSearch="";
    private int _material;

    private bool MatchVault(Item item)
    {
        if (item.Quality<_minimum) return false;
        if (string.IsNullOrWhiteSpace(_vaultSearch)) return true;
        string text=$"{item.Quality} {item.Definition.Category} {item.Kind} {item.Definition.Slots} {InventoryView.Describe(item)}";
        return _vaultSearch.Split(' ',StringSplitOptions.RemoveEmptyEntries)
            .All(word=>text.Contains(word,StringComparison.OrdinalIgnoreCase));
    }

    private void HighlightVault()
    {
        foreach (var (cell,item) in _vaultCells)
        {
            cell.Modulate=MatchVault(item) ? Colors.White : new Color(1,1,1,.22f);
        }
    }

    private void VaultControls()
    {
        var stash=Account.Stash;
        var tabs=Account.Tabs;
        var tab=tabs[_stashPage];
        int start=_stashPage*20, count=Math.Min(20,stash.Capacity-start);
        var pick=new OptionButton { Position=new(660,79),Size=new(276,40),Modulate=new(VaultTab.Colors[tab.Ink]) };
        Art.Dress(pick);
        foreach (var entry in tabs) pick.AddItem(entry.Name);
        pick.Selected=_stashPage;
        pick.ItemSelected+=n=>{ _stashPage=(int)n; Render(); };
        _panel.AddChild(pick);
        Button(946,79,132,"Edit Tab",EditVault);
        Button(1088,79,136,"Materials",Materials);
        var search=new LineEdit { Position=new(660,464),Size=new(370,42),Text=_vaultSearch,
            PlaceholderText="Highlight pack & tab by name, affix, type",ClearButtonEnabled=true };
        void Counts()
        {
            for (int i=0;i<tabs.Count;i++)
            {
                int size=Math.Min(20,stash.Capacity-i*20);
                var items=Enumerable.Range(i*20,size).Select(stash.At).OfType<Item>().ToArray();
                string count=_vaultSearch=="" && _minimum==Quality.Common ? $"{items.Length}/{size}" : $"{items.Count(MatchVault)} matches";
                pick.SetItemText(i,$"{i+1}   {tabs[i].Name}   ·   {count}");
            }
        }
        Counts();
        search.TextChanged+=value=>{ _vaultSearch=value; HighlightVault(); Counts(); };
        _panel.AddChild(search);
        Button(1040,464,184,"Sort Tab",()=>{ stash.Sort(start,count); Change(true); });
        Text(660,657,$"{stash.Items().Count()} / {stash.Capacity} total    ·    Priority   {tab.Affinity?.ToString() ?? "None"}    ·    Bulk moves ignore highlights",14,Ui.Muted);
    }

    private void EditVault()
    {
        Clear();
        _back=Render;
        var tab=Account.Tabs[_stashPage];
        int ink=tab.Ink;
        Ui.Surface(_panel,315,137,650,443);
        Text(353,170,"Organize Shared Stash",25,Ui.Brass);
        var name=new LineEdit { Position=new(353,235),Size=new(330,44),MaxLength=14,Text=tab.Name };
        _panel.AddChild(name);
        Button(701,235,220,"Cycle Color",()=>{ ink=(ink+1)%VaultTab.Colors.Length; name.Modulate=new(VaultTab.Colors[ink]); });
        name.Modulate=new(VaultTab.Colors[ink]);
        var pick=new OptionButton { Position=new(353,306),Size=new(568,44) };
        ItemCategory?[] choices=[null,ItemCategory.Weapon,ItemCategory.Shield,ItemCategory.Armor,ItemCategory.Offhand,ItemCategory.Accessory];
        foreach (var category in choices) pick.AddItem("Auto-deposit    /    "+(category?.ToString() ?? "No priority"));
        Art.Dress(pick);
        pick.Selected=Math.Max(0,Array.IndexOf(choices,tab.Affinity));
        _panel.AddChild(pick);
        Wrap(353,376,560,"Quick deposits favor matching tabs in order, then the selected tab, then any available slot. Drag to choose an exact slot.");
        Button(353,488,270,"Cancel",Render);
        Button(650,488,271,"Save Tab",()=>{
            if (name.Text.Trim()!="") tab.Name=name.Text.Trim();
            tab.Ink=ink;
            tab.Affinity=choices[pick.Selected];
            Change(true);
        });
    }

    private void Materials()
    {
        Clear();
        _back=_page==Service.Stash ? Render : Resume;
        Ui.Surface(_panel,300,109,680,502);
        Text(342,146,"Alchemist    /    Shared Materials",25,Ui.Brass);
        var pack=Account.Pack;
        var stash=Account.Stash;
        var pick=new OptionButton { Position=new(342,217),Size=new(594,44) };
        Art.Dress(pick);
        for (int i=0;i<Loadout.Materials.Length;i++)
            pick.AddItem($"{Loadout.Materials[i]}     ·     Pack {pack.Stock(i)}     /     Vault {stash.Stock(i)}");
        pick.Selected=_material;
        pick.ItemSelected+=n=>{ _material=(int)n; Materials(); };
        _panel.AddChild(pick);
        var amount=new SpinBox { Position=new(342,295),Size=new(155,44),MinValue=1,MaxValue=Math.Max(1,Math.Max(pack.Stock(_material),stash.Stock(_material))),Value=1 };
        _panel.AddChild(amount);
        void Move(bool deposit)
        {
            amount.Apply();
            if (Account.MoveStock(_material,(int)amount.Value,deposit)) { Save(); Materials(); }
            else amount.Modulate=Colors.Salmon;
        }
        Button(510,295,202,"Deposit",()=>Move(true),pack.Stock(_material)>0);
        Button(724,295,212,"Withdraw",()=>Move(false),stash.Stock(_material)>0);
        Text(342,360,"Choose a quantity up to the source balance. Stacks merge on arrival.",15,Ui.Muted);
        Button(342,415,594,$"Refine 5 Iron into 1 Tempered Iron    ·    {pack.Iron} held",()=>
            Confirm("Refine iron?","Consume 5 iron from this character's pack.",()=>{
                if (pack.Refine()) Save();
                Materials();
            },Materials),pack.Iron>=5);
        Button(342,468,594,Account.Hero.Tonic ? "Restoration Tonic    ·    Ready" : $"Brew Restoration Tonic    ·    20 gold    /    {pack.Gold} held",()=>
            Confirm("Brew a restoration tonic?","Spend 20 gold. Automatically consumed once below 35% life in a dungeon. Restores 20% maximum life before healing penalties.",()=>{
                if (pack.Brew()) Save();
                Materials();
            },Materials),!Account.Hero.Tonic && pack.Gold>=20).TooltipText="One dose per character. Triggers automatically below 35% life in a dungeon.";
        Button(342,535,594,"Return",_back);
    }
}
