using System.Collections.Generic;
using System.Linq;

internal sealed record Bestiary(string Id,Province Region,EnemyDefinition Enemy)
{
    internal static readonly Bestiary[] All=Catalog().ToArray();
    internal static readonly HashSet<string> Guardians=All.Where(e=>e.Enemy.Rank==EnemyRank.Guardian).Select(e=>e.Id).ToHashSet();
    private static readonly Dictionary<(string,string),string> Index=All.ToDictionary(e=>(e.Region.Id,e.Enemy.Name),e=>e.Id);
    internal static string? Key(Province region,string name)=>Index.GetValueOrDefault((region.Id,name));

    private static IEnumerable<Bestiary> Catalog()
    {
        foreach (var zone in Province.All)
        {
            DungeonDefinition Route(DungeonType type)=>Factions.Bind(DungeonDefinition.Create(new("Base",100,30),type) with {Region=zone});
            var common=Route(DungeonType.Hunt);
            var rival=Route(DungeonType.Expedition);
            var pool=common.Pool;
            Bestiary Entry(string id,EnemyDefinition enemy)=>new("foe/"+zone.Id+"/"+id,zone,enemy);
            yield return Entry("0",pool[EnemyRank.Common]);
            yield return Entry("1",pool[EnemyRank.Runner]);
            for (int i=2;i<9;i++) yield return Entry(i.ToString(),Factions.Unit(pool[EnemyRank.Common],i));
            yield return Entry("captain",pool[EnemyRank.Elite]);
            yield return Entry("ruler",pool[EnemyRank.Guardian]);
            yield return Entry("second",rival.Pool[EnemyRank.Elite]);
            yield return Entry("rival",rival.Pool[EnemyRank.Guardian]);
            yield return Entry("trial",Pinnacle.For(zone.Id).Bind(common).Pool[EnemyRank.Guardian]);
        }
    }
}
