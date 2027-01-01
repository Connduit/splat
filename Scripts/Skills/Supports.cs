using System.Text.Json;
using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

public enum Support
{
    None, Multishot, Piercing, Chain, FocusedImpact, ExpandedReach, Lingering,
    ElementalInfusion, FuryInfusion, ToxicInfusion, EchoCasting, SummonMastery,
    RapidRecovery, SwiftFlight, LongArc, DeepWounds, Efficiency, Reinforce,
    Mending, Retinue, Satellite,
    RimeBinding, VenomBinding, EmberBinding, TerrorBinding,
    WinterBinding, BlightBinding, DazeBinding, AshBinding,
    PlagueBinding, HallowedPact, InfernalPact, SpectralPact,
    SerratedPact, VirulentPact, StormPact, MysticPact,
    GlacialPact, RadiantPact, LoneTitan, Legion,
    Feral, Siege, Needle, Shrapnel,
    Scatter, Rail, Grounding, DenseWeb,
    StaticLeap, Quickstep, Broadside, Backdraft,
    Detonation, Quake, HairTrigger, SiegeMine,
    InnerRing, OuterRing, BloodDraw, Flash, ProtectiveCasting, QuickBlood, Spellsteel, SpiritArrows, Contagion, Executioner, GuardedStrike, Crosswind, ArcCompression, RacingOrbit, DeepRoots, TwinStroke, Lifebond
}

public sealed record SupportRule(Support Id,string Description,SkillTags Tags=0,EffectKind? Kind=null)
{
    public static readonly SupportRule[] All = [
        new(Support.Contagion,"Spread status to 3 nearby foes every 0.4s, −20% damage",SkillTags.Damage|SkillTags.Status),
        new(Support.Executioner,"+50% vs foes under 35% life, −15% damage",SkillTags.Damage),
        new(Support.GuardedStrike,"Barrier or shield at cast grants +40% damage, −12% damage",SkillTags.Damage),
        new(Support.ProtectiveCasting,"9 barrier for 4s on cast, −20% damage",SkillTags.Damage),
        new(Support.QuickBlood,"Mana → 125% Energy, needs Energy",SkillTags.Damage),
        new(Support.Spellsteel,"Rage → 120% Mana, needs Mana",SkillTags.Damage),
        new(Support.SpiritArrows,"Energy → 130% Mana, needs Mana",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Multishot,"+2 shots, −25% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Piercing,"+2 hits per non-explosive shot",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Chain,"+2 targets, −12% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.FocusedImpact,"+30% damage, −20% radius",SkillTags.Damage|SkillTags.Area),
        new(Support.ExpandedReach,"+30% radius, −10% damage",SkillTags.Damage|SkillTags.Area),
        new(Support.Lingering,"+30% active duration",SkillTags.Duration),
        new(Support.ElementalInfusion,"Physical hits become fire hits",SkillTags.Damage),
        new(Support.FuryInfusion,"Mana → 85% Rage, requires a Rage pool",SkillTags.Projectile,EffectKind.Projectile),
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
        new(Support.Satellite,"+2 orbit blades",SkillTags.Orbit,EffectKind.Orbit),
        new(Support.RimeBinding,"Replace status with Chill, -15% damage",SkillTags.Melee,EffectKind.Sweep),
        new(Support.VenomBinding,"Replace status with Poison, -15% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.EmberBinding,"Replace status with Burn, -15% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.TerrorBinding,"Replace status with Smoke, -15% damage",SkillTags.Orbit,EffectKind.Orbit),
        new(Support.WinterBinding,"Replace status with Freeze, -15% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.BlightBinding,"Replace status with Rot, -15% damage",SkillTags.Area,EffectKind.Pulse),
        new(Support.DazeBinding,"Replace status with Stagger, -15% damage",SkillTags.Area,EffectKind.Ground),
        new(Support.AshBinding,"Replace status with Burn, -15% damage",SkillTags.Healing,EffectKind.Drain),
        new(Support.PlagueBinding,"Replace status with Poison, -15% damage",SkillTags.Trap,EffectKind.Trap),
        new(Support.HallowedPact,"Deal Holy damage, +20% cooldown, +25% damage",SkillTags.Melee,EffectKind.Sweep),
        new(Support.InfernalPact,"Deal Fire damage, +20% cooldown, +25% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.SpectralPact,"Deal Shadow damage, +20% cooldown, +25% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.SerratedPact,"Deal Physical damage, +20% cooldown, +25% damage",SkillTags.Orbit,EffectKind.Orbit),
        new(Support.VirulentPact,"Deal Poison damage, +20% cooldown, +25% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.StormPact,"Deal Lightning damage, +20% cooldown, +25% damage",SkillTags.Area,EffectKind.Pulse),
        new(Support.MysticPact,"Deal Arcane damage, +20% cooldown, +25% damage",SkillTags.Area,EffectKind.Ground),
        new(Support.GlacialPact,"Deal Cold damage, +20% cooldown, +25% damage",SkillTags.Healing,EffectKind.Drain),
        new(Support.RadiantPact,"Deal Holy damage, +20% cooldown, +25% damage",SkillTags.Trap,EffectKind.Trap),
        new(Support.LoneTitan,"One summon, double reach, +65% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.Legion,"+2 capacity (max 6), +25% speed, -32% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.Feral,"Twice as frequent strikes, half reach, -28% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.Siege,"+160 reach, half movement speed, -10% damage",SkillTags.Summon,EffectKind.Summon),
        new(Support.Needle,"Remove blast, +4 pierces, +15% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Shrapnel,"Replace pierce with 75 blast, -22% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Scatter,"+4 shots at half speed, -40% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Rail,"One shot at double speed, +60% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.Grounding,"One target only, +85% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.DenseWeb,"+5 targets, half jump reach, -25% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.StaticLeap,"Double jump reach, two targets, +20% damage",SkillTags.Chain,EffectKind.Chain),
        new(Support.Quickstep,"Cut every 0.2s for 0.5s, -44% damage",SkillTags.Melee,EffectKind.Sweep),
        new(Support.Broadside,"+60% sweep reach, -22% damage",SkillTags.Melee,EffectKind.Sweep),
        new(Support.Backdraft,"Turn sweep into full circle, -24% damage",SkillTags.Melee,EffectKind.Sweep),
        new(Support.Detonation,"One burst after 0.6s, +65% damage",SkillTags.Area,EffectKind.Ground),
        new(Support.Quake,"Pulse every 0.25s for 1s, -52% damage",SkillTags.Area,EffectKind.Ground),
        new(Support.HairTrigger,"Arm instantly, +35% radius, -18% damage",SkillTags.Trap,EffectKind.Trap),
        new(Support.SiegeMine,"Arm after 1.4s, +42% damage",SkillTags.Trap,EffectKind.Trap),
        new(Support.InnerRing,"Half radius, twice as frequent hits, -25% damage",SkillTags.Orbit,EffectKind.Orbit),
        new(Support.OuterRing,"+60% radius and double speed, -14% damage",SkillTags.Orbit,EffectKind.Orbit),
        new(Support.BloodDraw,"Double heal cap, -12% damage",SkillTags.Healing,EffectKind.Drain),
        new(Support.Crosswind,"+2 shots, +30% speed, −30% damage",SkillTags.Projectile,EffectKind.Projectile),
        new(Support.ArcCompression,"+3 chain targets, −35% jump range",SkillTags.Chain,EffectKind.Chain),
        new(Support.RacingOrbit,"+75% rotation speed, −20% radius",SkillTags.Orbit,EffectKind.Orbit),
        new(Support.DeepRoots,"+50% trap radius, +0.6s arming delay",SkillTags.Trap,EffectKind.Trap),
        new(Support.TwinStroke,"Strike again after 0.18s, −35% damage",SkillTags.Melee,EffectKind.Sweep),
        new(Support.Lifebond,"+8 drain healing cap, +20% damage, +25% cooldown",SkillTags.Healing,EffectKind.Drain),
        new(Support.Flash,"One instant pulse, +80% damage",SkillTags.Area,EffectKind.Pulse)
    ];

    private static readonly Dictionary<Support,SupportRule> Rules=All.ToDictionary(rule=>rule.Id);

    // A fixed count or replacement effect must not silently discard another link.
    private static bool Overrides(Support a,Support b) => a switch
    {
        Support.Rail => b is Support.Multishot or Support.Crosswind or Support.Scatter,
        Support.Grounding or Support.StaticLeap => b is Support.Chain or Support.DenseWeb or Support.ArcCompression
            or Support.Grounding or Support.StaticLeap,
        Support.LongArc => b==Support.Grounding,
        Support.LoneTitan => b is Support.Legion or Support.Retinue,
        Support.Shrapnel => b==Support.Piercing,
        Support.Needle => b is Support.FocusedImpact or Support.ExpandedReach,
        Support.TwinStroke => b==Support.Quickstep,
        Support.HairTrigger => b is Support.SiegeMine or Support.DeepRoots,
        Support.SiegeMine => b==Support.DeepRoots,
        Support.Flash => b==Support.Lingering,
        Support.ToxicInfusion => b==Support.WinterBinding,
        Support.ElementalInfusion => b is >=Support.HallowedPact and <=Support.RadiantPact,
        _ => ResourcePlan.Transfer(a)!=null && ResourcePlan.Transfer(b)!=null
    };

    internal static bool Conflicts(Support a,Support b) =>
        a!=b && (Overrides(a,b) || Overrides(b,a));

    public bool Fits(SkillDefinition skill)
    {
        var e=skill.Effect;
        if ((skill.Tags & Tags)!=Tags || Kind!=null && Kind!=e.Kind) return false;
        return Id switch
        {
            Support.TwinStroke => e.Duration==0,
            Support.QuickBlood => skill.Fuel=="Mana" && skill.Cost>0,
            Support.Spellsteel => skill.Fuel=="Rage" && skill.Cost>0,
            Support.SpiritArrows => skill.Fuel=="Energy" && skill.Cost>0,
            Support.Contagion => e.Status!=null,
            Support.Piercing => e.Radius==0,
            Support.FocusedImpact or Support.ExpandedReach => e.Radius>0,
            Support.Lingering => e.Duration>0,
            Support.ElementalInfusion => e.Type==DamageType.Physical,
            Support.FuryInfusion => skill.Fuel=="Mana" && skill.Cost>0,
            Support.ToxicInfusion => e.Status==null,
            Support.EchoCasting => e.Duration==0,
            Support.DeepWounds => e.Status!=null,
            Support.Efficiency => skill.Cost>1,
            Support.RimeBinding => e.Status!=StatusDefinition.Chill,
            Support.VenomBinding => e.Status!=StatusDefinition.Poison,
            Support.EmberBinding => e.Status!=StatusDefinition.Burn,
            Support.TerrorBinding => e.Status!=StatusDefinition.Smoke,
            Support.WinterBinding => e.Status!=StatusDefinition.Freeze,
            Support.BlightBinding => e.Status!=StatusDefinition.Rot,
            Support.DazeBinding => e.Status!=StatusDefinition.Stagger,
            Support.AshBinding => e.Status!=StatusDefinition.Burn,
            Support.PlagueBinding => e.Status!=StatusDefinition.Poison,
            Support.HallowedPact => e.Type!=DamageType.Holy,
            Support.InfernalPact => e.Type!=DamageType.Fire,
            Support.SpectralPact => e.Type!=DamageType.Shadow,
            Support.SerratedPact => e.Type!=DamageType.Physical,
            Support.VirulentPact => e.Type!=DamageType.Poison,
            Support.StormPact => e.Type!=DamageType.Lightning,
            Support.MysticPact => e.Type!=DamageType.Arcane,
            Support.GlacialPact => e.Type!=DamageType.Cold,
            Support.RadiantPact => e.Type!=DamageType.Holy,
            Support.LoneTitan => e.Count>1,
            Support.Needle => e.Radius>0,
            Support.Shrapnel => e.Radius==0,
            Support.Rail => e.Count>1,
            Support.Quickstep => e.Duration==0,
            Support.Detonation => e.Interval>0 && e.Interval<e.Duration,
            Support.Quake => e.Duration==0 || e.Interval>=e.Duration,
            Support.Flash => e.Duration>0,
            _ => true
        };
    }

    public static void Apply(SkillDefinition skill,Support support,ref SkillEffect e,ref SkillModifiers m)
    {
        // Validate against the native effect before talents or other links reshape it.
        if (!Rules.TryGetValue(support,out var rule) || !rule.Fits(skill)) return;
        switch (support)
        {
            case Support.Crosswind:
                e=e with { Speed=e.Speed*1.3f };
                m=m with { ExtraShots=m.ExtraShots+2,Damage=m.Damage-.3f }; break;
            case Support.ArcCompression:
                e=e with { ChainRange=e.ChainRange*.65f };
                m=m with { ExtraChains=m.ExtraChains+3 }; break;
            case Support.RacingOrbit:
                e=e with { Speed=e.Speed*1.75f };
                m=m with { Area=m.Area-.2f }; break;
            case Support.DeepRoots:
                e=e with { Delay=e.Delay+.6f };
                m=m with { Area=m.Area+.5f }; break;
            case Support.TwinStroke:
                e=e with { Duration=.35f,Interval=.18f };
                m=m with { Damage=m.Damage-.35f }; break;
            case Support.Lifebond:
                e=e with { Count=e.Count+8 };
                m=m with { Damage=m.Damage+.2f,CooldownReduction=m.CooldownReduction-.25f }; break;
            case Support.RimeBinding:
                e=e with { Status=StatusDefinition.Chill };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.VenomBinding:
                e=e with { Status=StatusDefinition.Poison };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.EmberBinding:
                e=e with { Status=StatusDefinition.Burn };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.TerrorBinding:
                e=e with { Status=StatusDefinition.Smoke };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.WinterBinding:
                e=e with { Status=StatusDefinition.Freeze };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.BlightBinding:
                e=e with { Status=StatusDefinition.Rot };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.DazeBinding:
                e=e with { Status=StatusDefinition.Stagger };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.AshBinding:
                e=e with { Status=StatusDefinition.Burn };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.PlagueBinding:
                e=e with { Status=StatusDefinition.Poison };
                m=m with { Damage=m.Damage-0.15f }; break;
            case Support.HallowedPact:
                e=e with { Type=DamageType.Holy };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.InfernalPact:
                e=e with { Type=DamageType.Fire };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.SpectralPact:
                e=e with { Type=DamageType.Shadow };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.SerratedPact:
                e=e with { Type=DamageType.Physical };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.VirulentPact:
                e=e with { Type=DamageType.Poison };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.StormPact:
                e=e with { Type=DamageType.Lightning };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.MysticPact:
                e=e with { Type=DamageType.Arcane };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.GlacialPact:
                e=e with { Type=DamageType.Cold };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.RadiantPact:
                e=e with { Type=DamageType.Holy };
                m=m with { Damage=m.Damage+0.25f,CooldownReduction=m.CooldownReduction-.2f }; break;
            case Support.LoneTitan:
                e=e with { Count=1,Solitary=true,Reach=e.Reach*2 };
                m=m with { Damage=m.Damage+0.65f }; break;
            case Support.Legion:
                e=e with { Count=e.Count+2,Speed=e.Speed*1.25f };
                m=m with { Damage=m.Damage-0.32f }; break;
            case Support.Feral:
                e=e with { Interval=e.Interval*.5f,Reach=e.Reach*.5f };
                m=m with { Damage=m.Damage-0.28f }; break;
            case Support.Siege:
                e=e with { Reach=e.Reach+160,Speed=e.Speed*.5f };
                m=m with { Damage=m.Damage-0.10f }; break;
            case Support.Needle:
                e=e with { Radius=0,Pierce=e.Pierce+4 };
                m=m with { Damage=m.Damage+0.15f }; break;
            case Support.Shrapnel:
                e=e with { Radius=75,Pierce=1 };
                m=m with { Damage=m.Damage-0.22f }; break;
            case Support.Scatter:
                e=e with { Count=e.Count+4,Speed=e.Speed*.5f };
                m=m with { Damage=m.Damage-0.40f }; break;
            case Support.Rail:
                e=e with { Count=1,Speed=e.Speed*2 };
                m=m with { Damage=m.Damage+0.60f }; break;
            case Support.Grounding:
                e=e with { Count=1 };
                m=m with { Damage=m.Damage+0.85f }; break;
            case Support.DenseWeb:
                e=e with { Count=e.Count+5,ChainRange=e.ChainRange*.5f };
                m=m with { Damage=m.Damage-0.25f }; break;
            case Support.StaticLeap:
                e=e with { Count=2,ChainRange=e.ChainRange*2 };
                m=m with { Damage=m.Damage+0.20f }; break;
            case Support.Quickstep:
                e=e with { Interval=.2f,Duration=.5f };
                m=m with { Damage=m.Damage-0.44f }; break;
            case Support.Broadside:
                e=e with { Radius=e.Radius*1.6f };
                m=m with { Damage=m.Damage-0.22f }; break;
            case Support.Backdraft:
                e=e with { Kind=EffectKind.Pulse };
                m=m with { Damage=m.Damage-0.24f }; break;
            case Support.Detonation:
                e=e with { Duration=.7f,Delay=.6f,Interval=10 };
                m=m with { Damage=m.Damage+0.65f }; break;
            case Support.Quake:
                e=e with { Duration=1,Delay=0,Interval=.25f };
                m=m with { Damage=m.Damage-0.52f }; break;
            case Support.HairTrigger:
                e=e with { Delay=0,Radius=e.Radius*1.35f };
                m=m with { Damage=m.Damage-0.18f }; break;
            case Support.SiegeMine:
                e=e with { Delay=1.4f,Duration=System.Math.Max(3,e.Duration) };
                m=m with { Damage=m.Damage+0.42f }; break;
            case Support.InnerRing:
                e=e with { Radius=e.Radius*.5f,Interval=e.Interval*.5f };
                m=m with { Damage=m.Damage-0.25f }; break;
            case Support.OuterRing:
                e=e with { Radius=e.Radius*1.6f,Speed=e.Speed*2 };
                m=m with { Damage=m.Damage-0.14f }; break;
            case Support.BloodDraw:
                e=e with { Count=e.Count*2 };
                m=m with { Damage=m.Damage-0.12f }; break;
            case Support.Flash:
                e=e with { Duration=0,Interval=0 };
                m=m with { Damage=m.Damage+0.80f }; break;
            case Support.ProtectiveCasting: m=m with { Damage=m.Damage-.2f }; break;
            case Support.Contagion: m=m with { Damage=m.Damage-.2f }; break;
            case Support.Executioner: m=m with { Damage=m.Damage-.15f }; break;
            case Support.GuardedStrike: m=m with { Damage=m.Damage-.12f }; break;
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

// Old profiles and builds stored a single numeric support per skill.
[JsonConverter(typeof(SupportLinksConverter))]
public sealed class SupportLinks : Dictionary<string,Support[]>
{
    public SupportLinks() {}
    public SupportLinks(SupportLinks source) : base(source) {}
    internal bool ValidFor(Hero hero) => this.All(p=>p.Value is { Length: >0 and <=5 } &&
        p.Value.Distinct().Count()==p.Value.Length && !p.Value.Any(a=>p.Value.Any(b=>SupportRule.Conflicts(a,b))) &&
        p.Value.All(s=>hero.CanSupport(p.Key,s)));
}

public sealed class SupportLinksConverter : JsonConverter<SupportLinks>
{
    public override SupportLinks Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)
    {
        var links=new SupportLinks();
        using var doc=JsonDocument.ParseValue(ref reader);
        foreach (var entry in doc.RootElement.EnumerateObject())
        {
            var saved=entry.Value.ValueKind==JsonValueKind.Array
                ? entry.Value.Deserialize<Support[]>(options)! : [entry.Value.Deserialize<Support>(options)];
            // Older saves allowed mutually exclusive links. Keep the first one equipped.
            var kept=new List<Support>();
            foreach (var link in saved)
                if (!kept.Any(other=>SupportRule.Conflicts(other,link))) kept.Add(link);
            links[entry.Name]=kept.ToArray();
        }
        return links;
    }
    public override void Write(Utf8JsonWriter writer,SupportLinks value,JsonSerializerOptions options) =>
        JsonSerializer.Serialize<Dictionary<string,Support[]>>(writer,value,options);
}

public sealed partial class Hero
{
    public SupportLinks Supports { get; init; } = new();
    public Support[] Attached(string id) => Supports.GetValueOrDefault(id) ?? [];
    public bool CanSupport(string id,Support support) => Unlocked.Contains(id) &&
        SkillCatalog.All.FirstOrDefault(s=>s.Id==id) is {} def &&
        SupportRule.All.Any(rule=>rule.Id==support && rule.Fits(def));

    internal bool Attach(string id,Support support)
    {
        if (support==Support.None) return Supports.Remove(id);
        var current=Attached(id);
        if (!CanSupport(id,support) || current.Contains(support) || current.Length>=5 ||
            current.Any(s=>SupportRule.Conflicts(s,support))) return false;
        Supports[id]=[..current,support];
        return true;
    }

    internal bool Detach(string id,Support support)
    {
        var current=Attached(id);
        if (!current.Contains(support)) return false;
        if (current.Length==1) return Supports.Remove(id);
        Supports[id]=current.Where(s=>s!=support).ToArray();
        return true;
    }
}
