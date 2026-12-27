using System;
using System.Linq;

public sealed record BuildCondition(string ClassId, string? Primary = null, string? Secondary = null,
    string? Passive = null, string? Weapon = null, string? Resource = null, string? Status = null)
{
    public bool Matches(Loadout? gear, SkillDefinition[] skills)
    {
        if (gear?.Character is not { } hero || hero.ClassId != ClassId) return false;
        return (Primary == null || hero.PathId == Primary) && (Secondary == null || hero.SecondaryId == Secondary) &&
            (Passive == null || hero.Talents.Contains(Passive) || hero.Learned.Contains(Passive)) &&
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
            [SkillCatalog.Orbit], default, StatusDefinition.Burn)
    ];

    public static Synergy Signature(Calling calling)
    {
        var manual = SkillCatalog.All.Single(s => s.Id == calling.ManualSkill);
        var automatic = SkillCatalog.All.Single(s => s.Id == calling.AutoSkill);
        return new(calling.Id+"-pair",calling.Name+" training","+20% manual skill damage with class training",
            [manual,automatic],0,0,null,0,1,[manual],new(Damage:.2f),
            Condition:new(calling.Id,Passive:calling.Id+".training",Resource:calling.Resource.Name));
    }

    public int Needed => Skills.Length + Stacks + (Condition == null ? 0 : 1);

    // Evaluate equipped skills, never mutate an instance. A preview includes one hypothetical pick.
    public int Progress(SkillLoadout slots, RunUpgrades upgrades, Upgrade? pick = null)
    {
        int points = Condition?.Matches(upgrades.Gear,Skills) == true ? 1 : 0, tagged = 0;
        for (int i = 0; i <= slots.Count; i++)
        {
            var instance = i < slots.Count ? slots[i] : null;
            var skill = i == slots.Count ? pick?.Learn : instance?.Definition;
            if (skill == null || (instance?.Rank ?? 1) < Rank) continue;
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
        if (Condition != null) needs += " + class training";
        if (Support != null)
            needs += $" + {Upgrade.Pool.First(u => u.Id == Support).Name} {upgrades.Stacks(Support)}/{Stacks}";
        return $"{(progress == Needed ? "ACTIVE" : $"{progress}/{Needed}")}   {Name}    •    {needs}\n{Description}";
    }
}
