using System;
using System.Linq;

public sealed record Synergy(string Id, string Name, string Description, SkillDefinition[] Skills,
    SkillTags RequiredTags, int TagCount, string? Support, int Stacks, int Rank,
    SkillDefinition[] Targets, SkillModifiers Bonus, StatusDefinition? Status = null)
{
    public static readonly Synergy[] All =
    [
        new("convergence", "Elemental Convergence", "+15% Fireball and Frost Nova damage",
            [SkillCatalog.Fireball, SkillCatalog.Nova], SkillTags.Status, 2, null, 0, 1,
            [SkillCatalog.Fireball, SkillCatalog.Nova], new(Damage: .15f)),
        new("storm", "Storm Engine", "Chain Lightning jumps to two more targets",
            [SkillCatalog.Lightning], SkillTags.Chain, 1, "haste", 2, 1,
            [SkillCatalog.Lightning], new(ExtraChains: 2)),
        new("inferno", "Infernal Orbit", "Blade Orbit applies Burn",
            [SkillCatalog.Fireball, SkillCatalog.Orbit], SkillTags.Orbit, 1, null, 0, 1,
            [SkillCatalog.Orbit], default, StatusDefinition.Burn)
    ];

    public int Needed => Skills.Length + Stacks;

    // Evaluate equipped skills, never mutate an instance. A preview includes one hypothetical pick.
    public int Progress(SkillLoadout slots, RunUpgrades upgrades, Upgrade? pick = null)
    {
        int points = 0, tagged = 0;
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
        if (Support != null)
            needs += $" + {Upgrade.Pool.First(u => u.Id == Support).Name} {upgrades.Stacks(Support)}/{Stacks}";
        return $"{(progress == Needed ? "ACTIVE" : $"{progress}/{Needed}")}   {Name}    •    {needs}\n{Description}";
    }
}
