using Godot;
using System;
using System.Collections.Generic;

public partial class ResidentInteraction : Node
{
    public Player Player { get; init; } = null!;
    public Action<Service> Open { get; init; } = null!;
    private readonly List<Resident> _residents = new();
    public Resident Portal { get; private set; } = null!;
    private MovementInput _movement = null!;
    private Vector2 _cursor;

    public override void _Ready()
    {
        _movement = Player.GetNode<MovementInput>("MovementInput");
        _cursor = GetViewport().GetMousePosition();
        foreach (var role in Enum.GetValues<Service>())
        {
            var position = role switch
            {
                Service.Portal => new Vector2(-855, -163),
                Service.Chest => new Vector2(-870, 0),
                Service.Caller => new Vector2(-1070, 0),
                _ => new Vector2(-920, role == Service.Merchant ? -88 : 88)
            };
            var resident = new Resident { Name = role.ToString(), Role = role, Position = position };
            if (role == Service.Portal)
            {
                Portal = resident;
                Portal.Hide();
            }
            GetParent().AddChild(resident);
            _residents.Add(resident);
        }
    }

    private Resident? Target(bool click)
    {
        Resident? closest = null;
        float best = float.PositiveInfinity;
        foreach (var resident in _residents)
        {
            if (!resident.Visible) continue;
            float distance = Player.GlobalPosition.DistanceSquaredTo(resident.GlobalPosition);
            if (!click && distance > 82 * 82) continue;
            if (resident.HitTest(_cursor)) return resident;
            if (click || distance >= best) continue;
            closest = resident;
            best = distance;
        }
        return closest;
    }

    private void Highlight(Resident? target)
    {
        foreach (var resident in _residents) resident.Select(resident == target);
    }

    public override void _Process(double delta)
    {
        if (!_movement.MenuOpen) Highlight(Target(false));
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventMouse mouse) _cursor = mouse.Position;
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_movement.MenuOpen || !input.IsPressed() || input.IsEcho()) return;
        var action = Keybinds.Resolve(input);
        bool click = action == Command.Move && input is InputEventMouseButton;
        if (!click && action != Command.Interact) return;
        var target = Target(click);
        if (target == null) return;
        GetViewport().SetInputAsHandled();
        _movement.Stop();
        Highlight(target);
        Open(target.Role);
    }
}
