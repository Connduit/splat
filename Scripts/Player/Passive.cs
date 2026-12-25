using System.Collections.Generic;
using System.Linq;

public enum Trait
{
    Damage, Armor, Speed, Strength, Dexterity, Intelligence, AttackRate, ManaRegen,
    HealthOnKill, ManaOnKill, ManaOnHit, SkillPower, Recovery, BossDamage, ChillDamage,
    Frenzy, Bastion, Winter, Conduit, Harvest, Pursuit
}

public sealed record Passive(string Name, string Summary, Trait Effect, int Value, string Detail = "")
{
    public const int Columns = 7;
    public static readonly string[] Paths = ["Fury", "Resolve", "Frost", "Arcana", "Blood", "Hunt"];
    public bool Keystone => Detail.Length > 0;

    public static IEnumerable<int> Neighbors(int index)
    {
        int depth = index % Columns;
        int row = index / Columns;
        if (depth > 0) yield return index - 1;
        if (depth < Columns - 1) yield return index + 1;
        if (depth == 0)
        {
            yield return (row + 1) % Paths.Length * Columns;
            yield return (row + Paths.Length - 1) % Paths.Length * Columns;
        }
        if (depth is 2 or 4)
        {
            int step = (row % 2 == 0) == (depth == 2) ? 1 : -1;
            yield return (row + step + Paths.Length) % Paths.Length * Columns + depth;
        }
    }

    public static readonly IReadOnlyList<Passive> Nodes = new Passive[]
    {
        new("Edge", "+2 damage", Trait.Damage, 2),
        new("Tempo", "+10% attack rate", Trait.AttackRate, 10),
        new("Rend", "+3 damage", Trait.Damage, 3),
        new("Heavy Hand", "+4 STR", Trait.Strength, 4),
        new("Flurry", "+15% attack rate", Trait.AttackRate, 15),
        new("Execution", "+20% vs bosses", Trait.BossDamage, 20),
        new("Frenzy", "Rapid attacks", Trait.Frenzy, 1, "+45% basic attack rate. All active skills lose 25% power."),

        new("Stone", "+1 armor", Trait.Armor, 1),
        new("Vigor", "+4 STR", Trait.Strength, 4),
        new("Ironheart", "+2 armor", Trait.Armor, 2),
        new("Respite", "+2 HP per kill", Trait.HealthOnKill, 2),
        new("Fortify", "+6 STR", Trait.Strength, 6),
        new("Plate", "+2 armor", Trait.Armor, 2),
        new("Bastion", "Heavy defense", Trait.Bastion, 1, "+5 armor and +10 STR. Lose 25% movement speed."),

        new("Rime", "+3 INT", Trait.Intelligence, 3),
        new("Brittle", "+15% vs chilled", Trait.ChillDamage, 15),
        new("North Wind", "+8% speed", Trait.Speed, 8),
        new("Deep Freeze", "+25% vs chilled", Trait.ChillDamage, 25),
        new("Ice Shards", "+2 damage", Trait.Damage, 2),
        new("Whiteout", "+12% skill power", Trait.SkillPower, 12),
        new("Winter", "Freezing hits", Trait.Winter, 1, "Basic attacks chill for 2 seconds. Lose 20% basic attack rate."),

        new("Spark", "+3 INT", Trait.Intelligence, 3),
        new("Well", "+2 mana/sec", Trait.ManaRegen, 2),
        new("Focus", "+10% skill power", Trait.SkillPower, 10),
        new("Cadence", "−10% cooldown", Trait.Recovery, 10),
        new("Insight", "+6 INT", Trait.Intelligence, 6),
        new("Overflow", "+4 mana per kill", Trait.ManaOnKill, 4),
        new("Conduit", "Overcast", Trait.Conduit, 1, "+40% skill power and −20% skill cooldowns. Each skill costs 5 extra mana."),

        new("Siphon", "+1 HP per kill", Trait.HealthOnKill, 1),
        new("Pulse", "+3 STR", Trait.Strength, 3),
        new("Feast", "+3 mana per kill", Trait.ManaOnKill, 3),
        new("Thirst", "+2 HP per kill", Trait.HealthOnKill, 2),
        new("Offering", "+10% skill power", Trait.SkillPower, 10),
        new("Blood Pact", "+5 STR", Trait.Strength, 5),
        new("Harvest", "Life on hit", Trait.Harvest, 1, "Heal 1 HP for every enemy hit by a basic attack. Lose 3 base damage."),

        new("Wind", "+8% speed", Trait.Speed, 8),
        new("Aim", "+4 DEX", Trait.Dexterity, 4),
        new("Leech", "+1 mana/basic hit", Trait.ManaOnHit, 1),
        new("Fleetfoot", "+12% speed", Trait.Speed, 12),
        new("Mark", "+20% vs bosses", Trait.BossDamage, 20),
        new("Precision", "+6 DEX", Trait.Dexterity, 6),
        new("Pursuit", "Boss hunter", Trait.Pursuit, 1, "+60% damage against guardians. Deal 15% less damage to other enemies.")
    };
}

public sealed class PassiveEffects
{
    private readonly Dictionary<Trait, int> _totals;
    public PassiveEffects(IEnumerable<int> learned)
    {
        _totals = learned.Select(i => Passive.Nodes[i]).GroupBy(p => p.Effect)
            .ToDictionary(group => group.Key, group => group.Sum(p => p.Value));
    }

    public int this[Trait effect] => _totals.GetValueOrDefault(effect);
    public int AttackRate => 100 + this[Trait.AttackRate] + 45 * this[Trait.Frenzy] - 20 * this[Trait.Winter];
    public int SkillPower => 100 + this[Trait.SkillPower] + 40 * this[Trait.Conduit] - 25 * this[Trait.Frenzy];
    public int Cooldown => 100 - this[Trait.Recovery] - 20 * this[Trait.Conduit];

    public Attributes Apply(Attributes stats) => new(stats.Strength + this[Trait.Strength] + 10 * this[Trait.Bastion],
        stats.Dexterity + this[Trait.Dexterity], stats.Intelligence + this[Trait.Intelligence]);

    public int Hit(int damage, bool guardian, bool chilled)
    {
        int bonus = guardian ? this[Trait.BossDamage] + 60 * this[Trait.Pursuit] : -15 * this[Trait.Pursuit];
        if (chilled) bonus += this[Trait.ChillDamage];
        return System.Math.Max(1, damage * (100 + bonus) / 100);
    }
}
