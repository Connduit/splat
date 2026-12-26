using System.Collections.Generic;
using System.Linq;

public enum Trait
{
    Damage, Armor, Speed, Strength, Dexterity, Intelligence, AttackRate, ManaRegen,
    HealthOnKill, ManaOnKill, ManaOnHit, SkillPower, Recovery, BossDamage,
    Bastion, Conduit, Pursuit, AllAttributes,
    Health, Mana, Shield, Fire, Cold, Lightning, Chaos, ChillDamage,
    Pact, Starwell, Whiteout, Frenzy, Nightfall, Overrun, MeleeLeech, EvadeMana, ShieldOnKill, Evasion, SpellDamage, CastRate
}

public sealed record Passive(string Name, string Summary, Trait Effect, int Value, string Detail = "")
{
    public const int BranchSize = 9;
    public static readonly string[] Paths = ["Warrior  ·  STR", "Mage  ·  INT", "Ranger  ·  DEX"];
    public bool Matches(string query)
    {
        string stat = Effect switch
        {
            Trait.Damage => "physical damage",
            Trait.AttackRate => "attack speed",
            Trait.Speed => "movement speed",
            Trait.Shield => "energy shield",
            Trait.Recovery => "cooldown recovery",
            Trait.Fire or Trait.Cold or Trait.Lightning or Trait.Chaos => $"{Effect} resistance",
            _ => Effect.ToString()
        };
        return $"{Name} {Summary} {Detail} {stat}".Contains(query, System.StringComparison.OrdinalIgnoreCase);
    }

    public bool Keystone => Detail.Length > 0;

    // The three origins form a triangle. Each branch forks and rejoins at its keystone.
    private static readonly int[][] Links =
    [
        [1], [0,2,3], [1,4], [1,5], [2,6], [3,7], [4,8], [5,8], [6,7]
    ];

    public const int TravelStart = 3 * BranchSize;
    public const int TravelLength = 3;

    // Each route runs clockwise from one class origin to the next.
    private static readonly int[][] Routes =
    [
        [0, 27, 28, 29, 9],
        [9, 30, 31, 32, 18],
        [18, 33, 34, 35, 0]
    ];

    public const int OuterStart = TravelStart + 3 * TravelLength;
    public const int ClusterSize = 9;
    public static readonly string[] Clusters = ["Bloodstone", "Winter", "Astral", "Storm", "Rime", "Hunter",
        "Dervish", "Wind", "Veil", "Forge", "Titan", "Bulwark"];

    // Ring positions 0..7 run clockwise from north. Position 8 is the reward at the center.
    private static readonly List<int>[] Graph = BuildGraph();

    private static List<int>[] BuildGraph()
    {
        var graph = Enumerable.Range(0, OuterStart + ClusterSize * Clusters.Length).Select(_ => new List<int>()).ToArray();
        void Link(int a, int b)
        {
            graph[a].Add(b);
            graph[b].Add(a);
        }
        for (int i = 0; i < OuterStart; i++)
            foreach (int other in InnerNeighbors(i))
                if (i < other) Link(i, other);

        int Ring(int cluster, int step) => OuterStart + cluster * ClusterSize + step;
        for (int c = 0; c < Clusters.Length; c++)
        {
            for (int i = 0; i < 8; i++) Link(Ring(c,i), Ring(c,(i+1)%8));
            Link(Ring(c,1), Ring(c,8));
            Link(Ring(c,5), Ring(c,8));
            // The wheel exits follow the tangent of the outer circle.
            int direction = (int)System.Math.Round(c * 2.0 / 3) + 1;
            Link(Ring(c, direction % 8), Ring((c+1)%Clusters.Length,(direction+4)%8));
        }

        // Each class forks into three nearby wheels without requiring a keystone.
        Link(6, Ring(9,0));
        Link(6, Ring(10,2));
        Link(7, Ring(10,1));
        Link(7, Ring(11,2));
        Link(15, Ring(1,3));
        Link(15, Ring(2,5));
        Link(16, Ring(2,3));
        Link(16, Ring(3,5));
        Link(24, Ring(5,6));
        Link(24, Ring(6,7));
        Link(25, Ring(6,6));
        Link(25, Ring(7,0));

        // Shared attribute junctions lead to hybrid defenses and utility.
        Link(28, Ring(0,3));
        Link(31, Ring(4,5));
        Link(34, Ring(8,0));
        return graph;
    }

    public static IEnumerable<int> Neighbors(int index) => Graph[index];

    private static IEnumerable<int> InnerNeighbors(int index)
    {
        if (index < TravelStart)
        {
            int local = index % BranchSize;
            foreach (int next in Links[local]) yield return index - local + next;
            if (local != 0) yield break;
        }
        foreach (var route in Routes)
        {
            int step = System.Array.IndexOf(route, index);
            if (step < 0) continue;
            if (step > 0) yield return route[step - 1];
            if (step < route.Length - 1) yield return route[step + 1];
        }
    }

    public static readonly IReadOnlyList<Passive> Nodes = new Passive[]
    {
        new("Vigor", "+3 STR", Trait.Strength, 3),
        new("Stone", "+1 armor", Trait.Armor, 1),
        new("Edge", "+2 phys dmg", Trait.Damage, 2),
        new("Ironheart", "+2 armor", Trait.Armor, 2),
        new("Heavy Hand", "+4 STR", Trait.Strength, 4),
        new("Respite", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Rend", "+3 phys dmg", Trait.Damage, 3),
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
        new("Wind", "+8% move speed", Trait.Speed, 8),
        new("Tempo", "+10% atk speed", Trait.AttackRate, 10),
        new("Fleetfoot", "+12% move speed", Trait.Speed, 12),
        new("Precision", "+6 DEX", Trait.Dexterity, 6),
        new("Leech", "+1 mana/hit", Trait.ManaOnHit, 1),
        new("Flurry", "+15% atk speed", Trait.AttackRate, 15),
        new("Mark", "+20% vs boss", Trait.BossDamage, 20),
        new("Pursuit", "Pursuit", Trait.Pursuit, 1, "+60% damage against guardians. Deal 15% less damage to other enemies."),

        new("Iron Will", "+3 STR", Trait.Strength, 3),
        new("Balance of Will", "+1 all stats", Trait.AllAttributes, 1),
        new("Deep Thought", "+3 INT", Trait.Intelligence, 3),

        new("Foresight", "+3 INT", Trait.Intelligence, 3),
        new("Balance of Mind", "+1 all stats", Trait.AllAttributes, 1),
        new("Quickstep", "+3 DEX", Trait.Dexterity, 3),

        new("Surefoot", "+3 DEX", Trait.Dexterity, 3),
        new("Balance of Body", "+1 all stats", Trait.AllAttributes, 1),
        new("Endurance", "+3 STR", Trait.Strength, 3),

        // Bloodstone
        new("Bloodstone Health", "+6 HP", Trait.Health, 6),
        new("Bloodstone Strength", "+4 STR", Trait.Strength, 4),
        new("Bloodstone Health on kill", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Bloodstone Fire", "+12% fire res", Trait.Fire, 12),
        new("Bloodstone Health", "+6 HP", Trait.Health, 6),
        new("Bloodstone Chaos", "+12% chaos res", Trait.Chaos, 12),
        new("Bloodstone Armor", "+1 armor", Trait.Armor, 1),
        new("Bloodstone Strength", "+4 STR", Trait.Strength, 4),
        new("Red Pact", "Red Pact", Trait.Pact, 1, "+2 health per basic hit. Maximum energy shield is halved."),

        // Winter
        new("Winter Cold", "+12% cold res", Trait.Cold, 12),
        new("Winter Shield", "+5 shield", Trait.Shield, 5),
        new("Winter Spell Damage", "+2 spell dmg", Trait.SpellDamage, 2),
        new("Winter Shatter", "+12% vs chilled", Trait.ChillDamage, 12),
        new("Winter Intelligence", "+4 INT", Trait.Intelligence, 4),
        new("Winter Mana", "+6 mana", Trait.Mana, 6),
        new("Winter Cold", "+12% cold res", Trait.Cold, 12),
        new("Winter Recovery", "−5% cooldown", Trait.Recovery, 5),
        new("Permafrost", "+35% vs chilled", Trait.ChillDamage, 35),

        // Astral
        new("Astral Mana", "+8 mana", Trait.Mana, 8),
        new("Astral Intelligence", "+4 INT", Trait.Intelligence, 4),
        new("Astral Flow", "+2 mana/s", Trait.ManaRegen, 2),
        new("Astral Mana on kill", "+3 MP/kill", Trait.ManaOnKill, 3),
        new("Astral Spell Damage", "+3 spell dmg", Trait.SpellDamage, 3),
        new("Astral Shield", "+5 shield", Trait.Shield, 5),
        new("Astral Mana", "+8 mana", Trait.Mana, 8),
        new("Astral Intelligence", "+4 INT", Trait.Intelligence, 4),
        new("Starwell", "Starwell", Trait.Starwell, 1, "Double maximum mana. Skills cost 25% more mana."),

        // Storm
        new("Storm Lightning", "+12% light. res", Trait.Lightning, 12),
        new("Storm Recovery", "−5% cooldown", Trait.Recovery, 5),
        new("Storm Flow", "+2 mana/s", Trait.ManaRegen, 2),
        new("Storm Spell Damage", "+2 spell dmg", Trait.SpellDamage, 2),
        new("Storm Lightning", "+12% light. res", Trait.Lightning, 12),
        new("Storm Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Storm Casting", "+8% cast speed", Trait.CastRate, 8),
        new("Storm Mana on hit", "+1 MP/hit", Trait.ManaOnHit, 1),
        new("Thunderhead", "−15% cooldown", Trait.Recovery, 15),

        // Rime
        new("Rime Cold", "+12% cold res", Trait.Cold, 12),
        new("Rime Intelligence", "+4 INT", Trait.Intelligence, 4),
        new("Rime Shatter", "+12% vs chilled", Trait.ChillDamage, 12),
        new("Rime Speed", "+5% move speed", Trait.Speed, 5),
        new("Rime Hunt", "+10% vs boss", Trait.BossDamage, 10),
        new("Rime Mana on hit", "+1 MP/hit", Trait.ManaOnHit, 1),
        new("Rime Shatter", "+12% vs chilled", Trait.ChillDamage, 12),
        new("Rime Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Whiteout", "Whiteout", Trait.Whiteout, 1, "Basic hits chill enemies. Basic attack rate drops by 20%."),

        // Hunter
        new("Hunter Tempo", "+6% atk speed", Trait.AttackRate, 6),
        new("Hunter Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Hunter Evasion", "+40 evasion", Trait.Evasion, 40),
        new("Hunter Hunt", "+10% vs boss", Trait.BossDamage, 10),
        new("Hunter Damage", "+2 phys dmg", Trait.Damage, 2),
        new("Hunter Mana on kill", "+3 MP/kill", Trait.ManaOnKill, 3),
        new("Hunter Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Hunter Tempo", "+6% atk speed", Trait.AttackRate, 6),
        new("Deadeye", "+35% vs boss", Trait.BossDamage, 35),

        // Dervish
        new("Dervish Tempo", "+6% atk speed", Trait.AttackRate, 6),
        new("Dervish Mana on hit", "+1 MP/hit", Trait.ManaOnHit, 1),
        new("Dervish Damage", "+2 phys dmg", Trait.Damage, 2),
        new("Dervish Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Dervish Speed", "+5% move speed", Trait.Speed, 5),
        new("Dervish Health on kill", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Dervish Tempo", "+6% atk speed", Trait.AttackRate, 6),
        new("Dervish Lightning", "+12% light. res", Trait.Lightning, 12),
        new("Frenzy", "Frenzy", Trait.Frenzy, 1, "+50% basic attack rate. Lose 30% skill power."),

        // Wind
        new("Wind Speed", "+5% move speed", Trait.Speed, 5),
        new("Wind Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Wind Evasion", "+60 evasion", Trait.Evasion, 60),
        new("Wind Recovery", "−5% cooldown", Trait.Recovery, 5),
        new("Wind Speed", "+5% move speed", Trait.Speed, 5),
        new("Wind Lightning", "+12% light. res", Trait.Lightning, 12),
        new("Wind Dodge", "+60 evasion", Trait.Evasion, 60),
        new("Wind Dexterity", "+4 DEX", Trait.Dexterity, 4),
        new("Tailwind", "+18% move speed", Trait.Speed, 18),

        // Veil
        new("Veil Fire", "+12% fire res", Trait.Fire, 12),
        new("Veil Cold", "+12% cold res", Trait.Cold, 12),
        new("Veil Lightning", "+12% light. res", Trait.Lightning, 12),
        new("Veil Chaos", "+12% chaos res", Trait.Chaos, 12),
        new("Veil Balance", "+2 all stats", Trait.AllAttributes, 2),
        new("Veil Fire", "+12% fire res", Trait.Fire, 12),
        new("Veil Cold", "+12% cold res", Trait.Cold, 12),
        new("Veil Chaos", "+12% chaos res", Trait.Chaos, 12),
        new("Nightfall", "Nightfall", Trait.Nightfall, 1, "+30% to all four resistances. Armor becomes zero."),

        // Forge
        new("Forge Armor", "+1 armor", Trait.Armor, 1),
        new("Forge Strength", "+4 STR", Trait.Strength, 4),
        new("Forge Health", "+6 HP", Trait.Health, 6),
        new("Forge Fire", "+12% fire res", Trait.Fire, 12),
        new("Forge Armor", "+1 armor", Trait.Armor, 1),
        new("Forge Health on kill", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Forge Strength", "+4 STR", Trait.Strength, 4),
        new("Forge Chaos", "+12% chaos res", Trait.Chaos, 12),
        new("Tempered", "+3 armor", Trait.Armor, 3),

        // Titan
        new("Titan Strength", "+4 STR", Trait.Strength, 4),
        new("Titan Damage", "+2 phys dmg", Trait.Damage, 2),
        new("Titan Hunt", "+10% vs boss", Trait.BossDamage, 10),
        new("Titan Health on kill", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Titan Damage", "+2 phys dmg", Trait.Damage, 2),
        new("Titan Health", "+6 HP", Trait.Health, 6),
        new("Titan Tempo", "+6% atk speed", Trait.AttackRate, 6),
        new("Titan Strength", "+4 STR", Trait.Strength, 4),
        new("Overrun", "Overrun", Trait.Overrun, 1, "+60% damage against enemies below half life. Lose 15% against others."),

        // Bulwark
        new("Bulwark Health", "+6 HP", Trait.Health, 6),
        new("Bulwark Armor", "+1 armor", Trait.Armor, 1),
        new("Bulwark Fire", "+12% fire res", Trait.Fire, 12),
        new("Bulwark Strength", "+4 STR", Trait.Strength, 4),
        new("Bulwark Health", "+6 HP", Trait.Health, 6),
        new("Bulwark Shield", "+5 shield", Trait.Shield, 5),
        new("Bulwark Health on kill", "+2 HP/kill", Trait.HealthOnKill, 2),
        new("Bulwark Chaos", "+12% chaos res", Trait.Chaos, 12),
        new("Stronghold", "+25 HP", Trait.Health, 25),
    };
}

// Each class has three independent roots. Each root splits into two two-node paths.
public static class ClassPassives
{
    public const int PathSize = 5;
    public const int PointInterval = 5;
    public static int Path(int index) => (index - Start) / PathSize;
    public static int Start => Passive.Nodes.Count;
    public static int RequiredWave(int index) => index < Start ? 0 : ((index - Start) % PathSize) switch
    {
        0 => PointInterval, 1 or 2 => 2 * PointInterval, _ => 3 * PointInterval
    };

    public static IEnumerable<int> Neighbors(int index)
    {
        if (index < Start) return Passive.Neighbors(index);
        return ((index - Start) % PathSize) switch
        {
            0 => [index + 1, index + 2],
            1 => [index - 1, index + 2],
            2 => [index - 2, index + 2],
            _ => [index - 2]
        };
    }

    public static IReadOnlyList<Passive> For(Archetype role) => role switch
    {
        Archetype.Warrior => Warrior,
        Archetype.Ranger => Ranger,
        Archetype.Mage => Mage,
        _ => throw new System.ArgumentOutOfRangeException(nameof(role))
    };

    private static readonly Passive[] Warrior =
    [
        new("Juggernaut", "+5 STR", Trait.Strength, 5),
        new("Steel Skin", "+2 armor", Trait.Armor, 2),
        new("Endurance", "+10 life", Trait.Health, 10),
        new("Iron Wall", "+4 armor", Trait.Armor, 4),
        new("Last Stand", "+25 life", Trait.Health, 25),

        new("Berserker", "+2 phys dmg", Trait.Damage, 2),
        new("Frenzied Blows", "+12% attack speed", Trait.AttackRate, 12),
        new("Bloodlust", "+3 life per kill", Trait.HealthOnKill, 3),
        new("Skullsplitter", "+5 phys dmg", Trait.Damage, 5),
        new("Blood Price", "+1 life per melee hit", Trait.MeleeLeech, 1),

        new("Warlord", "+6% skill power", Trait.SkillPower, 6),
        new("Siege", "+15% boss damage", Trait.BossDamage, 15),
        new("War Cry", "+3 mana per kill", Trait.ManaOnKill, 3),
        new("Kingslayer", "+30% boss damage", Trait.BossDamage, 30),
        new("Battle Rhythm", "−15% cooldown", Trait.Recovery, 15)
    ];

    private static readonly Passive[] Ranger =
    [
        new("Scout", "+5 DEX", Trait.Dexterity, 5),
        new("Footwork", "+40 evasion", Trait.Evasion, 40),
        new("Trailblazer", "+10% move speed", Trait.Speed, 10),
        new("Sidestep", "+8 mana per evade", Trait.EvadeMana, 8),
        new("Windrunner", "+100 evasion", Trait.Evasion, 100),

        new("Marksman", "+2 phys dmg", Trait.Damage, 2),
        new("Quick Draw", "+15% attack speed", Trait.AttackRate, 15),
        new("Quarry", "+15% boss damage", Trait.BossDamage, 15),
        new("Volley", "+25% attack speed", Trait.AttackRate, 25),
        new("Deadeye", "+35% boss damage", Trait.BossDamage, 35),

        new("Skirmisher", "+8% skill power", Trait.SkillPower, 8),
        new("Momentum", "+2 mana per hit", Trait.ManaOnHit, 2),
        new("Quickstep", "−8% cooldown", Trait.Recovery, 8),
        new("Second Wind", "+5 life per kill", Trait.HealthOnKill, 5),
        new("Ambuscade", "+18% skill power", Trait.SkillPower, 18)
    ];

    private static readonly Passive[] Mage =
    [
        new("Arcanist", "+5 INT", Trait.Intelligence, 5),
        new("Deep Well", "+12 mana", Trait.Mana, 12),
        new("Meditation", "+2 mana per sec", Trait.ManaRegen, 2),
        new("Arcane Surge", "+20% skill power", Trait.SkillPower, 20),
        new("Spellweaver", "−15% cooldown", Trait.Recovery, 15),

        new("Frostbinder", "+10% vs chilled", Trait.ChillDamage, 10),
        new("Ice Mantle", "+15% cold res", Trait.Cold, 15),
        new("Brittle", "+15% vs chilled", Trait.ChillDamage, 15),
        new("Glacier", "+20 shield", Trait.Shield, 20),
        new("Deep Freeze", "+30% vs chilled", Trait.ChillDamage, 30),

        new("Wardsmith", "+8 shield", Trait.Shield, 8),
        new("Runic Shell", "+12 shield", Trait.Shield, 12),
        new("Null Field", "+12% chaos res", Trait.Chaos, 12),
        new("Soul Ward", "+4 shield per kill", Trait.ShieldOnKill, 4),
        new("Spellguard", "+25% chaos res", Trait.Chaos, 25)
    ];
}

public sealed class PassiveEffects
{
    private readonly Dictionary<Trait, int> _totals;
    public PassiveEffects(IEnumerable<int> learned, Archetype role = Archetype.Warrior)
    {
        _totals = learned.Select(i => i < ClassPassives.Start ? Passive.Nodes[i] : ClassPassives.For(role)[i - ClassPassives.Start]).GroupBy(p => p.Effect)
            .ToDictionary(group => group.Key, group => group.Sum(p => p.Value));
    }

    public int this[Trait effect] => _totals.GetValueOrDefault(effect);
    public int BasicSpeedBonus => 50 * this[Trait.Frenzy] - 20 * this[Trait.Whiteout];
    public int AttackRate => 100 + this[Trait.AttackRate] + BasicSpeedBonus;
    public int SkillPower => 100 + this[Trait.SkillPower] - 30 * this[Trait.Frenzy] + 40 * this[Trait.Conduit];
    public int Cooldown => 100 - this[Trait.Recovery] - 20 * this[Trait.Conduit];

    public Attributes Apply(Attributes stats)
    {
        int all = this[Trait.AllAttributes];
        return new(stats.Strength + this[Trait.Strength] + 10 * this[Trait.Bastion] + all,
            stats.Dexterity + this[Trait.Dexterity] + all, stats.Intelligence + this[Trait.Intelligence] + all);
    }

    public int MaxHealth(Attributes stats) => stats.MaxHealth + this[Trait.Health];
    public int MaxMana(Attributes stats) => (stats.MaxMana + this[Trait.Mana]) * (1 + this[Trait.Starwell]);
    public int ShieldTenths(Attributes stats, int gear = 0) =>
        (20 + gear + this[Trait.Shield]) * (100 + stats.ShieldPercent) / 10 / (1 + this[Trait.Pact]);

    public int Hit(int damage, bool guardian, bool chilled = false, bool wounded = false)
    {
        int bonus = guardian ? this[Trait.BossDamage] + 60 * this[Trait.Pursuit] : -15 * this[Trait.Pursuit];
        if (chilled) bonus += this[Trait.ChillDamage];
        bonus += (wounded ? 60 : -15) * this[Trait.Overrun];
        return System.Math.Max(1, damage * (100 + bonus) / 100);
    }
}
