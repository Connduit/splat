using Godot;
using System;

internal static class MenuStyle
{
    internal static StyleBoxFlat Frame(string fill, string edge)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(edge) };
        box.SetBorderWidthAll(1);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        return box;
    }

    internal static Button ActionButton(Control parent, string title, int x, int y, int width,
        Action? action, bool primary = false)
    {
        var button = new Button { Name = title.Replace(" ", ""), Text = title, Position = new(x,y) };
        button.AddThemeStyleboxOverride("normal", primary ? Frame("753328","d49560") : Frame("211d27","70513d"));
        button.AddThemeStyleboxOverride("hover", Frame("473039","deb176"));
        button.AddThemeStyleboxOverride("pressed", Frame("684031","ffc87e"));
        button.AddThemeStyleboxOverride("hover_pressed", Frame("684031","ffc87e"));
        button.AddThemeStyleboxOverride("focus", Frame("00000000","ffdb9c"));
        button.Size = new(width,52);
        if (action != null) button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    internal static void ShortcutButton(Control parent, string title, Command action, int x, int y, int width, Action pressed)
    {
        var button = ActionButton(parent, "Open" + title, x, y, width, pressed);
        button.ClipText = true;
        void Update() => button.Text = $"{title}   [{Keybinds.Label(action)}]";
        button.VisibilityChanged += Update;
        Update();
    }

    internal static Control CurrencyIcon(Control parent, Currency kind, int x, int y)
    {
        var icon = new Control
        {
            Name = kind + "Icon", Position = new(x,y), Size = new(40,40),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(icon);
        icon.Draw += () =>
        {
            Color dark = new("241728"), shine = new("fff2c4");
            switch (kind)
            {
                case Currency.Gold:
                    for (int row = 0; row < 3; row++)
                    {
                        Vector2 center = new(17 + row * 3, 25 - row * 5);
                        icon.DrawCircle(center, 13, new Color("95451c"));
                        icon.DrawCircle(center, 11, new Color("f5b837"));
                        icon.DrawCircle(center, 8, shine, false, 1.5f, true);
                    }
                    icon.DrawColoredPolygon([new(23,9),new(27,15),new(23,21),new(19,15)], new Color("ad5c19"));
                    return;
                case Currency.Iron:
                    icon.DrawColoredPolygon([new(2,22),new(8,13),new(28,7),new(38,16),new(37,24),new(13,33),new(2,29)], new Color("607188"));
                    icon.DrawColoredPolygon([new(8,13),new(28,7),new(34,12),new(13,19)], new Color("e1eff7"));
                    icon.DrawColoredPolygon([new(13,19),new(34,12),new(38,20),new(14,28)], new Color("93a8b8"));
                    return;
                case Currency.Dust:
                    icon.DrawColoredPolygon([new(2,32),new(10,20),new(22,14),new(37,31),new(21,35)], new Color("945ec9"));
                    for (int i = 0; i < 17; i++) icon.DrawCircle(new(7 + i*11%27, 22 + i*7%11), 1.5f, new Color("e1b3fb"));
                    foreach (Vector2 p in new Vector2[] { new(10,12), new(21,6), new(31,15) })
                    {
                        icon.DrawLine(p-Vector2.Up*4, p+Vector2.Up*4, shine, 2);
                        icon.DrawLine(p-Vector2.Right*3, p+Vector2.Right*3, shine, 2);
                    }
                    return;
                case Currency.AlterationShard:
                case Currency.ChaosShard:
                    Color shard = new(kind == Currency.AlterationShard ? "63e9b6" : "ff655f");
                    icon.DrawColoredPolygon([new(8,25),new(29,3),new(26,29),new(14,37)], shard.Darkened(.4f));
                    icon.DrawColoredPolygon([new(8,25),new(29,3),new(17,25)], shard);
                    icon.DrawColoredPolygon([new(17,25),new(29,3),new(26,29)], shard.Lightened(.45f));
                    icon.DrawLine(new(8,25),new(26,29),shine,1.5f);
                    return;
                case Currency.Scroll:
                    icon.DrawRect(new(9,6,22,27), new Color("e7c48c"));
                    foreach (int h in new[] { 6, 33 }) icon.DrawLine(new(6,h), new(34,h), new Color("b67f49"), 5);
                    for (int h = 12; h < 22; h+=4) icon.DrawLine(new(13,h), new(25,h), dark);
                    icon.DrawCircle(new(25,25), 6, new Color("a42836"));
                    icon.DrawCircle(new(25,25), 3, shine, false, 1);
                    return;
            }
            Color tint = new(kind switch
            {
                Currency.Transmutation => "6dbce5", Currency.Alteration => "63e9b6",
                Currency.Alchemy => "ffbe50", Currency.Regal => "c994fa", _ => "ff655f"
            });
            Vector2 middle = new(20,20);
            icon.DrawCircle(middle, 18, dark);
            icon.DrawCircle(middle, 16, tint, false, 2, true);
            icon.DrawCircle(middle, 13, new Color(tint, .3f));
            int sides = 3 + (int)kind - (int)Currency.Transmutation;
            for (int i = 0; i < sides; i++)
            {
                Vector2 point = middle + Vector2.Up.Rotated(Mathf.Tau*i/sides)*10;
                icon.DrawLine(middle, point, tint, 2, true);
                icon.DrawCircle(point, 2, shine);
            }
            icon.DrawCircle(middle, 4, shine);
        };
        return icon;
    }
}
