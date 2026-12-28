using System.Collections.Generic;
using System.Linq;
using Godot;

public sealed record Pinnacle(string Id, string Name, string Arena, string Beacon, string Prize, BossPhase[] Phases)
{
    public static readonly Pinnacle Hollow = new("eternal", "Eternal Hollow", "Court of souls", "Soul lantern", "echo", [
        new(1,3,2,Pattern.Fan,Pattern.Mortar),
        new(.68f,2.6f,2,Pattern.Mortar,Pattern.Bolt),
        new(.34f,2.25f,2,Pattern.Fan,Pattern.Mortar,Pattern.Slam)]);
    public static readonly Pinnacle Ash = new("sovereign", "Ashen Sovereign", "Caldera", "Kiln heart", "heart", [
        new(1,3.6f,0,Pattern.Slam,Pattern.Mortar),
        new(.65f,3,0,Pattern.Mortar,Pattern.Fan),
        new(.3f,2.7f,2,Pattern.Slam,Pattern.Mortar)]);

    public DungeonDefinition Bind(DungeonDefinition route)
    {
        var pool = new Dictionary<EnemyRank, EnemyDefinition>(route.Pool);
        pool[EnemyRank.Guardian] = pool[EnemyRank.Guardian] with
        {
            Name = Name,
            MaxHealth = 1250,
            Preferred = this == Hollow ? 160 : 0,
            Boss = new(new(1, 1, 1, 35, 6, Weights: [0, 0, 0, 450, 475, 75]), Phases)
        };
        var layout = route.Layout!;
        var arena = layout.Templates.First(t => t.Kind == RoomKind.Final) with
        {
            Tag = Arena,
            HalfSize = new(6, 4),
            Obstacles = this == Ash ? [new(-3, -1), new(3, 1)] : [new(-2, 2), new(2, -2)]
        };
        return route with
        {
            Name = Name,
            Pool = pool.AsReadOnly(),
            Layout = layout with
            {
                Templates = layout.Templates.Where(t => t.Kind != RoomKind.Final).Append(arena).ToArray()
            }
        };
    }

    public void Telegraph(List<Warning> warnings, Enemy enemy, Vector2 target)
    {
        if (this == Hollow)
        {
            // A delayed curse covers the last known escape lane.
            var dir = enemy.Position.DirectionTo(target).Orthogonal();
            for (int i = -1; i <= 1; i++)
            {
                float delay = 1.4f + .28f * (i + 1);
                warnings.Add(new(enemy.Id, Pattern.Mortar, enemy.Position, target + dir * i * 98, 55, delay, delay));
            }
        }
        else
        {
            // Staggered spokes leave widening gaps between impacts.
            int count = 4 + enemy.Phase;
            for (int ring = 1; ring <= enemy.Phase + 1; ring++)
                for (int i = 0; i < count; i++)
                {
                    var p = enemy.Position + Vector2.FromAngle(Mathf.Tau * i / count + enemy.Turn * .6f) * ring * 95;
                    float delay = 1 + ring * .45f;
                    warnings.Add(new(enemy.Id, Pattern.Mortar, enemy.Position, p, 42, delay, delay));
                }
        }
    }
}
