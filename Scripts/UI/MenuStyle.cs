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
}
