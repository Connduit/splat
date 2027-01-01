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
    private readonly List<Vector2> _corners = new();
    private float[,]? _paths;
    private float[] _toPlayer = [], _toBell = [];
    private Vector2 _lastPlayer = Vector2.Inf;

    public void AddPillar(Vector2 point)
    {
        _pillars.Add(ToTile(point));
        const float reach = Masonry.PillarWidth + Clearance + 14;
        _corners.Add(point + Vector2.Right * reach);
        _corners.Add(point + Vector2.Left * reach);
        _corners.Add(point + Vector2.Up * (reach / 2));
        _corners.Add(point + Vector2.Down * (reach / 2));
        _paths = null;
    }

    // Static corner-to-corner distances are shared by the entire crowd.
    private void BuildPaths()
    {
        int n = _corners.Count;
        _paths = new float[n,n];
        _toPlayer = new float[n];
        _toBell = new float[n];
        _lastPlayer = Vector2.Inf;
        for (int i=0;i<n;i++)
            for (int j=0;j<i;j++)
                _paths[i,j] = _paths[j,i] = Walkable(_corners[i],_corners[j])
                    ? _corners[i].DistanceTo(_corners[j]) : float.PositiveInfinity;
        for (int k=0;k<n;k++)
            for (int i=0;i<n;i++)
                for (int j=0;j<n;j++)
                    _paths[i,j] = Mathf.Min(_paths[i,j],_paths[i,k]+_paths[k,j]);
        RouteTo(Vector2.Zero,_toBell);
    }

    private void RouteTo(Vector2 target,float[] costs)
    {
        System.Array.Fill(costs,float.PositiveInfinity);
        for (int j=0;j<_corners.Count;j++)
        {
            if (!Walkable(_corners[j],target)) continue;
            float last = _corners[j].DistanceTo(target);
            for (int i=0;i<costs.Length;i++)
                costs[i] = Mathf.Min(costs[i],_paths![i,j]+last);
        }
    }

    private bool Walkable(Vector2 a,Vector2 b) =>
        Trace(a,b,Masonry.PillarWidth+Clearance-.1f)>=1;

    internal Vector2 Aim(Vector2 from,Vector2 target)
    {
        if (Layout!=null) return Layout.Aim(from,target);
        if (_pillars.Count==0 || Walkable(from,target)) return target;
        if (_paths==null) BuildPaths();
        var costs = target==Vector2.Zero ? _toBell : _toPlayer;
        if (costs==_toPlayer && target!=_lastPlayer)
        {
            RouteTo(target,costs);
            _lastPlayer=target;
        }
        float best=float.PositiveInfinity;
        var aim=target;
        for (int i=0;i<costs.Length;i++)
        {
            float distance=from.DistanceTo(_corners[i]);
            float total=distance+costs[i];
            if (distance<2 || total>=best || !Walkable(from,_corners[i])) continue;
            best=total;
            aim=_corners[i];
        }
        return aim;
    }
    public bool Contains(Vector2 point) => Resolve(point).DistanceSquaredTo(point) < .000001f;

    // Return the first blocking fraction along a projectile or line of sight.
    public float Trace(Vector2 start, Vector2 end) => Trace(start,end,Masonry.PillarWidth);

    private float Trace(Vector2 start,Vector2 end,float width)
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
                    if (Mathf.Abs(offset) > width) exit = -1;
                    continue;
                }
                float t1 = (offset - width) / d[axis];
                float t2 = (offset + width) / d[axis];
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
