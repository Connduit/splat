using Godot;
using System.Collections.Generic;

public partial class BattleHud : Control
{
    public EnemyArena Arena { get; init; } = null!;
    public Player Actor { get; init; } = null!;
    private readonly StyleBoxFlat _panel = Art.Frame("101724f3");
    private readonly List<string> _effects = new();
    private double _refresh;

    public override void _Process(double delta)
    {
        if ((_refresh -= delta) > 0) return;
        _refresh = .06;
        QueueRedraw();
    }

    private void Caption(int x, int y, int width, string text, Color tint, int size = 15) =>
        DrawString(ThemeDB.FallbackFont, new(x,y), text, HorizontalAlignment.Center, width, size, tint);

    private void Meter(int y, string name, int current, int max, string fill)
    {
        DrawRect(new(10,y,255,22),new Color("252a3a"));
        if (max > 0) DrawRect(new(10,y,255f*current/max,22),new Color(fill));
        Caption(10,y+17,255,$"{name}   {current} / {max}",Colors.White);
    }

    public override void _Draw()
    {
        var body = Actor.Body;
        var skills = Arena.Skills;
        var slots = skills.Slots;
        var run = Arena.Run;
        DrawStyleBox(_panel,new(0,0,966,114));
        Meter(8,"Health",body.Health,body.Maximum,"982e43");
        Meter(33,skills.Rule.Name,skills.Resource.Current,skills.Resource.Maximum,skills.Rule.Color);
        Meter(58,"Energy shield",body.Shield,body.MaxShield,"236e73");
        if (run != null) Meter(83,$"Lv {run.Level}    XP",run.Experience,run.Required,"725022");
        else Caption(10,101,255,body.Dead ? "Defeated   •   H revive" : "Training",Colors.Wheat);

        var gear = Actor.Gear;
        DrawTextureRect(Art.Icon(Art.Glyph(gear.Main.Id)),new(313,7,42,42),false);
        Caption(270,64,128,gear.Main.Name,Colors.Wheat);
        Caption(270,84,128,gear.Worn(GearSlot.Off)?.Definition.Name ?? (gear.Main.TwoHanded ? "Two hands" : "Offhand —"),Colors.LightSteelBlue,13);
        Caption(270,102,128,$"{GameShell.Binding("attack")}  •  Q E R",Colors.White,13);
        for (int i = 0; i < slots.Count; i++)
        {
            int x = 402 + 69*i;
            bool auto = i >= slots.ManualCount;
            Caption(x,21,66,auto ? $"Auto {i-slots.ManualCount+1}" : GameShell.Binding($"skill_{i+1}"),
                auto ? Colors.Aquamarine : Colors.Wheat,14);
            var rect = new Rect2(x+15,27,36,36);
            DrawRect(rect,new Color("080f1b"));
            if (slots[i] is not { } skill) { Caption(x,50,66,"—",Colors.Gray); continue; }
            var def = skill.Definition;
            DrawTextureRect(Art.Icon(Art.Glyph(def.Id)),rect,false);
            bool low = skills.Resource.Current < def.Cost;
            bool cooling = skill.Remaining > .00001f;
            string state = body.Dead || (auto && !skills.Automatic) ? "Off" : cooling ? $"{skill.Remaining:F1}s" :
                low ? $"Low {skills.Rule.Short}" : skill.Waiting ? "Waiting" : "Ready";
            if (state != "Ready")
            {
                float fill = cooling ? Mathf.Clamp(skill.Remaining / Mathf.Max(.001f,skill.LastCooldown),0,1) : 1;
                DrawRect(new(rect.Position,new Vector2(36,36*fill)),new Color("050817ae"));
            }
            Caption(x,82,66,state,low ? Colors.Salmon : state == "Ready" ? Colors.Aquamarine : Colors.White,14);
            Caption(x,101,66,$"{def.Cost} {skills.Rule.Short}",Colors.LightSteelBlue,13);
        }
        _effects.Clear();
        if (run != null)
        {
            if (run.Upgrades.Regen > 0) _effects.Add($"+{run.Upgrades.Regen} HP/s");
            foreach (var link in run.Upgrades.Links)
                if (run.Upgrades.Progress(link) == link.Needed) _effects.Add(link.Name);
        }
        foreach (var field in skills.Fields)
            _effects.Add($"{(field.Effect.Kind == EffectKind.Orbit ? "Orbit" : "Whirlwind")} {field.Duration-field.Elapsed:F1}s");
        if (body.SpeedFactor < 1) _effects.Add("Slowed");
        if (_effects.Count > 0)
        {
            DrawStyleBox(_panel,new(270,-30,696,28));
            Caption(270,-10,696,string.Join("    •    ",_effects),Colors.Aquamarine,14);
        }
    }
}
