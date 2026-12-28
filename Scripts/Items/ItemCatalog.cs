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
    Mana, ManaRegen, Cooldown, Area, WeaponDamage, AreaDamage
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
            or GearStat.Resistance or GearStat.Cooldown or GearStat.Area or GearStat.AreaDamage;
        string label = Stat switch
        {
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
