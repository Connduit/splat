using System;

public enum Activation { Manual, Automatic }
public enum Targeting { Direction, Self, Nearest, Cursor }
public enum EffectKind { Projectile, Pulse, Chain, Orbit, Heal, Sweep, Ground, Trap, Summon, Drain, Corpse, Shield, Cry, Step, Mark }
[Flags]
public enum SkillTags { Damage = 1, Area = 2, Projectile = 4, Chain = 8, Duration = 16, Healing = 32, Orbit = 64, Status = 128, Melee = 256, Summon = 512, Trap = 1024, Defense = 2048 }

public sealed record SkillEffect(EffectKind Kind, int Power, DamageType Type = DamageType.Physical,
    float Radius = 0, float Duration = 0, float Interval = 0, int Count = 1, float Speed = 0,
    float ChainRange = 0, StatusDefinition? Status = null, int Pierce = 1, float Delay = 0, float Reach = 0, bool Solitary = false);

public sealed record SkillDefinition(string Id, string Name, string Description, Activation Activation,
    Targeting Target, float Cooldown, int Cost, float Range, SkillTags Tags, SkillEffect Effect,
    string Icon = "res://icon.svg", string Fuel = "Mana", int Reserve = 0, string? RequiredStack = null, int SpendStacks = 0, string School = "", int UnlockLevel = 2)
{
    internal string GemBonus(int level)
    {
        int steps = Math.Max(1, level-1);
        string bonus = Effect.Kind switch
        {
            EffectKind.Heal => $"+{steps} HP healed",
            EffectKind.Shield => $"+{3*steps} barrier",
            EffectKind.Cry => $"+{steps}% hit damage",
            EffectKind.Mark => $"+{5*steps}% mark duration",
            _ => $"+{5*steps}% damage"
        };
        return (level==1 ? "Next level " : "Gem bonus ") + bonus;
    }

    public string Requirement => RequiredStack != null ? $"{SpendStacks}+ {RequiredStack}" :
        Cost == 0 ? "Cooldown" : $"{Cost} {Fuel}";
}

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
        Activation.Manual, Targeting.Direction, .32f, 16, 660,
        SkillTags.Projectile | SkillTags.Area | SkillTags.Damage | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Projectile, 20, DamageType.Fire, Radius: 92, Speed: 570, Status: StatusDefinition.Burn),
        School: "Mage", UnlockLevel: 2);

    public static readonly SkillDefinition Whirlwind = new("whirlwind", "Whirlwind", "Sweep repeatedly while moving.",
        Activation.Manual, Targeting.Self, 1.65f, 25, 115,
        SkillTags.Area | SkillTags.Duration | SkillTags.Damage | SkillTags.Melee,
        new(EffectKind.Pulse, 9, Radius: 115, Duration: 1.5f, Interval: .25f), Fuel: "Rage",
        School: "Warrior", UnlockLevel: 2);

    public static readonly SkillDefinition Lightning = new("lightning", "Chain Lightning", "Jump between distinct visible targets.",
        Activation.Automatic, Targeting.Nearest, 1.1f, 12, 380, SkillTags.Chain | SkillTags.Damage,
        new(EffectKind.Chain, 23, DamageType.Lightning, Count: 5, ChainRange: 145), Reserve: 16,
        School: "Mage", UnlockLevel: 2);

    public static readonly SkillDefinition Orbit = new("orbit", "Blade Orbit", "Orbiting blades share a contact timer.",
        Activation.Automatic, Targeting.Nearest, 4f, 12, 190,
        SkillTags.Area | SkillTags.Duration | SkillTags.Damage | SkillTags.Orbit,
        new(EffectKind.Orbit, 12, Radius: 88, Duration: 4, Interval: .4f, Count: 3, Speed: 4),
        Fuel: "Primary", Reserve: 12, School: "Warrior", UnlockLevel: 3);

    public static readonly SkillDefinition Nova = new("nova", "Frost Nova", "Chill nearby enemies.",
        Activation.Automatic, Targeting.Nearest, 2f, 14, 155,
        SkillTags.Area | SkillTags.Damage | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Pulse, 6, DamageType.Cold, Radius: 155, Status: StatusDefinition.Chill),
        Fuel: "Mana", Reserve: 12, School: "Mage", UnlockLevel: 4);

    public static readonly SkillDefinition Aura = new("aura", "Healing Aura", "Restore lost health.",
        Activation.Automatic, Targeting.Self, 3.5f, 10, 0, SkillTags.Healing, new(EffectKind.Heal, 16), Reserve: 16,
        School: "Paladin", UnlockLevel: 5);

    public static readonly SkillDefinition Cleave = new("cleave", "Cleave", "Sweep a frontal arc.",
        Activation.Manual, Targeting.Direction, .28f, 10, 112,
        SkillTags.Damage | SkillTags.Area | SkillTags.Melee,
        new(EffectKind.Sweep, 27, DamageType.Physical, Radius: 112), Fuel: "Rage",
        School: "Warrior", UnlockLevel: 6);

    public static readonly SkillDefinition Flurry = new("flurry", "Flurry", "Strike three times along your aim.",
        Activation.Manual, Targeting.Direction, .42f, 14, 97,
        SkillTags.Damage | SkillTags.Area | SkillTags.Melee | SkillTags.Duration,
        new(EffectKind.Sweep, 12, DamageType.Physical, Radius: 97, Duration: .36f, Interval: .12f), Fuel: "Energy",
        School: "Rogue", UnlockLevel: 7);

    public static readonly SkillDefinition VenomBlades = new("venom", "Venom Blades", "Throw three poisoned knives.",
        Activation.Automatic, Targeting.Nearest, 1.5f, 12, 410,
        SkillTags.Damage | SkillTags.Projectile | SkillTags.Status,
        new(EffectKind.Projectile, 10, DamageType.Poison, Count: 3, Speed: 520, Status: StatusDefinition.Poison),
        Fuel: "Primary", Reserve: 12, School: "Rogue", UnlockLevel: 8);

    public static readonly SkillDefinition PiercingShot = new("piercing", "Piercing Shot", "Pass through up to five enemies.",
        Activation.Manual, Targeting.Direction, .32f, 12, 690,
        SkillTags.Damage | SkillTags.Projectile,
        new(EffectKind.Projectile, 29, DamageType.Physical, Speed: 790, Pierce: 5), Fuel: "Energy",
        School: "Ranger", UnlockLevel: 9);

    public static readonly SkillDefinition RainOfArrows = new("rain", "Rain of Arrows", "Bombard a nearby group in three waves.",
        Activation.Automatic, Targeting.Nearest, 3f, 16, 490,
        SkillTags.Damage | SkillTags.Area | SkillTags.Duration,
        new(EffectKind.Ground, 15, DamageType.Physical, Radius: 105, Duration: 1.3f, Interval: .3f, Delay: .5f), Fuel: "Energy", Reserve: 16,
        School: "Ranger", UnlockLevel: 10);

    public static readonly SkillDefinition SoulBolt = new("bolt", "Soul Bolt", "Fire a bolt that inflicts rot on impact.",
        Activation.Manual, Targeting.Direction, .3f, 10, 580,
        SkillTags.Damage | SkillTags.Projectile | SkillTags.Status,
        new(EffectKind.Projectile, 23, DamageType.Shadow, Speed: 510, Status: StatusDefinition.Rot), Fuel: "Mana",
        School: "Necromancer", UnlockLevel: 11);

    public static readonly SkillDefinition RaiseSkeleton = new("skeleton", "Raise Skeleton", "Maintain up to three melee skeletons.",
        Activation.Automatic, Targeting.Nearest, 1.5f, 12, 400,
        SkillTags.Damage | SkillTags.Summon,
        new(EffectKind.Summon, 14, DamageType.Shadow, Count: 3, Speed: 168, Interval: 1, Reach: 52), Fuel: "Mana", Reserve: 16,
        School: "Necromancer", UnlockLevel: 12);

    public static readonly SkillDefinition HolyStrike = new("strike", "Holy Strike", "Smite in an arc with your weapon.",
        Activation.Manual, Targeting.Direction, .35f, 9, 105,
        SkillTags.Damage | SkillTags.Area | SkillTags.Melee,
        new(EffectKind.Sweep, 19, DamageType.Holy, Radius: 105), Fuel: "Mana",
        School: "Paladin", UnlockLevel: 13);

    public static readonly SkillDefinition Earthshatter = new("earth", "Earthshatter", "Stagger nearby foes with a heavy slam.",
        Activation.Manual, Targeting.Self, 2.4f, 21, 156,
        SkillTags.Damage | SkillTags.Area | SkillTags.Status,
        new(EffectKind.Pulse, 54, DamageType.Physical, Radius: 156, Status: StatusDefinition.Stagger), Fuel: "Rage",
        School: "Warrior", UnlockLevel: 14);

    public static readonly SkillDefinition BattleCry = new("cry", "Battle Cry", "Empower direct hits near enemies.",
        Activation.Automatic, Targeting.Nearest, 6f, 14, 300,
        SkillTags.Defense | SkillTags.Duration,
        new(EffectKind.Cry, 30, DamageType.Physical, Duration: 5),
        Fuel: "Primary", Reserve: 12, School: "Warrior", UnlockLevel: 15);

    public static readonly SkillDefinition IronRetaliation = new("retaliation", "Iron Retaliation", "Shockwave after a block, ward hit or evade.",
        Activation.Automatic, Targeting.Nearest, 1.2f, 8, 145,
        SkillTags.Damage | SkillTags.Area,
        new(EffectKind.Ground, 40, DamageType.Physical, Radius: 145),
        Fuel: "Primary", Reserve: 12, School: "Warrior", UnlockLevel: 16);

    public static readonly SkillDefinition ArcaneLance = new("lance", "Arcane Lance", "Skewer eight targets in a line.",
        Activation.Manual, Targeting.Direction, .55f, 17, 760,
        SkillTags.Damage | SkillTags.Projectile,
        new(EffectKind.Projectile, 36, DamageType.Arcane, Pierce: 8, Speed: 1100), Fuel: "Mana",
        School: "Mage", UnlockLevel: 17);

    public static readonly SkillDefinition Meteor = new("meteor", "Meteor", "Call a delayed burning impact on the nearest foe.",
        Activation.Manual, Targeting.Nearest, 6f, 36, 500,
        SkillTags.Damage | SkillTags.Area | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Ground, 120, DamageType.Fire, Radius: 148, Duration: 1.1f, Interval: 5, Delay: 1, Status: StatusDefinition.Burn), Fuel: "Mana",
        School: "Mage", UnlockLevel: 18);

    public static readonly SkillDefinition ArcaneFamiliar = new("familiar", "Arcane Familiar", "Bind one ranged orb while equipped.",
        Activation.Automatic, Targeting.Nearest, 2.5f, 20, 420,
        SkillTags.Damage | SkillTags.Summon,
        new(EffectKind.Summon, 18, DamageType.Arcane, Speed: 230, Interval: .85f, Reach: 290), Fuel: "Mana", Reserve: 16,
        School: "Mage", UnlockLevel: 19);

    public static readonly SkillDefinition Shadowstep = new("step", "Shadowstep", "Evade briefly and strike after a clear blink.",
        Activation.Manual, Targeting.Direction, 2f, 18, 185,
        SkillTags.Damage | SkillTags.Area | SkillTags.Melee,
        new(EffectKind.Step, 34, DamageType.Shadow, Radius: 95), Fuel: "Energy",
        School: "Rogue", UnlockLevel: 20);

    public static readonly SkillDefinition Execution = new("execution", "Execution", "Spend all Combo Points for a stronger melee arc.",
        Activation.Manual, Targeting.Direction, 1f, 0, 105,
        SkillTags.Damage | SkillTags.Area | SkillTags.Melee,
        new(EffectKind.Sweep, 64, DamageType.Physical, Radius: 105), RequiredStack: "Combo Points", SpendStacks: 1,
        School: "Rogue", UnlockLevel: 21);

    public static readonly SkillDefinition PhantomEcho = new("echo", "Phantom Echo", "Summon a shade after evading or Shadowstep.",
        Activation.Automatic, Targeting.Nearest, 3f, 10, 390,
        SkillTags.Damage | SkillTags.Summon | SkillTags.Duration,
        new(EffectKind.Summon, 25, DamageType.Shadow, Speed: 360, Interval: .4f, Reach: 100, Duration: 4),
        Fuel: "Primary", Reserve: 12, School: "Rogue", UnlockLevel: 22);

    public static readonly SkillDefinition SmokeVeil = new("smoke", "Smoke Veil", "Shroud a nearby group in slowing smoke.",
        Activation.Automatic, Targeting.Nearest, 4f, 14, 240,
        SkillTags.Damage | SkillTags.Area | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Ground, 2, DamageType.Shadow, Radius: 115, Duration: 4, Interval: .5f, Status: StatusDefinition.Smoke),
        Fuel: "Primary", Reserve: 12, School: "Rogue", UnlockLevel: 23);

    public static readonly SkillDefinition ArrowVolley = new("volley", "Arrow Volley", "Fan out five arrows.",
        Activation.Manual, Targeting.Direction, .8f, 22, 570,
        SkillTags.Damage | SkillTags.Projectile,
        new(EffectKind.Projectile, 16, DamageType.Physical, Count: 5, Speed: 710), Fuel: "Energy",
        School: "Ranger", UnlockLevel: 24);

    public static readonly SkillDefinition Deadeye = new("deadeye", "Deadeye", "Fire a guaranteed critical shot.",
        Activation.Manual, Targeting.Direction, 2.6f, 22, 950,
        SkillTags.Damage | SkillTags.Projectile,
        new(EffectKind.Projectile, 94, DamageType.Physical, Speed: 1300), Fuel: "Energy",
        School: "Ranger", UnlockLevel: 25);

    public static readonly SkillDefinition PrimalCompanion = new("companion", "Primal Companion", "Call a persistent hunting wolf.",
        Activation.Automatic, Targeting.Nearest, 2f, 14, 460,
        SkillTags.Damage | SkillTags.Summon,
        new(EffectKind.Summon, 24, DamageType.Physical, Speed: 265, Interval: .82f, Reach: 58),
        Fuel: "Primary", Reserve: 12, School: "Ranger", UnlockLevel: 26);

    public static readonly SkillDefinition EmberTrap = new("trap", "Ember Trap", "Arm one explosive trap beneath a foe.",
        Activation.Automatic, Targeting.Nearest, 2.4f, 14, 380,
        SkillTags.Damage | SkillTags.Area | SkillTags.Trap | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Trap, 66, DamageType.Fire, Radius: 120, Duration: 7, Delay: .45f, Status: StatusDefinition.Burn),
        Fuel: "Primary", Reserve: 12, School: "Ranger", UnlockLevel: 27);

    public static readonly SkillDefinition CorpseBurst = new("burst", "Corpse Burst", "Detonate the latest visible corpse.",
        Activation.Manual, Targeting.Self, .55f, 10, 380,
        SkillTags.Damage | SkillTags.Area,
        new(EffectKind.Corpse, 80, DamageType.Shadow, Radius: 145), Fuel: "Mana",
        School: "Necromancer", UnlockLevel: 28);

    public static readonly SkillDefinition SiphonLife = new("siphon", "Siphon Life", "Drain half the damage dealt, up to 18 HP.",
        Activation.Manual, Targeting.Nearest, 1.8f, 18, 300,
        SkillTags.Damage,
        new(EffectKind.Drain, 40, DamageType.Shadow, Count: 18), Fuel: "Mana",
        School: "Necromancer", UnlockLevel: 29);

    public static readonly SkillDefinition PlagueAura = new("plague", "Plague Aura", "Pulse poison around you.",
        Activation.Automatic, Targeting.Nearest, 4f, 18, 119,
        SkillTags.Damage | SkillTags.Area | SkillTags.Duration | SkillTags.Status,
        new(EffectKind.Pulse, 7, DamageType.Poison, Radius: 119, Duration: 4, Interval: .8f, Status: StatusDefinition.Poison),
        Fuel: "Mana", Reserve: 12, School: "Necromancer", UnlockLevel: 30);

    public static readonly SkillDefinition WanderingSouls = new("souls", "Wandering Souls", "Release three seeking spirits for five seconds.",
        Activation.Automatic, Targeting.Nearest, 5f, 20, 400,
        SkillTags.Damage | SkillTags.Summon | SkillTags.Duration,
        new(EffectKind.Summon, 22, DamageType.Shadow, Count: 3, Speed: 310, Interval: .7f, Reach: 70, Duration: 5), Fuel: "Mana", Reserve: 16,
        School: "Necromancer", UnlockLevel: 31);

    public static readonly SkillDefinition DivineJudgment = new("judgment", "Divine Judgment", "Smite the nearest group with holy light.",
        Activation.Manual, Targeting.Nearest, 3f, 22, 400,
        SkillTags.Damage | SkillTags.Area,
        new(EffectKind.Ground, 110, DamageType.Holy, Radius: 135), Fuel: "Mana",
        School: "Paladin", UnlockLevel: 32);

    public static readonly SkillDefinition DivineShield = new("divine-shield", "Divine Shield", "Absorb damage for a limited time.",
        Activation.Manual, Targeting.Self, 8f, 24, 0,
        SkillTags.Defense | SkillTags.Duration,
        new(EffectKind.Shield, 85, DamageType.Holy, Duration: 5), Fuel: "Mana",
        School: "Paladin", UnlockLevel: 33);

    public static readonly SkillDefinition Consecration = new("consecration", "Consecration", "Sanctify the ground beneath you.",
        Activation.Automatic, Targeting.Nearest, 5f, 20, 128,
        SkillTags.Damage | SkillTags.Area | SkillTags.Duration,
        new(EffectKind.Ground, 15, DamageType.Holy, Radius: 128, Duration: 5, Interval: .7f),
        Fuel: "Mana", Reserve: 12, School: "Paladin", UnlockLevel: 34);

    public static readonly SkillDefinition MarkOfJudgment = new("mark", "Mark of Judgment", "Mark a foe for 20% more direct damage.",
        Activation.Automatic, Targeting.Nearest, 1.5f, 8, 430,
        SkillTags.Defense | SkillTags.Status,
        new(EffectKind.Mark, 0, DamageType.Holy, Status: StatusDefinition.Judgment),
        Fuel: "Mana", Reserve: 12, School: "Paladin", UnlockLevel: 35);

    public static readonly System.Collections.Generic.IReadOnlyList<SkillDefinition> All =
        Array.AsReadOnly<SkillDefinition>([ Fireball, Whirlwind, Lightning, Orbit, Nova, Aura,
            Cleave, Flurry, VenomBlades, PiercingShot, RainOfArrows, SoulBolt, RaiseSkeleton, HolyStrike,
            Earthshatter, BattleCry, IronRetaliation, ArcaneLance, Meteor, ArcaneFamiliar, Shadowstep, Execution, PhantomEcho, SmokeVeil, ArrowVolley, Deadeye, PrimalCompanion, EmberTrap, CorpseBurst, SiphonLife, PlagueAura, WanderingSouls, DivineJudgment, DivineShield, Consecration, MarkOfJudgment, .. Arts.Library() ]);
}
