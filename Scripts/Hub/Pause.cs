using Godot;

public partial class GameShell
{
    private bool _mapOpen;

    private void ContinuePlay()
    {
        _overlay.Hide();
        _back = null;
        _mapOpen = false;
        GetTree().Paused = false;
    }

    private void Pause()
    {
        Clear();
        _back = ContinuePlay;
        Ui.Surface(_panel,396,96,488,525);
        Text(464,138,"Paused",32,Ui.Brass);
        Button(464,217,352,"Resume",ContinuePlay,selected:true);
        Button(464,281,352,"Settings",Settings);
        if (_mode == null)
        {
            Button(464,345,352,"Save and return to title…",ConfirmTitle);
            if (_unsaved) Text(440,423,"Save failed. Resume and retry.",16,"ffb28d");
        }
        else
        {
            if (_mode.Trip is { } trip)
                Button(464,345,352,Binding("dungeon_map")+"    Vault map",()=>Map(trip,fromPause:true));
            Button(464,409,352,"Abandon run…",ConfirmAbandon);
            Button(464,473,352,"Return to title…",ConfirmTitle);
            Text(462,547,$"Level {_mode.Run.Level}   •   {_mode.Run.Kills} defeated   •   {_mode.Run.Upgrades.History.Count} upgrades",16,Ui.Muted);
        }
    }

    private void ConfirmTitle()
    {
        Clear();
        _back = Pause;
        Ui.Surface(_panel,305,192,670,336);
        CenterText(640,235,630,"Return to title?",28,Ui.Brass);
        CenterText(640,301,630,_mode == null ? "Your Haven progress will be saved." :
            "End this run and restore the last Haven save.\nAll run rewards, including protected finds, will be discarded.");
        Button(350,407,274,"Cancel",Pause);
        Button(644,407,274,"Return to title",() =>
        {
            if (_mode != null)
            {
                RemoveChild(_mode);
                _mode.QueueFree();
                _mode = null;
            }
            else if (!Save()) { Pause(); return; }
            LeaveHub();
            _message = "";
            MainMenu();
        });
    }

    internal void ConfirmAbandon()
    {
        Clear();
        _back = Pause;
        Ui.Surface(_panel,305,192,670,336);
        Text(350,235,"Abandon this run?",28,Ui.Brass);
        Text(350,301,"You lose unprotected finds and run currency.\nYour original gear and protected items are safe.");
        Button(350,407,274,"Keep playing",ContinuePlay);
        Button(644,407,274,"Abandon",()=>{ ContinuePlay(); _mode!.Abandon(); });
    }

    private void RunSkills(SurvivalMode mode)
    {
        Clear();
        _back = ContinuePlay;
        Text(52,30,"Current skills",28,Ui.Brass);
        Button(996,32,205,"Esc    Close",ContinuePlay);
        var skills = mode.Skills;
        var slots = skills.Slots;
        var hero = Account.Hero;
        for (int i=0;i<slots.Count;i++)
        {
            bool manual = i < slots.ManualCount;
            int x = manual ? 50 : 650;
            int y = 100+(manual ? i : i-slots.ManualCount)*132;
            Ui.Surface(_panel,x,y,575,119);
            string key = manual ? Binding($"skill_{i+1}") : "Auto "+(i-slots.ManualCount+1);
            if (slots[i] is not { } instance) { Text(x+18,y+18,key+"    Empty",16,Ui.Muted); continue; }
            var skill = instance.Definition;
            string source = System.Array.IndexOf(hero.Skills,skill.Id) < 0 ? "Run only" : "Equipped";
            Text(x+18,y+12,$"{key}    {skill.Name}    •    {source}    •    Rank {instance.Rank}",18,manual ? Ui.Brass : Ui.Jade);
            Text(x+18,y+47,skill.Description,16);
            Text(x+18,y+79,$"{skill.Cost} {skills.Rule.Name}    •    {instance.Remaining:F1}s remaining    •    {skill.Tags}",14,Ui.Muted);
        }
        Text(52,646,"Change permanent skills in Haven. Tab during combat shows synergies.",16);
    }

    private void Map(Exploration trip, bool fromPause = false)
    {
        Clear();
        _mapOpen = true;
        _back = fromPause ? Pause : ContinuePlay;
        Text(162,42,"Sunken Vault",28,Ui.Brass);
        Text(162,95,$"Mapped {trip.Seen.Count}/{trip.Map.Rooms.Count}    •    {trip.Current?.Template.Tag}    •    {(trip.Available ? "Extraction open" : "Clear a battle to extract")}",16);
        Button(933,45,181,"Esc    Close",_back);
        _panel.AddChild(new DungeonMap { Run=trip, Player=_mode!.Actor, Position=new(640,360),Expanded=true });
        Text(164,611,"A   Entrance      C   Combat      S   Seal      E   Elite      X   Extraction      F   Final chamber",17,Ui.Jade);
        Text(164,651,"Gold ring   You     •     Teal   Cleared     •     Only discovered rooms are shown.",16,Ui.Muted);
    }
}
