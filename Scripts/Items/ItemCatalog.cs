using System;
using System.Linq;
using System.Collections.Generic;

[Flags]
public enum ItemCategory
{
    Weapon = 1, Shield = 2, Armor = 4, Accessory = 8, Offhand = 16,
    Consumable = 32, Material = 64, Currency = 128,
    Equipment = Weapon | Shield | Armor | Accessory | Offhand
}
[Flags]
public enum GearSlot
{
    Main = 1, Off = 2, Helmet = 4, Chest = 8, Gloves = 16, Boots = 32,
    Belt = 64, Amulet = 128, Ring1 = 256, Ring2 = 512
}
public enum Quality { Common, Uncommon, Rare, Epic, Legendary, Mythic }
public enum GearStat
{
    Health, Speed, PhysicalDamage, ElementalDamage, AttackSpeed, CritChance, CritMultiplier,
    Armor, Resistance, Strength, Dexterity, Intelligence, Vitality, Wisdom, Willpower,
    Mana, ManaRegen, Cooldown, Area, WeaponDamage, AreaDamage, Duration, StatusDuration, SummonDamage, ProjectileDamage, MeleeDamage, Efficiency, FindRadius, ArmorPiercing, OnHitHeal, StackDamage, ShadowDamage, HolyDamage, ArcaneDamage, AilmentDamage, BarrierBonus, BlockChance, Evasion, KillHealFlat, KillRestore, HitRestore, MagicAccess, FuryAccess, Chains, Shots, Pierce, Blades, SkillDamage, WildAccess, ForgeAccess,
    WeaponReach, FlightSpeed, Riposte, HighReserve, Opening, Merciless, LastStand, HexDamage, ManaCapacity, ManaRecovery, FuryConversion, ForgeConversion
}
[Flags]
public enum AffixKind { Prefix = 1, Suffix = 2 }

public sealed record QualityRule(int Weight, int Count, int BestTier, int Salvage, string Color);
public readonly record struct Bonus(GearStat Stat, int Value)
{
    public override string ToString() => Describe(null);

    public string Describe(ResourceRule? resource)
    {
        bool percent = Stat is GearStat.WeaponReach or GearStat.FlightSpeed or GearStat.Riposte or GearStat.HighReserve or GearStat.Opening or GearStat.Merciless or GearStat.LastStand or GearStat.HexDamage
            or GearStat.SkillDamage or GearStat.Speed or GearStat.PhysicalDamage or GearStat.ElementalDamage
            or GearStat.AttackSpeed or GearStat.CritChance or GearStat.CritMultiplier
            or GearStat.Resistance or GearStat.Cooldown or GearStat.Area or GearStat.AreaDamage or GearStat.Duration or GearStat.StatusDuration or GearStat.SummonDamage or GearStat.ProjectileDamage or GearStat.MeleeDamage
            or GearStat.ArmorPiercing or GearStat.StackDamage or GearStat.AilmentDamage or GearStat.ShadowDamage
            or GearStat.ArcaneDamage or GearStat.HolyDamage or GearStat.BlockChance or GearStat.Evasion;
        string label = Stat switch
        {
            GearStat.WeaponReach => "weapon reach",
            GearStat.FlightSpeed => "weapon projectile speed",
            GearStat.Riposte => "weapon damage for 2s after blocking",
            GearStat.HighReserve => "attack speed above half resource",
            GearStat.Opening => "direct damage to full-life foes",
            GearStat.Merciless => "direct damage to foes below 35% life",
            GearStat.LastStand => "direct damage below 35% life",
            GearStat.HexDamage => "direct damage to afflicted foes",
            GearStat.SkillDamage => "skill damage",
            GearStat.ManaCapacity => "maximum Mana (requires Mana)",
            GearStat.ManaRecovery => "Mana/s (requires Mana)",
            GearStat.WildAccess => "Mana summons → 110% Energy (requires both pools)",
            GearStat.FuryConversion => "Mana projectiles → 90% Rage (requires both pools)",
            GearStat.ForgeConversion => "Mana areas → 95% Rage (requires both pools)",
            GearStat.ForgeAccess => "Rage pool, Mana areas → 95% Rage (+1% per 2 Strength)",
            GearStat.MagicAccess => "Mana pool access", GearStat.FuryAccess => "Rage pool + projectile Mana → 90% Rage",
            GearStat.BlockChance => "block chance", GearStat.Evasion => "evade chance",
            GearStat.HitRestore => "resource per weapon contact", GearStat.KillRestore => "resource per kill (0.2s gate)",
            GearStat.KillHealFlat => "life per kill", GearStat.Efficiency => "cost reduction",
            GearStat.FindRadius => "pickup radius", GearStat.ArmorPiercing => "resistance penetration",
            GearStat.StackDamage => "damage per spent secondary stack", GearStat.AilmentDamage => "status damage",
            GearStat.OnHitHeal => "life per weapon contact", GearStat.BarrierBonus => "shield skill barrier",
            GearStat.Duration => "skill duration", GearStat.StatusDuration => "status duration",
            GearStat.ProjectileDamage => "projectile damage", GearStat.SummonDamage => "summon damage",
            GearStat.MeleeDamage => "melee damage", GearStat.ShadowDamage => "shadow damage",
            GearStat.ArcaneDamage => "arcane damage", GearStat.HolyDamage => "holy damage",
            GearStat.Mana => resource?.Name switch
            {
                "Rage" => $"Maximum Mana or Energy (inactive, Rage capped at {resource.Capacity})",
                null => "Maximum Mana or Energy",
                _ => $"Maximum {resource.Name}"
            },
            GearStat.ManaRegen => "recovery/s",
            GearStat.AttackSpeed => "attack speed", GearStat.PhysicalDamage => "physical damage",
            GearStat.ElementalDamage => "elemental damage", GearStat.CritChance => "crit chance",
            GearStat.CritMultiplier => "crit multiplier", GearStat.AreaDamage => "area damage",
            GearStat.WeaponDamage => "weapon damage", _ => Stat.ToString()
        };
        return $"{(Value >= 0 ? "+" : "")}{Value}{(percent ? "%" : "")} {label}";
    }
}

public sealed record ItemDefinition(string Id, string Name, string Description, ItemCategory Category,
    GearSlot Slots, Bonus Base, Bonus Implicit, int RequiredLevel = 1, Weapon? Weapon = null,
    WeaponCategory? RequiresMain = null, bool Drops = true, string Icon = "res://icon.svg",
    AffixKind Allowed = AffixKind.Prefix | AffixKind.Suffix, string Tag = "equipment",
    Bonus? Requirement = null)
{
    public string DescribeStats(ResourceRule resource, Bonus? adjustedBase = null) =>
        $"{(adjustedBase ?? Base).Describe(resource)}   •   {Implicit.Describe(resource)}";

    public bool Meets(Hero? h,bool includeAllocated=true) => Requirement is not {} r || h==null ||
        (h.Legacy ? 1 : h.Class.Attributes[Array.IndexOf(Hero.Primary,r.Stat)]) +
        (includeAllocated ? h.Allocated.GetValueOrDefault(r.Stat) : 0)>=r.Value;
}

public sealed record Affix(string Name, GearStat Stat, AffixKind Kind, int Min, int Max,
    int Weight = 10, ItemCategory Categories = ItemCategory.Equipment, int Level = 1, string? Group = null, string? SkillId = null)
{
    public string Family { get; } = Group ?? Stat.ToString();
}

public readonly record struct GearRoll(Affix Definition, int Tier, int Minimum, int Maximum, int Value);

public sealed class Item
{
    public Inscription? Mark { get; internal init; }
    public string Name => Mark?.Name ?? Definition.Name;
    public string Kind => Mark?.Kind ?? (Definition.Id=="oath" ? "Unique" : "");
    public int Sockets { get; internal init; }
    public GearStat[] Runes { get; internal init; } = [];
    internal GearStat? LegacyRune { get; init; }
    public Runeword? Word => Runes.Length<2 ? null :
        Array.Find(Smithing.Words,w=>w.First==Runes[0] && w.Second==Runes[1] && w.Fits(this));
    public GearStat? Enchant { get; internal init; }
    public bool PendingRecycle { get; internal set; }
    public bool Locked { get; internal set; }
    public bool Favorite { get; internal set; }
    public Guid Id { get; internal init; } = Guid.NewGuid();
    public ItemDefinition Definition { get; }
    public int Level { get; }
    public Quality Quality { get; }
    public Bonus Base { get; internal set; }
    public int Upgrade { get; internal set; }
    public IReadOnlyList<GearRoll> Rolls { get; }
    public bool Starter { get; }
    public bool Salvaged { get; internal set; }
    internal object? Owner { get; set; }

    internal Item(ItemDefinition definition, int level, Quality quality, Bonus rolled, GearRoll[] rolls, bool starter = false)
    {
        Definition = definition;
        Level = level;
        Quality = quality;
        Base = rolled;
        Rolls = Array.AsReadOnly(rolls);
        Starter = starter;
    }

    public IEnumerable<Bonus> Bonuses()
    {
        if (Starter) yield break;
        if (Mark is { Set:null } mark) yield return mark.Effect;
        if (Mark?.Companion is {} secondary) yield return secondary;
        if (Mark is { Kind:"Curse" } curse) yield return curse.Drawback;
        if (Word is {} word) yield return word.Effect;
        foreach (var bonus in Smithing.Runes)
            if (LegacyRune==bonus.Stat || Array.IndexOf(Runes,bonus.Stat)>=0) yield return bonus;
        foreach (var bonus in Smithing.Enchants)
            if (Enchant==bonus.Stat) yield return bonus;
        yield return Base;
        yield return Definition.Implicit;
        foreach (var roll in Rolls) if (roll.Definition.SkillId==null) yield return new(roll.Definition.Stat, roll.Value);
    }
}

public static class ItemCatalog
{
    public static readonly IReadOnlyList<QualityRule> Qualities = Array.AsReadOnly(new QualityRule[]
    {
        new(550, 0, 4, 1, "e2e4ed"), new(270, 1, 4, 2, "72e19c"),
        new(120, 2, 3, 4, "68b6ff"), new(45, 3, 2, 7, "cd95ff"),
        new(13, 4, 1, 12, "ffac50"), new(2, 5, 1, 20, "ff628f")
    });

    private const GearSlot Hands = GearSlot.Main | GearSlot.Off;
    public static readonly IReadOnlyList<ItemDefinition> Items = Expand(new ItemDefinition[]
    {
        new("sword", "Iron Sword", "One-handed cleave", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage, 2), new(GearStat.PhysicalDamage, 5), Weapon: Weapon.Sword),
        new("bow", "Ash Bow", "Two-handed projectile", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage, 2), new(GearStat.Dexterity, 3), Weapon: Weapon.Bow),
        new("staff", "Ember Staff", "Two-handed fire blast", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage, 3), new(GearStat.ElementalDamage, 6), Weapon: Weapon.Staff),
        new("dagger", "Fang", "Fast one-handed stab", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage, 1), new(GearStat.CritChance, 4), Weapon: Weapon.Dagger),
        new("axe", "Axe", "One-handed • reach 100", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.PhysicalDamage,6), 1,
            Weapon.Sword with { Id="axe", Name="Axe", MinDamage=18, MaxDamage=28, Rate=2f,
                Range=100, HalfArc=1.3f, TwoHanded=false }),
        new("mace", "Mace", "One-handed • reach 94", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.Armor,6), 1,
            Weapon.Sword with { Id="mace", Name="Mace", MinDamage=23, MaxDamage=29, Rate=1.8f,
                Range=94, HalfArc=1f, TwoHanded=false }),
        new("hammer", "Hammer", "One-handed • reach 98", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.Health,6), 1,
            Weapon.Sword with { Id="hammer", Name="Hammer", MinDamage=25, MaxDamage=36, Rate=1.5f,
                Range=98, HalfArc=1.2f, TwoHanded=false }),
        new("rapier", "Rapier", "One-handed • reach 129", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.CritChance,2), 1,
            Weapon.Dagger with { Id="rapier", Name="Rapier", MinDamage=12, MaxDamage=18, Rate=3f,
                Range=129, HalfArc=.42f, TwoHanded=false }),
        new("spear", "Short Spear", "One-handed • reach 158", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.Dexterity,6), 1,
            Weapon.Sword with { Id="spear", Name="Short Spear", MinDamage=15, MaxDamage=23, Rate=2.3f,
                Range=158, HalfArc=.4f, TwoHanded=false }),
        new("wand", "Wand", "One-handed • reach 540", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.ManaRegen,2), 1,
            Weapon.Staff with { Id="wand", Name="Wand", MinDamage=13, MaxDamage=20, Rate=2.8f,
                Range=540, HalfArc=1f, TwoHanded=false, Speed=690, Lifetime=.8f, Blast=0, Type=DamageType.Arcane }),
        new("scepter", "Scepter", "One-handed • reach 102", ItemCategory.Weapon, Hands,
            new(GearStat.WeaponDamage,2), new(GearStat.ElementalDamage,6), 1,
            Weapon.Sword with { Id="scepter", Name="Scepter", MinDamage=18, MaxDamage=24, Rate=2f,
                Range=102, HalfArc=1f, TwoHanded=false }),
        new("greatsword", "Greatsword", "Two-handed • reach 139", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.PhysicalDamage,6), 3,
            Weapon.Sword with { Id="greatsword", Name="Greatsword", MinDamage=29, MaxDamage=38, Rate=1.6f,
                Range=139, HalfArc=1.3f, TwoHanded=true }),
        new("greataxe", "Greataxe", "Two-handed • reach 124", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.AreaDamage,6), 3,
            Weapon.Sword with { Id="greataxe", Name="Greataxe", MinDamage=32, MaxDamage=46, Rate=1.4f,
                Range=124, HalfArc=1.5f, TwoHanded=true }),
        new("maul", "Great Hammer", "Two-handed • reach 120", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.Armor,6), 3,
            Weapon.Sword with { Id="maul", Name="Great Hammer", MinDamage=38, MaxDamage=54, Rate=1.2f,
                Range=120, HalfArc=1.25f, TwoHanded=true }),
        new("polearm", "Polearm", "Two-handed • reach 167", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.Area,6), 3,
            Weapon.Sword with { Id="polearm", Name="Polearm", MinDamage=25, MaxDamage=33, Rate=1.8f,
                Range=167, HalfArc=.8f, TwoHanded=true }),
        new("halberd", "Halberd", "Two-handed • reach 153", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.Strength,6), 3,
            Weapon.Sword with { Id="halberd", Name="Halberd", MinDamage=28, MaxDamage=39, Rate=1.6f,
                Range=153, HalfArc=1.1f, TwoHanded=true }),
        new("pike", "Long Spear", "Two-handed • reach 200", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.CritChance,2), 3,
            Weapon.Sword with { Id="pike", Name="Long Spear", MinDamage=22, MaxDamage=34, Rate=2f,
                Range=200, HalfArc=.34f, TwoHanded=true }),
        new("crossbow", "Crossbow", "Two-handed • reach 920", ItemCategory.Weapon, GearSlot.Main,
            new(GearStat.WeaponDamage,2), new(GearStat.ProjectileDamage,6), 3,
            Weapon.Bow with { Id="crossbow", Name="Crossbow", MinDamage=40, MaxDamage=57, Rate=1.55f,
                Range=920, HalfArc=1f, TwoHanded=true, MaxHits=2, Speed=1150, Lifetime=.8f }),
        new("tower","Tower Shield","Heavy guard",ItemCategory.Shield,GearSlot.Off,new(GearStat.Armor,32),new(GearStat.Speed,-4),3),
        new("book","Grimoire","Spell recovery",ItemCategory.Offhand,GearSlot.Off,new(GearStat.Mana,14),new(GearStat.Cooldown,5)),
        new("orb","Glass Orb","Elemental focus",ItemCategory.Offhand,GearSlot.Off,new(GearStat.ElementalDamage,8),new(GearStat.Area,5)),
        new("quiver","Quiver","Bow or crossbow only",ItemCategory.Offhand,GearSlot.Off,new(GearStat.ProjectileDamage,8),new(GearStat.AttackSpeed,4),RequiresMain:WeaponCategory.Bow),
        new("shield", "Buckler", "Fits an empty hand or a one-handed weapon", ItemCategory.Shield, GearSlot.Off,
            new(GearStat.Armor, 20), new(GearStat.Health, 15)),
        new("guard", "Sword Knot", "Fits a sword only", ItemCategory.Offhand, GearSlot.Off,
            new(GearStat.AttackSpeed, 7), new(GearStat.PhysicalDamage, 8), RequiresMain: WeaponCategory.Sword),
        new("light", "Silk Coat", "Light chest", ItemCategory.Armor, GearSlot.Chest,
            new(GearStat.Armor, 6), new(GearStat.Speed, 6)),
        new("medium", "Brigandine", "Medium chest", ItemCategory.Armor, GearSlot.Chest,
            new(GearStat.Armor, 15), new(GearStat.Health, 20)),
        new("heavy", "Iron Plate", "Heavy chest", ItemCategory.Armor, GearSlot.Chest,
            new(GearStat.Armor, 35), new(GearStat.Resistance, 4), 3),
        new("helm", "Sallet", "Head armor", ItemCategory.Armor, GearSlot.Helmet,
            new(GearStat.Armor, 10), new(GearStat.Vitality, 3)),
        new("gloves", "Grips", "Hand armor", ItemCategory.Armor, GearSlot.Gloves,
            new(GearStat.Armor, 5), new(GearStat.AttackSpeed, 5)),
        new("boots", "Treads", "Foot armor", ItemCategory.Armor, GearSlot.Boots,
            new(GearStat.Speed, 7), new(GearStat.Armor, 4)),
        new("belt", "Sash", "Waist accessory", ItemCategory.Accessory, GearSlot.Belt,
            new(GearStat.Health, 30), new(GearStat.Strength, 3)),
        new("ring", "Signet", "Fits either ring slot", ItemCategory.Accessory, GearSlot.Ring1 | GearSlot.Ring2,
            new(GearStat.CritChance, 2), new(GearStat.Mana, 8)),
        new("oath", "Spellbreaker's Oath", "Arcane Fury • Main hand converts fire spells to 75% Rage cost. Each 2 Strength adds 1% fire spell damage.",
            ItemCategory.Weapon, GearSlot.Main, new(GearStat.WeaponDamage,3),new(GearStat.Strength,4), 8,
            Weapon.Sword with { Name="Oath" }),
        new("amulet", "Sun Stone", "Improves an existing Mana pool", ItemCategory.Accessory, GearSlot.Amulet,
            new(GearStat.ManaCapacity, 20), new(GearStat.ManaRecovery, 2))
    });

    private static IReadOnlyList<ItemDefinition> Expand(ItemDefinition[] roots)
    {
        var list=new List<ItemDefinition>(roots);
        void Branch(string id, string name, GearStat stat,int amount, GearStat attribute, int level)
        {
            var source=Array.Find(roots,d=>d.Id==id)!;
            string key=id+"/"+name.ToLowerInvariant();
            string title=name+" "+source.Name;
            list.Add(source with {
                Id=key, Name=title, RequiredLevel=level, Implicit=new(stat,amount),
                Requirement=new(attribute,level==5 ? 4 : 8),
                Description=id=="amulet" ? "Faceted pendant" : source.Description,
                Weapon=source.Weapon is {} w ? w with { Id=key, Name=title } : null
            });
        }
        Branch("sword","Thorn",GearStat.OnHitHeal,2,GearStat.Strength,5);
        Branch("sword","Tempest",GearStat.Chains,1,GearStat.Intelligence,12);
        Branch("bow","Viper",GearStat.AilmentDamage,16,GearStat.Willpower,5);
        Branch("bow","Comet",GearStat.AreaDamage,19,GearStat.Strength,12);
        Branch("staff","Bone",GearStat.SummonDamage,18,GearStat.Willpower,5);
        Branch("staff","Solstice",GearStat.Duration,20,GearStat.Willpower,12);
        Branch("dagger","Raven",GearStat.CritMultiplier,20,GearStat.Dexterity,5);
        Branch("dagger","Dusk",GearStat.ShadowDamage,24,GearStat.Intelligence,12);
        Branch("axe","Echo",GearStat.Area,12,GearStat.Strength,5);
        Branch("axe","Splinter",GearStat.ArmorPiercing,8,GearStat.Strength,12);
        Branch("mace","Vigil",GearStat.BarrierBonus,16,GearStat.Vitality,5);
        Branch("mace","Lantern",GearStat.HolyDamage,25,GearStat.Wisdom,12);
        Branch("hammer","Thunder",GearStat.AreaDamage,12,GearStat.Strength,5);
        Branch("hammer","Bell",GearStat.StatusDuration,30,GearStat.Willpower,12);
        Branch("rapier","Duelist",GearStat.Evasion,5,GearStat.Dexterity,5);
        Branch("rapier","Torrent",GearStat.HitRestore,2,GearStat.Strength,12);
        Branch("spear","Pike",GearStat.MeleeDamage,15,GearStat.Strength,5);
        Branch("spear","Gale",GearStat.AttackSpeed,12,GearStat.Dexterity,12);
        Branch("wand","Frost",GearStat.StatusDuration,18,GearStat.Willpower,5);
        Branch("wand","Mirror",GearStat.Shots,1,GearStat.Dexterity,12);
        Branch("scepter","Dawn",GearStat.KillHealFlat,3,GearStat.Vitality,5);
        Branch("scepter","Choir",GearStat.SummonDamage,24,GearStat.Willpower,12);
        Branch("greatsword","Wight",GearStat.ShadowDamage,16,GearStat.Intelligence,5);
        Branch("greatsword","Siege",GearStat.BlockChance,9,GearStat.Vitality,12);
        Branch("greataxe","Reaper",GearStat.KillRestore,2,GearStat.Willpower,5);
        Branch("greataxe","Wrath",GearStat.StackDamage,4,GearStat.Wisdom,12);
        Branch("maul","Citadel",GearStat.Armor,32,GearStat.Vitality,5);
        Branch("maul","Fault",GearStat.Area,22,GearStat.Strength,12);
        Branch("polearm","Hook",GearStat.OnHitHeal,2,GearStat.Strength,5);
        Branch("polearm","Eclipse",GearStat.Blades,1,GearStat.Strength,12);
        Branch("halberd","Flare",GearStat.ElementalDamage,15,GearStat.Intelligence,5);
        Branch("halberd","Judge",GearStat.CritChance,7,GearStat.Dexterity,12);
        Branch("pike","Needle",GearStat.ArmorPiercing,5,GearStat.Dexterity,5);
        Branch("pike","Banner",GearStat.SummonDamage,24,GearStat.Willpower,12);
        Branch("crossbow","Barbed",GearStat.AilmentDamage,15,GearStat.Willpower,5);
        Branch("crossbow","Harpoon",GearStat.Pierce,2,GearStat.Dexterity,12);
        Branch("tower","Bastion",GearStat.BlockChance,6,GearStat.Vitality,5);
        Branch("tower","Sanctuary",GearStat.BarrierBonus,28,GearStat.Vitality,12);
        Branch("book","Scholar",GearStat.Efficiency,1,GearStat.Wisdom,5);
        Branch("book","Herald",GearStat.FuryConversion,1,GearStat.Strength,12);
        Branch("orb","Rift",GearStat.ArcaneDamage,15,GearStat.Intelligence,5);
        Branch("orb","Prism",GearStat.Chains,1,GearStat.Intelligence,12);
        Branch("quiver","Falcon",GearStat.Pierce,1,GearStat.Dexterity,5);
        Branch("quiver","Brood",GearStat.Shots,1,GearStat.Dexterity,12);
        Branch("shield","Thorn",GearStat.MeleeDamage,12,GearStat.Strength,5);
        Branch("shield","Mirror",GearStat.ElementalDamage,18,GearStat.Intelligence,12);
        Branch("guard","Chain",GearStat.BlockChance,5,GearStat.Vitality,5);
        Branch("guard","Frenzy",GearStat.AttackSpeed,12,GearStat.Dexterity,12);
        Branch("light","Wisp",GearStat.Evasion,5,GearStat.Dexterity,5);
        Branch("light","Spectral",GearStat.ManaCapacity,16,GearStat.Wisdom,12);
        Branch("medium","Scout",GearStat.FindRadius,24,GearStat.Dexterity,5);
        Branch("medium","Venom",GearStat.AilmentDamage,24,GearStat.Willpower,12);
        Branch("heavy","Chapel",GearStat.HolyDamage,16,GearStat.Wisdom,5);
        Branch("heavy","Tomb",GearStat.KillHealFlat,6,GearStat.Vitality,12);
        Branch("helm","Seer",GearStat.Wisdom,5,GearStat.Intelligence,5);
        Branch("helm","Oracle",GearStat.Cooldown,7,GearStat.Wisdom,12);
        Branch("gloves","Claw",GearStat.CritMultiplier,16,GearStat.Dexterity,5);
        Branch("gloves","Ember",GearStat.ProjectileDamage,20,GearStat.Dexterity,12);
        Branch("boots","Moss",GearStat.Resistance,4,GearStat.Vitality,5);
        Branch("boots","Shade",GearStat.Evasion,8,GearStat.Dexterity,12);
        Branch("belt","Flint",GearStat.Vitality,5,GearStat.Vitality,5);
        Branch("belt","Forge",GearStat.BarrierBonus,22,GearStat.Vitality,12);
        Branch("ring","Moth",GearStat.Duration,12,GearStat.Willpower,5);
        Branch("ring","Hive",GearStat.SummonDamage,20,GearStat.Willpower,12);
        Branch("amulet","Spiral",GearStat.Blades,1,GearStat.Strength,5);
        Branch("amulet","Hollow",GearStat.StackDamage,4,GearStat.Wisdom,12);
        return list.AsReadOnly();
    }

    private const ItemCategory Offensive = ItemCategory.Weapon | ItemCategory.Accessory | ItemCategory.Offhand;
    public static readonly IReadOnlyList<Affix> Affixes = Array.AsReadOnly(new Affix[]
    {
        new("Umbral", GearStat.ShadowDamage, AffixKind.Prefix, 6, 12, 6, Offensive, Group:"power"),
        new("Radiant", GearStat.HolyDamage, AffixKind.Prefix, 6, 12, 6, Offensive, Group:"power"),
        new("Astral", GearStat.ArcaneDamage, AffixKind.Prefix, 6, 12, 6, Offensive, Group:"power"),
        new("Festering", GearStat.AilmentDamage, AffixKind.Prefix, 5, 10, 6, Offensive),
        new("of Breach", GearStat.ArmorPiercing, AffixKind.Suffix, 1, 3, 4, Offensive, 4),
        new("of Shelter", GearStat.BarrierBonus, AffixKind.Suffix, 4, 9, 5, ItemCategory.Shield | ItemCategory.Armor),
        new("of Deflection", GearStat.BlockChance, AffixKind.Suffix, 1, 3, 5, ItemCategory.Shield),
        new("of Veils", GearStat.Evasion, AffixKind.Suffix, 1, 2, 4, ItemCategory.Armor),
        new("of Thirst", GearStat.OnHitHeal, AffixKind.Suffix, 1, 1, 3, ItemCategory.Weapon, 4),
        new("of Gathering", GearStat.FindRadius, AffixKind.Suffix, 5, 10, 6, ItemCategory.Accessory),
        new("of Release", GearStat.StackDamage, AffixKind.Suffix, 1, 2, 4, ItemCategory.Accessory, 5),
        new("of Renewal", GearStat.HitRestore, AffixKind.Suffix, 1, 1, 4, ItemCategory.Offhand | ItemCategory.Weapon, 3),
        new("Seismic", GearStat.AreaDamage, AffixKind.Prefix, 3, 7, 8, Offensive),
        new("Lasting", GearStat.Duration, AffixKind.Prefix, 3, 6),
        new("of Malice", GearStat.StatusDuration, AffixKind.Suffix, 4, 9),
        new("of Kinship", GearStat.SummonDamage, AffixKind.Suffix, 5, 10),
        new("Ballistic", GearStat.ProjectileDamage, AffixKind.Prefix, 3, 7, 8, Offensive, Group:"power"),
        new("Close", GearStat.MeleeDamage, AffixKind.Prefix, 4, 8, 8, Offensive, Group:"power"),
        new("Stout", GearStat.Health, AffixKind.Prefix, 10, 25),
        new("Fleet", GearStat.Speed, AffixKind.Prefix, 2, 4, 6, ItemCategory.Armor | ItemCategory.Accessory),
        new("Brutal", GearStat.PhysicalDamage, AffixKind.Prefix, 5, 10, 10, Offensive, Group: "power"),
        new("Prismatic", GearStat.ElementalDamage, AffixKind.Prefix, 6, 12, 10, Offensive, Group: "power"),
        new("Rapid", GearStat.AttackSpeed, AffixKind.Prefix, 3, 7, 8, Offensive),
        new("of Precision", GearStat.CritChance, AffixKind.Suffix, 1, 3, 6, Offensive),
        new("of Ruin", GearStat.CritMultiplier, AffixKind.Suffix, 5, 12, 5, Offensive, 3),
        new("Plated", GearStat.Armor, AffixKind.Prefix, 4, 9, 10, ItemCategory.Shield | ItemCategory.Armor),
        new("of Warding", GearStat.Resistance, AffixKind.Suffix, 2, 5),
        new("of Might", GearStat.Strength, AffixKind.Suffix, 2, 5, Group: "attribute"),
        new("of Grace", GearStat.Dexterity, AffixKind.Suffix, 2, 5, Group: "attribute"),
        new("of Insight", GearStat.Intelligence, AffixKind.Suffix, 2, 5, Group: "attribute"),
        new("of Vigor", GearStat.Vitality, AffixKind.Suffix, 2, 5, Group: "attribute"),
        new("of Wisdom", GearStat.Wisdom, AffixKind.Suffix, 2, 5, Group: "attribute"),
        new("of Will", GearStat.Willpower, AffixKind.Suffix, 2, 5, Group: "attribute"),
        new("Arcane", GearStat.Mana, AffixKind.Prefix, 6, 14),
        new("of Flow", GearStat.ManaRegen, AffixKind.Suffix, 1, 2, 5),
        new("of Haste", GearStat.Cooldown, AffixKind.Suffix, 2, 4, 5, Level: 2),
        new("Longarm",GearStat.WeaponReach,AffixKind.Prefix,3,6,4,ItemCategory.Weapon,5),
        new("of Tailwinds",GearStat.FlightSpeed,AffixKind.Suffix,5,9,4,ItemCategory.Offhand,5),
        new("of Reprisal",GearStat.Riposte,AffixKind.Suffix,6,11,4,ItemCategory.Shield,5),
        new("of Plenty",GearStat.HighReserve,AffixKind.Suffix,2,4,4,ItemCategory.Accessory,5),
        new("Ambushing",GearStat.Opening,AffixKind.Prefix,6,10,4,ItemCategory.Weapon,5),
        new("Merciless",GearStat.Merciless,AffixKind.Prefix,4,7,4,ItemCategory.Weapon,5),
        new("Last Stand",GearStat.LastStand,AffixKind.Prefix,5,10,4,ItemCategory.Armor,5),
        new("Hexed",GearStat.HexDamage,AffixKind.Prefix,3,5,4,ItemCategory.Accessory,5),
        new("Vast", GearStat.Area, AffixKind.Prefix, 4, 8, 6)
    }.Concat(SkillCatalog.All.Where(s=>s.Tags.HasFlag(SkillTags.Damage)).Select(s=>
        new Affix("of "+s.Name,GearStat.SkillDamage,AffixKind.Suffix,8,14,1,Offensive,
            Math.Max(5,s.UnlockLevel/3),"skill/"+s.Id,s.Id))).ToArray());
}

public sealed record Collection(string Name, Bonus Pair, Bonus Trio);
public sealed record Inscription(string Id, string BaseId, string Name, string Kind, Bonus Effect,
    Collection? Set = null, string? Skill = null, Support Gift = Support.None,
    Bonus? Penalty = null, string? Boss = null, Bonus? Companion = null)
{
    public string Details => Describe(null);
    public string Describe(ResourceRule? resource)
    {
        if (Set is {} set) return $"{set.Name}   2: {set.Pair.Describe(resource)}  /  3: {set.Trio.Describe(resource)}";
        string text=Effect.Describe(resource)+(Companion is {} second ? "   •   "+second.Describe(resource) : "");
        if (Skill!=null)
            text+=$"\nUnlinked {SkillCatalog.All.Single(s=>s.Id==Skill).Name}   •   {SupportRule.All.Single(r=>r.Id==Gift).Description}";
        if (Kind=="Curse") text+="\nCurse   "+Drawback.Describe(resource);
        return text;
    }
    public Bonus Drawback => Penalty ?? new(GearStat.Speed,-15);
    private static Inscription Art(string skill,string root,string title,Support gift,GearStat stat,int value) =>
        new("art-"+skill,root,title,"Unique",new(stat,value),Skill:skill,Gift:gift);

    private static readonly Collection Stormforged = new("Stormforged",new(GearStat.ElementalDamage,18),new(GearStat.Chains,2));
    private static readonly Collection Frostbound = new("Frostbound",new(GearStat.StatusDuration,25),new(GearStat.BarrierBonus,45));
    private static readonly Collection Crimson = new("Crimson",new(GearStat.MeleeDamage,20),new(GearStat.OnHitHeal,4));
    private static readonly Collection Conduit = new("Conduit",new(GearStat.Mana,28),new(GearStat.ManaCapacity,16));
    private static readonly Collection Venomous = new("Venomous",new(GearStat.AilmentDamage,30),new(GearStat.Duration,22));
    private static readonly Collection Wildheart = new("Wildheart",new(GearStat.SummonDamage,22),new(GearStat.KillHealFlat,8));
    private static readonly Collection Radiant = new("Radiant",new(GearStat.HolyDamage,30),new(GearStat.StackDamage,6));
    private static readonly Collection Phantom = new("Phantom",new(GearStat.Evasion,8),new(GearStat.Opening,45));
    private static readonly Collection Iron = new("Iron Covenant",new(GearStat.Armor,35),new(GearStat.BlockChance,12));
    private static readonly Collection Ember = new("Emberweave",new(GearStat.ElementalDamage,20),new(GearStat.Shots,1));
    private static readonly Collection Hunt = new("Silent Hunt",new(GearStat.Speed,10),new(GearStat.Pierce,2));
    private static readonly Collection Grave = new("Gravebound",new(GearStat.SummonDamage,25),new(GearStat.KillRestore,3));

    public static readonly IReadOnlyList<Inscription> All = Array.AsReadOnly(new Inscription[]
    {
        Art("shield-bash","sword","Shieldwake",Support.Broadside,GearStat.MeleeDamage,12),
        Art("weapon-throw","bow","Hundredfold",Support.Scatter,GearStat.ProjectileDamage,10),
        Art("war-stomp","heavy","Bell of the North",Support.ExpandedReach,GearStat.AreaDamage,14),
        Art("seismic-rift","boots","Earthsplitters",Support.ExpandedReach,GearStat.Duration,14),
        Art("ancestral-guard","helm","Ancestors' Call",Support.Legion,GearStat.SummonDamage,14),
        Art("rending-strike","halberd","Wheel of Iron",Support.Backdraft,GearStat.MeleeDamage,12),
        Art("iron-shower","wand","Winter Hail",Support.WinterBinding,GearStat.ProjectileDamage,10),
        Art("blood-tithe","amulet","Blood Tithe",Support.BloodDraw,GearStat.KillRestore,2),
        Art("cinder-flail","belt","Coalwheel",Support.OuterRing,GearStat.Blades,1),
        Art("thunder-maul","scepter","Thundernet",Support.DenseWeb,GearStat.Chains,1),
        Art("barbed-pit","gloves","Springjaw",Support.HairTrigger,GearStat.Area,12),
        Art("glacier-break","axe","Hoarfang",Support.RimeBinding,GearStat.MeleeDamage,12),
        Art("iron-avalanche","light","Landslide",Support.ExpandedReach,GearStat.Duration,14),
        Art("furnace-breath","greatsword","Dragon's Breath",Support.Broadside,GearStat.MeleeDamage,12),
        Art("ice-lance","crossbow","Split Icicle",Support.Multishot,GearStat.ProjectileDamage,10),
        Art("lightning-orb","rapier","Storm Cage",Support.InnerRing,GearStat.Blades,1),
        Art("blizzard","staff","Eye of Winter",Support.FocusedImpact,GearStat.Duration,14),
        Art("ember-relay","orb","Distant Spark",Support.StaticLeap,GearStat.Cooldown,5),
        Art("arcane-barrage","quiver","Starflight",Support.SwiftFlight,GearStat.ProjectileDamage,10),
        Art("gravity-well","orb","Anchor of Worlds",Support.DazeBinding,GearStat.Duration,14),
        Art("flame-wall","maul","Kiln Dance",Support.Backdraft,GearStat.MeleeDamage,12),
        Art("glacial-prison","boots","Icebound",Support.SiegeMine,GearStat.Area,12),
        Art("storm-cone","gloves","Tempest Hands",Support.Scatter,GearStat.ProjectileDamage,10),
        Art("aether-siphon","dagger","Ember Siphon",Support.AshBinding,GearStat.KillRestore,2),
        Art("sunspot","tower","Meridian",Support.FocusedImpact,GearStat.AreaDamage,14),
        Art("rime-spirit","ring","Snowdrift",Support.Siege,GearStat.SummonDamage,14),
        Art("prism-fracture","wand","Prism Breaker",Support.Grounding,GearStat.Cooldown,5),
        Art("thunderstorm","gloves","Rainmaker",Support.ExpandedReach,GearStat.Duration,14),
        Art("fan-of-knives","dagger","Winter Fan",Support.WinterBinding,GearStat.ProjectileDamage,10),
        Art("poison-cloud","boots","Viper's Step",Support.FocusedImpact,GearStat.Duration,14),
        Art("blade-dance","polearm","Sixth Blade",Support.Satellite,GearStat.Blades,1),
        Art("ambush","shield","Grave Ambush",Support.BlightBinding,GearStat.AreaDamage,14),
        Art("hemorrhage","ring","The Bleeder",Support.BloodDraw,GearStat.KillRestore,2),
        Art("black-needle","bow","Black Thicket",Support.Multishot,GearStat.ProjectileDamage,10),
        Art("toxic-strike","mace","Numbing Kiss",Support.RimeBinding,GearStat.MeleeDamage,12),
        Art("caltrops","belt","Quickspike",Support.HairTrigger,GearStat.Area,12),
        Art("shadow-daggers","wand","Night Flight",Support.SwiftFlight,GearStat.ProjectileDamage,10),
        Art("widow-silk","staff","Webweaver",Support.DenseWeb,GearStat.Chains,1),
        Art("flash-powder","boots","Blinding Step",Support.ExpandedReach,GearStat.AreaDamage,14),
        Art("night-bat","book","Hunger at Dusk",Support.Feral,GearStat.SummonDamage,14),
        Art("dusk-reaper","hammer","Reaper's Span",Support.Broadside,GearStat.MeleeDamage,12),
        Art("frost-wire","book","Frostline",Support.StaticLeap,GearStat.Cooldown,5),
        Art("explosive-arrow","crossbow","Barrage",Support.Scatter,GearStat.ProjectileDamage,10),
        Art("ricochet-shot","scepter","Final Rebound",Support.Grounding,GearStat.Cooldown,5),
        Art("frost-arrow","quiver","Shattered Rime",Support.Scatter,GearStat.ProjectileDamage,10),
        Art("bear-companion","belt","The Bear Den",Support.Legion,GearStat.SummonDamage,14),
        Art("falcon-strike","light","Falcon Mantle",Support.ExpandedReach,GearStat.Duration,14),
        Art("snare-trap","quiver","Hunter's Patience",Support.SiegeMine,GearStat.Area,12),
        Art("poison-volley","gloves","Toxic Bloom",Support.Multishot,GearStat.ProjectileDamage,10),
        Art("windshot","dagger","Windrunner",Support.SwiftFlight,GearStat.ProjectileDamage,10),
        Art("storm-cage","gloves","Storm Snare",Support.HairTrigger,GearStat.Area,12),
        Art("thorn-spiral","belt","Briarwheel",Support.OuterRing,GearStat.Blades,1),
        Art("split-timber","bow","Falling Timber",Support.Scatter,GearStat.ProjectileDamage,10),
        Art("ember-hawks","staff","Cinder Roost",Support.Siege,GearStat.SummonDamage,14),
        Art("bramble-lash","spear","Bramble Dance",Support.Backdraft,GearStat.MeleeDamage,12),
        Art("flare-volley","wand","Cold Flare",Support.WinterBinding,GearStat.ProjectileDamage,10),
        Art("bone-spear","crossbow","Bone Splinter",Support.Multishot,GearStat.ProjectileDamage,10),
        Art("bone-prison","staff","Grave Enclosure",Support.ExpandedReach,GearStat.Duration,14),
        Art("raise-golem","helm","Ravenous Golem",Support.Feral,GearStat.SummonDamage,14),
        Art("raise-wraith","ring","Pale Procession",Support.Legion,GearStat.SummonDamage,14),
        Art("death-coil","orb","Death Web",Support.DenseWeb,GearStat.Chains,1),
        Art("blood-nova","medium","Crimson Heart",Support.FocusedImpact,GearStat.AreaDamage,14),
        Art("soul-harvest","amulet","Soulfire",Support.AshBinding,GearStat.KillRestore,2),
        Art("withering-curse","orb","Narrow Grave",Support.FocusedImpact,GearStat.Duration,14),
        Art("grave-spikes","boots","Tomb Trigger",Support.SiegeMine,GearStat.Area,12),
        Art("pale-lanterns","rapier","Last Light",Support.InnerRing,GearStat.Blades,1),
        Art("ossuary","quiver","Bone Flight",Support.SwiftFlight,GearStat.ProjectileDamage,10),
        Art("bile-leech","dagger","Pestilent Fang",Support.BloodDraw,GearStat.KillRestore,2),
        Art("funeral-pyre","gloves","Funeral Knell",Support.DazeBinding,GearStat.Duration,14),
        Art("carrion-swarm","book","Carrion Roost",Support.Siege,GearStat.SummonDamage,14),
        Art("blessed-hammer","gloves","Hammers of Dawn",Support.Scatter,GearStat.ProjectileDamage,10),
        Art("radiant-burst","heavy","Duskplate",Support.BlightBinding,GearStat.AreaDamage,14),
        Art("sacred-ground","boots","Consecrated Steps",Support.ExpandedReach,GearStat.Duration,14),
        Art("guardian-spirit","belt","Restless Guardian",Support.Feral,GearStat.SummonDamage,14),
        Art("holy-lance","dagger","Winter Vigil",Support.WinterBinding,GearStat.ProjectileDamage,10),
        Art("purifying-flame","wand","Far Beacon",Support.StaticLeap,GearStat.Cooldown,5),
        Art("sunlit-vow","ring","Burning Oath",Support.AshBinding,GearStat.KillRestore,2),
        Art("crown-of-thorns","polearm","Briar Crown",Support.Satellite,GearStat.Blades,1),
        Art("dawn-cleave","sword","First Frost",Support.RimeBinding,GearStat.MeleeDamage,12),
        Art("votive-seal","belt","Seal of Hours",Support.HairTrigger,GearStat.Area,12),
        Art("pilgrim-star","bow","Starfall",Support.Multishot,GearStat.ProjectileDamage,10),
        Art("censer-mist","tower","Incense Guard",Support.ExpandedReach,GearStat.AreaDamage,14),
        Art("bell-of-mercy","staff","Final Toll",Support.Grounding,GearStat.Cooldown,5),
        Art("twin-vigils","staff","The Choir Unseen",Support.Legion,GearStat.SummonDamage,14),
        Art("fireball","staff","Glass Comet",Support.Needle,GearStat.ProjectileDamage,12),
        Art("skeleton","book","The Lonely Regent",Support.LoneTitan,GearStat.SummonDamage,15),
        Art("cleave","greataxe","Millstone",Support.Backdraft,GearStat.OnHitHeal,2),
        Art("lightning","wand","Long Circuit",Support.StaticLeap,GearStat.Cooldown,6),
        Art("orbit","maul","Satellite Forge",Support.OuterRing,GearStat.Blades,1),
        Art("piercing","crossbow","Thunderhead",Support.Shrapnel,GearStat.AreaDamage,16),
        new("stormforged-helm","helm","Stormforged Crown","Set",default,Stormforged),
        new("stormforged-gloves","gloves","Stormforged Claws","Set",default,Stormforged),
        new("stormforged-belt","belt","Stormforged Cord","Set",default,Stormforged),
        new("frostbound-light","light","Frostbound Veil","Set",default,Frostbound),
        new("frostbound-boots","boots","Frostbound Steps","Set",default,Frostbound),
        new("frostbound-ring","ring","Frostbound Seal","Set",default,Frostbound),
        new("crimson-heavy","heavy","Crimson Mail","Set",default,Crimson),
        new("crimson-helm","helm","Crimson Crown","Set",default,Crimson),
        new("crimson-gloves","gloves","Crimson Claws","Set",default,Crimson),
        new("conduit-belt","belt","Conduit Cord","Set",default,Conduit),
        new("conduit-gloves","gloves","Conduit Claws","Set",default,Conduit),
        new("conduit-amulet","amulet","Conduit Pendant","Set",default,Conduit),
        new("venomous-medium","medium","Venomous Coat","Set",default,Venomous),
        new("venomous-ring","ring","Venomous Seal","Set",default,Venomous),
        new("venomous-belt","belt","Venomous Cord","Set",default,Venomous),
        new("wildheart-boots","boots","Wildheart Steps","Set",default,Wildheart),
        new("wildheart-helm","helm","Wildheart Crown","Set",default,Wildheart),
        new("wildheart-amulet","amulet","Wildheart Pendant","Set",default,Wildheart),
        new("radiant-shield","shield","Radiant Bulwark","Set",default,Radiant),
        new("radiant-heavy","heavy","Radiant Mail","Set",default,Radiant),
        new("radiant-belt","belt","Radiant Cord","Set",default,Radiant),
        new("phantom-light","light","Phantom Veil","Set",default,Phantom),
        new("phantom-ring","ring","Phantom Seal","Set",default,Phantom),
        new("phantom-boots","boots","Phantom Steps","Set",default,Phantom),
        new("moon-dial","ring","Moon Dial","Relic",new(GearStat.ManaCapacity,16),Companion:new(GearStat.ArcaneDamage,16)),
        new("lion-seal","amulet","Lion Seal","Relic",new(GearStat.FuryConversion,1),Companion:new(GearStat.HitRestore,1)),
        new("cinder-pearl","orb","Cinder Pearl","Relic",new(GearStat.AilmentDamage,18),Companion:new(GearStat.Duration,12)),
        new("pilgrim-bell","belt","Pilgrim Bell","Relic",new(GearStat.KillRestore,3),Companion:new(GearStat.Speed,5)),
        new("twin-fangs","gloves","Twin Fangs","Relic",new(GearStat.Pierce,2),Companion:new(GearStat.OnHitHeal,1)),
        new("nest-of-crows","helm","Nest of Crows","Relic",new(GearStat.SummonDamage,20),Companion:new(GearStat.StackDamage,2)),
        new("tide-glass","orb","Tide Glass","Relic",new(GearStat.Chains,1),Companion:new(GearStat.StatusDuration,20)),
        new("quiet-compass","boots","Quiet Compass","Relic",new(GearStat.FindRadius,36),Companion:new(GearStat.Evasion,5)),
        new("lantern-of-mercy","book","Lantern of Mercy","Relic",new(GearStat.BarrierBonus,24),Companion:new(GearStat.KillHealFlat,3)),
        new("ember-rose","amulet","Ember Rose","Relic",new(GearStat.Shots,1),Companion:new(GearStat.Efficiency,1)),
        new("marrow-wheel","ring","Marrow Wheel","Relic",new(GearStat.Blades,1),Companion:new(GearStat.MeleeDamage,12)),
        new("last-watch","shield","Last Watch","Relic",new(GearStat.BlockChance,8),Companion:new(GearStat.Riposte,30)),
        new("spiteful-lens","orb","Spiteful Lens","Curse",new(GearStat.Shots,2),Penalty:new(GearStat.Efficiency,-4)),
        new("choir-of-teeth","book","Choir of Teeth","Curse",new(GearStat.SummonDamage,60),Penalty:new(GearStat.ElementalDamage,-22)),
        new("whispering-steel","dagger","Whispering Steel","Curse",new(GearStat.AttackSpeed,33),Penalty:new(GearStat.Armor,-28)),
        new("salt-in-the-wound","gloves","Salt in the Wound","Curse",new(GearStat.OnHitHeal,5),Penalty:new(GearStat.Resistance,-12)),
        new("black-benediction","scepter","Black Benediction","Curse",new(GearStat.HolyDamage,58),Penalty:new(GearStat.Cooldown,-12)),
        new("blind-prophet","helm","Blind Prophet","Curse",new(GearStat.CritChance,19),Penalty:new(GearStat.CritMultiplier,-28)),
        new("widow-crown","helm","Widow Crown","Curse",new(GearStat.AilmentDamage,70),Penalty:new(GearStat.PhysicalDamage,-25)),
        new("cage-of-thorns","heavy","Cage of Thorns","Curse",new(GearStat.Armor,110),Penalty:new(GearStat.Speed,-11)),
        new("burnt-offering","amulet","Burnt Offering","Curse",new(GearStat.ElementalDamage,44),Penalty:new(GearStat.Health,-55)),
        new("hollow-march","boots","Hollow March","Curse",new(GearStat.Speed,24),Penalty:new(GearStat.Resistance,-10)),
        new("carrion-storm","ring","Carrion Storm","Curse",new(GearStat.Chains,4),Penalty:new(GearStat.Efficiency,-3)),
        new("rusted-halo","belt","Rusted Halo","Curse",new(GearStat.Blades,3),Penalty:new(GearStat.Area,-18)),
        new("sap-crown","helm","Gallows Bloom","Relic",new(GearStat.SummonDamage,38),Boss:"Worldroot Corruption",Companion:new(GearStat.KillRestore,3)),
        new("hoarfrost","wand","A Winter Unbroken","Unique",new(GearStat.Area,27),Boss:"Sovereign of Winter",Companion:new(GearStat.Chains,1)),
        new("royal-oath","shield","Last Oath","Unique",new(GearStat.BlockChance,14),Boss:"The Fallen Monarch",Companion:new(GearStat.MeleeDamage,22)),
        new("fold","orb","Inside Out","Relic",new(GearStat.Shots,2),Boss:"The Abyssal Architect",Companion:new(GearStat.HexDamage,22)),
        new("frost-seal","heavy","Perennial Ice","Unique",new(GearStat.BarrierBonus,62),Boss:"Frostbound Regent"),
        new("vanguard","shield","First Rank","Unique",new(GearStat.Strength,14),Boss:"Fallen Marshal"),
        new("rift-hunger","ring","Hunger Beyond","Unique",new(GearStat.KillHealFlat,14),Boss:"Rift Devourer"),
        new("veil","amulet","Choir Veil","Unique",new(GearStat.HexDamage,35),Boss:"Choir Widow"),
        new("hind","boots","Flight of the Hind","Unique",new(GearStat.Speed,13),Boss:"Mire Stag"),
        new("slag","maul","Slag Prophecy","Unique",new(GearStat.Area,24),Boss:"Slag Oracle"),
        new("fang","dagger","Winter Fang","Unique",new(GearStat.AilmentDamage,35),Boss:"Winter Maw"),
        new("inquest","sword","Inquest","Unique",new(GearStat.MeleeDamage,30),Boss:"Crown Inquisitor"),
        new("nullity","staff","Nullity","Unique",new(GearStat.ShadowDamage,44),Boss:"Null Apostle"),
        new("royal-tithe","helm","Tithe of Bones","Unique",new(GearStat.KillRestore,3),Boss:"Hollow King",Companion:new(GearStat.SummonDamage,24)),
        new("vacant-throne","ring","Vacant Throne","Curse",new(GearStat.ShadowDamage,58),Penalty:new(GearStat.Health,-45),Boss:"Hollow King"),
        new("sapwake","amulet","Sapwake","Relic",new(GearStat.WildAccess,1),Boss:"Rootbound Warden",Companion:new(GearStat.SummonDamage,18)),
        new("thornmantle","medium","Thornmantle","Unique",new(GearStat.AilmentDamage,30),Boss:"Rootbound Warden",Companion:new(GearStat.HexDamage,16)),
        new("kiln-law","maul","Law of the Kiln","Unique",new(GearStat.ForgeAccess,1),Boss:"Ashforged Colossus",Companion:new(GearStat.Strength,8)),
        new("smolder","heavy","Smoldering Husk","Curse",new(GearStat.BarrierBonus,75),Penalty:new(GearStat.Speed,-9),Boss:"Ashforged Colossus"),
        new("afterlife","orb","Afterlife","Relic",new(GearStat.StackDamage,5),Boss:"Eternal Hollow",Companion:new(GearStat.KillHealFlat,5)),
        new("black-choir","staff","Black Choir","Unique",new(GearStat.SummonDamage,32),Boss:"Eternal Hollow",Companion:new(GearStat.Blades,2)),
        new("kiln-eye","ring","Eye of the Kiln","Relic",new(GearStat.ForgeConversion,1),Boss:"Ashen Sovereign",Companion:new(GearStat.Area,18)),
        new("white-ember","wand","White Ember","Unique",new(GearStat.Shots,2),Boss:"Ashen Sovereign",Companion:new(GearStat.AilmentDamage,20)),
        new("storm","staff","Stormweaver","Unique",new(GearStat.Chains,2)),
        new("phantom","boots","Phantom's Step","Unique",new(GearStat.Evasion,12)),
        new("aegis","shield","Frostbound Aegis","Unique",new(GearStat.BlockChance,18)),
        new("raven","dagger","Ravenous Edge","Unique",new(GearStat.HitRestore,2)),
        new("sentinel","heavy","Oath of the Sentinel","Unique",new(GearStat.KillHealFlat,6)),
        new("keeper","ring","Gravekeeper's Signet","Unique",new(GearStat.KillRestore,4)),
        new("sun","wand","Sunshower","Unique",new(GearStat.Shots,2)),
        new("orbit","belt","Astral Girdle","Unique",new(GearStat.Blades,2)),
        new("needle","bow","Threadneedle","Unique",new(GearStat.Pierce,2)),
        new("well","ring","Starwell","Unique",new(GearStat.MagicAccess,1)),
        new("fury","book","Scarlet Scripture","Unique",new(GearStat.FuryAccess,1)),
        new("heart","amulet","Heart of the Storm","Relic",new(GearStat.Chains,1)),
        new("blood","ring","Bloodstone","Relic",new(GearStat.KillHealFlat,3)),
        new("echo","amulet","Echo of the Fallen","Relic",new(GearStat.Blades,1)),
        new("hollow","helm","Crown of the Hollow","Curse",new(GearStat.Shots,2)),
        new("hunger","sword","Blade of Hunger","Curse",new(GearStat.PhysicalDamage,55)),
        new("chains","belt","Chains of the Forgotten","Curse",new(GearStat.SummonDamage,80)),
        new("iron1","heavy","Covenant Plate","Set",default,Iron),
        new("iron2","helm","Covenant Helm","Set",default,Iron),
        new("iron3","shield","Covenant Guard","Set",default,Iron),
        new("ember1","light","Emberweave Coat","Set",default,Ember),
        new("ember2","gloves","Emberweave Grips","Set",default,Ember),
        new("ember3","ring","Emberweave Seal","Set",default,Ember),
        new("hunt1","medium","Hunt Coat","Set",default,Hunt),
        new("hunt2","boots","Hunt Boots","Set",default,Hunt),
        new("hunt3","gloves","Hunt Grips","Set",default,Hunt),
        new("grave1","helm","Gravebound Helm","Set",default,Grave),
        new("grave2","belt","Gravebound Sash","Set",default,Grave),
        new("grave3","ring","Gravebound Ring","Set",default,Grave)
    });
}
