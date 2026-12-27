using Godot;
using System.Collections.Generic;

namespace Expedition;

public partial class Hideout : Node2D
{
    public bool Maps { get; init; }
    public Walker Player { get; private set; } = null!;
    private readonly List<Node2D> _places = [];
    public override void _Ready()
    {
        YSortEnabled = true;
        Courtyard.Populate(this, pillars: [new(-448, -96), new(448, -96), new(-480, 160), new(480, 160)]);
        foreach (var route in System.Enum.GetValues<Route>())
            _places.Add(new Waygate
            {
                Name = route.ToString(),
                Position = new(((int)route - 1.5f) * 220, -116),
                Route = route,
                Locked = route == Route.Eclipse && !Maps
            });
        _places.Add(new Resident { Name = "Mara", Role = Service.Merchant, Position = new(-330, 132) });
        _places.Add(new Resident { Name = "Chest", Role = Service.Chest, Position = new(-110, 174) });
        _places.Add(new Resident { Name = "Bram", Role = Service.Smith, Position = new(110, 174) });
        _places.Add(new Resident { Name = "Vey", Role = Service.Caller, Caption = "Vey · Guide", Position = new(330, 132) });
        foreach (var place in _places) AddChild(place);
        Player = GD.Load<PackedScene>("res://Scenes/Player/Walker.tscn").Instantiate<Walker>();
        AddChild(Player);
        Player.GetNode<Camera2D>("Camera2D").MakeCurrent();
    }

    public Node2D? Target()
    {
        Node2D? nearest = null;
        float best = 92 * 92;
        foreach (var place in _places)
        {
            float distance = Player.Position.DistanceSquaredTo(place.Position);
            if (distance >= best) continue;
            nearest = place;
            best = distance;
        }
        foreach (var place in _places)
        {
            if (place is Resident npc) npc.Select(place == nearest);
            if (place is Waygate gate) gate.Selected = place == nearest;
        }
        return nearest;
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0, new(1, .5f));
        for (int i = 0; i < 3; i++)
            DrawArc(Vector2.Zero, 135 + i * 9, 0, Mathf.Tau, 96, new Color("bb945b99"), 2, true);
        for (int i = 0; i < 16; i++)
        {
            var v = Vector2.Right.Rotated(i * Mathf.Tau / 16);
            DrawLine(v * 135, v * 153, new Color("bb945b"), 2);
        }
    }
}
