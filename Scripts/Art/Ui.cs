using Godot;

public static class Ui
{
    public const string Ink = "0d121bfb", Slate = "18212c", Edge = "534638", Brass = "e7c181", Paper = "ede5d5", Muted = "b3bdc9", Jade = "88dac2";
    public const int Gap = 12, Body = 17, Small = 15, Heading = 24;
    public static bool Reduced;
    public static float Scale=1, Atmosphere=1;
    internal static readonly string[] ButtonStates=["focus","normal","hover","pressed","disabled"];
    internal static StyleBoxFlat ButtonFrame(string state,bool selected=false)=>state switch
    {
        "focus"=>Art.Frame("00000000",Brass),
        "hover"=>Art.Frame("304048","edba74"),
        "pressed"=>Art.Frame("49302e","ffd481"),
        "disabled"=>Art.Frame(selected ? "18332f" : "121925",selected ? "588578" : "35323a"),
        _=>Art.Frame(selected ? "493723" : Slate,selected ? Brass : "39434c")
    };
    public static readonly Theme Theme = Create();

    private static Theme Create()
    {
        var t = new Theme { DefaultFontSize = Body };
        t.SetColor("font_color","Label",new(Paper));
        t.SetColor("font_color","TooltipLabel",new(Paper));
        t.SetFontSize("font_size","TooltipLabel",Small);
        t.SetColor("font_color","LineEdit",new(Paper));
        t.SetColor("font_placeholder_color","LineEdit",new(Muted));
        t.SetColor("selection_color","LineEdit",new("34586a"));
        t.SetColor("caret_color","LineEdit",new(Brass));
        t.SetConstant("line_separation","RichTextLabel",4);
        t.SetConstant("h_separation","Button",8);
        var tip = Art.Frame("101721",Brass);
        tip.SetContentMarginAll(Gap);
        t.SetStylebox("panel","TooltipPanel",tip);
        foreach (string type in new[]{"Panel","PanelContainer","PopupPanel"})
            t.SetStylebox("panel",type,Art.Frame(Ink,Edge));
        var border = Art.Frame(Ink,Edge);
        border.ExpandMarginTop = 40;
        t.SetStylebox("embedded_border","Window",border);
        t.SetStylebox("embedded_unfocused_border","Window",border);
        t.SetConstant("title_height","Window",40);
        t.SetConstant("close_v_offset","Window",28);
        t.SetColor("title_color","Window",new(Brass));
        t.SetFontSize("title_font_size","Window",Heading);
        var dialog = Art.Frame(Slate,Edge);
        dialog.SetContentMarginAll(24);
        t.SetStylebox("panel","AcceptDialog",dialog);
        t.SetStylebox("normal","LineEdit",Art.Frame("0a1019",Edge));
        t.SetStylebox("focus","LineEdit",Art.Frame("121c27",Brass));
        t.SetStylebox("background","ProgressBar",Art.Frame(Ink,Edge));
        t.SetStylebox("fill","ProgressBar",Art.Frame("957043",Brass));
        foreach (string type in new[]{"VScrollBar","HScrollBar"})
        {
            t.SetStylebox("scroll",type,Art.Frame(Ink,Slate));
            foreach (string part in new[]{"grabber","grabber_highlight","grabber_pressed"})
                t.SetStylebox(part,type,Art.Frame(part=="grabber" ? Edge : Brass));
        }
        foreach (string type in new[]{"TabBar","TabContainer"})
        {
            t.SetStylebox("tab_selected",type,Art.Frame("463427",Brass));
            t.SetStylebox("tab_unselected",type,Art.Frame(Slate,Edge));
        }
        t.SetStylebox("panel","PopupMenu",Art.Frame(Ink,Edge));
        t.SetStylebox("hover","PopupMenu",Art.Frame("304048",Brass));
        foreach (string type in new[]{"Button","OptionButton","MenuButton","CheckButton"})
        {
            t.SetColor("font_color",type,new(Paper));
            t.SetColor("font_disabled_color",type,new(Muted));
            foreach (string state in ButtonStates) t.SetStylebox(state,type,ButtonFrame(state));
        }
        return t;
    }

    public static Control Tooltip(string text, bool talent=false,bool compact=false)
    {
        if (string.IsNullOrWhiteSpace(text)) return null!;
        var tip = new VBoxContainer { Theme=Theme };
        int width=compact ? 320 : 460;
        if (compact) tip.AddThemeConstantOverride("separation",1);
        var parts = text.Split('\n',System.StringSplitOptions.RemoveEmptyEntries);
        for (int i=0;i<parts.Length;i++)
        {
            string part = parts[i];
            bool warning = part.StartsWith("Need") || part.StartsWith("Locked") || part.StartsWith("Incompatible") || part.StartsWith("Unavailable") || part.StartsWith("Unlock skill") ||
                talent && i==parts.Length-1 && part!="Available";
            string tint = warning ? "ff9381" : i==0 ? Brass : talent || i==2 ? Jade : i==1 ? Paper : Muted;
            var line = new Label { Text=part, Modulate=new Color(tint) };
            int size = compact ? (i==0 ? 16 : 14) : i==0 ? 18 : Small;
            line.AddThemeFontSizeOverride("font_size",size);
            if (ThemeDB.FallbackFont.GetStringSize(part,fontSize:size).X>width)
            {
                line.CustomMinimumSize=new(width,0);
                line.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            }
            tip.AddChild(line);
        }
        return tip;
    }

    public static Panel Surface(Control parent,int x,int y,int width,int height,string edge = Edge)
    {
        var panel = new Panel { Position = new(x,y), Size = new(width,height), MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel",Art.Frame("151e29ed",edge));
        parent.AddChild(panel);
        return panel;
    }

    // Keep the same design coordinates for controls and their input hitboxes.
    public static void Window(ColorRect root, int width=1280, int height=720, float scale=.79f, bool left=false)
    {
        root.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        root.Color = Colors.Transparent;
        scale=Mathf.Min(.96f,scale*Scale);
        root.Size = new(width,height);
        root.Scale = Vector2.One*scale;
        root.Position = new(left ? 16 : (1280-width*scale)/2, (720-height*scale)/2);
        Frame(root,0,width,height);
    }

    private static void Frame(Control root,int x,int width,int height)
    {
        var frame = new Panel { Position=new(x,0), Size=new(width,height), MouseFilter=Control.MouseFilterEnum.Ignore };
        var style = Art.Frame("0c121dfb","95764a");
        style.ShadowSize = 10;
        style.ShadowColor = new Color("00000090");
        frame.AddThemeStyleboxOverride("panel",style);
        root.AddChild(frame);
        root.MoveChild(frame,0);
        frame.Draw+=()=>
        {
            frame.DrawRect(new(5,5,width-10,height-10),new Color("f0ca8520"),false);
            foreach (int dx in new[]{1,-1})
                foreach (int dy in new[]{1,-1})
                {
                    var p=new Vector2(dx==1 ? 5 : width-5,dy==1 ? 5 : height-5);
                    frame.DrawLine(p,p+new Vector2(dx*32,0),new Color(Brass),2);
                    frame.DrawLine(p,p+new Vector2(0,dy*16),new Color(Brass),2);
                }
        };
    }

    internal static void InventoryPair(ColorRect root,bool swapSides=false) =>
        Pair(root,640,scale:.84f,swapSides:swapSides);

    internal static void InventoryHeader(Control root,Loadout bag,int x)
    {
        var hero=bag.Character;
        PanelTitle(root,x,564,"Inventory",21,hero?.Class);
        if (hero!=null) Caption(root,x,91,400,hero.Name+"    ·    "+hero.Class.Name,16,Paper);
        Caption(root,x+408,91,156,$"{bag.Capacity-bag.Room}/{bag.Capacity} slots",15,Muted,HorizontalAlignment.Right);
    }

    // The right column keeps its local spacing as the two halves move to opposite edges.
    public static void Pair(ColorRect root,int split,int height=720,float scale=.8f,int rightStart=0,bool swapSides=false,int leftHeight=0,int rightHeight=0)
    {
        if (rightStart==0) rightStart=split;
        scale=Mathf.Min(.96f,scale*Scale);
        int width = Mathf.RoundToInt(1248/scale);
        root.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        root.Color = Colors.Transparent;
        root.Position = new(16,(720-height*scale)/2);
        root.Scale = Vector2.One*scale;
        root.Size = new(width,height);
        // Move each pane as a unit, keeping grid order and input coordinates intact.
        int leftOrigin=swapSides ? width-split : 0;
        int rightOrigin=swapSides ? 0 : width-1280+rightStart;
        foreach (Control child in root.GetChildren())
            child.Position += new Vector2(child.Position.X >= rightStart ? rightOrigin-rightStart : leftOrigin,0);
        Frame(root,leftOrigin,split,leftHeight==0 ? height : leftHeight);
        Frame(root,rightOrigin,1280-rightStart,rightHeight==0 ? height : rightHeight);
    }

    public static void Reveal(CanvasItem view)
    {
        if (Reduced) return;
        view.Modulate = new Color(1,1,1,.65f);
        view.CreateTween().SetPauseMode(Tween.TweenPauseMode.Process).TweenProperty(view,"modulate:a",1,.11);
    }

    public static void Slot(Button button,Item? item,bool selected,int empty = -1)
    {
        Art.Dress(button,selected,item != null ? Art.Icon(Art.Glyph(item.Definition.Id)) : empty >= 0 ? Art.Icon(empty) : null);
        var tint = item == null ? new Color(Muted) : LootView.Tint(item);
        button.AddThemeColorOverride("font_color",tint);
        if (!selected) button.AddThemeStyleboxOverride("normal",Art.Frame(item == null ? "101720" : Slate,
            item == null ? "303944" : tint.ToHtml(false)));
        if (item == null) button.AddThemeColorOverride("icon_normal_color",Colors.DimGray);
    }

    public static Label Caption(Control parent,int x,int y,int width,string text,int size=15,string color=Muted,
        HorizontalAlignment alignment=HorizontalAlignment.Left)
    {
        var label=new Label { Text=text,Position=new(x,y),Size=new(width,size+9),ClipText=true,
            HorizontalAlignment=alignment,MouseFilter=Control.MouseFilterEnum.Ignore,Modulate=new(color) };
        label.AddThemeFontSizeOverride("font_size",size);
        parent.AddChild(label);
        return label;
    }

    public static void Rule(Control parent,int x,int y,int width,string color="39414b") =>
        parent.AddChild(new ColorRect { Position=new(x,y),Size=new(width,1),Color=new(color),
            MouseFilter=Control.MouseFilterEnum.Ignore });

    public static void PanelTitle(Control parent,int x,int width,string title,int glyph,Calling? portrait=null)
    {
        var icon=Surface(parent,x,19,42,42,"846742");
        icon.AddChild(new TextureRect { Position=portrait==null ? new(5,5) : new(5,1),
            Size=portrait==null ? new(32,32) : new(32,40),
            Texture=portrait==null ? Art.Icon(glyph) : new AtlasTexture { Atlas=Art.Heroes,Region=Art.HeroFrame(portrait) },
            TextureFilter=CanvasItem.TextureFilterEnum.Nearest,MouseFilter=Control.MouseFilterEnum.Ignore });
        Caption(parent,x+56,22,width-56,title,24,Brass);
        Rule(parent,x,76,width,Edge);
        Rule(parent,x,76,42,Brass);
    }

    public static void Primary(Button button)
    {
        button.AddThemeStyleboxOverride("normal",Art.Frame("21403f","538880"));
        button.AddThemeStyleboxOverride("hover",Art.Frame("285451",Jade));
        button.AddThemeColorOverride("font_color",new(Jade));
    }

    internal const int PackColumns=10, PackSize=52, PackPitch=57;
    internal static readonly string[] CurrencyNames=["Gold","Dust",..Loadout.Materials];
    private static readonly int[] CurrencyIcons=[17,14,9,22,32,12,13,36,30,26,10,15,54,29,28];
    private static readonly Texture2D?[] OrbTextures=new Texture2D?[Smithing.Orbs.Length];

    internal static Texture2D CurrencyIcon(int slot)
    {
        if (slot<CurrencyIcons.Length) return Art.Icon(CurrencyIcons[slot]);
        int index=slot-CurrencyIcons.Length;
        if (OrbTextures[index] is {} cached) return cached;
        var (color,mark)=Smithing.Orbs[index].Action switch
        {
            Method.Roll=>("65caff","M5 12 Q12 4 19 12 Q12 20 5 12 M12 10 V14"),
            Method.Add=>("61dfab","M7 12 H17 M12 7 V17"),
            Method.Reforge=>("ffbc53","M12 5 L18 15 H6 Z M12 19 L6 9 H18 Z"),
            Method.Remove=>("ff746e","M7 12 H17"),
            _=>("bf8aff","M6 10 H17 L14 7 M18 14 H7 L10 17")
        };
        using var image=new Image();
        image.LoadSvgFromString($"""
            <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24">
              <defs><radialGradient id="gem" cx=".35" cy=".25" r=".75">
                <stop stop-color="#{color}"/><stop offset="1" stop-color="#171329"/>
              </radialGradient></defs>
              <circle cx="12" cy="12" r="10.5" fill="url(#gem)" stroke="#{color}"/>
              <path d="{mark}" stroke="#fff9db" fill="none" stroke-width="1.6" stroke-linejoin="round"/>
            </svg>
            """);
        return OrbTextures[index]=ImageTexture.CreateFromImage(image);
    }


    internal static void StackSlot(ItemSlot cell,int slot,int count,bool selected=false)
    {
        PackSlot(cell,selected);
        int width=(int)cell.Size.X;
        cell.TooltipText=$"{CurrencyNames[slot]}   ·   {count:N0}";
        int iconSize=Mathf.Min(24,width-25);
        cell.AddChild(new TextureRect { Position=new((width-iconSize)/2,3), Size=new(iconSize,iconSize),
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            Texture=CurrencyIcon(slot), TextureFilter=CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter=Control.MouseFilterEnum.Ignore,Modulate=new Color(1,1,1,count>0 ? 1 : .38f) });
        string amount=count switch {
            >=10000000 => $"{count/1000000}M",
            >=1000000 => $"{count/100000/10m:0.#}M",
            >=10000 => $"{count/1000}k",
            _ => count.ToString()
        };
        Caption(cell,1,(int)cell.Size.Y-22,width-2,amount,14,
            count==0 ? Muted : slot==0 ? Brass : Jade,HorizontalAlignment.Center);
    }

    // The slot owns input. Its art, level, state and sockets share the same local coordinates.
    public static void PackSlot(ItemSlot cell,bool selected,bool risk=false)
    {
        var item=cell.Item;
        cell.Text="";
        cell.Icon=null;
        var tint=item==null ? new Color("343e49") : LootView.Tint(item);
        var fill=new Color("101722");
        if (item!=null) fill=fill.Lerp(tint,.10f);
        var frame=Art.Frame(selected ? "403324" : fill.ToHtml(false),
            selected ? Brass : item==null ? "283341" : tint.Darkened(.45f).ToHtml(false));
        if (selected) frame.SetBorderWidthAll(2);
        cell.AddThemeStyleboxOverride("normal",frame);
        cell.AddThemeStyleboxOverride("hover",Art.Frame("2b3844",Brass));
        if (item==null) return;
        var art=new Control { MouseFilter=Control.MouseFilterEnum.Ignore,TextureFilter=CanvasItem.TextureFilterEnum.Nearest };
        cell.AddChild(art);
        art.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        art.Draw+=()=>
        {
            float w=art.Size.X, h=art.Size.Y;
            var center=new Vector2(Mathf.Round(w/2),Mathf.Round(h/2)-1);
            art.DrawCircle(center,17,new Color(tint,.07f));
            art.DrawTextureRect(Art.Icon(Art.Glyph(item.Definition.Id)),new(center-new Vector2(13,13),new(26,26)),false);
            // One to six engraved marks remain distinguishable in monochrome.
            int marks=1+(int)item.Quality;
            for (int i=0;i<marks;i++)
                art.DrawRect(new(w/2-marks*3+6*i+1,h-5,4,2),tint);
            art.DrawString(ThemeDB.FallbackFont,new(3,13),item.Level.ToString(),fontSize:11,modulate:tint);
            string badge=risk ? "!" : item.Locked ? "L" : item.Favorite ? "★" : item.Mark?.Set!=null ? "S" :
                item.Kind=="Curse" ? "†" : item.Kind!="" ? "◆" : "";
            art.DrawString(ThemeDB.FallbackFont,new(w-15,13),badge,HorizontalAlignment.Center,14,12,
                risk || item.Kind=="Curse" ? Colors.Salmon : new(Brass));
            for (int i=0;i<item.Sockets;i++)
            {
                var p=new Vector2(w-6-8*(i/3),h-11-(i%3)*9);
                art.DrawCircle(p,3.5f,new(Edge));
                art.DrawCircle(p,3,i<item.Runes.Length ? new(Jade) : new(Ink));
            }
        };
    }

    public static Label Inspection(Control parent,int x,int y,int width,Item? selected,string hint)
    {
        var label=Caption(parent,x,y,width,hint,15);
        Inspect(label,selected,hint);
        return label;
    }

    private static void Inspect(Label label,Item? item,string hint)
    {
        string state=item is { Locked:true } ? "    ·    Locked" : item is { Favorite:true } ? "    ·    Favorite" : "";
        label.Text=item==null ? hint : $"{item.Name}    ·    {item.Quality} {item.Kind}    ·    Lv. {item.Level}{state}";
        label.Modulate=item==null ? new(Muted) : LootView.Tint(item);
    }

    public static void Track(ItemSlot cell,Label line,Item? selected,string hint)
    {
        if (cell.Item==null) return;
        cell.MouseEntered+=()=>Inspect(line,cell.Item,hint);
        cell.MouseExited+=()=>Inspect(line,selected,hint);
    }
}
