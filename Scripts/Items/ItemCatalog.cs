using System;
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
    Mana, ManaRegen, Cooldown, Area, WeaponDamage, AreaDamage, Duration, StatusDuration, SummonDamage, ProjectileDamage, MeleeDamage, Efficiency, FindRadius, ArmorPiercing, OnHitHeal, StackDamage, ShadowDamage, HolyDamage, ArcaneDamage, AilmentDamage, BarrierBonus, BlockChance, Evasion, KillHealFlat, KillRestore, HitRestore, MagicAccess, FuryAccess, Chains, Shots, Pierce, Blades
}
[Flags]
public enum AffixKind { Prefix = 1, Suffix = 2 }

public sealed record QualityRule(int Weight, int Count, int BestTier, int Salvage, string Color);
public readonly record struct Bonus(GearStat Stat, int Value)
{
    public override string ToString()
    {
        bool percent = Stat is GearStat.Speed or GearStat.PhysicalDamage or GearStat.ElementalDamage
            or GearStat.AttackSpeed or GearStat.CritChance or GearStat.CritMultiplier
            or GearStat.Resistance or GearStat.Cooldown or GearStat.Area or GearStat.AreaDamage or GearStat.Duration or GearStat.StatusDuration or GearStat.SummonDamage or GearStat.ProjectileDamage or GearStat.MeleeDamage
            or GearStat.ArmorPiercing or GearStat.StackDamage or GearStat.AilmentDamage or GearStat.ShadowDamage
            or GearStat.ArcaneDamage or GearStat.HolyDamage or GearStat.BlockChance or GearStat.Evasion;
        string label = Stat switch
        {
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
            GearStat.Mana => "capacity", GearStat.ManaRegen => "recovery/s",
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
    AffixKind Allowed = AffixKind.Prefix | AffixKind.Suffix, string Tag = "equipment");

public sealed record Affix(string Name, GearStat Stat, AffixKind Kind, int Min, int Max,
    int Weight = 10, ItemCategory Categories = ItemCategory.Equipment, int Level = 1, string? Group = null)
{
    public string Family => Group ?? Stat.ToString();
}

public readonly record struct GearRoll(Affix Definition, int Tier, int Minimum, int Maximum, int Value);

public sealed class Item
{
    public Inscription? Mark { get; internal init; }
    public string Name => Mark?.Name ?? Definition.Name;
    public string Kind => Mark?.Kind ?? (Definition.Id=="oath" ? "Unique" : "");
    public int Sockets { get; internal init; }
    public GearStat[] Runes { get; internal init; } = [];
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
        if (Kind=="Curse") yield return new(GearStat.Speed,-15);
        foreach (var bonus in Smithing.Runes)
            if (Array.IndexOf(Runes,bonus.Stat)>=0) yield return bonus;
        foreach (var bonus in Smithing.Enchants)
            if (Enchant==bonus.Stat) yield return bonus;
        yield return Base;
        yield return Definition.Implicit;
        foreach (var roll in Rolls) yield return new(roll.Definition.Stat, roll.Value);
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
    public static readonly IReadOnlyList<ItemDefinition> Items = Array.AsReadOnly(new ItemDefinition[]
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
        new("shield", "Buckler", "Requires a one-handed weapon", ItemCategory.Shield, GearSlot.Off,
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
        new("amulet", "Sun Stone", "Also unlocks 48 Mana and 4/s for non-Mana heroes", ItemCategory.Accessory, GearSlot.Amulet,
            new(GearStat.Mana, 20), new(GearStat.ManaRegen, 2))
    });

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
        new("Vast", GearStat.Area, AffixKind.Prefix, 4, 8, 6)
    });
}

public sealed record Collection(string Name, Bonus Pair, Bonus Trio);
public sealed record Inscription(string Id, string BaseId, string Name, string Kind, Bonus Effect,
    Collection? Set = null)
{
    private static readonly Collection Iron = new("Iron Covenant",new(GearStat.Armor,35),new(GearStat.BlockChance,12));
    private static readonly Collection Ember = new("Emberweave",new(GearStat.ElementalDamage,20),new(GearStat.Shots,1));
    private static readonly Collection Hunt = new("Silent Hunt",new(GearStat.Speed,10),new(GearStat.Pierce,2));
    private static readonly Collection Grave = new("Gravebound",new(GearStat.SummonDamage,25),new(GearStat.KillRestore,3));

    public static readonly IReadOnlyList<Inscription> All = Array.AsReadOnly(new Inscription[]
    {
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
