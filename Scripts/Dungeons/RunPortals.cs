using Godot;

public partial class RunPortals : Node2D
{
    internal SurvivalMode Mode = null!;
    internal static readonly Vector2 Down = new(-150,96), Exit = new(150,96);
    internal static bool Near(Vector2 point,Vector2 gate) => point.DistanceSquaredTo(gate)<=76*76;

    public override void _Ready() => ZIndex=3;

    public override void _Process(double delta)
    {
        bool show=Mode.Trip?.Choosing==true || Mode.Run.AtLanding || Mode.Trip?.Current?.Template.Kind is RoomKind.Final or RoomKind.Extraction;
        if (show || Visible) QueueRedraw();
        Visible=show;
    }

    public override void _Draw()
    {
        if (Mode.Trip is { Choosing:true } branch)
        {
            Gate(branch.Altar(0),"Epic trial",Colors.SkyBlue);
            Gate(branch.Altar(1),"Legendary trial",Colors.Gold);
            return;
        }
        if (Mode.Run.AtLanding)
        {
            Gate(Down,"Descend",Colors.SkyBlue);
            if (Mode.Run.CanBank) Gate(Exit,"Extract to Haven",Colors.Gold);
        }
        if (Mode.Trip is { Current: {} room } trip)
        {
            bool final = room.Template.Kind==RoomKind.Final && trip.Definition.Exit.Completion;
            if (!final && room.Template.Kind!=RoomKind.Extraction) return;
            bool open = final ? trip.Ready : trip.Available;
            Gate(room.Center,open ? "Return to Haven" : "Gate Locked",open ? Colors.Gold : Colors.Gray);
        }
    }

    private void Gate(Vector2 center,string label,Color tint)
    {
        float phase = Time.GetTicksMsec()*.002f;
        DrawCircle(center,34,new Color("111527ce"));
        DrawCircle(center,34,tint,false,2);
        for (int i=0;i<3;i++)
        {
            float angle=phase+i*Mathf.Tau/3;
            DrawArc(center,27,angle,angle+1.5f,24,tint,3);
        }
        if (tint!=Colors.Gray && Near(Mode.Actor.Position,center)) label=GameShell.Binding("interact")+"   "+label;
        DrawString(ThemeDB.FallbackFont,center-new Vector2(110,47),label,HorizontalAlignment.Center,220,16,tint);
    }
}
