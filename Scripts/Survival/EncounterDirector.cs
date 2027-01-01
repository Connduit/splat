using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public sealed record Phase(string Name, int Start, int Limit, float Interval, int Batch,
    float Health, float Damage, int RunnerPercent, int EliteInterval);

public sealed class EncounterDirector
{
    public static readonly IReadOnlyList<Phase> CryptPhases = Array.AsReadOnly(new Phase[]
    {
        new("Awakening", 0, 65, 2, 6, 1, 1, 0, 0),
        new("Pursuit", 90, 140, 1.5f, 8, 1.1f, 1, 20, 35),
        new("Flood", 210, 260, 1.2f, 11, 1.3f, 1.2f, 30, 24),
        new("Siege", 360, 480, 1, 15, 1.5f, 1.4f, 35, 16),
        new("Last stand", 480, 700, .85f, 18, 1.7f, 1.6f, 40, 12),
        new("Last bell", 540, 760, 1.4f, 10, 1.7f, 1.6f, 25, 24)
    });

    public static readonly IReadOnlyList<Phase> ShortPhases = Array.AsReadOnly(new Phase[]
    {
        new("Awakening", 0, 45, 2, 5, .8f, .8f, 0, 0),
        new("Pursuit", 90, 90, 1.8f, 6, .9f, .8f, 10, 50),
        new("Flood", 180, 130, 1.6f, 7, 1, .9f, 15, 40),
        new("Last bell", 240, 150, 2, 5, 1, 1, 10, 45)
    });

    private readonly Random _random;
    private IReadOnlyList<Phase> _phases;
    internal void Apply(Province region,Contract? plan)
    {
        var phases=_phases.Select(region.ScalePhase);
        _phases=(plan==null ? phases : phases.Select(plan.Tune)).ToArray();
    }
    private readonly EnemyDefinition _base;
    private double _nextWave, _nextElite;
    public int Index { get; private set; }
    public Phase Current => _phases[Index];
    public double Elapsed { get; private set; }
    public int Duration { get; }
    internal DungeonType Format { get; set; }
    public bool FinalPhase => Index == _phases.Count - 1;
    public long GuardianId { get; private set; }
    public bool Slain { get; private set; }
    public bool Won => Elapsed >= Duration && (Format == DungeonType.Delve || Slain);
    public EnemyDefinition Guardian { get; internal set; } = new("Hollow King", 76, 1800, 20, 420, 1, 150, EnemyRank.Guardian, Boss: BossPlan.King);

    public EncounterDirector(int seed, EnemyDefinition common, IReadOnlyList<Phase>? phases = null, int duration = 600)
    {
        _base = common;
        _random = new(seed);
        _phases = phases ?? CryptPhases;
        Duration = duration;
    }

    public void Skip() => Elapsed = FinalPhase ? Math.Max(Elapsed, Duration) : _phases[Index + 1].Start;

    public void Killed(long id)
    {
        if (id == GuardianId) Slain = true;
    }

    public void Step(float delta, EnemySimulation sim, EnemySpawner spawner, Vector2 player)
    {
        Elapsed += delta;
        while (!FinalPhase && Elapsed >= _phases[Index + 1].Start)
        {
            Index++;
            _nextWave = _nextElite = Elapsed;
        }
        if (Format == DungeonType.Delve && Elapsed >= Duration)
        {
            Elapsed = Duration;
            // Also block reinforcements and revivals from enemies still fighting.
            sim.SpawnsClosed = true;
            return;
        }
        var phase = Current;
        int limit = Math.Min(sim.Capacity, phase.Limit);
        if (FinalPhase && !Slain && !sim.TryGet(GuardianId, out _))
        {
            // A full debug wave must never make the objective impossible.
            if (sim.Count >= limit) sim.Despawn(sim.Active[^1].Id);
            if (spawner.Spawn(Guardian, player, 1) == 1) GuardianId = sim.Active[^1].Id;
            else return;
        }
        if (Elapsed >= Duration || sim.Count >= limit || Elapsed < _nextWave) return;
        _nextWave = Elapsed + phase.Interval;
        var common = _base with
        {
            MaxHealth = (int)Math.Round(_base.MaxHealth * phase.Health),
            Damage = (int)Math.Round(_base.Damage * phase.Damage)
        };
        int budget = Math.Min(phase.Batch, limit - sim.Count);
        if (phase.EliteInterval > 0 && Elapsed >= _nextElite)
        {
            var elite = common with { Name = "Knight", MaxHealth = common.MaxHealth * 5,
                Damage = common.Damage * 2, Experience = 30, Role = Role.Heavy, AttackRange = 75, AttackRate = .5f, Rank = EnemyRank.Elite };
            var champion=sim.Challenge?.Tier>=6 && _random.Next(4)==0 ? Factions.Banner(elite) :
                Factions.Modify(elite,_random.Next(Factions.Rolls),sim.Challenge?.Tier ?? 0);
            if (spawner.Spawn(champion, player, 1) > 0)
            {
                budget--;
                _nextElite = Elapsed + phase.EliteInterval;
            }
        }
        if (budget > 0 && (Index > 0 && !FinalPhase || Format==DungeonType.Delve && !FinalPhase && Elapsed>=10))
        {
            int squad = _random.Next(Index==1 ? 3 : 6);
            budget -= spawner.Spawn(Factions.Member(common,squad,0),player,1);
            if ((Index>1 || Format is DungeonType.Delve or DungeonType.Siege) && budget>=4 && sim.Count<160)
                budget -= spawner.Spawn(Factions.Member(common,squad,1),player,1);
        }
        int runners = 0;
        for (int i = 0; i < budget; i++)
            if (_random.Next(100) < phase.RunnerPercent) runners++;
        spawner.Spawn(common, player, budget - runners);
        if (runners > 0)
            spawner.Spawn(Factions.Runner(common with { Name = "Runner", Speed = common.Speed * 1.55f,
                Experience = 8, Rank = EnemyRank.Runner },common.Faction), player, runners);
    }
}
