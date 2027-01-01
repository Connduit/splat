using Godot;
using System.Linq;
using System;
using System.Collections.Generic;

public sealed partial class SkillSystem
{
    private readonly EnemySimulation _enemies;
    private readonly CombatSystem _combat;
    private readonly Combatant _player;
    private readonly List<long> _near = new();
    private readonly HashSet<long> _visited = new();
    internal const int MaxFields=32, MaxTargets=16, MaxAllies=12;
    private readonly List<Field> _fields = new();
    private float _scan;

    public RunUpgrades? Build { get; set; }
    public SkillModifiers RunBonuses { get; set; }
    public SkillLoadout Slots { get; }
    public const int BaseMana = 100;
    public ResourcePool Resource { get; } = new(BaseMana);
    public ResourcePool Mana => Pool("Mana") ?? throw new InvalidOperationException("No Mana pool");
    public float RegenPerSecond => Rule.Recovery(Resource.Maximum);
    public bool Defeated => _player.Dead;
    internal bool RequireSockets { get; init; }
    public bool Training { get; set; } = true;
    public bool Automatic { get; set; } = true;
    private readonly HashSet<string> _localDisabled = new();
    private HashSet<string> DisabledAutos => _equipment?.Character?.DisabledAutos ?? _localDisabled;
    internal bool AutoOff(SkillDefinition def) => def.Activation==Activation.Automatic && DisabledAutos.Contains(def.Id);

    internal bool ToggleAuto(int slot)
    {
        if (slot<Slots.ManualCount || slot>=Slots.Count || Slots[slot] is not {} skill) return false;
        string id=skill.Definition.Id;
        if (!DisabledAutos.Remove(id)) DisabledAutos.Add(id);
        return true;
    }

    internal void RefillOnLevel()
    {
        if (_player.Dead) return;
        _player.Restore();
        Resource.SetCurrent(Resource.Maximum);
        foreach (var pool in ExtraPools.Values) pool.SetCurrent(pool.Maximum);
    }
    public bool Venom { get; set; }
    public SkillTriggers Triggers { get; } = new();
    public StatusSystem Statuses { get; }
    public IReadOnlyList<Field> Fields => _fields;
    internal ReadOnlySpan<Enemy> VisibleEnemies => _enemies.Active;
    public event Action<Field,int>? Sweep;
    public event Action<SkillDefinition,SkillEffect>? Cast;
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
        combat.Afflicted += ApplyStatus;
        Triggers.On(TriggerKind.Reaction,React,.01f);
        combat.HitResolved += OnHit;
        Triggers.On(TriggerKind.Critical, message =>
        {
            if (Venom && message.Source == player.Id && message.Type != DamageType.Poison)
                Statuses.Apply(message.Target, Status(StatusDefinition.Poison, default));
        }, .25f);
    }

    private readonly List<long> _spreadTargets=new();
    private float _nextSpread;
    private void ApplyStatus(long id,StatusPayload payload)
    {
        Statuses.Apply(id,payload);
        if (!payload.Spread || _time<_nextSpread || !_enemies.TryGet(id,out var source)) return;
        _nextSpread=_time+.4f;
        _enemies.QueryRadius(source.Position,110,_spreadTargets);
        int budget=3;
        foreach (long other in _spreadTargets)
        {
            if (other==id || !_enemies.TryGet(other,out var foe) || foe.Body.Dead ||
                source.Position.DistanceSquaredTo(foe.Position)>110*110 || !_combat.Visible(source.Position,foe.Position)) continue;
            Statuses.Apply(other,payload with { Spread=false });
            if (--budget==0) break;
        }
    }

    private void OnHit(Hit hit, Vector2 position)
    {
        if (hit.Amount == 0) return;
        if (hit.Killed && hit.Target != _player.Id)
        {
            if (_corpses.Count >= 48) _corpses.RemoveAt(0);
            _corpses.Add((position, _time + 8));
        }
        ResourceHit(hit);
        Triggers.Publish(new(TriggerKind.Hit, hit.Source, hit.Target));
        if (hit.Critical) Triggers.Publish(new(TriggerKind.Critical, hit.Source, hit.Target, Type: hit.Type));
        if (hit.Killed) Triggers.Publish(new(TriggerKind.Kill, hit.Source, hit.Target));
        Triggers.Publish(new(TriggerKind.Damaged, hit.Source, hit.Target));
    }

    public void Clear()
    {
        Statuses.Clear();
        Triggers.Reset();
        _relayUntil=_reactionReady=_returnReady=_critReady=0;
        _storedWard=0;
        _imprintReady=_imprintUntil=0;
        _allies.Clear();
        _corpses.Clear();
        _evading = _cry = _guardWindow = _evadeWindow = 0;
        if (Stacks != null) Stacks = new(Stacks.Rule);
        _weaponGate = _hurtGate = _killGate = _wardTime = _decay = 0;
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
        _stanceTime=_nextSpread=0;
        _chainTime = _rushTime = _riposteTime = 0;
        Array.Clear(_souls);
        Slots.Tick(float.MaxValue);
        _scan = 0;
        LastCast = "—";
    }

    public void Step(Vector2 origin, Vector2 aim, int manualMask, float delta, Vector2? cursor=null)
    {
        Slots.Tick(delta);
        Statuses.Step(delta);
        if (_player.Dead)
        {
            _fields.Clear();
            _allies.Clear();
            return;
        }

        ClassStep(origin, delta);
        _time += delta;
        _evading -= delta;
        _cry -= delta;
        _guardWindow -= delta;
        _evadeWindow -= delta;
        while (_corpses.Count > 0 && _corpses[0].Expires <= _time) _corpses.RemoveAt(0);
        UpdateAllies(origin,delta);
        for (int i = _fields.Count - 1; i >= 0; i--)
            if (!UpdateField(_fields[i], origin, delta)) _fields.RemoveAt(i);

        for (int i = 0; i < Slots.ManualCount; i++)
            if ((manualMask & (1 << i)) != 0)
                TryCast(i,origin,Slots[i]?.Definition.Target==Targeting.Cursor && cursor is {} point ? point-origin : aim);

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
        new(status, Payload(status.Type, status.Power, modifiers with { Damage=modifiers.Damage+_player.Gear.Percent(GearStat.AilmentDamage) }), status.Duration * (1 + modifiers.Duration + modifiers.StatusDuration));

    private bool Nearest(Vector2 center, float range, out Enemy best, bool overlap = false)
    {
        best = default;
        float distance = float.PositiveInfinity;
        if (overlap) _enemies.QueryBodies(center, range, _near);
        else _enemies.QueryRadius(center, range, _near);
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
    internal int MouseSlot
    {
        get
        {
            if (_equipment?.Character?.MouseSkill is {} id && _equipment.Host(id)!=null)
                for (int i=0;i<Slots.ManualCount;i++)
                    if (Slots[i]?.Definition.Id==id) return i;
            return -1;
        }
    }

    internal bool StepWithAttack(Player actor,float delta)
    {
        int mouse=MouseSlot;
        bool held=actor.Attacking;
        bool cast=held && mouse>=0 && Slots[mouse] is {} skill && Unavailable(skill.Definition,PaymentFor(skill.Definition))==null;
        var cursor=actor.GetParent<Node2D>().ToLocal(actor.GetGlobalMousePosition());
        Step(actor.Position,actor.Facing,actor.SkillRequests | (cast ? 1<<mouse : 0),delta,cursor);
        return held && !cast;
    }

    public bool TryCast(int slot, Vector2 origin, Vector2 aim)
    {
        if (_casting) return false;
        _casting = true;
        try { return Activate(slot, origin, aim); }
        finally { _casting = false; }
    }

    internal (SkillEffect Effect, SkillModifiers Modifiers, int Spent, bool Shatter, bool Volley) Resolve(SkillInstance skill, Payment price)
    {
        var def = skill.Definition;
        int spent = SpendFor(def);
        var effect = def.Effect;
        var mod = skill.Modifiers;
        var bonus = RunBonuses.Compatible(def.Tags);
        int levels = (_equipment?.Character?.SkillLevel(def.Id) ?? 1) - 1;
        if (def.Tags.HasFlag(SkillTags.Damage))
            mod = mod with { Damage = mod.Damage + .05f * levels };
        else if (effect.Kind == EffectKind.Mark)
            mod = mod with { StatusDuration = mod.StatusDuration + .05f * levels };
        else if (effect.Kind is EffectKind.Heal or EffectKind.Shield or EffectKind.Cry)
            effect = effect with { Power = effect.Power + levels * (effect.Kind == EffectKind.Shield ? 3 : 1) };
        var gear = new SkillModifiers(CooldownReduction: _player.Gear.Percent(GearStat.Cooldown),
            Area: _player.Gear.Percent(GearStat.Area)).Compatible(def.Tags);
        mod = mod with
        {
            Damage = mod.Damage + bonus.Damage + _player.Gear.SkillBonus(def.Id) +
                (def.Tags.HasFlag(SkillTags.Area) ? _player.Gear.Percent(GearStat.AreaDamage) : 0),
            CooldownReduction = Math.Min(.9f, mod.CooldownReduction + bonus.CooldownReduction + gear.CooldownReduction),
            Area = mod.Area + bonus.Area + gear.Area,
            ExtraShots = mod.ExtraShots + bonus.ExtraShots,
            ExtraChains = mod.ExtraChains + bonus.ExtraChains,
            StatusDuration = mod.StatusDuration + bonus.StatusDuration
        };
        var stats = _player.Gear;
        if (effect.Kind==EffectKind.Shield) effect=effect with { Power=effect.Power+stats[GearStat.BarrierBonus] };
        bool projectile = effect.Kind == EffectKind.Projectile;
        mod = mod with
        {
            Damage = mod.Damage + (projectile ? stats.Percent(GearStat.ProjectileDamage) : 0)
                + (effect.Kind == EffectKind.Summon ? stats.Percent(GearStat.SummonDamage) : 0)
                + (def.Tags.HasFlag(SkillTags.Melee) ? stats.Percent(GearStat.MeleeDamage) : 0),
            Duration = mod.Duration + stats.Percent(GearStat.Duration),
            StatusDuration = mod.StatusDuration + stats.Percent(GearStat.StatusDuration),
            ExtraShots = mod.ExtraShots + Math.Min(2,stats[GearStat.Shots]),
            ExtraChains = mod.ExtraChains + Math.Min(3,stats[GearStat.Chains]),
            ExtraBlades = mod.ExtraBlades + Math.Min(2,stats[GearStat.Blades])
        };
        if (projectile && effect.Radius==0 && stats[GearStat.Pierce]>0)
            effect = effect with { Pierce=effect.Pierce+Math.Min(2,stats[GearStat.Pierce]) };
        ModifyCast(def, ref effect, ref mod);
        ReleaseModifiers(def,spent,ref effect,ref mod);
        var attached=_equipment?.Character?.Attached(def.Id) ?? [];
        if (attached.Length==0) SupportRule.Apply(def,stats.Gift(def.Id),ref effect,ref mod);
        foreach (var link in attached) SupportRule.Apply(def,link,ref effect,ref mod);
        if (attached.Contains(Support.GuardedStrike) && (_player.Shield>0 || _player.Barrier>0))
            mod=mod with { Damage=mod.Damage+.4f };
        if (def==SkillCatalog.Orbit && Build?.Stacks("binary")>0)
        {
            effect=effect with { Speed=effect.Speed*2 };
            mod=mod with { Area=mod.Area+.2f };
        }
        int ranks = skill.Rank-1;
        if (def==SkillCatalog.Aura) effect=effect with { Power=effect.Power+5*ranks };
        if (def==SkillCatalog.Nova) mod=mod with { StatusDuration=mod.StatusDuration+.2f*ranks };
        if (def==SkillCatalog.Whirlwind) mod=mod with { Area=mod.Area+.1f*ranks };
        mod = mod with { CooldownReduction = Math.Min(.9f,mod.CooldownReduction+.05f*(skill.Rank-1)) };
        if (price.Via is { StrengthPercent: >0 } conversion)
            mod = mod with { Damage=mod.Damage+(_player.Gear[GearStat.Strength]*conversion.StrengthPercent/100)*.01f };
        if (spent > 0)
        {
            int power = PathId switch { "assassin" => 18, "archmage" or "crusader" => 14, _ => 10 };
            mod = mod with { Damage=mod.Damage+.01f*spent*(power+PowerOf(Power.Finisher)) };
        }
        bool shatter = false, volley = false;
        if (Build is { } build)
        {
            if (def.Tags.HasFlag(SkillTags.Damage))
            {
                float gain=0;
                if (_player.Health*2<_player.Maximum) gain+=.25f*build.Stacks("last-light");
                if (price.Amount>0 && Pool(price.Fuel) is {} pool && pool.Current*2>pool.Maximum)
                    gain+=.12f*build.Stacks("high-tide");
                if (def.Activation==Activation.Manual)
                {
                    int force=build.Stacks("hand-cast");
                    gain+=.25f*force;
                    mod=mod with { CooldownReduction=mod.CooldownReduction-.1f*force };
                }
                switch (effect.Kind)
                {
                    case EffectKind.Summon:
                        int hunt=build.Stacks("wild-march");
                        effect=effect with { Speed=effect.Speed*(1+.3f*hunt) };
                        gain+=.25f*hunt;
                        break;
                    case EffectKind.Trap when build.Stacks("quick-fuse")>0:
                        effect=effect with { Delay=effect.Delay*.5f };
                        mod=mod with { Area=mod.Area+.2f };
                        break;
                    case EffectKind.Chain:
                        effect=effect with { ChainRange=effect.ChainRange*(1+.4f*build.Stacks("storm-path")) };
                        break;
                    case EffectKind.Projectile:
                        int current=build.Stacks("undertow");
                        effect=effect with { Speed=effect.Speed*(1+.3f*current) };
                        gain+=.1f*current;
                        break;
                }
                mod=mod with { Damage=mod.Damage+gain };
            }
            if (def.Activation==Activation.Automatic)
                mod=mod with { CooldownReduction=Math.Min(.9f,mod.CooldownReduction+.07f*build.Stacks("clockwork")) };
            bool resonance = build.Stacks("resonance")>0;
            foreach (var rule in build.Links)
            {
                if (Array.IndexOf(rule.Targets, def) < 0 || build.Progress(rule) != rule.Needed) continue;
                if (resonance && rule.Skills.Length>1)
                {
                    mod=mod with { Damage=mod.Damage+.15f,CooldownReduction=Math.Min(.9f,mod.CooldownReduction+.1f) };
                    resonance=false;
                }
                var link=rule.Bonus;
                mod = mod with { Damage=mod.Damage+link.Damage, ExtraChains=mod.ExtraChains+link.ExtraChains,
                    Area=mod.Area+link.Area, Duration=mod.Duration+link.Duration,
                    CooldownReduction=Math.Min(.9f,mod.CooldownReduction+link.CooldownReduction),
                    ExtraShots=mod.ExtraShots+link.ExtraShots };
                if (rule.Id == "rupture")
                {
                    if (def == SkillCatalog.Nova) effect = effect with { Status = StatusDefinition.Freeze };
                    else shatter = true;
                }
                if (rule.Id == "divine-volley") volley = true;
                if (rule.Status != null && effect.Status == null) effect = effect with { Status = rule.Status };
            }
        }
        if (attached.Any(s=>s is Support.Rail or Support.Grounding or Support.StaticLeap))
            mod = mod with { ExtraShots=0,ExtraChains=0 };
        mod = mod with { ExtraShots=Math.Min(mod.ExtraShots,Math.Max(0,MaxTargets-effect.Count)),
            ExtraChains=Math.Min(mod.ExtraChains,Math.Max(0,MaxTargets-effect.Count)) };
        if (effect.Kind == EffectKind.Orbit)
            effect = effect with { Count = Math.Min(MaxTargets,effect.Count + bonus.ExtraBlades + mod.ExtraBlades) };

        if (effect.Kind == EffectKind.Summon)
            mod = mod with { Damage = mod.Damage + .1f*(skill.Rank-1) };
        if (def == SkillCatalog.HolyStrike && _equipment != null) effect = effect with { Power = effect.Power + _equipment.Main.MinDamage };
        if (CanRelay(def))
        {
            mod=mod with { Damage=mod.Damage+.35f };
            if (Build!.Stacks("surge-link")>0)
                mod=mod with { CooldownReduction=Math.Min(.9f,mod.CooldownReduction+.25f) };
        }
        if (CanOffer(def)) mod=mod with { Damage=mod.Damage+.7f };
        if (CanReturn(def)) effect=effect with { Power=effect.Power+_storedWard };
        return (effect,mod,spent,shatter,volley);
    }

    internal string Sources(SkillInstance skill)
    {
        var id=skill.Definition.Id;
        var hero=_equipment?.Character;
        var support=hero?.Attached(id) ?? [];
        string sources=$"Talents {hero?.Spent(TreeKind.Skill,id) ?? 0} pt • Support {(support.Length==0 ? "None" : string.Join(", ",support))}";
        var gift=_player.Gear.Gift(id);
        if (support.Length==0 && gift!=Support.None)
            sources=$"Talents {hero?.Spent(TreeKind.Skill,id) ?? 0} pt • Gear support {gift}";
        if (_player.Gear.SkillBonus(id)>0) sources+=$" • Gear +{_player.Gear.SkillBonus(id):0%} damage";
        if (hero != null) sources += "\n" + skill.Definition.GemBonus(hero.SkillLevel(id));
        if (Build==null) return sources;
        sources+=$" • Run rank {skill.Rank}";
        if (_imprint is {} imprint && skill.Definition.Tags.HasFlag(imprint.Trigger))
        {
            if (Build.Stacks("inscribe")>0) sources+=$" • Arms {imprint.Element} + {imprint.Mark.Id}";
            if (Build.Stacks("shelter")>0) sources+=" • Grants ward";
        }
        if (CanRelay(skill.Definition)) sources+=" • Relay ready";
        if (CanOffer(skill.Definition)) sources+=" • Costs oldest summon";
        if (CanReturn(skill.Definition)) sources+=$" • +{_storedWard} stored power";
        return sources;
    }

    internal static string CastSummary(SkillDefinition def) => $"Base • {def.Description}";

    internal string Scaling(SkillDefinition def,bool compact=false)
    {
        var price=PaymentFor(def);
        var e=Resolve(new SkillInstance(def),price).Effect;
        var stats=new List<string>();
        string requirement=def.Id=="shield-bash" ? "Requires a shield\n" : "";
        var extras=new List<string>();
        if (def.Tags.HasFlag(SkillTags.Damage))
        {
            stats.Add("Damage");
            if (e.Type==DamageType.Physical || price.Via is { StrengthPercent: >0 } ||
                def.Fuel=="Mana" && PowerOf(Power.MuscleMagic)>0) stats.Add("Strength");
            if (e.Type==DamageType.Physical) stats.Add("Physical damage");
            else if (e.Type!=DamageType.Poison)
            {
                stats.Add("Intelligence");
                stats.Add("Elemental damage");
                if (e.Type is DamageType.Shadow or DamageType.Arcane or DamageType.Holy)
                    stats.Add(e.Type+" damage");
            }
            if (def==SkillCatalog.HolyStrike) extras.Add("Weapon minimum");
            if (def.Tags.HasFlag(SkillTags.Area)) extras.Add("Area damage");
            if (def.Tags.HasFlag(SkillTags.Melee)) extras.Add("Melee damage");
            if (e.Kind==EffectKind.Projectile) extras.Add("Projectile damage");
            if (e.Kind==EffectKind.Summon) extras.Add("Summon damage");
            if (e.Status is { Power: >0 }) extras.Add("Ailment damage");
        }
        else if (e.Kind==EffectKind.Shield) stats.Add("Barrier bonus");
        else if (e.Kind==EffectKind.Heal) stats.Add("Healing talents and skill rank");
        if (def.Tags.HasFlag(SkillTags.Damage))
        {
            string? interaction=e.Type switch {
                DamageType.Cold=>"Consumes burn for a fire burst",
                DamageType.Lightning=>"Consumes chill for 3 arcs",
                DamageType.Holy=>"Consumes rot for 20 barrier",
                _=>null };
            if (!compact && interaction!=null) extras.Add(interaction+" (shared 0.6s)");
        }
        if (e.Duration>0 || e.Status!=null) extras.Add("Duration");
        if (e.Status!=null) extras.Add("Status duration");
        extras.Add("Cooldown reduction");
        if (compact)
        {
            stats.AddRange(extras);
            return requirement+"Scales with "+string.Join(", ",stats).Replace(" damage"," dmg").Replace("Cooldown reduction","CDR");
        }
        if (stats.Count==0) return requirement+"Scales with "+string.Join(" • ",extras);
        return "Scales with "+string.Join(" • ",stats)+"\n"+string.Join(" • ",extras);
    }

    internal string Describe(SkillInstance instance)
    {
        var def = instance.Definition;
        var (e,m,_,_,_) = Resolve(instance,PaymentFor(def));
        var duration = e.Duration*(1+m.Duration);
        string timing = duration > 0 ? $"   •   {duration:0.##}s active" : "";
        string status = e.Status == null ? "" : $"   •   {e.Status.Id} {e.Status.Duration*(1+m.Duration+m.StatusDuration):0.##}s";
        string strength = e.Kind switch
        {
            EffectKind.Mark => "+20% direct hits",
            EffectKind.Heal => $"{e.Power} HP",
            EffectKind.Shield => $"{e.Power} barrier",
            EffectKind.Cry => $"+{e.Power}% hits",
            _ => $"{Payload(e.Type,e.Power,m).Amount.Value:0.#} {e.Type}"
        };
        string shape = e.Kind switch
        {
            EffectKind.Projectile => $" • shots {e.Count+m.ExtraShots} × {e.Pierce} hits • speed {e.Speed:0}",
            EffectKind.Summon => $" • cap {SummonCap(e)} • reach {e.Reach:0} • {e.Interval:0.##}s",
            EffectKind.Drain => $" • heal ≤{e.Count}",
            EffectKind.Trap => $" • arms {e.Delay:0.##}s",
            EffectKind.Chain => $"   •   {e.Count+m.ExtraChains} targets   •   jump {e.ChainRange:0}",
            EffectKind.Orbit => $"   •   {e.Count} blades",
            _ => e.Interval>0 && e.Duration>e.Interval ? $" • every {e.Interval:0.##}s" : ""
        };
        if (e.Radius>0) shape += $"   •   radius {e.Radius*(1+m.Area):0}";
        return $"{def.Cooldown*(1-m.CooldownReduction):0.##}s cooldown • {e.Kind} • {(e.Kind==EffectKind.Pulse && def.Target==Targeting.Direction ? Targeting.Self : def.Target)} {(e.Kind==EffectKind.Pulse ? e.Radius*(1+m.Area) : def.Range):0}{timing}\n{strength}{shape}{status}";
    }

    private bool Activate(int slot, Vector2 origin, Vector2 aim)
    {
        if (_player.Dead || slot < 0 || slot >= Slots.Count || Slots[slot] is not { } skill ||
            skill.Remaining > .00001f) return false;
        var def = skill.Definition;
        if (AutoOff(def)) return false;
        var price = PaymentFor(def);
        var wallet = Pool(price.Fuel);
        if (Unavailable(def,price)!=null) return false;
        var (effect,mod,spent,shatter,volley) = Resolve(skill,price);
        float radius = effect.Radius * (1 + mod.Area);
        float range = effect.Kind == EffectKind.Pulse ? radius : def.Range;
        skill.Waiting = true;
        if (def.Target == Targeting.Direction && effect.Kind!=EffectKind.Pulse && aim.IsZeroApprox()) return false;
        _visited.Clear();
        Enemy target = default;
        if (def.Id == "mark")
            foreach (var id in Statuses.Marked) _visited.Add(id);
        if (def.Target == Targeting.Nearest && !Nearest(origin, range, out target)) return false;
        bool relay=CanRelay(def), offer=CanOffer(def), discharge=CanReturn(def);
        var damage = Payload(effect.Type, effect.Power, mod) with { Ability=def.Id, Shatter = shatter, Volley = volley };
        var support=_equipment?.Character?.Attached(def.Id) ?? [];
        if (support.Contains(Support.Executioner)) damage=damage with { Execute=true };
        if (def == SkillCatalog.Deadeye) damage = damage with { CritChance = 1 };
        if (PathId == "lich" && def.Cost > 0 && def.Activation == Activation.Manual)
            damage = damage with { Decay = true };
        StatusPayload? status = effect.Status == null ? null : Status(effect.Status, mod);
        if (support.Contains(Support.Contagion) && status is {} debuff) status=debuff with { Spread=true };
        if (status is {} dot) status=dot with { Tick=dot.Tick with { Ability=def.Id } };
        switch (effect.Kind)
        {
            case EffectKind.Heal:
                if (_player.Health == _player.Maximum || effect.Power <= 0) return false;
                if (PowerOf(Power.BloodWard)>0)
                    GrantBarrier((_player.Health+effect.Power-_player.Maximum)/2);
                _player.Heal(effect.Power);

                _player.Recharge(SkillPower(def.Id,Power.Blessing));
                if (PathId == "templar") _player.Recharge(25);
                break;
            case EffectKind.Projectile:
                int shots = effect.Count + mod.ExtraShots;
                var spec = new ShotSpec(effect.Type, range, effect.Speed, range / effect.Speed, radius, effect.Pierce, Status: status, Ground: SkillPower(def.Id,Power.Inferno)>0);
                for (int i = 0; i < shots; i++)
                    _combat.Launch(origin, (def.Target == Targeting.Nearest ? origin.DirectionTo(target.Position) : aim).Rotated((i - (shots - 1) * .5f) * .18f), spec, damage);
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
                if (effect.Duration>0 && _fields.Count>=MaxFields) return false;
                var field = new Field(effect, damage, radius, effect.Duration * (1 + mod.Duration), status);
                UpdateField(field, origin, 0);
                if (field.Duration > 0) _fields.Add(field);
                break;
            default:
                if (!CastSpecial(def, effect, origin, aim, target, damage, radius, effect.Duration * (1 + mod.Duration), status)) return false;
                break;
        }

        if (offer) _allies.RemoveAt(0);
        if (relay) _relayUntil=0;
        if (discharge) _storedWard=0;
        if (def.Activation==Activation.Automatic && Build?.Stacks("relay")>0) _relayUntil=_time+3;
        skill.Waiting = false;
        if (def.Activation == Activation.Manual) _empowered = false;
        if (price.Amount > 0) wallet!.Spend(price.Amount);
        if (effect.Kind==EffectKind.Summon && PowerOf(Power.SoulGuard)>0) GrantBarrier(12);
        if (support.Contains(Support.ProtectiveCasting)) GrantBarrier(9);
        ChargeCast(def,price.Amount,spent);
        if (def.Cost > 0) _rushTime = 3;
        if (price.Amount > 0) wallet!.Recover(Math.Min(price.Amount-1,SkillPower(def.Id,Power.Refund)));
        skill.LastCooldown = skill.Remaining = def.Cooldown * (1 - mod.CooldownReduction);
        if (relay && Build?.Stacks("safe-link")>0) GrantBarrier(24);
        if (spent>0 && Build?.Stacks("rewind")>0)
            Slots.Tick(Math.Min(1.2f,.2f*spent));
        Prime(def);
        _combat.Meter?.Cast(def.Id);
        LastCast = def.Name;
        Cast?.Invoke(def,effect);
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
        internal int SweepIndex;
        public string? TrapId;
        public Vector2? Anchor;
        public Vector2 Center;
        public Vector2 Direction = Vector2.Right;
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
        if (effect.Kind == EffectKind.Trap)
        {
            if (field.Elapsed < field.NextPulse) return true;
            field.NextPulse = field.Elapsed + .1f;
            _visited.Clear();
            if (!Nearest(origin, field.Radius * .65f, out _, overlap: true)) return true;
            _combat.Area(origin, field.Radius, Vector2.Right, Mathf.Pi, field.Damage, field.Status);
            Ring?.Invoke(origin, field.Radius, Colors.OrangeRed);
            return false;
        }
        if (effect.Kind is EffectKind.Pulse or EffectKind.Ground or EffectKind.Sweep)
        {
            if (field.Elapsed + .00001f >= field.NextPulse)
            {
                field.NextPulse += effect.Interval;
                _combat.Area(origin, field.Radius, field.Direction, effect.Kind == EffectKind.Sweep ? 1.1f : Mathf.Pi, field.Damage, field.Status);
                if (effect.Kind == EffectKind.Sweep) Sweep?.Invoke(field,field.SweepIndex++);
                else Ring?.Invoke(origin,field.Radius,SkillView.Tint(effect.Type));
            }
            return true;
        }

        for (int i = 0; i < effect.Count; i++)
        {
            var point = field.Blade(i);
            _enemies.QueryBodies(point, 6, _near);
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
