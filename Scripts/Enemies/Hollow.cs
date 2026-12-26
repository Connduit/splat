using Godot;
using System.Linq;
using System.Collections.Generic;

public partial class Hollow : CharacterBody2D
{
    [Export] public MonsterRank Rank { get; set; }
    public string? Guardian { get; set; }
    public EnemyAbility? Special { get; set; }
    public WarningZone[] Warnings { get; private set; } = [];
    private int _pulsesLeft;
    public bool Pulsing => _pulsesLeft > 0;
    public bool Enraged => Guardian == null && Rank == MonsterRank.Rare && Health.Current * 2 <= MaxHealth;
    public IncomingDamage HeavyType => Rank switch
    {
        MonsterRank.Elite => IncomingDamage.Cold,
        MonsterRank.Rare => IncomingDamage.Chaos,
        _ => IncomingDamage.Physical
    };
    public IncomingDamage SpecialType => Special switch
    {
        EnemyAbility.Bell or EnemyAbility.IceRing => IncomingDamage.Cold,
        EnemyAbility.Surge or EnemyAbility.Bolt => IncomingDamage.Lightning,
        EnemyAbility.Pyre or EnemyAbility.Mortar => IncomingDamage.Fire,
        EnemyAbility.Miasma => IncomingDamage.Chaos,
        _ => IncomingDamage.Physical
    };
    public string? Title => Guardian ?? Special switch
    {
        EnemyAbility.Mortar => "Cinder lobber",
        EnemyAbility.Bolt => "Storm shot",
        EnemyAbility.IceRing => "Frostbinder",
        EnemyAbility.Miasma => "Blightcaller",
        EnemyAbility.MendPack => "Boneweaver",
        _ => null
    };
    private double WindupTime => Special switch
    {
        EnemyAbility.Bolt => .8,
        EnemyAbility.MendPack => 1.4,
        _ => 1
    };
    public float Charge => Pulsing ? 1 : Mathf.Clamp(1 - (float)(_warningTime / WindupTime), 0, 1);
    private double _warningTime, _specialCooldown;
    public int Level => GetParent<Crypt>().Wave + Tier;
    public int Tier { get; private set; }
    [Export] public int MaxHealth { get; set; } = 30;
    [Export] public int Damage { get; set; } = 10;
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
        Damage += Tier * 4 + cleared / 2 + endless;
        var atlas = crypt.GetNode<Player>("Player").Build.ActiveAtlas;
        int life = atlas.Bonus(Atlas.Ransom, 25) + atlas.Bonus(Atlas.Oath, 35);
        if (Guardian != null) life += atlas.Bonus(Atlas.Regicide, 50);
        MaxHealth += MaxHealth * life / 100;
        if (atlas.Has(Atlas.Crown)) Speed *= 1.15f;
        Damage += atlas.Bonus(Atlas.Crucible, 2) + atlas.Bonus(Atlas.Siege, 1);
        Health = new(MaxHealth);
        _agent = GetNode<NavigationAgent2D>("Navigation");
        _player = GetNode<Player>("../Player");
        _home = GlobalPosition;
    }

    internal EnemySave Capture() => new(Name.ToString(), Position, Rank, Guardian, Special, MaxHealth, Health.Current,
        Damage, Speed, _chill, _meleeCooldown, _windup, _cooldown, Warnings, _warningTime, _specialCooldown, _pulsesLeft);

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
        _pulsesLeft = state.PulsesLeft;
    }

    public bool TakeHit(int damage)
    {
        if (damage <= 0 || Health.Current == 0) return false;
        Health.SetCurrent(Health.Current - damage);
        _flash = .12;
        if (Special == EnemyAbility.MendPack && Warnings.Length > 0) FinishSpecial();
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
        _pulsesLeft = 0;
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
            _meleeCooldown = Enraged ? .85 : MeleeInterval;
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
                    _player.TakeDamage(Damage, type: HeavyType);
            }
            return;
        }

        if (Special is EnemyAbility attack && UseSpecial(attack, distance, delta)) return;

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
        Velocity = GlobalPosition.DirectionTo(next) * (_chasing ? Speed * (Enraged ? 1.3f : 1) : Speed * .4f) * (Chilled ? .5f : 1);
        MoveAndSlide();
    }

    private IEnumerable<Hollow> WoundedAllies() => GetParent().GetChildren().OfType<Hollow>().Where(ally =>
        ally != this && ally.Guardian == null && ally.Health.Current > 0 && ally.Health.Current < ally.MaxHealth &&
        GlobalPosition.DistanceSquaredTo(ally.GlobalPosition) <= 170 * 170 &&
        _player.Trace(GlobalPosition, ally.GlobalPosition).Count == 0);

    private void FinishSpecial()
    {
        Warnings = [];
        _pulsesLeft = 0;
        _specialCooldown = Special == EnemyAbility.MendPack ? 6 : 4;
        _cooldown = .8;
    }

    private bool UseSpecial(EnemyAbility attack, float distance, double delta)
    {
        _specialCooldown -= delta;
        var offset = _player.GlobalPosition - GlobalPosition;
        if (Warnings.Length == 0)
        {
            if (Guardian == null && !_provoked && distance > Sight) return false;
            float range = attack switch
            {
                EnemyAbility.Bell => 115,
                EnemyAbility.IceRing => 160,
                EnemyAbility.Mortar or EnemyAbility.Bolt or EnemyAbility.Miasma => 310,
                _ => Sight
            };
            if (_specialCooldown <= 0 && distance <= range && _player.CanReach(this) &&
                (attack != EnemyAbility.MendPack || WoundedAllies().Any()))
            {
                Warnings = WarningZone.Pattern(attack, offset);
                _warningTime = WindupTime;
                return true;
            }
            // Ranged attackers hold their firing lane, but pursue around cover.
            return attack is EnemyAbility.Mortar or EnemyAbility.Bolt or EnemyAbility.Miasma &&
                distance is > 110 and <= 260 && _player.CanReach(this);
        }

        _warningTime -= delta;
        if (_warningTime > 0) return true;
        if (attack == EnemyAbility.MendPack)
        {
            foreach (var ally in WoundedAllies().OrderBy(a => (float)a.Health.Current / a.MaxHealth).Take(3))
                ally.Health.SetCurrent(ally.Health.Current + ally.MaxHealth / 5);
        }
        else
        {
            if (Warnings.Any(zone => zone.Contains(offset)) && _player.CanReach(this))
            {
                int damage = attack == EnemyAbility.Miasma ? Mathf.Max(1, Damage / 3) :
                    Guardian != null ? Damage * 3 / 2 : Damage;
                _player.TakeDamage(damage, evadable: false, type: SpecialType);
            }
            if (attack == EnemyAbility.Miasma)
            {
                // Initial impact followed by three ticks at the original target.
                _pulsesLeft = Pulsing ? _pulsesLeft - 1 : 3;
                if (Pulsing)
                {
                    _warningTime = .6;
                    return true;
                }
            }
        }
        FinishSpecial();
        return true;
    }
}
