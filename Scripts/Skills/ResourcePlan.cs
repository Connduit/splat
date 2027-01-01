using System;
using System.Linq;
using System.Collections.Generic;

public sealed record Conversion(string Name, string From, string To, int Percent, int Priority,
    SkillTags Tags, string? Skill = null, DamageType? Element = null, string? Main = null, int StrengthPercent = 0)
{
    public bool Fits(SkillDefinition s, Loadout pack) =>
        From == s.Fuel && To != From && Percent > 0 && (s.Tags & Tags) == Tags &&
        (Skill == null || Skill == s.Id) && (Element == null || Element == s.Effect.Type) &&
        (Main == null || pack.Worn(GearSlot.Main)?.Definition.Id == Main);
}

public readonly record struct Payment(string Fuel, int Amount, int Reserve, Conversion? Via = null)
{
    public int BaseIncrease { get; init; }
    public string Label => Amount == 0 ? "Free" : $"{Amount} {Fuel}";
    public string Summary(SkillDefinition def) => def.RequiredStack != null ? def.Requirement : Amount==0 ? "Cooldown only" :
        (Amount==def.Cost+BaseIncrease && Via==null ? Label+" native" : $"{def.Cost+BaseIncrease} {(def.Fuel=="Primary" ? Fuel : def.Fuel)} → {Label}") + (Via==null ? "" : $"  •  {Via.Name}") +
        (Reserve>0 ? $"  •  Keep {Reserve}" : "");
    public string? Failure(ResourcePool? pool) => Amount == 0 ? null :
        pool == null ? $"No {Fuel}" : pool.Maximum < Amount+Reserve ? $"Need {Amount+Reserve} max {Fuel}" :
        pool.Current < Amount ? $"Need {Label}" : pool.Current < Amount+Reserve ? $"Reserve {Reserve} {Fuel}" : null;
}

// Compile once per loadout change. Only the winning rule may replace a native cost.
public sealed class ResourcePlan
{
    public static readonly ResourceRule Magic = new("Mana","MP","26549c",48,48,2);
    public static readonly ResourceRule Fury = new("Rage","RG","ab4926",50,0,0,8,5,IdleDecay:3);
    public static readonly ResourceRule Agility = new("Energy","EN","826422",36,36,25);
    public readonly List<ResourceRule> Extras = new();
    private readonly List<Conversion> _rules = new();
    private readonly Loadout _pack;
    private readonly int _discount;
    private readonly bool _infused;
    internal bool HasPool(string fuel) => _pack.Character?.Resource.Name==fuel || Extras.Exists(r=>r.Name==fuel);
    internal bool CanConvert(SkillDefinition skill) => HasPool(skill.Fuel) ||
        (_infused && skill.Fuel=="Mana" && skill.Tags.HasFlag(SkillTags.Projectile));

    public ResourcePlan(Loadout pack)
    {
        _pack = pack;
        if (pack.Character is not {} h) return;
        var bonuses = pack.Bonuses();
        _discount = h.PowerTotal(Power.Thrift)+Math.Min(3,bonuses[GearStat.Efficiency]);
        // Only explicit unique effects can grant a pool through equipment.
        if (h.Resource.Name!="Mana" && (bonuses[GearStat.MagicAccess]>0 || h.PowerTotal(Power.MagicPool)>0))
        {
            int max=Magic.Capacity+bonuses[GearStat.ManaCapacity];
            Extras.Add(Magic with { Capacity=max, Start=max, FlatRecovery=bonuses[GearStat.ManaRecovery] });
        }
        if (h.Resource.Name!="Rage" && (bonuses[GearStat.FuryAccess]>0 || bonuses[GearStat.ForgeAccess]>0 ||
            h.PowerTotal(Power.FuryPool)>0 || h.PathId=="battlemage")) Extras.Add(Fury);
        if (h.Resource.Name!="Energy" && h.PowerTotal(Power.EnergyPool)>0) Extras.Add(Agility);
        _infused=h.PowerTotal(Power.Infuse)>0;
        if (bonuses[GearStat.WildAccess]>0 && HasPool("Mana") && HasPool("Energy"))
            _rules.Add(new("Sapwake","Mana","Energy",110,46,SkillTags.Summon));
        if (bonuses[GearStat.ForgeAccess]>0 || bonuses[GearStat.ForgeConversion]>0 && HasPool("Mana") && HasPool("Rage"))
            _rules.Add(new("Kiln","Mana","Rage",95,46,SkillTags.Area,StrengthPercent:50));
        if (bonuses[GearStat.FuryAccess]>0 || bonuses[GearStat.FuryConversion]>0 && HasPool("Mana") && HasPool("Rage"))
            _rules.Add(new("Scripture","Mana","Rage",90,45,SkillTags.Projectile));
        if (_infused)
            _rules.Add(new("Fury Infusion","Mana","Rage",90,30,SkillTags.Projectile));
        if (h.ClassId!="rogue" && h.PowerTotal(Power.EnergyPool)>0)
            _rules.Add(new("Quick Blood","Rage","Energy",110,20,SkillTags.Area,"whirlwind"));
        if ((HasPool("Mana") || _infused) && HasPool("Rage")) _rules.Add(new("Arcane Fury","Mana","Rage",75,50,SkillTags.Damage,Element:DamageType.Fire,Main:"oath",StrengthPercent:50));
        // Class discounts still require investment in the skill's native resource.
        switch (h.Class.Id)
        {
            case "rogue" when HasPool("Rage"): _rules.Add(new("Quick Sweep","Rage","Energy",80,10,SkillTags.Area,"whirlwind")); break;
            case "ranger" when HasPool("Mana"): _rules.Add(new("Fire arrows","Mana","Energy",125,10,SkillTags.Projectile,"fireball")); break;
            case "paladin" when HasPool("Rage"): _rules.Add(new("Holy sweep","Rage","Mana",120,10,SkillTags.Area,"whirlwind")); break;
        }
    }

    private static readonly Conversion Support = new("Fury support","Mana","Rage",85,40,SkillTags.Projectile);
    internal static Conversion? Transfer(Support? id) => id switch
    {
        global::Support.QuickBlood => QuickBlood,
        global::Support.Spellsteel => Spellsteel,
        global::Support.SpiritArrows => SpiritArrows,
        global::Support.FuryInfusion => Support,
        _ => null
    };
    private static readonly Conversion QuickBlood = new("Quick Blood support","Mana","Energy",125,40,SkillTags.Damage);
    private static readonly Conversion Spellsteel = new("Spellsteel","Rage","Mana",120,40,SkillTags.Damage);
    private static readonly Conversion SpiritArrows = new("Spirit Arrows","Energy","Mana",130,40,SkillTags.Projectile);

    internal static int ManaIncrease(SkillDefinition skill, string primary, Hero? hero, int rank) =>
        skill.Cost > 0 && (skill.Fuel == "Mana" || skill.Fuel == "Primary" && primary == "Mana")
            ? (hero?.SkillLevel(skill.Id) ?? 1) - 1 + Math.Max(0, rank - 1) : 0;

    public Payment Resolve(SkillDefinition skill, bool support = false, int rank = 1)
    {
        if (skill.Cost == 0) return new(skill.Fuel,0,0);
        var attached=_pack.Character?.Attached(skill.Id) ?? [];
        var best = Transfer(attached.FirstOrDefault(s=>Transfer(s)!=null)) ?? (support ? Support : null);
        if (best!=null && (!best.Fits(skill,_pack) || !CanConvert(skill))) best=null;
        foreach (var rule in _rules)
            if (rule.Fits(skill,_pack) && (rule.Main==null || CanConvert(skill)) && (best == null || rule.Priority > best.Priority)) best = rule;
        int increase = ManaIncrease(skill, _pack.Character?.Resource.Name ?? "Mana", _pack.Character, rank);
        int cost = Math.Max(1,skill.Cost+increase-_discount-(attached.Contains(global::Support.Efficiency) ? 2 : 0));
        string fuel=skill.Fuel=="Primary" ? _pack.Character?.Resource.Name ?? "Mana" : skill.Fuel;
        return new(best?.To ?? fuel,Math.Max(1,(cost*(best?.Percent ?? 100)+99)/100),
            skill.Activation == Activation.Automatic ? skill.Reserve : 0,best) { BaseIncrease = increase };
    }
}

public sealed partial class SkillSystem
{
    private ResourcePlan? _plan;
    private readonly Dictionary<string, ResourcePool> _extra = new();
    public IReadOnlyDictionary<string,ResourcePool> ExtraPools => _extra;
    public ResourcePool? Pool(string name) => Rule.Name == name ? Resource : _extra.GetValueOrDefault(name);
    public Payment PaymentFor(SkillDefinition def)
    {
        int rank = Slots.RankOf(def.Id);
        Payment price;
        if (_plan != null) price = _plan.Resolve(def,Build?.Stacks("infuse")>0,rank);
        else
        {
            int increase = ResourcePlan.ManaIncrease(def,Rule.Name,null,rank);
            price = new(def.Fuel=="Primary" ? Rule.Name : def.Fuel,def.Cost+increase,def.Reserve) { BaseIncrease = increase };
        }
        return price.Amount == 0 ? price : price with { Amount = Math.Max(1,price.Amount-(Build?.Stacks("economy") ?? 0)) };
    }

    public string? Unavailable(SkillDefinition def, Payment price)
    {
        if (_equipment?.Character!=null && (RequireSockets || _equipment.InDungeon) && !_equipment.Socketed(def.Id)) return "Not socketed";
        if (def.Id=="shield-bash" && _equipment?.Worn(GearSlot.Off)?.Definition.Category!=ItemCategory.Shield) return "Need shield";
        if (def.Cost<0 || def.Reserve<0 || def.SpendStacks<0) return "Invalid cost";
        if (def.RequiredStack != null && (Stacks?.Rule.Name != def.RequiredStack || Stacks.Count < def.SpendStacks))
            return $"Need {def.SpendStacks} {def.RequiredStack}";
        if (def.Effect.Kind==EffectKind.Heal && _player.Health==_player.Maximum) return "Full HP";
        return price.Failure(Pool(price.Fuel));
    }
    private float _extraDecay;
    private void TickExtras(float delta)
    {
        if (_plan==null)
        {
            Pool("Rage")?.Regenerate(10,delta);
            return;
        }
        foreach (var rule in _plan.Extras)
        {
            var pool = _extra[rule.Name];
            pool.Regenerate(rule.Recovery(pool.Maximum),delta);
            if (rule.IdleDecay==0 || _combatTime>0 || PowerOf(Power.NoDecay)>0) continue;
            _extraDecay += rule.IdleDecay*delta;
            pool.SetCurrent(pool.Current-(int)_extraDecay);
            _extraDecay -= (int)_extraDecay;
        }
    }

    public void RefreshPools()
    {
        if (_equipment == null) return;
        RefreshSkeletonCap();
        _plan = new(_equipment);
        foreach (var rule in new[]{ResourcePlan.Magic,ResourcePlan.Fury,ResourcePlan.Agility})
        {
            var active=_plan.Extras.Find(r=>r.Name==rule.Name);
            if (active==null) _extra.Remove(rule.Name);
            else if (_extra.TryGetValue(rule.Name,out var pool)) pool.Resize(active.Capacity);
            else
            {
                pool=new ResourcePool(active.Capacity);
                pool.SetCurrent(0);
                _extra.Add(rule.Name,pool);
            }
        }
    }
}
