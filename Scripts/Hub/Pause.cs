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
        if (_mode == null)
        {
            Button(464,345,352,"Save and Return to Title",()=>{
                if (!Save()) { Pause(); return; }
                LeaveHub();
                _message = "";
                MainMenu();
            });
            if (_unsaved) Text(440,423,"Save failed. Resume and retry.",16,"ffb28d");
        }
        else
        {
            if (_mode.Trip is { } trip)
                Button(464,345,352,Binding("dungeon_map")+"    Dungeon map",()=>Map(trip));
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

    private void RunSkills(SurvivalMode mode)
    {
        Clear(framed:false);
        _back = ContinuePlay;
        Text(52,30,"Current Skills",28,Ui.Brass);
        Button(996,32,205,"Esc    Close",ContinuePlay);
        var skills = mode.Skills;
        var slots = skills.Slots;
        var hero = Account.Hero;
        for (int i=0;i<slots.Count;i++)
        {
            bool manual = i < slots.ManualCount;
            int x = manual ? 32 : 672;
            int y = 100+(manual ? i : i-slots.ManualCount)*132;
            Ui.Surface(_panel,x,y,575,119);
            string key = manual ? Binding($"skill_{i+1}") : "Auto "+(i-slots.ManualCount+1);
            if (slots[i] is not { } instance) { Text(x+18,y+18,key+"    Empty",16,Ui.Muted); continue; }
            var skill = instance.Definition;
            string source = System.Array.IndexOf(hero.Skills,skill.Id) < 0 ? "Run only" : "Equipped";
            _panel.AddChild(new TextureRect { Texture=Art.Icon(Art.Glyph(skill.Id)), Position=new(x+530,y+10) });
            Text(x+18,y+12,$"{key}    {skill.Name}    •    {source}    •    Rank {instance.Rank}",18,manual ? Ui.Brass : Ui.Jade);
            Text(x+18,y+38,SkillSystem.CastSummary(skill),14);
            var price = skills.PaymentFor(skill);
            string state = instance.Remaining>0 ? $"{instance.Remaining:F1}s remaining" :
                skills.SkeletonStatus(skill) ?? skills.Unavailable(skill,price) ?? (instance.Waiting ? "Waiting for target" : "Ready");
            Text(x+18,y+58,$"{price.Summary(skill)}   •   {state}",13,Ui.Muted);
            Text(x+18,y+77,skills.Describe(instance),13,Ui.Jade);
        }
        Text(32,646,"Change permanent skills in Haven.",16);
        Text(672,646,"Tab during combat shows synergies.",16);
        Ui.Pair(_panel,640);
    }

    private void Map(Exploration trip)
    {
        Clear();
        _mapOpen = true;
        _back = ContinuePlay;
        Text(162,42,trip.Definition.Region.Name+"   /   "+trip.Definition.Name,28,Ui.Brass);
        Text(162,95,$"Mapped {trip.Seen.Count}/{trip.Map.Rooms.Count}    •    {trip.Current?.Template.Tag}    •    {(trip.Available ? "Extraction open" : RouteCard.Get(trip.Definition.Type).Exit)}",16);
        Button(933,45,181,"Esc    Close",ContinuePlay);
        _panel.AddChild(new DungeonMap { Run=trip, Player=_mode!.Actor, Position=new(640,360),Expanded=true });
        Text(164,611,"A   Entrance      C   Combat      S   Seal      E   Elite      X   Extraction      F   Final chamber",17,Ui.Jade);
        Text(164,651,"Gold ring   You     •     ?   Discovery     •     Teal   Cleared     •     Only discovered rooms are shown.",16,Ui.Muted);
    }
}
