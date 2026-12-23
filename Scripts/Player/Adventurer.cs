using Godot;

public partial class Adventurer : Node2D
{
    private Player _player = null!;
    private Vector2 _facing;

    public override void _Ready() => _player = GetParent<Player>();

    public override void _Process(double delta)
    {
        if (_facing == _player.Facing) return;
        _facing = _player.Facing;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, .5f));
        DrawCircle(Vector2.Zero, 21, new Color("090710aa"));
        DrawArc(Vector2.Zero, 21, 0, Mathf.Tau, 48, new Color("be9357"), 2, true);
        DrawSetTransform(Vector2.Zero);
        DrawColoredPolygon([new(-19, 0), new(-11, -33), new(11, -33), new(19, 0), new(0, -5)], new Color("671e34"));
        DrawColoredPolygon([new(-11, -32), new(0, -6), new(12, -32)], new Color("be4551"));
        DrawCircle(new(0, -37), 13, new Color("ad3649"));
        var face = new Vector2(0, -37) + _facing * 5;
        DrawCircle(face, 9, new Color("1c1421"));
        DrawLine(face + new Vector2(-4, 0), face + new Vector2(4, 0), new Color("ffe2a0"), 2);
    }
}
