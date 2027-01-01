using Godot;
using System;
using System.Collections.Generic;

// Run the real arena at a fixed 60 Hz. Report physics cost separately from rendering.
public partial class CrowdTest : Node
{
    private int _tick;
    private double _total, _ai;
    private float _initial;
    private readonly List<long> _near = new();

    private readonly bool _mixed = Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--mixed");
    private readonly bool _expansion = Array.Exists(OS.GetCmdlineUserArgs(), arg => arg == "--expansion");
    private long _allocated;
    private int _frames;
    private ulong _startUsec;
    private int _shots, _fields, _statuses;

    public override void _Process(double delta)
    {
        _frames++;

    }

    private void Stress(EnemyArena arena, Player player)
    {
        var sim = arena.Simulation;
        int count = (_tick / 360) switch { 0 => 200, 1 => 500, _ => 1000 };
        int tick = _tick % 360;
        if (tick == 0)
        {
            arena.Combat.Clear();
            arena.Skills.Clear();
            if (_expansion)
            {
                var bar=arena.Skills.Slots;
                int m=0, a=bar.ManualCount;
                foreach (var skill in SkillCatalog.All)
                    if (skill.Id is "arcane-barrage" or "blizzard" or "raise-wraith" or "lightning-orb" or "thunderstorm")
                        Check(bar.Equip(skill.Activation==Activation.Manual ? m++ : a++,skill),"stress loadout");
                Check(m==2 && a==bar.ManualCount+3,"expansion roster");
            }
            arena.Loot.Clear();
            sim.Clear();
            if (Array.Exists(OS.GetCmdlineUserArgs(),arg=>arg=="--tier20"))
            {
                sim.Challenge=new Contract("depths",DungeonType.Survival,20,97) { Mods=["rush","armor","force","arcane","elites"] };
                for (int i=0;i<6;i++) arena.Spawner.Spawn(Factions.Modify(arena.Hollow with {
                    Rank=EnemyRank.Elite,Role=Role.Heavy,AttackRange=75,MaxHealth=20000 },i),player.Position,count/60);
            }
            var common = arena.Hollow with { MaxHealth = 20000 };
            int specialists = count / 50;
            foreach (var role in new[] { Role.Mage, Role.Archer, Role.Heavy })
                arena.Spawner.Spawn(EnemyTactics.Specialist(common, role), player.Position, specialists);
            arena.Spawner.Spawn(new EncounterDirector(42, common).Guardian, player.Position, 1);
            arena.Spawner.Spawn(common, player.Position, count - sim.Count);
            Check(sim.Count == count, "mixed spawn");
            var items = new ItemGenerator(45);
            foreach (var enemy in sim.Active)
            {
                arena.Skills.Statuses.Apply(enemy.Id, new(StatusDefinition.Poison, player.Body.Attack(DamageType.Poison), 7));
                if (enemy.Id % 2 == 0) arena.Loot.Place(items.Generate(10)!, enemy.Position);
            }
        }
        player.Body.Restore();
        if (tick % 60 == 0)
        {
            arena.Skills.Mana.Recover(100);
            arena.Skills.TryCast(0, player.Position, Vector2.Up);
            arena.Skills.TryCast(1, player.Position, Vector2.Up);
            for (int i = 0; i < 96; i++)
                arena.Combat.Launch(player.Position, Vector2.FromAngle(i * Mathf.Tau / 96),
                    new(DamageType.Fire, 600, 350, 2, 0), player.Body.Attack(DamageType.Fire));
        }
        if (tick == 60)
        {
            _allocated = GC.GetAllocatedBytesForCurrentThread();
            _frames = _shots = _fields = _statuses = 0;
            _total = 0;
            // Fixed FPS supplies a synthetic delta even on a slow renderer.
            _startUsec = Time.GetTicksUsec();
        }
        if (tick >= 60)
        {
            _total += arena.SimulationMs;
            _shots = Math.Max(_shots, arena.Combat.Shots.Count);
            _fields = Math.Max(_fields, arena.Skills.Fields.Count);
            _statuses = Math.Max(_statuses, arena.Skills.Statuses.Count);
        }
        if (tick == 359)
        {
            if (_expansion) Check(_fields>0 && arena.Skills.Allies.Count>0,"mixed fields and summons");
            long bytes = GC.GetAllocatedBytesForCurrentThread() - _allocated;
            GD.Print($"Mixed {count} foes, {arena.Loot.Drops.Length} items, peaks {_shots} shots {_fields} fields {_statuses} statuses, " +
                $"sim {_total / 300:F2} ms, wall {(Time.GetTicksUsec()-_startUsec)/1000.0/Math.Max(1,_frames):F2} ms/frame, last draw calls {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}, heap {GC.GetTotalMemory(false) / 1048576f:F1} MiB, {bytes / 300} B/tick");
        }
        if (++_tick == 1080) GetTree().Quit();
    }

    private static void PillarPursuit()
    {
        var bounds=new CryptBounds(16);
        bounds.AddPillar(default);
        bounds.AddPillar(new(0,160));
        var sim=new EnemySimulation(1,bounds);
        foreach (var start in new Vector2[]{new(0,-140),new(190,0),new(-190,95),new(0,-240)})
        {
            var goal=start.Y==-240 ? new Vector2(0,270) : -start;
            sim.Clear();
            Check(sim.TrySpawn(new("Pursuer",110,100),start,goal),"pillar spawn");
            for (int i=0;i<480;i++)
            {
                sim.Step(goal,1f/60);
                Check(bounds.Contains(sim.Active[0].Position),"pillar collision");
            }
            Check(sim.Active[0].Position.DistanceTo(goal)<40,"pillar detour "+start+" at "+sim.Active[0].Position);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var crypt = GetNode<Crypt>("Crypt");
        var arena = crypt.GetNode<EnemyArena>("Enemies");
        var player = crypt.GetNode<Player>("Player").Position;
        var sim = arena.Simulation;
        try
        {
            if (_mixed)
            {
                Stress(arena, crypt.GetNode<Player>("Player"));
                return;
            }
            float distance = 0;
            foreach (var enemy in sim.Active)
            {
                Check(crypt.Bounds.Contains(enemy.Position), "escaped geometry");
                distance += enemy.Position.DistanceTo(player);
            }

            if (_tick == 0)
            {
                PillarPursuit();
                arena.Skills.Automatic = false; // Keep the movement benchmark population constant.
                Check(arena.Spawner.Spawn(arena.Hollow, player, 1000) == 1000, "population");
                Check(arena.Spawner.Spawn(arena.Hollow, player, 1) == 0, "cap");
            }
            if (_tick == 1) _initial = distance;
            if (_tick > 120)
            {
                _total += arena.SimulationMs;
                _ai += sim.AiMilliseconds;
            }
            if (++_tick <= 600) return;

            Check(distance < _initial * .8f, "pursuit");
            int close = 0;
            foreach (var enemy in sim.Active)
            {
                sim.QueryRadius(enemy.Position, 14, _near);
                Check(_near.Contains(enemy.Id), "missing self");
                if (_near.Count > 1) close++;
            }
            GD.Print($"1000 enemies, 480 tick mean {_total / 480:F3} ms including AI {_ai / 480:F3} ms, " +
                $"mean distance {_initial / 1000:F1} -> {distance / 1000:F1}, {close} with neighbor inside 14");
            Check(close < 100, "crowd compression");
            var first = sim.Active[0];
            var last = sim.Active[^1];
            Check(sim.Despawn(first.Id) && !sim.TryGet(first.Id, out _), "despawn");
            Check(sim.TryGet(last.Id, out var moved) && moved.Position == last.Position, "stable ID");
            sim.QueryRadius(new(-64, 96), 160, _near);
            foreach (var enemy in sim.Active)
                Check(_near.Contains(enemy.Id) == (enemy.Position.DistanceSquaredTo(new(-64, 96)) <= 160 * 160), "radius");
            sim.Clear();
            Check(sim.Count == 0 && !sim.TryGet(last.Id, out _), "clear");
            GD.Print("PASS crowd");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
    }
}
