using Godot;

namespace Expedition;

public partial class Waygate : Node2D
{
    public Route Route { get; init; }
    public bool Locked { get; init; }
    public bool Selected { get; set; }
    public string Title => Route switch
    {
        Route.Vigil => "The Vigil",
        Route.Vault => "Ash Vault",
        Route.Gauntlet => "Gauntlet",
        _ => "Eclipse"
    };
    public string Hint => Locked ? "Extract from The Vigil to unlock" : Route switch
    {
        Route.Vigil => "Campaign   ·   Defeat the Warden",
        Route.Gauntlet => "Bank deposits · Backpack at risk",
        Route.Vault => "Dungeon   ·   2–4 chambers",
        _ => "Extra packs   ·   +50% incoming damage   ·   Double gold"
    };

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var tint = new Color(Locked ? "89849a" : Route switch
        {
            Route.Vigil => "ffac58",
            Route.Vault => "65e0db",
            Route.Gauntlet => "ff5045",
            _ => "ce80ff"
        });
        var gold = new Color(Selected ? "ffe6aa" : "ab814f");
        float time = (Time.GetTicksMsec() % 60000) * .002f;
        DrawSetTransform(Vector2.Zero, 0, new(1, .42f));
        DrawCircle(Vector2.Zero, 69, new Color("12101bf2"));
        DrawArc(Vector2.Zero, 65, 0, Mathf.Tau, 64, gold, 2, true);
        DrawArc(Vector2.Zero, 52, 0, Mathf.Tau, 64, tint, Selected ? 4 : 1, true);
        DrawSetTransform(new(0, -48), 0, new(.73f, 1));
        DrawCircle(Vector2.Zero, 60, new Color("15121e"));
        DrawArc(Vector2.Zero, 59, 0, Mathf.Tau, 64, gold, 3, true);
        for (int i = 0; i < 12; i++)
        {
            var point = Vector2.Right.Rotated(i * Mathf.Tau / 12) * 59;
            DrawCircle(point, 4, gold);
        }
        for (int i = 0; i < 7; i++)
        {
            float radius = 50 - i * 6;
            DrawCircle(Vector2.Zero, radius, new Color(tint, Locked ? .018f : .085f));
            if (!Locked)
            {
                float a = time + i * .82f;
                DrawArc(Vector2.Zero, radius, a, a + 3.6f, 40, new Color(tint, 1 - i * .11f), 3, true);
            }
        }
        if (Locked)
        {
            DrawArc(new(0, -6), 10, Mathf.Pi, Mathf.Tau, 24, tint, 4, true);
            DrawRect(new(-14, -7, 28, 20), tint);
        }
        DrawSetTransform(Vector2.Zero);
        DrawRect(new(-88, -149, 176, 31), new Color("12101eef"));
        DrawRect(new(-88, -149, 176, 31), Selected ? gold : tint.Darkened(.4f), false, 1);
        DrawString(ThemeDB.FallbackFont, new(-88, -127), Title + (Locked ? "  ·  Locked" : ""),
            HorizontalAlignment.Center, 176, 17, tint);
    }
}
