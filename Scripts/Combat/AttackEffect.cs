using Godot;

public partial class AttackEffect : Node2D
{
    public BasicAttack Attack { get; init; } = BasicAttack.Burst;
    public Color? Tint { get; init; }
    public Vector2 Offset { get; init; }
    private float _age;

    private bool IsArrow => Attack == BasicAttack.Arrow;

    public override void _Process(double delta)
    {
        _age += (float)delta / .24f;
        if (_age >= 1) QueueFree();
        else
        {
            Modulate = new Color(1,1,1,IsArrow || Attack == BasicAttack.Bolt ? Mathf.Min(1, (1-_age)*6) : 1-_age);
            QueueRedraw();
        }
    }

    private Color EffectColor(string fallback, float alpha = 1) =>
        Tint is Color tint ? new Color(tint, alpha) : new Color(fallback);

    private void DrawArrow()
    {
        float length = Offset.Length();
        float travel = Mathf.Min(1, _age * 1.14f);
        var tip = Offset * travel + Vector2.Up * (1-travel) * (18 + 36 * travel);
        var tangent = Offset + Vector2.Down * (72 * travel - 18);
        float scale = Mathf.Min(1, length / 42);
        DrawArrow(this, tip, tangent.Angle(), scale);
    }

    internal static void DrawArrow(CanvasItem canvas, Vector2 tip, float angle, float scale)
    {
        canvas.DrawSetTransform(tip, angle, Vector2.One * scale);
        canvas.DrawLine(new(-42,0), new(-6,0), new Color("25171a"), 5, true);
        canvas.DrawLine(new(-42,0), new(-6,0), new Color("e9b36e"), 2, true);
        canvas.DrawColoredPolygon([new(0,0),new(-14,-6),new(-10,0),new(-14,6)], new Color("657991"));
        canvas.DrawColoredPolygon([new(0,0),new(-14,-6),new(-10,0)], new Color("edf6ff"));
        for (int side = -1; side <= 1; side += 2)
            canvas.DrawColoredPolygon([new(-29,0),new(-36,5*side),new(-45,5*side),new(-40,0)],
                side < 0 ? new Color("ffefc5") : new Color("c05035"));
        canvas.DrawLine(new(-15,-2), new(-15,2), Colors.Ivory, 3);
        canvas.DrawSetTransform(Vector2.Zero);
    }

    internal static void DrawBlade(CanvasItem canvas, Vector2 tip, float angle, float scale, Color tint)
    {
        canvas.DrawSetTransform(tip, angle, Vector2.One * scale);
        canvas.DrawLine(new(-47, 0), new(-34, 0), tint, 5, true);
        canvas.DrawColoredPolygon([new(0, 0), new(-13, -4), new(-35, -3), new(-35, 3), new(-13, 4)], tint);
        canvas.DrawColoredPolygon([new(0, 0), new(-13, -4), new(-35, -3), new(-35, 0)], Colors.Ivory);
        canvas.DrawLine(new(-35, -8), new(-35, 8), tint, 3, true);
        canvas.DrawSetTransform(Vector2.Zero);
    }

    public override void _Draw()
    {
        if (Attack == BasicAttack.Bolt)
        {
            float travel = Mathf.Min(1, _age * 1.14f);
            var tip = Offset * travel + Vector2.Up * 18;
            var tail = tip - Offset.LimitLength(32) * travel;
            DrawLine(tail, tip, new Color("915aff90"), 8, true);
            DrawLine(tail, tip, new Color("a6dfff"), 3, true);
            DrawCircle(tip, 9, new Color("876aff66"), antialiased: true);
            DrawCircle(tip, 4, Colors.White, antialiased: true);
            return;
        }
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
        if (Attack == BasicAttack.Swing)
        {
            // Extend rapidly along the aim line, then pull the blade back.
            float reach = _age < .35f ? Mathf.SmoothStep(0, .35f, _age) : 1 - Mathf.SmoothStep(.35f, 1, _age);
            var tip = Vector2.Up * 16 + Offset * Mathf.Lerp(.46f, 1, reach);
            DrawBlade(this, tip, Offset.Angle(), 1, EffectColor("ffa947"));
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
            if (IsArrow)
            {
                DrawArrow();
                return;
            }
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
