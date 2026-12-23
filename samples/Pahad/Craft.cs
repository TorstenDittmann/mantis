using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a face is made of. Art/craft.glsl gives each its grain, sheen and glow.</summary>
internal enum Stuff { Plaster, Wood, Stone, Thatch, Slate, Cloth, Gold, Leaf, Glow, Brick, Skin, Flame, Water, Earth }

/// <summary>
/// Builds models from chipped blocks, posts, bundles and rounded lumps. The color's alpha holds how open a corner is to
/// the sky, and the texture coordinates hold the material and a random number for each part.
/// </summary>
internal sealed class Craft(int seed)
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];
    private readonly Random _random = new(seed);
    private readonly Stack<Matrix4x4> _saved = [];
    public Matrix4x4 At = Matrix4x4.Identity;
    public Stuff Stuff;
    public Vector3 Color = Vector3.One;
    public float Open = 1;

    public int Triangles => _indices.Count / 3;
    public float Next() => _random.NextSingle();
    public float Next(float from, float to) => from + (to - from) * _random.NextSingle();
    public float Wobble(float size) => (_random.NextSingle() * 2 - 1) * size;

    /// <summary>An sRGB hex color as linear light.</summary>
    public static Vector3 Hex(uint rgb)
    {
        static float Linear(uint v) => Pow(v / 255f, 2.2f);
        return new(Linear(rgb >> 16 & 255), Linear(rgb >> 8 & 255), Linear(rgb & 255));
    }

    public Craft With(Stuff stuff, uint rgb, float vary = 0) => With(stuff, Hex(rgb) * (1 + Wobble(vary)));
    public Craft With(Stuff stuff, Vector3 color)
    {
        (Stuff, Color) = (stuff, color);
        return this;
    }

    public IDisposable Move(float x, float y, float z, float turn = 0, float scale = 1) =>
        Move(Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, y, z));
    public IDisposable Move(Matrix4x4 by)
    {
        _saved.Push(At);
        At = by * At;
        return new Back(this);
    }
    private sealed class Back(Craft craft) : IDisposable
    {
        public void Dispose() => craft.At = craft._saved.Pop();
    }

    public void Face(ReadOnlySpan<Vector3> corners, float roll, Vector3? normal = null)
    {
        var (a, b, c) = (Vector3.Transform(corners[0], At), Vector3.Transform(corners[1], At), Vector3.Transform(corners[2], At));
        var n = normal is { } given ? Vector3.Normalize(Vector3.TransformNormal(given, At)) : Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-12f) return;
        n = Vector3.Normalize(n);
        uint first = (uint)_vertices.Count;
        foreach (var p in corners) _vertices.Add(new(Vector3.Transform(p, At), n, new(Color, Open), new((int)Stuff + .5f, roll)));
        for (uint i = 2; i < corners.Length; i++) _indices.AddRange([first, first + i - 1, first + i]);
    }

    /// <summary>A box with chamfered edges. Chip moves its corners a little, as a hand would.</summary>
    public void Box(Vector3 center, Vector3 size, float bevel = .03f, float chip = 0)
    {
        float roll = Next();
        Span<Vector3> corner = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
            corner[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1);
        var half = size / 2;
        bevel = Min(bevel, .45f * Min(half.X, Min(half.Y, half.Z)) * 2);
        // Three points per corner, one on each face that meets there.
        Span<Vector3> p = stackalloc Vector3[24];
        for (int i = 0; i < 8; i++)
        {
            var s = corner[i];
            var o = center + s * half + new Vector3(Wobble(chip), Wobble(chip), Wobble(chip));
            p[3 * i] = o - s * new Vector3(0, bevel, bevel);
            p[3 * i + 1] = o - s * new Vector3(bevel, 0, bevel);
            p[3 * i + 2] = o - s * new Vector3(bevel, bevel, 0);
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int u = 1 << (axis + 1) % 3, v = 1 << (axis + 2) % 3, w = 1 << axis;
            for (int side = 0; side < 2; side++)
            {
                int o = side * w;
                Quad(p[3 * o + axis], p[3 * (o + u) + axis], p[3 * (o + u + v) + axis], p[3 * (o + v) + axis], roll, side == 0);
            }
            if (bevel <= 0) continue;
            // The chamfers along this axis.
            int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
            for (int k = 0; k < 4; k++)
            {
                int o = (k & 1) * u + (k >> 1) * v;
                Quad(p[3 * o + a1], p[3 * (o + w) + a1], p[3 * (o + w) + a2], p[3 * o + a2], roll, k is 0 or 3 ? false : true, center);
            }
        }
        if (bevel <= 0) return;
        for (int i = 0; i < 8; i++) Tri(p[3 * i], p[3 * i + 1], p[3 * i + 2], roll, center);
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float roll, bool flip)
    {
        if (flip) Face([a, d, c, b], roll);
        else Face([a, b, c, d], roll);
    }
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float roll, bool _, Vector3 center)
    {
        bool inward = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + c) / 2 - center) < 0;
        Quad(a, b, c, d, roll, inward);
    }
    private void Tri(Vector3 a, Vector3 b, Vector3 c, float roll, Vector3 center)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - center) < 0) Face([a, c, b], roll);
        else Face([a, b, c], roll);
    }

    /// <summary>A squared beam between two points.</summary>
    public void Beam(Vector3 from, Vector3 to, float width, float height = 0, float bevel = .015f)
    {
        var way = to - from;
        float length = way.Length();
        if (length < 1e-4f) return;
        var z = way / length;
        var x = Vector3.Normalize(Abs(z.Y) > .95f ? Vector3.Cross(Vector3.UnitX, z) : Vector3.Cross(Vector3.UnitY, z));
        var y = Vector3.Cross(z, x);
        var frame = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, from.X + way.X / 2, from.Y + way.Y / 2, from.Z + way.Z / 2, 1);
        using (Move(frame)) Box(default, new(width, height > 0 ? height : width, length), bevel);
    }

    /// <summary>A body turned on a lathe: radius and height from the bottom up. Few sides give a cut look, smooth a round one.</summary>
    public void Turn(ReadOnlySpan<Vector2> profile, int sides, bool smooth = true, float start = 0, float squash = 1)
    {
        float roll = Next();
        for (int i = 1; i < profile.Length; i++)
        {
            var (low, high) = (profile[i - 1], profile[i]);
            var slope = Vector2.Normalize(new(high.Y - low.Y, low.X - high.X));
            for (int s = 0; s < sides; s++)
            {
                float a = start + Tau * s / sides, b = start + Tau * (s + 1) / sides;
                Vector3 P(Vector2 at, float angle) => new(Cos(angle) * at.X, at.Y, -Sin(angle) * at.X * squash);
                Vector3 N(float angle) => new(Cos(angle) * slope.X, slope.Y, -Sin(angle) * slope.X);
                if (!smooth)
                {
                    if (low.X > 1e-4f) Face(high.X > 1e-4f ? [P(low, a), P(low, b), P(high, b), P(high, a)] : [P(low, a), P(low, b), P(high, a)], roll);
                    else Face([P(low, a), P(high, b), P(high, a)], roll);
                    continue;
                }
                uint first = (uint)_vertices.Count;
                foreach (var (at, angle) in (ReadOnlySpan<(Vector2, float)>)[(low, a), (low, b), (high, b), (high, a)])
                    _vertices.Add(new(Vector3.Transform(P(at, angle), At), Vector3.Normalize(Vector3.TransformNormal(N(angle), At)), new(Color, Open), new((int)Stuff + .5f, roll)));
                if (low.X > 1e-4f) _indices.AddRange([first, first + 1, first + 2]);
                if (high.X > 1e-4f) _indices.AddRange([first, first + 2, first + 3]);
            }
        }
    }

    public void Post(Vector3 foot, float height, float radius, int sides = 8, float top = -1) 
    {
        using (Move(foot.X, foot.Y, foot.Z)) Turn([new(radius, 0), new(top < 0 ? radius : top, height), new(0, height)], sides);
    }

    /// <summary>A rounded lump, for animals, pots and heads.</summary>
    public void Ball(Vector3 center, Vector3 radius, int sides = 10, int rings = 6)
    {
        Span<Vector2> profile = stackalloc Vector2[rings + 1];
        for (int i = 0; i <= rings; i++) profile[i] = new(Sin(PI * i / rings), -Cos(PI * i / rings));
        using (Move(Matrix4x4.CreateScale(radius) * Matrix4x4.CreateTranslation(center))) Turn(profile, sides);
    }

    /// <summary>A dry wall of uneven stones along a line on the ground.</summary>
    public void Wall(Vector3 from, Vector3 to, float height, float thick = .34f, uint rgb = 0x9a8f80, float course = .2f)
    {
        var way = to - from;
        float length = way.Length(), turn = Atan2(-way.Z, way.X);
        using (Move(from.X, from.Y, from.Z, turn))
            for (float y = 0; y < height - .02f; y += course)
                for (float x = Next(-.2f, 0); x < length;)
                {
                    float wide = Next(.24f, .5f), end = Min(x + wide, length), begin = Max(x, 0);
                    x += wide;
                    if (end - begin < .07f) continue;
                    With(Stuff.Stone, rgb, .16f);
                    Open = .72f + .28f * Min(1, (y + course) / Max(height, .01f));
                    Box(new((begin + end) / 2, y + course / 2, Wobble(.025f)), new(end - begin - .02f, course - .015f, thick * Next(.88f, 1.08f)), .035f, .018f);
                }
        Open = 1;
    }

    /// <summary>
    /// One slope of a roof, from the eave up to the ridge, laid in rows that overlap like slates or bundles of straw.
    /// The slope runs along X and climbs toward -Z. At is its middle at the eave.
    /// </summary>
    public void Slope(float width, float topWidth, float run, float rise, Stuff stuff, uint rgb, int rows, float tile, float thick)
    {
        float length = Sqrt(run * run + rise * rise), pitch = Atan2(rise, run);
        using (Move(Matrix4x4.CreateRotationX(pitch)))
            for (int row = 0; row < rows; row++)
            {
                float t = (row + .5f) / rows, wide = float.Lerp(width, topWidth, t), deep = length / rows * 1.45f;
                int count = Math.Max(1, (int)Round(wide / tile));
                float each = wide / count, shift = (row & 1) * .5f * each;
                for (int i = 0; i <= count; i++)
                {
                    float left = Max(-wide / 2, -wide / 2 + i * each - shift), right = Min(wide / 2, -wide / 2 + (i + 1) * each - shift);
                    if (right - left < .05f) continue;
                    With(stuff, rgb, stuff == Stuff.Thatch ? .22f : .17f);
                    float ragged = stuff == Stuff.Thatch ? Next(0, .12f) : Next(0, .035f);
                    using (Move(Matrix4x4.CreateRotationX(-.11f - (stuff == Stuff.Thatch ? .05f : 0)) * Matrix4x4.CreateRotationY(Wobble(.02f)) *
                        Matrix4x4.CreateTranslation((left + right) / 2, thick * .7f + Wobble(thick * .12f), -length * t + ragged)))
                        Box(default, new(right - left - (stuff == Stuff.Thatch ? -.03f : .012f), thick, deep), stuff == Stuff.Thatch ? thick * .42f : .012f, stuff == Stuff.Thatch ? .03f : .008f);
                }
            }
    }

    /// <summary>A piece of hanging cloth. The second texture coordinate says how freely each edge moves.</summary>
    public void Hang(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float above, float below)
    {
        var n = Vector3.Normalize(Vector3.TransformNormal(Vector3.Cross(d - a, b - a), At));
        uint first = (uint)_vertices.Count;
        foreach (var (p, free) in (ReadOnlySpan<(Vector3, float)>)[(a, above), (b, above), (c, below), (d, below)])
            _vertices.Add(new(Vector3.Transform(p, At), n, new(Color, Open), new((int)Stuff + .5f, free)));
        _indices.AddRange([first, first + 2, first + 1, first, first + 3, first + 2]);
    }

    /// <summary>A leaf of four points whose light comes from the crown it hangs in, so a tree reads as one soft body.</summary>
    public void Leaf(Vector3 at, Vector3 crown, float size)
    {
        var away = Vector3.Normalize(at - crown + new Vector3(0, .001f, 0));
        var side = Vector3.Normalize(Vector3.Cross(away, new Vector3(Wobble(1), Wobble(1), Wobble(1)) + new Vector3(.01f, .02f, .03f)));
        var along = Vector3.Normalize(Vector3.Cross(side, away) + away * Wobble(.9f) - new Vector3(0, .35f, 0));
        var normal = Vector3.Normalize(away + new Vector3(Wobble(.35f), .35f + Wobble(.3f), Wobble(.35f)));
        Face([at - along * size, at + side * size * .55f - along * size * .1f, at + along * size, at - side * size * .55f - along * size * .1f], Next(), normal);
    }

    public (Vertex[] Vertices, uint[] Indices) Raw() => ([.. _vertices], [.. _indices]);
    public Mesh Mesh(ShaderMaterial shading) => new([.. _vertices], [.. _indices]) { Shading = shading };
}
