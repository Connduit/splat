using Godot;
using System.Collections.Generic;

// Each cell heads a chain of dense indices. Reuse the links every tick.
internal sealed class EnemyGrid(int capacity)
{
    public const int Size = 32;
    private readonly Dictionary<Vector2I, int> _heads = new(capacity);
    private readonly int[] _next = new int[capacity];

    private static Vector2I Cell(Vector2 p) =>
        new(Mathf.FloorToInt(p.X / Size), Mathf.FloorToInt(p.Y / Size));

    public void Clear() => _heads.Clear();

    public void Add(int index, Vector2 position)
    {
        var cell = Cell(position);
        _next[index] = _heads.GetValueOrDefault(cell, -1);
        _heads[cell] = index;
    }

    public void Query(Vector2 center, float radius, List<int> candidates)
    {
        candidates.Clear();
        var min = Cell(center - Vector2.One * radius);
        var max = Cell(center + Vector2.One * radius);
        for (int y = min.Y; y <= max.Y; y++)
        for (int x = min.X; x <= max.X; x++)
        {
            if (!_heads.TryGetValue(new(x, y), out int index)) continue;
            for (; index >= 0; index = _next[index]) candidates.Add(index);
        }
    }
}
