using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class GameShell
{
    private readonly List<(ItemSlot Cell,Item Item)> _vaultCells=new();
    private string _vaultSearch="";
    private int _material;
    private bool _currencyTab;
    private int _currencySlot;
    private static readonly string[] CurrencyNames=["Gold","Dust",..Loadout.Materials];
    private static readonly int[] CurrencyIcons=[17,14,9,22,32,12,13,36,30,26,10,15,54,29,28];

    private void TransferAllButtons(int x,int y,int width,bool materialsOnly)
    {
        void Add(bool deposit,int left,string label)
        {
            int count=Account.MoveAllCurrency(deposit,materialsOnly,preview:true);
            var button=Button(left,y,width,label,()=>{
                int moved=Account.MoveAllCurrency(deposit,materialsOnly);
                if (moved==0) return;
                Sound.Play(Cue.Trade);
                Save();
                if (materialsOnly) Materials();
                else
                {
                    _message=$"{(deposit ? "Deposited" : "Withdrew")} {moved} stack{(moved==1 ? "" : "s")}";
                    Render();
                }
            },count>0);
            button.TooltipText=$"{count} eligible stacks. "+(materialsOnly ? "Excludes gold and dust." : "Includes gold, dust and crafting materials.");
            if (count>0) Ui.Primary(button);
        }
        Add(true,x,"Deposit All");
        Add(false,x+width+10,"Withdraw All");
    }

    private void CurrencyTab()
    {
        _vaultCells.Clear();
        void Balances(int x,Loadout bag,string heading,string accent)
        {
            Ui.Caption(_panel,x,88,564,heading,17,accent);
            for (int i=0;i<CurrencyNames.Length;i++)
            {
                int slot=i, count=bag.Currency(i);
                bool selected=i==_currencySlot;
                var cell=Button(x+i%3*191,122+i/3*86,182,"",()=>{
                    _currencySlot=slot;
                    _message="";
                    Render();
                },selected:selected);
                cell.Size=new(182,78);
                cell.TooltipText=$"{CurrencyNames[i]}  ·  {count:N0}";
                cell.AddChild(new TextureRect {
                    Position=new(12,12), Size=new(28,28), Texture=Art.Icon(CurrencyIcons[i]),
                    MouseFilter=Control.MouseFilterEnum.Ignore,TextureFilter=CanvasItem.TextureFilterEnum.Nearest });
                Ui.Caption(cell,12,45,158,CurrencyNames[i],16,selected ? Ui.Brass : Ui.Paper);
                Ui.Caption(cell,41,9,128,$"{count:N0}",count>=10000000 ? 17 : 22,
                    count==0 ? Ui.Muted : accent,HorizontalAlignment.Right);
            }
        }
        var pack=Account.Pack;
        var stash=Account.Stash;
        Balances(32,pack,Account.Hero.Name+"   /   Carried",Ui.Brass);
        Balances(660,stash,"Shared across characters",Ui.Jade);
        int held=pack.Currency(_currencySlot), stored=stash.Currency(_currencySlot);
        string name=CurrencyNames[_currencySlot];
        Ui.Rule(_panel,32,560,564);
        Ui.Rule(_panel,660,560,564);
        Text(32,573,"All currency and crafting materials",17,Ui.Brass);
        TransferAllButtons(32,607,277,false);
        Text(660,578,name,18,Ui.Brass);
        Text(929,578,"Quantity",17,Ui.Muted);
        int depositLimit=Math.Max(0,Math.Min(held,100000000-stored));
        int withdrawLimit=Math.Max(0,Math.Min(stored,100000000-held));
        var quantity=new SpinBox { Position=new(1026,570),Size=new(198,42),MinValue=1,
            MaxValue=Math.Max(1,Math.Max(depositLimit,withdrawLimit)),Value=1 };
        _panel.AddChild(quantity);
        void Move(bool deposit,int? all=null)
        {
            quantity.Apply();
            int n=all ?? (int)quantity.Value;
            if (!Account.MoveCurrency(_currencySlot,n,deposit)) return;
            Sound.Play(Cue.Trade);
            _message=$"{(deposit ? "Deposited" : "Withdrew")} {n:N0} {name}";
            Save();
            Render();
        }
        var put=Button(660,627,119,"Deposit",()=>Move(true),depositLimit>0);
        Button(785,627,153,"Deposit max",()=>Move(true,depositLimit),depositLimit>0).TooltipText="Deposit maximum";
        var take=Button(950,627,120,"Withdraw",()=>Move(false),withdrawLimit>0);
        Button(1076,627,148,"Withdraw max",()=>Move(false,withdrawLimit),withdrawLimit>0).TooltipText="Withdraw maximum";
        quantity.ValueChanged+=n=>{ put.Disabled=n>depositLimit; take.Disabled=n>withdrawLimit; };
    }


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
        var pick=new OptionButton { Position=new(660,79),Size=new(418,40),Modulate=new(VaultTab.Colors[tab.Ink]) };
        Art.Dress(pick);
        foreach (var entry in tabs) pick.AddItem(entry.Name);
        pick.Selected=_stashPage;
        pick.ItemSelected+=n=>{ _stashPage=(int)n; Render(); };
        _panel.AddChild(pick);
        Button(1088,79,136,"Edit Tab",EditVault);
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
        Clear(framed:false);
        _back=Resume;
        var pack=Account.Pack;
        var stash=Account.Stash;
        Ui.Window(_panel,766,544,.94f);
        Ui.PanelTitle(_panel,24,718,"Alchemist",Art.Glyph("orb"));
        TransferAllButtons(210,19,125,true);
        Ui.Caption(_panel,472,29,140,$"{pack.Gold:N0} gold",17,Ui.Brass,HorizontalAlignment.Right);
        Button(626,19,116,"Return",_back);

        Text(36,89,"MATERIAL",14,Ui.Muted);
        void Number(Control parent,int x,int y,string value,string tint) =>
            Ui.Caption(parent,x,y,96,value,15,tint,HorizontalAlignment.Right);
        Number(_panel,285,88,"PACK",Ui.Muted);
        Number(_panel,183,88,"VAULT",Ui.Muted);
        for (int i=0;i<Loadout.Materials.Length;i++)
        {
            int index=i;
            bool selected=i==_material;
            var row=Button(24,116+i*31,370,"",()=>{ _material=index; Materials(); },selected:selected);
            row.Size=new(370,30);
            if (!selected)
                row.AddThemeStyleboxOverride("normal",Art.Frame(i%2==0 ? "161f2c" : "101822","101822"));
            Ui.Caption(row,12,3,168,Loadout.Materials[i],16,selected ? Ui.Brass : Ui.Paper);
            Number(row,261,4,$"{pack.Stock(i):N0}",pack.Stock(i)>0 ? Ui.Paper : "83909e");
            Number(row,159,4,$"{stash.Stock(i):N0}",stash.Stock(i)>0 ? Ui.Jade : "83909e");
        }

        Ui.Surface(_panel,410,94,332,154);
        Text(426,105,Loadout.Materials[_material],19,Ui.Brass);
        Text(426,149,"Quantity",16,Ui.Muted);
        int held=pack.Stock(_material), stored=stash.Stock(_material);
        var amount=new SpinBox { Position=new(534,140),Size=new(192,38),MinValue=1,
            MaxValue=Math.Max(1,Math.Max(held,stored)),Value=1 };
        _panel.AddChild(amount);
        void Move(bool deposit)
        {
            amount.Apply();
            if (Account.MoveStock(_material,(int)amount.Value,deposit)) { Save(); Materials(); }
            else amount.Modulate=Colors.Salmon;
        }
        var deposit=Button(426,190,145,"Deposit",()=>Move(true),held>0);
        var withdraw=Button(581,190,145,"Withdraw",()=>Move(false),stored>0);
        deposit.TooltipText="Move from pack to shared vault";
        withdraw.TooltipText="Move from shared vault to pack";
        amount.ValueChanged+=value=>{
            deposit.Disabled=value>held;
            withdraw.Disabled=value>stored;
            amount.Modulate=Colors.White;
        };

        void Recipe(int y,string title,string cost,string verb,bool enabled,Action action)
        {
            Ui.Surface(_panel,410,y,332,122);
            Text(426,y+10,title,18,Ui.Paper);
            Text(426,y+38,cost,15,enabled ? Ui.Jade : Ui.Muted);
            var button=Button(426,y+66,300,verb,action,enabled);
            if (enabled) Ui.Primary(button);
        }
        Recipe(261,"Tempered Iron",$"5 Iron   ·   {pack.Iron:N0} in pack","Refine",pack.Iron>=5,()=>
            ConfirmRecipe("Refine Tempered Iron?","Use 5 Iron from your pack to make 1 Tempered Iron.",pack.Refine));
        bool ready=Account.Hero.Tonic;
        Recipe(396,"Restoration Tonic",ready ? "Equipped   ·   Triggers below 35% life" : "20 gold   ·   Restores 20% of max life",
            ready ? "Tonic ready" : "Brew",!ready && pack.Gold>=20,()=>
            ConfirmRecipe("Brew Restoration Tonic?","Spend 20 gold for one dose. Below 35% life in a dungeon, it automatically restores 20% of maximum life before healing penalties.",pack.Brew));
    }

    private void ConfirmRecipe(string title,string details,Func<bool> craft)
    {
        Clear(framed:false);
        _back=Materials;
        Ui.Window(_panel,520,224,.94f);
        Text(24,20,title,22,Ui.Brass);
        Ui.Rule(_panel,24,60,472);
        _panel.AddChild(new Label { Position=new(24,74),Size=new(472,80),Text=details,
            AutowrapMode=TextServer.AutowrapMode.WordSmart });
        Button(24,160,230,"Cancel",Materials);
        Ui.Primary(Button(266,160,230,"Confirm",()=>{ if (craft()) Save(); Materials(); }));
    }
}
