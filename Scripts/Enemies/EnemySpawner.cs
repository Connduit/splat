using Godot;
using System;

public sealed class EnemySpawner(EnemySimulation simulation)
{
    private Random _random = new(42);
    private float _elapsed;
    public void Seed(int seed) => _random = new(seed);

    public Vector2[] AssaultRoutes { get; set; }=[];
    public bool Continuous { get; set; }
    public float Interval { get; set; } = 1;
    public int Batch { get; set; } = 10;
    public float MinimumDistance { get; set; } = 220;
    public float MaximumDistance { get; set; } = 950;

    public void Update(EnemyDefinition type, Vector2 player, float delta)
    {
        if (!Continuous) return;
        _elapsed += delta;
        if (_elapsed < Interval) return;
        _elapsed = 0;
        Spawn(type, player, Batch);
    }

    public int Spawn(EnemyDefinition type, Vector2 player, int count)
    {
        int added = 0;
        int wanted = Math.Min(count, simulation.Capacity - simulation.Count);
        for (int attempt = 0; attempt < wanted * 50 && added < wanted; attempt++)
        {
            var direction = Vector2.FromAngle(_random.NextSingle() * Mathf.Tau);
            float distance = Mathf.Lerp(MinimumDistance, MaximumDistance, _random.NextSingle());
            var point=player+direction*distance;
            if (AssaultRoutes.Length>0)
            {
                point=AssaultRoutes[_random.Next(AssaultRoutes.Length)]+direction*(distance*.13f);
                if (point.DistanceSquaredTo(player)<MinimumDistance*MinimumDistance) continue;
            }
            if (simulation.TrySpawn(type,point,player)) added++;
        }
        return added;
    }
}
