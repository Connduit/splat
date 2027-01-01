using Godot;
using System;

public partial class ItemSlot : Button
{
    public Item? Item { get; init; }
    public Loadout? Gear { get; init; }

    public Action? QuickAction { get; set; }
    private bool _doubleClick;

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
            _doubleClick = mouse.DoubleClick;
    }

    public Action ClickAction(Action single)
    {
        var action = _doubleClick ? QuickAction ?? single : single;
        _doubleClick = false;
        return action;
    }

    internal bool SecureTarget { get; set; }
    private Loadout? _bag;
    private int _index;
    private int _stack=-1;
    private GearSlot? _worn;
    private Action? _changed;

    public void EnableDrag(Loadout bag,Action changed,int index=-1,GearSlot? worn=null)
    {
        _bag=bag;
        _index=index;
        _stack=bag.StackAt(index);
        _worn=worn;
        _changed=changed;
    }

    private Item? Current => _worn is {} slot ? _bag?.Worn(slot) : _bag?.At(_index);

    public override Variant _GetDragData(Vector2 atPosition)
    {
        if (_bag==null || Current!=Item || (Item==null && (_stack<0 || _bag.StackAt(_index)!=_stack))) return default;
        var preview = new TextureRect { Texture=Item==null ? Ui.CurrencyIcon(_stack) : Art.Icon(Art.Glyph(Item.Definition.Id)),
            Size=new(40,40), Position=new(-20,-20), MouseFilter=MouseFilterEnum.Ignore };
        SetDragPreview(preview);
        return this;
    }

    private bool Drop(Variant data,bool preview)
    {
        if (data.VariantType!=Variant.Type.Object || data.AsGodotObject() is not ItemSlot from ||
            from==this || from.GetParent()!=GetParent() || _bag==null || from._bag is not {} source ||
            from.Current!=from.Item || Current!=Item || _bag.StackAt(_index)!=_stack) return false;
        if (SecureTarget)
            return source==_bag && from._worn==null && (preview ? source.CanProtect(from._index) : source.Protect(from._index));
        if (from.Item==null)
            return from._stack>=0 && source==_bag && _worn==null && source.StackAt(from._index)==from._stack &&
                (preview || source.Move(from._index,_index));
        if (_stack>=0 && (source!=_bag || from._worn!=null)) return false;
        if (source!=_bag)
        {
            if (from._worn!=null || _worn!=null || from.Item.Starter || Item?.Starter==true) return false;
            return preview || source.Transfer(from._index,_bag,_index);
        }
        if (_worn is {} target)
            return from._worn is {} worn ? source.SwapWorn(worn,target,preview) : source.Equip(from._index,target,preview);
        if (from._worn is {} equipped) return source.UnequipTo(equipped,_index,preview);
        return preview || source.Move(from._index,_index);
    }

    public override bool _CanDropData(Vector2 atPosition,Variant data) => Drop(data,true);

    public override void _DropData(Vector2 atPosition,Variant data)
    {
        if (Drop(data,false)) _changed?.Invoke();
    }

    private CanvasLayer? _hoverLayer;
    private Control? _cards;
    private double _hoverDelay;
    private bool _expanded;
    private string _heading="";

    public override void _Ready()
    {
        SetProcess(false);
        SetProcessInput(false);
        if (Item==null) return;
        // Keep the native tooltip timer off for gear. Only the live hover layer draws it.
        _heading=TooltipText;
        TooltipText="";
        MouseEntered+=()=>{
            _hoverDelay=.28;
            SetProcess(true);
            SetProcessInput(true);
        };
        MouseExited+=EndInspect;
        VisibilityChanged+=()=>{ if (!IsVisibleInTree()) EndInspect(); };
    }

    // Gear comparisons need to resize while the pointer is stationary.
    public override string _GetTooltip(Vector2 atPosition) => Item==null ? TooltipText : "";

    private void EndInspect()
    {
        SetProcess(false);
        SetProcessInput(false);
        _hoverLayer?.Hide();
        _hoverLayer?.QueueFree();
        _hoverLayer=null;
        _cards=null;
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Keycode:Key.Tab or Key.Shift } key || GetViewport().GuiGetHoveredControl()!=this) return;
        if (key.Keycode==Key.Tab) GetViewport().SetInputAsHandled();
        _hoverDelay=0;
        if (!key.Echo) ShowCards(key.Pressed || Input.IsKeyPressed(key.Keycode==Key.Tab ? Key.Shift : Key.Tab));
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GuiIsDragging()) { EndInspect(); return; }
        bool expanded=Input.IsKeyPressed(Key.Tab) || Input.IsKeyPressed(Key.Shift);
        _hoverDelay-=delta;
        if (_hoverDelay>0 && !expanded) return;
        if (_cards==null || expanded!=_expanded) ShowCards(expanded);
        if (_cards==null) return;
        var bounds=GetViewportRect().Size-Vector2.One*16;
        var size=_cards.GetCombinedMinimumSize().Max(Vector2.One);
        _cards.Size=size;
        float scale=Mathf.Min(1,Mathf.Min(bounds.X/size.X,bounds.Y/size.Y));
        _cards.Scale=Vector2.One*scale;
        var cursor=GetViewport().GetMousePosition();
        var pos=cursor+new Vector2(16,18);
        if (pos.X+size.X*scale>bounds.X) pos.X=cursor.X-size.X*scale-16;
        _cards.Position=pos.Clamp(Vector2.One*8,bounds-size*scale+Vector2.One*8);
    }

    private void ShowCards(bool expanded)
    {
        if (Item==null) return;
        _expanded=expanded;
        if (_hoverLayer==null)
        {
            _hoverLayer=new CanvasLayer { Layer=60 };
            AddChild(_hoverLayer);
        }
        _cards?.Hide();
        _cards?.QueueFree();
        _cards=GearCards(Item,_heading,expanded);
        _hoverLayer.AddChild(_cards);
    }

    public override Control _MakeCustomTooltip(string text) =>
        Ui.Tooltip(text,compact:SkillTip);

    internal bool SkillTip { get; set; }

    private Control GearCards(Item current,string text,bool expanded)
    {
        var row = new HBoxContainer { Theme = Ui.Theme, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation",Ui.Gap);
        void Card(Item item,string heading)
        {
            var panel = new PanelContainer { MouseFilter=MouseFilterEnum.Ignore };
            var frame = Art.Frame(Ui.Ink,LootView.Tint(item).ToHtml(false));
            frame.SetContentMarginAll(Ui.Gap);
            panel.AddThemeStyleboxOverride("panel",frame);
            row.AddChild(panel);
            var lines = new VBoxContainer { MouseFilter=MouseFilterEnum.Ignore };
            lines.AddThemeConstantOverride("separation",1);
            panel.AddChild(lines);
            void Line(string value,Color tint,int size)
            {
                var label = new Label { Text = value, Modulate = tint, MouseFilter=MouseFilterEnum.Ignore };
                if (ThemeDB.FallbackFont.GetStringSize(value,fontSize:size).X>340)
                {
                    label.CustomMinimumSize=new(340,0);
                    label.AutowrapMode=TextServer.AutowrapMode.WordSmart;
                }
                label.AddThemeFontSizeOverride("font_size",size);
                lines.AddChild(label);
            }
            Line(heading,new Color(Ui.Muted),13);
            string[] details = InventoryView.Describe(item,Gear,expanded).Split('\n');
            for (int i = 0; i < details.Length; i++)
            {
                var value = details[i];
                Color tint = i < 2 ? LootView.Tint(item) :
                    value.StartsWith("Requires Lv") && Gear != null && Gear.Level < item.Definition.RequiredLevel ||
                    value.StartsWith("Requires") && value.Contains("base") && !item.Definition.Meets(Gear?.Character) ||
                    value.StartsWith("Curse") || value.Contains("inactive, Rage capped") ||
                    value.StartsWith("At risk") || value.Contains('−') ? Colors.Salmon :
                    value.StartsWith("Skill sockets") || value.StartsWith("Protected") || value.StartsWith("Implicit") || value.Contains('+') ? Colors.Aquamarine : Colors.White;
                bool detail=value.StartsWith("  ");
                Line(value,detail ? new Color(Ui.Brass) : tint,detail ? 13 : i == 0 ? 18 : 14);
            }
            if (item==current && !expanded) Line("Hold Shift or Tab for details",new Color(Ui.Muted),13);
        }
        Card(current,text);
        if (!expanded && Gear != null)
            foreach (var slot in Enum.GetValues<GearSlot>())
                if (InventoryView.Fits(current,slot,Gear) && Gear.Worn(slot) is { } worn && worn != current)
                    Card(worn,"Equipped   •   "+slot);
        return row;
    }

    internal void EnableOrb(Control panel,Loadout pack,int stack,Action<string> applied)
    {
        var orb=Array.Find(Smithing.Orbs,o=>o.Tier+2==stack);
        if (orb==null || pack.InDungeon) return;
        string effect=orb.Action switch {
            Method.Roll=>"Reroll a random variable value",
            Method.Replace=>"Randomly replace all explicit modifiers",
            Method.Add=>"Add a random affix",
            Method.Remove=>"Remove a random affix",
            _=>"Reroll every affix"
        };
        TooltipText+=$"\n{effect}\nRight-click, then left-click gear to apply immediately.";
        GuiInput+=input=>{
            if (input is not InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Right }) return;
            AcceptEvent();
            if (pack.OrbCount(orb)==0) return;
            var cursor=new OrbCursor { MouseFilter=MouseFilterEnum.Ignore, ZIndex=50 };
            panel.AddChild(cursor);
            cursor.Start(pack,orb,effect,applied);
        };
    }

    private partial class OrbCursor : Control
    {
        private Loadout _pack=null!;
        private ForgeOrb _orb=null!;
        private Action<string> _applied=null!;
        private Label _hint=null!;

        internal void Start(Loadout pack,ForgeOrb orb,string effect,Action<string> applied)
        {
            _pack=pack;
            _orb=orb;
            _applied=applied;
            AddChild(new TextureRect { Texture=Ui.CurrencyIcon(orb.Tier+2),MouseFilter=MouseFilterEnum.Ignore });
            var border=Art.Frame(Ui.Ink,Ui.Brass);
            _hint=Ui.Caption(this,28,0,420,orb.Name+"   ·   "+effect,14,Ui.Paper);
            _hint.AddThemeStyleboxOverride("normal",border);
            Follow();
        }

        private void Follow()
        {
            var parent=(Control)GetParent();
            Position=parent.GetLocalMousePosition()+new Vector2(14,12);
            _hint.Position=new(Position.X+460>parent.Size.X ? -455 : 28,0);
        }

        public override void _Input(InputEvent input)
        {
            if (!IsVisibleInTree() || IsQueuedForDeletion()) return;
            if (input is InputEventMouseMotion) { Follow(); return; }
            if (input is InputEventKey { Pressed:true,Keycode:Key.Escape } ||
                input is InputEventMouseButton { Pressed:true,ButtonIndex:MouseButton.Right })
            {
                GetViewport().SetInputAsHandled();
                QueueFree();
                return;
            }
            if (input is not InputEventMouseButton { Pressed:true,ButtonIndex:MouseButton.Left }) return;
            GetViewport().SetInputAsHandled();
            if (GetViewport().GuiGetHoveredControl() is not ItemSlot { _bag:{} bag, _index:>=0, Item:{} item } cell ||
                cell.GetParent()!=GetParent())
            {
                _hint.Text="Choose unequipped gear. Right-click to cancel.";
                return;
            }
            var issue=_pack.ApplyOrb(_orb,bag,cell._index,item);
            if (issue!=null) { _hint.Text=issue; return; }
            Sound.Play(Cue.Forge);
            QueueFree();
            _applied(_orb.Name+" applied to "+item.Name);
        }
    }
}
