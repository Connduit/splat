using System;
using System.Collections.Generic;
using System.Linq;

public enum Support
{
    None, Multishot, Piercing, Chain, FocusedImpact, ExpandedReach, Lingering,
    ElementalInfusion, FuryInfusion, ToxicInfusion, EchoCasting, SummonMastery,
    RapidRecovery, SwiftFlight, LongArc, DeepWounds, Efficiency, Reinforce,
    Mending, Retinue, Satellite
}

public sealed record SupportRule(Support Id,string Description,SkillTags Tags=0,EffectKind? Kind=null)
{
    public static readonly SupportRule[] All = [
        new(Support.Multishot,"+2 shots, −25% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Piercing,"+2 hits per non-explosive shot",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Chain,"+2 targets, −12% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.FocusedImpact,"+30% damage, −20% radius",SkillTags.Damage|SkillTags.Area),
        new(Support.ExpandedReach,"+30% radius, −10% damage",SkillTags.Damage|SkillTags.Area),
        new(Support.Lingering,"+30% active duration",SkillTags.Duration),
        new(Support.ElementalInfusion,"Physical hits become fire hits",SkillTags.Damage),
        new(Support.FuryInfusion,"Mana → 85% Rage, requires a Rage pool",SkillTags.Projectile),
        new(Support.ToxicInfusion,"Apply poison on clean projectile hits",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.EchoCasting,"Repeat a pulse after 0.3s, −15% damage",SkillTags.Damage,EffectKind.Pulse),
        new(Support.SummonMastery,"+25% summon damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.RapidRecovery,"+15% cooldown reduction, −12% damage",SkillTags.Damage),
        new(Support.SwiftFlight,"+50% projectile velocity",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.LongArc,"+60% jump distance",SkillTags.Chain,EffectKind.Chain),
        new(Support.DeepWounds,"+50% status duration",SkillTags.Status),
        new(Support.Efficiency,"−2 primary cost, minimum 1"),
        new(Support.Reinforce,"+25 barrier",SkillTags.Defense,EffectKind.Shield),
        new(Support.Mending,"+12 health restored",SkillTags.Healing,EffectKind.Heal),
        new(Support.Retinue,"+1 summon cap (max 6), −15% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.Satellite,"+2 orbit blades",SkillTags.Orbit,EffectKind.Orbit)
    ];

    public bool Fits(SkillDefinition skill)
    {
        var e=skill.Effect;
        if ((skill.Tags & Tags)!=Tags || Kind!=null && Kind!=e.Kind) return false;
        return Id switch
        {
            Support.Piercing => e.Radius==0,
            Support.FocusedImpact or Support.ExpandedReach => e.Radius>0,
            Support.Lingering => e.Duration>0,
            Support.ElementalInfusion => e.Type==DamageType.Physical,
            Support.FuryInfusion => skill.Fuel=="Mana" && skill.Cost>0,
            Support.ToxicInfusion => e.Status==null,
            Support.EchoCasting => e.Duration==0,
            Support.DeepWounds => e.Status!=null,
            Support.Efficiency => skill.Cost>1,
            _ => true
        };
    }

    public static void Apply(Support support,ref SkillEffect e,ref SkillModifiers m)
    {
        switch (support)
        {
            case Support.Multishot: m=m with { ExtraShots=m.ExtraShots+2,Damage=m.Damage-.25f }; break;
            case Support.Piercing: e=e with { Pierce=e.Pierce+2 }; break;
            case Support.Chain: m=m with { ExtraChains=m.ExtraChains+2,Damage=m.Damage-.12f }; break;
            case Support.FocusedImpact: m=m with { Area=m.Area-.2f,Damage=m.Damage+.3f }; break;
            case Support.ExpandedReach: m=m with { Area=m.Area+.3f,Damage=m.Damage-.1f }; break;
            case Support.Lingering: m=m with { Duration=m.Duration+.3f }; break;
            case Support.ElementalInfusion: e=e with { Type=DamageType.Fire }; break;
            case Support.ToxicInfusion: e=e with { Status=StatusDefinition.Poison }; break;
            case Support.EchoCasting:
                e=e with { Duration=.35f,Interval=.3f };
                m=m with { Damage=m.Damage-.15f,Duration=0 };
                break;
            case Support.SummonMastery: m=m with { Damage=m.Damage+.25f }; break;
            case Support.RapidRecovery: m=m with { CooldownReduction=m.CooldownReduction+.15f, Damage=m.Damage-.12f }; break;
            case Support.SwiftFlight: e=e with { Speed=e.Speed*1.5f }; break;
            case Support.LongArc: e=e with { ChainRange=e.ChainRange*1.6f }; break;
            case Support.DeepWounds: m=m with { StatusDuration=m.StatusDuration+.5f }; break;
            case Support.Reinforce: e=e with { Power=e.Power+25 }; break;
            case Support.Mending: e=e with { Power=e.Power+12 }; break;
            case Support.Retinue: e=e with { Count=e.Count+1 }; m=m with { Damage=m.Damage-.15f }; break;
            case Support.Satellite: e=e with { Count=e.Count+2 }; break;
        }
    }
}

public sealed partial class Hero
{
    public Dictionary<string,Support> Supports { get; init; } = new();
    public Support Attached(string id) => Supports.GetValueOrDefault(id);
    public bool CanSupport(string id,Support support) => Unlocked.Contains(id) &&
        SkillCatalog.All.FirstOrDefault(s=>s.Id==id) is {} def &&
        SupportRule.All.Any(rule=>rule.Id==support && rule.Fits(def));

    public bool Attach(string id,Support support)
    {
        if (support==Support.None) return Supports.Remove(id);
        if (!CanSupport(id,support)) return false;
        Supports[id]=support;
        return true;
    }
}
