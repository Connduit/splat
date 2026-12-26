using Godot;

public enum Service { Merchant, Smith, Caller, Chest, Portal }

public partial class Resident : Node2D
{
    public Service Role { get; init; }
    public string? Caption { get; init; }
    public string Title => Caption ?? Role switch
    {
        Service.Portal => "World Buff Portal",
        Service.Chest => "Storage chest",
        Service.Merchant => "Mara · Merchant",
        Service.Caller => "Vey · Wave Caller",
        _ => "Bram · Smith"
    };
    public bool Selected { get; private set; }

    public void Select(bool selected)
    {
        if (Selected == selected) return;
        Selected = selected;
        QueueRedraw();
    }

    public bool HitTest(Vector2 cursor)
    {
        var point = GetGlobalTransformWithCanvas().AffineInverse() * cursor;
        return new Rect2(-25,-54,50,65).HasPoint(point) ||
            new Rect2(-80,-82,160,26).HasPoint(point);
    }

    public override void _Draw()
    {
        var gold = new Color("f5cc88");
        var robe = new Color(Role switch
        {
            Service.Merchant => "b97937", Service.Caller => "316c96", _ => "83628f"
        });
        DrawSetTransform(Vector2.Zero, 0, new(1,.45f));
        DrawCircle(Vector2.Zero, 24, new Color("0e0b13aa"));
        DrawArc(Vector2.Zero, 24, 0, Mathf.Tau, 40, Selected ? gold : robe, 2, true);
        DrawSetTransform(Vector2.Zero);
        if (Role == Service.Portal)
        {
            DrawSetTransform(new(0,-26), 0, new(.78f,1));
            DrawCircle(Vector2.Zero, 27, new Color("211539"));
            DrawCircle(Vector2.Zero, 26, Selected ? gold : new Color("bb8fff"), false, 3, true);
            for (int i = 0; i < 4; i++)
                DrawArc(Vector2.Zero, 21 - i * 5, i * 1.7f, i * 1.7f + 4.6f, 32, new Color("8bddff"), 3, true);
            DrawSetTransform(Vector2.Zero);
        }
        else if (Role == Service.Chest)
        {
            DrawRect(new Rect2(-25,-34,50,34), new Color("7c4131"));
            DrawRect(new Rect2(-25,-34,50,34), gold, false, 2);
            DrawLine(new(-24,-21), new(24,-21), gold, 2);
            foreach (int x in new[] {-17,17}) DrawLine(new(x,-33),new(x,-1),gold,3);
            DrawRect(new Rect2(-4,-23,8,10),gold);
        }
        else DrawResident(robe, gold);
        DrawRect(new Rect2(-80,-82,160,26),new Color("110f19de"));
        if (Selected) DrawRect(new Rect2(-80,-82,160,26), gold, false, 1);
        DrawString(ThemeDB.FallbackFont,new(-80,-64),Title,
            HorizontalAlignment.Center,160,15,gold);
    }

    private void DrawResident(Color robe, Color gold)
    {
        DrawColoredPolygon([new(-19,0),new(-12,-35),new(12,-35),new(19,0)], robe);
        DrawCircle(new(0,-39), 12, robe.Lightened(.25f));
        DrawCircle(new(0,-36), 8, new Color("40252d"));
        DrawLine(new(-4,-37),new(4,-37),gold,2);
        DrawLine(new(-13,-17),new(13,-17),gold,3);
        if (Role == Service.Merchant)
        {
            DrawCircle(new(15,-15),10,new Color("69412b"));
            DrawCircle(new(15,-15),5,gold);
        }
        else
        {
            DrawLine(new(18,-2),new(18,-40),gold,3);
            if (Role == Service.Caller)
            {
                DrawCircle(new(18,-43), 11, new Color("7ddcff55"));
                DrawCircle(new(18,-43), 6, new Color("acfaff"));
            }
            else DrawRect(new Rect2(7,-43,23,11),new Color("bdb5c7"));
        }
    }
}
