using Godot;

public partial class RunPortals : Node2D
{
    internal SurvivalMode Mode = null!;
    internal static readonly Vector2 Down = new(-150,96), Exit = new(150,96);
    internal static bool Near(Vector2 point,Vector2 gate) => point.DistanceSquaredTo(gate)<=76*76;

    public override void _Ready() => ZIndex=Depth.Portal;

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
        float phase = Ui.Reduced ? 0 : Time.GetTicksMsec()*.002f;
        if (GameShell.Lighting && tint!=Colors.Gray)
            DrawTextureRect(Art.Halo,new(center-new Vector2(61,61),new(122,122)),false,new Color(tint,.6f*Ui.Atmosphere));
        DrawCircle(center,34,new Color("111527ce"));
        if (tint==Colors.Gray) Art.Stamp(this,1,center,36,tint);
        DrawArc(center,37,.25f,Mathf.Pi-.25f,32,new Color(Ui.Brass),2);
        DrawArc(center,37,Mathf.Pi+.25f,Mathf.Tau-.25f,32,new Color(Ui.Brass),2);
        if (GameShell.Effects>0 && !Ui.Reduced && tint!=Colors.Gray)
            for (int i=0;i<8;i++)
            {
                float age=(phase*.38f+i*.125f)%1;
                var point=center+new Vector2(Mathf.Sin(i*7+age)*25,15-age*55);
                Art.Stamp(this,3,point,7,new Color(tint,Mathf.Sin(age*Mathf.Pi)));
            }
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
