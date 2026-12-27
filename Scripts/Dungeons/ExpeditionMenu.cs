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
        Text("Survival   •   Hold the crypt for ten minutes and defeat the Ash King.\nSunken Vault   •   Clear a battle, then extract at X or press on to F.", 17);
        Text("WASD move   •   Space dodge   •   Mouse attack   •   Z Fireball\nF pick up   •   I inventory and secure slot   •   Enter at gate to leave", 16);
        Button("Enter    Survival", Start);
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
        var gear = _crypt.GetNode<Player>("Player").Gear;
        string pending = string.Join("  •  ", trip.Definition.Goals.Where(g => !trip.Done.Contains(g)).Select(g => g switch
        {
            Goal.ClearCombat => "Clear C", Goal.ReachGate => "Find X", Goal.CollectSeal => "Take seal at S",
            Goal.DefeatElite => "Kill warden at E", _ => "Clear F"
        }));
        _hud.Text = $"{trip.Definition.Name}   •   {Clock(trip.Elapsed)}   Pressure {trip.Pressure}   Lv {Run.Level}   XP {Run.Experience}/{Run.Required}   Enemies {trip.Remaining}\n" +
            $"At risk {gear.RiskCount}    Secure {gear.Secure.Count}/{gear.SecureCapacity}    •    {trip.Prompt}\n" +
            (trip.Ready ? "Return to F to complete the vault" : pending);
    }

    private void Results(Exploration trip)
    {
        var result = trip.Result!;
        Text(result.Reason switch
        {
            ExitReason.Extracted => "EXTRACTED", ExitReason.Completed => "VAULT COMPLETE",
            ExitReason.Death => "DEATH", _ => "ABANDONED"
        }, 32);
        Text($"{Clock(trip.Elapsed)}   •   {Run.Kills} kills   •   {trip.Seen.Count} rooms   •   Level {trip.FinalLevel}   •   Seed {Run.Seed}", 17);
        Text($"{trip.Done.Count}/{trip.Definition.Goals.Count} objectives   •   {trip.Cleared.Count} encounters cleared", 16);
        static string Names(System.Collections.Generic.IReadOnlyList<Item> items) =>
            string.Join("\n", items.Select(i => $"{i.Quality} {i.Definition.Name}").Chunk(4)
                .Select(row => string.Join("   /   ", row)));
        Text($"Extracted {result.Extracted.Count}    {Names(result.Extracted)}\nProtected {result.Protected.Count}    {Names(result.Protected)}\nLost {result.Lost.Count}    {Names(result.Lost)}", 14);
        Text($"Kept {result.Gold} gold and {result.Iron} iron   •   Lost {result.LostGold} gold and {result.LostIron} iron", 16);
        if (Game != null) Commit(result);
        else
        {
            Button("Enter    New random vault", () => Explore(0));
            Button("Esc    Dungeon selection", () => NewRun(false));
        }
        _hud.Text = "";
        _inspect.GetParent<Control>().Hide();
        _crypt.Hide();
        foreach (var node in _arena.GetChildren())
            if (node is CanvasLayer layer) layer.Hide();
        _crypt.ProcessMode = ProcessModeEnum.Disabled;
    }

    private bool ExpeditionInput(InputEventKey key, Exploration trip)
    {
        if (trip.Result != null)
        {
            if (key.Keycode == Key.Enter) Explore(0);
            else if (key.Keycode == Key.Escape) NewRun(false);
            else if (key.Keycode == Key.N) Explore(Run.Seed);
            return true;
        }
        if (Run.State != RunState.Active) return key.Keycode == Key.N;
        var player = _crypt.GetNode<Player>("Player");
        switch (key.Keycode)
        {
            case Key.Enter: trip.Request(); break;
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
