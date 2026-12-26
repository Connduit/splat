using Expedition;
using Godot;
using System;
using System.IO;
using System.Linq;

public partial class RefugeTest : Node
{
    private readonly string _save = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
    private Refuge _game = null!;
    private int _stage, _ticks;

    public override void _Ready()
    {
        _game = new Refuge { SavePath = _save };
        AddChild(_game);
    }

    private T? Find<T>() where T : Node =>
        _game.FindChildren("*", "", true, false).OfType<T>().FirstOrDefault();

    private void Press(string prefix)
    {
        var button = _game.FindChildren("*", "Button", true, false).OfType<Button>()
            .First(b => b.Text.StartsWith(prefix) && !b.Disabled);
        button.EmitSignal(Button.SignalName.Pressed);
        _stage++;
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            if (++_ticks > 120) throw new InvalidOperationException($"Timeout at {_stage}");
            if (_ticks % 3 != 0) return;
            switch (_stage)
            {
                case 0: Press("The Vigil"); break;
                case 1:
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.Escape, Pressed = true });
                    _stage++;
                    break;
                case 2: Press("Resume"); break;
                case 3:
                    // Fast-forward the fight only. ExpeditionTest exercises the real combat loop.
                    var fight = Find<FieldView>()!.Fight;
                    fight.Enemies.Clear();
                    fight.Tick(4, Vector2.Zero, Vector2.Up, false);
                    fight.Enemies.Clear();
                    fight.Run.Loot.Add(Relic.Make(new Random(33), 1));
                    fight.Run.Gold = 40;
                    fight.Run.Kills = 12;
                    Find<Walker>()!.Position = fight.Map.Gate;
                    _game._UnhandledKeyInput(new InputEventKey { Keycode = Key.E, Pressed = true });
                    _stage++;
                    break;
                case 4: Press("Return to refuge"); break;
                case 5: Press("Vitality"); break;
                case 6: Press("Armory"); break;
                case 7: Press("Equip"); break;
                case 8: Press("Spell Power"); break;
                case 9:
                    if (Profile.Load(_save).Weapon?.Socket != Support.SpellPower)
                        throw new InvalidOperationException("Socket failed");
                    Press("Deposit");
                    break;
                case 10: Press("Show bank"); break;
                case 11:
                    var loaded = Profile.Load(_save);
                    if (!loaded.Maps || loaded.Vitality != 1 || loaded.Gold != 34 ||
                        loaded.Weapon != null || loaded.Bank.Single().Socket != Support.SpellPower)
                        throw new InvalidOperationException("Bank transfer failed");
                    Press("Withdraw");
                    break;
                case 12:
                    if (Profile.Load(_save).Pack.Single().Socket != Support.SpellPower)
                        throw new InvalidOperationException("Withdrawal failed");
                    File.Delete(_save);
                    GD.Print("PASS Refuge UI, pause, gate, extraction, passive, equip, socket, bank and reload");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"Stage {_stage}: {ex}");
            GetTree().Quit(1);
        }
    }
}
