using Godot;
using Expedition;
using System;
using System.IO;
using System.Linq;

public partial class ExpeditionMenuTest : Node
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private ExpeditionTitle _title = null!;
    private int _stage, _ticks;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Directory.CreateDirectory(_folder);
        _title = new ExpeditionTitle
        {
            DirectoryPath = Path.Combine(_folder, "characters"),
            LegacyPath = Path.Combine(_folder, "legacy.json"),
            Bindings = Path.Combine(_folder, "keys"),
            ProcessMode = ProcessModeEnum.Pausable
        };
        new Profile { Name = "Legacy", Gold = 80 }.Save(_title.LegacyPath);
        AddChild(_title);
    }

    private T Find<T>() where T : Node => _title.FindChildren("*", "", true, false).OfType<T>().Last();
    private void Click(string name)
    {
        var button = _title.FindChildren("*", "Button", true, false).OfType<Button>()
            .FirstOrDefault(b => b.IsVisibleInTree() && !b.Disabled && (b.Name == name || b.Text.StartsWith(name)));
        if (button == null) throw new Exception("Missing " + name + " in " + string.Join(", ", _title.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.IsVisibleInTree()).Select(b => b.Name)));
        button.EmitSignal(Button.SignalName.Pressed);
    }

    private void KeyPress(Key key)
    {
        using var input = new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true };
        GetViewport().PushInput(input, true);
    }

    private void Talk(string name)
    {
        var home = Find<Hideout>();
        home.Player.Position = home.GetNode<Resident>(name).Position;
        KeyPress(Key.Space);
        if (!Find<ServicePanel>().Visible) throw new Exception("Service closed");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (++_ticks % 4 != 0) return;
        try
        {
            switch (_stage++)
            {
                case 0: Click("Settings"); break;
                case 1: Click("CameraZoom"); Click("Back"); break;
                case 2: Click("Continue"); break;
                case 3:
                    if (Find<Hideout>().Player.GetNode<Camera2D>("Camera2D").Zoom.X != 1.25f) throw new Exception("Zoom");
                    Talk("Mara");
                    if (Find<ServicePanel>().FindChild("BuyBlade", true, false) is not Button { Disabled: true })
                        throw new Exception("Starter gear unlocked Mara");
                    Click("Gems"); break;
                case 4: Click("LearnFrost"); break;
                case 5: Click("Sell"); break;
                case 6: Click("Leave"); break;
                case 7:
                    var profile = Profile.Load(_title.LegacyPath);
                    if (profile.Gold != 75 || profile.Loadout?.Gems.Single().Active != Skill.Frost) throw new Exception("Gem purchase");
                    Talk("Bram"); Click("Craft"); break;
                case 8: Click("Recycle"); break;
                case 9: Click("Sets"); break;
                case 10: Click("Craft"); Click("Leave"); break;
                case 11: Talk("Chest"); Click("View bank"); break;
                case 12:
                    var bank = Find<Player>().Build.Bank!;
                    if (bank.CanDeposit || bank.MoveFunds(Currency.Gold, true, 1))
                        throw new Exception("Bank accepted a hideout deposit");
                    Click("View chest");
                    Click("DepositGold");
                    if (Find<Player>().Build.Gold != 0) throw new Exception("Chest deposit");
                    Click("Gems"); Click("Leave"); break;
                case 13: KeyPress(Key.I); break;
                case 14: KeyPress(Key.P); break;
                case 15:
                    Click("Talent0");
                    Click("Talent0");
                    Click("Talent0");
                    if (Find<Player>().Build.Rank(0) != 3 || Find<Player>().Build.Points != 0)
                        throw new Exception("Talent training");
                    if (_title.FindChildren("ClassTree", owned: false).OfType<Button>().Any(b => b.IsVisibleInTree()))
                        throw new Exception("Retired class tree visible");
                    Click("Atlas Tree");
                    break;
                case 16: KeyPress(Key.C); break;
                case 17:
                    if (Keybinds.Resolve(new InputEventKey { Keycode = Key.G }) != Command.None)
                        throw new Exception("G should be unbound by default");
                    KeyPress(Key.K); break;
                case 18:
                    if (!Find<GemView>().IsVisibleInTree()) throw new Exception("K should open linked gems");
                    KeyPress(Key.Escape); break;
                case 19: KeyPress(Key.Escape); break;
                case 20:
                    if (!GetTree().Paused) throw new Exception("Pause");
                    Click("Controls"); Click("BindAttack"); KeyPress(Key.B);
                    if (Keybinds.Label(Command.Attack) != "B") throw new Exception("Rebind");
                    Click("Back"); Click("Exit to Main Menu"); Click("Confirm"); break;
                case 21: Click("Continue"); break;
                case 22:
                    var restored = Find<Player>().Build;
                    if (Keybinds.Label(Command.Attack) != "B" || !restored.Skills.Known(Skill.Frost) ||
                        restored.Gold != 0 || restored.Rank(0) != 3 || restored.Amount(Currency.Gold, true) != 75)
                        throw new Exception("Reload");
                    Talk("Chest");
                    Click("WithdrawGold");
                    Click("Leave");
                    if (Profile.Load(_title.LegacyPath).Gold != 75 || restored.Amount(Currency.Gold, true) != 0)
                        throw new Exception("Chest withdrawal");
                    KeyPress(Key.Escape); break;
                case 23: Click("Exit to Main Menu"); Click("Confirm"); break;
                case 24: Click("New Character"); Click("Ranger"); Click("Difficulty"); Click("Enter Refuge"); break;
                case 25:
                    if (Find<Player>().Character.Class != Archetype.Ranger || Find<Player>().Character.Difficulty != Difficulty.Hard)
                        throw new Exception("Creator");
                    KeyPress(Key.Escape); break;
                case 26: Click("Exit to Main Menu"); Click("Confirm"); break;
                case 27: Click("DeleteRun"); Click("DeleteRun"); break;
                case 28:
                    if (!File.Exists(_title.LegacyPath) || Directory.GetFiles(_title.DirectoryPath).Length != 0) throw new Exception("Delete");
                    File.Delete(_title.LegacyPath);
                    File.Delete(_title.Bindings);
                    File.Delete(_title.Bindings + ".display");
                    Directory.Delete(_title.DirectoryPath);
                    Directory.Delete(_folder);
                    GD.Print("PASS title, settings, characters, menus, gem trade, storage, save and reload");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception ex)
        {
            GD.PushError($"Stage {_stage - 1}: {ex}");
            GetTree().Quit(1);
        }
    }
}
