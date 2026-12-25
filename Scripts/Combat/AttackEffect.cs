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
        if (Attack == BasicAttack.Rain)
        {
            DrawCircle(Offset, Attack.Radius, EffectColor("aedf71", .14f));
            DrawArc(Offset, Attack.Radius, 0, Mathf.Tau, 64, EffectColor("aedf71", .8f), 2, true);
            for (int i = 0; i < 24; i++)
            {
                var impact = Offset + Vector2.Right.Rotated(i * 2.4f) * Attack.Radius * Mathf.Sqrt(i / 24f);
                var tip = impact + new Vector2(28,-100) * Mathf.Max(0, 1 + i%4 * .16f - 3 * _age);
                DrawLine(tip + new Vector2(6,-22), tip, EffectColor("aedf71"), 2, true);
                DrawColoredPolygon([tip,tip+new Vector2(-2,-8),tip+new Vector2(6,-6)],Colors.Ivory);
            }
            return;
        }
        if (Attack == BasicAttack.Cleave)
        {
            float from = Offset.Angle() - BasicAttack.HalfArc;
            float to = from + BasicAttack.HalfArc * 2 * Mathf.Min(1, .25f + _age * 2);
            DrawArc(Vector2.Zero, Attack.Radius - 12, from, to, 36, EffectColor("ff9966", .5f), 24, true);
            DrawArc(Vector2.Zero, Attack.Radius, from, to, 36, Colors.Ivory, 3, true);
            DrawLine(Vector2.Zero, Vector2.Right.Rotated(to) * Attack.Radius, EffectColor("ff9966"), 4, true);
            return;
        }
        if (Attack.Line)
        {
            if (Offset.IsZeroApprox()) return;
            DrawLine(Vector2.Zero, Offset, EffectColor("43ddb369", .45f), 9, true);
            DrawLine(Vector2.Zero, Offset, EffectColor("d6ffbe"), 2, true);
            var tip = Offset * Mathf.Min(1, .25f + _age * 3);
            var shaft = Offset.Normalized() * 18;
            if (Attack == BasicAttack.Frostbolt)
            {
                var side = shaft.Orthogonal() * .45f;
                DrawColoredPolygon([tip+shaft, tip+side, tip-shaft, tip-side], EffectColor("67baff"));
                DrawLine(tip-shaft, tip+shaft, Colors.White, 3, true);
                return;
            }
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
