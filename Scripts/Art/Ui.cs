using Godot;

public static class Ui
{
    public const string Ink = "0d121bfb", Slate = "18212c", Edge = "534638", Brass = "e7c181", Paper = "ede5d5", Muted = "b3bdc9", Jade = "88dac2";
    public const int Gap = 12, Body = 17, Small = 15, Heading = 24;
    public static bool Reduced;
    public static float Scale=1, Atmosphere=1;
    public static readonly Theme Theme = Create();

    private static Theme Create()
    {
        var t = new Theme { DefaultFontSize = Body };
        t.SetColor("font_color","Label",new(Paper));
        t.SetColor("font_color","TooltipLabel",new(Paper));
        t.SetFontSize("font_size","TooltipLabel",Small);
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
        return t;
    }

    public static Control Tooltip(string text, bool talent=false)
    {
        if (string.IsNullOrWhiteSpace(text)) return null!;
        var tip = new VBoxContainer { Theme=Theme };
        var parts = text.Split('\n',System.StringSplitOptions.RemoveEmptyEntries);
        for (int i=0;i<parts.Length;i++)
        {
            string part = parts[i];
            bool warning = part.StartsWith("Need") || part.StartsWith("Locked") ||
                talent && i==parts.Length-1 && part!="Available";
            string tint = warning ? "ff9381" : i==0 ? Brass : talent || i==2 ? Jade : i==1 ? Paper : Muted;
            var line = new Label { Text=part, Modulate=new Color(tint) };
            int size = i==0 ? 18 : Small;
            line.AddThemeFontSizeOverride("font_size",size);
            if (ThemeDB.FallbackFont.GetStringSize(part,fontSize:size).X>460)
            {
                line.CustomMinimumSize=new(460,0);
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
    }

    // The right column keeps its local spacing as the two halves move to opposite edges.
    public static void Pair(ColorRect root,int split,int height=720,float scale=.8f,int rightStart=0)
    {
        if (rightStart==0) rightStart=split;
        scale=Mathf.Min(.96f,scale*Scale);
        int width = Mathf.RoundToInt(1248/scale);
        root.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        root.Color = Colors.Transparent;
        root.Position = new(16,(720-height*scale)/2);
        root.Scale = Vector2.One*scale;
        root.Size = new(width,height);
        foreach (Control child in root.GetChildren())
            if (child.Position.X >= rightStart) child.Position += new Vector2(width-1280,0);
        Frame(root,0,split,height);
        Frame(root,width-1280+rightStart,1280-rightStart,height);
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
}
