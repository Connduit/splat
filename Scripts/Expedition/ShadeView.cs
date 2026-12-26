using Godot;

namespace Expedition;

public partial class ShadeView : Node2D
{
    public Texture2D? Sprite;
    public Foe Enemy = null!;
    public override void _Process(double delta)
    {
        if (Enemy.HP <= 0) { QueueFree(); return; }
        Position = Enemy.Point;
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool boss = Enemy.Kind == Kind.Warden;
        float scale = boss ? 1.8f : 1;
        var color = Enemy.Kind switch
        {
            Kind.Warden => new Color("fd9c46"),
            Kind.Hexer => new Color("cf85ff"),
            _ => new Color("85c9bf")
        };
        if (Enemy.Enraged) color = new Color("ff4433");
        if (Enemy.Flash > 0) color = Colors.White;
        float lift = Enemy.Windup > 0 ? 5 : 2 * Mathf.Sin((float)(Time.GetTicksMsec() % 60000) * .007f + Position.X * .02f);
        if (Enemy.Kind == Kind.Shade && Enemy.Flash <= 0 && Sprite != null)
            DrawTexture(Sprite, new(-18, -40 - lift));
        else
        {
            DrawSetTransform(Vector2.Zero, 0, new(scale, scale * .39f));
            DrawCircle(Vector2.Zero, 16, new Color("100f1dbb"));
            DrawSetTransform(Vector2.Up * lift, 0, Vector2.One * scale);
            DrawColoredPolygon([new(-14, 0), new(-9, -24), new(0, -34), new(9, -24), new(14, 0), new(0, -6)], color.Darkened(.55f));
            DrawColoredPolygon([new(-8, -24), new(0, -31), new(8, -24), new(0, -11)], new Color("171423"));
            DrawLine(new(-5, -23), new(0, -20), color, 2);
            DrawLine(new(0, -20), new(5, -23), color, 2);
            DrawPolyline([new(-13, -3), new(-8, -13), new(0, -9), new(8, -13), new(13, -3)], color, 1.6f, true);
            if (boss || Enemy.Kind == Kind.Hexer)
                DrawPolyline([new(-12, -39), new(-9, -28), new(0, -36), new(9, -28), new(12, -39)], color, 3, true);
        }
        if (Enemy.Special is EnemyAbility ability)
        {
            var tint = ability == EnemyAbility.MendPack ? new Color("77f599") : HollowView.Tint(HollowPacks.DamageType(ability));
            HollowView.DrawCrest(this, ability, tint);
        }
        if (Enemy.HP < Enemy.Maximum || boss)
        {
            DrawRect(new(-14, -56, 28, 3), Colors.Black);
            DrawRect(new(-14, -56, 28f * Enemy.HP / Enemy.Maximum, 3), color);
        }
    }
}
