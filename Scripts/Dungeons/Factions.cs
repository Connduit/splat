using System.Collections.Generic;

public static class Factions
{
    public static DungeonDefinition Bind(DungeonDefinition route)
    {
        var region = route.Region;
        var pool = new Dictionary<EnemyRank, EnemyDefinition>(route.Pool);
        var woods = region == Province.Woods;
        var kiln = region == Province.Depths;
        var basic = pool[EnemyRank.Common];
        pool[EnemyRank.Common] = basic with
        {
            Faction = region,
            Name = woods ? "Briar wolf" : kiln ? "Stoker" : "Hollow",
            Speed = basic.Speed * (woods ? 1.15f : kiln ? .84f : 1),
            AttackRange = kiln ? 54 : 38
        };
        pool[EnemyRank.Runner] = Runner(pool[EnemyRank.Runner], region);
        var captain = pool[EnemyRank.Elite];
        pool[EnemyRank.Elite] = captain with
        {
            Name = region.Captain,
            Faction = region,
            AttackRange = 390,
            Preferred = woods ? 185 : 0,
            Boss = new(new(1, 1, 1, 6, 2), new(1, 3, 0, woods ? Pattern.Fan : kiln ? Pattern.Mortar : Pattern.Slam),
                new(.5f, 2, woods ? 2 : 0, kiln ? Pattern.Slam : Pattern.Bolt, woods ? Pattern.Fan : Pattern.Mortar))
        };
        var ruler = Ruler(pool[EnemyRank.Guardian], region);
        if (route.Type == DungeonType.Hunt)
            ruler = ruler with { Boss = ruler.Boss! with { Reward = BossPlan.King.Reward with { LevelBonus = 5, Categories = region.Focus } } };
        pool[EnemyRank.Guardian] = ruler;
        return route with
        {
            Pool = pool.AsReadOnly(),
            Environment = region.Id,
            Goals = woods && route.Type == DungeonType.Hunt ? [Goal.ClearCombat, Goal.DefeatElite, Goal.ClearFinal] : route.Goals
        };
    }

    public static EnemyDefinition Runner(EnemyDefinition unit, Province? region) => unit with
    {
        Faction = region,
        Name = region == Province.Woods ? "Adder" : region == Province.Depths ? "Spark" : "Scout",
        AttackRate = region == Province.Woods ? 1.6f : 1,
        AttackRange = region == Province.Depths ? 62 : 38
    };

    public static EnemyDefinition Ruler(EnemyDefinition unit, Province region)
    {
        var plan = unit.Boss!;
        if (region == Province.Woods)
            plan = new(plan.Reward, new(1, 3, 2, Pattern.Fan, Pattern.Bolt),
                new(.7f, 2.6f, 2, Pattern.Mortar, Pattern.Fan), new(.35f, 2, 2, Pattern.Fan, Pattern.Mortar, Pattern.Bolt));
        if (region == Province.Depths)
            plan = new(plan.Reward, new(1, 3.5f, 0, Pattern.Mortar, Pattern.Slam),
                new(.6f, 2.8f, 0, Pattern.Slam, Pattern.Fan), new(.25f, 2.3f, 2, Pattern.Mortar, Pattern.Slam));
        return unit with { Name = region.Sovereign, Faction = region, Boss = plan, Preferred = region == Province.Woods ? 190 : 0 };
    }

    public static EnemyDefinition Modify(EnemyDefinition elite, int roll) => roll switch
    {
        0 => elite with { Name = "Swift", Speed = elite.Speed * 1.6f },
        1 => elite with { Name = "Bombardier", Role = Role.Mage, AttackRange = 390, Preferred = 210 },
        2 => elite with { Name = "Volley", Role = Role.Archer, AttackRange = 420, Preferred = 240 },
        3 => elite with { Name = "Frenzied", AttackRate = .85f },
        4 => elite with { Name = "Quaking", AttackRange = 120 },
        _ => elite with { Name = "Juggernaut", MaxHealth = elite.MaxHealth * 2, Speed = elite.Speed * .7f }
    };
}
