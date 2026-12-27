using Godot;
using System.Collections.Generic;

// In tile coordinates the wall ring and pillar footprints are axis-aligned squares.
public sealed class CryptBounds(int radius)
{
    private const float Clearance = 9 * 2.236068f; // Foot radius times length of (1, 2).
    private readonly float _limit = (2 * radius - 1) * Masonry.WallWidth - Clearance;
    private readonly List<Vector2> _pillars = new();

    private static Vector2 ToTile(Vector2 p) => new(p.X + 2 * p.Y, p.X - 2 * p.Y);
    public void AddPillar(Vector2 point) => _pillars.Add(ToTile(point));
    public bool Contains(Vector2 point) => Resolve(point).DistanceSquaredTo(point) < .000001f;

    public Vector2 Resolve(Vector2 point)
    {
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
