using Godot;
using System;
using System.Collections.Generic;

public sealed partial class SkillSystem
{
    private readonly int[] _powers = new int[Enum.GetValues<Power>().Length];
    private readonly Dictionary<string,int[]> _custom = new();
    private int _momentum;
    private float _chainTime, _rushTime, _riposteTime;
    private int PowerOf(Power type) => _powers[(int)type] + (type switch
    {
        Power.Pickup => _player.Gear[GearStat.FindRadius],
        Power.Penetration => _player.Gear[GearStat.ArmorPiercing],
        Power.Leech => _player.Gear[GearStat.OnHitHeal],
        Power.Finisher => _player.Gear[GearStat.StackDamage],
        Power.Block => _player.Gear[GearStat.BlockChance],
        Power.Evade => _player.Gear[GearStat.Evasion],
        Power.StrikeGain => _player.Gear[GearStat.HitRestore],
        Power.KillGain => _player.Gear[GearStat.KillRestore],
        Power.KillHeal => _player.Gear[GearStat.KillHealFlat],
        _ => 0
    });
    private int SkillPower(string id, Power type) => _custom.TryGetValue(id,out var values) ? values[(int)type] : 0;
    internal int PickupBonus => PowerOf(Power.Pickup);
    public int Cost(SkillDefinition def) => PaymentFor(def).Amount;
    internal float MeleeBonus => PowerOf(Power.Melee)*.01f;
    internal bool Defend(ref Damage damage)
    {
        if (_evading > 0) return true;
        if (_player.Barrier > 0 || _player.Shield > 0) _guardWindow=.6f;
        if (PathId=="juggernaut" && Resource.Current*2 >= Resource.Maximum)
            damage = damage with { Amount=damage.Amount with { Factor=damage.Amount.Factor*.85f } };
        if (PowerOf(Power.Evade)>0 && System.Random.Shared.Next(100)<Math.Min(25,PowerOf(Power.Evade))) { _evadeWindow = _guardWindow = .6f; return true; }
        if (PowerOf(Power.Block)>0 && System.Random.Shared.Next(100)<Math.Min(40,PowerOf(Power.Block)))
        {
            damage = damage with { Amount=damage.Amount with { Factor=damage.Amount.Factor*.5f } };
            if (_classId=="paladin" || PathId=="duelist") Stacks?.Gain();
            _riposteTime=2;
            _guardWindow=.6f;
        }
        return false;
    }
    internal float WeaponReach => 1 + PowerOf(Power.Reach)*.01f;
    internal float Flight => 1 + PowerOf(Power.Flight)*.01f;

    private void ConfigureTalents(Hero hero)
    {
        Array.Clear(_powers);
        _custom.Clear();
        foreach (var n in hero.Active)
        {
            var values = _powers;
            if (n.Kind == TreeKind.Skill && !_custom.TryGetValue(n.Tree,out values))
                _custom[n.Tree] = values = new int[_powers.Length];
            foreach (var effect in n.Effects) values[(int)effect.Type] += effect.Amount*hero.Rank(n.Id);
        }
        _player.AddWard(PowerOf(Power.Ward) + SkillPower("aura",Power.Blessing) +
            (int)(_player.Stats.Armor.Value*PowerOf(Power.ArmorWard)/100));
    }

    private void TalentCast(SkillDefinition skill, ref SkillEffect effect, ref SkillModifiers mod)
    {
        int Get(Power p) => SkillPower(skill.Id,p);
        var status = Get(Power.Ignite)>0 ? StatusDefinition.Burn : Get(Power.Chill)>0 ? StatusDefinition.Chill : effect.Status;
        if (status == StatusDefinition.Burn && Get(Power.BurnPower)>0)
            status = status with { Power = status.Power+Get(Power.BurnPower) };
        effect = effect with
        {
            Power = effect.Power+Get(Power.Healing)+Get(Power.ForceBonus),
            Count = effect.Count+Get(Power.Blades)+Get(Power.CapacityBonus),
            Interval = effect.Interval*(1-Get(Power.Pulse)*.01f),
            Speed = effect.Speed*(1+Get(Power.Velocity)*.01f),
            ChainRange = effect.ChainRange*(1+Get(Power.ChainRange)*.01f),
            Status = status
        };
        mod = mod with
        {
            Damage = mod.Damage + .01f*(Get(Power.PowerUp)+PowerOf(Power.Spell)+
                PowerOf(Power.Reserve)*(Resource.Maximum/5)),
            ExtraShots = mod.ExtraShots+Get(Power.Shots),
            ExtraChains = mod.ExtraChains+Get(Power.Chains),
            Duration = mod.Duration+Get(Power.Duration)*.01f,
            StatusDuration = mod.StatusDuration+(Get(Power.StatusTime)+PowerOf(Power.StatusTime))*.01f,
            Area = mod.Area+Get(Power.Radius)*.01f,
            CooldownReduction = Math.Min(.9f,mod.CooldownReduction+Get(Power.Recast)*.01f)
        };
    }

    internal void BurningGround(Vector2 point, ShotSpec spec)
    {
        if (!spec.Ground || _fields.Count >= 32) return;
        var pulse = new SkillEffect(EffectKind.Pulse,4,DamageType.Fire,Duration:2,Interval:.5f);
        _fields.Add(new Field(pulse,_player.Attack(DamageType.Fire,4) with { Periodic=true },
            spec.Blast*.7f,2,spec.Status) { Anchor=point });
    }
}
