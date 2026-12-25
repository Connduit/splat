using Godot;

public partial class Hollow : CharacterBody2D
{
    [Export] public MonsterRank Rank { get; set; }
    public string? Guardian { get; set; }
    public GuardianAttack? Special { get; set; }
    public WarningZone[] Warnings { get; private set; } = [];
    private double _warningTime, _specialCooldown;
    public int Level => GetParent<Crypt>().Wave + Tier;
    public int Tier { get; private set; }
    [Export] public int MaxHealth { get; set; } = 30;
    [Export] public int Damage { get; set; } = 8;
    [Export] public float Speed { get; set; } = 90;
    [Export] public float Sight { get; set; } = 240;
    public ResourcePool Health { get; private set; } = null!;
    public bool WindingUp => _windup > 0;
    private const double MeleeInterval = 1.25;
    private double _meleeCooldown;
    public bool Striking => _meleeCooldown > MeleeInterval - .14;
    public float StrikeAngle { get; private set; }
    private double _chill;
    public bool Chilled => _chill > 0;
    public void Chill(double duration = 2) => _chill = System.Math.Max(_chill, duration);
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
        int cleared = crypt.Wave - 1;
        Tier = Loot.Tier(crypt.Difficulty, Rank);
        int endless = Mathf.Max(0, crypt.Wave - Crypt.EndlessThreshold);
        MaxHealth += Tier * 12 + cleared * 3 + endless * 6;
        Damage += Tier * 3 + cleared / 2 + endless;
        Health = new(MaxHealth);
        _agent = GetNode<NavigationAgent2D>("Navigation");
        _player = GetNode<Player>("../Player");
        _home = GlobalPosition;
    }

    internal EnemySave Capture() => new(Name.ToString(), Position, Rank, Guardian, Special, MaxHealth, Health.Current,
        Damage, Speed, _chill, _meleeCooldown, _windup, _cooldown, Warnings, _warningTime, _specialCooldown);

    internal void Restore(EnemySave state)
    {
        Health.Reset(MaxHealth = state.Maximum);
        Health.SetCurrent(state.Health);
        Damage = state.Damage;
        Speed = state.Speed;
        _chill = state.Chill;
        _meleeCooldown = state.Melee;
        _windup = state.Windup;
        _cooldown = state.Cooldown;
        Warnings = state.Warnings;
        _warningTime = state.WarningTime;
        _specialCooldown = state.SpecialCooldown;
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

    public bool Engaged => Health.Current > 0 && (_provoked || _chasing || WindingUp || Warnings.Length > 0);

    public void Hunt() => _provoked = true;

    public void ResetPatrol()
    {
        GlobalPosition = _home;
        Velocity = Vector2.Zero;
        _chasing = _provoked = false;
        Warnings = [];
        _warningTime = _specialCooldown = 0;
        _meleeCooldown = _chill = _windup = _cooldown = _repath = 0;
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
        _meleeCooldown -= delta;
        if (_meleeCooldown <= 0 && distance <= 36 && _player.CanReach(this))
        {
            _meleeCooldown = MeleeInterval;
            StrikeAngle = GlobalPosition.AngleToPoint(_player.GlobalPosition);
            _player.TakeDamage(Damage / 2);
        }
        if (WindingUp)
        {
            _windup -= delta;
            if (!WindingUp)
            {
                _cooldown = 1;
                if (distance <= 44 && _player.CanReach(this))
                    _player.TakeDamage(Damage, type: Rank switch
                    {
                        MonsterRank.Elite => IncomingDamage.Cold,
                        MonsterRank.Rare => IncomingDamage.Chaos,
                        _ => IncomingDamage.Physical
                    });
            }
            return;
        }

        if (Special is GuardianAttack attack && UseSpecial(attack, distance, delta)) return;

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

    private bool UseSpecial(GuardianAttack attack, float distance, double delta)
    {
        _specialCooldown -= delta;
        var offset = _player.GlobalPosition - GlobalPosition;
        if (Warnings.Length == 0)
        {
            float range = attack == GuardianAttack.Bell ? 115 : Sight;
            if (_specialCooldown > 0 || distance > range || !_player.CanReach(this)) return false;
            Warnings = WarningZone.Pattern(attack, offset);
            _warningTime = 1;
            return true;
        }
        _warningTime -= delta;
        if (_warningTime > 0) return true;
        if (System.Array.Exists(Warnings, zone => zone.Contains(offset)) && _player.CanReach(this))
            _player.TakeDamage(Damage * 3 / 2, evadable: false, type: attack switch
            {
                GuardianAttack.Bell => IncomingDamage.Cold,
                GuardianAttack.Surge => IncomingDamage.Lightning,
                _ => IncomingDamage.Fire
            });
        Warnings = [];
        _specialCooldown = 4;
        _cooldown = .8;
        return true;
    }
}
