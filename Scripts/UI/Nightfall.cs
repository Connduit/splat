using Godot;

// Fixed design canvas centered by the menu's layout container.
public partial class Nightfall : Control
{
    public override void _Draw()
    {
        var moon = new Vector2(340, 276);
        var amber = new Color("ffbc73");
        for (int radius = 420; radius >= 120; radius -= 5)
            DrawCircle(moon, radius, new Color(.97f, .32f, .14f, .009f));
        DrawCircle(moon, 121, amber);
        DrawCircle(moon + new Vector2(2,-4), 118, new Color("221822"));
        DrawArc(moon, 144, 0, Mathf.Tau, 160, new Color("ad714d"), 1, true);
        for (int i = 0; i < 48; i++)
        {
            Vector2 ray = Vector2.Right.Rotated(i * Mathf.Tau / 48);
            DrawLine(moon + ray * 144, moon + ray * (i % 6 == 0 ? 160 : 148), amber);
        }

        var random = new RandomNumberGenerator { Seed = 9 };
        for (int layer = 0; layer < 3; layer++)
        {
            Color rock = new Color("392531").Darkened(layer * .31f);
            for (int x = 0; x < 700; x += 32)
            {
                float y = 440 + layer * 68 - Mathf.Abs(x - 340) * .44f + random.RandfRange(-36, 36);
                DrawColoredPolygon([new(x-90,720), new(x,y), new(x+128,720)], rock);
            }
        }
        foreach (int x in new[] { 96, 152, 528, 584 })
        {
            int y = x is 96 or 584 ? 191 : 296;
            DrawRect(new Rect2(x-18,y,36,720-y), new Color("110f18"));
            DrawColoredPolygon([new(x-24,y),new(x,y-96),new(x+24,y)], new Color("110f18"));
            for (int j = 0; j < 3; j++)
                DrawRect(new Rect2(x-2,y+22+j*41,4,18), new Color("d67a46"));
        }
        for (int i = 0; i < 110; i++)
            DrawCircle(new(random.RandfRange(18,666),random.RandfRange(70,681)),
                random.RandfRange(.5f,1.8f), new Color("d58c5e"));
        DrawRect(new Rect2(680,0,600,720), new Color("100f17"));
        DrawLine(new(680,0),new(680,720),new Color("70513d"));
        DrawRect(new Rect2(18,18,1244,684),new Color("73543e"),false,1);
    }
}
