using Godot;

public partial class Adventurer : Node2D
{
    private Player? _player;
    private bool _sweeping;
    private Vector2 _facing = Vector2.Down;
    public Hero Appearance { get; private set; } = Hero.Default;

    public void Apply(Hero hero)
    {
        Appearance = hero;
        QueueRedraw();
    }

    public override void _Ready() => _player = GetParent() as Player;

    public override void _Process(double delta)
    {
        if (_player == null) return;
        bool active = _player.SweepTime > 0;
        if (!active && !_sweeping && _facing == _player.Facing) return;
        _sweeping = active;
        _facing = _player.Facing;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_sweeping && _player != null)
        {
            float progress = 1 - (float)_player.SweepTime / .2f;
            float angle = progress * Mathf.Tau;
            DrawArc(Vector2.Zero, BasicAttack.Sweep.Radius, 0, Mathf.Tau, 64, new Color("ffd27e60"), 2, true);
            DrawArc(Vector2.Zero, BasicAttack.Sweep.Radius - 5, angle - 2, angle, 32, new Color("ffe6aa"), 5, true);
        }
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, .5f));
        DrawCircle(Vector2.Zero, 21, new Color("090710aa"));
        DrawArc(Vector2.Zero, 21, 0, Mathf.Tau, 48, new Color("be9357"), 2, true);
        DrawSetTransform(Vector2.Zero);
        DrawColoredPolygon([new(-19, 0), new(-11, -33), new(11, -33), new(19, 0), new(0, -5)], Appearance.Mantle.Darkened(.48f));
        DrawColoredPolygon([new(-11, -32), new(0, -6), new(12, -32)], Appearance.Mantle);
        DrawCircle(new(0, -37), 13, Appearance.Mantle.Darkened(.12f));
        var brass = new Color("edc27e");
        float side = _facing.X < 0 ? -1 : 1;
        var hand = new Vector2(side * 16, -17);
        switch (Appearance.Class)
        {
            case Archetype.Warrior:
                var blade = new Vector2(side * 12, -24);
                DrawLine(hand, hand + blade, new Color("e2e1dc"), 4, true);
                DrawLine(hand + new Vector2(-6,-6), hand + new Vector2(6,0), brass, 3, true);
                DrawColoredPolygon([new(-16,-34), new(-23,-29), new(-10,-24),
                    new(0,-27), new(10,-24), new(23,-29), new(16,-34)], brass);
                break;
            case Archetype.Ranger:
                float angle = side < 0 ? Mathf.Pi : 0;
                DrawArc(hand, 16, angle - 1.4f, angle + 1.4f, 24, brass, 3, true);
                DrawLine(hand + new Vector2(side * 3,-16), hand + new Vector2(side * 3,16), Colors.Ivory, 1, true);
                DrawColoredPolygon([new(-10,-41), new(-16,-57), new(8,-46)], Appearance.Mantle);
                DrawLine(new(-10,-29), new(11,-11), new Color("643f2d"), 4);
                break;
            case Archetype.Mage:
                var wand = hand + new Vector2(side * 9,-22);
                DrawLine(hand, wand, brass, 3, true);
                DrawCircle(wand, 6, new Color("9764ff88"));
                DrawCircle(wand, 3, new Color("eedcff"));
                DrawArc(new(0,-38), 16, Mathf.Pi, Mathf.Tau, 32, brass, 1, true);
                DrawCircle(new(0,-57), 3, brass);
                break;
        }
        DrawColoredPolygon([new(0,-27), new(3,-23), new(0,-19), new(-3,-23)], brass);
        var face = new Vector2(0, -37) + _facing * 5;
        DrawCircle(face, 9, new Color("1c1421"));
        DrawLine(face + new Vector2(-4, 0), face + new Vector2(4, 0), new Color("ffe2a0"), 2);
    }
}
