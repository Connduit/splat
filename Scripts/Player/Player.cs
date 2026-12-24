using Godot;

public partial class Player : CharacterBody2D
{
    [Export(PropertyHint.Range, "0,800,1")] public float Speed { get; set; } = 240;
    public CharacterBuild Build { get; } = new();
    public float MovementSpeed => Speed * Build.SpeedPercent / 100f;
    public ResourcePool Health { get; } = new(100);
    public ResourcePool Mana { get; } = new(50);
    public Vector2 Facing { get; private set; } = Vector2.Down;
    private MovementInput _input = null!;

    public const float SweepRadius = 78;
    public double SweepTime { get; private set; }
    private double _cooldown;
    private Vector2 _spawn;

    public override void _Ready()
    {
        _spawn = GlobalPosition;
        _input = GetNode<MovementInput>("MovementInput");
    }

    public bool CanReach(Hollow mob)
    {
        var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, mob.GlobalPosition, 1, [GetRid()]);
        return GetWorld2D().DirectSpaceState.IntersectRay(ray).Count == 0;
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
            _cooldown = .4;
            SweepTime = .2;
            foreach (var child in GetParent().GetChildren())
            {
                if (child is not Hollow mob || GlobalPosition.DistanceTo(mob.GlobalPosition) > SweepRadius) continue;
                if (!CanReach(mob) || !mob.TakeHit(Build.Damage)) continue;
                Build.RewardKill(mob.Tier);
                var loot = Loot.Roll(mob.Tier, System.Random.Shared);
                if (loot.Item != null || loot.Gold > 0)
                    GetParent().AddChild(new LootDrop { Position = mob.Position, Contents = loot });
            }
        }
        Move(_input.ReadDirection(MovementSpeed * (float)delta));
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
