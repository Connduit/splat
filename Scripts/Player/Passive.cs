using System.Collections.Generic;
using System.Linq;

public enum Trait
{
    Damage, Armor, Speed, Strength, Dexterity, Intelligence, AttackRate, ManaRegen,
    HealthOnKill, ManaOnKill, ManaOnHit, SkillPower, Recovery, BossDamage,
    Bastion, Conduit, Pursuit
}

public sealed record Passive(string Name, string Summary, Trait Effect, int Value, string Detail = "")
{
    public const int BranchSize = 9;
    public static readonly string[] Paths = ["Warrior  ·  STR", "Mage  ·  INT", "Ranger  ·  DEX"];
    public bool Keystone => Detail.Length > 0;

    // The three origins form a triangle. Each branch forks and rejoins at its keystone.
    private static readonly int[][] Links =
    [
        [1], [0,2,3], [1,4], [1,5], [2,6], [3,7], [4,8], [5,8], [6,7]
    ];

    public static IEnumerable<int> Neighbors(int index)
    {
        int local = index % BranchSize;
        int start = index - local;
        if (local == 0)
            for (int i = 0; i < Nodes.Count; i += BranchSize)
                if (i != index) yield return i;
        foreach (int next in Links[local]) yield return start + next;
    }

    public static readonly IReadOnlyList<Passive> Nodes = new Passive[]
    {
        new("Vigor", "+3 STR", Trait.Strength, 3),
        new("Stone", "+1 armor", Trait.Armor, 1),
        new("Edge", "+2 damage", Trait.Damage, 2),
        new("Ironheart", "+2 armor", Trait.Armor, 2),
        new("Heavy Hand", "+4 STR", Trait.Strength, 4),
        new("Respite", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Rend", "+3 damage", Trait.Damage, 3),
        new("Fortify", "+6 STR", Trait.Strength, 6),
        new("Bastion", "Bastion", Trait.Bastion, 1, "+5 armor and +10 STR. Lose 25% movement speed."),

        new("Spark", "+3 INT", Trait.Intelligence, 3),
        new("Well", "+2 mana/s", Trait.ManaRegen, 2),
        new("Focus", "+10% skill power", Trait.SkillPower, 10),
        new("Cadence", "−10% cooldown", Trait.Recovery, 10),
        new("Insight", "+6 INT", Trait.Intelligence, 6),
        new("Overflow", "+4 mana/kill", Trait.ManaOnKill, 4),
        new("Overcharge", "+15% skill power", Trait.SkillPower, 15),
        new("Clarity", "+4 INT", Trait.Intelligence, 4),
        new("Conduit", "Conduit", Trait.Conduit, 1, "+40% skill power and −20% skill cooldowns. Each skill costs 5 extra mana."),

        new("Aim", "+3 DEX", Trait.Dexterity, 3),
        new("Wind", "+8% speed", Trait.Speed, 8),
        new("Tempo", "+10% atk rate", Trait.AttackRate, 10),
        new("Fleetfoot", "+12% speed", Trait.Speed, 12),
        new("Precision", "+6 DEX", Trait.Dexterity, 6),
        new("Leech", "+1 mana/hit", Trait.ManaOnHit, 1),
        new("Flurry", "+15% atk rate", Trait.AttackRate, 15),
        new("Mark", "+20% vs boss", Trait.BossDamage, 20),
        new("Pursuit", "Pursuit", Trait.Pursuit, 1, "+60% damage against guardians. Deal 15% less damage to other enemies.")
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
    public int AttackRate => 100 + this[Trait.AttackRate];
    public int SkillPower => 100 + this[Trait.SkillPower] + 40 * this[Trait.Conduit];
    public int Cooldown => 100 - this[Trait.Recovery] - 20 * this[Trait.Conduit];

    public Attributes Apply(Attributes stats) => new(stats.Strength + this[Trait.Strength] + 10 * this[Trait.Bastion],
        stats.Dexterity + this[Trait.Dexterity], stats.Intelligence + this[Trait.Intelligence]);

    public int Hit(int damage, bool guardian)
    {
        int bonus = guardian ? this[Trait.BossDamage] + 60 * this[Trait.Pursuit] : -15 * this[Trait.Pursuit];
        return System.Math.Max(1, damage * (100 + bonus) / 100);
    }
}
