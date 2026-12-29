using System;
using System.Linq;

public sealed record BuildCondition(string ClassId, string? Primary = null, string? Secondary = null,
    string? Passive = null, string? Weapon = null, string? Resource = null, string? Status = null, int TalentRank = 1)
{
    public bool Matches(Loadout? gear, SkillDefinition[] skills)
    {
        if (gear?.Character is not { } hero || hero.ClassId != ClassId) return false;
        return (Primary == null || hero.PathId == Primary) && (Secondary == null || hero.SecondaryId == Secondary) &&
            (Passive == null || hero.Rank(Passive) >= TalentRank) &&
            (Weapon == null || gear.Main.Id == Weapon) &&
            (Resource == null || hero.Resource.Name == Resource && skills.Any(s => s.Cost > 0)) &&
            (Status == null || skills.Any(s => s.Effect.Status?.Id == Status));
    }
}

public sealed record Synergy(string Id, string Name, string Description, SkillDefinition[] Skills,
    SkillTags RequiredTags, int TagCount, string? Support, int Stacks, int Rank,
    SkillDefinition[] Targets, SkillModifiers Bonus, StatusDefinition? Status = null, BuildCondition? Condition = null)
{
    public static readonly Synergy[] All =
    [
        new("rupture", "Frozen Rupture", "Nova freezes for 0.8s. Earthshatter gains 100% against frozen foes.",
            [SkillCatalog.Nova, SkillCatalog.Earthshatter], SkillTags.Area, 2, null, 0, 1,
            [SkillCatalog.Nova, SkillCatalog.Earthshatter], default),
        new("plague", "Plague Detonation", "Corpse Burst spreads poison once per target.",
            [SkillCatalog.PlagueAura, SkillCatalog.CorpseBurst], SkillTags.Area, 2, null, 0, 1,
            [SkillCatalog.CorpseBurst], default, StatusDefinition.Poison),
        new("divine-volley", "Divine Volley", "Volley gains 50% against marked foes instead of 20%.",
            [SkillCatalog.MarkOfJudgment, SkillCatalog.ArrowVolley], SkillTags.Projectile, 1, null, 0, 1,
            [SkillCatalog.ArrowVolley], default),
        new("hunt", "Pack Hunt", "Rank 2 wolf and arrows gain 25% damage.",
            [SkillCatalog.PrimalCompanion, SkillCatalog.PiercingShot], SkillTags.Summon, 1, null, 0, 2,
            [SkillCatalog.PrimalCompanion, SkillCatalog.PiercingShot], new(Damage:.25f)),
        new("convergence", "Elemental Convergence", "+15% Fireball and Frost Nova damage",
            [SkillCatalog.Fireball, SkillCatalog.Nova], SkillTags.Status, 2, null, 0, 1,
            [SkillCatalog.Fireball, SkillCatalog.Nova], new(Damage: .15f)),
        new("storm", "Storm Engine", "Chain Lightning jumps to two more targets",
            [SkillCatalog.Lightning], SkillTags.Chain, 1, "haste", 2, 1,
            [SkillCatalog.Lightning], new(ExtraChains: 2)),
        new("frost-edge", "Winter Gale", "Whirlwind chills enemies on contact",
            [SkillCatalog.Nova, SkillCatalog.Whirlwind], SkillTags.Area, 2, null, 0, 1,
            [SkillCatalog.Whirlwind], default, StatusDefinition.Chill),
        new("inferno", "Infernal Orbit", "Blade Orbit applies Burn",
            [SkillCatalog.Fireball, SkillCatalog.Orbit], SkillTags.Orbit, 1, null, 0, 1,
            [SkillCatalog.Orbit], default, StatusDefinition.Burn),
        Pair("Cold Steel","weapon-throw","blizzard",StatusDefinition.Chill),
        Pair("Red Harvest","blood-tithe","plague",StatusDefinition.Poison),
        Pair("Sunken Forge","war-stomp","sunspot",new SkillModifiers(Area:.3f)),
        Pair("Storm Front","thunder-maul","lightning-orb",new SkillModifiers(ExtraChains:3)),
        Pair("Needle Ice","ice-lance","frost-arrow",new SkillModifiers(ExtraShots:2)),
        Pair("Fever Dream","arcane-barrage","poison-cloud",StatusDefinition.Poison),
        Pair("Funeral Bell","thunderstorm","raise-wraith",StatusDefinition.Rot),
        Pair("Glittering Dust","fan-of-knives","flash-powder",StatusDefinition.Stagger),
        Pair("Dancing Embers","blade-dance","ember-hawks",StatusDefinition.Burn),
        Pair("Dark Passage","dusk-reaper","night-bat",StatusDefinition.Rot),
        Pair("Winter Trail","ricochet-shot","snare-trap",StatusDefinition.Chill),
        Pair("Ashfall","explosive-arrow","ember-relay",StatusDefinition.Burn),
        Pair("Bloodhound","bear-companion","hemorrhage",new SkillModifiers(Damage:.25f)),
        Pair("Witchwood","windshot","bone-spear",new SkillModifiers(ExtraShots:1)),
        Pair("Frostbound","skeleton","rime-spirit",StatusDefinition.Chill),
        Pair("Toll the Dead","death-coil","blood-nova",new SkillModifiers(ExtraChains:3)),
        Pair("Pale Court","raise-golem","guardian-spirit",new SkillModifiers(CooldownReduction:.2f)),
        Pair("Last Rites","holy-lance","withering-curse",StatusDefinition.Rot),
        Pair("Shield Choir","radiant-burst","divine-shield",new SkillModifiers(Area:.4f)),
        Pair("Sanctified Steel","strike","censer-mist",StatusDefinition.Burn),
        Pair("Wildfire","furnace-breath","flare-volley",new SkillModifiers(Duration:.5f)),
        Pair("Night Watch","shadow-daggers","twin-vigils",new SkillModifiers(ExtraShots:2))
    ];

    private static Synergy Pair(string name,string target,string partner,StatusDefinition status) =>
        Pair(name,target,partner,default,status);

    private static Synergy Pair(string name,string target,string partner,SkillModifiers bonus,StatusDefinition? status=null)
    {
        SkillDefinition Find(string id) => SkillCatalog.All.Single(s=>s.Id==id);
        var skill=Find(target);
        string effect = status!=null ? $"applies {status.Id} if its status slot is free" :
            bonus.ExtraShots>0 ? $"+{bonus.ExtraShots} shots" :
            bonus.ExtraChains>0 ? $"+{bonus.ExtraChains} jumps" :
            bonus.Area>0 ? $"+{bonus.Area:P0} radius" :
            bonus.Duration>0 ? $"+{bonus.Duration:P0} duration" :
            bonus.CooldownReduction>0 ? $"+{bonus.CooldownReduction:P0} cooldown reduction" :
            $"+{bonus.Damage:P0} damage";
        return new(target+"-bond",name,skill.Name+" "+effect,[skill,Find(partner)],
            SkillTags.Damage,1,null,0,1,[skill],bonus,status);
    }

    public static Synergy[] Resonances(Calling c)
    {
        var (path, talent, target, partner) = c.Id switch
        {
            "warrior" => ("berserker","Rampage.3",SkillCatalog.Whirlwind,SkillCatalog.Orbit),
            "mage" => ("elementalist","Reactions.3",SkillCatalog.Fireball,SkillCatalog.Nova),
            "rogue" => ("assassin","Venom.3",SkillCatalog.Lightning,SkillCatalog.Whirlwind),
            "ranger" => ("trapper","Chain_Reaction.3",SkillCatalog.Fireball,SkillCatalog.Lightning),
            "necromancer" => ("soulbinder","Undead_Legion.3",SkillCatalog.Orbit,SkillCatalog.Fireball),
            _ => ("crusader","Consecration.3",SkillCatalog.Whirlwind,SkillCatalog.Aura)
        };
        return [
            new(path+"-link",PathRule.All.Single(p=>p.Id==path).Name+" Bond",
                "+15% "+target.Name+" damage",[target,partner],SkillTags.Damage,1,null,0,1,
                [target],new(Damage:.15f),Condition:new(c.Id,path,Passive:path+"."+talent)),
            new("kiln","Twin Embers","+12% Fireball damage",[SkillCatalog.Fireball,SkillCatalog.Orbit],
                SkillTags.Status,1,null,0,1,[SkillCatalog.Fireball],new(Damage:.12f),
                Condition:new(c.Id,Passive:"fireball.Burning.2",Status:"burn",TalentRank:2))
        ];
    }

    public string Requirement => Condition?.Passive is { } id ?
        TalentGraph.Nodes[id].Branch+" / "+TalentGraph.Nodes[id].Name+
        (Condition.TalentRank>1 ? $" rank {Condition.TalentRank}" : "") : "";

    public static Synergy Signature(Calling calling)
    {
        var manual = SkillCatalog.All.Single(s => s.Id == calling.ManualSkill);
        var automatic = SkillCatalog.All.Single(s => s.Id == calling.AutoSkill);
        return new(calling.Id+"-pair",calling.Name+" Training","+20% manual skill damage with class training",
            [manual,automatic],0,0,null,0,1,[manual],new(Damage:.2f),
            Condition:new(calling.Id,Passive:calling.Id+".training",Resource:calling.Resource.Name));
    }

    public int Needed => Skills.Length + Stacks + (Condition == null ? 0 : 1);

    // Evaluate equipped skills, never mutate an instance. A preview includes one hypothetical pick.
    public int Progress(SkillLoadout slots, RunUpgrades upgrades, Upgrade? pick = null)
    {
        int points = Condition?.Matches(upgrades.Gear,Skills) == true ? 1 : 0, tagged = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            var instance = slots[i];
            var skill = instance?.Definition;
            if (skill == null) continue;
            int rank = (instance?.Rank ?? 1) + (pick != null && pick.Id == "rank-"+skill.Id ? 1 : 0);
            if (rank < Rank) continue;
            if ((skill.Tags & RequiredTags) == RequiredTags) tagged++;
            if (Array.IndexOf(Skills, skill) >= 0) points++;
        }
        if (Support != null) points += Math.Min(Stacks, upgrades.Stacks(Support) + (pick?.Id == Support ? 1 : 0));
        return tagged < TagCount ? Math.Min(points, Needed - 1) : points;
    }

    public string Explain(SkillLoadout slots, RunUpgrades upgrades)
    {
        int progress = Progress(slots, upgrades);
        string needs = string.Join(" + ", Skills.Select(s => s.Name));
        if (Rank>1) needs += $" (both rank {Rank})";
        if (Condition != null) needs += " + "+Requirement;
        if (Support != null)
            needs += $" + {Upgrade.Pool.First(u => u.Id == Support).Name} {upgrades.Stacks(Support)}/{Stacks}";
        return $"{(progress == Needed ? "ACTIVE" : $"{progress}/{Needed}")}   {Name}    •    {needs}\n{Description}";
    }
}
