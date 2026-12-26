using Godot;

public partial class GameHud : Control
{
    private static readonly Color Gold = new("deb379");
    private static readonly Color Bronze = new("775132");
    private static readonly Color Ink = new("100e16");

    private event System.Action? BindingsChanged;
    public void RefreshBindings() => BindingsChanged?.Invoke();

    internal static ProgressBar ExperienceBar(int width)
    {
        var experience = new ProgressBar
        {
            Name = "Experience", Position = new(0,128), Size = new(width,10),
            ShowPercentage = false, MouseFilter = MouseFilterEnum.Ignore
        };
        var track = new StyleBoxFlat { BgColor = Ink, BorderColor = Bronze };
        track.SetBorderWidthAll(1);
        experience.AddThemeStyleboxOverride("background", track);
        experience.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Gold });
        return experience;
    }

    public void Bind(Player player, Hero hero)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var crypt = player.GetParent<Crypt>();
        var mission = new Label
        {
            Name = "Mission", Position = new(850, 18), Size = new(406, 80),
            HorizontalAlignment = HorizontalAlignment.Right, Modulate = Gold,
            MouseFilter = MouseFilterEnum.Ignore
        };
        mission.AddThemeConstantOverride("outline_size", 5);
        AddChild(mission);
        void UpdateMission()
        {
            int left = crypt.Remaining;
            string goal = left > 0 ? $"Hollows remaining   ·   {left}"
                : crypt.BossCleared ? "Bank deposits open · −20% all resistances"
                : crypt.AutoWaves ? $"Next wave in {Mathf.CeilToInt(crypt.WaveCountdown)}s"
                : "Wave cleared   ·   Auto off";
            if (crypt.Incoming > 0)
                goal = $"{left - crypt.Incoming} active   ·   {crypt.NextPack} arriving in {Mathf.CeilToInt(crypt.ArrivalTime)}s";
            if (left == 0) goal += $"\n{Keybinds.Label(Command.Wave)} · Start next wave manually";
            else if (!crypt.AutoWaves) goal += "   ·   Auto off";
            var guardian = Crypt.GuardianName(crypt.Wave);
            mission.Text = $"{crypt.Location}\n{goal}" + (guardian == null ? "" : $"\n{guardian}");
        }
        var timer = new Timer { WaitTime = .2, Autostart = true };
        timer.Timeout += UpdateMission;
        AddChild(timer);
        UpdateMission();
        var identity = new Label
        {
            Position = new(24, 18), Modulate = new Color("f5d7a1"),
            MouseFilter = MouseFilterEnum.Ignore
        };
        identity.AddThemeConstantOverride("outline_size", 5);
        AddChild(identity);
        BindingsChanged += () => identity.Text = $"{hero.Name}   ·   {hero.Class}    |    {Keybinds.Label(Command.Stats)} Stats    {Keybinds.Label(Command.Inventory)} Inventory    {Keybinds.Label(Command.Passives)} Skill Tree    {Keybinds.Label(Command.Attack)} {player.Attack.Name}    |    Esc Menu";
        var progress = new Label { Name = "Progress", Position = new(24, 47), MouseFilter = MouseFilterEnum.Ignore };
        progress.AddThemeConstantOverride("outline_size", 4);
        AddChild(progress);
        var lootHint = new Label { Position = new(24, 74), Modulate = Gold, MouseFilter = MouseFilterEnum.Ignore };
        lootHint.AddThemeConstantOverride("outline_size", 4);
        AddChild(lootHint);
        void UpdateLootHint() => lootHint.Text = $"{Keybinds.Label(Command.Loot)}   {(crypt.Filter.Hidden ? "Show loot" : "Hide loot")}     {Keybinds.Label(Command.Filter)}   Loot filter     {Keybinds.Label(Command.Gems)}   Gems";
        BindingsChanged += UpdateLootHint;
        crypt.Filter.Changed += UpdateLootHint;
        TreeExiting += () => crypt.Filter.Changed -= UpdateLootHint;
        UpdateLootHint();
        var build = player.Build;
        var relics = new Label { Position = new(24,102), Modulate = Gold, MouseFilter = MouseFilterEnum.Ignore };
        relics.AddThemeConstantOverride("outline_size", 4);
        AddChild(relics);
        void UpdateTrinkets()
        {
            relics.Text = "";
            for (int i = 0; i < 2; i++)
            {
                if (build.Worn(GearSlot.Trinket + i) is not { ActiveTrinket: true, Attribute: GearAttribute stat } item) continue;
                double time = build.TrinketTime(stat);
                string status = time > 24 ? $"Active {Mathf.CeilToInt(time - 24)}s" : time > 0 ? $"{Mathf.CeilToInt(time)}s" : "Ready";
                relics.Text += $"[{Keybinds.Label(Command.Trinket1 + i)}] {item.Name} · {status}     ";
            }
        }
        timer.Timeout += UpdateTrinkets;
        UpdateTrinkets();
        if (TouchControls.Enabled)
        {
            identity.Hide();
            lootHint.Hide();
            progress.Position = new(28,70);
        }
        var experience = ExperienceBar(560);
        void UpdateProgress()
        {
            experience.MaxValue = build.AtMaxLevel ? 1 : build.NextLevel;
            experience.Value = build.AtMaxLevel ? 1 : build.Experience;
            progress.Text = $"{hero.Difficulty}     {build.Progress}     {build.Gold} gold";
        }
        var rewards = new VBoxContainer { Position = new(24, 101), MouseFilter = MouseFilterEnum.Ignore };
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
        build.FundsChanged += UpdateProgress;
        TreeExiting += () => build.FundsChanged -= UpdateProgress;
        build.Rewarded += ShowReward;
        TreeExiting += () => build.Rewarded -= ShowReward;

        var bar = new Control { Name = "Bar", Size = new(560, 124), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(bar);
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom, LayoutPresetMode.KeepSize);
        bar.Position -= new Vector2(0, 24);
        bar.AddChild(experience);
        if (TouchControls.Enabled)
        {
            bar.PivotOffset = new(280,124);
            bar.Scale = Vector2.One * 1.2f;
        }
        bar.Draw += () =>
        {
            bar.DrawRect(new Rect2(60, 2, 440, 120), Ink);
            bar.DrawRect(new Rect2(60, 2, 440, 120), Bronze, false, 2);
            bar.DrawLine(new(95, 56), new(465, 56), Gold);
            bar.DrawLine(new(95, 119), new(465, 119), Bronze);
        };
        AddOrb(bar, "Health", player.Health, 0, new Color("d32842"));
        AddOrb(bar, "Mana", player.Mana, 436, new Color("237dea"), player);

        BindingsChanged += BindFlasks(bar, player, 137);
        const string keys = SkillBook.Keys;
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i].ToString();
            var slot = new SkillSlot
            {
                Name = "Slot" + key, Position = new(138 + i * 74, 58), Size = new(62, 61),
                Player = player, Index = i
            };
            bar.AddChild(slot);
            var label = AddText(slot, key, 39, 15);
            var action = Command.Skill1 + i;
            BindingsChanged += () =>
            {
                label.Text = Keybinds.Label(action);
                label.AddThemeFontSizeOverride("font_size", label.Text.Length > 5 ? 10 : 15);
            };
        }
    }

    internal static System.Action BindFlasks(Control bar, Player player, int left)
    {
        var buttons = new Button[CharacterBuild.FlaskSlots.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            var button = MenuStyle.ActionButton(bar, $"Flask{i+1}", left + 58*i, 5, 54,
                () => player.Build.UseFlask(index, player.Health, player.Mana));
            button.AddThemeStyleboxOverride("disabled", MenuStyle.Frame("191620", "534233"));
            button.AddThemeColorOverride("font_disabled_color", new Color("c6b8a5"));
            button.ClipText = true;
            button.Size = new(54,48);
            button.FocusMode = FocusModeEnum.None;
            button.AddThemeFontSizeOverride("font_size", 11);
            button.Alignment = HorizontalAlignment.Right;
            button.Draw += () =>
            {
                var item = player.Build.Worn(CharacterBuild.FlaskSlots[index]);
                if (item == null) return;
                Color liquid = new(item.Flask switch
                {
                    FlaskKind.Life => "e54751", FlaskKind.Mana => "419cff", _ => "ad69e6"
                });
                button.DrawSetTransform(new(-1, 3), 0, Vector2.One * .8f);
                button.DrawRect(new Rect2(15,11,10,9), Bronze);
                button.DrawRect(new Rect2(12,9,16,4), Gold);
                button.DrawCircle(new(20,30), 13, Ink);
                button.DrawCircle(new(20,30), 12, Gold, false, 1.5f, true);
                for (int j = 0; j < item.Charges; j++)
                {
                    float y = 38 - j * 2;
                    float half = Mathf.Sqrt(100 - (y - 30) * (y - 30));
                    button.DrawLine(new(20-half,y), new(20+half,y), liquid, 2);
                }
            };
            buttons[i] = button;
        }
        void Update()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var flask = player.Build.Worn(CharacterBuild.FlaskSlots[i]);
                var button = buttons[i];
                button.QueueRedraw();
                button.Alignment = flask == null ? HorizontalAlignment.Center : HorizontalAlignment.Right;
                button.Disabled = flask == null || flask.Charges < Gear.ChargeCost;
                string hotkey = Keybinds.Label(Command.Flask1 + i);
                button.AddThemeFontSizeOverride("font_size", hotkey.Length > 3 ? 8 : 11);
                button.Text = flask == null ? hotkey : $"{hotkey}\n{flask.Charges}/{Gear.MaxCharges}";
                button.TooltipText = flask == null ? "Equip a flask in your bag" : $"{flask.Flask} · {flask.FlaskEffect} · costs {Gear.ChargeCost} charges";
                button.AddThemeColorOverride("font_color", new Color(flask?.Flask switch
                {
                    FlaskKind.Life => "ff9486", FlaskKind.Mana => "86c7ff", _ => "dfafff"
                }));
            }
        }
        player.Build.FlasksChanged += Update;
        bar.TreeExiting += () => player.Build.FlasksChanged -= Update;
        Update();
        return Update;
    }

    internal static Label AddText(Control parent, string text, int y, int size)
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

    internal static void AddOrb(Control bar, string name, ResourcePool pool, int x, Color tint, Player? shieldOwner = null)
    {
        var orb = new Control { Name = name, Position = new(x, 0), Size = new(124, 124) };
        bar.AddChild(orb);
        var heading = AddText(orb, name.ToUpperInvariant(), shieldOwner == null ? 39 : 27, 12);
        var value = AddText(orb, "", shieldOwner == null ? 60 : 46, 17);
        int total = pool.Maximum;
        float usable = 1;
        void Refresh()
        {
            total = shieldOwner?.Build.TotalMana ?? pool.Maximum;
            if (shieldOwner != null)
            {
                int reserved = shieldOwner.Build.Skills.Reservation;
                usable = (100 - reserved) / 100f;
                heading.Text = "MANA";
                orb.TooltipText = reserved == 0 ? "" :
                    $"Mana   {pool.Current} / {total}\nReserved   {total - pool.Maximum} ({reserved}%)\nUsable maximum   {pool.Maximum}";
            }
            value.Text = $"{pool.Current} / {total}";
            orb.QueueRedraw();
        }
        pool.Changed += Refresh;
        orb.TreeExiting += () => pool.Changed -= Refresh;
        Refresh();
        orb.Draw += () => DrawOrb(orb, tint, usable * pool.Current / pool.Maximum, usable);
        if (shieldOwner == null) return;

        // The total can change even when rounding leaves the usable maximum unchanged.
        shieldOwner.Build.StatsChanged += Refresh;
        orb.TreeExiting += () => shieldOwner.Build.StatsChanged -= Refresh;
        var shield = shieldOwner.Shield;
        var label = AddText(orb, "", 71, 12);
        label.Name = "EnergyShield";
        label.AddThemeColorOverride("font_color", new Color("bff6ff"));
        void UpdateShield()
        {
            label.Text = $"ES {shieldOwner.ShieldText.Replace(" / ", "/")}";
            orb.QueueRedraw();
        }
        shield.Changed += UpdateShield;
        orb.TreeExiting += () => shield.Changed -= UpdateShield;
        orb.Draw += () => DrawShield(orb, (float)shield.Current / shield.Maximum);
        UpdateShield();
    }

    private static void DrawShield(Control orb, float fraction)
    {
        // The crescent has its own waterline, independent of the mana underneath.
        if (fraction <= 0) return;
        var center = new Vector2(62, 62);
        const int radius = 50;
        int surface = radius - Mathf.CeilToInt(2 * radius * fraction);
        for (int y = surface; y < radius; y++)
        {
            float edge = Mathf.Sqrt(radius * radius - y * y);
            float width = edge * .48f;
            var start = center + new Vector2(edge - width, y);
            orb.DrawRect(new Rect2(start, new Vector2(width, 1)), new Color("67dfff96"));
            orb.DrawRect(new Rect2(start, new Vector2(Mathf.Min(width, 2), 1)), new Color("d9fcffcf"));
            if (y == surface) orb.DrawLine(start, start + Vector2.Right * width, Colors.White, 2, true);
        }
        float angle = Mathf.Asin((float)surface / radius);
        orb.DrawArc(center, radius - 3, angle, Mathf.Pi / 2, 64, new Color("9beeff80"), 6, true);
        orb.DrawArc(center, radius, angle, Mathf.Pi / 2, 64, new Color("e2ffff"), 2, true);
    }

    private static void DrawOrb(Control orb, Color tint, float fraction, float usable)
    {
        Vector2 center = new(62,62);
        orb.DrawCircle(center, 60, Ink);
        orb.DrawArc(center, 57, 0, Mathf.Tau, 96, Bronze, 3, true);
        orb.DrawArc(center, 52, 0, Mathf.Tau, 96, Gold, 1, true);
        const int radius = 49;
        // The sealed cap stays fixed while the spendable liquid drains below it.
        int boundary = radius - Mathf.RoundToInt(2 * radius * usable);
        for (int y = -radius; y < boundary; y++)
        {
            float width = Mathf.Sqrt(radius * radius - y * y);
            var slate = new Color("413d49").Darkened(.5f * (boundary - y) / (2 * radius));
            orb.DrawRect(new Rect2(62 - width, 62 + y, 2 * width, 1), slate);
            // Diagonal hatching distinguishes reserved mana from spent mana.
            for (int x = -radius + (y + radius) % 8; x < width; x += 8)
                if (x >= -width) orb.DrawRect(new Rect2(62 + x, 62 + y, 2, 1), new Color("847888"));
        }
        int surface = radius - Mathf.RoundToInt(2 * radius * fraction);
        for (int y = surface; y < radius; y++)
        {
            float width = Mathf.Sqrt(radius * radius - y * y);
            var color = tint.Darkened(.55f * Mathf.Abs(y - 14) / radius);
            orb.DrawRect(new Rect2(62 - width, 62 + y, 2 * width, 1), y == surface ? tint.Lightened(.4f) : color);
        }
        if (boundary > -radius)
        {
            float half = Mathf.Sqrt(radius * radius - boundary * boundary);
            orb.DrawLine(new(62 - half, 62 + boundary), new(62 + half, 62 + boundary), Gold, 2);
        }
        orb.DrawArc(center, 43, 3.76f, 4.64f, 32, new Color("ffffff50"), 3, true);
        orb.DrawArc(center, 45, .65f, 2.25f, 32, new Color("ffffff32"), 2, true);
        foreach (int y in new[] { 6, 118 })
            orb.DrawColoredPolygon([new(54,y),new(62,y-6),new(70,y),new(62,y+6)], Gold);
    }
}
