using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Expedition;

// One shared distance field per room, rebuilt when the player's grid cell changes.
public sealed class Chamber
{
    public readonly Vector2[] Pillars;
    public readonly Vector2 Gate;
    private const int Step = 24, Width = 109, Height = 57;
    private readonly int[] _distance = new int[Width * Height];
    private readonly bool[] _open = new bool[Width * Height];
    private readonly Queue<int> _queue = new();
    private int _goal = -1;
    private static readonly int[] Neighbors = [1, -1, Width, -Width];

    public Chamber(Journey run)
    {
        var rng = new Random(unchecked(run.Seed + run.Room * 719));
        Vector2[] sites = [new(-384,-128),new(384,-128),new(-256,128),new(256,128),
            new(-512,64),new(512,64),new(0,-160),new(0,224),new(-192,-256),new(192,-256)];
        if (run.Route != Route.Vigil) rng.Shuffle(sites);
        Pillars = sites[..(run.Route == Route.Vigil ? 4 : rng.Next(4, 9))];
        Gate = new(run.Route == Route.Vigil ? 0 : rng.Next(-2, 3) * 96, -384);
        for (int i = 0; i < _open.Length; i++) _open[i] = Clear(Center(i), 88);
        Guide(Gate);
        if (!Reachable(Vector2.Zero)) throw new InvalidOperationException("Unreachable gate");
    }

    public bool Clear(Vector2 p, float margin = 68)
    {
        if (Math.Abs(p.X) + 2 * Math.Abs(p.Y) > 1150) return false;
        foreach (var b in Pillars)
            if (Math.Abs(p.X - b.X) + 2 * Math.Abs(p.Y - b.Y) < margin) return false;
        return true;
    }

    public bool Visible(Vector2 a, Vector2 b)
    {
        foreach (var p in Pillars)
        {
            // In skew coordinates each diamond becomes an axis-aligned square.
            var d = a - p;
            var v = b - a;
            float lo = 0, hi = 1;
            if (Clip(d.X + 2 * d.Y, v.X + 2 * v.Y, ref lo, ref hi) &&
                Clip(d.X - 2 * d.Y, v.X - 2 * v.Y, ref lo, ref hi)) return false;
        }
        return true;
    }

    private static bool Clip(float x, float dx, ref float lo, ref float hi)
    {
        if (Math.Abs(dx) < .0001f) return Math.Abs(x) <= 42;
        float a = (-42 - x) / dx, b = (42 - x) / dx;
        lo = Math.Max(lo, Math.Min(a, b));
        hi = Math.Min(hi, Math.Max(a, b));
        return lo <= hi;
    }

    private static Vector2 Center(int i) => new((i % Width - Width / 2) * Step, (i / Width - Height / 2) * Step);
    private static int Cell(Vector2 p) => (Height / 2 + Mathf.RoundToInt(p.Y / Step)) * Width + Width / 2 + Mathf.RoundToInt(p.X / Step);
    public bool Reachable(Vector2 p) => _distance[Cell(p)] >= 0;

    public void Guide(Vector2 player)
    {
        int cell = Cell(player);
        if (_goal == cell) return;
        _goal = cell;
        Array.Fill(_distance, -1);
        if (!_open[cell])
        {
            float best = float.MaxValue;
            for (int i = 0; i < _open.Length; i++)
                if (_open[i] && Center(i).DistanceSquaredTo(player) < best)
                {
                    best = Center(i).DistanceSquaredTo(player);
                    cell = i;
                }
        }
        _queue.Enqueue(cell);
        _distance[cell] = 0;
        while (_queue.TryDequeue(out int i))
            foreach (int step in Neighbors)
                if (_open[i + step] && _distance[i + step] < 0)
                {
                    _distance[i + step] = _distance[i] + 1;
                    _queue.Enqueue(i + step);
                }
    }

    public Vector2 Direction(Vector2 p, Vector2 player)
    {
        if (Visible(p, player) && Clear(p.MoveToward(player, 12)))
            return p.DirectionTo(player);
        int cell = Cell(p), best = cell;
        foreach (int step in Neighbors)
        {
            int d = _distance[cell + step];
            if (d >= 0 && (_distance[best] < 0 || d < _distance[best])) best = cell + step;
        }
        return p.DirectionTo(Center(best));
    }
}
