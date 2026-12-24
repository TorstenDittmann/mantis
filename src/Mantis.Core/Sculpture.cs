using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>The distance from a place to a surface in world units, negative inside, and the material there.</summary>
public readonly record struct SculpturePoint(float Distance, byte Material);

/// <summary>
/// A solid described by the distance to its surface. Shapes flow into each other, cut into each other and take on noise.
/// <see cref="SculptedGround"/> turns one into ground with caves, and a brush is one too. A sculpture never changes, so
/// every operation returns a new one. It uses basic arithmetic only and gives the same bits on every runtime.
/// </summary>
/// <remarks>
/// Combining and stretching shapes keeps the surface where it belongs, but the distance away from it can become too
/// short. It is never too long, apart from noise.
/// </remarks>
public abstract class Sculpture
{
    private static readonly Vector3 Endless = new(float.PositiveInfinity);

    private protected Sculpture() { }

    /// <summary>The distance and the material at a place.</summary>
    public abstract SculpturePoint At(Vector3 position);

    /// <summary>World units to the surface, negative inside.</summary>
    public float Distance(Vector3 position) => At(position).Distance;

    /// <summary>A box around everything that is solid. It is infinite for ground without an end.</summary>
    public abstract (Vector3 Min, Vector3 Max) Bounds { get; }

    internal bool Finite => Bounds is var (min, max) && Physics3D.Finite(min) && Physics3D.Finite(max);

    /// <summary>Limits of the distance within a ball. They may be too wide, never too narrow.</summary>
    internal virtual (float Low, float High) Range(Vector3 center, float radius)
    {
        float d = Distance(center);
        return (d - radius, d + radius);
    }

    /// <summary>A simpler sculpture that gives the same bits within a ball.</summary>
    internal virtual Sculpture Focus(Vector3 center, float radius) => this;

    // ---- Shapes around the origin.

    public static Sculpture Sphere(float radius)
    {
        Positive(radius, nameof(radius));
        return new Shape(p => Length(p) - radius, new(radius));
    }

    /// <summary>A box with round edges. The size includes them.</summary>
    public static Sculpture Box(Vector3 size, float round = 0)
    {
        Positive(size.X, nameof(size));
        Positive(size.Y, nameof(size));
        Positive(size.Z, nameof(size));
        var half = Scale(size, .5f);
        if (!(round >= 0) || round > MathF.Min(half.X, MathF.Min(half.Y, half.Z))) throw new ArgumentOutOfRangeException(nameof(round));
        var core = half - new Vector3(round);
        return new Shape(p =>
        {
            float x = MathF.Abs(p.X) - core.X, y = MathF.Abs(p.Y) - core.Y, z = MathF.Abs(p.Z) - core.Z;
            return Length(new(MathF.Max(x, 0), MathF.Max(y, 0), MathF.Max(z, 0))) + MathF.Min(MathF.Max(x, MathF.Max(y, z)), 0) - round;
        }, half);
    }

    /// <summary>An upright cylinder with round edges. The height includes them.</summary>
    public static Sculpture Cylinder(float radius, float height, float round = 0)
    {
        Positive(radius, nameof(radius));
        Positive(height, nameof(height));
        float half = .5f * height;
        if (!(round >= 0) || round > MathF.Min(radius, half)) throw new ArgumentOutOfRangeException(nameof(round));
        return new Shape(p =>
        {
            float a = MathF.Sqrt(p.X * p.X + p.Z * p.Z) - radius + round, b = MathF.Abs(p.Y) - half + round;
            float x = MathF.Max(a, 0), y = MathF.Max(b, 0);
            return MathF.Sqrt(x * x + y * y) + MathF.Min(MathF.Max(a, b), 0) - round;
        }, new(radius, half, radius));
    }

    /// <summary>A lying ring. Its radius reaches to the middle of the tube.</summary>
    public static Sculpture Torus(float radius, float tube)
    {
        Positive(radius, nameof(radius));
        Positive(tube, nameof(tube));
        return new Shape(p =>
        {
            float q = MathF.Sqrt(p.X * p.X + p.Z * p.Z) - radius;
            return MathF.Sqrt(q * q + p.Y * p.Y) - tube;
        }, new(radius + tube, tube, radius + tube));
    }

    /// <summary>A rounded bar between two points that may be thicker at one end, for tunnels, stalactites and limbs.</summary>
    public static Sculpture Capsule(Vector3 from, Vector3 to, float radius, float? endRadius = null)
    {
        float end = endRadius ?? radius;
        if (!Physics3D.Finite(from) || !Physics3D.Finite(to)) throw new ArgumentException("Expected finite points.");
        if (!(radius >= 0) || !float.IsFinite(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
        if (!(end >= 0) || !float.IsFinite(end) || radius + end == 0) throw new ArgumentOutOfRangeException(nameof(endRadius));
        return new Bar(from, to, radius, end);
    }

    /// <summary>A tube through points with a radius at each, for tunnels and roots. The parts flow together over the blend width.</summary>
    public static Sculpture Path(ReadOnlySpan<Vector3> points, ReadOnlySpan<float> radii, float blend = 0)
    {
        if (points.Length < 2) throw new ArgumentException("Expected two or more points.", nameof(points));
        if (radii.Length != points.Length) throw new ArgumentException("Expected a radius for each point.", nameof(radii));
        var bars = new Sculpture[points.Length - 1];
        for (int i = 0; i < bars.Length; i++) bars[i] = Capsule(points[i], points[i + 1], radii[i], radii[i + 1]);
        return Union(blend, bars);
    }

    /// <summary>Solid everywhere. Carve caves out of it.</summary>
    public static Sculpture Everything { get; } = new Solid(-1e6f);

    /// <summary>
    /// Solid below a height function of world X and Z, such as <see cref="TerrainNoise.Height"/>.
    /// </summary>
    /// <param name="height">World height of the surface. It must return the same value every time.</param>
    /// <param name="slope">The steepest rise per unit. A value that is too small can leave holes, a larger one costs time.</param>
    public static Sculpture Below(Func<float, float, float> height, float slope = 1)
    {
        ArgumentNullException.ThrowIfNull(height);
        if (!(slope >= 0) || !float.IsFinite(slope)) throw new ArgumentOutOfRangeException(nameof(slope));
        float flat = 1 / MathF.Sqrt(1 + slope * slope);
        return new Shape(p => (p.Y - height(p.X, p.Z)) * flat, Endless);
    }

    /// <summary>Solid below a level.</summary>
    public static Sculpture Below(float height)
    {
        if (!float.IsFinite(height)) throw new ArgumentOutOfRangeException(nameof(height));
        return new Shape(p => p.Y - height, Endless);
    }

    /// <summary>A shape of your own.</summary>
    /// <param name="distance">The distance to the surface, negative inside. It must return the same value every time, on every runtime.</param>
    /// <param name="min">Corner of a box around everything that is solid, or null for a shape without an end.</param>
    /// <param name="max">The other corner.</param>
    /// <param name="steepness">The most that the distance changes over one unit. A value that is too small can leave holes.</param>
    public static Sculpture Of(Func<Vector3, float> distance, Vector3? min = null, Vector3? max = null, float steepness = 1)
    {
        ArgumentNullException.ThrowIfNull(distance);
        if (!(steepness > 0) || !float.IsFinite(steepness)) throw new ArgumentOutOfRangeException(nameof(steepness));
        if (min is null != max is null) throw new ArgumentException("Expected both corners or none.");
        return new Shape(distance, min ?? -Endless, max ?? Endless, steepness);
    }

    // ---- Joining and cutting.

    /// <summary>All of the shapes together. They flow into each other where they are closer than the blend width.</summary>
    public static Sculpture Union(float blend, params ReadOnlySpan<Sculpture> shapes)
    {
        Width(blend);
        if (shapes.IsEmpty) throw new ArgumentException("Expected a shape.", nameof(shapes));
        foreach (var shape in shapes) ArgumentNullException.ThrowIfNull(shape, nameof(shapes));
        return shapes.Length == 1 ? shapes[0] : new Joined(shapes.ToArray(), blend);
    }

    /// <summary>Add another shape. Each place keeps the material of the nearer one.</summary>
    public Sculpture Join(Sculpture other, float blend = 0) => Union(blend, this, other);

    /// <summary>Take another shape out of this one. The blend width rounds the edge of the cut.</summary>
    public Sculpture Carve(Sculpture cut, float blend = 0)
    {
        ArgumentNullException.ThrowIfNull(cut);
        Width(blend);
        return new Cut(this, cut, blend, true);
    }

    /// <summary>Keep only what lies in both shapes.</summary>
    public Sculpture Within(Sculpture other, float blend = 0)
    {
        ArgumentNullException.ThrowIfNull(other);
        Width(blend);
        return new Cut(this, other, blend, false);
    }

    // ---- Changing one shape.

    /// <summary>Make the surface uneven with <see cref="SeededNoise.Fractal(Vector3, int, uint, float, int)"/>.</summary>
    /// <param name="amount">The farthest that the surface moves in or out.</param>
    /// <param name="size">Width of the largest bumps in world units.</param>
    /// <param name="octaves">Layers of detail, each half as large as the last.</param>
    /// <param name="seed">Another seed gives other bumps.</param>
    /// <param name="gain">Strength of each layer compared with the last.</param>
    public Sculpture Rough(float amount, float size, int octaves = 3, uint seed = 0, float gain = .5f)
    {
        Positive(size, nameof(size));
        // Reports wrong octaves and gains now and not in a tick.
        SeededNoise.Fractal(Vector3.Zero, octaves, seed, gain);
        float scale = 1 / size;
        return Shift(p => amount * SeededNoise.Fractal(Scale(p, scale), octaves, seed, gain), MathF.Abs(amount));
    }

    /// <summary>Move the surface by a function of the place. Positive values take material away.</summary>
    /// <param name="offset">How far the surface moves in. It must return the same value every time, on every runtime.</param>
    /// <param name="most">The largest size of an offset. A value that is too small can leave holes.</param>
    public Sculpture Shift(Func<Vector3, float> offset, float most)
    {
        ArgumentNullException.ThrowIfNull(offset);
        Width(most);
        return new Shifted(this, offset, most);
    }

    /// <summary>Make the shape thicker all around, or thinner with a negative amount.</summary>
    public Sculpture Grow(float amount)
    {
        if (!float.IsFinite(amount)) throw new ArgumentOutOfRangeException(nameof(amount));
        return new Shifted(this, _ => -amount, MathF.Abs(amount));
    }

    public Sculpture Move(Vector3 offset) => Pose(offset, Quaternion.Identity);

    /// <summary>Turn around the origin.</summary>
    public Sculpture Turn(Quaternion rotation) => Pose(Vector3.Zero, rotation);

    private Sculpture Pose(Vector3 offset, Quaternion rotation)
    {
        if (!Physics3D.Finite(offset)) throw new ArgumentOutOfRangeException(nameof(offset));
        if (!RigidMath.Finite(rotation) || !(rotation.LengthSquared() > 0)) throw new ArgumentOutOfRangeException(nameof(rotation));
        return new Placed(this, offset, RigidMath.Normalize(rotation), Vector3.One);
    }

    /// <summary>Resize from the origin, by another factor along each axis if you like. A stretched sphere is an ellipsoid.</summary>
    public Sculpture Stretch(Vector3 factors)
    {
        Positive(factors.X, nameof(factors));
        Positive(factors.Y, nameof(factors));
        Positive(factors.Z, nameof(factors));
        return new Placed(this, Vector3.Zero, Quaternion.Identity, factors);
    }

    /// <summary>Give the whole shape a material from 0 to 255. Shapes have material 0 until then.</summary>
    public Sculpture As(byte material) => new Painted(this, null, material);

    /// <summary>Give the part of this shape that lies within another one a material, for veins, layers and ore.</summary>
    public Sculpture Paint(Sculpture where, byte material)
    {
        ArgumentNullException.ThrowIfNull(where);
        return new Painted(this, where, material);
    }

    private static void Positive(float value, string name)
    {
        if (!(value > 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(name);
    }

    private static void Width(float value)
    {
        if (!(value >= 0) || !float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), "Expected a width of zero or more.");
    }

    // How much two surfaces that differ by this distance swell where they meet.
    private static float Swell(float difference, float blend)
    {
        if (!(difference < blend)) return 0;
        float h = (blend - difference) / blend;
        return h * h * blend * .25f;
    }

    private sealed class Shape(Func<Vector3, float> distance, Vector3 min, Vector3 max, float steepness = 1) : Sculpture
    {
        public Shape(Func<Vector3, float> distance, Vector3 half) : this(distance, -half, half) { }

        public override SculpturePoint At(Vector3 position) => new(distance(position), 0);
        public override (Vector3 Min, Vector3 Max) Bounds => (min, max);

        internal override (float Low, float High) Range(Vector3 center, float radius)
        {
            float d = distance(center);
            return (d - radius * steepness, d + radius * steepness);
        }
    }

    private sealed class Solid(float distance) : Sculpture
    {
        public override SculpturePoint At(Vector3 position) => new(distance, 0);
        public override (Vector3 Min, Vector3 Max) Bounds => (-Endless, Endless);
        internal override (float Low, float High) Range(Vector3 center, float radius) => (distance, distance);
    }

    private sealed class Bar : Sculpture
    {
        private readonly Vector3 _from, _along;
        private readonly float _square, _start, _grow, _steep;

        public Bar(Vector3 from, Vector3 to, float start, float end)
        {
            (_from, _along, _start, _grow) = (from, to - from, start, end - start);
            _square = Dot(_along, _along);
            // A cone's radius adds to how fast the distance changes.
            _steep = _square > 0 ? 1 + MathF.Abs(_grow) / MathF.Sqrt(_square) : 1;
            Bounds = (Vector3.Min(from - new Vector3(start), to - new Vector3(end)), Vector3.Max(from + new Vector3(start), to + new Vector3(end)));
        }

        public override (Vector3 Min, Vector3 Max) Bounds { get; }

        public override SculpturePoint At(Vector3 position)
        {
            var p = position - _from;
            float t = _square > 0 ? Math.Clamp(Dot(p, _along) / _square, 0, 1) : 0;
            return new(Length(p - Scale(_along, t)) - (_start + _grow * t), 0);
        }

        internal override (float Low, float High) Range(Vector3 center, float radius)
        {
            float d = Distance(center);
            return (d - radius * _steep, d + radius * _steep);
        }
    }

    // The two nearest shapes decide, so the order does not matter and far ones can be left out.
    private sealed class Joined : Sculpture
    {
        private readonly Sculpture[] _shapes;
        private readonly float _blend;

        public Joined(Sculpture[] shapes, float blend)
        {
            (_shapes, _blend) = (shapes, blend);
            var (min, max) = shapes[0].Bounds;
            foreach (var shape in shapes) (min, max) = (Vector3.Min(min, shape.Bounds.Min), Vector3.Max(max, shape.Bounds.Max));
            var swell = new Vector3(blend * .25f);
            Bounds = (min - swell, max + swell);
        }

        public override (Vector3 Min, Vector3 Max) Bounds { get; }

        public override SculpturePoint At(Vector3 position)
        {
            var near = new SculpturePoint(float.PositiveInfinity, 0);
            float next = float.PositiveInfinity;
            foreach (var shape in _shapes)
            {
                var at = shape.At(position);
                if (at.Distance < near.Distance) (near, next) = (at, near.Distance);
                else if (at.Distance < next) next = at.Distance;
            }
            return near with { Distance = near.Distance - Swell(next - near.Distance, _blend) };
        }

        internal override (float Low, float High) Range(Vector3 center, float radius)
        {
            float low = float.PositiveInfinity, high = float.PositiveInfinity;
            foreach (var shape in _shapes)
            {
                var (l, h) = shape.Range(center, radius);
                (low, high) = (MathF.Min(low, l), MathF.Min(high, h));
            }
            return (low - _blend * .25f, high);
        }

        internal override Sculpture Focus(Vector3 center, float radius)
        {
            var low = new float[_shapes.Length];
            float high = float.PositiveInfinity;
            for (int i = 0; i < low.Length; i++)
            {
                (low[i], float h) = _shapes[i].Range(center, radius);
                high = MathF.Min(high, h);
            }
            var kept = new List<Sculpture>();
            for (int i = 0; i < low.Length; i++)
                if (low[i] <= high + _blend) kept.Add(_shapes[i].Focus(center, radius));
            return kept.Count == 1 ? kept[0] : new Joined([.. kept], _blend);
        }
    }

    private sealed class Cut(Sculpture shape, Sculpture other, float blend, bool outside) : Sculpture
    {
        public override (Vector3 Min, Vector3 Max) Bounds => outside ? shape.Bounds
            : (Vector3.Max(shape.Bounds.Min, other.Bounds.Min), Vector3.Min(shape.Bounds.Max, other.Bounds.Max));

        public override SculpturePoint At(Vector3 position)
        {
            var a = shape.At(position);
            float b = other.Distance(position);
            if (outside) b = -b;
            return a with { Distance = MathF.Max(a.Distance, b) + Swell(MathF.Abs(a.Distance - b), blend) };
        }

        internal override (float Low, float High) Range(Vector3 center, float radius)
        {
            var a = shape.Range(center, radius);
            var b = Limits(center, radius);
            return (MathF.Max(a.Low, b.Low), MathF.Max(a.High, b.High) + blend * .25f);
        }

        internal override Sculpture Focus(Vector3 center, float radius)
        {
            var near = shape.Focus(center, radius);
            // A cut that stays far away changes nothing.
            return Limits(center, radius).High < shape.Range(center, radius).Low - blend ? near : new Cut(near, other.Focus(center, radius), blend, outside);
        }

        private (float Low, float High) Limits(Vector3 center, float radius)
        {
            var (low, high) = other.Range(center, radius);
            return outside ? (-high, -low) : (low, high);
        }
    }

    private sealed class Shifted(Sculpture shape, Func<Vector3, float> offset, float most) : Sculpture
    {
        public override (Vector3 Min, Vector3 Max) Bounds => (shape.Bounds.Min - new Vector3(most), shape.Bounds.Max + new Vector3(most));

        public override SculpturePoint At(Vector3 position)
        {
            var at = shape.At(position);
            return at with { Distance = at.Distance + offset(position) };
        }

        internal override (float Low, float High) Range(Vector3 center, float radius)
        {
            var (low, high) = shape.Range(center, radius);
            return (low - most, high + most);
        }

        internal override Sculpture Focus(Vector3 center, float radius) => new Shifted(shape.Focus(center, radius), offset, most);
    }

    private sealed class Placed : Sculpture
    {
        private readonly Sculpture _shape;
        private readonly Vector3 _offset, _stretch;
        private readonly Quaternion _rotation, _back;
        private readonly float _least;

        public Placed(Sculpture shape, Vector3 offset, Quaternion rotation, Vector3 stretch)
        {
            (_shape, _offset, _rotation, _back, _stretch) = (shape, offset, rotation, Conjugate(rotation), stretch);
            _least = MathF.Min(stretch.X, MathF.Min(stretch.Y, stretch.Z));
            if (!shape.Finite)
            {
                Bounds = (-Endless, Endless);
                return;
            }
            Vector3 min = Endless, max = -Endless;
            for (int i = 0; i < 8; i++)
            {
                var (a, b) = shape.Bounds;
                var corner = offset + Rotate(rotation, new Vector3((i & 1) == 0 ? a.X : b.X, (i & 2) == 0 ? a.Y : b.Y, (i & 4) == 0 ? a.Z : b.Z) * stretch);
                (min, max) = (Vector3.Min(min, corner), Vector3.Max(max, corner));
            }
            Bounds = (min, max);
        }

        public override (Vector3 Min, Vector3 Max) Bounds { get; }

        private Vector3 Into(Vector3 p)
        {
            p -= _offset;
            if (!_rotation.IsIdentity) p = Rotate(_back, p);
            return new(p.X / _stretch.X, p.Y / _stretch.Y, p.Z / _stretch.Z);
        }

        public override SculpturePoint At(Vector3 position)
        {
            var at = _shape.At(Into(position));
            return at with { Distance = at.Distance * _least };
        }

        internal override (float Low, float High) Range(Vector3 center, float radius)
        {
            var (low, high) = _shape.Range(Into(center), Room(radius));
            return (low * _least, high * _least);
        }

        internal override Sculpture Focus(Vector3 center, float radius) => new Placed(_shape.Focus(Into(center), Room(radius)), _offset, _rotation, _stretch);

        // The same ball seen from inside, with room for rounding.
        private float Room(float radius) => radius / _least * 1.001f;
    }

    private sealed class Painted(Sculpture shape, Sculpture? where, byte material) : Sculpture
    {
        public override (Vector3 Min, Vector3 Max) Bounds => shape.Bounds;

        public override SculpturePoint At(Vector3 position)
        {
            var at = shape.At(position);
            return where is null || where.Distance(position) < 0 ? at with { Material = material } : at;
        }

        internal override (float Low, float High) Range(Vector3 center, float radius) => shape.Range(center, radius);

        internal override Sculpture Focus(Vector3 center, float radius)
        {
            var near = shape.Focus(center, radius);
            if (where is null) return new Painted(near, null, material);
            var (low, high) = where.Range(center, radius);
            return low > 0 ? near : new Painted(near, high < 0 ? null : where.Focus(center, radius), material);
        }
    }
}
