using Godot;

public partial class MovementInput : Node
{
    private Player _player = null!;
    private readonly Node2D _marker = new() { TopLevel = true, Visible = false, ZIndex = 1 };
    private Vector2[] _path = [];
    private int _next;
    private Vector2? _target;
    private bool _held;
    private bool _attackPressed;
    private bool _attackHeld;
    private readonly bool[] _heldSkills = new bool[SkillBook.Keys.Length];
    private readonly bool[] _pressedSkills = new bool[SkillBook.Keys.Length];
    public static int SkillSlot(Key key) => key is >= Key.A and <= Key.Z ? SkillBook.Keys.IndexOf((char)key) : -1;

    public bool ConsumeSkill(int slot)
    {
        bool cast = _heldSkills[slot] || _pressedSkills[slot];
        _pressedSkills[slot] = false;
        return cast;
    }

    private void ClearActions()
    {
        _attackPressed = _attackHeld = _held = false;
        System.Array.Clear(_heldSkills);
        System.Array.Clear(_pressedSkills);
    }

    private Vector2 _cursor;
    public Vector2 Aim => _player.GetCanvasTransform().AffineInverse() * _cursor;

    public bool ConsumeAttack()
    {
        // Keep taps that begin and end between physics ticks.
        bool requested = _attackPressed || _attackHeld;
        _attackPressed = false;
        return requested;
    }

    public void Stop()
    {
        ClearActions();
        StopMovement();
    }

    public void StopMovement()
    {
        _held = false;
        _target = null;
        _path = [];
        _next = 0;
        _marker.Hide();
    }
    private ulong _refresh;

    public override void _Ready()
    {
        _player = GetParent<Player>();
        AddChild(_marker);
        _marker.Draw += () => _marker.DrawPolyline(
            [new(-13,0), new(0,-7), new(13,0), new(0,7), new(-13,0)], new Color("ffda88"), 2, true);
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed: false } key)
        {
            int index = SkillSlot(key.PhysicalKeycode);
            if (index >= 0) _heldSkills[index] = false;
        }
        if (input is InputEventMouseMotion motion) _cursor = motion.Position;
        // Releases over UI may never reach _UnhandledInput.
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false })
            _attackHeld = false;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
            _held = false;
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Echo: false } key)
        {
            int index = SkillSlot(key.PhysicalKeycode);
            if (index < 0) return;
            _heldSkills[index] = _pressedSkills[index] = true;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } attack)
        {
            _cursor = attack.Position;
            _attackPressed = _attackHeld = true;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click) return;
        _held = click.Pressed;
        if (!_held) return;
        _target = _player.GetCanvasTransform().AffineInverse() * click.Position;
        _refresh = Engine.GetPhysicsFrames() + 6;
        GetViewport().SetInputAsHandled();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPaused || what == NotificationApplicationFocusOut)
            ClearActions();
    }

    public Vector2 ReadDirection(float step)
    {
        var keys = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        if (!keys.IsZeroApprox())
        {
            StopMovement();
            return keys;
        }

        if (_held && Engine.GetPhysicsFrames() >= _refresh)
        {
            _target = _player.GetGlobalMousePosition();
            _refresh = Engine.GetPhysicsFrames() + 6;
        }

        var map = _player.GetWorld2D().NavigationMap;
        if (_target is Vector2 destination && NavigationServer2D.MapGetIterationId(map) > 0)
        {
            _path = NavigationServer2D.MapGetPath(map, _player.GlobalPosition, destination, true);
            _target = null;
            _next = 0;
            if (_path.Length > 0) _marker.GlobalPosition = _path[^1];
        }

        while (_next < _path.Length)
        {
            var offset = _path[_next] - _player.GlobalPosition;
            if (offset.LengthSquared() > .25f)
            {
                _marker.Show();
                return step > 0 ? (offset / step).LimitLength() : Vector2.Zero;
            }
            _next++;
        }
        _marker.Hide();
        return Vector2.Zero;
    }
}
