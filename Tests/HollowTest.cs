using Godot;
using System;

public partial class HollowTest : Node
{
    private int _tick;

    private void Sweep()
    {
        foreach (bool pressed in new[] { true, false })
            GetViewport().PushInput(new InputEventMouseButton
                { Position = new(640,360), ButtonIndex = MouseButton.Right, Pressed = pressed }, true);
    }

    public override void _PhysicsProcess(double delta)
    {
        try
        {
            var player = GetNode<Player>("Crypt/Player");
            var east = GetNodeOrNull<Hollow>("Crypt/East");
            switch (_tick++)
            {
                case 30:
                    if (east.Position.X <= 365) throw new Exception("Patrol did not start");
                    player.Position = new(250,60);
                    break;
                case 120:
                    if (!east.WindingUp || player.Health.Current != 100)
                        throw new Exception($"Expected chase and windup at {east.Position}");
                    break;
                case 140:
                    if (player.Health.Current != 92) throw new Exception("Expected one hit");
                    Sweep();
                    break;
                case 141:
                    Sweep();
                    break;
                case 145:
                    if (east.Health.Current != 20) throw new Exception("Sweep cooldown failed");
                    break;
                case 166:
                case 192:
                    Sweep();
                    break;
                case 196:
                    if (east != null) throw new Exception("Dead Hollow still present");
                    if (player.Build.Points != 4 || player.Build.Potions != 3)
                        throw new Exception("Kill rewards missing");
                    player.Health.SetCurrent(1);
                    player.Position = GetNode<Hollow>("Crypt/West").Position + new Vector2(24,0);
                    break;
                case 235:
                    if (player.Position != new Vector2(0,96) || player.Health.Current != 100)
                        throw new Exception("Respawn failed");
                    GD.Print("PASS patrol, chase, windup, damage, sweep cooldown, kill and respawn");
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
