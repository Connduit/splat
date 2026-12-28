using System;
using System.Linq;
using System.Collections.Generic;

public enum UpgradeCategory { Stat, Learn, Skill, Weapon }

public sealed record Upgrade(string Id, string Name, string Description, UpgradeCategory Category,
    float Value, int Limit = 5, Quality Rarity = Quality.Common, SkillTags Requires = 0,
    SkillDefinition? Learn = null, string? Prerequisite = null, string? Excludes = null,
    string Icon = "res://icon.svg")
{
    public int Weight => Rarity switch { Quality.Common => 10, Quality.Rare => 6, _ => 4 };

    public static IReadOnlyList<Upgrade> Pool { get; } = Build();

    private static IReadOnlyList<Upgrade> Build()
    {
        var items = new List<Upgrade>
        {
            new("infuse","Fury support","Mana projectiles use Rage at 85% cost this run",UpgradeCategory.Skill,1,1,Quality.Rare,SkillTags.Projectile),
            new("vigor", "Vigor", "+6 Vitality for this run", UpgradeCategory.Stat, 6),
            new("ward", "Ember ward", "+45 energy shield capacity and charge", UpgradeCategory.Stat, 45, 3, Quality.Rare),
            new("life", "Iron heart", "+50 maximum HP and heal 50", UpgradeCategory.Stat, 50),
            new("move", "Fleet feet", "+8% movement speed", UpgradeCategory.Stat, .08f),
            new("power", "Might", "+15% damage to attacks and skills", UpgradeCategory.Stat, .15f),
            new("haste", "Quick hands", "+12% attack speed", UpgradeCategory.Stat, .12f),
            new("crit", "Precision", "+5 percentage points to crit chance", UpgradeCategory.Stat, .05f, 5, Quality.Rare),
            new("guard", "Stone skin", "+6 points of physical resistance", UpgradeCategory.Stat, .06f),
            new("regen", "Second wind", "Regenerate 2 HP per second", UpgradeCategory.Stat, 2, 5, Quality.Rare),
            new("magnet", "Lodestone", "+30 pickup and attraction range", UpgradeCategory.Stat, 30),
            new("magic", "Surge", "+20% skill damage", UpgradeCategory.Skill, .2f, Requires: SkillTags.Damage),
            new("tempo", "Fast casting", "Reduce base skill cooldowns by 10%", UpgradeCategory.Skill, .1f),
            new("area", "Expanse", "+15% skill radius", UpgradeCategory.Skill, .15f, Requires: SkillTags.Area),
            new("split", "Fork", "+1 projectile per skill volley", UpgradeCategory.Skill, 1, 3, Quality.Epic, SkillTags.Projectile),
            new("jump", "Conductor", "+2 Chain Lightning targets", UpgradeCategory.Skill, 2, 4, Quality.Rare, SkillTags.Chain),
            new("blade", "Satellite", "+1 orbiting blade", UpgradeCategory.Skill, 1, 4, Quality.Epic, SkillTags.Orbit),
            new("linger", "Lingering touch", "+30% status duration", UpgradeCategory.Skill, .3f, Requires: SkillTags.Status),
            new("edge", "Honed edge", "+5 weapon damage", UpgradeCategory.Weapon, 5),
            new("fury", "Flurry", "+15% weapon attack rate", UpgradeCategory.Weapon, .15f),
            new("reach", "Long reach", "+15% weapon range", UpgradeCategory.Weapon, .15f),
            new("glass", "Glass cannon", "+35% damage, excludes Bastion", UpgradeCategory.Stat, .35f, 1,
                Quality.Epic, Prerequisite: "power", Excludes: "bastion"),
            new("bastion", "Bastion", "+20 armor, excludes Glass cannon", UpgradeCategory.Stat, 20, 1,
                Quality.Epic, Prerequisite: "guard", Excludes: "glass")
        };
        items.Add(new("economy","Economy","Reduce paid skill costs by 1",UpgradeCategory.Skill,1,3));
        foreach (var skill in SkillCatalog.All)
        {
            string benefit = skill.Effect.Kind == EffectKind.Summon ? "+10% new summon damage, −5% cooldown" : "−5% cooldown this run";
            items.Add(new("rank-"+skill.Id,skill.Name+" +1",benefit,
                UpgradeCategory.Skill,1,4,Quality.Rare));
            items.Add(new("learn-" + skill.Id, skill.Name, $"{skill.Activation} • {skill.Requirement} • {skill.Description}",
                UpgradeCategory.Learn, 1, 1, Quality.Rare, Learn: skill));
        }
        return items.AsReadOnly();
    }
}

public sealed class RunUpgrades
{
    private Loadout? _gear;
    internal Synergy[] Links { get; private set; } = Synergy.All;
    internal Loadout? Gear
    {
        get => _gear;
        set
        {
            _gear = value;
            Links = value?.Character is { } h ? [.. Synergy.All, .. Synergy.Resonances(h.Class), Synergy.Signature(h.Class)] : Synergy.All;
        }
    }
    private readonly Random _random;
    private readonly Combatant _body;
    private readonly SkillLoadout _slots;
    private readonly ExperienceDrops _drops;
    private readonly Dictionary<string, int> _stacks = new();
    public readonly List<Upgrade> History = new();
    public float Regen { get; private set; }
    public float WeaponDamage { get; private set; }
    public float WeaponRate { get; private set; }
    public float WeaponRange { get; private set; }
    public SkillModifiers Bonuses { get; private set; }

    public RunUpgrades(int seed, Combatant body, SkillLoadout slots, ExperienceDrops drops)
    {
        _random = new(seed);
        _body = body;
        _slots = slots;
        _drops = drops;
    }

    private int FreeSlot(SkillDefinition skill)
    {
        int empty = -1;
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i]?.Definition.Id == skill.Id) return -1;
            if (_slots[i] == null && empty < 0 &&
                (i < _slots.ManualCount) == (skill.Activation == Activation.Manual)) empty = i;
        }
        return empty;
    }

    public int Stacks(string id) => _stacks.GetValueOrDefault(id);
    public int Progress(Synergy rule, Upgrade? pick = null) => rule.Progress(_slots, this, pick);
    public string Explain(Synergy rule) => rule.Explain(_slots, this);

    public int Stacks(Upgrade item) => _stacks.GetValueOrDefault(item.Id);

    private bool Usable(SkillDefinition def)
    {
        if (def.Id == "echo" && !_slots.Contains("step") && (Gear?.Character?.PowerTotal(Power.Evade) ?? 0) == 0) return false;
        if (def.Id == "retaliation" && !_slots.Contains("step") && !_slots.Contains("divine-shield") &&
            _body.MaxShield == 0 && (Gear?.Character?.PowerTotal(Power.Block) ?? 0)==0 &&
            (Gear?.Character?.PowerTotal(Power.Evade) ?? 0)==0 && (Gear?.Character?.PowerTotal(Power.Guard) ?? 0)==0) return false;
        if (Gear?.Character is not { } hero) return def.RequiredStack == null && def.Fuel != "Energy";
        if (def.RequiredStack != null) return def.RequiredStack == ChargeRule.For(hero).Name &&
            (def.RequiredStack!="Focus" || Gear.Main.Behavior==AttackBehavior.Projectile);
        var plan = new ResourcePlan(Gear);
        var payment = plan.Resolve(def,Stacks("infuse")>0);
        if (payment.Amount == 0) return true;
        int capacity = payment.Fuel == hero.Resource.Name ? hero.Resource.Capacity + _body.Gear[GearStat.Mana] :
            plan.Extras.Find(r=>r.Name==payment.Fuel)?.Capacity ?? 0;
        return capacity >= payment.Amount + payment.Reserve;
    }

    public bool Eligible(Upgrade item)
    {
        if (item.Id=="infuse" && (Gear?.Character is not {} hero ||
            hero.Resource.Name!="Rage" && !new ResourcePlan(Gear).Extras.Contains(ResourcePlan.Fury) ||
            Gear.Worn(GearSlot.Main)?.Definition.Id=="oath")) return false;
        if (item.Id == "vigor" && Gear?.Character == null) return false;
        if (Stacks(item) >= item.Limit ||
            item.Prerequisite != null && !_stacks.ContainsKey(item.Prerequisite) ||
            item.Excludes != null && _stacks.ContainsKey(item.Excludes)) return false;
        if (item.Learn != null) return FreeSlot(item.Learn) >= 0 && Usable(item.Learn);
        if (item.Id.StartsWith("rank-")) return _slots.Contains(item.Id[5..]) && Usable(SkillCatalog.All.Single(s=>s.Id==item.Id[5..]));
        if (item.Category != UpgradeCategory.Skill) return true;
        for (int i = 0; i < _slots.Count; i++)
            if (_slots[i] is { } skill && skill.Definition.Tags.HasFlag(item.Requires) && Usable(skill.Definition) &&
                (item.Id!="economy" || skill.Definition.Cost>1+Stacks(item)) &&
                (item.Id!="infuse" || skill.Definition.Fuel=="Mana" && skill.Definition.Cost>0)) return true;
        return false;
    }

    public List<Upgrade> Draw(int count)
    {
        var pool = new List<Upgrade>();
        int total = 0;
        foreach (var item in Upgrade.Pool)
            if (Eligible(item))
            {
                pool.Add(item);
                total += item.Weight;
            }
        var choices = new List<Upgrade>();
        while (choices.Count < count && pool.Count > 0)
        {
            int roll = _random.Next(total);
            int index = 0;
            while (roll >= pool[index].Weight) roll -= pool[index++].Weight;
            choices.Add(pool[index]);
            total -= pool[index].Weight;
            pool.RemoveAt(index);
        }
        return choices;
    }

    public bool Apply(Upgrade item)
    {
        if (!Eligible(item)) return false;
        float value = item.Value;
        var stats = _body.BaseStats;
        Stat Increase(Stat stat) => stat with { Added = stat.Added + value };
        switch (item.Id)
        {
            case "economy":
            case "infuse": break;
            case var id when id.StartsWith("rank-"):
                for (int i=0; i<_slots.Count; i++)
                    if (_slots[i] is { } skill && skill.Definition.Id==id[5..]) skill.Rank++;
                break;
            case "vigor": Gear!.Boost(new(GearStat.Vitality, (int)value)); break;
            case "ward": _body.AddWard((int)value); break;
            case "life":
                _body.UpdateStats(stats with { MaxHealth = stats.MaxHealth.Value + value });
                _body.Heal((int)value);
                break;
            case "move": _body.UpdateStats(stats with { MoveSpeed = Increase(stats.MoveSpeed) }); break;
            case "power":
            case "glass": _body.UpdateStats(stats with { Damage = Increase(stats.Damage) }); break;
            case "haste": _body.UpdateStats(stats with { AttackSpeed = Increase(stats.AttackSpeed) }); break;
            case "crit": _body.UpdateStats(stats with { CritChance = stats.CritChance.Value + value }); break;
            case "guard": _body.UpdateStats(stats with { Physical = stats.Physical.Value + value }); break;
            case "bastion": _body.UpdateStats(stats with { Armor = stats.Armor.Value + value }); break;
            case "regen": Regen += value; break;
            case "magnet":
                _drops.Radius += value;
                if (_drops.Attraction > 0) _drops.Attraction += value;
                break;
            case "magic": Bonuses = Bonuses with { Damage = Bonuses.Damage + value }; break;
            case "tempo": Bonuses = Bonuses with { CooldownReduction = Bonuses.CooldownReduction + value }; break;
            case "area": Bonuses = Bonuses with { Area = Bonuses.Area + value }; break;
            case "split": Bonuses = Bonuses with { ExtraShots = Bonuses.ExtraShots + (int)value }; break;
            case "jump": Bonuses = Bonuses with { ExtraChains = Bonuses.ExtraChains + (int)value }; break;
            case "blade": Bonuses = Bonuses with { ExtraBlades = Bonuses.ExtraBlades + (int)value }; break;
            case "linger": Bonuses = Bonuses with { StatusDuration = Bonuses.StatusDuration + value }; break;
            case "edge": WeaponDamage += value; break;
            case "fury": WeaponRate += value; break;
            case "reach": WeaponRange += value; break;
            default:
                if (item.Learn == null || !_slots.Equip(FreeSlot(item.Learn), item.Learn)) return false;
                break;
        }
        _stacks[item.Id] = Stacks(item) + 1;
        History.Add(item);
        return true;
    }
}
