using Godot;
using System.Collections.Generic;

public partial class BattleHud : Control
{
    public EnemyArena Arena { get; init; } = null!;
    public Player Actor { get; init; } = null!;
    private readonly StyleBoxFlat _panel = Art.Frame("0c121deF", "66563f");
    private readonly List<string> _effects = new();
    private double _refresh;

    public override void _Process(double delta)
    {
        if ((_refresh -= delta) > 0) return;
        _refresh = .06;
        QueueRedraw();
    }

    private void Caption(float x, float y, float width, string text, Color tint, int size = 14,
        HorizontalAlignment align = HorizontalAlignment.Center) =>
        DrawString(ThemeDB.FallbackFont, new(x, y), text, align, width, size, tint);

    private void Meter(float x, float y, float width, string name, int current, int max, string fill)
    {
        DrawRect(new(x, y, width, 17), new Color("252a3a"));
        if (max > 0) DrawRect(new(x, y, width * Mathf.Clamp((float)current / max, 0, 1), 17), new Color(fill));
        Caption(x + 4, y + 13, width - 8, $"{name}   {current} / {max}", Colors.White, 12);
    }

    public override void _Draw()
    {
        var body = Actor.Body;
        var skills = Arena.Skills;
        var slots = skills.Slots;
        var run = Arena.Run;
        DrawStyleBox(_panel, new(0, 0, 1248, 112));

        // Character resources remain on the left and only the class resource is shown.
        Meter(10, 9, 260, "Health", body.Health, body.Maximum, "982e43");
        Meter(10, 31, 260, skills.Rule.Name, skills.Resource.Current, skills.Resource.Maximum, skills.Rule.Color);
        if (body.MaxShield > 0)
            Meter(10, 53, 260, "Energy shield", body.Shield, body.MaxShield, "236e73");

        var gear = Actor.Gear;
        DrawTextureRect(Art.Icon(Art.Glyph(gear.Main.Id)), new(286, 15, 42, 42), false);
        Caption(278, 73, 58, gear.Main.Name, Colors.Wheat, 12);
        Caption(278, 91, 58, $"{GameShell.Binding("attack")} attack", Colors.LightSteelBlue, 11);
        Caption(278, 108, 58, $"{GameShell.Binding("dodge")} dodge", Colors.LightSteelBlue, 11);

        Caption(350, 12, 278, "MANUAL SKILLS", Colors.Wheat, 12);
        Caption(650, 12, 278, "AUTOMATIC", Colors.Aquamarine, 12);
        for (int i = 0; i < slots.Count; i++)
        {
            bool auto = i >= slots.ManualCount;
            int local = auto ? i - slots.ManualCount : i;
            float x = (auto ? 650 : 350) + local * 68;
            if (x > 910) continue;
            Caption(x, 29, 62, auto ? $"A{local + 1}" : GameShell.Binding($"skill_{i + 1}"),
                auto ? Colors.Aquamarine : Colors.Wheat, 12);
            var rect = new Rect2(x + 13, 33, 36, 36);
            DrawRect(rect, new Color("080f1b"));
            if (slots[i] is not { } skill)
            {
                DrawRect(rect, new Color("536071"), false, 1);
                Caption(x, 57, 62, "—", Colors.Gray, 16);
                continue;
            }
            var def = skill.Definition;
            DrawTextureRect(Art.Icon(Art.Glyph(def.Id)), rect, false);
            bool low = skills.Resource.Current < def.Cost;
            bool cooling = skill.Remaining > .00001f;
            string state = body.Dead || (auto && !skills.Automatic) ? "Off" : cooling ? $"{skill.Remaining:F1}s" :
                low ? $"Low {skills.Rule.Short}" : skill.Waiting ? "Waiting" : "Ready";
            if (state != "Ready")
            {
                float fill = cooling ? Mathf.Clamp(skill.Remaining / Mathf.Max(.001f, skill.LastCooldown), 0, 1) : 1;
                DrawRect(new(rect.Position, new Vector2(36, 36 * fill)), new Color("050817b8"));
            }
            DrawRect(rect, auto ? new Color("75b8a6") : new Color("b38b58"), false, 1);
            Caption(x, 86, 62, state, low ? Colors.Salmon : state == "Ready" ? Colors.Aquamarine : Colors.White, 12);
            Caption(x, 103, 62, $"{def.Cost} {skills.Rule.Short}", Colors.LightSteelBlue, 11);
        }

        _effects.Clear();
        if (run != null)
        {
            if (run.Upgrades.Regen > 0) _effects.Add($"+{run.Upgrades.Regen} HP/s");
            foreach (var link in run.Upgrades.Links)
                if (run.Upgrades.Progress(link) == link.Needed) _effects.Add(link.Name);
        }
        foreach (var field in skills.Fields)
            _effects.Add($"{(field.Effect.Kind == EffectKind.Orbit ? "Orbit" : "Whirlwind")} {field.Duration - field.Elapsed:F1}s");
        if (body.SpeedFactor < 1) _effects.Add("Slowed");
        if (_effects.Count > 0)
        {
            DrawRect(new Rect2(948, 9, 286, 78), new Color("151e2c"));
            Caption(956, 27, 270, "ACTIVE EFFECTS", Colors.Wheat, 12);
            int row = 0;
            foreach (var effect in _effects)
            {
                if (row == 3) break;
                Caption(956, 47 + row * 17, 270, effect, Colors.Aquamarine, 12, HorizontalAlignment.Left);
                row++;
            }
        }
        else
        {
            Caption(950, 40, 280, "No active effects", new Color("858b98"), 13);
        }

        // Temporary run XP is deliberately separate from permanent character XP.
        if (run != null)
        {
            Caption(10, 105, 255, $"RUN LEVEL {run.Level}   {run.Experience}/{run.Required} XP", Colors.Wheat, 12,
                HorizontalAlignment.Left);
            DrawRect(new Rect2(270, 96, 964, 7), new Color("252a3a"));
            DrawRect(new Rect2(270, 96, 964 * Mathf.Clamp((float)run.Experience / Mathf.Max(1, run.Required), 0, 1), 7),
                new Color("c18a4f"));
        }
    }
}
