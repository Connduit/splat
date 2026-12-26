using Godot;

public partial class WalkerView : Node2D
{
    private Walker _body = null!;
    private Vector2 _aim, _facing;
    private float _stride;

    public override void _Ready() => _body = GetParent<Walker>();

    public override void _Process(double delta)
    {
        float speed = _body.GetRealVelocity().Length();
        if (speed < 1 && _stride == 0 && _aim == _body.AimDirection && _facing == _body.Facing) return;
        _stride = speed < 1 ? 0 : (_stride + speed * (float)delta / 7) % Mathf.Tau;
        _aim = _body.AimDirection;
        _facing = _body.Facing;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var gold = new Color("edc27e");
        DrawSetTransform(Vector2.Zero, 0, new(1,.5f));
        DrawCircle(Vector2.Zero, 22, new Color("090710aa"));
        DrawArc(Vector2.Zero, 22, 0, Mathf.Tau, 40, gold, 1, true);
        DrawSetTransform(Vector2.Zero);
        float step = Mathf.Sin(_stride);
        for (int side = -1; side <= 1; side += 2)
        {
            var foot = new Vector2(side * 6, -2) + _facing * (side * step * 5);
            DrawLine(new(0,-15), foot, new Color("19141e"), 7, true);
        }
        DrawSetTransform(new(0,-2 * Mathf.Abs(step)));
        var hem = new Vector2(0,-7) - _facing * 6;
        DrawColoredPolygon([new(-12,-35), new(12,-35), hem + new Vector2(19,0),
            hem + new Vector2(0,4), hem - new Vector2(19,0)], new Color("562239"));
        DrawColoredPolygon([new(-12,-32), new(10,-30), hem], new Color("a83949"));
        DrawLine(new(-12,-31), new(12,-31), gold, 3);
        DrawCircle(new(0,-39), 13, new Color("833047"));
        var face = new Vector2(0,-39) + _aim * 5;
        DrawCircle(face, 9, new Color("17131e"));
        DrawLine(face - new Vector2(4,0), face + new Vector2(4,0), gold, 2);
        DrawSetTransform(Vector2.Zero, _aim.Angle());
        DrawColoredPolygon([new(40,0), new(28,-5), new(31,0), new(28,5)], new Color("ffe4a3"));
    }
}
