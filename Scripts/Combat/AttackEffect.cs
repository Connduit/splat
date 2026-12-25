using Godot;

public partial class AttackEffect : Node2D
{
    public BasicAttack Attack { get; init; } = BasicAttack.Burst;
    public Color? Tint { get; init; }
    public Vector2 Offset { get; init; }
    private float _age;

    public override void _Process(double delta)
    {
        _age += (float)delta / .24f;
        if (_age >= 1) QueueFree();
        else
        {
            Modulate = new Color(1,1,1,1-_age);
            QueueRedraw();
        }
    }

    private Color EffectColor(string fallback, float alpha = 1) =>
        Tint is Color tint ? new Color(tint, alpha) : new Color(fallback);

    public override void _Draw()
    {
        if (Attack == BasicAttack.Pierce)
        {
            DrawLine(Vector2.Zero, Offset, EffectColor("43ddb369", .45f), 9, true);
            DrawLine(Vector2.Zero, Offset, EffectColor("d6ffbe"), 2, true);
            var tip = Offset * Mathf.Min(1, .25f + _age * 3);
            var shaft = Offset.Normalized() * 18;
            if (Tint == null) DrawLine(tip - shaft * 2, tip, new Color("edf9ab"), 3, true);
            DrawColoredPolygon([tip, tip-shaft.Rotated(.36f), tip-shaft.Rotated(-.36f)], Colors.Ivory);
            return;
        }

        float radius = Attack.Radius;
        DrawLine(Vector2.Zero, Offset, EffectColor("bea4ffab", .65f), 2, true);
        if (Tint == null)
        {
            var spark = Offset * Mathf.Min(1, _age * 4);
            DrawCircle(spark, 12, new Color("986efa88"));
            DrawCircle(spark, 5, new Color("efe1ff"));
        }
        DrawCircle(Offset, radius, EffectColor("9062fd52", .32f));
        DrawArc(Offset, radius, 0, Mathf.Tau, 64, EffectColor("d3adff"), 2, true);
        DrawArc(Offset, radius * (.2f + .8f * _age), 0, Mathf.Tau, 64, Colors.White, 4, true);
        for (int i = 0; i < 8; i++)
        {
            var ray = Vector2.Right.Rotated(i * Mathf.Tau / 8 + _age * .35f);
            DrawLine(Offset + ray * radius * _age, Offset + ray * radius, EffectColor("dfc9ff"), 2, true);
        }
    }
}
