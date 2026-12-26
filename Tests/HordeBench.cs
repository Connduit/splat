using Godot;
using Expedition;
using System;
using System.Diagnostics;

public partial class HordeBench : Node
{
    private static Battle Create(int count, bool grid)
    {
        var battle = new Battle(new(73, Route.Vigil), new()) { UseGrid = grid };
        var rng = new Random(73);
        battle.Enemies.Clear();
        while (battle.Enemies.Count < count)
        {
            var p = new Vector2(rng.Next(-950, 951), rng.Next(-510, 511));
            if (battle.Map.Clear(p)) battle.Enemies.Add(new(p, Kind.Shade, 100000));
        }
        return battle;
    }

    private static Vector2 Step(Battle battle, int i)
    {
        var player = Vector2.Right.Rotated(i * .022f) * 96;
        battle.Tick(1f / 60, player, Vector2.Right.Rotated(i * .03f), true);
        battle.Life.SetCurrent(battle.Life.Maximum);
        return player;
    }

    public override async void _Ready()
    {
        bool render = DisplayServer.GetName() != "headless";
        foreach (bool grid in render ? new[] { true } : new[] { false, true })
            foreach (int count in new[] { 200, 500, 1000 })
            {
                var battle = Create(count, grid);
                Node2D? world = null;
                Walker? walker = null;
                if (render)
                {
                    world = new Node2D { YSortEnabled = true };
                    AddChild(world);
                    Courtyard.Populate(world, false, battle.Map.Pillars);
                    walker = GD.Load<PackedScene>("res://Scenes/Player/Walker.tscn").Instantiate<Walker>();
                    world.AddChild(walker);
                    walker.GetNode<Camera2D>("Camera2D").MakeCurrent();
                    world.AddChild(new FieldView { Fight = battle, ZIndex = 2 });
                }
                double[] times = new double[180];
                long start = 0;
                for (int i = -24; i < times.Length; i++)
                {
                    if (i == 0) start = GC.GetAllocatedBytesForCurrentThread();
                    var t = Stopwatch.GetTimestamp();
                    var p = Step(battle, i);
                    if (walker != null)
                    {
                        walker.Position = p;
                        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    }
                    if (i >= 0) times[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                }
                long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
                Array.Sort(times);
                GD.Print($"grid={grid} {count}  p50 {times[89]:F3} p95 {times[170]:F3} p99 {times[178]:F3} ms  {bytes / 180} B/tick  draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
                world?.QueueFree();
            }
        GetTree().Quit();
    }
}
