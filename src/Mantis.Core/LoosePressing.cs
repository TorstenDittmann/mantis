using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

// Loads sink in until the ground carries them. What they displace piles up beside them.
public sealed partial class LooseGround
{
    // One sample under a load. Under is the lowest that the load would reach there, in units.
    private struct Cell
    {
        public Block Block;
        public int X, Z, Index, Under;
        public readonly int Height => Block.Height(Index);
    }

    private readonly List<LoosePress> _presses = [], _pending = [];
    private readonly List<Cell> _cells = [];
    private readonly HashSet<(int, int)> _covered = [];
    private readonly List<(int X, int Z, float Weight)> _rim = [];
    private readonly List<RigidWorld.LooseContact> _contacts = [];
    // The most that a body sinks in one tick, 3.75 units per second. Its own fall follows in the next ticks.
    private const int Pace = Units / 16;
    // The work of the latest press, and how far below the underside of the load it left the ground.
    private double _work;
    private int _line;

    /// <summary>What pressed into the ground in the latest tick, in a fixed order.</summary>
    public IReadOnlyList<LoosePress> Presses => _presses;

    /// <summary>
    /// Advance one tick after <see cref="RigidWorld.Step"/>: every awake body that touches <see cref="Surface"/> presses into it with the force
    /// of its contacts, slipping treads dig, and what is too steep slides.
    /// </summary>
    public void Step(RigidWorld world, float seconds = Physics3D.TickSeconds)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!(seconds > 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        world.FindLooseContacts(this, _contacts, seconds);
        foreach (var contact in _contacts) Press(world, contact, seconds);
        Step();
    }

    /// <summary>
    /// Press a foot, a hoof or a track plate into the ground: a strip with round ends. It sinks at once until the ground carries the load.
    /// Returns how far it went down, in world units. The heights of the points do not matter.
    /// </summary>
    /// <param name="from">The heel.</param>
    /// <param name="to">The toe. The same point as the heel gives a round print.</param>
    /// <param name="width">World units across.</param>
    /// <param name="load">The force on the ground.</param>
    public float Press(Vector3 from, Vector3 to, float width, float load)
    {
        if (!Physics3D.Finite(from) || !Physics3D.Finite(to)) throw new ArgumentException("Expected finite points.");
        if (!(width > 0) || !float.IsFinite(width)) throw new ArgumentOutOfRangeException(nameof(width));
        if (!(load >= 0) || !float.IsFinite(load)) throw new ArgumentOutOfRangeException(nameof(load));
        if (Vector3.Distance(from, to) + width > 64 * CellSize) throw new ArgumentException("A press can cover at most 64 samples.");
        Vector2 a = new(from.X, from.Z), b = new(to.X, to.Z), along = b - a;
        float length = along.LengthSquared(), radius = MathF.Max(width / 2, CellSize * .5f);
        float ha = Surface.Height(a.X, a.Y), hb = Surface.Height(b.X, b.Y);
        Cover(Vector2.Min(a, b) - new Vector2(radius), Vector2.Max(a, b) + new Vector2(radius), at =>
        {
            float t = length > 1e-12f ? Math.Clamp(Vector2.Dot(at - a, along) / length, 0, 1) : 0;
            return Vector2.DistanceSquared(at, a + along * t) <= radius * radius ? ha + (hb - ha) * t : float.NaN;
        });
        if (_cells.Count == 0) return 0;
        int depth = Sink(load, int.MaxValue, default);
        var middle = (a + b) / 2;
        Report(-1, new(middle.X, 0, middle.Y), (float)depth / Units, default, load, 0);
        return (float)depth / Units;
    }

    // Press where the shape will be after the next tick. Otherwise a wheel would climb the wall ahead of it in every tick
    // and hop along. The work that it takes slows the body down instead.
    private void Press(RigidWorld world, in RigidWorld.LooseContact contact, float seconds)
    {
        var part = contact.Part;
        var ahead = new Vector3(contact.Velocity.X, 0, contact.Velocity.Z) * seconds;
        var c = part.Center + ahead;
        Vector2 low = new(part.Min.X + ahead.X, part.Min.Z + ahead.Z), high = new(part.Max.X + ahead.X, part.Max.Z + ahead.Z), shift = new(ahead.X, ahead.Z);
        float r = part.Shape.Radius;
        if (contact.Tread > 0)
        {
            // A tread is a cylinder about its axle. It rolls at right angles to it.
            var axle = new Vector2(contact.Axle.X, contact.Axle.Z);
            float level = axle.Length();
            if (level < .5f) return;
            axle /= level;
            float half = MathF.Max(contact.Tread / 2, CellSize);
            Cover(low, high, at =>
            {
                var d = at - new Vector2(c.X, c.Z);
                float side = Vector2.Dot(d, axle), along = d.X * axle.Y - d.Y * axle.X;
                along = MathF.Max(0, MathF.Abs(along) - CellSize);
                return MathF.Abs(side) <= half && along < r ? c.Y - MathF.Sqrt(r * r - along * along) : float.NaN;
            });
            Sink(world, contact, axle, seconds);
            return;
        }
        if (part.Shape.Kind == RigidShapeKind.Sphere)
            Cover(low, high, at =>
            {
                float d = MathF.Max(0, Vector2.Distance(at, new(c.X, c.Z)) - CellSize);
                return d < r ? c.Y - MathF.Sqrt(r * r - d * d) : float.NaN;
            });
        else
        {
            var solid = part.Solid;
            Cover(low, high, at => Underside(solid, at - shift));
        }
        Sink(world, contact, default, seconds);
    }

    // The lowest point of a hull on a vertical line, or NaN beside it. Every shape grows sideways by one sample. It would
    // otherwise touch the slope between the last sample below it and the first one beside it, and jam between two of those.
    private float Underside(RigidPart part, Vector2 at)
    {
        float low = float.NegativeInfinity, high = float.PositiveInfinity;
        for (int f = 0; f < part.Normals.Length; f++)
        {
            var n = part.Normals[f];
            float room = part.Offsets[f] + CellSize * MathF.Sqrt(n.X * n.X + n.Z * n.Z) - n.X * at.X - n.Z * at.Y;
            if (n.Y < -1e-4f) low = MathF.Max(low, room / n.Y);
            else if (n.Y > 1e-4f) high = MathF.Min(high, room / n.Y);
            else if (room < 0) return float.NaN;
        }
        return low <= high ? low : float.NaN;
    }

    private void Sink(RigidWorld world, in RigidWorld.LooseContact contact, Vector2 axle, float seconds)
    {
        if (_cells.Count == 0) return;
        int depth = Sink(contact.Load, Pace, axle);
        world.Resist(contact.Part.Body, (float)_work, contact.Load, seconds);
        foreach (ref readonly var cell in CollectionsMarshal.AsSpan(_cells)) Shelter(cell.Block, cell.Index, cell.Under - _line);
        float moved = Churn(contact.Slip, seconds);
        Report(contact.Part.Body, contact.Point, (float)depth / Units, contact.Slip, contact.Load, moved);
    }

    private void Report(int body, Vector3 at, float depth, Vector3 slip, float load, float moved)
    {
        if (!Inside((int)(at.X / CellSize), (int)(at.Z / CellSize)) || At(at.X, at.Z).Material is not { } material) return;
        _pending.Add(new(body, material, at with { Y = Surface.Height(at.X, at.Z) }, depth, slip, load, moved));
    }

    // Gather the samples in a rectangle for which the function gives a height.
    private void Cover(Vector2 low, Vector2 high, Func<Vector2, float> under)
    {
        _cells.Clear();
        int x0 = Bound(low.X, true), z0 = Bound(low.Y, true), x1 = Bound(high.X, false), z1 = Bound(high.Y, false);
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float height = under(new(x * CellSize, z * CellSize));
                if (float.IsNaN(height)) continue;
                _cells.Add(new() { Block = Live(x >> 5, z >> 5), X = x, Z = z, Index = Index(x, z), Under = Whole(height) });
            }

        int Bound(float at, bool up)
        {
            double cell = Math.Clamp((double)at / CellSize, 1 - _limit, _limit - 1);
            return (int)(up ? Math.Ceiling(cell) : Math.Floor(cell));
        }
    }

    // Lower the ground under the gathered samples until it carries the load. Pressure grows with how far each one was ever pressed,
    // so ground that carried this load before does not give way again. Returns the most that a sample went down.
    private int Sink(float load, int pace, Vector2 axle)
    {
        var cells = CollectionsMarshal.AsSpan(_cells);
        int touch = int.MaxValue;
        foreach (ref readonly var cell in cells) touch = Math.Min(touch, cell.Under - cell.Height);
        // It does not reach the ground.
        (_work, _line) = (0, 0);
        if (pace != int.MaxValue && touch > pace) return 0;
        int low = touch, high = pace == int.MaxValue ? touch + ushort.MaxValue : Math.Max(touch, pace);
        if (!Carries(cells, high, load))
            low = high;
        else
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (Carries(cells, middle, load)) high = middle;
                else low = middle + 1;
            }

        int deepest = 0;
        long aside = 0;
        _work = 0;
        _line = low;
        _covered.Clear();
        foreach (ref readonly var cell in cells)
        {
            int down = Math.Min(cell.Height - (cell.Under - low), cell.Block.Amount[cell.Index] - cell.Block.Packed[cell.Index]);
            if (down <= 0) continue;
            var (b, i) = (cell.Block, cell.Index);
            var material = _materials[b.Kind[i]];
            float packing = material.Packing;
            _work += (double)material.Firmness * (b.Pressed[i] + .5 * down) * down * _cellArea / ((double)Units * Units);
            int packed = Math.Clamp((int)(b.Amount[i] * packing) - b.Packed[i], 0, (int)(down * MathF.Min(1, 2 * packing)));
            b.Packed[i] = (ushort)(b.Packed[i] + packed);
            SetAmount(b, i, (ushort)(b.Amount[i] - (down - packed)));
            b.Pressed[i] = (ushort)Math.Min(ushort.MaxValue, b.Pressed[i] + down);
            b.Loosened[i] = 0;
            aside += down - packed;
            deepest = Math.Max(deepest, down);
            _covered.Add((cell.X, cell.Z));
            Stir(cell.X, cell.Z);
        }
        if (aside > 0) PileUp(cells, aside, axle);
        return deepest;
    }

    private bool Carries(ReadOnlySpan<Cell> cells, int down, float load)
    {
        double sum = 0;
        foreach (ref readonly var cell in cells)
        {
            var (b, i) = (cell.Block, cell.Index);
            int sunk = cell.Height - cell.Under + down;
            if (sunk < 0) continue;
            // The hard ground carries everything.
            if (sunk >= b.Amount[i] - b.Packed[i]) return true;
            sum += (double)_materials[b.Kind[i]].Firmness * (b.Pressed[i] + sunk);
        }
        return sum * (_cellArea / Units) >= load;
    }

    // Hand material to the samples around the pressed ones. A wheel moves it to its sides.
    private void PileUp(ReadOnlySpan<Cell> cells, long amount, Vector2 axle)
    {
        double mx = 0, mz = 0;
        foreach (var (x, z) in _covered) (mx, mz) = (mx + x, mz + z);
        var middle = new Vector2((float)(mx / _covered.Count), (float)(mz / _covered.Count));
        _rim.Clear();
        float total = 0;
        Cell first = default;
        int count = _covered.Count;
        foreach (ref readonly var cell in cells)
        {
            if (!_covered.Contains((cell.X, cell.Z))) continue;
            if (first.Block is null) first = cell;
            foreach (var (dx, dz) in Directions)
            {
                int x = cell.X + dx, z = cell.Z + dz;
                if (!Inside(x, z) || !_covered.Add((x, z))) continue;
                float weight = 1;
                if (axle != default)
                {
                    float side = Vector2.Dot(Vector2.Normalize(new Vector2(x, z) - middle), axle);
                    weight = .05f + side * side;
                }
                _rim.Add((x, z, weight));
                total += weight;
            }
            // The set also holds the rim now, so stop after the pressed ones.
            if (--count == 0) break;
        }
        float seen = 0;
        long given = 0;
        foreach (var (x, z, weight) in _rim)
        {
            seen += weight;
            long share = Math.Min(amount, (long)Math.Round((double)amount * seen / total)) - given;
            if (share <= 0) continue;
            var b = Live(x >> 5, z >> 5);
            int i = Index(x, z);
            share = Math.Min(share, ushort.MaxValue - b.Amount[i]);
            if (share == 0) continue;
            Give(b, i, (int)share);
            Stir(x, z);
            given += share;
        }
        // Full or missing neighbors leave a rest, which stays where it was.
        while (given < amount)
        {
            int back = (int)Math.Min(amount - given, ushort.MaxValue - first.Block!.Amount[first.Index]);
            if (back == 0) throw new InvalidOperationException("The loose ground is full.");
            Give(first.Block, first.Index, back);
            given += back;
        }
    }

    // A tread that slips takes material along and drops it behind the load.
    private float Churn(Vector3 slip, float seconds)
    {
        var way = new Vector2(slip.X, slip.Z);
        float speed = way.Length();
        if (speed < .3f) return 0;
        way /= speed;
        long moved = 0;
        foreach (ref readonly var cell in CollectionsMarshal.AsSpan(_cells))
        {
            var (b, i) = (cell.Block, cell.Index);
            // Only where the tread touches.
            if (cell.Under - cell.Height > Pace / 4 || b.Amount[i] == 0) continue;
            int take = Math.Min(b.Amount[i], (int)MathF.Round(_materials[b.Kind[i]].Churn * MathF.Min(speed, 20) * seconds * Units));
            if (take == 0) continue;
            // Step out of the footprint, and up to an eighth of a second farther.
            float x = cell.X, z = cell.Z;
            int steps = 0;
            do (x, z) = (x + way.X, z + way.Y);
            while (++steps < 64 && Under((int)MathF.Round(x), (int)MathF.Round(z)));
            float on = 1 + ((cell.X * 5 + cell.Z * 3) & 7) * MathF.Min(speed, 20) * (.125f / 7) / CellSize;
            int tx = (int)MathF.Round(x + way.X * on), tz = (int)MathF.Round(z + way.Y * on);
            if (!Inside(tx, tz)) continue;
            var to = Live(tx >> 5, tz >> 5);
            int j = Index(tx, tz);
            if (to.Amount[j] + take > ushort.MaxValue) continue;
            Take(b, i, take);
            Give(to, j, take);
            Stir(cell.X, cell.Z);
            Stir(tx, tz);
            moved += take;
        }
        return moved * (_cellArea / Units);

        bool Under(int x, int z)
        {
            foreach (ref readonly var cell in CollectionsMarshal.AsSpan(_cells))
                if (cell.X == x && cell.Z == z) return cell.Under - cell.Height <= Pace / 4;
            return false;
        }
    }

    /// <summary>
    /// Dig a round hole and take the material away. It goes down by the depth in the middle and by nothing at the radius, and
    /// not into the hard ground. Returns the volume that was taken, for a later <see cref="Pour"/>.
    /// </summary>
    public float Dig(Vector2 center, float radius, float depth)
    {
        if (!(depth >= 0) || !float.IsFinite(depth)) throw new ArgumentOutOfRangeException(nameof(depth));
        long sum = 0;
        Brush(center, radius);
        foreach (var (x, z, weight) in _rim)
        {
            var b = Live(x >> 5, z >> 5);
            int i = Index(x, z), height = b.Amount[i] - b.Packed[i];
            int down = (int)Math.Min(height, Math.Round((double)weight * depth * Units));
            if (down <= 0) continue;
            int take = down == height ? b.Amount[i] : (int)((long)down * b.Amount[i] / height);
            Take(b, i, take);
            Stir(x, z);
            sum += take;
        }
        Publish();
        return sum * (_cellArea / Units);
    }

    /// <summary>Pour a volume onto a round patch, most of it in the middle. It slides from the next tick on. Returns the volume that found room.</summary>
    public float Pour(Vector2 center, float radius, float volume)
    {
        if (!(volume >= 0) || !float.IsFinite(volume)) throw new ArgumentOutOfRangeException(nameof(volume));
        Brush(center, radius);
        double total = 0, seen = 0, amount = Math.Round((double)volume / _cellArea * Units);
        foreach (var (_, _, weight) in _rim) total += weight;
        long handed = 0, given = 0;
        foreach (var (x, z, weight) in _rim)
        {
            seen += weight;
            long share = (long)Math.Round(amount * Math.Min(1, seen / total)) - handed;
            handed += share;
            var b = Live(x >> 5, z >> 5);
            int i = Index(x, z);
            share = Math.Min(share, ushort.MaxValue - b.Amount[i]);
            if (share <= 0) continue;
            Give(b, i, (int)share);
            Stir(x, z);
            given += share;
        }
        Publish();
        return given * (_cellArea / Units);
    }

    // The samples of a round patch with a weight that falls from 1 in the middle to 0.
    private void Brush(Vector2 center, float radius)
    {
        if (!float.IsFinite(center.X) || !float.IsFinite(center.Y)) throw new ArgumentOutOfRangeException(nameof(center));
        if (!(radius > 0) || radius > 64) throw new ArgumentOutOfRangeException(nameof(radius), "Expected a radius up to 64.");
        _rim.Clear();
        int x0 = (int)MathF.Ceiling((center.X - radius) / CellSize), x1 = (int)MathF.Floor((center.X + radius) / CellSize);
        int z0 = (int)MathF.Ceiling((center.Y - radius) / CellSize), z1 = (int)MathF.Floor((center.Y + radius) / CellSize);
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float d = Vector2.DistanceSquared(new(x * CellSize, z * CellSize), center) / (radius * radius);
                if (d < 1 && Inside(x, z)) _rim.Add((x, z, (1 - d) * (1 - d)));
            }
        // A patch between the samples still reaches the nearest one.
        if (_rim.Count == 0 && Nearest(center.X, center.Y) is var (nx, nz) && Inside(nx, nz)) _rim.Add((nx, nz, 1));
    }

    /// <summary>
    /// Push a blade over the ground, such as a plough or a rake. What lies above its edge moves ahead of it, piles up and spills
    /// around its ends. Call it once per tick with where the edge was. Returns the volume that moved, from which a game can derive a drag.
    /// </summary>
    /// <param name="left">One end of the lower edge before the move.</param>
    /// <param name="right">The other end.</param>
    /// <param name="move">How far the edge moves in this tick, at most 4 world units.</param>
    public float Plough(Vector3 left, Vector3 right, Vector3 move)
    {
        if (!Physics3D.Finite(left) || !Physics3D.Finite(right) || !Physics3D.Finite(move)) throw new ArgumentException("Expected finite points.");
        Vector2 a = new(left.X, left.Z), edge = new Vector2(right.X, right.Z) - a, way = new(move.X, move.Z);
        float cross = edge.X * way.Y - edge.Y * way.X, length = way.Length();
        if (length > 4 || edge.Length() > 64) throw new ArgumentException("Expected a move up to 4 and an edge up to 64 units long.");
        // It moves along itself or not at all.
        if (MathF.Abs(cross) < 1e-6f) return 0;
        Vector2 b = a + edge, c = a + way, d = b + way, low = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d)), high = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
        // Reach one sample back, so that a slow blade does not step over any.
        float back = CellSize / length;
        low -= new Vector2(CellSize);
        high += new Vector2(CellSize);
        Cover(low, high, at =>
        {
            var p = at - a;
            float t = (p.X * way.Y - p.Y * way.X) / cross, s = (edge.X * p.Y - edge.Y * p.X) / cross;
            return t is >= 0 and <= 1 && s >= -back && s <= 1 ? left.Y + (right.Y - left.Y) * t + move.Y : float.NaN;
        });
        var dir = way / length;
        long sum = 0;
        foreach (var cell in _cells)
        {
            var (from, i) = (cell.Block, cell.Index);
            int height = from.Amount[i] - from.Packed[i], down = Math.Min(height, cell.Height - cell.Under);
            if (down <= 0) continue;
            int take = down == height ? from.Amount[i] : (int)((long)down * from.Amount[i] / height);
            var p = new Vector2(cell.X * CellSize, cell.Z * CellSize) - a;
            float s = (edge.X * p.Y - edge.Y * p.X) / cross;
            // Spread it over the first samples ahead of the edge.
            var at = a + p + way * (1 - s) + dir * (CellSize * (.75f + ((cell.X * 5 + cell.Z * 3) & 3) * .75f));
            int tx = (int)MathF.Round(at.X / CellSize), tz = (int)MathF.Round(at.Y / CellSize);
            if (!Inside(tx, tz)) continue;
            var to = Live(tx >> 5, tz >> 5);
            int j = Index(tx, tz);
            if (to == from && j == i || to.Amount[j] + take > ushort.MaxValue) continue;
            Take(from, i, take);
            Give(to, j, take);
            Stir(cell.X, cell.Z);
            Stir(tx, tz);
            sum += take;
        }
        Publish();
        return sum * (_cellArea / Units);
    }
}
