using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What lies beside the notebook on the title: Dyer's compass, his watch and his spectacles. Every shape is turned on a lathe or drawn out of wire here, in
/// real sizes, and the faces are painted from numbers.
/// </summary>
internal static class Keepsakes
{
    // ---- A lathe and a wire

    /// <summary>A place on a profile: how far from the axis, how high, and how deep the teeth of a knurl are there.</summary>
    internal readonly record struct Cut(float R, float Y, float Teeth = 0);

    /// <summary>Turn a profile around Y, from the inside below to the inside above. Corners sharper than 40 degrees stay sharp.</summary>
    internal static Mesh Turned(ShaderMaterial? look, Cut[] line, int sides = 96, int teeth = 0, float tile = 1)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); var across = new Vector2[line.Length - 1]; for (int k = 0; k + 1 < line.Length; k++) { var d = Vector2.Normalize(new Vector2(line[k + 1].R - line[k].R, line[k + 1].Y - line[k].Y)); across[k] = new(d.Y, -d.X); }
        if (teeth > 0) sides = teeth * 6; float along = 0; Vector2 Out(int seg, int at) { int other = at == seg ? seg - 1 : seg + 1; return other < 0 || other >= across.Length || Vector2.Dot(across[seg], across[other]) < .766f ? across[seg] : Vector2.Normalize(across[seg] + across[other]); }
        for (int k = 0; k + 1 < line.Length; k++)
        {
            uint first = (uint)v.Count; float step = Vector2.Distance(new(line[k].R, line[k].Y), new(line[k + 1].R, line[k + 1].Y)); float wide = Max(line[k].R, line[k + 1].R);
            for (int e = 0; e < 2; e++) for (int i = 0; i <= sides; i++)
            {
                var c = line[k + e]; var n = Out(k, k + e); float a = i / (float)sides * Tau, wave = teeth > 0 && c.Teeth > 0 ? Cos(a * teeth) : 0, slope = teeth > 0 && c.Teeth > 0 ? Sin(a * teeth) * c.Teeth * teeth / c.R : 0, r = c.R + wave * c.Teeth; var (s, o) = SinCos(a);
                var normal = Vector3.Normalize(new Vector3(o, 0, s) * n.X + new Vector3(0, n.Y, 0) + new Vector3(-s, 0, o) * slope * Abs(n.X)); float open = c.Teeth > 0 ? .72f + .28f * wave : 1; v.Add(new(new(o * r, c.Y, s * r), normal, new(1, 1, 1, open), new Vector2(a * wide, along + e * step) * tile));
            }
            for (uint i = 0; i < sides; i++) { uint a = first + i, b = a + 1, c = a + (uint)sides + 1, d = c + 1; ids.AddRange([a, c, b, b, c, d]); } along += step;
        }
        return look == null ? new([.. v], [.. ids]) : new([.. v], [.. ids]) { Shading = look };
    }

    /// <summary>Wire along points, round, and thinner or thicker on the way.</summary>
    internal static Mesh Wire(PbrMaterial? steel, ShaderMaterial? look, Vector3[] way, Func<float, float> thick, bool ring = false, int sides = 14)
    {
        int n = way.Length; var v = new List<Vertex>(); var ids = new List<uint>(); Vector3 At(int k) => ring ? way[(k % n + n) % n] : way[Math.Clamp(k, 0, n - 1)]; int rows = ring ? n + 1 : n; var side = Vector3.Zero; float along = 0;
        for (int k = 0; k < rows; k++)
        {
            var t = Vector3.Normalize(At(k + 1) - At(k - 1)); if (k == 0) side = Vector3.Normalize(Vector3.Cross(t, Abs(t.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); side = Vector3.Normalize(side - t * Vector3.Dot(side, t)); var up = Vector3.Cross(side, t); float r = thick(k / (float)(rows - 1)); if (k > 0) along += Vector3.Distance(At(k), At(k - 1));
            for (int i = 0; i <= sides; i++) { var (s, c) = SinCos(i / (float)sides * Tau); var o = side * c + up * s; v.Add(new(At(k) + o * r, o, Vector4.One, new(along, i / (float)sides * Tau * r))); }
        }
        for (uint k = 0; k + 1 < rows; k++) for (uint i = 0; i < sides; i++) { uint a = k * (uint)(sides + 1) + i, b = a + 1, c = a + (uint)sides + 1, d = c + 1; ids.AddRange([a, c, b, b, c, d]); }
        return look != null ? new([.. v], [.. ids]) { Shading = look } : new([.. v], [.. ids]) { Material = steel };
    }
    private static Vector3[] Smooth(int parts, params Vector3[] p)
    {
        var way = new List<Vector3>(); for (int k = 0; k + 1 < p.Length; k++) for (int i = 0; i < parts; i++) way.Add(Between(p[Math.Max(0, k - 1)], p[k], p[k + 1], p[Math.Min(p.Length - 1, k + 2)], i / (float)parts)); way.Add(p[^1]); return [.. way];
    }
    private static Vector3 Between(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    /// <summary>The round end of a wire: 1 in the middle and 0 one length away.</summary>
    private static float Bead(float t) => Sqrt(Math.Max(0, 1 - t * t));
    private static Vector3[] Ring(float x, float z, int n = 72) => [.. Enumerable.Range(0, n).Select(i => { var (s, c) = SinCos(i / (float)n * Tau); return new Vector3(c * x, 0, s * z); })];

    // ---- Painted faces

    /// <summary>A round face: paper or enamel, with lines, numbers and dirt. Lengths are parts of its radius, and angles go clockwise from the top.</summary>
    private sealed class Dial(Vector3 ground, int seed)
    {
        private const int Size = 1024; private readonly Vector3[] _color = Fill(ground, seed);
        private static Vector3[] Fill(Vector3 ground, int seed)
        {
            var all = new Vector3[Size * Size]; for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) { float u = x * 2f / Size - 1, v = y * 2f / Size - 1, r = Sqrt(u * u + v * v), old = Sheet.Noise(x * .011f + seed, y * .011f) * .6f + Sheet.Noise(x * .05f, y * .05f + seed) * .4f; all[y * Size + x] = ground * (.90f + .12f * old) * Vector3.Lerp(Vector3.One, new(.80f, .70f, .54f), Math.Clamp((r - .72f) * 2.4f + (old - .5f) * .5f, 0, 1)); } return all;
        }
        private void Put(int x, int y, Vector3 ink, float cover) { if ((uint)x < Size && (uint)y < Size && cover > 0) { ref var c = ref _color[y * Size + x]; c = Vector3.Lerp(c, ink, Math.Clamp(cover, 0, 1) * (.86f + .14f * Sheet.Noise(x * .3f, y * .3f))); } }
        private static Vector2 To(float r, float turn) { var (s, c) = SinCos(turn); return new((1 + s * r) * Size / 2, (1 - c * r) * Size / 2); }
        /// <summary>A line that is as wide at its end as <paramref name="end"/>.</summary>
        public Dial Line(Vector2 a, Vector2 b, float wide, float end, Vector3 ink)
        {
            float half = Max(wide, end) * Size / 2 + 2; var low = Vector2.Min(a, b) - new Vector2(half); var high = Vector2.Max(a, b) + new Vector2(half); var way = b - a; float all = Math.Max(.001f, way.LengthSquared());
            for (int y = (int)low.Y; y <= high.Y; y++) for (int x = (int)low.X; x <= high.X; x++) { var p = new Vector2(x + .5f, y + .5f); float t = Math.Clamp(Vector2.Dot(p - a, way) / all, 0, 1), d = Vector2.Distance(p, a + way * t); Put(x, y, ink, (wide + (end - wide) * t) * Size / 4 - d + .5f); } return this;
        }
        public Dial Ray(float turn, float from, float to, float wide, float end, Vector3 ink) => Line(To(from, turn), To(to, turn), wide, end, ink);
        public Dial Circle(float r, float wide, Vector3 ink, float x = 0, float y = 0)
        {
            var m = new Vector2((1 + x) * Size / 2, (1 - y) * Size / 2); float far = r * Size / 2, half = wide * Size / 4; for (int j = (int)(m.Y - far - half - 2); j <= m.Y + far + half + 2; j++) for (int i = (int)(m.X - far - half - 2); i <= m.X + far + half + 2; i++) Put(i, j, ink, half - Abs(Vector2.Distance(new(i + .5f, j + .5f), m) - far) + .5f); return this;
        }
        /// <summary>Words that stand upright toward the rim.</summary>
        public Dial Word(string text, Typeface face, float r, float turn, float size, Vector3 ink, bool upright = false)
        {
            float px = size * Size / 2; var words = TextLayout.Create(text, new(face, px), 4000); var (s, c) = SinCos(upright ? 0 : turn); var at = To(r, turn); float mid = words.Width / 2, high = px * .36f;
            foreach (var glyph in words.Glyphs)
            {
                var shape = glyph.Font.Rasterize(glyph.Glyph, glyph.Size); float left = glyph.X + shape.Left - mid, top = high + shape.Top; if (shape.Width == 0) continue; float reach = (Abs(left) + shape.Width + Abs(top) + shape.Height) + 2;
                for (int y = (int)(at.Y - reach); y <= at.Y + reach; y++) for (int x = (int)(at.X - reach); x <= at.X + reach; x++)
                {
                    float dx = x + .5f - at.X, dy = y + .5f - at.Y, u = dx * c + dy * s - left - .5f, v = -dx * s + dy * c - top - .5f; int i = (int)Floor(u), j = (int)Floor(v); if (i < -1 || j < -1 || i >= shape.Width || j >= shape.Height) continue;
                    float Of(int a, int b) => (uint)a < shape.Width && (uint)b < shape.Height ? shape.Coverage[b * shape.Width + a] : 0; float fu = u - i, fv = v - j; Put(x, y, ink, (Of(i, j) * (1 - fu) + Of(i + 1, j) * fu) * (1 - fv) + (Of(i, j + 1) * (1 - fu) + Of(i + 1, j + 1) * fu) * fv);
                }
            }
            return this;
        }
        public Mesh Mesh(float radius, float y, float rough)
        {
            var pixels = new byte[Size * Size * 4]; for (int i = 0; i < _color.Length; i++) { var c = Vector3.Clamp(_color[i], Vector3.Zero, Vector3.One); pixels[i * 4] = (byte)(Pow(c.X, 1 / 2.2f) * 255); pixels[i * 4 + 1] = (byte)(Pow(c.Y, 1 / 2.2f) * 255); pixels[i * 4 + 2] = (byte)(Pow(c.Z, 1 / 2.2f) * 255); pixels[i * 4 + 3] = 255; }
            const int n = 96; var v = new Vertex[n + 1]; v[0] = new(new(0, y, 0), Vector3.UnitY, Vector4.One, new(.5f, .5f)); for (int i = 0; i < n; i++) { var (s, c) = SinCos(i / (float)n * Tau); v[i + 1] = new(new(c * radius, y, s * radius), Vector3.UnitY, Vector4.One, new(.5f + c * .5f, .5f + s * .5f)); }
            return new(v, [.. Enumerable.Range(0, n).SelectMany(i => (uint[])[0, (uint)((i + 1) % n + 1), (uint)(i + 1)])]) { Material = new PbrMaterial(Vector4.One, 0, rough), Maps = new SurfaceMaps(new TextureMap(new Atlas(Size, Size, pixels), WrapS: 33071, WrapT: 33071, Anisotropy: 8)), Uv1 = [.. v.Select(p => p.UV)] };
        }
    }
    private static readonly Vector3 Ink = new(.018f, .016f, .015f), Rust = new(.30f, .035f, .018f);
    private static readonly PbrMaterial Steel = new(new(.52f, .50f, .47f, 1), 1, .26f), Blued = new(new(.030f, .045f, .115f, 1), 1, .24f), Bright = new(new(.80f, .78f, .74f, 1), 1, .30f);

    // ---- The three things. Each stands on Y = 0 and its front is +Z.

    /// <summary>A flat hand of a compass or a watch, with a low ridge along its middle. The outline is its half width along the way.</summary>
    private static Mesh Hand(PbrMaterial steel, float y, params (float At, float Half)[] line)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); foreach (float side in (float[])[-1, 1]) { uint first = (uint)v.Count; var n = Vector3.Normalize(new Vector3(side * .35f, 1, 0)); foreach (var (at, half) in line) { v.Add(new(new(0, y + .00022f, -at), n, Vector4.One, default)); v.Add(new(new(side * half, y, -at), n, Vector4.One, default)); } for (uint k = 0; k + 1 < line.Length; k++) { uint a = first + k * 2; ids.AddRange(side > 0 ? [a, a + 1, a + 2, a + 1, a + 3, a + 2] : [a, a + 2, a + 1, a + 1, a + 2, a + 3]); } }
        return new([.. v], [.. ids]) { Material = steel };
    }
    private static Mesh Pane(float radius, float y, float rise) { var line = Enumerable.Range(0, 9).Select(i => new Cut(radius * (1 - i / 8f), y + rise * (1 - (1 - i / 8f) * (1 - i / 8f)))).ToArray(); line[^1] = new(.00001f, y + rise); var shape = Turned(null, line, 64); return new(shape.Vertices, shape.Indices) { Material = new PbrMaterial(new(.96f, .98f, .97f, 1), 0, .04f), Maps = new SurfaceMaps { Transmission = .97f, Ior = 1.5f }, Uv1 = [.. shape.Vertices.Select(p => p.UV)] }; }
    private static Batch Set(Mesh mesh, Matrix4x4 at) => new(mesh, [new Instance(at, Vector4.One)]);
    private static Batch Clear(Mesh mesh, Matrix4x4 at) => new(mesh, [new Instance(at, Vector4.One)]) { Passes = RenderPass.Transparent };

    public static IEnumerable<Batch> Compass(Matrix4x4 at, ShaderMaterial brass)
    {
        const float r = .0285f, k = .00022f; yield return Set(Turned(brass, [new(.0001f, 0), new(.0250f, 0), new(.0270f, .0008f), new(.0280f, .0022f), new(r, .0032f)]), at); yield return Set(Turned(brass, [new(r, .0032f, k), new(r, .0088f, k)], teeth: 150), at);
        yield return Set(Turned(brass, [new(r, .0088f), new(.0282f, .0100f), new(.0274f, .0112f), new(.0262f, .0120f), new(.0250f, .0122f), new(.0243f, .0118f), new(.0240f, .0106f), new(.0238f, .0070f)]), at);
        var dial = new Dial(new(.60f, .47f, .29f), 3); for (int d = 0; d < 360; d += 2) dial.Ray(d * PI / 180, d % 10 == 0 ? .84f : .885f, .93f, d % 10 == 0 ? .011f : .006f, d % 10 == 0 ? .011f : .006f, Ink); dial.Circle(.935f, .006f, Ink).Circle(.545f, .006f, Ink).Circle(.965f, .012f, Ink);
        for (int d = 0; d < 360; d += 30) dial.Word(d.ToString(), Pages.Print, .755f, d * PI / 180, .115f, Ink); for (int i = 0; i < 16; i++) { float turn = i * PI / 8, far = i % 4 == 0 ? .53f : i % 2 == 0 ? .42f : .30f; dial.Ray(turn, .07f, far, i % 4 == 0 ? .105f : .07f, .002f, i % 4 == 0 ? Ink : i % 2 == 0 ? Rust : Ink * 6); }
        foreach (var (name, turn) in ((string, float)[])[("N", 0), ("E", 90), ("S", 180), ("W", 270)]) dial.Word(name, Pages.Print, .635f, turn * PI / 180, .17f, name == "N" ? Rust : Ink); yield return Set(dial.Mesh(.0239f, .0072f, .8f), at);
        // Down here the needle dips and does not know where to point.
        var way = Matrix4x4.CreateRotationX(.045f) * Matrix4x4.CreateRotationY(-.62f) * at; yield return Set(Hand(Blued, .0092f, (0, .0021f), (.0186f, .00004f)), way); yield return Set(Hand(Bright, .0092f, (-.0186f, .00004f), (0, .0021f)), way);
        yield return Set(Turned(brass, [new(.0016f, .0088f), new(.0016f, .0098f), new(.0011f, .0103f), new(.0001f, .0105f)], 24), at);
        // The lid stands open on its hinge.
        var lid = Matrix4x4.CreateTranslation(0, 0, r + .0008f) * Matrix4x4.CreateRotationX(-1.92f) * Matrix4x4.CreateTranslation(0, .0122f, -r - .0008f) * at;
        yield return Set(Turned(brass, [new(.0001f, .0010f), new(.0215f, .0008f), new(.0222f, .0002f), new(.0255f, 0), new(.0266f, -.0010f), new(.0278f, -.0010f), new(r, -.0002f), new(r, .0012f), new(.0276f, .0026f), new(.0240f, .0040f), new(.0150f, .0052f), new(.0001f, .0056f)]), lid);
        foreach (float x in (float[])[-.0052f, 0, .0052f]) yield return Set(Turned(brass, [new(.0001f, -.0024f), new(.0013f, -.0024f), new(.0016f, -.0021f), new(.0016f, .0021f), new(.0013f, .0024f), new(.0001f, .0024f)], 24), Matrix4x4.CreateRotationZ(PI / 2) * Matrix4x4.CreateTranslation(x, .0122f, -r - .0010f) * at);
        // A neck, and the ring for a cord.
        var neck = Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateTranslation(0, .0060f, r - .0006f) * at; yield return Set(Turned(brass, [new(.0032f, 0), new(.0030f, .0014f), new(.0024f, .0020f), new(.0024f, .0044f), new(.0030f, .0050f), new(.0032f, .0062f), new(.0026f, .0072f), new(.0001f, .0074f)], 32), neck);
        yield return Set(Wire(null, brass, Ring(.0074f, .0082f), _ => .00105f, true), Matrix4x4.CreateRotationX(.52f) * Matrix4x4.CreateTranslation(.0004f, .0046f, r + .0116f) * at); yield return Clear(Pane(.0243f, .0113f, .0013f), at);
    }

    public static IEnumerable<Batch> Watch(Matrix4x4 at, ShaderMaterial brass)
    {
        const float r = .0252f; yield return Set(Turned(brass, [new(.0001f, .0002f), new(.0150f, .0002f), new(.0205f, .0010f), new(.0236f, .0026f), new(.0250f, .0046f), new(r, .0060f), new(.0250f, .0074f), new(.0245f, .0080f), new(.0247f, .0084f), new(.0244f, .0096f), new(.0234f, .0104f), new(.0224f, .0104f), new(.0219f, .0098f), new(.0218f, .0080f)]), at);
        var dial = new Dial(new(.70f, .60f, .43f), 8); string[] hours = ["XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI"]; for (int i = 0; i < 12; i++) if (i != 6) dial.Word(hours[i], Pages.Print, .70f, i * PI / 6, .24f, Ink);
        for (int i = 0; i < 60; i++) dial.Ray(i * PI / 30, i % 5 == 0 ? .855f : .885f, .925f, i % 5 == 0 ? .016f : .006f, i % 5 == 0 ? .016f : .006f, Ink); dial.Circle(.925f, .006f, Ink).Circle(.885f, .004f, Ink);
        // The small face for the seconds.
        dial.Circle(.235f, .006f, Ink, 0, -.50f); var small = new Vector2(512, 512 + .50f * 512); for (int i = 0; i < 60; i += 5) { var (s, c) = SinCos(i * PI / 30); var d = new Vector2(s, -c) * 512; dial.Line(small + d * .195f, small + d * .235f, .007f, .007f, Ink); }
        // A hair crack in the enamel, where it once fell.
        dial.Line(new(724, 250), new(760, 330), .0025f, .002f, Ink * 9).Line(new(760, 330), new(742, 420), .002f, .0012f, Ink * 9); yield return Set(dial.Mesh(.0219f, .0082f, .22f), at);
        // Four in the morning and a little more: the last time that anybody heard from Lake.
        Matrix4x4 Turn(float hours12) => Matrix4x4.CreateRotationY(-hours12 * Tau) * at; yield return Set(Hand(Blued, .0088f, (-.0030f, .0004f), (0, .0008f), (.0068f, .00045f), (.0085f, .0013f), (.0118f, .00004f)), Turn((4 + 7 / 60f) / 12)); yield return Set(Hand(Blued, .0092f, (-.0036f, .0004f), (0, .0007f), (.0132f, .00036f), (.0146f, .0009f), (.0192f, .00003f)), Turn(7 / 60f));
        yield return Set(Hand(Blued, .0086f, (-.0014f, .00025f), (0, .0003f), (.0046f, .00005f)), Matrix4x4.CreateRotationY(-2.2f) * Matrix4x4.CreateTranslation(0, 0, .0109f) * at); yield return Set(Turned(brass, [new(.0009f, .0086f), new(.0009f, .0095f), new(.0001f, .0098f)], 20), at);
        var neck = Matrix4x4.CreateRotationX(-PI / 2) * Matrix4x4.CreateTranslation(0, .0060f, -r + .0008f) * at; yield return Set(Turned(brass, [new(.0034f, 0), new(.0028f, .0012f), new(.0026f, .0042f), new(.0030f, .0048f)], 32), neck); yield return Set(Turned(brass, [new(.0030f, .0048f), new(.0038f, .0052f, .00018f), new(.0040f, .0066f, .00020f), new(.0037f, .0084f, .00018f), new(.0024f, .0094f), new(.0001f, .0097f)], teeth: 26), neck);
        yield return Set(Wire(null, brass, [.. Enumerable.Range(0, 40).Select(i => { var (s, c) = SinCos(-.55f + i / 39f * (PI + 1.1f)); return new Vector3(c * .0078f, 0, -s * .0088f); })], _ => .0010f), Matrix4x4.CreateRotationX(-.30f) * Matrix4x4.CreateTranslation(0, .0050f, -r - .0052f) * at); yield return Clear(Pane(.0222f, .0099f, .0020f), at);
        // The chain runs away over the wood. Every other link stands on its edge.
        var way = Smooth(120, new(.001f, .0030f, -.0392f), new(.004f, .0014f, -.0480f), new(-.012f, .0013f, -.0570f), new(-.034f, .0013f, -.0480f), new(-.050f, .0013f, -.0300f), new(-.047f, .0013f, -.0080f), new(-.060f, .0013f, .0080f), new(-.085f, .0013f, .0120f), new(-.120f, .0013f, .0060f)); var links = new List<Instance>(); float gone = 0, next = 0;
        for (int i = 1; i < way.Length; i++) { gone += Vector3.Distance(way[i], way[i - 1]); if (gone < next) continue; next += .00355f; var t = Vector3.Normalize(way[i] - way[i - 1]); bool edge = links.Count % 2 == 1; links.Add(new(Matrix4x4.CreateScale(1, 1, 1) * Matrix4x4.CreateRotationZ(edge ? 1.15f : .22f) * Matrix4x4.CreateRotationY(Atan2(t.X, t.Z)) * Matrix4x4.CreateTranslation(way[i]) * at, Vector4.One)); }
        yield return new(Wire(null, brass, Ring(.00135f, .00245f, 28), _ => .00048f, true, 8), [.. links]);
    }

    /// <param name="plain">Glass that bends no light. One piece that does doubles the shaders of the whole camp, and the picture stops while they are built.</param>
    public static IEnumerable<Batch> Glasses(Matrix4x4 at, bool plain = false)
    {
        // Folded: the lenses lie on top, and the two arms cross below them with their hooks for the ears.
        const float apart = .0325f, r = .0205f, high = .0068f; foreach (float side in (float[])[-1, 1])
        {
            var here = Matrix4x4.CreateRotationZ(side * .05f) * Matrix4x4.CreateTranslation(side * apart, high, 0) * at; yield return Set(Wire(Steel, null, Ring(r, r * .96f), _ => .00085f, true), here); var lens = Pane(r - .0004f, -.0003f, .0011f); if (plain) lens = new(lens.Vertices, lens.Indices) { Material = new PbrMaterial(new(.75f, .8f, .78f, .13f), 0, .04f) }; yield return Clear(lens, Matrix4x4.CreateScale(1, 1, .96f) * here);
            var hinge = new Vector3(side * (apart + r + .0015f), high - .001f, -.004f); yield return Set(Turned(null, [new(.0001f, -.0022f), new(.0013f, -.0022f), new(.0013f, .0022f), new(.0001f, .0022f)], 20) is var pin ? new Mesh(pin.Vertices, pin.Indices) { Material = Steel } : null!, Matrix4x4.CreateTranslation(hinge) * at);
            float low = side < 0 ? .0010f : .0030f; yield return Set(Wire(Steel, null, Smooth(40, hinge, new(side * .040f, low, -.0040f), new(side * -.010f, low, -.0020f + side * .001f), new(side * -.040f, low, .0010f), new(side * -.056f, low, .0060f), new(side * -.064f, low, .0170f), new(side * -.060f, low, .0275f)), t => t < .55f ? .00085f : .00062f + .0002f * Sin(t * 900) * (t < .9f ? 1 : 0) + .0005f * Bead((t - .975f) / .024f)), at);
        }
        yield return Set(Wire(Steel, null, Smooth(12, new(-apart + r - .0004f, high, -.0030f), new(-.0070f, high + .0010f, -.0068f), new(0, high + .0022f, -.0086f), new(.0070f, high + .0010f, -.0068f), new(apart - r + .0004f, high, -.0030f)), _ => .00095f), at);
    }
}
