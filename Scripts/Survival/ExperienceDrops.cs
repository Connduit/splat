using Godot;
using System;
using System.Collections.Generic;

public sealed class ExperienceDrops
{
    public readonly record struct Drop(Vector2 Point, int Value);
    private readonly List<Drop> _drops = new();
    public IReadOnlyList<Drop> Active => _drops;
    public float Radius { get; set; } = 40;
    public float Attraction { get; set; } = 130;

    internal void Clear() => _drops.Clear();

    public void Add(Vector2 point, int value)
    {
        if (value <= 0) return;
        // Bound storage without losing XP. Merge into the nearest existing orb at capacity.
        if (_drops.Count < 1024)
        {
            _drops.Add(new(point, value));
            return;
        }
        int nearest = 0;
        for (int i = 1; i < _drops.Count; i++)
            if (_drops[i].Point.DistanceSquaredTo(point) < _drops[nearest].Point.DistanceSquaredTo(point))
                nearest = i;
        var drop = _drops[nearest];
        _drops[nearest] = drop with { Value = drop.Value + value };
    }

    internal int CollectAll()
    {
        int xp = 0;
        foreach (var drop in _drops) xp += drop.Value;
        Clear();
        return xp;
    }

    public int Collect(Vector2 player, float delta)
    {
        int xp = 0;
        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            var drop = _drops[i];
            float distance = drop.Point.DistanceSquaredTo(player);
            if (distance <= Radius * Radius)
            {
                xp += drop.Value;
                _drops[i] = _drops[^1];
                _drops.RemoveAt(_drops.Count - 1);
            }
            else if (Attraction > 0 && distance <= Attraction * Attraction)
                _drops[i] = drop with { Point = drop.Point.MoveToward(player, 480 * delta) };
        }
        return xp;
    }
}

public partial class PickupView : Node2D
{
    public ExperienceDrops Drops { get; init; } = null!;
    public override void _Process(double delta) => QueueRedraw();
    public override void _Draw()
    {
        foreach (var drop in Drops.Active)
        {
            DrawCircle(drop.Point, 5, new Color("113941"));
            DrawCircle(drop.Point, 3, drop.Value >= 20 ? Colors.Gold : Colors.Aquamarine);
        }
    }
}
