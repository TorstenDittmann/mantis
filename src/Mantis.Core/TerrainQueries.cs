using System.Numerics;

namespace Mantis.Core;

public sealed partial class Terrain
{
    // Rays share the clipping planes until the resident tiles or their heights change.
    // There is no lower plane. A ray can enter solid ground below the lowest sample.
    private readonly record struct RayBounds(double X0, double Z0, double X1, double Z1, float High);
    private RayBounds? _rayBounds;

    private RayBounds MeasureBounds()
    {
        int x0 = int.MaxValue, z0 = int.MaxValue, x1 = int.MinValue, z1 = int.MinValue;
        float high = float.NegativeInfinity;
        foreach (var (tile, data) in _tiles)
        {
            (x0, x1) = (Math.Min(x0, tile.X), Math.Max(x1, tile.X + 1));
            (z0, z1) = (Math.Min(z0, tile.Z), Math.Max(z1, tile.Z + 1));
            high = MathF.Max(high, data.Max);
        }
        double size = TileSize;
        return new(x0 * size, z0 * size, x1 * size, z1 * size, high);
    }

    /// <summary>
    /// Trace the first point where a ray enters the ground, through an inclusive distance in world units. A ray
    /// that starts below the surface hits at once, and one that comes in below it from where no tile is resident
    /// hits at the tile's edge. Both have a zero normal.
    /// </summary>
    public bool Raycast(Vector3 origin, Vector3 direction, float distance, out TerrainHit hit)
    {
        if (!Physics3D.Finite(origin)) throw new ArgumentOutOfRangeException(nameof(origin));
        if (!Physics3D.Finite(direction) || direction == Vector3.Zero) throw new ArgumentOutOfRangeException(nameof(direction));
        if (!float.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));
        hit = default;
        if (Count == 0) return false;
        double length = Math.Sqrt((double)direction.X * direction.X + (double)direction.Y * direction.Y + (double)direction.Z * direction.Z);
        double dx = direction.X / length, dy = direction.Y / length, dz = direction.Z / length;

        // Clip to the space the resident tiles occupy, so a long ray visits only quads that can hold a hit.
        var bounds = _rayBounds ??= MeasureBounds();
        double enter = 0, exit = distance;
        if (!Slab(origin.X, dx, bounds.X0, bounds.X1) || !Slab(origin.Z, dz, bounds.Z0, bounds.Z1) ||
            !Slab(origin.Y, dy, double.NegativeInfinity, bounds.High)) return false;

        var walk = new TerrainWalk(this, (origin.X + dx * enter) / CellSize, (origin.Z + dz * enter) / CellSize, dx / CellSize, dz / CellSize);
        double y = origin.Y + dy * enter;
        if (!walk.Sweep(y, dy, 0, exit - enter, out double at, out var face, out bool below)) return false;
        double travel = enter + at;
        var position = new Vector3((float)(origin.X + dx * travel), (float)(origin.Y + dy * travel), (float)(origin.Z + dz * travel));
        hit = new((float)travel, position, below ? default : face.Normal);
        return true;

        bool Slab(double p, double d, double min, double max)
        {
            if (d == 0) return p >= min && p <= max;
            double a = (min - p) / d, b = (max - p) / d;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }
    }

    /// <summary>
    /// Find where a segment enters the ground from above, as a fraction of its length. Unlike <see cref="Raycast"/>
    /// it also sees ground that is not resident, and a start below the surface finds nothing.
    /// </summary>
    internal bool Cast(Vector3 from, Vector3 along, out float fraction, out Vector3 normal)
    {
        (fraction, normal) = (1, default);
        double u = (double)from.X / CellSize, v = (double)from.Z / CellSize, du = (double)along.X / CellSize, dv = (double)along.Z / CellSize;
        double enter = 0, exit = 1;
        if (!Slab(u, du) || !Slab(v, dv)) return false;
        var walk = new TerrainWalk(this, u + du * enter, v + dv * enter, du, dv, everywhere: true);
        if (!walk.Sweep(from.Y + along.Y * enter, along.Y, 0, exit - enter, out double at, out var face, out bool below) || below) return false;
        (fraction, normal) = ((float)(enter + at), face.Normal);
        return true;

        bool Slab(double p, double d)
        {
            if (d == 0) return Math.Abs(p) <= _limit;
            double a = (-_limit - p) / d, b = (_limit - p) / d;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }
    }
}

/// <summary>
/// Visits the triangles under a line in order. All edges lie on three families of parallel lines in lattice
/// coordinates: whole U, whole V and whole U - V. Time is in the units of the given velocity.
/// </summary>
internal struct TerrainWalk
{
    // Shorter visits are rounding at a corner where several edges meet.
    private const double Instant = 1e-9;
    private readonly Terrain _terrain;
    private readonly double _u, _v, _du, _dv;
    private readonly bool _everywhere;
    private int _iu, _iv, _iw;

    /// <summary>When the line enters and leaves the current triangle.</summary>
    public double Now, Next;
    /// <summary>The current triangle. A walk that is not everywhere finds only resident tiles.</summary>
    public TerrainFace Face;
    public bool Found;

    public TerrainWalk(Terrain terrain, double u, double v, double du, double dv, bool everywhere = false)
    {
        (_terrain, _u, _v, _du, _dv, _everywhere) = (terrain, u, v, du, dv, everywhere);
        // On an edge, start on the side the line moves to.
        _iu = Cell(u, du);
        _iv = Cell(v, dv);
        _iw = Cell(u - v, du - dv);
        Settle();
    }

    private static int Cell(double p, double d) => d < 0 ? (int)Math.Ceiling(p) - 1 : (int)Math.Floor(p);
    private static double Cross(double p, double d, int cell) =>
        d > 0 ? (cell + 1 - p) / d : d < 0 ? (cell - p) / d : double.PositiveInfinity;

    public readonly double HeightAt(double time) => Face.Exact(_u + _du * time, _v + _dv * time);

    public void Advance()
    {
        Now = Next;
        Step();
        Settle();
    }

    private void Step()
    {
        double u = Cross(_u, _du, _iu), v = Cross(_v, _dv, _iv), w = Cross(_u - _v, _du - _dv, _iw);
        if (u <= v && u <= w) _iu += Math.Sign(_du);
        else if (v <= w) _iv += Math.Sign(_dv);
        else _iw += Math.Sign(_du - _dv);
    }

    private void Settle()
    {
        while (true)
        {
            Next = Math.Min(Cross(_u, _du, _iu), Math.Min(Cross(_v, _dv, _iv), Cross(_u - _v, _du - _dv, _iw)));
            if (Next - Now > Instant) break;
            Step();
        }
        bool lower = _iw >= _iu - _iv;
        Found = _everywhere ? _terrain.Ground(_iu, _iv, lower, out Face) : _terrain.Face(_iu, _iv, lower, out Face);
    }

    /// <summary>
    /// Follow a point that also moves vertically and find where it enters the ground. Start is the time at which
    /// it has the given height. Leaves this walk at the triangle of the hit.
    /// </summary>
    public bool Sweep(double y, double vy, double start, double end, out double time, out TerrainFace face, out bool below)
    {
        while (true)
        {
            if (Found)
            {
                double a = Math.Max(Now, start), b = Math.Min(Next, end);
                double gap = y + vy * (a - start) - HeightAt(a);
                double closing = b > a ? gap - (y + vy * (b - start) - HeightAt(b)) : 0;
                below = gap < -CharacterMotor.ContactTolerance;
                if (below || (closing > 0 && gap <= closing) || (b == a && gap <= 0))
                {
                    time = below || gap <= 0 || closing <= 0 ? a : a + (b - a) * (gap / closing);
                    face = Face;
                    return true;
                }
            }
            if (Next >= end) break;
            Advance();
        }
        (time, face, below) = (end, default, false);
        return false;
    }
}
