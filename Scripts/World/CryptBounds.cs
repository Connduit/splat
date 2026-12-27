using Godot;
using System.Collections.Generic;

// In tile coordinates the wall ring and pillar footprints are axis-aligned squares.
public sealed class CryptBounds(int radius)
{
    public DungeonLayout? Layout { get; set; }
    private const float Clearance = 9 * 2.236068f; // Foot radius times length of (1, 2).
    private readonly float _limit = (2 * radius - 1) * Masonry.WallWidth - Clearance;
    private readonly List<Vector2> _pillars = new();

    private static Vector2 ToTile(Vector2 p) => new(p.X + 2 * p.Y, p.X - 2 * p.Y);
    public void AddPillar(Vector2 point) => _pillars.Add(ToTile(point));
    public bool Contains(Vector2 point) => Resolve(point).DistanceSquaredTo(point) < .000001f;

    // Return the first blocking fraction along a projectile or line of sight.
    public float Trace(Vector2 start, Vector2 end)
    {
        if (Layout != null) return Layout.Trace(start, end);
        var a = ToTile(start);
        var b = ToTile(end);
        var d = b - a;
        float hit = 1;
        for (int axis = 0; axis < 2; axis++)
            if (Mathf.Abs(b[axis]) > _limit + Clearance && d[axis] != 0)
                hit = Mathf.Min(hit, (Mathf.Sign(b[axis]) * (_limit + Clearance) - a[axis]) / d[axis]);

        foreach (var center in _pillars)
        {
            float enter = 0, exit = hit;
            for (int axis = 0; axis < 2; axis++)
            {
                float offset = center[axis] - a[axis];
                if (d[axis] == 0)
                {
                    if (Mathf.Abs(offset) > Masonry.PillarWidth) exit = -1;
                    continue;
                }
                float t1 = (offset - Masonry.PillarWidth) / d[axis];
                float t2 = (offset + Masonry.PillarWidth) / d[axis];
                enter = Mathf.Max(enter, Mathf.Min(t1, t2));
                exit = Mathf.Min(exit, Mathf.Max(t1, t2));
            }
            if (enter <= exit) hit = enter;
        }
        return Mathf.Clamp(hit, 0, 1);
    }

    public Vector2 Resolve(Vector2 point)
    {
        if (Layout != null) return Layout.Resolve(point);
        var tile = ToTile(point).Clamp(-Vector2.One * _limit, Vector2.One * _limit);
        const float edge = Masonry.PillarWidth + Clearance;
        foreach (var center in _pillars)
        {
            var d = tile - center;
            if (Mathf.Abs(d.X) >= edge || Mathf.Abs(d.Y) >= edge) continue;
            if (Mathf.Abs(d.X) > Mathf.Abs(d.Y))
                tile.X = center.X + (d.X < 0 ? -edge : edge);
            else
                tile.Y = center.Y + (d.Y < 0 ? -edge : edge);
        }
        return new((tile.X + tile.Y) / 2, (tile.X - tile.Y) / 4);
    }
}
