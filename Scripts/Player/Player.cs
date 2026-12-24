using Godot;

public partial class Player : CharacterBody2D
{
    [Export(PropertyHint.Range, "0,800,1")] public float Speed { get; set; } = 220;
    public Hero Character { get; private set; } = Hero.Default;
    public CharacterBuild Build { get; } = new();
    public float MovementSpeed => (Speed + Character.Stats.BonusSpeed) * Build.SpeedPercent / 100f;
    public ResourcePool Health { get; } = new(Hero.Default.Stats.MaxHealth);
    public ResourcePool Mana { get; } = new(Hero.Default.Stats.MaxMana);
    public Vector2 Facing { get; private set; } = Vector2.Down;
    private MovementInput _input = null!;

    public BasicAttack Attack { get; private set; } = BasicAttack.Sweep;

    public void Configure(Hero hero)
    {
        Character = hero;
        Health.Reset(hero.Stats.MaxHealth);
        Mana.Reset(hero.Stats.MaxMana);
        Attack = BasicAttack.For(hero.Class);
        GetNode<Adventurer>("Adventurer").Apply(hero);
    }

    public double SweepTime { get; private set; }
    private double _cooldown, _manaCredit;
    private Vector2 _spawn;

    public override void _Ready()
    {
        _spawn = GlobalPosition;
        _input = GetNode<MovementInput>("MovementInput");
    }

    public void EnterArea()
    {
        _input.Stop();
        Velocity = Vector2.Zero;
        GlobalPosition = _spawn;
        Health.SetCurrent(Health.Maximum);
        Mana.SetCurrent(Mana.Maximum);
    }

    public bool CanReach(Hollow mob) => Trace(GlobalPosition, mob.GlobalPosition).Count == 0;

    public Godot.Collections.Dictionary Trace(Vector2 from, Vector2 to)
    {
        var ray = PhysicsRayQueryParameters2D.Create(from, to, 1, [GetRid()]);
        return GetWorld2D().DirectSpaceState.IntersectRay(ray);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Health.Current == 0)
        {
            _input.Stop();
            GlobalPosition = _spawn;
            Health.SetCurrent(Health.Maximum);
            foreach (var child in GetParent().GetChildren())
                if (child is Hollow mob) mob.ResetPatrol();
        }

        SweepTime -= delta;
        _cooldown -= delta;
        if (_input.ConsumeAttack() && _cooldown <= 1e-9)
        {
            _cooldown = Attack.Cooldown;
            var end = Attack.EndPoint(this, _input.Aim);
            if (Attack == BasicAttack.Sweep) SweepTime = .2;
            else
            {
                if (end != GlobalPosition) Facing = GlobalPosition.DirectionTo(end);
                GetParent().AddChild(new AttackEffect
                {
                    Position = Position, Offset = end - GlobalPosition, Attack = Attack, ZIndex = 1
                });
            }
            Strike(Attack, end, Build.Damage);
        }

        Build.Skills.Tick(delta);
        _manaCredit += delta * 5;
        if (_manaCredit >= 1)
        {
            int restored = (int)_manaCredit;
            Mana.SetCurrent(Mana.Current + restored);
            _manaCredit -= restored;
        }
        for (int i = 0; i < SkillBook.Keys.Length; i++)
            if (_input.ConsumeSkill(i) && Build.Skills[i] is Skill skill)
                Cast(skill, _input.Aim);
        Move(_input.ReadDirection(MovementSpeed * (float)delta));
    }

    private void Strike(BasicAttack attack, Vector2 end, int damage, bool chill = false)
    {
        foreach (var child in GetParent().GetChildren())
        {
            if (child is not Hollow mob || mob.IsQueuedForDeletion() || !attack.Hits(this, end, mob)) continue;
            if (chill) mob.Chill();
            if (!mob.TakeHit(damage)) continue;
            Build.RewardKill(mob.Tier);
            var loot = Loot.Roll(mob.Tier, System.Random.Shared);
            if (loot.Item != null || loot.Gold > 0)
                GetParent().AddChild(new LootDrop { Position = mob.Position, Contents = loot });
        }
    }

    private void Cast(Skill skill, Vector2 aim)
    {
        if (skill == Skill.Mend && Health.Current == Health.Maximum) return;
        if (skill == Skill.Rush && aim.IsEqualApprox(GlobalPosition)) return;
        if (!Build.Skills.TrySpend(skill, Mana)) return;

        int power = Build.Skills.Power(skill, Character.Stats, Build.Damage);
        Vector2 start = Position;
        Vector2 end = GlobalPosition;
        BasicAttack shape = BasicAttack.Burst;
        switch (skill)
        {
            case Skill.Frost:
                Strike(shape, end, power, true);
                break;
            case Skill.Lance:
                shape = BasicAttack.Pierce;
                end = shape.EndPoint(this, aim);
                Strike(shape, end, power);
                break;
            case Skill.Inferno:
                end = shape.EndPoint(this, aim);
                Strike(shape, end, power);
                break;
            case Skill.Mend:
                Health.SetCurrent(Health.Current + power);
                break;
            case Skill.Rush:
                _input.StopMovement();
                MoveAndCollide((aim - GlobalPosition).LimitLength(power));
                end = GlobalPosition;
                shape = BasicAttack.Pierce;
                break;
        }
        GetParent().AddChild(new AttackEffect
        {
            Position = start, Offset = GetParent<Node2D>().ToLocal(end) - start,
            Attack = shape, ZIndex = 1, Tint = new Color(SkillBook.Info(skill).Color)
        });
    }

    public void Move(Vector2 direction)
    {
        // Screen-relative steering keeps every compass direction equally fast.
        Velocity = direction.LimitLength() * MovementSpeed;
        if (!direction.IsZeroApprox())
            Facing = direction.Normalized();
        MoveAndSlide();
    }
}
