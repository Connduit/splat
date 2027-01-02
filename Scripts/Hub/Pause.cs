using Godot;

public partial class GameShell
{
    private bool _mapOpen;

    internal void ClosePicker()
    {
        if (PickingSlot<0) return;
        _pickerBounds=null;
        _panel.Hide();
        _back=null;
        _ui.Layer=15;
    }

    private void ContinuePlay()
    {
        _pickerBounds=null;
        _panel.Hide();
        _ui.Layer = 15;
        if (_haven != null) _hint.Show();
        _back = null;
        _mapOpen = false;
        GetTree().Paused = false;
    }

    private void Pause()
    {
        Clear(framed:false);
        _back = ContinuePlay;
        Ui.Surface(_panel,396,96,488,525);
        Text(464,138,"Paused",32,Ui.Brass);
        Button(464,217,352,"Resume",ContinuePlay,selected:true);
        Button(464,281,352,"Settings",Settings);
        BuffBarToggle(464,345,352);
        if (_mode == null)
        {
            Button(464,409,352,"Save and Return to Title",()=>{
                if (!Save()) { Pause(); return; }
                LeaveHub();
                _message = "";
                MainMenu();
            });
            if (_unsaved) Text(440,487,"Save failed. Resume and retry.",16,"ffb28d");
        }
        else
        {
            Button(464,409,352,"Abandon Run…",ConfirmAbandon);
            Text(462,505,$"Level {_mode.Run.Level}   •   {_mode.Run.Kills} defeated   •   {_mode.Run.Upgrades.History.Count} upgrades",16,Ui.Muted);
        }
    }

    internal void ConfirmExit(System.Action exit)
    {
        Clear(framed:false);
        _back = ContinuePlay;
        Ui.Surface(_panel,305,220,670,268);
        Text(350,255,"Return to Haven?",28,Ui.Brass);
        Text(350,316,"Completing extraction ends this run and banks your finds.");
        if (_mode is {} mode && mode.Run.Definition.Type==DungeonType.Delve)
        {
            int xp=Account.PermanentXp(ExitReason.Extracted,mode.Run,mode.Hard || mode.Challenge!=null,false);
            Text(350,349,$"Depth {mode.Run.FloorsCleared}   •   +{xp:N0} permanent XP on extraction",17,Ui.Jade);
        }
        Button(350,390,274,"Stay",ContinuePlay,selected:true);
        Button(644,390,274,"Extract",()=>{
            if (!_panel.Visible) return;
            ContinuePlay();
            exit();
        });
    }

    internal void ConfirmAbandon()
    {
        Clear(framed:false);
        _back = Pause;
        Ui.Surface(_panel,305,192,670,336);
        Text(350,235,"Abandon this run?",28,Ui.Brass);
        Text(350,301,"You lose unprotected finds and run currency.\nYour original gear and protected items are safe.");
        Button(350,407,274,"Keep Playing",ContinuePlay,selected:true);
        Button(644,407,274,"Abandon",()=>{ ContinuePlay(); _mode!.Abandon(); });
    }

    private void Map(Exploration trip)
    {
        Clear();
        _mapOpen = true;
        _back = ContinuePlay;
        Text(162,42,trip.Definition.Region.Name+"   /   "+trip.Definition.Name,28,Ui.Brass);
        Text(162,95,$"Mapped {trip.Seen.Count}/{trip.Map.Rooms.Count}    •    {trip.Current?.Template.Tag}    •    {(trip.Available ? "Extraction open" : RouteCard.Get(trip.Definition.Type).Exit)}",16);
        _panel.AddChild(new DungeonMap { Run=trip, Player=_mode!.Actor, Position=new(640,360),Expanded=true });
        Text(164,611,"A   Entrance      C   Combat      S   Seal      E   Elite      X   Extraction      F   Final chamber",17,Ui.Jade);
        Text(164,651,"Gold ring   You     •     ?   Discovery     •     Teal   Cleared     •     Only discovered rooms are shown.",16,Ui.Muted);
    }
}
