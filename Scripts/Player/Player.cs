using Godot;
using System.Linq;
using System.Collections.Generic;

public partial class Player : CharacterBody2D
{
    [Export(PropertyHint.Range, "0,800,1")] public float Speed { get; set; } = 240;
    public Hero Character { get; private set; } = Hero.Default;
    public CharacterBuild Build { get; } = new();
    public Attributes Stats => Build.Stats;
    internal int ExtraLife { get; set; }
    public Player()
    {
        Build.LeveledUp += () =>
        {
            Health.SetCurrent(Health.Maximum);
            Mana.SetCurrent(Mana.Maximum);
        };
        Build.StatsChanged += () =>
        {
            Health.Resize(Build.Effects.MaxHealth(Stats) + ExtraLife);
            Mana.Resize(Build.UsableMana);
            Shield.Resize(Build.ShieldTenths);
        };
    }

    public float MovementSpeed => Speed * Build.SpeedPercent / 100f;
    public ResourcePool Health { get; } = new(Hero.Default.Stats.MaxHealth);
    public ResourcePool Mana { get; } = new(Hero.Default.Stats.MaxMana);
    // Shield uses tenths so a 1% increase matters even on a small base pool.
    public ResourcePool Shield { get; } = new(Hero.Default.Stats.MaxShieldTenths);
    public string ShieldText => $"{Shield.Current / 10.0:0.#} / {Shield.Maximum / 10.0:0.#}";
    public double AttackDamage => Build.Damage * (Attack.Type == DamageType.MeleePhysical ? 100 + Stats.MeleePercent : 100) / 100.0;
    private double _missCredit, _evadeCredit, _rechargeDelay, _shieldCredit;
    private int _meleeRemainder, _shieldRemainder;

    public Vector2 Facing { get; private set; } = Vector2.Down;
    private MovementInput _input = null!;

    public BasicAttack Attack { get; private set; } = BasicAttack.Sweep;

    private bool _configured;
    public void Configure(Hero hero)
    {
        if (!_configured) Build.ChooseStartingWeapons(hero.Class);
        _configured = true;
        Character = hero;
        Build.Origin = hero.Class;
        Health.Reset(Stats.MaxHealth);
        Mana.Reset(Stats.MaxMana);
        Shield.Reset(Build.ShieldTenths);
        _missCredit = _evadeCredit = _rechargeDelay = _shieldCredit = 0;
        _meleeRemainder = _shieldRemainder = 0;
        Attack = BasicAttack.For(hero.Class);
        GetNode<Adventurer>("Adventurer").Apply(hero);
    }

    internal PlayerSave Capture() => new(Position, Facing, Health.Current, Mana.Current, Shield.Current,
        _cooldown, _manaCredit, _missCredit, _evadeCredit, _rechargeDelay, _shieldCredit, _meleeRemainder, _shieldRemainder);

    internal void Restore(PlayerSave state)
    {
        Position = state.Position;
        Facing = state.Facing;
        Health.SetCurrent(state.Health);
        Mana.SetCurrent(state.Mana);
        Shield.SetCurrent(state.Shield);
        _cooldown = state.Cooldown;
        _manaCredit = state.ManaCredit;
        _missCredit = state.MissCredit;
        _evadeCredit = state.EvadeCredit;
        _rechargeDelay = state.Recharge;
        _shieldCredit = state.ShieldCredit;
        _meleeRemainder = state.MeleeRemainder;
        _shieldRemainder = state.ShieldRemainder;
    }

    public double SweepTime { get; private set; }
    private double _cooldown, _manaCredit;

    public override void _Ready()
    {
        _input = GetNode<MovementInput>("MovementInput");
    }

    // Accumulate fractions across hits rather than losing small bonuses to rounding.
    private static bool Avoid(ref double credit, double chance)
    {
        credit += chance;
        if (credit < 1) return false;
        credit -= 1;
        return true;
    }

    public void TakeDamage(int damage, bool evadable = true, IncomingDamage type = IncomingDamage.Physical)
    {
        if (damage <= 0 || Health.Current == 0) return;
        if (evadable && Avoid(ref _evadeCredit, Build.EvadeChance))
        {
            if (Build.Effects[Trait.Sidestep] > 0)
            {
                Health.SetCurrent(Health.Current + Health.Maximum / 10);
                Mana.SetCurrent(Mana.Current + 10);
            }
            Mana.SetCurrent(Mana.Current + Build.Effects[Trait.EvadeMana]);
            return;
        }
        _rechargeDelay = 2;
        int reduced = Build.Mitigate(damage, type);
        if (Build.Effects[Trait.LastStand] > 0 && Health.Current * 2 <= Health.Maximum) reduced = reduced * 60 / 100;
        if (Build.Effects[Trait.Spellguard] > 0 && Shield.Current > 0) reduced = reduced * 75 / 100;
        int incoming = System.Math.Max(1, reduced) * 10;
        int absorbed = Mathf.Min(Shield.Current, incoming);
        Shield.SetCurrent(Shield.Current - absorbed);
        _shieldRemainder += absorbed;
        Health.SetCurrent(Health.Current - (incoming / 10 - _shieldRemainder / 10));
        _shieldRemainder %= 10;
    }

    internal void RechargeShield(double delta, bool? engaged = null)
    {
        double waiting = System.Math.Min(delta, _rechargeDelay);
        _rechargeDelay -= waiting;
        delta -= waiting;
        if (delta <= 0 || Shield.Current == Shield.Maximum) return;
        if (Build.Effects[Trait.Wardsmith] == 0)
        {
            if (engaged == true) return;
            if (engaged == null)
                foreach (var child in GetParent().GetChildren())
                    if (child is Hollow { Engaged: true }) return;
        }
        _shieldCredit += delta * Shield.Maximum / 5;
        int amount = (int)_shieldCredit;
        Shield.SetCurrent(Shield.Current + amount);
        _shieldCredit -= amount;
    }

    public bool CanReach(Hollow mob) => Trace(GlobalPosition, mob.GlobalPosition).Count == 0;

    public Godot.Collections.Dictionary Trace(Vector2 from, Vector2 to)
    {
        var ray = PhysicsRayQueryParameters2D.Create(from, to, 1, [GetRid()]);
        return GetWorld2D().DirectSpaceState.IntersectRay(ray);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Health.Current == 0) return;
        RechargeShield(delta);
        SweepTime -= delta;
        _cooldown -= delta;
        if (_input.ConsumeAttack() && _cooldown <= 1e-9)
        {
            int rate = Attack.Type == DamageType.Spell ? Build.CastRate : Build.AttackRate;
            _cooldown = Attack.Cooldown * 100 / (rate + Build.Effects.BasicSpeedBonus);
            if (Build.Effects[Trait.Volley] > 0) _cooldown *= .5;
            var end = Attack.EndPoint(this, _input.AimFor(-1));
            end = Strike(Attack, end, Build.Damage, basic: true);
            if (Attack == BasicAttack.Sweep) SweepTime = .2;
            else
            {
                if (end != GlobalPosition) Facing = GlobalPosition.DirectionTo(end);
                GetParent().AddChild(new AttackEffect
                {
                    Position = Position, Offset = end - GlobalPosition, Attack = Attack, ZIndex = 1
                });
            }
        }

        Build.TickTrinkets(delta);
        Build.Skills.Tick(delta);
        _manaCredit += delta * (5 + Build.Effects[Trait.ManaRegen]);
        if (_manaCredit >= 1)
        {
            int restored = (int)_manaCredit;
            Mana.SetCurrent(Mana.Current + restored);
            _manaCredit -= restored;
        }
        for (int i = 0; i < SkillBook.Keys.Length; i++)
            if (_input.ConsumeSkill(i) && Build.Skills[i] is Skill skill && Build.Skills.Remaining(skill) <= 1e-9 &&
                Mana.Current >= Build.Skills.Effective(skill).Mana)
                Cast(skill, _input.AimFor(i));
        Move(_input.ReadDirection(MovementSpeed * (float)delta));
    }

    private Vector2 Strike(BasicAttack attack, Vector2 end, int damage, bool basic = false, Skill? skill = null)
    {
        var targets = GetParent().GetChildren().OfType<Hollow>().Where(mob =>
            !mob.IsQueuedForDeletion() && mob.Health.Current > 0 && attack.Hits(this, end, mob));
        if (attack == BasicAttack.Bolt || attack == BasicAttack.Stab)
        {
            var first = targets.MinBy(mob => GlobalPosition.DistanceSquaredTo(mob.GlobalPosition));
            if (first == null) return end;
            end = first.GlobalPosition;
            targets = [first];
        }
        DamageTargets(targets, attack, damage, basic, skill);
        return end;
    }

    private void DamageTargets(IEnumerable<Hollow> targets, BasicAttack attack, int damage, bool basic, Skill? skill)
    {
        int Level(Support support) => skill is Skill active ? Build.Skills.SupportLevel(active, support) : 0;
        int drain = Level(Support.Drain), cull = Level(Support.Cull), rime = Level(Support.Rime);
        int ambush = Level(Support.Ambush), shatter = Level(Support.Shatter);
        int slayer = Level(Support.Slayer), siphon = Level(Support.Siphon);
        foreach (var mob in targets)
        {
            if (basic && Build.Effects[Trait.Marksman] == 0 && attack.Type != DamageType.Spell && Avoid(ref _missCredit, Stats.MissChance)) continue;
            var effects = Build.Effects;
            int hit = effects.Hit(damage, mob.Guardian != null, mob.Chilled, mob.Health.Current * 2 < mob.Health.Maximum);
            if (effects[Trait.Rage] > 0) hit += hit * (Health.Maximum - Health.Current) / Health.Maximum;
            if (effects[Trait.Kingslayer] > 0 && mob.Guardian != null && mob.Health.Current * 2 < mob.Health.Maximum) hit *= 2;
            if (effects[Trait.Marksman] > 0 && basic) hit = hit * 130 / 100;
            if (effects[Trait.Deadeye] > 0 && attack.Type != DamageType.MeleePhysical &&
                GlobalPosition.DistanceSquaredTo(mob.GlobalPosition) > 200 * 200) hit = hit * 160 / 100;
            if (effects[Trait.Skirmisher] > 0 && !GetRealVelocity().IsZeroApprox()) hit = hit * 140 / 100;
            if (effects[Trait.Ambuscade] > 0 && mob.Health.Current == mob.Health.Maximum) hit *= 2;
            if (effects[Trait.Surge] > 0 && attack.Type == DamageType.Spell && Mana.Current * 2 > Mana.Maximum) hit = hit * 160 / 100;
            if (effects[Trait.Glacier] > 0 && mob.Chilled) Shield.SetCurrent(Shield.Current + 40);
            if (attack.Type == DamageType.MeleePhysical)
            {
                if (effects[Trait.MeleeLeech] > 0) Health.SetCurrent(Health.Current + effects[Trait.MeleeLeech]);
                _meleeRemainder += hit * Stats.MeleePercent;
                hit += _meleeRemainder / 100;
                _meleeRemainder %= 100;
            }
            if (ambush > 0 && mob.Health.Current == mob.Health.Maximum) hit = hit * (147 + 3 * ambush) / 100;
            if (shatter > 0 && mob.Chilled) hit = hit * (133 + 2 * shatter) / 100;
            if (slayer > 0 && mob.Guardian != null) hit = hit * (123 + 2 * slayer) / 100;
            if (siphon > 0) Mana.SetCurrent(Mana.Current + 1 + (siphon - 1) / 5);
            if (cull > 0 && mob.Health.Current * 2 < mob.Health.Maximum) hit = hit * (147 + 3 * cull) / 100;
            if (drain > 0) Health.SetCurrent(Health.Current + 2 + (drain - 1) / 3);
            if (basic && effects[Trait.Pact] > 0) Health.SetCurrent(Health.Current + 2);
            if (effects[Trait.BloodPrice] > 0 && attack.Type == DamageType.MeleePhysical)
                Health.SetCurrent(Health.Current + System.Math.Max(1, System.Math.Min(hit, mob.Health.Current) / 10));
            if (basic && effects[Trait.SecondWind] > 0) Build.Skills.Tick(.25);
            if (rime > 0) mob.Chill(1.9 + .1 * rime);
            else if (effects[Trait.Frostbinder] > 0 || skill is Skill.Frost or Skill.Frostbolt || (basic && effects[Trait.Whiteout] > 0)) mob.Chill();
            if (basic) Mana.SetCurrent(Mana.Current + effects[Trait.ManaOnHit]);
            if (effects[Trait.Wardsmith] == 0) _rechargeDelay = 2;
            if (effects[Trait.Execution] > 0 && attack.Type == DamageType.MeleePhysical && mob.Health.Current - hit <= mob.Health.Maximum / 5 ||
                effects[Trait.DeepFreeze] > 0 && mob.Chilled && mob.Health.Current - hit <= mob.Health.Maximum / 4)
                hit = mob.Health.Current;
            if (!mob.TakeHit(hit)) continue;
            if (effects[Trait.Rhythm] > 0) Build.Skills.Tick(.4);
            Shield.SetCurrent(Shield.Current + 10 * Build.ShieldOnKill);
            Health.SetCurrent(Health.Current + Build.LifeOnKill);
            Mana.SetCurrent(Mana.Current + Build.ManaOnKill);
            if (Build.RewardKill(mob.Tier, mob.Rank, mob.Guardian != null) is Orb overflow)
                GetParent().AddChild(new LootDrop { Position = mob.Position + new Vector2(0, 24), DroppedOrb = overflow });
            if (mob.Guardian != null)
                GetParent().AddChild(new LootDrop { Position = mob.Position + new Vector2(26, 0),
                    Contents = new Loot(0, Build.GuardianDrop(mob.Level)) });
            var loot = Loot.Roll(mob.Tier, System.Random.Shared, mob.Level, Build.ActiveAtlas, mob.Guardian != null);
            if (loot.Item != null || loot.Gold > 0)
                GetParent().AddChild(new LootDrop { Position = mob.Position, Contents = loot });
        }
    }

    internal void Cast(Skill skill, Vector2 aim)
    {
        if (!Build.Skills.TrySpend(skill, Mana)) return;
        if (Build.Effects[Trait.SoulWard] > 0) Shield.SetCurrent(Shield.Current + Shield.Maximum / 10);
        int power = Build.Skills.Power(skill, Stats, Build.DamageFor(skill));

        var shape = skill switch
        {
            Skill.Lance => BasicAttack.Pierce,
            Skill.Frostbolt => BasicAttack.Frostbolt,
            Skill.Rain => BasicAttack.Rain,
            Skill.Cleave => BasicAttack.Cleave,
            Skill.Stab => BasicAttack.Stab,
            _ => BasicAttack.Burst
        };
        var links = Build.Skills.Linked(skill);
        if ((links & (Support.Fork | Support.Chain | Support.GreaterMultipleProjectiles)) != 0)
        {
            var hits = Projectiles(shape, aim, skill, links);
            DamageTargets(hits, shape, power, false, skill);
            return;
        }
        var end = skill == Skill.Frost ? GlobalPosition : shape.EndPoint(this, aim);
        Strike(shape, end, power, skill: skill);
        ShowCast(shape, skill, GlobalPosition, end);
    }

    private void ShowCast(BasicAttack shape, Skill skill, Vector2 from, Vector2 to)
    {
        var arena = GetParent<Node2D>();
        arena.AddChild(new AttackEffect
        {
            Position = arena.ToLocal(from), Offset = arena.ToLocal(to) - arena.ToLocal(from),
            Attack = shape, ZIndex = 1, Tint = new Color(SkillBook.Info(skill).Color)
        });
    }

    private IEnumerable<Hollow> Projectiles(BasicAttack shape, Vector2 aim, Skill skill, Support links)
    {
        var enemies = GetParent().GetChildren().OfType<Hollow>()
            .Where(m => !m.IsQueuedForDeletion() && m.Health.Current > 0).ToArray();
        var hits = new HashSet<Hollow>();
        bool chain = links.HasFlag(Support.Chain);
        bool fork = links.HasFlag(Support.Fork);
        var direction = GlobalPosition.DirectionTo(aim);
        if (direction.IsZeroApprox()) direction = Facing;

        Fire(GlobalPosition, direction, fork);
        if (links.HasFlag(Support.GreaterMultipleProjectiles))
            foreach (int angle in new[] { -12, 12, -24, 24 })
                Fire(GlobalPosition, direction.Rotated(Mathf.DegToRad(angle)), fork);
        return hits;

        void Fire(Vector2 start, Vector2 ray, bool split)
        {
            var end = start + ray * shape.Range;
            var wall = Trace(start, end);
            if (wall.Count > 0) end = wall["position"].AsVector2();
            var line = enemies.Where(m => !hits.Contains(m) && (m.GlobalPosition - start).Dot(ray) >= 0 &&
                Geometry2D.GetClosestPointToSegment(m.GlobalPosition, start, end)
                    .DistanceSquaredTo(m.GlobalPosition) <= shape.Radius * shape.Radius)
                .OrderBy(m => start.DistanceSquaredTo(m.GlobalPosition));
            foreach (var enemy in line)
            {
                var point = enemy.GlobalPosition;
                if (Trace(start, point).Count != 0) continue;
                hits.Add(enemy);
                if (!split && !chain) continue;
                ShowCast(shape, skill, start, point);
                if (split)
                {
                    Fire(point, ray.Rotated(-Mathf.Pi / 6), false);
                    Fire(point, ray.Rotated(Mathf.Pi / 6), false);
                }
                else Bounce(point);
                return;
            }
            ShowCast(shape, skill, start, end);
        }

        void Bounce(Vector2 start)
        {
            const float reach = 200;
            for (int jump = 0; jump < 2; jump++)
            {
                var next = enemies.Where(m => !hits.Contains(m) && start.DistanceSquaredTo(m.GlobalPosition) <= reach * reach)
                    .OrderBy(m => start.DistanceSquaredTo(m.GlobalPosition))
                    .FirstOrDefault(m => Trace(start, m.GlobalPosition).Count == 0);
                if (next == null) break;
                hits.Add(next);
                ShowCast(shape, skill, start, next.GlobalPosition);
                start = next.GlobalPosition;
            }
        }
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
