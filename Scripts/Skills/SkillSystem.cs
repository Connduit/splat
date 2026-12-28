using Godot;
using System;
using System.Collections.Generic;

public sealed partial class SkillSystem
{
    private readonly EnemySimulation _enemies;
    private readonly CombatSystem _combat;
    private readonly Combatant _player;
    private readonly List<long> _near = new();
    private readonly HashSet<long> _visited = new();
    private readonly List<Field> _fields = new();
    private float _scan;

    public RunUpgrades? Build { get; set; }
    public SkillModifiers RunBonuses { get; set; }
    public SkillLoadout Slots { get; }
    public const int BaseMana = 100;
    public ResourcePool Resource { get; } = new(BaseMana);
    public ResourcePool Mana => Pool("Mana") ?? throw new InvalidOperationException("No Mana pool");
    public float RegenPerSecond { get; set; } = 10;
    public bool Defeated => _player.Dead;
    public bool Training { get; set; } = true;
    public bool Automatic { get; set; } = true;
    public bool Venom { get; set; }
    public SkillTriggers Triggers { get; } = new();
    public StatusSystem Statuses { get; }
    public IReadOnlyList<Field> Fields => _fields;
    public event Action? Cast;
    public event Action<Vector2, Vector2>? Arc;
    public event Action<Vector2, float, Color>? Ring;
    public string LastCast { get; private set; } = "—";

    public SkillSystem(EnemySimulation enemies, CombatSystem combat, Combatant player, SkillLoadout? slots = null)
    {
        _enemies = enemies;
        _combat = combat;
        _player = player;
        Slots = slots ?? new();
        _extra["Rage"] = new(50); // Standalone training kit.
        Statuses = new(enemies, combat, Triggers);
        combat.Afflicted += Statuses.Apply;
        combat.HitResolved += OnHit;
        Triggers.On(TriggerKind.Critical, message =>
        {
            if (Venom && message.Source == player.Id && message.Type != DamageType.Poison)
                Statuses.Apply(message.Target, Status(StatusDefinition.Poison, default));
        }, .25f);
    }

    private void OnHit(Hit hit, Vector2 position)
    {
        if (hit.Amount == 0) return;
        ResourceHit(hit);
        Triggers.Publish(new(TriggerKind.Hit, hit.Source, hit.Target));
        if (hit.Critical) Triggers.Publish(new(TriggerKind.Critical, hit.Source, hit.Target, Type: hit.Type));
        if (hit.Killed) Triggers.Publish(new(TriggerKind.Kill, hit.Source, hit.Target));
        Triggers.Publish(new(TriggerKind.Damaged, hit.Source, hit.Target));
    }

    public void Clear()
    {
        Statuses.Clear();
        if (Stacks != null) Stacks = new(Stacks.Rule);
        _weaponGate = _hurtGate = _killGate = _wardTime = _decay = 0;
        _afterCast = false;
        _contacts = 0;
        _player.Barrier = 0;
        _sequence = 0;
        _extraDecay = 0;
        if (_plan!=null)
        {
            Resource.Reset(Resource.Maximum);
            if (Rule.Start!=Rule.Capacity) Resource.SetCurrent(Rule.Start);
            foreach (var rule in _plan.Extras)
            {
                _extra[rule.Name].Reset(rule.Capacity);
                _extra[rule.Name].SetCurrent(rule.Start);
            }
        }
        _fields.Clear();
        _trapTime = _combatTime = _barrier = _petTimer = 0;
        _empowered = false;
        _momentum = 0;
        _chainTime = _rushTime = _riposteTime = 0;
        Array.Clear(_souls);
        Slots.Tick(float.MaxValue);
        _scan = 0;
        LastCast = "—";
    }

    public void Step(Vector2 origin, Vector2 aim, int manualMask, float delta)
    {
        Slots.Tick(delta);
        Statuses.Step(delta);
        if (_player.Dead)
        {
            _fields.Clear();
            return;
        }

        ClassStep(origin, delta);
        for (int i = _fields.Count - 1; i >= 0; i--)
            if (!UpdateField(_fields[i], origin, delta)) _fields.RemoveAt(i);

        for (int i = 0; i < Slots.ManualCount; i++)
            if ((manualMask & (1 << i)) != 0) TryCast(i, origin, aim);

        _scan -= delta;
        if (!Automatic || _scan > .00001f) return;
        _scan = .15f;
        for (int i = Slots.ManualCount; i < Slots.Count; i++) TryCast(i, origin, aim);
    }

    private Damage Payload(DamageType type, int power, SkillModifiers modifiers)
    {
        var damage = _player.Attack(type, power);
        return damage with { Amount = damage.Amount with { Added = damage.Amount.Added + modifiers.Damage } };
    }

    private StatusPayload Status(StatusDefinition status, SkillModifiers modifiers) =>
        new(status, Payload(status.Type, status.Power, modifiers), status.Duration * (1 + modifiers.Duration + modifiers.StatusDuration));

    private bool Nearest(Vector2 center, float range, out Enemy best)
    {
        best = default;
        float distance = float.PositiveInfinity;
        _enemies.QueryRadius(center, range, _near);
        foreach (long id in _near)
        {
            if (_visited.Contains(id) || !_enemies.TryGet(id, out var enemy) || enemy.Body.Dead) continue;
            float candidate = center.DistanceSquaredTo(enemy.Position);
            if (candidate >= distance || !_combat.Visible(center, enemy.Position)) continue;
            distance = candidate;
            best = enemy;
        }
        return best.Id != 0;
    }

    private bool _casting;
    public bool TryCast(int slot, Vector2 origin, Vector2 aim)
    {
        if (_casting) return false;
        _casting = true;
        try { return Activate(slot, origin, aim); }
        finally { _casting = false; }
    }

    private bool Activate(int slot, Vector2 origin, Vector2 aim)
    {
        if (_player.Dead || slot < 0 || slot >= Slots.Count || Slots[slot] is not { } skill ||
            skill.Remaining > .00001f) return false;
        var def = skill.Definition;
        var price = PaymentFor(def);
        var wallet = Pool(price.Fuel);
        if (Unavailable(def,price)!=null) return false;
        int spent = def.RequiredStack != null ? def.SpendStacks :
            def.Activation==Activation.Manual && Stacks?.Ready==true ? Stacks.Count : 0;
        var effect = def.Effect;
        var mod = skill.Modifiers;
        var bonus = RunBonuses.Compatible(def.Tags);
        var gear = new SkillModifiers(CooldownReduction: _player.Gear.Percent(GearStat.Cooldown),
            Area: _player.Gear.Percent(GearStat.Area)).Compatible(def.Tags);
        mod = mod with
        {
            Damage = mod.Damage + bonus.Damage +
                (def.Tags.HasFlag(SkillTags.Area) ? _player.Gear.Percent(GearStat.AreaDamage) : 0),
            CooldownReduction = Math.Min(.9f, mod.CooldownReduction + bonus.CooldownReduction + gear.CooldownReduction),
            Area = mod.Area + bonus.Area + gear.Area,
            ExtraShots = mod.ExtraShots + bonus.ExtraShots,
            ExtraChains = mod.ExtraChains + bonus.ExtraChains,
            StatusDuration = mod.StatusDuration + bonus.StatusDuration
        };
        ModifyCast(def, ref effect, ref mod);
        if (price.Via is { StrengthPercent: >0 } conversion)
            mod = mod with { Damage=mod.Damage+(_player.Gear[GearStat.Strength]*conversion.StrengthPercent/100)*.01f };
        if (spent > 0)
        {
            int power = PathId switch { "assassin" => 18, "archmage" or "crusader" or "berserker" => 14, _ => 10 };
            mod = mod with { Damage=mod.Damage+.01f*spent*(power+PowerOf(Power.Finisher)),
                Area=mod.Area+(PathId=="elementalist" ? .06f*spent : 0) };
        }
        if (Build is { } build)
        {
            foreach (var rule in build.Links)
            {
                if (Array.IndexOf(rule.Targets, def) < 0 || build.Progress(rule) != rule.Needed) continue;
                mod = mod with { Damage = mod.Damage + rule.Bonus.Damage, ExtraChains = mod.ExtraChains + rule.Bonus.ExtraChains };
                if (rule.Status != null && effect.Status == null) effect = effect with { Status = rule.Status };
            }
        }
        if (bonus.ExtraBlades > 0) effect = effect with { Count = effect.Count + bonus.ExtraBlades };
        float radius = effect.Radius * (1 + mod.Area);
        float range = effect.Kind == EffectKind.Pulse ? radius : def.Range;
        skill.Waiting = true;
        if (def.Target == Targeting.Direction && aim.IsZeroApprox()) return false;
        _visited.Clear();
        Enemy target = default;
        if (def.Target == Targeting.Nearest && !Nearest(origin, range, out target)) return false;
        var damage = Payload(effect.Type, effect.Power, mod);
        if ((_classId=="necromancer" && spent>0 || PathId == "lich") && def.Cost > 0 && def.Activation == Activation.Manual)
            damage = damage with { Decay = true };
        StatusPayload? status = effect.Status == null ? null : Status(effect.Status, mod);
        switch (effect.Kind)
        {
            case EffectKind.Heal:
                if (_player.Health == _player.Maximum || effect.Power <= 0) return false;
                _player.Heal(effect.Power);

                _player.Recharge(SkillPower(def.Id,Power.Blessing));
                if (PathId == "templar") _player.Recharge(25);
                Ring?.Invoke(origin, 48, Colors.SpringGreen);
                break;
            case EffectKind.Projectile:
                int shots = effect.Count + mod.ExtraShots;
                var spec = new ShotSpec(effect.Type, range, effect.Speed, range / effect.Speed, radius, Status: status, Ground: SkillPower(def.Id,Power.Inferno)>0);
                for (int i = 0; i < shots; i++)
                    _combat.Launch(origin, aim.Rotated((i - (shots - 1) * .5f) * .18f), spec, damage);
                break;
            case EffectKind.Chain:
                var from = origin;
                for (int i = 0; i < effect.Count + mod.ExtraChains; i++)
                {
                    _visited.Add(target.Id);
                    Arc?.Invoke(from, target.Position);
                    _combat.Strike(target, damage, from.DirectionTo(target.Position), status);
                    from = target.Position;
                    if (i + 1 == effect.Count + mod.ExtraChains || !Nearest(from, effect.ChainRange, out target)) break;
                }
                break;
            case EffectKind.Pulse:
            case EffectKind.Orbit:
                var field = new Field(effect, damage, radius, effect.Duration * (1 + mod.Duration), status);
                UpdateField(field, origin, 0);
                if (field.Duration > 0) _fields.Add(field);
                break;
            default: return false;
        }

        skill.Waiting = false;
        if (def.Activation == Activation.Manual) _empowered = false;
        if (price.Amount > 0) wallet!.Spend(price.Amount);
        ChargeCast(def,price.Amount,spent);
        if (def.Cost > 0) _rushTime = 3;
        if (price.Amount > 0) wallet!.Recover(Math.Min(price.Amount-1,SkillPower(def.Id,Power.Refund)));
        skill.LastCooldown = skill.Remaining = def.Cooldown * (1 - mod.CooldownReduction);
        LastCast = def.Name;
        Cast?.Invoke();
        Triggers.Publish(new(TriggerKind.Activated, _player.Id, target.Id, def.Id));
        return true;
    }

    public sealed class Field(SkillEffect effect, Damage damage, float radius, float duration, StatusPayload? status)
    {
        public readonly SkillEffect Effect = effect;
        public readonly Damage Damage = damage;
        public readonly float Radius = radius;
        public readonly float Duration = duration;
        public readonly StatusPayload? Status = status;
        public readonly Dictionary<long, float> NextHit = new();
        public float Elapsed, NextPulse;
        public Vector2? Anchor;
        public Vector2 Center;
        public Vector2 Blade(int i) => Center + Vector2.FromAngle(
            Elapsed * Effect.Speed + i * Mathf.Tau / Effect.Count) * Radius;
    }

    private bool UpdateField(Field field, Vector2 origin, float delta)
    {
        origin = field.Anchor ?? origin;
        field.Center = origin;
        field.Elapsed += delta;
        var effect = field.Effect;
        if (field.Duration > 0 && field.Elapsed >= field.Duration - .00001f) return false;
        if (effect.Kind == EffectKind.Pulse)
        {
            if (field.Elapsed + .00001f >= field.NextPulse)
            {
                field.NextPulse += effect.Interval;
                _combat.Area(origin, field.Radius, Vector2.Right, Mathf.Pi, field.Damage, field.Status);
                Ring?.Invoke(origin, field.Radius, field.Anchor != null ? Colors.OrangeRed : effect.Type == DamageType.Cold ? Colors.Cyan : Colors.Wheat);
            }
            return true;
        }

        for (int i = 0; i < effect.Count; i++)
        {
            var point = field.Blade(i);
            _enemies.QueryRadius(point, 19, _near);
            foreach (var id in _near)
            {
                if (field.NextHit.GetValueOrDefault(id) > field.Elapsed ||
                    !_enemies.TryGet(id, out var enemy) || enemy.Body.Dead ||
                    !_combat.Visible(origin, enemy.Position)) continue;
                field.NextHit[id] = field.Elapsed + effect.Interval;
                _combat.Strike(enemy, field.Damage, origin.DirectionTo(enemy.Position), field.Status);
            }
        }
        return true;
    }
}
