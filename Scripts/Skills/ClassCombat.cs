using Godot;
using System;

// Shared by every target of one swing, blast or piercing shot.
public sealed class WeaponContact
{
    internal bool Paid;
    internal StatusPayload? Mark;
}

public sealed partial class SkillSystem
{
    public ResourceRule Rule { get; private set; } = new("Mana","MP","26549c",100,100,10);
    private Loadout? _equipment;
    private PathRule? _path;
    private string? PathId => _path?.Id;
    private int _sequence;
    private bool _empowered;
    private int _contacts;
    private float _combatTime, _decay, _barrier, _petTimer, _trapTime, _trapPulse;
    private Vector2 _trap;
    internal bool Hawk => PathId == "beastmaster";
    internal Vector2? Trap => _trapTime > 0 ? _trap : null;
    internal int Companions { get; private set; }
    internal Vector2 Companion(int i) => _origin + new Vector2(28*(i-(Companions-1)*.5f),-35);
    private Vector2 _origin;
    private float[] _souls = new float[3];
    private static readonly StatusDefinition Decay = new("decay",4,Interval:1,Power:8,Type:DamageType.Shadow);

    public void Configure(Loadout equipment)
    {
        if (equipment.Character is not { } hero) return;
        _equipment = equipment;
        _classId = hero.Class.Id;
        Stacks = ChargeRule.For(hero) is { } ruleForHero ? new(ruleForHero) : null;
        Rule = hero.Resource;
        _extra.Clear();
        RefreshPools();
        foreach (var rule in _plan!.Extras) _extra[rule.Name].SetCurrent(rule.Start);
        _path = hero.Path;
        _imprint=PathImprint.For(PathId);
        ConfigureTalents(hero);
        RefreshSkeletonCap();
        _souls = new float[3+PowerOf(Power.Pack)];
        RegenPerSecond = Rule.Regen;
        Resource.Reset(Rule.Capacity + _player.Gear[GearStat.Mana]);
        Resource.SetCurrent(Rule.Start == Rule.Capacity ? Resource.Maximum : Rule.Start);
        _combat.Specialist = this;
        if (PathId == "juggernaut") _player.AddWard(30);
        if (PathId == "templar") _player.AddWard(60);
    }

    internal float SpeedBonus => .01f*(_momentum*PowerOf(Power.Combo) +
        (_rushTime > 0 ? PowerOf(Power.Sustain) : 0) +
        (Resource.Current*2 > Resource.Maximum ? PowerOf(Power.Frenzy) : 0)) + (PathId switch
    {
        "berserker" when Resource.Current * 2 >= Resource.Maximum => .4f,
        "duelist" when _equipment?.Worn(GearSlot.Off)?.Definition.Weapon != null &&
            _equipment.Worn(GearSlot.Main)?.Definition.Weapon != null => .4f,
        _ => 0
    });
    internal int Pierce => PowerOf(Power.Pierce)+(PathId == "marksman" ? 2 : 0);

    internal Damage Attack(Vector2 origin, Damage damage)
    {
        _sequence = (_sequence + 1) % 3;
        if (_sequence == 0 && PathId == "crusader")
        {
            _combat.Area(origin,155,Vector2.Right,Mathf.Pi,_player.Attack(DamageType.Holy,28));
            Ring?.Invoke(origin,155,Colors.Gold);
        }
        if (_sequence == 0 && PathId == "blademaster") damage = damage with { CritChance = 1 };
        if (_riposteTime > 0) damage = damage with { Amount = damage.Amount with
            { Added = damage.Amount.Added + PowerOf(Power.Return)*.01f } };
        return Imprint(damage with { Contact = new(), Decay = PowerOf(Power.Grave)>0 });
    }

    private float _relayUntil, _reactionReady, _critReady, _returnReady;
    private int _storedWard;
    private static bool Finisher(SkillDefinition def) => def.Activation==Activation.Manual &&
        def.Tags.HasFlag(SkillTags.Damage) && def.Effect.Kind!=EffectKind.Summon;
    private bool CanRelay(SkillDefinition def) => _time<_relayUntil && Finisher(def);
    private bool CanOffer(SkillDefinition def) => _allies.Count>0 && Build?.Stacks("offering")>0 && Finisher(def);
    private bool CanReturn(SkillDefinition def) => _storedWard>0 && Finisher(def);

    internal void Absorbed(int amount)
    {
        if (amount<=0 || _time<_returnReady || Build?.Stacks("return")!=1) return;
        _storedWard=Math.Min(40,_storedWard+amount);
        _returnReady=_time+.3f;
    }

    // Called before applying this hit's status. Never enumerate new targets inside Strike.
    internal void ContactEffects(Enemy enemy,Damage payload,Hit hit)
    {
        if (payload.Periodic || hit.Amount==0 || payload.Ability=="reaction") return;
        if (hit.Critical && Build?.Stacks("reclaim")>0 && _time>=_critReady)
        {
            Resource.Recover(5);
            _critReady=_time+.75f;
        }
        if (_time<_reactionReady || !Statuses.Has(enemy.Id)) return;
        string? consume=payload.Type switch {
            DamageType.Cold when Statuses.Has(enemy.Id,"burn")=>"burn",
            DamageType.Lightning when Statuses.Has(enemy.Id,"chill")=>"chill",
            DamageType.Holy when Statuses.Has(enemy.Id,"rot")=>"rot",
            _=>null
        };
        if (consume==null || !Statuses.Consume(enemy.Id,consume)) return;
        _reactionReady=_time+.6f;
        Triggers.Publish(new(TriggerKind.Reaction,_player.Id,enemy.Id,consume,payload.Type,enemy.Position));
    }

    private void React(SkillEvent message)
    {
        if (_player.Dead) return;
        if (_combat.Meter!=null) _combat.Meter.Reactions++;
        if (message.Id=="rot") { GrantBarrier(20); return; }
        bool ice=message.Id=="chill";
        float radius=ice ? 165 : 100;
        var attack=_player.Attack(ice ? DamageType.Lightning : DamageType.Fire,ice ? 16 : 24)
            with { Ability="reaction" };
        int remaining=ice ? 3 : 6;
        _enemies.QueryRadius(message.Position,radius,_spreadTargets);
        foreach (long id in _spreadTargets)
        {
            if (!_enemies.TryGet(id,out var other) || other.Body.Dead ||
                !_combat.Visible(message.Position,other.Position)) continue;
            _combat.Strike(other,attack,Vector2.Zero);
            if (ice) Arc?.Invoke(message.Position,other.Position);
            if (--remaining==0) break;
        }
        Ring?.Invoke(message.Position,radius,ice ? Colors.LightBlue : Colors.OrangeRed);
    }

    internal Damage Against(Enemy enemy, Damage damage)
    {
        if (damage.Type is not (DamageType.Physical or DamageType.Poison))
            damage = damage with { Penetration=PowerOf(Power.Penetration)*.01f };
        if (!damage.Periodic)
        {
            int extra = (_cry > 0 ? _cryPower : 0)
                + (Statuses.Has(enemy.Id,"judgment") ? damage.Volley ? 50 : 20 : 0)
                + (damage.Execute && enemy.Body.Health<enemy.Body.Maximum*.35f ? 50 : 0)
                + (damage.Shatter && Statuses.Has(enemy.Id,"freeze") ? 100 : 0)
                + (enemy.Body.Health == enemy.Body.Maximum ? PowerOf(Power.Open) : 0)
                + (enemy.Body.Health < enemy.Body.Maximum*.35f ? PowerOf(Power.Finish) : 0)
                + (_player.Health < _player.Maximum*.35f ? PowerOf(Power.Low) : 0)
                + (PowerOf(Power.Afflicted)>0 && Statuses.Has(enemy.Id) ? PowerOf(Power.Afflicted) : 0);
            if (extra != 0) damage = damage with { Amount = damage.Amount with { Added=damage.Amount.Added+extra*.01f } };
        }
        if (damage.Contact != null && PathId == "assassin" && enemy.Body.Health == enemy.Body.Maximum)
            return damage with { CritChance = 1 };
        if (PathId == "inquisitor" && !damage.Periodic && Statuses.Has(enemy.Id))
            return damage with { Amount = damage.Amount with { Factor = damage.Amount.Factor * 1.35f } };
        return damage;
    }

    internal void WeaponHit(WeaponContact contact, bool critical, long target)
    {
        if (contact.Paid) return;
        contact.Paid = true;
        OnContact(critical,PathId=="inquisitor" && Statuses.Has(target));
        _player.Heal(PowerOf(Power.Leech));
        if (++_contacts == 3)
        {
            _contacts = 0;
            ThirdHit(target);
        }
        _chainTime = 2;
        _momentum = Math.Min(4,_momentum+1);
        if (PowerOf(Power.Echo)>0 || PathId == "battlemage") _empowered = true;
        if (PathId == "death-knight") _player.Heal(5);
    }

    private void ResourceHit(Hit hit)
    {
        if (_equipment == null || _player.Dead) return;
        _combatTime = Rule.DecayDelay;
        if (hit.Target == _player.Id)
        {
            if (_hurtGate <= 0)
            {
                Resource.Recover(Rule.OnHurt+PowerOf(Power.HurtGain));
                if (Rule.Name!="Rage") Pool("Rage")?.Recover(ResourcePlan.Fury.OnHurt);
                _hurtGate = Rule.GainInterval;
            }
            if (PathId=="templar" || _classId=="warrior") Stacks?.Gain();
            _riposteTime = 2;
            if (PathId == "juggernaut" && _barrier <= 0)
            {
                _player.Recharge(12);
                _barrier = 2;
            }
        }
        else if (hit.Killed && hit.Source == _player.Id)
        {
            if (_classId=="necromancer") Stacks?.Gain();
            if (_killGate<=0) { Resource.Recover(Rule.OnKill+PowerOf(Power.KillGain)); _killGate=.2f; }
            _player.Heal(PowerOf(Power.KillHeal));
            if (PathId == "soulbinder")
            {
                int oldest = 0;
                for (int i = 1; i < _souls.Length; i++)
                    if (_souls[i] < _souls[oldest]) oldest = i;
                _souls[oldest] = 8;
            }
        }
    }

    private void ThirdHit(long target)
    {
        Resource.Recover(PowerOf(Power.ContactGain));
        int guard = PowerOf(Power.Guard);
        _player.Recharge(guard);
        if (guard>0 && guard>=_player.Barrier) { _player.Barrier=guard; _wardTime=4; }
        if (PowerOf(Power.ContactTime)>0) Slots.Tick(.01f*PowerOf(Power.ContactTime));
        if (PathId == "trickster") { Resource.Recover(20); Slots.Tick(1); }
        if (PathId == "trapper" && _enemies.TryGet(target,out var enemy))
        {
            _trap = enemy.Position;
            _trapTime = 4+PowerOf(Power.Snare);
            _trapPulse = 0;
        }
    }

    private float _stanceTime;
    private Vector2 _lastPosition;
    private void ClassStep(Vector2 origin, float delta)
    {
        _combatTime -= delta;
        TickExtras(delta);
        Stacks?.Tick(delta);
        bool moving=origin.DistanceSquaredTo(_lastPosition)>.01f;
        _lastPosition=origin;
        if (_combatTime>0 && (_classId=="warrior" && moving || _classId=="ranger" && !moving))
        {
            _stanceTime+=delta;
            if (_stanceTime>=1.25f) { Stacks?.Gain(); _stanceTime=0; }
        }
        else _stanceTime=0;
        _weaponGate -= delta;
        _hurtGate -= delta;
        _killGate -= delta;
        if ((_wardTime -= delta)<=0) _player.Barrier=0;
        if ((_chainTime -= delta) <= 0) _momentum = 0;
        _rushTime -= delta;
        _riposteTime -= delta;
        _barrier -= delta;
        float rate = RegenPerSecond + _player.Gear[GearStat.ManaRegen];
        if (_combatTime <= 0) rate += Rule.IdleRecovery - (PowerOf(Power.NoDecay)>0 ? 0 : Rule.IdleDecay);
        if (rate < 0)
        {
            _decay -= rate * delta;
            int amount = (int)_decay;
            _decay -= amount;
            Resource.SetCurrent(Resource.Current - amount);
        }
        else Resource.Regenerate(rate*(_player.Challenge?.Has("strain")==true ? .75f : 1), delta);

        if (_trapTime > 0)
        {
            _trapTime -= delta;
            if ((_trapPulse -= delta) <= 0)
            {
                _trapPulse = .75f;
                _combat.Area(_trap,110,Vector2.Right,Mathf.Pi,_player.Attack(DamageType.Cold,
                    18+18*PowerOf(Power.Trap)/100),Status(StatusDefinition.Chill,default));
                Ring?.Invoke(_trap,110,Colors.LightBlue);
            }
        }
        if (PathId is not ("beastmaster" or "soulbinder")) return;
        int count = PathId == "beastmaster" ? 1+PowerOf(Power.Pack) : 0;
        for (int i = 0; i < _souls.Length; i++)
            if ((_souls[i] -= delta) > 0) count++;
        Companions = count;
        _origin = origin;
        if (count == 0 || (_petTimer -= delta) > 0) return;
        _visited.Clear();
        if (!Nearest(origin, 380, out var target)) { _petTimer = .2f; return; }
        _petTimer = 1.4f;
        for (int i = 0; i < count && !target.Body.Dead; i++)
        {
            Arc?.Invoke(Companion(i),target.Position);
            var payload = PathId == "beastmaster" ? _player.Attack(DamageType.Physical,45) : _player.Attack(DamageType.Shadow,23);
            payload = payload with { Amount = payload.Amount with
                { Factor = payload.Amount.Factor*(1+.01f*PowerOf(Power.Pet)-.25f*PowerOf(Power.Pack)) } };
            _combat.Strike(target,payload with { Ability=Hawk ? "hawk" : "souls" },Vector2.Zero);
        }
    }

    private void ModifyCast(SkillDefinition skill, ref SkillEffect effect, ref SkillModifiers mod)
    {
        TalentCast(skill,ref effect,ref mod);
        if (effect.Kind == EffectKind.Summon)
            mod = mod with { Damage = mod.Damage + .01f*PowerOf(Power.Pet) };
        if (effect.Kind == EffectKind.Trap)
            mod = mod with { Damage = mod.Damage + .01f*PowerOf(Power.Trap) };
        if (skill.Tags.HasFlag(SkillTags.Melee))
            mod = mod with { Damage = mod.Damage + MeleeBonus };
        if (skill.Tags.HasFlag(SkillTags.Projectile) && effect.Radius == 0)
            effect = effect with { Pierce = effect.Pierce + Pierce };
        if (PathId == "juggernaut" && skill.Id == "retaliation" ||
            PathId == "duelist" && effect.Kind==EffectKind.Sweep ||
            PathId == "trickster" && skill.Id is "step" or "echo" ||
            PathId == "blademaster" && skill.Tags.HasFlag(SkillTags.Melee) ||
            PathId == "berserker" && effect.Kind==EffectKind.Pulse ||
            PathId == "assassin" && (skill.Id=="execution" || effect.Status==StatusDefinition.Poison) ||
            PathId == "beastmaster" && effect.Kind==EffectKind.Summon ||
            PathId == "trapper" && effect.Kind==EffectKind.Trap ||
            PathId == "soulbinder" && effect.Kind == EffectKind.Summon ||
            PathId == "crusader" && effect.Type == DamageType.Holy)
            mod = mod with { CooldownReduction = Math.Min(.9f,mod.CooldownReduction+.15f), Damage = mod.Damage+.15f };
        if (_empowered && skill.Activation == Activation.Manual)
            mod = mod with { Damage = mod.Damage + PowerOf(Power.Echo)*.01f };
        if (_path == null) return;
        if ((_path.Tags & skill.Tags) == _path.Tags)
            mod = mod with { StatusDuration = mod.StatusDuration + _path.Skills.StatusDuration,
                CooldownReduction = Math.Min(.9f,mod.CooldownReduction + _path.Skills.CooldownReduction) };
        if (PathId == "elementalist" && skill == SkillCatalog.Lightning) effect = effect with { Status = StatusDefinition.Chill };
        if (PathId == "archmage" && Resource.Current * 2 > Resource.Maximum) mod = mod with { Damage = mod.Damage + .45f };
        if (skill.Activation != Activation.Manual) return;
        if (_empowered && PathId == "battlemage") mod = mod with { Damage = mod.Damage + .65f };
    }

    internal void ApplyDecay(long target)
    {
        Statuses.Apply(target,Status(Decay,default));
    }
}
