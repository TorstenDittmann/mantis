using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

/// <summary>What a found thing is made of. The numbers are those of the surface.</summary>
internal enum Stuff { Bark, Straw, Clay, Lacquer, Paper, Rope, Stone, Wood, Ink, Leaf, Cone, Mask, Black, Rice, Bronze, Hair, Feather, Down, Comb, Fluff, Frog, Brown }

/// <summary>Hands that make small things: they turn on a wheel, twist, bind, carve and strew. Everything ends in one mesh.</summary>
internal sealed class Craft
{
    public static ShaderMaterial Look => field ??= Assets.Load(typeof(Craft).Assembly).Surface("hounds_find").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f), new MaterialState { Blend = MaterialBlend.Opaque });
    private readonly List<Vertex> _points = []; private readonly List<uint> _faces = [];
    private int _count;
    /// <summary>Moves whatever is made from now on.</summary>
    public Matrix4x4 Place = Matrix4x4.Identity;
    /// <summary>How finely everything is made, and how many metres a thing must have to be made at all.</summary>
    public float Detail = 1, Least, Broad = 1; // Broad: where few leaves stand for many, each is wider.

    private static Vector3 Round(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    public float Dice(int salt = 0) => Roll(_count, salt);
    public static float Roll(int i, int salt) { uint h = (uint)i * 747796405u + (uint)salt * 2891336453u + 77u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16; return h / 4294967296f; }
    private static Vector4 Dye(Stuff what, float age, float own, float clean = 1) => new((int)what / 20f, age, own, clean);
    /// <param name="bare">Without its surface, for a tool that has none.</param>
    public Mesh Done(bool bare = false) => new([.. _points], [.. _faces]) { Shading = bare ? null : Look };
    private uint Point(Vector3 p, Vector3 n, Vector4 dye, Vector2 uv)
    {
        p = Vector3.Transform(p, Place); _points.Add(new(p, Vector3.Normalize(Vector3.TransformNormal(n, Place)), dye, uv)); return (uint)_points.Count - 1;
    }

    /// <summary>A net of points whose normals come from its shape.</summary>
    public Craft Net(int wide, int high, bool round, Func<float, float, Vector3> at, Func<float, float, Vector4> dye, Func<float, float, Vector2> uv, bool flip = false, bool both = false, int rows = 3)
    {
        _count++; int Fewer(int n, int least) => Math.Min(n, Math.Max(least, (int)MathF.Round(n * Detail))); wide = Fewer(wide, round ? 3 : 1); high = Fewer(high, high > 4 ? rows : 1);
        var p = new Vector3[(wide + 1) * (high + 1)]; uint first = (uint)_points.Count;
        for (int r = 0; r <= high; r++) for (int c = 0; c <= wide; c++) p[r * (wide + 1) + c] = at(round && c == wide ? 0 : c / (float)wide, r / (float)high);
        if (Least > 0) { var low = p.Aggregate(Vector3.Min); if (Vector3.Distance(low, p.Aggregate(Vector3.Max)) < Least) return this; }
        for (int r = 0; r <= high; r++) for (int c = 0; c <= wide; c++)
        {
            int l = c > 0 ? c - 1 : round ? wide - 1 : 0, m = c < wide ? c + 1 : round ? 1 : wide; Vector3 P(int row, int column) => p[Math.Clamp(row, 0, high) * (wide + 1) + column];
            var across = P(r, m) - P(r, l); if (across.LengthSquared() < 1e-12f) { int near = r == 0 ? 1 : high - 1; across = P(near, m) - P(near, l); }
            var n = Vector3.Cross(across, P(r + 1, c) - P(r - 1, c)); n = n.LengthSquared() < 1e-20f ? Vector3.UnitY : Vector3.Normalize(n); float u = c / (float)wide, v = r / (float)high;
            Point(P(r, c), flip ? -n : n, dye(u, v), uv(u, v));
        }
        for (int r = 0; r < high; r++) for (int c = 0; c < wide; c++) { uint a = first + (uint)(r * (wide + 1) + c), b = a + (uint)wide + 1; _faces.AddRange(flip ? [a, b, b + 1, a, b + 1, a + 1] : [a, a + 1, b + 1, a, b + 1, b]); if (both) _faces.AddRange(flip ? [a, b + 1, b, a, a + 1, b + 1] : [a, b + 1, a + 1, a, b, b + 1]); }
        return this;
    }

    /// <summary>A stalk, a twig or a cord through some points.</summary>
    public Craft Stalk(Stuff what, Vector3[] way, float from, float to, int sides = 5, float age = .7f, int each = 3)
    {
        float own = Dice(1), total = 0; for (int i = 1; i < way.Length; i++) total += Vector3.Distance(way[i - 1], way[i]);
        Vector3 At(float t) { t = Math.Clamp(t, 0, 1) * (way.Length - 1); int i = Math.Min((int)t, way.Length - 2); t -= i; Vector3 a = way[Math.Max(0, i - 1)], b = way[i], c = way[i + 1], d = way[Math.Min(way.Length - 1, i + 2)]; return Round(a, b, c, d, t); }
        var up = Vector3.Normalize(Vector3.Cross(way[^1] - way[0] + new Vector3(1e-4f, 2e-4f, 3e-4f), Abs(way[^1].Y - way[0].Y) > .6f * total ? Vector3.UnitX : Vector3.UnitY));
        return Net(sides, (way.Length - 1) * each, true, (u, v) =>
        {
            var p = At(v); var along = Vector3.Normalize(At(v + .02f) - At(v - .02f)); var side = Vector3.Normalize(Vector3.Cross(along, up)); var top = Vector3.Cross(side, along); var (s, c) = SinCos(u * Tau); return p + (side * c + top * s) * (from + (to - from) * v);
        }, (_, _) => Dye(what, age, own), (u, v) => new(u * Tau * from, v * total), true);
    }
    public Craft Stalk(Stuff what, Vector3 a, Vector3 b, float from, float to, int sides = 5, float age = .7f) => Stalk(what, [a, b], from, to, sides, age, 1);

    /// <summary>Two or three strands turned around each other.</summary>
    public Craft Rope(Vector3[] way, float thick, float age = .6f, float turns = 16, Stuff what = Stuff.Rope, float middle = 1)
    {
        float total = 0; for (int i = 1; i < way.Length; i++) total += Vector3.Distance(way[i - 1], way[i]); int rows = Math.Clamp((int)(total * turns * 5 / (thick * 60)), 24, 160); float twist = total / (thick * 5.2f);
        Vector3 At(float t) { t = Math.Clamp(t, 0, 1) * (way.Length - 1); int i = Math.Min((int)t, way.Length - 2); t -= i; return Round(way[Math.Max(0, i - 1)], way[i], way[i + 1], way[Math.Min(way.Length - 1, i + 2)], t); }
        // From some steps away nobody sees the strands.
        bool one = Detail < .36f; for (int k = 0; k < (one ? 1 : 3); k++)
        {
            float own = Dice(k), shift = k / 3f;
            Net(6, rows, true, (u, v) =>
            {
                (Vector3 P, Vector3 S, Vector3 T) Core(float t) { var along = Vector3.Normalize(At(t + .01f) - At(t - .01f)); var side = Vector3.Normalize(Vector3.Cross(along, Abs(along.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var top = Vector3.Cross(side, along); var (a, b) = SinCos((t * twist + shift) * Tau); float r = thick * float.Lerp(1, middle, Sin(t * PI)); return (At(t) + (side * b + top * a) * r * .5f, side * r, top * r); }
                var (p, x, y) = Core(v); var (s, c) = SinCos(u * Tau); if (one) return At(v) + x * c + y * s; return p + (x * c + y * s) * .56f;
            }, (_, _) => Dye(what, age, own), (u, v) => new(u * thick * 3, v * total), true, rows: 9);
        }
        return this;
    }

    /// <summary>Turned on a wheel: height and radius from the foot to the rim.</summary>
    public Craft Turn(Stuff what, Vector2[] profile, Func<float, float>? age = null, int sides = 40, float wobble = .01f)
    {
        float own = Dice(2); Vector2 At(float t) { t *= profile.Length - 1; int i = Math.Min((int)t, profile.Length - 2); return Vector2.Lerp(profile[i], profile[i + 1], t - i); }
        return Net(sides, (profile.Length - 1) * 3, true, (u, v) => { var q = At(v); var (s, c) = SinCos(u * Tau); float r = q.Y * (1 + wobble * Sin(u * Tau * 2 + own * 9 + v * 3)); return new(c * r, q.X, s * r); }, (_, v) => Dye(what, age?.Invoke(At(v).X) ?? .6f, own), (u, v) => new(u * .3f, At(v).X), true);
    }

    /// <summary>Cut or modelled out of clay, see <see cref="Clay"/>.</summary>
    public Craft Carve(Clay clay, float cell, Func<Vector3, Vector3, (Stuff What, float Age, float Clean)> of)
    {
        _count++; float own = Dice(3); if (Least > 0 && clay.Size.Length() < Least) return this; var hide = clay.Skin(Min(cell / Detail, Max(cell, clay.Size.Length() * .16f))); uint first = (uint)_points.Count;
        for (int i = 0; i < hide.At.Length; i++) { var (p, n) = (hide.At[i], hide.Normal[i]); var (what, age, clean) = of(p, n); Point(p, n, Dye(what, age, own, clean), Abs(n.Z) > .6f ? new(p.X, p.Y) : Abs(n.X) > .6f ? new(p.Z, p.Y) : new(p.X, p.Z)); }
        // Two stuffs meet in a clean edge: a face between them gets points of its own.
        for (int f = 0; f < hide.Faces.Length; f += 3)
        {
            uint a = first + hide.Faces[f], b = first + hide.Faces[f + 1], d = first + hide.Faces[f + 2]; float x = _points[(int)a].Color.X, y = _points[(int)b].Color.X, z = _points[(int)d].Color.X;
            if (x == y && y == z) { _faces.AddRange([a, b, d]); continue; }
            var like = _points[(int)(x == y || x == z ? a : b)].Color; foreach (uint p in (uint[])[a, b, d]) { var old = _points[(int)p]; _faces.Add((uint)_points.Count); _points.Add(old with { Color = old.Color.X == like.X ? old.Color : like }); }
        }
        return this;
    }

    /// <summary>A leaf or a strip of paper that curls. It is seen from both sides.</summary>
    public Craft Leaf(Stuff what, Vector3 at, Vector3 ahead, Vector3 up, float wide, float tall, float curl, float age, bool pointed = true)
    {
        wide *= Broad; float own = Dice(4); ahead = Vector3.Normalize(ahead); var side = Vector3.Normalize(Vector3.Cross(ahead, up)); up = Vector3.Cross(side, ahead);
        return Net(4, 5, false, (u, v) => { float x = u * 2 - 1, w = pointed ? wide * Pow(Sin(PI * Pow(v, .75f) * .98f + .02f), .8f) : wide; return at + side * x * w + ahead * (v * tall) + up * (curl * (x * x * w + (v - .5f) * (v - .5f) * tall)); }, (_, _) => Dye(what, age, own), (u, v) => new((u * 2 - 1) * wide, v * tall), both: true);
    }

    /// <summary>A bundle of straw from one end to the other, tied where <paramref name="waist"/> says.</summary>
    public Craft Sheaf(Vector3 a, Vector3 b, float thick, int count, Func<float, float> waist, float age = .75f)
    {
        var way = Vector3.Normalize(b - a); var x = Vector3.Normalize(Vector3.Cross(way, Abs(way.Z) > .9f ? Vector3.UnitX : Vector3.UnitZ)); var y = Vector3.Cross(x, way); float total = Vector3.Distance(a, b);
        // Fewer and thicker stalks from afar.
        int fewer = Math.Max(Math.Min(count, 9), (int)(count * Min(1, Detail * 1.4f))); float wider = MathF.Sqrt(count / (float)fewer); count = fewer;
        for (int i = 0; i < count; i++)
        {
            float turn = i * 2.39996f, far = Sqrt((i + .5f) / count) * thick, over = (Roll(i, 5) - .3f) * total * .12f, under = (Roll(i, 6) - .3f) * total * .10f; var (s, c) = SinCos(turn); var off = x * c + y * s; float wild = (Roll(i, 7) - .5f) * .25f;
            var points = new Vector3[6]; for (int k = 0; k < 6; k++) { float t = k / 5f; points[k] = a + way * float.Lerp(-under, total + over, t) + off * far * waist(t) + (x * Sin(turn * 3) + y * Cos(turn * 5)) * wild * thick * Abs(t - .5f); }
            Stalk(Stuff.Straw, points, .0021f * wider, .0016f * wider, 3, age - .3f * Roll(i, 8), 1);
        }
        return this;
    }
}
