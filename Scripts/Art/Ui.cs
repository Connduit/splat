using Godot;

public static class Ui
{
    public const string Ink = "0d121bfb", Slate = "18212c", Edge = "534638", Brass = "e7c181", Paper = "ede5d5", Muted = "b3bdc9", Jade = "88dac2";
    public const int Gap = 12, Body = 17, Small = 15, Heading = 24;
    public static bool Reduced;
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
        t.SetStylebox("normal","LineEdit",Art.Frame("0a1019",Edge));
        t.SetStylebox("focus","LineEdit",Art.Frame("121c27",Brass));
        t.SetColor("font_color","LineEdit",new(Paper));
        t.SetColor("font_placeholder_color","LineEdit",new(Muted));
        t.SetConstant("h_separation","GridContainer",Gap);
        t.SetConstant("v_separation","GridContainer",Gap);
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
        t.SetConstant("separation","HBoxContainer",Gap);
        t.SetConstant("separation","VBoxContainer",Gap);
        return t;
    }

    public static Panel Surface(Control parent,int x,int y,int width,int height,string edge = Edge)
    {
        var panel = new Panel { Position = new(x,y), Size = new(width,height), MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel",Art.Frame("151e29ed",edge));
        parent.AddChild(panel);
        return panel;
    }

    // Keep the input blocker full size while scaling the authored canvas as one unit.
    public static void LayoutDialog(ColorRect overlay, Panel content, bool inWorld)
    {
        float scale = inWorld ? .925f : 1f;
        overlay.Color = inWorld ? new Color("080c16b8") : new Color(Ink);
        content.Size = overlay.Size;
        content.Scale = Vector2.One * scale;
        content.Position = (overlay.Size - content.Size * scale) / 2;
        content.ClipContents = true;
        content.AddThemeStyleboxOverride("panel",Art.Frame(Ink,inWorld ? "806b50" : Ink));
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
        if (button.Text.Length == 0) button.IconAlignment = HorizontalAlignment.Center;
        var tint = item == null ? new Color(Muted) : LootView.Tint(item);
        button.AddThemeColorOverride("font_color",tint);
        if (!selected) button.AddThemeStyleboxOverride("normal",Art.Frame(item == null ? "101720" : Slate,
            item == null ? "303944" : tint.ToHtml(false)));
        if (item == null) button.AddThemeColorOverride("icon_normal_color",Colors.DimGray);
    }
}
