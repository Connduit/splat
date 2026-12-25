using Godot;
using System;
using System.Linq;
using static MenuStyle;

internal static class SupportGrid
{
    internal static void Populate(Control parent, Vector2 position, int width, int height,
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
        var rows = new GridContainer { Columns = width / 64 };
        rows.AddThemeConstantOverride("h_separation", 6);
        rows.AddThemeConstantOverride("v_separation", 6);
        scroll.AddChild(rows);
        foreach (var support in Enum.GetValues<Support>())
        {
            if (support == Support.None) continue;
            var row = new Control { Name = support.ToString(), CustomMinimumSize = new(58,58) };
            rows.AddChild(row);
            populate(row, support);
        }
        var empty = new Label { Text = "No matching supports" };
        empty.Position = position + new Vector2(0,46);
        parent.AddChild(empty);
        void Filter(string text)
        {
            changed(text);
            empty.Show();
            foreach (Control row in rows.GetChildren())
            {
                row.Visible = row.Name.ToString().Contains(text.Trim().Replace(" ", ""), StringComparison.OrdinalIgnoreCase) ||
                    (row.Name == nameof(Support.GreaterMultipleProjectiles) && text.Trim().Equals("GMP", StringComparison.OrdinalIgnoreCase));
                if (row.Visible) empty.Hide();
            }
            scroll.ScrollVertical = 0;
        }
        search.TextChanged += Filter;
        Filter(query);
    }

    internal static Color Tint(Support support) => new(support switch
    {
        Support.Thrift or Support.Siphon => "62d3ff",
        Support.Haste or Support.Ambush => "75f3bb",
        Support.Rime or Support.Shatter => "b0eaff",
        Support.Cull or Support.Drain => "ff8195",
        Support.Focus => "cea0ff",
        Support.Fork => "ffad70",
        Support.Chain => "74dfff",
        Support.GreaterMultipleProjectiles => "adf780",
        _ => "ffc472"
    });

    internal static Button Icon(Control parent, string prefix, Support support, int count,
        Action pressed, Gem? shown = null, bool selected = false)
    {
        var button = ActionButton(parent, prefix + support, 0, 0, 58, pressed, selected);
        button.Text = "";
        button.Size = new(58,58);
        var compatible = Enum.GetValues<Skill>().Where(s => SkillBook.Compatible(s, support)).ToArray();
        string skills = compatible.Length == Enum.GetValues<Skill>().Length ? "all active skills" :
            string.Join(", ", compatible.Select(s => SkillBook.Info(s).Name));
        string progress = shown == null ? "Lv 1" : shown.Progress;
        button.AccessibilityName = SkillBook.SupportName(support);
        button.TooltipText = $"{SkillBook.SupportName(support)}   ·   {SkillBook.Price(support)} gold   ·   {progress}\n" +
            $"{SkillBook.Description(support, shown?.Level ?? 1)}\nSupports {skills}";
        button.Draw += () =>
        {
            Color tint = Tint(support);
            if (button.Disabled) tint = tint.Darkened(.38f);
            var center = new Vector2(29,27);
            button.DrawCircle(center, 22, new Color("0e101b"));
            button.DrawCircle(center, 20, tint, false, 1.5f, true);
            button.DrawCircle(center, 17, new Color(tint,.15f));
            button.DrawSetTransform(center);
            DrawGlyph(button, support, tint);
            button.DrawSetTransform(Vector2.Zero);
            if (count > 0)
            {
                button.DrawRect(new(31,39,25,17), new Color("100e18"));
                button.DrawString(ThemeDB.FallbackFont,new(31,52),count.ToString(),HorizontalAlignment.Center,25,13,Colors.White);
            }
        };
        return button;
    }

    internal static void DrawGlyph(CanvasItem canvas, Support support, Color tint)
    {
        void Stroke(params Vector2[] points) => canvas.DrawPolyline(points,tint,2.6f,true);
        switch (support)
        {
            case Support.Fork:
                Stroke(new(0,14),new(0,1),new(-11,-11));
                Stroke(new(0,1),new(11,-11));
                Stroke(new(-11,-4),new(-11,-11),new(-4,-11));
                Stroke(new(11,-4),new(11,-11),new(4,-11));
                break;
            case Support.Chain:
                Stroke(new(-12,9),new(0,-10),new(12,9));
                foreach (var point in new Vector2[] { new(-12,9), new(0,-10), new(12,9) })
                    canvas.DrawCircle(point, 4, tint);
                break;
            case Support.GreaterMultipleProjectiles:
                for (int i = -2; i <= 2; i++)
                {
                    var ray = Vector2.Up.Rotated(i * .39f);
                    Stroke(new Vector2(0,9) + ray*6, new Vector2(0,9) + ray*23);
                }
                break;
            case Support.Thrift:
                Stroke(new(0,-14),new(9,3),new(6,10),new(0,13),new(-6,10),new(-9,3),new(0,-14));
                Stroke(new(-4,4),new(4,4));
                break;
            case Support.Haste:
                for (int x = -10; x <= 0; x += 10) Stroke(new(x,-10),new(x+9,0),new(x,10));
                break;
            case Support.Empower:
                Stroke(new(-11,0),new(0,-12),new(11,0));
                Stroke(new(0,-11),new(0,13));
                Stroke(new(-7,7),new(7,7));
                break;
            case Support.Rime:
                for (int i = 0; i < 6; i++)
                {
                    var ray = Vector2.Up.Rotated(i * Mathf.Tau / 6);
                    Stroke(Vector2.Zero, ray*15);
                    Stroke(ray*11 + ray.Orthogonal()*4,ray*7,ray*11 - ray.Orthogonal()*4);
                }
                break;
            case Support.Drain:
                Stroke(new(0,12),new(-12,-2),new(-9,-10),new(-4,-10),new(0,-5),new(4,-10),new(9,-10),new(12,-2),new(0,12));
                break;
            case Support.Cull:
                Stroke(new(-10,-10),new(10,10));
                Stroke(new(-10,10),new(10,-10));
                Stroke(new(-12,-4),new(-10,-10),new(-4,-12));
                Stroke(new(4,-12),new(10,-10),new(12,-4));
                break;
            case Support.Focus:
                canvas.DrawCircle(Vector2.Zero,10,tint,false,2,true);
                canvas.DrawCircle(Vector2.Zero,4,tint);
                break;
            case Support.Ambush:
                Stroke(new(-15,0),new(0,-9),new(15,0),new(0,9),new(-15,0));
                Stroke(new(0,-5),new(0,5));
                break;
            case Support.Shatter:
                Stroke(new(6,-14),new(-9,2),new(2,2),new(-5,14),new(10,-3),new(-1,-3),new(6,-14));
                break;
            case Support.Siphon:
                for (int i = 0; i < 24; i++)
                    Stroke(Vector2.Right.Rotated(i*.44f)*i*.6f,Vector2.Right.Rotated((i+1)*.44f)*(i+1)*.6f);
                break;
            case Support.Slayer:
                Stroke(new(-13,-7),new(-8,8),new(8,8),new(13,-7),new(5,0),new(0,-12),new(-5,0),new(-13,-7));
                break;
        }
    }
}
