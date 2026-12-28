using System;

public enum Activation { Manual, Automatic }
public enum Targeting { Direction, Self, Nearest }
public enum EffectKind { Projectile, Pulse, Chain, Orbit, Heal }
[Flags]
public enum SkillTags { Damage = 1, Area = 2, Projectile = 4, Chain = 8, Duration = 16, Healing = 32, Orbit = 64, Status = 128 }

public sealed record SkillEffect(EffectKind Kind, int Power, DamageType Type = DamageType.Physical,
    float Radius = 0, float Duration = 0, float Interval = 0, int Count = 1, float Speed = 0,
    float ChainRange = 0, StatusDefinition? Status = null);

public sealed record SkillDefinition(string Id, string Name, string Description, Activation Activation,
    Targeting Target, float Cooldown, int Cost, float Range, SkillTags Tags, SkillEffect Effect,
    string Icon = "res://icon.svg", string Fuel = "Mana", int Reserve = 0, string? RequiredStack = null, int SpendStacks = 0);

public readonly record struct SkillModifiers(float Damage = 0, float CooldownReduction = 0,
    float Area = 0, int ExtraShots = 0, int ExtraChains = 0, float Duration = 0, int ExtraBlades = 0, float StatusDuration = 0)
{
    public SkillModifiers Compatible(SkillTags tags) => new(
        tags.HasFlag(SkillTags.Damage) ? Damage : 0, Math.Clamp(CooldownReduction, 0, .9f),
        tags.HasFlag(SkillTags.Area) ? Area : 0,
        tags.HasFlag(SkillTags.Projectile) ? ExtraShots : 0,
        tags.HasFlag(SkillTags.Chain) ? ExtraChains : 0,
        tags.HasFlag(SkillTags.Duration) ? Duration : 0,
        tags.HasFlag(SkillTags.Orbit) ? ExtraBlades : 0,
        tags.HasFlag(SkillTags.Status) ? StatusDuration : 0);
}

public static class SkillCatalog
{
    public static readonly SkillDefinition Fireball = new("fireball", "Fireball", "Launch an explosive burning orb.",
        Activation.Manual, Targeting.Direction, .85f, 16, 660,
        SkillTags.Projectile | SkillTags.Area | SkillTags.Damage | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Projectile, 20, DamageType.Fire, Radius: 92, Speed: 570, Status: StatusDefinition.Burn));

    public static readonly SkillDefinition Whirlwind = new("whirlwind", "Whirlwind", "Sweep repeatedly while moving.",
        Activation.Manual, Targeting.Self, 4, 25, 115,
        SkillTags.Area | SkillTags.Duration | SkillTags.Damage,
        new(EffectKind.Pulse, 9, Radius: 115, Duration: 1.5f, Interval: .25f), Fuel: "Rage");

    public static readonly SkillDefinition Lightning = new("lightning", "Chain Lightning", "Jump between distinct visible targets.",
        Activation.Automatic, Targeting.Nearest, 2, 0, 380, SkillTags.Chain | SkillTags.Damage,
        new(EffectKind.Chain, 23, DamageType.Lightning, Count: 5, ChainRange: 145));

    public static readonly SkillDefinition Orbit = new("orbit", "Blade Orbit", "Orbiting blades share a contact timer.",
        Activation.Automatic, Targeting.Nearest, 6, 0, 190,
        SkillTags.Area | SkillTags.Duration | SkillTags.Damage | SkillTags.Orbit,
        new(EffectKind.Orbit, 12, Radius: 88, Duration: 4, Interval: .4f, Count: 3, Speed: 4));

    public static readonly SkillDefinition Nova = new("nova", "Frost Nova", "Chill nearby enemies.",
        Activation.Automatic, Targeting.Nearest, 4, 12, 155,
        SkillTags.Area | SkillTags.Damage | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Pulse, 6, DamageType.Cold, Radius: 155, Status: StatusDefinition.Chill), Reserve: 16);

    public static readonly SkillDefinition Aura = new("aura", "Healing Aura", "Restore lost health.",
        Activation.Automatic, Targeting.Self, 3, 10, 0, SkillTags.Healing, new(EffectKind.Heal, 22), Reserve: 16);

    public static readonly System.Collections.Generic.IReadOnlyList<SkillDefinition> All =
        Array.AsReadOnly(new[] { Fireball, Whirlwind, Lightning, Orbit, Nova, Aura });
}
