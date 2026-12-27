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
        bool shield = body.MaxShield > 0;
        DrawStyleBox(_panel,new(0,shield ? 0 : 25,275,shield ? 83 : 58));
        Meter(shield ? 6 : 31,"Health",body.Health,body.Maximum,"982e43");
        if (shield) Meter(31,"Shield",body.Shield,body.MaxShield,"236e73");
        Meter(56,skills.Rule.Name,skills.Resource.Current,skills.Resource.Maximum,skills.Rule.Color);
        if (run != null)
        {
            DrawRect(new(0,91,1248,17),new Color("141a24"));
            DrawRect(new(0,91,1248f*run.Experience/run.Required,17),new Color("906632"));
            Caption(0,105,1248,$"LEVEL {run.Level}     {run.Experience} / {run.Required} XP",Colors.White,13);
        }
        else Caption(0,105,275,body.Dead ? "Defeated   •   H revive" : "Training",Colors.Wheat);

        void Tile(int x,int glyph,string binding,string detail,float left,float period,bool blocked,bool auto=false)
        {
            DrawStyleBox(_panel,new(x,0,78,83));
            Caption(x,16,78,binding,auto ? Colors.Aquamarine : Colors.Wheat,13);
            if (glyph < 0) { Caption(x,50,78,"—",Colors.SlateGray); return; }
            Rect2 rect = new(x+21,21,36,36);
            DrawTextureRect(Art.Icon(glyph),rect,false);
            if (left > 0 || blocked || body.Dead)
            {
                float fraction = blocked || body.Dead ? 1 : Mathf.Clamp(left / Mathf.Max(.001f,period),0,1);
                DrawRect(new(rect.Position,new Vector2(36,36*fraction)),new Color("040913dc"));
                if (left > 0) Caption(x,45,78,$"{left:F1}",Colors.White,16);
            }
            Caption(x,76,78,body.Dead ? "Down" : detail,blocked ? Colors.Salmon : Colors.LightSteelBlue,13);
        }
        var weapon = Actor.Gear.Main;
        Tile(343,Art.Glyph(weapon.Id),GameShell.Binding("attack"),weapon.Name,Arena.Combat.Remaining,Arena.Combat.Period,Actor.Dodging);
        Tile(753,7,GameShell.Binding("dodge"),"Dodge",Actor.DodgeRemaining,Actor.DodgePeriod,false);
        for (int i = 0; i < slots.Count; i++)
        {
            bool auto = i >= slots.ManualCount;
            int x = auto ? 924 + 82*(i-slots.ManualCount) : 425 + 82*i;
            string key = auto ? $"Auto {i-slots.ManualCount+1}" : GameShell.Binding($"skill_{i+1}");
            if (slots[i] is not { } skill) { Tile(x,-1,key,"",0,0,false,auto); continue; }
            var def = skill.Definition;
            bool low = skills.Resource.Current < def.Cost;
            bool off = auto ? !skills.Automatic : Actor.Dodging;
            string detail = off ? "Off" : low ? $"Need {def.Cost}" : skill.Waiting ? "Waiting" :
                def.Cost > 0 ? $"{def.Cost} {skills.Rule.Short}" : skill.Remaining > 0 ? "Recast" : "Ready";
            Tile(x,Art.Glyph(def.Id),key,detail,skill.Remaining,skill.LastCooldown,low || off,auto);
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
            DrawStyleBox(_panel,new(298,-30,932,28));
            Caption(298,-10,932,string.Join("    •    ",_effects),Colors.Aquamarine,14);
        }
    }
}
