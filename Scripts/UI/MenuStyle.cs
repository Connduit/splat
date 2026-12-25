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

    internal static void SupportList(Control parent, Vector2 position, int width, int height,
        string query, Action<string> changed, Action<Control, Support> populate)
    {
        var search = new LineEdit
        {
            Name = "SupportSearch", PlaceholderText = "Search supports by name", ClearButtonEnabled = true,
            Position = position, Size = new(width, 34), Text = query
        };
        parent.AddChild(search);
        var scroll = new ScrollContainer
        {
            Position = position + new Vector2(0,38), Size = new(width,height-38),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        parent.AddChild(scroll);
        var rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(rows);
        foreach (var support in Enum.GetValues<Support>())
        {
            if (support == Support.None) continue;
            var row = new Control { Name = support.ToString(), CustomMinimumSize = new(0,42) };
            rows.AddChild(row);
            populate(row, support);
        }
        var empty = new Label { Text = "No matching supports" };
        rows.AddChild(empty);
        void Filter(string text)
        {
            changed(text);
            empty.Show();
            foreach (Control row in rows.GetChildren())
            {
                if (row == empty) continue;
                row.Visible = row.Name.ToString().Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);
                if (row.Visible) empty.Hide();
            }
            scroll.ScrollVertical = 0;
        }
        search.TextChanged += Filter;
        Filter(query);
    }
}
