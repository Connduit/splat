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
        Power.Reach => _player.Gear[GearStat.WeaponReach],
        Power.Flight => _player.Gear[GearStat.FlightSpeed],
        Power.Return => _player.Gear[GearStat.Riposte],
        Power.Frenzy => _player.Gear[GearStat.HighReserve],
        Power.Open => _player.Gear[GearStat.Opening],
        Power.Finish => _player.Gear[GearStat.Merciless],
        Power.Low => _player.Gear[GearStat.LastStand],
        Power.Afflicted => _player.Gear[GearStat.HexDamage],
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
            if (PathId=="duelist") Stacks?.Gain();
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
        if (Get(Power.Pattern)>0)
        {
            switch (effect.Kind)
            {
                case EffectKind.Projectile:
                    mod=mod with { ExtraShots=mod.ExtraShots+2, Damage=mod.Damage-.2f };
                    break;
                case EffectKind.Summon:
                    effect=effect with { Count=effect.Count+1 };
                    mod=mod with { Damage=mod.Damage-.15f };
                    break;
                case EffectKind.Chain:
                    effect=effect with { Count=effect.Count+3,ChainRange=effect.ChainRange*.7f };
                    break;
                case EffectKind.Trap:
                    effect=effect with { Delay=0,Radius=effect.Radius*.8f };
                    break;
                case EffectKind.Drain:
                    effect=effect with { Count=effect.Count*2 };
                    mod=mod with { Damage=mod.Damage-.1f };
                    break;
                case EffectKind.Orbit:
                    effect=effect with { Count=effect.Count+2,Radius=effect.Radius*.8f };
                    break;
                default:
                    bool single=effect.Duration==0;
                    effect=single ? effect with { Duration=.4f,Interval=.35f } :
                        effect with { Interval=effect.Interval*.7f };
                    mod=mod with { Damage=mod.Damage-(single?.25f:.15f) };
                    break;
            }
        }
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

    private void ReleaseModifiers(SkillDefinition def,int spent,ref SkillEffect effect,ref SkillModifiers mod)
    {
        float damage=0;
        if (PowerOf(Power.MuscleMagic)>0 && def.Fuel=="Mana")
        {
            damage+=.005f*_player.Gear[GearStat.Strength];
            mod=mod with { CooldownReduction=mod.CooldownReduction-.1f };
        }
        if (PowerOf(Power.PrecisionCast)>0)
        {
            mod=mod with { Area=mod.Area-.3f };
            if (effect.Kind==EffectKind.Projectile && effect.Radius==0) effect=effect with { Pierce=effect.Pierce+2 };
        }
        if (PowerOf(Power.BloodWard)>0 && effect.Kind==EffectKind.Heal) effect=effect with { Power=effect.Power*4/5 };
        if (PowerOf(Power.SoulGuard)>0 && effect.Kind==EffectKind.Summon) damage-=.15f;
        if (PowerOf(Power.GreatBlow)>0 && def.Tags.HasFlag(SkillTags.Melee))
        {
            damage-=.1f;
            if (TriggersRelease(def,spent)) effect=effect with { Status=StatusDefinition.Stagger };
        }
        if (PowerOf(Power.ElementCycle)>0)
        {
            damage-=.1f;
            if (TriggersRelease(def,spent)) effect=effect with { Status=StatusDefinition.Freeze };
        }
        if (TriggersRelease(def,spent))
        {
            if (PowerOf(Power.Nightfall)>0) damage-=.15f;
            if (PowerOf(Power.ReleaseWard)>0) damage-=.1f;
            if (PowerOf(Power.ReleaseHeal)>0) damage-=.12f;
            if (PowerOf(Power.ReleaseHaste)>0)
            {
                damage-=.12f;
                mod=mod with { CooldownReduction=mod.CooldownReduction+.2f };
            }
            if (PowerOf(Power.ReleaseVolley)>0 && effect.Kind is EffectKind.Chain or EffectKind.Projectile)
            {
                damage-=.15f;
                mod=mod with { ExtraShots=mod.ExtraShots+2,ExtraChains=mod.ExtraChains+2 };
            }
            if (PowerOf(Power.ReleaseReach)>0 && effect.Radius>0)
            {
                damage-=.12f;
                mod=mod with { Area=mod.Area+.45f };
            }
            if (PowerOf(Power.ReleaseCurse)>0)
            {
                damage-=.1f;
                effect=effect with { Status=StatusDefinition.Rot };
            }
        }
        mod=mod with { Damage=mod.Damage+damage };
    }

    internal void BurningGround(Vector2 point, ShotSpec spec)
    {
        if (!spec.Ground || _fields.Count >= MaxFields) return;
        var pulse = new SkillEffect(EffectKind.Pulse,4,DamageType.Fire,Duration:2,Interval:.5f);
        _fields.Add(new Field(pulse,_player.Attack(DamageType.Fire,4) with { Periodic=true },
            (spec.Blast>0 ? spec.Blast : SkillCatalog.Fireball.Effect.Radius)*.7f,2,spec.Status) { Anchor=point });
    }
}
