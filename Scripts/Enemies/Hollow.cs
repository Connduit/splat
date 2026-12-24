using Godot;

public partial class Hollow : CharacterBody2D
{
    [Export] public MonsterRank Rank { get; set; }
    public string? Guardian { get; set; }
    public int Tier { get; private set; }
    [Export] public int MaxHealth { get; set; } = 30;
    [Export] public int Damage { get; set; } = 8;
    [Export] public float Speed { get; set; } = 90;
    [Export] public float Sight { get; set; } = 240;
    public ResourcePool Health { get; private set; } = null!;
    public bool WindingUp => _windup > 0;
    private double _chill;
    public bool Chilled => _chill > 0;
    public void Chill() => _chill = 2;
    public bool Hit => _flash > 0;
    private NavigationAgent2D _agent = null!;
    private Player _player = null!;
    private Vector2 _home;
    private bool _chasing;
    private bool _provoked;
    private int _side = 1;
    private double _windup, _cooldown, _flash, _repath;

    public override void _Ready()
    {
        var crypt = GetParent<Crypt>();
        int cleared = crypt.InPrologue ? crypt.Wave - 1 : crypt.AreaIndex;
        Tier = Loot.Tier(crypt.Difficulty, Rank);
        MaxHealth += Tier * 12 + cleared * 3;
        Damage += Tier * 3 + cleared / 2;
        Health = new(MaxHealth);
        _agent = GetNode<NavigationAgent2D>("Navigation");
        _player = GetNode<Player>("../Player");
        _home = GlobalPosition;
    }

    public bool TakeHit(int damage)
    {
        if (damage <= 0 || Health.Current == 0) return false;
        Health.SetCurrent(Health.Current - damage);
        _flash = .12;
        if (Health.Current > 0)
        {
            _provoked = true;
            _repath = 0;
            return false;
        }
        QueueFree();
        return true;
    }

    public void ResetPatrol()
    {
        GlobalPosition = _home;
        Velocity = Vector2.Zero;
        _chasing = _provoked = false;
        _chill = _windup = _cooldown = _repath = 0;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsQueuedForDeletion() || NavigationServer2D.MapGetIterationId(_agent.GetNavigationMap()) == 0) return;
        _chill -= delta;
        _flash -= delta;
        _cooldown -= delta;
        _repath -= delta;
        float distance = GlobalPosition.DistanceTo(_player.GlobalPosition);
        Velocity = Vector2.Zero;
        if (WindingUp)
        {
            _windup -= delta;
            if (!WindingUp)
            {
                _cooldown = 1;
                if (distance <= 44 && _player.CanReach(this))
                    _player.Health.SetCurrent(_player.Health.Current - Mathf.Max(1, Damage - _player.Build.Armor));
            }
            return;
        }

        bool pursue = _provoked || distance <= Sight * (_chasing ? 1.4f : 1);
        if (pursue != _chasing) _repath = 0;
        _chasing = pursue;
        if (distance <= 35 && _player.CanReach(this))
        {
            if (_cooldown <= 0) _windup = .45;
            return;
        }

        if (_repath <= 0)
        {
            var patrol = _home + Vector2.Right * (48 * _side);
            if (GlobalPosition.DistanceTo(patrol) < 5) _side *= -1;
            _agent.TargetPosition = _chasing ? _player.GlobalPosition : _home + Vector2.Right * (48 * _side);
            _repath = .18;
        }
        var next = _agent.GetNextPathPosition();
        if (_agent.IsNavigationFinished()) return;
        Velocity = GlobalPosition.DirectionTo(next) * (_chasing ? Speed : Speed * .4f) * (Chilled ? .5f : 1);
        MoveAndSlide();
    }
}
