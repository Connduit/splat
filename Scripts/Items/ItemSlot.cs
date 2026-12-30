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
        var preview = new TextureRect { Texture=Art.Icon(Item==null ? Ui.CurrencyIcons[_stack] : Art.Glyph(Item.Definition.Id)),
            Size=new(40,40), Position=new(-20,-20), MouseFilter=MouseFilterEnum.Ignore };
        SetDragPreview(preview);
        return this;
    }

    private bool Drop(Variant data,bool preview)
    {
        if (data.VariantType!=Variant.Type.Object || data.AsGodotObject() is not ItemSlot from ||
            from==this || from.GetParent()!=GetParent() || _bag==null || from._bag is not {} source ||
            from.Current!=from.Item || Current!=Item || _bag.StackAt(_index)!=_stack) return false;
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

    public override Control _MakeCustomTooltip(string text)
    {
        if (Item is not { } current) return Ui.Tooltip(text);
        var row = new HBoxContainer { Theme = Ui.Theme, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation",Ui.Gap);
        void Card(Item item,string heading)
        {
            var panel = new PanelContainer();
            var frame = Art.Frame(Ui.Ink,LootView.Tint(item).ToHtml(false));
            frame.SetContentMarginAll(Ui.Gap);
            panel.AddThemeStyleboxOverride("panel",frame);
            row.AddChild(panel);
            var lines = new VBoxContainer();
            panel.AddChild(lines);
            void Line(string value,Color tint,int size)
            {
                var label = new Label { Text = value, Modulate = tint };
                if (ThemeDB.FallbackFont.GetStringSize(value,fontSize:size).X>340)
                {
                    label.CustomMinimumSize=new(340,0);
                    label.AutowrapMode=TextServer.AutowrapMode.WordSmart;
                }
                label.AddThemeFontSizeOverride("font_size",size);
                lines.AddChild(label);
            }
            Line(heading,new Color(Ui.Muted),13);
            string[] details = InventoryView.Describe(item,Gear).Split('\n');
            for (int i = 0; i < details.Length; i++)
            {
                var value = details[i];
                Color tint = i < 2 ? LootView.Tint(item) :
                    value.StartsWith("Requires Lv") && Gear != null && Gear.Level < item.Definition.RequiredLevel ||
                    value.StartsWith("Requires") && value.Contains("base") && !item.Definition.Meets(Gear?.Character) ||
                    value.StartsWith("Curse") ||
                    value.StartsWith("At risk") || value.Contains('−') ? Colors.Salmon :
                    value.StartsWith("Protected") || value.StartsWith("Implicit") || value.Contains('+') ? Colors.Aquamarine : Colors.White;
                Line(value,tint,i == 0 ? 19 : 14);
            }
        }
        Card(current,text);
        if (Gear != null)
            foreach (var slot in Enum.GetValues<GearSlot>())
                if (InventoryView.Fits(current,slot,Gear) && Gear.Worn(slot) is { } worn && worn != current)
                    Card(worn,"Equipped   •   "+slot);
        return row;
    }
}
