using Godot;

public partial class PracticeTarget : Node2D
{
    public int Hits { get; private set; }
    private double _flash;

    public void Hit()
    {
        Hits++;
        _flash = .45;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_flash <= 0) return;
        _flash -= delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var center = new Vector2(0, -18);
        DrawLine(new(-15, 1), new(15, 1), new Color("21181a"), 7);
        DrawCircle(center, 20, new Color("291c21"), antialiased: true);
        DrawCircle(center, 17, new Color("e4b56c"), antialiased: true);
        DrawCircle(center, 14, new Color("802639"), antialiased: true);
        DrawCircle(center, 9, new Color("edd3a0"), antialiased: true);
        DrawCircle(center, 5, new Color("982335"), antialiased: true);
        if (_flash > 0)
        {
            var glow = new Color(Colors.Cyan, (float)(_flash / .45));
            DrawArc(center, 34 - (float)_flash * 30, 0, Mathf.Tau, 48, glow, 3, true);
            DrawCircle(center, 17, glow, antialiased: true);
        }
    }
}
