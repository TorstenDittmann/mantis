using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The regular cave mouths in the walls of the pass, square ones and round ones, with the ramparts and cubes that somebody built around them.
/// The wind that comes out of them carries snow. When they pipe is the business of whoever makes the wind.
/// </summary>
/// <param name="origin">The point of the range that is the origin of the chapter.</param>
internal sealed class Mouths(Vector3 origin) : Place
{
    private const int Shapes = 6; private const float Course = 7.6f, Long = 16;
    private Mesh[]? _meshes; private Instance[][] _all = [];
    /// <summary>The middle of each mouth in the coordinates of the chapter, and the way out of it.</summary>
    public (Vector3 At, Vector3 Out, float Wide)[] All { get => field ??= [.. Plan().Select(p => (p.At - origin + new Vector3(0, 13 * p.Size, 0), p.Out, 15 * p.Size))]; }

    private static float H(int a, int b, int c) => Masonry.Hash(a, b, 5200 + c);

    // They look into the pass from both sides, in uneven rows, and no two rows are at the same height.
    private static List<(int Shape, Vector3 At, Vector3 Out, float Size)> Plan()
    {
        var list = new List<(int, Vector3, Vector3, float)>(); foreach (int side in (ReadOnlySpan<int>)[-1, 1]) for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++)
        {
            int n = row * 9 + i + (side > 0 ? 90 : 0); if (H(n, 1, 0) < (row == 0 ? .25f : .42f)) continue; float z = -900 + i * 265 + 170 * H(n, 1, 1) - 60 * row, up = 34 + row * 118 + 60 * H(n, 1, 2), size = 1 + .9f * H(n, 1, 3) * H(n, 1, 3), y = Range.Height(Range.Gap.X, Range.Gap.Z + z) + up; if (z < -200) y = Range.Height(Range.Gap.X, Range.Gap.Z) + up;
            float Wall(float at) { float x = 120; while (x < 1200 && Range.Height(Range.Gap.X + side * x, Range.Gap.Z + at) < y) x += 3; return x; }
            float far = Wall(z); if (far > 1000) continue; float turn = Math.Clamp((Wall(z + 40) - Wall(z - 40)) / 80, -.7f, .7f); var outward = Vector3.Normalize(new Vector3(-side, 0, turn));
            list.Add(((int)(H(n, 1, 4) * Shapes), new(Range.Gap.X + side * far, y, Range.Gap.Z + z), outward, size));
        }
        // And a few on the way up to it, in the wall that a plane climbs along.
        foreach (var c in Ascent.Caves)
        {
            float y = Range.Gap.Y + c.Y; float Wall(float at) { float x = 900; while (x < 4200 && Range.Height(Range.Gap.X - x, Range.Gap.Z + at) < y) x += 4; return x; }
            float far = Wall(c.Z); if (far > 4100) continue; /* It looks toward whoever comes up the valley. */ float turn = Math.Clamp((Wall(c.Z + 90) - Wall(c.Z - 90)) / 180, .5f, 1.3f); list.Add((c.Shape, new(Range.Gap.X - far, y, Range.Gap.Z + c.Z), Vector3.Normalize(new Vector3(1, 0, turn)), c.Size));
        }
        return list;
    }

    // One mouth in metres: the middle of its sill is the origin, and it looks along +Z.
    private static (Vertex[] Vertices, uint[] Order) Build(int shape)
    {
        var v = new List<Vertex>(); var o = new List<uint>(); float R(int k) => H(shape, 7, 20 + k); bool round = shape % 2 == 1; float half = 13 + 3 * R(0), high = round ? 11 + 4 * R(1) : 24 + 5 * R(1), wide = half + 20 + 14 * R(2), top = high + (round ? half : 0) + 14 + 12 * R(3); const float Deep = 150, Out = 74;
        // How thick the frost is: a crust around the mouth, and less of it with every metre.
        float Rime(Vector3 p) { if (p.Z < Out - 6 && MathF.Abs(p.X) < half + 1) return 2.18f; float x = MathF.Abs(p.X), y = p.Y, off = round && y > high ? MathF.Max(0, new Vector2(x, y - high).Length() - half) : new Vector2(MathF.Max(0, x - half), MathF.Max(MathF.Max(0, y - high), -y * .7f)).Length(); return 2 + .98f * MathF.Exp(-off / 13); }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float shade, float kind, Vector2 uv, float size = .98f) { var n = Vector3.Cross(b - a, d - a); if (n.LengthSquared() < 1e-8f) return; n = Vector3.Normalize(n); uint k = (uint)v.Count; v.Add(new(a, n, new(shade, kind, Rime(a), 1), uv)); v.Add(new(b, n, new(shade, kind, Rime(b), 1), uv + new Vector2(size, 0))); v.Add(new(c, n, new(shade, kind, Rime(c), 1), uv + new Vector2(size))); v.Add(new(d, n, new(shade, kind, Rime(d), 1), uv + new Vector2(0, size))); o.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]); }
        // A block of a wall from its four corners, with worn edges that run back into the joint.
        void Block(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 front, int seed, float stands = 0)
        {
            var uv = new Vector2(seed % 97, seed / 97); float push = stands + .5f * (H(seed, shape, 40) - .5f), back = 1.05f; var mid = (a + b + c + d) / 4; Vector3 In(Vector3 p) => p + Vector3.Normalize(mid - p) * (.22f + .25f * H(seed, shape, 41)) + front * push; Vector3 Bk(Vector3 p) => p - front * back; float shade = .72f + .25f * H(seed, shape, 42);
            Vector3 A = In(a), B = In(b), C = In(c), D = In(d); Quad(A, B, C, D, shade, 0, uv); Quad(Bk(a), Bk(b), B, A, .4f, 0, uv); Quad(D, C, Bk(c), Bk(d), .8f, stands > .4f ? 1 : .5f, uv); Quad(Bk(d), Bk(a), A, D, .55f, 0, uv); Quad(B, Bk(b), Bk(c), C, .55f, 0, uv);
        }
        // A wall of blocks from one corner along a way, with whatever is left out.
        void Wall(Vector3 from, Vector3 way, float length, float y0, float y1, int salt, Func<float, float, bool>? gone = null, float ruin = 0)
        {
            var front = Vector3.Cross(way, Vector3.UnitY); int rows = Math.Max(1, (int)MathF.Round((y1 - y0) / Course)); for (int k = 0; k < rows; k++)
            {
                float a = 0; int j = 0; while (a < length - .1f)
                {
                    int seed = salt * 4001 + k * 61 + j++; float b = MathF.Min(length, a + Long * (.6f + .8f * H(seed, shape, 43))); if (length - b < 6) b = length; float low = y0 + (y1 - y0) * k / rows, up = y0 + (y1 - y0) * (k + 1) / rows, m = (a + b) / 2; bool lost = k > rows * (1 - ruin * Range.Noise(m / 13 + salt * 7, shape * 3.3f) * 1.6f); if (!lost && gone?.Invoke(m, (low + up) / 2) != true) { Vector3 P(float s, float y) => from + way * s + new Vector3(0, y, 0); Block(P(a, low), P(b, low), P(b, up), P(a, up), front, seed); }
                    a = b;
                }
            }
        }
        // The front. Its blocks are cut to the opening, and above it they reach from one side to the other.
        float Inner(float y) { float r = half + 1.5f; return round ? y <= high ? r : MathF.Sqrt(MathF.Max(0, r * r - (y - high) * (y - high))) : y < high + 2 ? r : 0; }
        int courses = Math.Max(1, (int)MathF.Round(top / Course)); for (int k = 0; k < courses; k++) foreach (int side in (int[])[-1, 1])
        {
            float low = top * k / courses, up = top * (k + 1) / courses, a = Inner(low), c = !round && low < high ? a : Inner(up), far = wide; bool last = false; for (int j = 0; !last; j++)
            {
                int seed = 4001 + k * 61 + j + (side > 0 ? 30 : 0); float next = far - Long * (.7f + .7f * H(seed, shape, 43)); last = next < MathF.Max(a, c) + 6; float p = last ? a : next, q = last ? c : next; Vector3 P(float x, float y) => new(x * side, y, Out);
                if (k <= courses * (1 - .58f * Range.Noise((far * side + wide) / 13 + 7, shape * 3.3f))) { if (side > 0) Block(P(p, low), P(far, low), P(far, up), P(q, up), Vector3.UnitZ, seed); else Block(P(far, low), P(p, low), P(q, up), P(far, up), Vector3.UnitZ, seed); } far = next;
            }
        }
        // Its two sides and what lies on top.
        Wall(new(wide, 0, Out), -Vector3.UnitZ, Deep, 0, top, 2, null, .36f); Wall(new(-wide, 0, Out - Deep), Vector3.UnitZ, Deep, 0, top, 3, null, .36f);
        float roof = top * .74f; Quad(new(-wide, roof, Out - 1.2f), new(wide, roof, Out - 1.2f), new(wide, roof, Out - Deep), new(-wide, roof, Out - Deep), .9f, 1, new(3, 3)); Quad(new(-wide, 0, Out - 1.1f), new(-half, 0, Out - 1.1f), new(-half, top * .5f, Out - 1.1f), new(-wide, top * .5f, Out - 1.1f), .1f, .5f, default); Quad(new(half, 0, Out - 1.1f), new(wide, 0, Out - 1.1f), new(wide, top * .5f, Out - 1.1f), new(half, top * .5f, Out - 1.1f), .1f, .5f, default);
        // The mouth has a frame of great stones, and the passage behind it is as regular as its frame, until one no longer sees it.
        var line = new List<Vector2> { new(half, 0) }; if (round) { line.Add(new(half, high)); for (int i = 1; i <= 12; i++) { float a = MathF.PI * i / 12; line.Add(new(half * MathF.Cos(a), high + half * MathF.Sin(a))); } } else { line.Add(new(half, high)); line.Add(new(-half, high)); } line.Add(new(-half, 0));
        for (int i = 0; i + 1 < line.Count; i++)
        {
            Vector2 p = line[i], q = line[i + 1]; var way = Vector2.Normalize(q - p); var side = new Vector2(way.Y, -way.X); int parts = Math.Max(1, (int)(Vector2.Distance(p, q) / 7)); for (int j = 0; j < parts; j++)
            {
                Vector2 a = Vector2.Lerp(p, q, (float)j / parts), b = Vector2.Lerp(p, q, (j + 1f) / parts); const float Thick = 4.6f; Vector3 F(Vector2 at, float z) => new(at.X, at.Y, z); Vector2 a1 = a + side * Thick, b1 = b + side * Thick; if (!round && i == 1) { if (j == 0) a1 += new Vector2(Thick, 0); if (j == parts - 1) b1 -= new Vector2(Thick, 0); }
                Block(F(a, Out), F(a1, Out), F(b1, Out), F(b, Out), Vector3.UnitZ, 900 + i * 17 + j, 1.7f); for (int k = 0; k < 6; k++) { float z0 = Out + 1.6f - k * 11, z1 = z0 - 11; Quad(F(a, z0), F(b, z0), F(b, z1), F(a, z1), .55f * MathF.Pow(.45f, k), k < 2 ? 0 : .5f, new(i * 5 + j, k)); }
            }
        }
        Quad(new(-half, .3f, Out + 2), new(half, .3f, Out + 2), new(half, .3f, Out - 64), new(-half, .3f, Out - 64), .5f, 1, new(1, 1)); Quad(new(-half, 0, Out - 60), new(half, 0, Out - 60), new(half, high + half, Out - 60), new(-half, high + half, Out - 60), .02f, .5f, default);
        // A rampart before it with a broken parapet, and below that one more.
        float fore = 0, drop = 0; for (int t = 0; t < 2; t++)
        {
            float w = wide * (1.25f + .35f * t), z = Out + 13 + fore, y1 = -drop, y0 = y1 - 15 - 6 * t; Wall(new(-w, 0, z), Vector3.UnitX, w * 2, y0, y1 + 3.4f, 10 + t, (s, y) => y > y1 - 3 && Range.Noise(s / 11 + shape * 5 + t * 9, y / 9) > (y > y1 ? .42f : .66f), 0); Wall(new(w, 0, z), -Vector3.UnitZ, Deep, y0, y1, 12 + t); Wall(new(-w, 0, z - Deep), Vector3.UnitZ, Deep, y0, y1, 14 + t);
            Quad(new(-w, y1, z - .6f), new(w, y1, z - .6f), new(w, y1, z - Deep), new(-w, y1, z - Deep), 1, 1, new(5, 5)); Quad(new(-w, y0, z - 1.05f), new(w, y0, z - 1.05f), new(w, y1, z - 1.05f), new(-w, y1, z - 1.05f), .15f, 0, default); fore += 15 + 8 * R(5); drop += 15 + 4 * R(6);
        }
        // It rests on walls that step back to the rock below it.
        for (int t = 0; t < 4; t++) { float w = wide * (1.5f - .22f * t), z = Out + 13 + fore - 26 - 17 * t, y1 = -drop - 4 - 19 * t, y0 = y1 - 21; Wall(new(-w, 0, z), Vector3.UnitX, w * 2, y0, y1 + 3, 60 + t, null, 0); Wall(new(w, 0, z), -Vector3.UnitZ, Deep - 20 * t, y0, y1 + 3, 64 + t); Wall(new(-w, 0, z - Deep + 20 * t), Vector3.UnitZ, Deep - 20 * t, y0, y1 + 3, 68 + t); Quad(new(-w, y0, z - 1), new(w, y0, z - 1), new(w, y1 + 3, z - 1), new(-w, y1 + 3, z - 1), .1f, .5f, default); Quad(new(-w, y0, z - Deep), new(w, y0, z - Deep), new(w, y0, z), new(-w, y0, z), .05f, .5f, default); }
        // Cubes that cling to it on both sides.
        for (int i = 0; i < 7; i++)
        {
            float size = 9 + 14 * H(i, shape, 50), x = (i % 2 == 0 ? 1 : -1) * (wide + size * .4f + 34 * H(i, shape, 51)), y = -20 + 62 * H(i, shape, 52), z = Out - 6 - 18 * H(i, shape, 53); float h = size * (1.1f + .9f * H(i, shape, 54));
            Wall(new(x - size, 0, z), Vector3.UnitX, size * 2, y, y + h, 20 + i * 3, null, .2f); Wall(new(x + size, 0, z), -Vector3.UnitZ, 80, y, y + h, 21 + i * 3, null, .2f); Wall(new(x - size, 0, z - 80), Vector3.UnitZ, 80, y, y + h, 22 + i * 3, null, .2f); Quad(new(x - size, y + h * .85f, z - 1), new(x + size, y + h * .85f, z - 1), new(x + size, y + h * .85f, z - 80), new(x - size, y + h * .85f, z - 80), 1, 1, new(9, 9)); Quad(new(x - size, y, z - 1.1f), new(x + size, y, z - 1.1f), new(x + size, y + h * .84f, z - 1.1f), new(x - size, y + h * .84f, z - 1.1f), .04f, .5f, default);
        }
        return ([.. v], [.. o]);
    }

    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world) { foreach (float done in Raise()) yield return done; }
    private IEnumerable<float> Raise()
    {
        var made = new (Vertex[] Vertices, uint[] Order)[Shapes]; foreach (float done in Work.Steps([.. Enumerable.Range(0, Shapes)], Build, made)) yield return .9f * done;
        var look = Megalopolis.Wall(origin); _meshes = [.. made.Select(m => new Mesh(m.Vertices, m.Order) { Shading = look }.Drawn())]; var plan = Plan();
        _all = [.. Enumerable.Range(0, Shapes).Select(s => plan.Where(p => p.Shape == s).Select(p => new Instance(Matrix4x4.CreateScale(p.Size) * Matrix4x4.CreateRotationY(MathF.Atan2(p.Out.X, p.Out.Z)) * Matrix4x4.CreateTranslation(p.At - origin), Vector4.One)).ToArray())]; yield return 1;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_meshes == null) foreach (float _ in Raise()) { } for (int s = 0; s < Shapes; s++) if (_all[s].Length > 0) scene.Batches.Add(new(_meshes![s], _all[s]) { Id = "mouths" });
        // Snow blows out of the four that are nearest.
        if (scene.Atmosphere is not { } air) return; var eye = sight.Eye; float seconds = sight.Seconds; scene.Atmosphere = air with { Volumes = [.. air.Volumes, .. All.Where(m => Vector3.Distance(m.At, eye) < 1500).OrderBy(m => Vector3.DistanceSquared(m.At, eye)).Take(4).Select(m => new FogVolume(m.At + m.Out * (m.Wide * 6.4f + 8 * MathF.Sin(seconds * .7f + m.At.Z)), m.Wide * 4, .0028f, new(.95f)) { Drift = m.Out * 9, Billows = 1 })] };
    }
}
