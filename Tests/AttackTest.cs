using Godot;
using System;
using System.Linq;

public partial class AttackTest : Node
{
    private int _tick;

    private void Aim(Player player, Vector2 target, bool pressed = true)
    {
        GetViewport().PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Right, Pressed = pressed,
            Position = player.GetCanvasTransform() * target
        }, true);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var crypt = GetNode<Crypt>("Crypt");
            var player = crypt.GetNode<Player>("Player");
            var near = crypt.GetNode<Hollow>("East");
            var far = crypt.GetNodeOrNull<Hollow>("West");
            var side = crypt.GetNode<Hollow>("North");
            switch (_tick++)
            {
                case 0:
                    foreach (var mob in crypt.GetChildren().OfType<Hollow>()) mob.SetPhysicsProcess(false);
                    near.Position = new(120,96);
                    far!.Position = new(300,96);
                    side.Position = new(300,152);
                    if (player.Character.Stats != new Attributes(15, 10, 5) || player.Health.Maximum != 110)
                        throw new Exception("Warrior stats failed");
                    player.Configure(Hero.Default with { Class = Archetype.Ranger });
                    if (player.Character.Stats != new Attributes(10, 15, 5) || player.Health.Maximum != 100 ||
                        player.Mana.Maximum != 50 || player.MovementSpeed != 250)
                        throw new Exception("Ranger stats failed");
                    break;
                case 3:
                    Aim(player, far!.Position);
                    break;
                case 32:
                    Aim(player, far!.Position, false);
                    if (near.Health.Current != 10 || far!.Health.Current != 10 || side.Health.Current != side.MaxHealth)
                        throw new Exception("Piercing line or repeat failed");
                    player.Configure(Hero.Default with { Class = Archetype.Mage });
                    break;
                case 60:
                    Aim(player, far!.Position);
                    Aim(player, far!.Position, false);
                    break;
                case 63:
                    if (far != null || near.Health.Current != 10 || side.Health.Current != side.MaxHealth - 10 ||
                        player.Build.Experience != 40) throw new Exception("Burst area or kill reward failed");
                    near.Position = new(0,-65);
                    break;
                case 102:
                    Aim(player, near.Position);
                    Aim(player, near.Position, false);
                    break;
                case 143:
                    player.Configure(Hero.Default with { Class = Archetype.Ranger });
                    Aim(player, near.Position);
                    break;
                case 145:
                    if (near.Health.Current != 10) throw new Exception("Attack crossed pillar");
                    GD.Print("PASS piercing, repeat, burst, kill reward and pillar cover");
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
