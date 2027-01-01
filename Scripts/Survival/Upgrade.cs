using System;
using System.Linq;
using System.Collections.Generic;

public enum UpgradeCategory { Stat, Skill, Weapon }

public sealed record Upgrade(string Id, string Name, string Description, UpgradeCategory Category,
    float Value, int Limit = 5, Quality Rarity = Quality.Common, SkillTags Requires = 0,
    string? Prerequisite = null, string? Excludes = null,
    string Icon = "res://icon.svg")
{
    internal int Glyph => Id.StartsWith("rank-") ? Art.Glyph(Id[5..]) : Id switch
    {
        "guard" or "ward" or "bastion" => 4,
        "life" or "regen" or "vigor" => 15,
        "move" or "haste" => 8,
        _ => Category == UpgradeCategory.Weapon ? 0 : 16
    };

    public int Weight => Rarity switch { Quality.Common => 10, Quality.Rare => 6, _ => 4 };

    public static IReadOnlyList<Upgrade> Pool { get; } = Build();

    private static IReadOnlyList<Upgrade> Build()
    {
        var items = new List<Upgrade>
        {
            new("inscribe","Inscribed Weapon","Prime a weapon conversion with a path skill.",UpgradeCategory.Skill,1,1,Quality.Rare,Excludes:"shelter"),
            new("shelter","Sheltering Seal","Prime defenses with a path skill.",UpgradeCategory.Skill,1,1,Quality.Rare,Excludes:"inscribe"),
            new("relay","Passing Flame","Auto casts prime manual damage for +35% once within 3s.",UpgradeCategory.Skill,1,1,Quality.Rare),
            new("surge-link","Quick Relay","Primed casts gain 25% cooldown reduction.",UpgradeCategory.Skill,1,1,Quality.Epic,Prerequisite:"relay",Excludes:"safe-link"),
            new("safe-link","Sheltering Relay","Primed casts grant 24 barrier for 4s.",UpgradeCategory.Skill,1,1,Quality.Epic,Prerequisite:"relay",Excludes:"surge-link"),
            new("return","Mirror Ward","Store absorbed damage every 0.3s. Next manual hit skill gains up to 40 power.",UpgradeCategory.Skill,1,1,Quality.Epic,Prerequisite:"ward"),
            new("offering","Last Tribute","Manual damage consumes oldest summon for +70% damage. Excludes Rewind.",UpgradeCategory.Skill,1,1,Quality.Epic,Excludes:"rewind"),
            new("reclaim","Critical Reserve","Direct crits restore 5 primary resource every 0.75s.",UpgradeCategory.Stat,1,1,Quality.Rare,Prerequisite:"crit"),
            new("rewind","Rewind","Charge spends trim all cooldowns by 0.2s per stack, up to 1.2s.",UpgradeCategory.Skill,1,1,Quality.Epic,Excludes:"offering"),
            new("binary","Binary Orbit","Blade Orbit doubles rotation speed and gains 20% radius",UpgradeCategory.Skill,1,1,Quality.Epic,SkillTags.Orbit,Prerequisite:"rank-orbit"),
            new("infuse","Fury Support","Mana projectiles use Rage at 85% cost this run",UpgradeCategory.Skill,1,1,Quality.Rare,SkillTags.Projectile),
            new("last-light","Last Light","+25% skill damage below half HP",UpgradeCategory.Skill,1,1,Quality.Rare,SkillTags.Damage),
            new("high-tide","High Tide","+12% skill damage above half of the paying resource",UpgradeCategory.Skill,1,1,Quality.Rare,SkillTags.Damage),
            new("hand-cast","Measured Force","+25% manual skill damage, +10% cooldown",UpgradeCategory.Skill,1,2,Quality.Rare,SkillTags.Damage),
            new("clockwork","Clockwork","Automatic skills gain 7% cooldown reduction",UpgradeCategory.Skill,1,2),
            new("wild-march","Wild March","+25% summon damage and +30% movement for new allies",UpgradeCategory.Skill,1,2,Quality.Rare,SkillTags.Summon),
            new("quick-fuse","Quick Fuse","Traps arm twice as fast and gain 20% radius",UpgradeCategory.Skill,1,1,Quality.Rare,SkillTags.Trap),
            new("storm-path","Storm Path","+40% jump range for chains",UpgradeCategory.Skill,1,2,Quality.Common,SkillTags.Chain),
            new("undertow","Undertow","+30% projectile speed and +10% projectile damage",UpgradeCategory.Skill,1,2,Quality.Common,SkillTags.Projectile),
            new("keen-eye","Keen Eye","+20 percentage points to critical damage",UpgradeCategory.Stat,.2f,3,Quality.Rare),
            new("weatherproof","Weatherproof","+4 points of fire, cold and lightning resistance",UpgradeCategory.Stat,.04f,3),
            new("vigor", "Vigor", "+4 Vitality for this run", UpgradeCategory.Stat, 4),
            new("ward", "Ember Ward", "+30 energy shield capacity and charge", UpgradeCategory.Stat, 30, 3, Quality.Rare),
            new("life", "Iron Heart", "+30 maximum HP and heal 30", UpgradeCategory.Stat, 30),
            new("move", "Fleet Feet", "+8% movement speed", UpgradeCategory.Stat, .08f),
            new("power", "Might", "+9% damage to attacks and skills", UpgradeCategory.Stat, .09f),
            new("haste", "Quick Hands", "+8% attack speed", UpgradeCategory.Stat, .08f),
            new("crit", "Precision", "+3 percentage points to crit chance", UpgradeCategory.Stat, .03f, 5, Quality.Rare),
            new("guard", "Stone Skin", "+4 points of physical resistance", UpgradeCategory.Stat, .04f),
            new("regen", "Second Wind", "Regenerate 1 HP per second", UpgradeCategory.Stat, 1, 5, Quality.Rare),
            new("magnet", "Lodestone", "+30 pickup and attraction range", UpgradeCategory.Stat, 30),
            new("magic", "Surge", "+12% skill damage", UpgradeCategory.Skill, .12f, Requires: SkillTags.Damage),
            new("tempo", "Fast Casting", "Reduce base skill cooldowns by 6%", UpgradeCategory.Skill, .06f),
            new("area", "Expanse", "+10% skill radius", UpgradeCategory.Skill, .1f, Requires: SkillTags.Area),
            new("split", "Fork", "+1 projectile per skill volley", UpgradeCategory.Skill, 1, 2, Quality.Epic, SkillTags.Projectile),
            new("jump", "Conductor", "+1 chain target", UpgradeCategory.Skill, 1, 4, Quality.Rare, SkillTags.Chain),
            new("blade", "Satellite", "+1 orbiting blade", UpgradeCategory.Skill, 1, 3, Quality.Epic, SkillTags.Orbit),
            new("linger", "Lingering Touch", "+30% status duration", UpgradeCategory.Skill, .3f, Requires: SkillTags.Status),
            new("edge", "Honed Edge", "+3 weapon damage", UpgradeCategory.Weapon, 3),
            new("fury", "Flurry", "+10% weapon attack rate", UpgradeCategory.Weapon, .1f),
            new("reach", "Long Reach", "+15% weapon range", UpgradeCategory.Weapon, .15f),
            new("glass", "Glass Cannon", "+25% damage, excludes Bastion", UpgradeCategory.Stat, .25f, 1,
                Quality.Epic, Prerequisite: "power", Excludes: "bastion"),
            new("bastion", "Bastion", "+14 armor, excludes Glass cannon", UpgradeCategory.Stat, 14, 1,
                Quality.Epic, Prerequisite: "guard", Excludes: "glass")
        };
        items.Add(new("resonance","Harmonic Echo","Active skill pairs grant their targets 15% damage and 10% cooldown reduction once per skill",
            UpgradeCategory.Skill,1,1,Quality.Epic,SkillTags.Damage));
        items.Add(new("economy","Economy","Reduce paid skill costs by 1",UpgradeCategory.Skill,1,3));
        foreach (var skill in SkillCatalog.All)
        {
            string benefit = skill.Effect.Kind == EffectKind.Summon ? "+10% new summon damage, −5% cooldown" : "−5% cooldown this run";
            benefit = skill.Id switch
            {
                "nova" => "+20% status duration, −5% cooldown",
                "aura" => "+5 healing, −5% cooldown",
                "whirlwind" => "+10% radius, −5% cooldown",
                _ => benefit
            };
            items.Add(new("rank-"+skill.Id,skill.Name+" +1",benefit,
                UpgradeCategory.Skill,1,4,Quality.Rare));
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
            _revision=-1;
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

    public int Stacks(string id) => _stacks.GetValueOrDefault(id);
    // Shared links depend only on equipped IDs, ranks and run cards.
    // Class conditions can change with equipment and are always checked live.
    private int _revision=-1;
    private readonly Dictionary<string,int> _progress = new();
    public int Progress(Synergy rule, Upgrade? pick = null)
    {
        if (pick!=null || rule.Condition!=null) return rule.Progress(_slots,this,pick);
        if (_revision!=_slots.Revision)
        {
            _revision=_slots.Revision;
            _progress.Clear();
        }
        if (!_progress.TryGetValue(rule.Id,out int points))
            _progress[rule.Id]=points=rule.Progress(_slots,this);
        return points;
    }
    public string Explain(Synergy rule) => rule.Explain(_slots, this);

    public int Stacks(Upgrade item) => _stacks.GetValueOrDefault(item.Id);

    private bool Usable(SkillDefinition def) => Usable(def, _slots.RankOf(def.Id));

    private bool Usable(SkillDefinition def, int rank)
    {
        if (Gear is {InDungeon:true,Character:not null} && !Gear.Socketed(def.Id)) return false;
        if (def.Id=="shield-bash" && Gear?.Worn(GearSlot.Off)?.Definition.Category!=ItemCategory.Shield) return false;
        if (def.Id == "echo" && !_slots.Contains("step") && (Gear?.Character?.PowerTotal(Power.Evade) ?? 0) == 0) return false;
        if (def.Id == "retaliation" && !_slots.Contains("step") && !_slots.Contains("divine-shield") &&
            _body.MaxShield == 0 && (Gear?.Character?.PowerTotal(Power.Block) ?? 0)==0 &&
            (Gear?.Character?.PowerTotal(Power.Evade) ?? 0)==0 && (Gear?.Character?.PowerTotal(Power.Guard) ?? 0)==0) return false;
        if (Gear?.Character is not { } hero) return def.RequiredStack == null && def.Fuel != "Energy";
        if (def.RequiredStack != null) return def.RequiredStack == ChargeRule.For(hero)?.Name;
        var plan = new ResourcePlan(Gear);
        var payment = plan.Resolve(def,Stacks("infuse")>0,rank);
        if (payment.Amount == 0) return true;
        int capacity = payment.Fuel == hero.Resource.Name ? hero.Resource.Maximum(_body.Gear[GearStat.Mana]) :
            plan.Extras.Find(r=>r.Name==payment.Fuel)?.Capacity ?? 0;
        return capacity >= Math.Max(1,payment.Amount-Stacks("economy")) + payment.Reserve;
    }

    private bool Affects(Upgrade item, SkillInstance skill)
    {
        var def=skill.Definition;
        if (item.Id is "inscribe" or "shelter")
            return PathImprint.For(Gear?.Character?.PathId) is {} path && def.Tags.HasFlag(path.Trigger) &&
                (item.Id!="inscribe" || Gear!.Main.Id!=Weapon.Unarmed.Id) && Usable(def);
        if (item.Id is "relay" or "surge-link" or "safe-link" or "return" or "offering")
        {
            if (def.Activation!=Activation.Manual || !def.Tags.HasFlag(SkillTags.Damage) ||
                def.Effect.Kind==EffectKind.Summon || !Usable(def)) return false;
            if (item.Id=="return") return true;
            for (int i=0;i<_slots.Count;i++)
                if (_slots[i]?.Definition is {} other && (item.Id=="offering" ?
                    other.Effect.Kind==EffectKind.Summon : other.Activation==Activation.Automatic) && Usable(other)) return true;
            return false;
        }
        if (item.Id=="rewind")
        {
            if (Gear?.Character is not {} hero || ChargeRule.For(hero)==null || !Usable(def)) return false;
            if (def.RequiredStack!=null) return true;
            return def.Tags.HasFlag(SkillTags.Damage) && def.Activation==Activation.Manual &&
                (hero.Class.Id!="rogue" || def.Effect.Kind==EffectKind.Drain);
        }
        if (item.Id=="resonance")
            return def.Tags.HasFlag(SkillTags.Damage) && Links.Any(l=>l.Skills.Length>1 &&
                Array.IndexOf(l.Targets,def)>=0 && Progress(l)==l.Needed && l.Skills.All(Usable));
        var support=Gear?.Character?.Attached(def.Id) ?? [];
        if (item.Id=="hand-cast" && def.Activation!=Activation.Manual ||
            item.Id=="clockwork" && def.Activation!=Activation.Automatic ||
            item.Id=="high-tide" && def.Cost==0 ||
            item.Id=="quick-fuse" && def.Effect.Kind!=EffectKind.Trap ||
            item.Id=="undertow" && def.Effect.Kind!=EffectKind.Projectile ||
            item.Id=="storm-path" && (def.Effect.Kind!=EffectKind.Chain || support.Any(s=>s is Support.Grounding or Support.StaticLeap))) return false;
        if (item.Id=="jump" && support.Any(s=>s is Support.Grounding or Support.StaticLeap) ||
            item.Id=="split" && support.Contains(Support.Rail) ||
            item.Id=="area" && support.Contains(Support.Needle)) return false;
        if (!def.Tags.HasFlag(item.Requires)) return false;
        if (item.Id=="binary") return def==SkillCatalog.Orbit && Usable(def);
        if (item.Id=="split" && def.Effect.Kind!=EffectKind.Projectile) return false;
        if (item.Id=="area" && def.Effect.Radius<=0) return false;
        if (item.Id=="linger" && def.Effect.Status==null && !support.Contains(Support.ToxicInfusion))
            return false;
        if (item.Id=="infuse")
        {
            if (Gear?.Character==null || def.Fuel!="Mana" || def.Cost<=0) return false;
            var plan=new ResourcePlan(Gear);
            var price=plan.Resolve(def,true,skill.Rank);
            return price!=plan.Resolve(def,rank:skill.Rank) && price.Fuel=="Rage" &&
                price.Amount+price.Reserve<=(Gear.Character.Resource.Name=="Rage" ?
                    Gear.Character.Resource.Maximum(_body.Gear[GearStat.Mana]) : ResourcePlan.Fury.Capacity);
        }
        if (item.Id=="economy")
        {
            int cost=Gear?.Character==null ? def.Cost : new ResourcePlan(Gear).Resolve(def,Stacks("infuse")>0,skill.Rank).Amount;
            if (cost<=1+Stacks(item)) return false;
        }
        if (item.Id=="tempo" && _body.Gear.Percent(GearStat.Cooldown)+skill.Modifiers.CooldownReduction+
            item.Value*Stacks(item)+.05f*(skill.Rank-1)+
            (support.Contains(Support.RapidRecovery) ? .15f : 0)>=.9f) return false;
        return Usable(def);
    }

    internal string Describe(Upgrade item)
    {
        if (item.Id.StartsWith("rank-"))
        {
            var def = SkillCatalog.All.Single(s=>s.Id==item.Id[5..]);
            if (ResourcePlan.ManaIncrease(def,Gear?.Character?.Resource.Name ?? "Mana",null,2)>0)
                return item.Description + " • +1 base Mana cost";
        }
        return
        item.Id is "inscribe" or "shelter" && PathImprint.For(Gear?.Character?.PathId) is {} path ?
            path.Description(item.Id=="inscribe") : item.Description;
    }

    internal string Targets(Upgrade item)
    {
        if (item.Category!=UpgradeCategory.Skill || item.Id.StartsWith("rank-")) return "";
        return string.Join(", ",Enumerable.Range(0,_slots.Count).Select(i=>_slots[i])
            .OfType<SkillInstance>().Where(s=>Affects(item,s)).Select(s=>s.Definition.Name));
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
        if (item.Category==UpgradeCategory.Weapon && Gear?.Main.Id==Weapon.Unarmed.Id) return false;
        if (item.Id=="crit" && _body.Stats.CritChance.Value>=1) return false;
        if (item.Id.StartsWith("rank-")) return _slots.Contains(item.Id[5..]) && Usable(SkillCatalog.All.Single(s=>s.Id==item.Id[5..]), _slots.RankOf(item.Id[5..])+1);
        if (item.Category != UpgradeCategory.Skill) return true;
        for (int i = 0; i < _slots.Count; i++)
            if (_slots[i] is {} skill && Affects(item,skill)) return true;
        return false;
    }

    private int OfferWeight(Upgrade item) => item.Weight*(item.Prerequisite!=null ? 2 : 1);

    public List<Upgrade> Draw(int count)
    {
        var pool = new List<Upgrade>();
        int total = 0;
        foreach (var item in Upgrade.Pool)
            if (Eligible(item))
            {
                pool.Add(item);
                total += OfferWeight(item);
            }
        var choices = new List<Upgrade>();
        while (choices.Count < count && pool.Count > 0)
        {
            int roll = _random.Next(total);
            int index = 0;
            while (roll >= OfferWeight(pool[index])) roll -= OfferWeight(pool[index++]);
            choices.Add(pool[index]);
            total -= OfferWeight(pool[index]);
            pool.RemoveAt(index);
        }
        // Long runs can exhaust the capped pool. Keep three distinct, usable choices.
        if (choices.Count<Math.Min(count,3))
            choices.Add(new("reserve","Last Reserve","+15 maximum HP and heal 15",UpgradeCategory.Stat,15,int.MaxValue));
        if (choices.Count<Math.Min(count,3))
            choices.Add(new("reserve-ward","Rekindle","+12 energy shield capacity and charge",UpgradeCategory.Stat,12,int.MaxValue));
        if (choices.Count<Math.Min(count,3))
            choices.Add(new("reserve-power","Steady Hand","+3% damage to attacks and skills",UpgradeCategory.Stat,.03f,int.MaxValue));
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
            case "inscribe" or "shelter" or "relay" or "safe-link" or "surge-link" or "offering" or "return" or "rewind" or "reclaim":
            case "last-light" or "high-tide" or "hand-cast" or "clockwork" or "wild-march" or "quick-fuse" or "storm-path" or "undertow":
            case "resonance":
            case "binary":
            case "economy":
            case "infuse": break;
            case var id when id.StartsWith("rank-"):
                for (int i=0; i<_slots.Count; i++)
                    if (_slots[i] is { } skill && skill.Definition.Id==id[5..]) skill.Rank++;
                break;
            case "vigor": Gear!.Boost(new(GearStat.Vitality, (int)value)); break;
            case "keen-eye": _body.UpdateStats(stats with { CritMultiplier=stats.CritMultiplier.Value+value }); break;
            case "weatherproof":
                _body.UpdateStats(stats with { Fire=stats.Fire.Value+value,Cold=stats.Cold.Value+value,Lightning=stats.Lightning.Value+value });
                break;
            case "reserve-ward":
            case "ward": _body.AddWard((int)value); break;
            case "reserve":
            case "life":
                _body.UpdateStats(stats with { MaxHealth = stats.MaxHealth.Value + value });
                _body.Heal((int)value);
                break;
            case "move": _body.UpdateStats(stats with { MoveSpeed = Increase(stats.MoveSpeed) }); break;
            case "reserve-power":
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
            default: return false;
        }
        _stacks[item.Id] = Stacks(item) + 1;
        _revision=-1;
        History.Add(item);
        return true;
    }
}
