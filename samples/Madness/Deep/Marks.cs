using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Things along the way round that somebody who runs remembers, one about every twenty metres, so that running feels like getting somewhere: a broken arch, a slab
/// that leans over the way, columns of ice, the ribs of something huge, a shaft with snow falling through it, a dead one, and a gate with five sides, which is the sign that shows the way home. The middle of the way stays free, and so do the places where the arms come out.
/// </summary>
internal sealed class Marks
{
    /// <summary>Where each of them is, in metres along the way round.</summary>
    public const float Arch = 31, Slab = 47, Ice = 64, Bones = 80, Shaft = 99, Dead = 120, Gate = 146;
    private const float Round = .11f;
    private static Path Way => Burrows.Round;

    // ---- What is cut out of the rock

    private static readonly Vector3 s_shaft = Out(Shaft, 0, 8.6f);
    private static Vector3 Out(float s, float x, float y) => Way.At(s) + Scale(Way.Right(s), x) + new Vector3(0, y, 0);
    /// <summary>The hollows above the way: their middles, half their sizes, and how round they are.</summary>
    public static readonly (Vector3 Middle, Vector3 Half, float Round)[] Hollows = [(s_shaft, new(1.5f, 5.2f, 1.5f), .9f)];
    private static readonly Vector3 s_wall = Out(Ice, 2.3f, 2.4f), s_roof = Out(Ice, 1.1f, 4.6f);
    /// <summary>How much frost has come down the shaft with the air from above.</summary>
    public static float Cold(Vector3 p) { float ice = Math.Clamp((2.7f - MathF.Min(Vector3.Distance(p, s_wall), Vector3.Distance(p, s_roof))) / 1.4f, 0, 1); if (ice > 0) return ice; float x = p.X - s_shaft.X, z = p.Z - s_shaft.Z; return Math.Clamp((3.2f - MathF.Sqrt(x * x + z * z)) / 2, 0, 1) * (p.Y > s_shaft.Y + 6 ? 0 : 1); }

    // ---- Stones

    internal readonly record struct Block(Vector3 At, Vector3 X, Vector3 Y, Vector3 Z, Vector3 Half, float Raw = 0);
    private static Block[]? s_blocks;
    private static Block[] Blocks => s_blocks ??= [.. Lie()];
    /// <summary>A stone in the frame of the way: x to the right, y up. The slope says which way its height points, seen by somebody who runs.</summary>
    private static Block Put(float s, float x, float y, float along, (float X, float Y) slope, float wide, float tall, float deep, float raw = 0)
    {
        var right = Way.Right(s); float size = 1 / MathF.Sqrt(slope.X * slope.X + slope.Y * slope.Y); var up = Scale(right, slope.X * size) + new Vector3(0, slope.Y * size, 0); var side = Scale(right, slope.Y * size) - new Vector3(0, slope.X * size, 0); var way = -Way.Way(s);
        return new(Way.At(s) + Scale(right, x) + new Vector3(0, y, 0) - Scale(way, along), side, up, way, Scale(new Vector3(wide, tall, deep), .5f), raw);
    }
    private static IEnumerable<Block> Lie()
    {
        // The arch. Its crown has come down, and what is left of it lies along the walls.
        for (int k = -1; k <= 1; k += 2)
        {
            yield return Put(Arch, k * 2.05f, .45f, 0, (0, 1), 1.05f, .96f, 1.5f, .3f); yield return Put(Arch, k * 2.10f, 1.38f, .04f, (0, 1), .92f, .90f, 1.38f, .2f); yield return Put(Arch, k * 2.04f, 2.27f, -.03f, (-k * .06f, 1), .96f, .90f, 1.42f, .3f); yield return Put(Arch, k * 1.90f, 3.16f, .03f, (-k * .25f, 1), .94f, .92f, 1.38f, .4f);
        }
        yield return Put(Arch, 1.42f, 3.88f, 0, (-.8f, 1), .94f, .90f, 1.4f, 1); yield return Put(Arch + 1.7f, -1.98f, .30f, 0, (.35f, 1), .8f, .62f, .9f); yield return Put(Arch - 1.6f, 2.0f, .28f, 0, (-.2f, 1), .7f, .6f, .8f);
        // The slab. It has slid off the roof and leans against it.
        yield return Put(Slab, -1.50f, 2.05f, 0, (.36f, 1), 1.75f, 4.7f, .75f, 2.4f); yield return Put(Slab - 1.1f, -1.85f, .45f, 0, (.4f, 1), .9f, 1.0f, .8f, 1.5f); yield return Put(Slab + 2.2f, -2.05f, .25f, 0, (.2f, 1), .7f, .55f, .8f);
    }

    // The gate stands whole: five sides, of which the lowest lies in the floor.
    private static Block[] Beams() => [Put(Gate, 1.74f, 1.21f, 0, (.85f, 2.63f), .62f, 3.4f, 1.1f, 1.1f), Put(Gate, -1.74f, 1.21f, .02f, (-.85f, 2.63f), .62f, 3.4f, 1.1f, 1.1f), Put(Gate, 1.12f, 3.54f, .03f, (-2.23f, 1.62f), .62f, 3.0f, 1.06f, 1.3f), Put(Gate, -1.12f, 3.54f, 0, (2.23f, 1.62f), .62f, 3.0f, 1.1f, 1.1f)];
    private const int Pairs = 6; private static float Rib(int i) => Bones - 2.6f + i * 1.04f;

    public static void Lay(Level level)
    {
        foreach (var b in (Block[])[.. Blocks, .. Beams()]) level.Solid([RigidShape.Box(b.Half)], b.At, Quaternion.CreateFromRotationMatrix(new(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, 0, 0, 0, 1)), Stuff.Stone);
        foreach (float along in s_columns) level.Solid([RigidShape.Box(new(.30f, 2.3f, .30f))], Out(Ice + along, 2.12f, 2.3f), null, Stuff.Ice);
        for (int i = 0; i < Pairs; i++) for (int k = -1; k <= 1; k += 2) if (!Gone(i, k)) level.Solid([RigidShape.Box(new(.21f, 1.2f, .21f))], Out(Rib(i), k * 2.10f, 1.75f), null, Stuff.Stone);
    }
    private static bool Gone(int i, int side) => i == 4 && side < 0 || i == 1 && side > 0;
    private static readonly float[] s_columns = [-1.15f, -.5f, .2f, 1.05f];

    // ---- The picture

    private Batch? _stones, _ice, _bones; private Mesh? _splinter; private static readonly Mesh Flake = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.75f, .82f, .88f, 1), 0, .5f) };
    /// <summary>Every step is a short one, so that a browser goes on drawing.</summary>
    public IEnumerable<float> Load()
    {
        var points = new List<Vertex>(); var order = new List<uint>(); int seed = 0; foreach (var b in Blocks) { Hew(points, order, b, seed++); yield return .3f * seed / Blocks.Length; }
        _stones = new(new Mesh([.. points], [.. order]) { Shading = Burrows.Rock }.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "marks" };
        yield return .32f; points = []; order = []; var random = new Mason(417);
        // Water has run down the wall and frozen: columns that reach the floor, and many that do not.
        foreach (float along in s_columns) { Icicle(points, order, Out(Ice + along, 1.98f, 4.75f), 4.85f, .30f, .34f, random); yield return .36f; }
        for (int i = 0; i < 70; i++) { float x = 2.25f - 2.6f * random.Next() * random.Next(), z = (random.Next() - .5f) * 4.4f, y = x > 1.1f ? 4.72f - (x - 1.1f) * (x - 1.1f) * .75f : 4.74f; Icicle(points, order, Out(Ice + z, x, y + .04f), .1f + (x > 1.5f ? 2.6f : .9f) * (.3f + .7f * random.Next()), .05f + .09f * random.Next(), 0, random); if (i % 10 == 9) yield return .4f; }
        _ice = new(new Mesh([.. points], [.. order]) { Shading = Matter.Round("clearice", new Wear(.2f, 0, .35f), .5f) }.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "marks-ice" };
        // The gate and the ribs are the same stone as the tunnel, and only their edges are pale.
        points = []; order = []; yield return .45f; foreach (var b in Beams()) { Hew(points, order, b, seed++); yield return .5f; }
        for (int i = 0; i < Pairs; i++) for (int k = -1; k <= 1; k += 2) { Grow(points, order, Rib(i), k, Gone(i, k), i); yield return .55f + .4f * i / Pairs; }
        Spine(points, order);
        _bones = new(new Mesh([.. points], [.. order]) { Shading = Burrows.Rock }.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "marks-ribs" };
    }

    // A block with worn edges. Its sides are cut finer near the edges, and pieces are missing. A broken one has a point every few centimetres (fine), which only pays before the feet:
    // the rim of a tower cut like that has more points than the rest of its chapter.
    internal static void Hew(List<Vertex> points, List<uint> order, in Block b, int seed, Vector4? tone = null, float fine = .045f, float worn = Round)
    {
        float round = MathF.Min(worn, .45f * MathF.Min(b.Half.X, MathF.Min(b.Half.Y, b.Half.Z))); Span<float> c = stackalloc float[3]; float[] half = [b.Half.X, b.Half.Y, b.Half.Z];
        for (int axis = 0; axis < 3; axis++) for (int k = -1; k <= 1; k += 2)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3; float cell = b.Raw > 0 ? fine : MathF.Max(.16f, fine * 2.5f); var us = Cuts(half[u], cell); var vs = Cuts(half[v], cell); uint first = (uint)points.Count;
            foreach (float y in vs) foreach (float x in us)
            {
                c[axis] = k * half[axis]; c[u] = x; c[v] = y; Vector3 corner = new(c[0], c[1], c[2]), inner = new(Inside(c[0], half[0]), Inside(c[1], half[1]), Inside(c[2], half[2])), n = Vector3.Normalize(corner - inner);
                float edge = Math.Clamp((corner - inner).Length() / round - 1, 0, 1), gone = SeededNoise.Fractal(corner * 2.1f + new Vector3(seed * 7.3f), 3, 733); corner = inner + n * (round + .02f * gone - edge * .10f * MathF.Max(0, gone + .1f)); if (b.Raw > 0) { float lost = MathF.Max(0, .30f + SeededNoise.Fractal(corner * new Vector3(1.1f, .8f, .9f) + new Vector3(seed * 3.1f), 3, 734)) * 7, whole = MathF.Floor(lost), part = Math.Clamp((lost - whole) * 6, 0, 1); corner -= n * (b.Raw * .024f * (whole + part)); }
                var way = b.X * n.X + b.Y * n.Y + b.Z * n.Z; points.Add(new(b.At + b.X * corner.X + b.Y * corner.Y + b.Z * corner.Z, way, tone is { W: > 0 } own ? own : new(tone?.X ?? (b.Raw >= 1 ? .74f : .66f), 0, 0, 1 - .8f * edge), new(x, y)));
            }
            // Where beds have split off, the light must see the steps.
            if (b.Raw > 0) for (int j = 0; j < vs.Length; j++) for (int i = 0; i < us.Length; i++)
            {
                Vector3 On(int x, int y) => points[(int)first + Math.Clamp(y, 0, vs.Length - 1) * us.Length + Math.Clamp(x, 0, us.Length - 1)].Position; var n = Vector3.Cross(On(i + 1, j) - On(i - 1, j), On(i, j + 1) - On(i, j - 1)) * k; int at = (int)first + j * us.Length + i; if (n.LengthSquared() > 1e-10f) points[at] = points[at] with { Normal = Vector3.Normalize(Vector3.Normalize(n) + points[at].Normal * .35f) };
            }
            for (int j = 0; j + 1 < vs.Length; j++) for (int i = 0; i + 1 < us.Length; i++) { uint a = first + (uint)(j * us.Length + i), e = a + (uint)us.Length; order.AddRange(k > 0 ? [a, a + 1, e + 1, a, e + 1, e] : [a, e + 1, a + 1, a, e, e + 1]); }
        }
        float Inside(float x, float half) => Math.Clamp(x, round - half, half - round);
        float[] Cuts(float half, float fine) { int n = Math.Max(2, (int)(half * 2 / fine)); float flat = half - round; return [-half, -half + round * .3f, -half + round * .65f, .. Enumerable.Range(0, n + 1).Select(i => -flat + 2 * flat * i / n), half - round * .65f, half - round * .3f, half]; }
    }
    // A ridge that has been left standing on the wall. Seen across: how far along the way, how far out of the wall, and how worn. It is broad at its root.
    private const int Across = 17;
    private static (float Along, float Out, float Worn) Ridge(int c) { float u = c / (Across - 1f) * 2 - 1, a = MathF.Abs(u); return (MathF.Sign(u) * (.13f * MathF.Pow(a, .8f) + .34f * MathF.Pow(a, 5)), MathF.Pow(1 - a * a, 1.35f) * (1 - .12f * MathF.Exp(-a * a * 40)), MathF.Exp(-a * a * 9)); }
    // A rib from the floor up the wall to the middle of the roof. One that has broken ends in a stump at both sides.
    private static void Grow(List<Vertex> points, List<uint> order, float s, int side, bool broken, int seed)
    {
        const int Rows = 90; const float Low = 1.35f, Top = Bore.Around / 2;
        Sweep(points, order, Rows, t =>
        {
            float w = Low + (Top - Low) * t, lean = (.22f + .16f * MathF.Sin(seed * 2.4f + side)) * (1 - t) * (1 - t); var (at, into) = Bore.Outline(side * w); float along = s - lean + .05f * SeededNoise.Fractal(new Vector2(t * 5, seed * 7.1f + side), 2, 71);
            float size = .46f * (.86f + .3f * SeededNoise.Fractal(new Vector2(t * 4, seed * 5.3f + side), 3, 72)) * Math.Clamp(t * 9, 0, 1); if (broken) size *= Math.Clamp(MathF.Abs(t - .60f) * 14 - 1.7f + .5f * SeededNoise.Fractal(new Vector2(seed, t * 30), 2, 73), .02f, 1);
            var right = Way.Right(along); return (Way.At(along) + right * at.X + new Vector3(0, at.Y, 0), right * into.X + new Vector3(0, into.Y, 0), Way.Way(along), size, .8f + .5f * (1 - t));
        });
    }
    // What holds the ribs together: a ridge along the middle of the roof, thicker where they meet it.
    private static void Spine(List<Vertex> points, List<uint> order)
    {
        const int Rows = 150; float from = Rib(0) - 1.1f, to = Rib(Pairs - 1) + 1.1f;
        Sweep(points, order, Rows, t =>
        {
            float s = from + (to - from) * t, knot = 0; for (int i = 0; i < Pairs; i++) { float d = s - Rib(i); knot = MathF.Max(knot, MathF.Exp(-d * d * 14)); }
            return (Way.At(s) + new Vector3(0, 2 * Burrows.Half, 0), -Vector3.UnitY, Way.Right(s), (.30f + .26f * knot) * Math.Clamp(MathF.Min(t, 1 - t) * 9, 0, 1), 1);
        });
    }
    private static void Sweep(List<Vertex> points, List<uint> order, int rows, Func<float, (Vector3 At, Vector3 In, Vector3 Along, float Size, float Broad)> cut)
    {
        int first = points.Count; var worn = new float[(rows + 1) * Across];
        for (int r = 0; r <= rows; r++) { var (at, into, along, size, broad) = cut(r / (float)rows); for (int c = 0; c < Across; c++) { var (x, y, edge) = Ridge(c); worn[r * Across + c] = edge * Math.Clamp(size * 3, 0, 1); points.Add(new(at + along * (x * broad) + into * (y * size - .05f), into, Vector4.One, default)); } }
        for (int r = 0; r <= rows; r++) for (int c = 0; c < Across; c++)
        {
            Vector3 On(int y, int x) => points[first + Math.Clamp(y, 0, rows) * Across + Math.Clamp(x, 0, Across - 1)].Position; int k = first + r * Across + c; var into = points[k].Normal; var n = Vector3.Cross(On(r, c + 1) - On(r, c - 1), On(r + 1, c) - On(r - 1, c)); n = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : into; if (Vector3.Dot(n, into) < 0) n = -n;
            points[k] = points[k] with { Normal = n, Color = new(.86f, 0, 0, 1 - .8f * worn[r * Across + c]) };
        }
        for (int r = 0; r < rows; r++) for (int c = 0; c + 1 < Across; c++) { uint a = (uint)(first + r * Across + c), b = a + Across; var p = points[(int)a].Position; bool flip = Vector3.Dot(Vector3.Cross(points[(int)a + 1].Position - p, points[(int)b].Position - p), points[(int)a].Normal) < 0; order.AddRange(flip ? [a, b, a + 1, a + 1, b, b + 1] : [a, a + 1, b, a + 1, b + 1, b]); }
    }
    internal static void Icicle(List<Vertex> points, List<uint> order, Vector3 top, float size, float thick, float foot, Mason random)
    {
        const int Turns = 16; int rows = Math.Max(6, (int)(size / .12f)); uint first = (uint)points.Count; float seed = random.Next() * 50;
        for (int r = 0; r <= rows; r++) for (int a = 0; a <= Turns; a++)
        {
            float t = r / (float)rows, wide = (foot > 0 ? thick + (foot - thick) * t - .10f * MathF.Sin(t * MathF.PI) : thick * MathF.Pow(1 - t, .8f)) * (1 + .06f * MathF.Sin(t * size * 5 + seed)) + (foot > 0 ? .34f * MathF.Exp(-MathF.Max(0, size * (1 - t) - .35f) * 3.2f) + .22f * MathF.Exp(-t * size * 2.5f) : 1.3f * thick * MathF.Exp(-t * size * 11)); var (sin, cos) = MathF.SinCos(a % Turns * MathF.Tau / Turns); wide *= 1 + .55f * SeededNoise.Fractal(new Vector3(cos * 1.1f, t * size * .45f, sin * 1.1f) + new Vector3(seed), 2, 91);
            points.Add(new(top + new Vector3(cos * wide, -t * size, sin * wide), Vector3.Normalize(new(cos, .25f * MathF.Cos(t * size * 6 + seed), sin)), Vector4.One, new(a, t * size)));
        }
        for (int r = 0; r < rows; r++) for (int a = 0; a < Turns; a++) { uint i = first + (uint)(r * (Turns + 1) + a), j = i + Turns + 1; order.AddRange([i, i + 1, j + 1, i, j + 1, j]); }
    }

    public void Draw(Scene scene, in Sight sight, ShaderMaterial rock)
    {
        var eye = sight.Eye; var (s, off) = Way.Near(eye); if (off > 12) return; if (_stones is { } stones) scene.Batches.Add(new(stones.Mesh.WithShading(rock), stones.Instances) { Id = "marks" });
        if (MathF.Abs(s - Ice) < 35) { if (_ice is { } ice) scene.Batches.Add(ice); sight.Lights.Add(LocalLight.Point(Out(Ice, 1.75f, 2.2f), new Vector3(.45f, .70f, .85f) * 9, 8) with { Scatter = 0, Specular = .15f }); }
        // A splinter below the floor keeps the shader of the ice ready, or the picture would stop for it in the middle of the run.
        else if (_ice is { } far) scene.Batches.Add(new(_splinter ??= new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = far.Mesh.Shading }, [new(Matrix4x4.CreateScale(.001f) * Matrix4x4.CreateTranslation(eye + sight.Forward - new Vector3(0, 3, 0)), Vector4.One)]) { Id = "marks-ice" });
        if (_bones is { } pale && (MathF.Abs(s - Bones) < 45 || MathF.Abs(s - Gate) < 45)) scene.Batches.Add(new(pale.Mesh.WithShading(rock), pale.Instances) { Id = "marks-ribs" });
        if (MathF.Abs(s - Shaft) > 35) return;
        // Snow comes down the shaft, from far above, and turns in the draught.
        sight.Lights.Add(LocalLight.Point(s_shaft + new Vector3(0, -1.6f, 0), new Vector3(.52f, .68f, .84f) * 34, 11) with { Scatter = .25f }); var flakes = new List<Instance>();
        for (int i = 0; i < 260; i++) { float a = Hash(i), b = Hash(i + 400), c = Hash(i + 800), fall = (a + sight.Seconds * (.055f + .05f * c)) % 1, y = 12.5f * (1 - fall), turn = b * 6.28f + sight.Seconds * (c - .5f) * 1.2f, wide = MathF.Sqrt(c) * (y > 4.4f ? .95f : .95f + (4.4f - y) * .22f), size = .006f + .010f * b; flakes.Add(new(Matrix4x4.CreateScale(size, size * .5f, size) * Matrix4x4.CreateFromYawPitchRoll(turn * 3, turn * 2, 0) * Matrix4x4.CreateTranslation(Way.At(Shaft) + new Vector3(MathF.Cos(turn) * wide, y, MathF.Sin(turn) * wide)), Vector4.One)); }
        scene.Batches.Add(new(Flake, [.. flakes]) { Id = "shaft-snow", Passes = RenderPass.Color });
        static float Hash(int i) { float x = MathF.Sin(i * 12.9898f) * 43758.547f; return x - MathF.Floor(x); }
    }
}
