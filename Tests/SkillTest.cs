using Godot;
using System;
using System.Linq;

public partial class SkillTest : Node
{
    private int _tick;

    private void Press(Key key, bool down = true) => GetViewport().PushInput(
        new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var crypt = GetNode<Crypt>("Crypt");
            var player = crypt.GetNode<Player>("Player");
            var build = player.Build;
            var book = build.Skills;
            var mob = crypt.GetNodeOrNull<Hollow>("North");
            void Aim(Vector2 point) => GetViewport().PushInput(new InputEventMouseMotion
                { Position = player.GetCanvasTransform() * point }, true);
            switch (_tick++)
            {
                case 0:
                    foreach (var enemy in crypt.GetChildren().OfType<Hollow>()) enemy.SetPhysicsProcess(false);
                    mob!.Position = new(50,96);
                    mob.Health.Reset(60);
                    if (build.BuySkill(Skill.Mend)) throw new Exception("Bought without gold");
                    if (Enum.GetValues<Skill>().Any(book.Known) || Enumerable.Range(0, SkillBook.Keys.Length).Any(i => book[i] != null))
                        throw new Exception("New character started with skills");
                    if (book.Power(Skill.Frost, Attributes.For(Archetype.Mage), 10) != 19 ||
                        book.Power(Skill.Lance, Attributes.For(Archetype.Ranger), 10) != 26)
                        throw new Exception("Attribute scaling");
                    build.Toggle(build.Items[2]);
                    build.Toggle(build.Items[4]);
                    build.CollectGold(41);
                    foreach (var skill in new[] { Skill.Frost, Skill.Lance, Skill.Mend, Skill.Rush, Skill.Inferno })
                        if (!build.BuySkill(skill)) throw new Exception("Purchase failed");
                    if (build.Gold != 0 || book.SlotOf(Skill.Inferno) != -1) throw new Exception("Full bar");
                    break;
                case 3:
                    Press(Key.Q);
                    break;
                case 5:
                    if (!mob!.Chilled || mob.Health.Current != 44 || player.Mana.Current != 38)
                        throw new Exception("Frost nova");
                    break;
                case 122:
                    if (mob!.Health.Current != 44) throw new Exception("Early repeat");
                    break;
                case 125:
                    Press(Key.Q,false);
                    if (mob!.Health.Current != 28) throw new Exception("Held skill");
                    book.Equip(Skill.Frost,1);
                    if (book[0] != Skill.Lance || book.Remaining(Skill.Frost) <= 0) throw new Exception("Swap");
                    Aim(new(300,96));
                    Press(Key.Q);
                    Press(Key.Q,false);
                    break;
                case 128:
                    if (mob!.Health.Current != 4) throw new Exception("Lance");
                    player.Health.SetCurrent(30);
                    Press(Key.R);
                    Press(Key.R,false);
                    break;
                case 131:
                    if (player.Health.Current != 75) throw new Exception("Mend");
                    book.Equip(Skill.Inferno,1);
                    player.Mana.SetCurrent(0);
                    Press(Key.E);
                    break;
                case 135:
                    if (mob == null || book.Remaining(Skill.Inferno) > 0) throw new Exception("Mana gate");
                    player.Mana.SetCurrent(50);
                    Aim(mob.Position);
                    break;
                case 139:
                    Press(Key.E,false);
                    if (mob != null || build.Experience != 70) throw new Exception("Inferno rewards");
                    Aim(new(0,-80));
                    Press(Key.F);
                    Press(Key.F,false);
                    break;
                case 142:
                    if (player.Position.Y is < 32 or > 35) throw new Exception($"Rush collision {player.Position}");
                    book.Tick(1);
                    var armor = build.Worn(GearSlot.Armor)!;
                    book.Remove(armor, 2);
                    if (!book.Socket(armor, 2, new Gem(null, Support.Thrift))) throw new Exception("Thrift");
                    var pool = new ResourcePool(5);
                    if (!book.TrySpend(Skill.Lance, pool) || pool.Current != 0) throw new Exception("Mana");
                    book.Remove(armor, 0);
                    book.Socket(armor, 0, new Gem(null, Support.Haste));
                    if (Math.Abs(book.Effective(Skill.Lance).Cooldown - .6) > .001 ||
                        book.Effective(Skill.Lance).Mana != 7 || book.Remaining(Skill.Lance) <= 0)
                        throw new Exception("Stacked supports");
                    build.CollectGold(100);
                    if (!build.Forge(armor)) throw new Exception("Upgrade");
                    var improved = book.Source(Skill.Lance)!;
                    if (improved.SocketCount != 4 || book.Socket(improved, 3, new Gem(null, Support.Haste)) ||
                        !book.Socket(improved, 3, new Gem(null, Support.Empower)) ||
                        book.Power(Skill.Lance, player.Stats, 10) != 31) throw new Exception("Socket upgrade");
                    build.Toggle(improved);
                    if (book.Source(Skill.Lance) != null || !book.Known(Skill.Lance) ||
                        book.SlotOf(Skill.Lance) >= 0 || book.TrySpend(Skill.Lance, player.Mana))
                        throw new Exception("Unequipped skill");
                    build.Toggle(improved);
                    if (!book.Socket(improved, 0, new Gem(Skill.Lance)) || book.Remaining(Skill.Lance) <= 0)
                        throw new Exception("Resocket reset cooldown");
                    GD.Print("PASS skill purchase, swap, cooldown, hold, mana, damage, healing, rush and XP");
                    GetTree().Quit();
                    break;
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
