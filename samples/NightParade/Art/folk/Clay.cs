using System.Numerics;
using static System.MathF;

/// <summary>Small helpers that every sculpture shares. Y is up, the body faces +Z and its left is +X.</summary>
static class Forms
{
    public static Vector3 V(float x, float y, float z) => new(x, y, z);
    public static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    public static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    public static float Bell(float x, float w) => Exp(-x * x / (w * w));
    public static float Mix(float a, float b, float t) => a + (b - a) * t;
    /// <summary>Union that melts two shapes into each other over a distance of k.</summary>
    public static float Melt(float a, float b, float k)
    {
        if (k <= 0) return Min(a, b);
        float h = Max(k - Abs(a - b), 0) / k; return Min(a, b) - h * h * k * .25f;
    }
    public static float Hash(int x, int y, int z)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + 1274126177); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215f;
    }
    /// <summary>Value noise from 0 to 1.</summary>
    public static float Noise(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z;
        u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10); w = w * w * w * (w * (w * 6 - 15) + 10);
        float L(int i, int j) => Mix(Hash(x + i, y + j, z), Hash(x + i, y + j, z + 1), w);
        return Mix(Mix(L(0, 0), L(1, 0), u), Mix(L(0, 1), L(1, 1), u), v);
    }
    public static float Cloud(Vector3 p, int octaves = 4)
    {
        float sum = 0, gain = .5f, all = 0; for (int i = 0; i < octaves; i++) { sum += gain * Noise(p); all += gain; gain *= .5f; p = p * 2.03f + new Vector3(7.1f, 3.3f, 5.9f); } return sum / all;
    }
    public static float Cloud(float x, float y, int octaves = 4) => Cloud(new Vector3(x, y, .5f), octaves);
    public static Vector3 Flip(Vector3 p, float side) => p with { X = p.X * side };
    /// <summary>A smooth curve through points given at growing parameters.</summary>
    public static Func<float, float> Curve(params (float X, float Y)[] k) => x =>
    {
        if (x <= k[0].X) return k[0].Y; if (x >= k[^1].X) return k[^1].Y;
        int i = 0; while (x > k[i + 1].X) i++;
        float Slope(int j) => j <= 0 || j >= k.Length - 1 ? 0 : ((k[j].Y - k[j - 1].Y) * (k[j + 1].Y - k[j].Y) <= 0 ? 0 : (k[j + 1].Y - k[j - 1].Y) / (k[j + 1].X - k[j - 1].X));
        float h = k[i + 1].X - k[i].X, t = (x - k[i].X) / h, t2 = t * t, t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * k[i].Y + (t3 - 2 * t2 + t) * h * Slope(i) + (-2 * t3 + 3 * t2) * k[i + 1].Y + (t3 - t2) * h * Slope(i + 1);
    };
}

/// <summary>A solid shape as the distance to its surface, negative inside, with a ball around everything it can touch.</summary>
abstract class Shape
{
    public Vector3 Center; public float Radius;
    public abstract float At(Vector3 p);
}

/// <summary>A tube through points, each with its own radius. Flat squeezes it along an axis.</summary>
sealed class Tube : Shape
{
    const int Chunk = 5;
    readonly Vector4[] _k; readonly Vector3 _axis; readonly float _flat; readonly Vector4[] _around;
    /// <param name="flat">How thick the tube is along the axis, as a share of its width.</param>
    public Tube(Vector4[] points, int smooth = 1, Vector3 axis = default, float flat = 1)
    {
        _k = smooth <= 1 ? points : Spline(points, smooth); _axis = axis == default ? Vector3.UnitZ : Vector3.Normalize(axis); _flat = flat;
        Vector3 lo = new(9), hi = new(-9); foreach (var q in _k) { lo = Vector3.Min(lo, q.AsVector3() - new Vector3(q.W)); hi = Vector3.Max(hi, q.AsVector3() + new Vector3(q.W)); }
        Center = (lo + hi) / 2; Radius = Vector3.Distance(lo, hi) / 2; _around = new Vector4[(_k.Length - 1 + Chunk - 1) / Chunk];
        for (int c = 0; c < _around.Length; c++) { var few = _k[(c * Chunk)..Math.Min(_k.Length, (c + 1) * Chunk + 1)]; var m = few.Aggregate(Vector4.Zero, (a, b) => a + b).AsVector3() / few.Length; _around[c] = new(m, few.Max(q => Vector3.Distance(q.AsVector3(), m) + q.W)); }
    }
    public static Vector4[] Spline(Vector4[] p, int n)
    {
        var made = new List<Vector4>();
        for (int i = 0; i < p.Length - 1; i++)
        {
            Vector4 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
            for (int j = 0; j < n; j++) { float t = j / (float)n; made.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
        }
        made.Add(p[^1]); return [.. made];
    }
    public override float At(Vector3 p)
    {
        float best = float.MaxValue;
        for (int c = 0; c < _around.Length; c++)
        {
            if (Vector3.Distance(p, _around[c].AsVector3()) - _around[c].W > best) continue;
            for (int i = c * Chunk, end = Math.Min(_k.Length - 1, i + Chunk); i < end; i++) best = Min(best, Piece(p, i));
        }
        return best;
    }
    float Piece(Vector3 p, int i)
    {
            Vector4 a = _k[i], b = _k[i + 1]; var ab = (b - a).AsVector3(); var ap = p - a.AsVector3();
            float l = ab.LengthSquared(), t = l < 1e-12f ? 0 : Math.Clamp(Vector3.Dot(ap, ab) / l, 0, 1); var o = ap - ab * t; float r = a.W + (b.W - a.W) * t, d;
            if (_flat != 1) { o += _axis * (Vector3.Dot(o, _axis) * (1 / _flat - 1)); d = o.Length() - r; d *= d > 0 ? Mixed(o, r) : _flat; }
            else d = o.Length() - r;
            return d;
    }
    float Mixed(Vector3 o, float r) { float k = Abs(Vector3.Dot(o, _axis)) / Max(o.Length(), 1e-6f); return 1 + (_flat - 1) * k; }
}

/// <summary>An egg with three radii.</summary>
sealed class Egg : Shape
{
    readonly Vector3 _r; readonly Quaternion _back; readonly bool _turned;
    public Egg(Vector3 center, Vector3 radii, Quaternion? turn = null)
    {
        Center = center; _r = radii; Radius = Max(radii.X, Max(radii.Y, radii.Z)); _turned = turn != null; _back = Quaternion.Conjugate(turn ?? Quaternion.Identity);
    }
    public override float At(Vector3 p)
    {
        p -= Center; if (_turned) p = Vector3.Transform(p, _back);
        float a = (p / _r).Length(), b = (p / (_r * _r)).Length(); return b < 1e-9f ? -Min(_r.X, Min(_r.Y, _r.Z)) : a * (a - 1) / b;
    }
}

/// <summary>A box with round edges.</summary>
sealed class Slab : Shape
{
    readonly Vector3 _h; readonly float _round; readonly Quaternion _back;
    public Slab(Vector3 center, Vector3 half, float round, Quaternion? turn = null) { Center = center; _h = half - new Vector3(round); _round = round; Radius = half.Length(); _back = Quaternion.Conjugate(turn ?? Quaternion.Identity); }
    public override float At(Vector3 p)
    {
        var q = Vector3.Abs(Vector3.Transform(p - Center, _back)) - _h; return Vector3.Max(q, Vector3.Zero).Length() + Min(Max(q.X, Max(q.Y, q.Z)), 0) - _round;
    }
}

/// <summary>Clay that was shaped in one place and is joined on in another, such as an arm that is lifted away from the body.</summary>
sealed class Joined : Shape
{
    readonly Clay _clay; readonly Matrix4x4 _back;
    public Joined(Clay clay, Matrix4x4 place) { _clay = clay; Matrix4x4.Invert(place, out _back); var (a, b) = clay.Bounds(); Center = Vector3.Transform((a + b) / 2, place); Radius = Vector3.Distance(a, b) / 2 + clay.SkinDepth; }
    public override float At(Vector3 p) => _clay.At(Vector3.Transform(p, _back));
}

/// <summary>Any other shape, given as a function.</summary>
sealed class Free : Shape
{
    readonly Func<Vector3, float> _shape;
    public Free(Vector3 center, float radius, Func<Vector3, float> shape) { Center = center; Radius = radius; _shape = shape; }
    public override float At(Vector3 p) => _shape(p);
}

/// <summary>
/// A lump of clay: shapes are pressed on, cut away and drawn into it, one after the other, as a sculptor would.
/// Distances stay close enough to true ones to follow the surface.
/// </summary>
sealed class Clay
{
    enum Work { Add, Cut, Raise, Press }
    readonly record struct Step(Shape Shape, Work Work, float Soft, float Depth);
    readonly List<Step> _steps = [];
    readonly List<Func<Vector3, float>> _skin = [];
    /// <summary>The most that the skin functions together move the surface.</summary>
    public float SkinDepth { get; private set; }

    public Clay Add(Shape shape, float soft = .02f) { _steps.Add(new(shape, Work.Add, soft, 0)); return this; }
    public Clay Cut(Shape shape, float soft = .01f) { _steps.Add(new(shape, Work.Cut, soft, 0)); return this; }
    /// <summary>Raise a rounded welt over a thin shape, or a groove when the height is negative. It fades over the width.</summary>
    public Clay Raise(Shape shape, float height, float width) { _steps.Add(new(shape, Work.Raise, width, height)); return this; }
    /// <summary>Move the surface outward by a function of the place, within a ball. The shape gives the height, and it must be 0 at the rim.</summary>
    public Clay Press(Shape height) { _steps.Add(new(height, Work.Press, 0, 0)); return this; }
    /// <summary>Move the whole surface outward by a function of the place.</summary>
    public Clay Skin(float most, Func<Vector3, float> by) { _skin.Add(by); SkinDepth += most; return this; }

    public Clay Ball(Vector3 at, float r, float soft = .02f) => Add(new Egg(at, new(r)), soft);
    public Clay Cone(Vector3 a, Vector3 b, float ra, float rb, float soft = .02f) => Add(new Tube([new(a, ra), new(b, rb)]), soft);
    /// <summary>A muscle: thin at both ends and full in the middle, flattened along an axis.</summary>
    public Clay Muscle(Vector3 a, Vector3 b, float belly, float soft = .015f, Vector3 bow = default, Vector3 axis = default, float flat = 1, float ends = .25f, float peak = .5f)
    {
        var k = new Vector4[9]; for (int i = 0; i < 9; i++)
        {
            float t = i / 8f, s = Sin(PI * Pow(t, Log(.5f) / Log(peak))); k[i] = new(Vector3.Lerp(a, b, t) + bow * Sin(PI * t), belly * (ends + (1 - ends) * Pow(Max(s, 0), .8f)));
        }
        return Add(new Tube(k, 1, axis, flat), soft);
    }
    /// <summary>A line drawn on or into the surface.</summary>
    public Clay Line(float height, float width, params Vector3[] points) => Raise(new Tube([.. points.Select(p => new Vector4(p, 0))], points.Length > 2 ? 5 : 1), height, width);

    public (Vector3 Low, Vector3 High) Bounds()
    {
        Vector3 lo = new(9), hi = new(-9); foreach (var s in _steps) if (s.Work == Work.Add) { lo = Vector3.Min(lo, s.Shape.Center - new Vector3(s.Shape.Radius)); hi = Vector3.Max(hi, s.Shape.Center + new Vector3(s.Shape.Radius)); }
        return (lo, hi);
    }
    /// <summary>The steps that can matter within a ball, so that a place far from the head never asks about the teeth.</summary>
    public int[] Near(Vector3 center, float radius)
    {
        var list = new List<int>(); for (int i = 0; i < _steps.Count; i++) { var s = _steps[i]; if (Vector3.Distance(center, s.Shape.Center) - s.Shape.Radius < radius * 2 + s.Soft + SkinDepth) list.Add(i); }
        return [.. list];
    }
    public float At(Vector3 p, int[]? near = null, bool skin = true)
    {
        float d = 10; int n = near?.Length ?? _steps.Count;
        for (int i = 0; i < n; i++)
        {
            var s = _steps[near == null ? i : near[i]]; float least = Vector3.Distance(p, s.Shape.Center) - s.Shape.Radius;
            if (least > (s.Work == Work.Add ? d + s.Soft : s.Work == Work.Cut ? s.Soft - d : s.Soft)) continue; if (s.Work == Work.Press) { if (Abs(d) < .03f) d -= s.Shape.At(p); continue; }
            float k = s.Shape.At(p);
            switch (s.Work)
            {
                case Work.Add: d = Forms.Melt(d, k, s.Soft); break;
                case Work.Cut: d = -Forms.Melt(-d, k, s.Soft); break;
                case Work.Raise: if (k < s.Soft) { float t = 1 - Max(k, 0) / s.Soft; d -= s.Depth * t * t * (3 - 2 * t); } break;
            }
        }
        if (skin && Abs(d) < .08f) foreach (var f in _skin) d -= f(p);
        return d;
    }
}
