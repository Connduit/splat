using Godot;

public partial class AttackEffect : Node2D
{
    public BasicAttack Attack { get; init; } = BasicAttack.Burst;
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

    public override void _Draw()
    {
        if (Attack == BasicAttack.Pierce)
        {
            DrawLine(Vector2.Zero, Offset, new Color("43ddb369"), 9, true);
            DrawLine(Vector2.Zero, Offset, new Color("d6ffbe"), 2, true);
            var tip = Offset * Mathf.Min(1, .25f + _age * 3);
            var shaft = Offset.Normalized() * 18;
            DrawColoredPolygon([tip, tip-shaft.Rotated(.36f), tip-shaft.Rotated(-.36f)], Colors.Ivory);
            return;
        }

        float radius = Attack.Radius;
        DrawLine(Vector2.Zero, Offset, new Color("bea4ffab"), 2, true);
        DrawCircle(Offset, radius, new Color("9062fd52"));
        DrawArc(Offset, radius, 0, Mathf.Tau, 64, new Color("d3adff"), 2, true);
        DrawArc(Offset, radius * (.2f + .8f * _age), 0, Mathf.Tau, 64, Colors.White, 4, true);
        for (int i = 0; i < 8; i++)
        {
            var ray = Vector2.Right.Rotated(i * Mathf.Tau / 8 + _age * .35f);
            DrawLine(Offset + ray * radius * _age, Offset + ray * radius, new Color("dfc9ff"), 2, true);
        }
    }
}
