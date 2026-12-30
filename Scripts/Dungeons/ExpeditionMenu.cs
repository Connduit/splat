using Godot;
using System;
using System.Linq;

public partial class SurvivalMode
{
    private static readonly SessionVault SandboxVault = new();
    private readonly SessionVault _instance = new();
    private SessionVault Vault => Game == null ? SandboxVault : _instance;
    private Exploration? _trip;
    private int _selectedSeed;
    private int _teleport;

    private void Selection()
    {
        Text("SPLAT    /    Choose a dungeon", 32);
        Text("Survival   •   Survive and defeat the Hollow King.\nSunken Vault   •   Clear a battle, then extract at X or press on to F.", 17);
        Text($"WASD move   •   Mouse attack   •   Z Fireball\n{GameShell.Binding("interact")} pick up   •   I inventory and secure slot   •   Interact at gate to leave", 16);
        ShortSurvival = false;
        Button("5 min    Easy Survival • fewer rare drops", () => { ShortSurvival = true; NewRun(true); });
        Button("Enter    10 min    Classic Survival", Start);
        Button("D    Sunken Vault", () => Explore(_selectedSeed));
        Text($"Session vault   •   {Vault.Count} items    {Vault.Gold} gold    {Vault.Iron} iron", 16);
        var seed = new SpinBox { MinValue = 0, MaxValue = int.MaxValue, Value = _selectedSeed,
            Prefix = "Vault seed", Suffix = "(0 random)", CustomMinimumSize = new(480,38) };
        seed.ValueChanged += value => _selectedSeed = (int)value;
        _menu.AddChild(seed);
        Button("Y    Open training sandbox", Sandbox);
    }

    public void Explore(int seed) => NewRun(true, DungeonType.Exploration, seed == 0 ? Random.Shared.Next() : seed);

    private void ExpeditionHud(Exploration trip)
    {
        string pending = string.Join("  •  ", trip.Definition.Goals.Where(g => !trip.Done.Contains(g)).Select(g => g switch
        {
            Goal.ClearCombat => "Fight C", Goal.ReachGate => "Gate X", Goal.CollectSeal => "Seal S",
            Goal.DefeatElite => "Elite E", _ => "Final F"
        }));
        _clock.Text = Clock(trip.Elapsed);
        string details=trip.Definition.Type switch
        {
            DungeonType.Expedition=>$"{trip.Caches} caches  •  Pressure {trip.Pressure}",
            DungeonType.Hunt=>trip.Definition.Contract?.Trial?.Arena ?? Region.Sovereign,
            _=>$"Pressure {trip.Pressure}"
        };
        _hud.Text = $"{trip.Definition.Name}   •   {details}   •   {GameShell.Binding("dungeon_map")} Map\n{trip.Prompt}\n" +
            (trip.Ready ? "Return to F to finish" : pending.Replace("  •  ","  ·  "));
    }

    private void Results(Exploration trip)
    {
        var result = trip.Result!;
        Text(result.Reason switch
        {
            ExitReason.Extracted => "Extraction successful", ExitReason.Completed => "Dungeon complete",
            ExitReason.Death => "Defeated", _ => "Run abandoned"
        }, 32);
        Text($"{Clock(trip.Elapsed)}   •   {Run.Kills} kills   •   {trip.Seen.Count} rooms   •   Level {trip.FinalLevel}   •   Seed {Run.Seed}", 17);
        Text($"{Region.Name} / {trip.Definition.Name}   •   {trip.Definition.Goals.Count(trip.Done.Contains)}/{trip.Definition.Goals.Count} goals   •   Pressure {trip.Pressure}   •   {trip.Caches} caches",16);
        if (trip.Resolved) Text((result.Reason is ExitReason.Extracted or ExitReason.Completed ? "Recovered" : "Lost")+" fragment   /   "+trip.Event!.Name,15);
        if (trip.Conquered) Text($"{trip.Trial!.Name} trial • "+(result.Reason is ExitReason.Completed or ExitReason.Extracted ?
            "Regional record secured" : "Record lost"),15);
        RewardColumns(result);
        if (Game != null) Commit(result);
        else
        {
            Button("Enter    New route", () => NewRun(true,trip.Definition.Type));
            Button("Esc    Dungeon selection", () => NewRun(false));
        }
        _hud.Text = "";
        _inspect.GetParent<Control>().Hide();
        foreach (var node in _arena.GetChildren())
            if (node is CanvasLayer layer && layer.Layer != BattleHud.HudLayer) layer.Hide();
        _crypt.ProcessMode = ProcessModeEnum.Disabled;
    }

    private bool ExpeditionInput(InputEventKey key, Exploration trip)
    {
        if (trip.Result != null)
        {
            if (key.Keycode == Key.Enter) NewRun(true,trip.Definition.Type);
            else if (key.Keycode == Key.Escape) NewRun(false);
            else if (key.Keycode == Key.N) NewRun(true,trip.Definition.Type,Run.Seed);
            return true;
        }
        if (Run.State != RunState.Active) return key.Keycode == Key.N;
        var player = _crypt.GetNode<Player>("Player");
        switch (key.Keycode)
        {
            case Key.N when key.ShiftPressed: trip.Abandon(); break;
            case Key.N: break;
            case Key.End: player.Body.Receive(new(99, DamageType.Poison, 100000, 0, 1), 1); break;
            case Key.Bracketright:
            case Key.Bracketleft:
                int count = trip.Map.Rooms.Count;
                _teleport = (_teleport + (key.Keycode == Key.Bracketright ? 1 : -1) + count) % count;
                player.Position = trip.Map.Rooms[_teleport].Center;
                break;
            case Key.Backslash: trip.DebugGoals(); break;
            case Key.Semicolon: trip.DebugGate(); break;
            case Key.Comma: trip.Revealed = !trip.Revealed; break;
            default: return false;
        }
        return true;
    }
}
