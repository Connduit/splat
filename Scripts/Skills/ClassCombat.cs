using Godot;
using System;

// Shared by every target of one swing, blast or piercing shot.
public sealed class WeaponContact
{
    internal bool Paid;
}

public sealed partial class SkillSystem
{
    public ResourceRule Rule { get; private set; } = new("Mana","MP","26549c",100,100,10);
    private Loadout? _equipment;
    private PathRule? _path;
    private string? PathId => _path?.Id;
    private int _sequence;
    private bool _empowered, _dodging;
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
        Rule = hero.Resource;
        _path = hero.Path;
        ConfigureTalents(hero);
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
        return damage with { Contact = new(), Decay = PowerOf(Power.Grave)>0 };
    }

    internal Damage Against(Enemy enemy, Damage damage)
    {
        if (damage.Type is not (DamageType.Physical or DamageType.Poison))
            damage = damage with { Penetration=PowerOf(Power.Penetration)*.01f };
        if (!damage.Periodic)
        {
            int extra = (enemy.Body.Health == enemy.Body.Maximum ? PowerOf(Power.Open) : 0)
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

    internal void WeaponHit(WeaponContact contact)
    {
        if (contact.Paid) return;
        contact.Paid = true;
        Resource.Recover(Rule.OnWeapon+PowerOf(Power.StrikeGain));
        _player.Heal(PowerOf(Power.Leech));
        _chainTime = 2;
        _momentum = Math.Min(4,_momentum+1);
        if (PowerOf(Power.Echo)>0 || PathId == "battlemage") _empowered = true;
        if (PathId == "death-knight") _player.Heal(5);
    }

    private void ResourceHit(Hit hit)
    {
        if (_equipment == null || _player.Dead) return;
        _combatTime = 4;
        if (hit.Target == _player.Id)
        {
            Resource.Recover(Rule.OnHurt+PowerOf(Power.HurtGain));
            _riposteTime = 2;
            if (PathId == "juggernaut" && _barrier <= 0)
            {
                _player.Recharge(12);
                _barrier = 2;
            }
        }
        else if (hit.Killed && hit.Source == _player.Id)
        {
            Resource.Recover(Rule.OnKill+PowerOf(Power.KillGain));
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

    public void Dodge(bool active, Vector2 origin)
    {
        if (active && !_dodging)
        {
            Resource.Recover(PowerOf(Power.DodgeGain));
            _player.Recharge(PowerOf(Power.Guard));
            if (PowerOf(Power.DodgeTime)>0) Slots.Tick(.01f*PowerOf(Power.DodgeTime));
            if (PathId == "trickster") { Resource.Recover(20); Slots.Tick(1); }
            if (PathId == "trapper") { _trap = origin; _trapTime = 4+PowerOf(Power.Snare); _trapPulse = 0; }
        }
        _dodging = active;
    }

    private void ClassStep(Vector2 origin, float delta)
    {
        _combatTime -= delta;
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
        else Resource.Regenerate(rate, delta);

        if (_trapTime > 0)
        {
            _trapTime -= delta;
            if ((_trapPulse -= delta) <= 0)
            {
                _trapPulse = .75f;
                _combat.Area(_trap,110,Vector2.Right,Mathf.Pi,_player.Attack(DamageType.Cold,12+12*PowerOf(Power.Trap)/100),Status(StatusDefinition.Chill,default));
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
            var payload = PathId == "beastmaster" ? _player.Attack(DamageType.Physical,36) : _player.Attack(DamageType.Shadow,17);
            payload = payload with { Amount = payload.Amount with
                { Factor = payload.Amount.Factor*(1+.01f*PowerOf(Power.Pet)-.25f*PowerOf(Power.Pack)) } };
            _combat.Strike(target,payload,Vector2.Zero);
        }
    }

    private void ModifyCast(SkillDefinition skill, ref SkillEffect effect, ref SkillModifiers mod)
    {
        TalentCast(skill,ref effect,ref mod);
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
