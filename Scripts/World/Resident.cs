using Godot;

public enum Service { Merchant, Smith, Caller, Chest }

public partial class Resident : Node2D
{
    public Service Role { get; init; }
    public string Title => Role switch
    {
        Service.Chest => "Storage chest",
        Service.Merchant => "Mara · Merchant",
        Service.Caller => "Vey · Wave Caller",
        _ => "Bram · Smith"
    };
    public System.Action<Service>? Talk { get; init; }
    private Player _player = null!;
    private bool _near;

    public override void _Ready() => _player = GetNode<Player>("../Player");

    public override void _Process(double delta)
    {
        bool near = GlobalPosition.DistanceTo(_player.GlobalPosition) <= 82;
        if (near == _near) return;
        _near = near;
        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_player.GetNode<MovementInput>("MovementInput").MenuOpen || !input.IsPressed() || input.IsEcho()) return;
        var action = Keybinds.Resolve(input);
        if (action == Command.Move && input is InputEventMouseButton click)
        {
            var point = GetGlobalTransformWithCanvas().AffineInverse() * click.Position;
            if (!new Rect2(-25,-54,50,65).HasPoint(point) &&
                !new Rect2(-80,-82,160,28).HasPoint(point)) return;
        }
        else if (!_near || action != Command.Interact) return;
        GetViewport().SetInputAsHandled();
        _player.GetNode<MovementInput>("MovementInput").Stop();
        Talk?.Invoke(Role);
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
        DrawArc(Vector2.Zero, 24, 0, Mathf.Tau, 40, _near ? gold : robe, 2, true);
        DrawSetTransform(Vector2.Zero);
        if (Role == Service.Chest)
        {
            DrawRect(new Rect2(-25,-34,50,34), new Color("7c4131"));
            DrawRect(new Rect2(-25,-34,50,34), gold, false, 2);
            DrawLine(new(-24,-21), new(24,-21), gold, 2);
            foreach (int x in new[] {-17,17}) DrawLine(new(x,-33),new(x,-1),gold,3);
            DrawRect(new Rect2(-4,-23,8,10),gold);
        }
        else DrawResident(robe, gold);
        DrawRect(new Rect2(-80,-82,160,26),new Color("110f19de"));
        if (_near) DrawRect(new Rect2(-80,-82,160,26), gold, false, 1);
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
