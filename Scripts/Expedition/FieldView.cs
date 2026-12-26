using Godot;
using System.Collections.Generic;

namespace Expedition;

public partial class FieldView : Node2D
{
    public Battle Fight = null!;
    private readonly Texture2D? _sprite = LoadShade();

    private static Texture2D? LoadShade()
    {
        const string path = "res://Assets/Shade.svg";
        // A direct launch after git pull can precede Godot's asset import.
        // Exported games normally contain only the remapped texture.
        if (!FileAccess.FileExists(path))
            return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

        using var image = new Image();
        return image.LoadSvgFromString(FileAccess.GetFileAsString(path)) == Error.Ok && !image.IsEmpty()
            ? ImageTexture.CreateFromImage(image) : null;
    }

    private readonly HashSet<Foe> _seen = [];
    public override void _Process(double delta)
    {
        foreach (var e in Fight.Enemies)
            if (_seen.Add(e)) GetParent().AddChild(new ShadeView { Sprite = _sprite, Enemy = e, Position = e.Point });
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var e in Fight.Enemies)
        {
            if (e.Windup <= 0) continue;
            var color = e.Casting == EnemyAbility.MendPack ? new Color("77f599") :
                HollowView.Tint(HollowPacks.DamageType(e.Casting));
            DrawSetTransform(e.Point);
            float charge = 1 - e.Windup / e.Duration;
            HollowView.DrawWarnings(this, e.Warnings, color, new Color(color, .12f + charge * .28f));
            DrawLine(new(-20,-59), new(-20 + 40 * charge,-59), color, 3);
            DrawSetTransform(Vector2.Zero);
        }
        foreach (var drop in Fight.Drops)
        {
            DrawCircle(drop, 9, new Color("3bffbc45"));
            DrawCircle(drop, 4, new Color("8cffd2"));
        }
        if (Fight.Filter?.Hidden != true)
        {
            foreach (var (point, item, _) in Fight.GroundGear)
            {
                if (!Fight.Included(item)) continue;
                DrawSetTransform(point);
                string label = $"{item.Name} · {item.Requirements}{(item.Identified ? "" : " · ?")}";
                if (Fight.PackFull) label += "  (Backpack full)";
                LootDrop.DrawLabel(this, label, LootDrop.Tint(item.Quality));
            }
            DrawSetTransform(Vector2.Zero);
        }
        foreach (var s in Fight.Shots)
        {
            var p = s.Point + Vector2.Up * 16;
            if (Fight.Basic == BasicAttack.Pierce)
            {
                AttackEffect.DrawArrow(this, p, s.Direction.Angle(), 1);
                continue;
            }
            var c = new Color("ad8aff");
            DrawLine(p - s.Direction * 20, p, c, 4, true);
            DrawCircle(p, 10, new Color(c, .24f));
            DrawCircle(p, 4, Colors.White);
        }
        if (!Fight.Cleared) return;
        var gate = Fight.Map.Gate;
        DrawSetTransform(gate + Vector2.Up * 34, 0, new(.72f, 1));
        DrawCircle(Vector2.Zero, 44, new Color("134653cc"));
        for (int i = 0; i < 3; i++)
        {
            float angle = (Time.GetTicksMsec() % 60000) * .003f + i * Mathf.Tau / 3;
            DrawArc(Vector2.Zero, 39, angle, angle + 1.8f, 24, new Color("90f8eb"), 4, true);
        }
    }
}
