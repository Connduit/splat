using Godot;

public partial class GameHud : Control
{
    private static readonly Color Gold = new("deb379");
    private static readonly Color Bronze = new("775132");
    private static readonly Color Ink = new("100e16");

    public void Bind(Player player, Hero hero)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var identity = new Label
        {
            Text = $"{hero.Name}   ·   {hero.Class}      |      I   Inventory     P   Passives     RMB   {player.Attack.Name}      |      Esc   Pause",
            Position = new(24, 18), Modulate = new Color("f5d7a1"),
            MouseFilter = MouseFilterEnum.Ignore
        };
        identity.AddThemeConstantOverride("outline_size", 5);
        AddChild(identity);
        var progress = new Label { Position = new(24, 47), MouseFilter = MouseFilterEnum.Ignore };
        progress.AddThemeConstantOverride("outline_size", 4);
        AddChild(progress);
        var build = player.Build;
        void UpdateProgress()
        {
            progress.Text = $"{hero.Difficulty}     Level {build.Level}     {build.Experience} / {build.NextLevel} XP     {build.Gold} gold";
        }
        var rewards = new VBoxContainer { Position = new(24, 77), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(rewards);
        void ShowReward(string message)
        {
            UpdateProgress();
            var notice = new Label { Text = message, Modulate = Gold, MouseFilter = MouseFilterEnum.Ignore };
            notice.AddThemeConstantOverride("outline_size", 4);
            rewards.AddChild(notice);
            var fade = notice.CreateTween();
            fade.TweenInterval(2);
            fade.TweenProperty(notice, "modulate:a", 0, .4);
            fade.TweenCallback(Callable.From(notice.QueueFree));
        }
        UpdateProgress();
        build.Rewarded += ShowReward;
        TreeExiting += () => build.Rewarded -= ShowReward;

        var bar = new Control { Name = "Bar", Size = new(560, 124), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(bar);
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom, LayoutPresetMode.KeepSize);
        bar.Position -= new Vector2(0, 12);
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(60, 30, 440, 78), Ink);
            bar.DrawRect(new Rect2(60, 30, 440, 78), Bronze, false, 2);
            bar.DrawLine(new(95, 34), new(465, 34), Gold);
            bar.DrawLine(new(95, 104), new(465, 104), Bronze);
            bar.DrawColoredPolygon([new(271,30),new(280,20),new(289,30),new(280,40)], Gold);
            bar.DrawCircle(new(280,30), 4, Ink);
        };
        AddOrb(bar, "Health", player.Health, 0, new Color("d32842"));
        AddOrb(bar, "Mana", player.Mana, 436, new Color("237dea"));

        const string keys = "QERF";
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i].ToString();
            var slot = new Control
            {
                Name = "Slot" + key, Position = new(138 + i * 74, 41), Size = new(62, 61),
                TooltipText = $"{key}  ·  No ability assigned"
            };
            bar.AddChild(slot);
            slot.Draw += () =>
            {
                slot.DrawStyleBox(MenuStyle.Frame("211c27","956f48"), new Rect2(0,0,62,56));
                slot.DrawPolyline([new(31,6),new(44,21),new(31,36),new(18,21),new(31,6)],
                    new Color("73614e"), 1, true);
                slot.DrawLine(new(26,21),new(36,21),Gold,2);
                slot.DrawLine(new(31,16),new(31,26),Gold,2);
                slot.DrawRect(new Rect2(17,39,28,22), Ink);
                slot.DrawRect(new Rect2(17,39,28,22), Bronze, false);
            };
            AddText(slot, key, 39, 15);
        }
    }

    private static Label AddText(Control parent, string text, int y, int size)
    {
        var label = new Label
        {
            Text = text, Position = new(0, y), Size = new(parent.Size.X, 22),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color("ffeaca"));
        parent.AddChild(label);
        return label;
    }

    private static void AddOrb(Control bar, string name, ResourcePool pool, int x, Color tint)
    {
        var orb = new Control { Name = name, Position = new(x, 0), Size = new(124, 124) };
        bar.AddChild(orb);
        AddText(orb, name.ToUpperInvariant(), 39, 12);
        var value = AddText(orb, "", 60, 17);
        void Refresh()
        {
            value.Text = $"{pool.Current} / {pool.Maximum}";
            orb.QueueRedraw();
        }
        pool.Changed += Refresh;
        orb.TreeExiting += () => pool.Changed -= Refresh;
        Refresh();
        orb.Draw += () => DrawOrb(orb, tint, (float)pool.Current / pool.Maximum);
    }

    private static void DrawOrb(Control orb, Color tint, float fraction)
    {
        Vector2 center = new(62,62);
        orb.DrawCircle(center, 60, Ink);
        orb.DrawArc(center, 57, 0, Mathf.Tau, 96, Bronze, 3, true);
        orb.DrawArc(center, 52, 0, Mathf.Tau, 96, Gold, 1, true);
        const int radius = 49;
        int surface = radius - Mathf.RoundToInt(2 * radius * fraction);
        for (int y = surface; y < radius; y++)
        {
            float width = Mathf.Sqrt(radius * radius - y * y);
            var color = tint.Darkened(.55f * Mathf.Abs(y - 14) / radius);
            orb.DrawRect(new Rect2(62 - width, 62 + y, 2 * width, 1), y == surface ? tint.Lightened(.4f) : color);
        }
        orb.DrawArc(center, 43, 3.76f, 4.64f, 32, new Color("ffffff50"), 3, true);
        orb.DrawArc(center, 45, .65f, 2.25f, 32, new Color("ffffff32"), 2, true);
        foreach (int y in new[] { 6, 118 })
            orb.DrawColoredPolygon([new(54,y),new(62,y-6),new(70,y),new(62,y+6)], Gold);
    }
}
