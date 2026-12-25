using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What lies open: two pages, how far a hand has written them, and the way they came.</summary>
/// <param name="Left">Names of pages, see <see cref="Pages"/>.</param>
/// <param name="Written">Seconds since the hand began to write.</param>
/// <param name="Turn">How far the leaf has turned, from 0 to 1, and 1 if none is turning.</param>
/// <param name="Back">The leaf turns back toward the front of the book.</param>
internal readonly record struct OpenPages(string Left, string Right, float Written, string? WasLeft = null, string? WasRight = null, float Turn = 1, bool Back = false);

/// <summary>
/// The notebook as a thing: it lies on a table in lamplight, its leaves bend and turn, and pencil shines a little when the light strikes it.
/// Everything outside of play happens on it. The picture depends only on what it is told, so a tool sees what a player sees.
/// </summary>
internal sealed class Desk
{
    /// <summary>Where the pencil points, in pixels of the right page and to the left of it below zero, and the line that it draws under what is chosen.</summary>
    internal readonly record struct Tip(Vector2 At, bool Hand, float Under = 0, float From = 0, float To = 0);
    /// <summary>The size of a page in metres, and how thick the leaves of one side are.</summary>
    public const float Wide = .125f, Tall = .1875f, Thick = .0085f;
    private const int Across = 64, Along = 24;
    private sealed class Leaf(ShaderMaterial plain)
    {
        public readonly Atlas Marks = new(Sheet.Wide, Sheet.Tall, new byte[Sheet.Wide * Sheet.Tall * 4]); public string Name = ""; public Sheet? Sheet; public ShaderMaterial Paper = plain; public float Seed;
    }
    private readonly Pages _pages; private readonly SurfaceShader _paper = Stock.Core.Surface("story_paper");
    private readonly Dictionary<string, Leaf> _leaves = []; private readonly List<string> _used = [];
    private readonly Mesh _cover, _leftStack, _rightStack, _whole, _bitten; private Mesh _pencil => _pages.Bitten ? _bitten : _whole; private readonly (Mesh Board, Matrix4x4 At)[] _table; private readonly Vertex[] _leftFace = Face(), _rightFace = Face(), _frontFace = Face(), _backFace = Face(); private readonly uint[] _faceUp = Weave(false);
    private readonly Batch[] _props; private readonly ShaderMaterial _leather;

    public Desk(Pages pages, Album? album = null)
    {
        (_pages, _album) = (pages, album); Lay(_leftFace, true, 1); Lay(_rightFace, false, 0);
        _leather = Stock.Core.Surface("story_leather").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f)); _cover = Cover(_leather); (_leftStack, _rightStack) = (Stack(true), Stack(false));
        _table = Boards(); _whole = Pencil(); _bitten = Pencil(bitten: true);
        Matrix4x4 On(float x, float z, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, -.0032f, z); var brass = Matter.Of("brass", new Wear(Dirt: .8f, Edges: .85f) { Uneven = .9f, Relief = .6f, Tint = new(.86f, .80f, .74f, 1) }, .6f);
        _props = [.. Keepsakes.Compass(On(.169f, -.040f, -.5f), brass), .. Keepsakes.Watch(On(-.161f, .048f, .4f), brass), .. Keepsakes.Glasses(On(-.200f, -.082f, .5f))];
    }

    // ---- The shape of the book

    /// <summary>How high the open book is at a distance from its spine, from 0 to 1 of a page.</summary>
    private static float Rise(float u) => Thick * (1 - Exp(-u * 16)) * (1 - .10f * u) + .0042f * Sin(PI * Pow(u, .72f)) - .0008f * u;
    /// <summary>Half the height of a leaf at a distance from the spine: its outer corners are round.</summary>
    private static float Half(float u) { const float r = .0062f; float d = r - (1 - u) * Wide; return Tall / 2 - (d > 0 ? r - Sqrt(r * r - d * d) : 0); }
    private static Vertex[] Face() { var v = new Vertex[(Across + 1) * (Along + 1)]; for (int j = 0; j <= Along; j++) for (int i = 0; i <= Across; i++) v[j * (Across + 1) + i] = new(default, Vector3.UnitY, Vector4.One, default); return v; }
    private static uint[] Weave(bool flip)
    {
        var ids = new uint[Across * Along * 6]; int k = 0;
        for (uint j = 0; j < Along; j++) for (uint i = 0; i < Across; i++) { uint a = j * (Across + 1) + i, b = a + 1, c = a + Across + 1, d = c + 1; uint[] q = flip ? [a, b, c, b, d, c] : [a, c, b, b, c, d]; foreach (uint n in q) ids[k++] = n; }
        return ids;
    }

    /// <summary>Lay a leaf: <paramref name="turn"/> 0 rests on the right, 1 on the left, and in between it bends through the air, its free edge first.</summary>
    private static void Lay(Vertex[] face, bool left, float turn)
    {
        Span<Vector2> line = stackalloc Vector2[Across + 1]; Vector2 at = default; bool rests = turn is 0 or 1; float side = turn < .5f ? 1 : -1;
        for (int i = 0; i <= Across; i++)
        {
            float u = i / (float)Across; if (rests) { line[i] = new(side * u * Wide, Rise(u)); continue; }
            line[i] = at + new Vector2(0, Rise(u) * (.6f + .4f * Abs(1 - 2 * turn)) + .0004f); float t = Math.Clamp(turn * 1.55f - .55f * (1 - u) * (1 - u * .3f), 0, 1); t = t * t * (3 - 2 * t); float angle = PI * t; at += new Vector2(Cos(angle), Sin(angle)) * (Wide / Across);
        }
        for (int j = 0; j <= Along; j++) for (int i = 0; i <= Across; i++)
        {
            // The left page runs from its outer edge to the spine, so that both read from left to right.
            int s = left ? Across - i : i; float v = j / (float)Along; var p = line[s]; var a = line[Math.Max(0, s - 1)]; var b = line[Math.Min(Across, s + 1)]; var way = Vector2.Normalize(b - a); var up = left ? new Vector2(way.Y, -way.X) : new Vector2(-way.Y, way.X);
            float curl = rests ? 0 : .010f * Sin(PI * turn) * (v - .5f) * (s / (float)Across); float far = s / (float)Across, z = (v - .5f) * 2 * Half(far), worn = rests ? .0022f * Pow(far, 9) * Pow(Abs(2 * v - 1), 7) * (v > .5f ? 1 : .4f) : 0;
            face[j * (Across + 1) + i] = new(new(p.X, p.Y + curl + worn, z), new(up.X, up.Y, 0), Vector4.One, new(i / (float)Across, z / Tall + .5f));
        }
    }

    private static Mesh Stack(bool left)
    {
        // The leaves below, in bundles that never lie quite on top of each other. The lower ones stand out a little, because the book is open.
        var v = new List<Vertex>(); var ids = new List<uint>(); float side = left ? -1 : 1; const int bundles = 13;
        for (int n = 0; n < bundles; n++)
        {
            float low = n / (float)bundles, high = (n + .92f) / bundles, out1 = .0021f * (1 - low) + .0011f * (Sheet.Noise(n * 3.1f, left ? 4 : 9) - .5f), down = .0016f * (1 - low) + .0012f * (Sheet.Noise(n * 2.3f, left ? 14 : 19) - .5f), shade = .78f + .3f * Sheet.Noise(n * 1.7f, left ? 1 : 2); var tone = new Vector4(shade, shade * (.97f + .03f * low), shade * (.90f + .1f * low), 1);
            // Around the edge: down one side, along the front and up the other one. At each point a lip on top, and the cut below it.
            var rim = new List<(Vector2 At, Vector2 Out, float U)>(); for (int i = 0; i <= Across; i++) { float u = i / (float)Across; rim.Add((new(side * u * (Wide + out1), Half(u) + down), new(side * Math.Clamp((u - .95f) * 20, 0, 1), 1), u)); } for (int i = Across; i >= 0; i--) { float u = i / (float)Across; rim.Add((new(side * u * (Wide + out1), -Half(u) - down), new(side * Math.Clamp((u - .95f) * 20, 0, 1), -1), u)); }
            uint o = (uint)v.Count; foreach (var (at, way, u) in rim)
            {
                var outward = Vector2.Normalize(way); float top = Rise(u) * high, foot = Rise(u) * low, fray = .0002f * (Sheet.Noise(at.X * 900 + n * 7, at.Y * 900) - .5f); var edge = at + outward * fray; var back = at - outward * .004f; if (u < .04f) back.X = at.X; var normal = new Vector3(outward.X, .25f, outward.Y);
                v.Add(new(new(back.X, top - .00002f, back.Y), Vector3.UnitY, tone, default)); v.Add(new(new(edge.X, top - .00002f, edge.Y), Vector3.UnitY, tone, default)); v.Add(new(new(edge.X, top - .00002f, edge.Y), Vector3.Normalize(normal), tone * new Vector4(.86f, .82f, .76f, 1), default)); v.Add(new(new(edge.X, foot, edge.Y), Vector3.Normalize(normal), tone * new Vector4(.55f, .50f, .44f, 1), default));
            }
            for (int i = 0; i < rim.Count - 1; i++) { uint k = o + (uint)i * 4, m = k + 4; foreach (uint q in (uint[])[0, 2]) if (left) ids.AddRange([k + q, k + q + 1, m + q, k + q + 1, m + q + 1, m + q]); else ids.AddRange([k + q, m + q, k + q + 1, k + q + 1, m + q, m + q + 1]); }
        }
        return new([.. v], [.. ids]) { Material = new PbrMaterial(new(.66f, .575f, .43f, 1), 0, .9f) };
    }

    private static Mesh Cover(ShaderMaterial leather)
    {
        // A slab with round corners and edges, worn where hands hold it.
        const float over = .0045f, high = .0032f, round = .010f; var v = new List<Vertex>(); var ids = new List<uint>(); var rim = new List<Vector2>(); float w = Wide + over, h = Tall / 2 + over;
        foreach (var (cx, cz, from) in ((float, float, float)[])[(w - round, h - round, 0), (-w + round, h - round, PI / 2), (-w + round, -h + round, PI), (w - round, -h + round, 3 * PI / 2)]) for (int i = 0; i <= 8; i++) { float a = from + i / 8f * PI / 2; rim.Add(new(cx + Cos(a) * round, cz + Sin(a) * round)); }
        (float In, float Up, float Lean)[] steps = [(0, -high, 0), (0, -.0009f, .1f), (.0004f, -.0003f, .8f), (.0012f, 0, 1.4f), (.012f, 0, PI / 2), (.05f, 0, PI / 2)]; int n = rim.Count;
        foreach (var (inside, up, lean) in steps) for (int i = 0; i < n; i++) { var p = rim[i]; var next = rim[(i + 1) % n] - rim[(i + n - 1) % n]; var outward = Vector2.Normalize(new Vector2(next.Y, -next.X)); var q = p - outward * inside; float corner = Max(0, 1 - (new Vector2(w, h) - Vector2.Abs(p)).Length() / .02f); v.Add(new(new(q.X, up, q.Y), new(outward.X * Cos(lean), Sin(lean), outward.Y * Cos(lean)), new(Math.Clamp(1.1f - inside / .004f, 0, 1) * (.55f + corner), 0, 0, 1), new(q.X, q.Y))); }
        for (int s = 0; s < steps.Length - 1; s++) for (int i = 0; i < n; i++) { uint a = (uint)(s * n + i), b = (uint)(s * n + (i + 1) % n), c = a + (uint)n, d = b + (uint)n; ids.AddRange([a, c, b, b, c, d]); }
        return new([.. v], [.. ids]) { Shading = leather };
    }

    private static (Mesh, Matrix4x4)[] Boards()
    {
        const float deep = .148f; var wood = Matter.Of(Wood, new Wear(Dirt: .55f, Edges: .75f) { Uneven = .9f, Tint = new(.80f, .74f, .70f, 1) }, 2.1f);
        return [.. Enumerable.Range(-4, 9).Select(k => (Matter.Dress(Solid.RoundedBox(new(2.8f, .03f, deep - .0008f), .0016f).Mesh, wood, seed: k * 5 + 23), Matrix4x4.CreateTranslation(0, -.0182f - .0002f * (k & 1), k * deep + .031f)))];
    }
    /// <summary>The surfaces of the table and of the things on it. The title and the pages between the chapters show them, so their groups are always in memory.</summary>
    public static readonly string[] Packs = [Matter.Pack("walnut"), Matter.Pack("brass")]; private const string Wood = "walnut";

    /// <summary>A pencil that points at the origin and lies along +Z from it.</summary>
    /// <param name="bitten">It is Gedney's: chewed down to the wood, with a thread of red wool around its end. He writes with it in chapters 3 and 4, in chapter 10 it lies among what he had in his pockets, and from then on Dyer writes with it.</param>
    internal static Mesh Pencil(bool bitten = false)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); const float r = .0037f;
        Vector4 lead = new(.05f, .05f, .055f, 1), cut = new(.56f, .36f, .19f, 1), paint = new(.155f, .030f, .016f, 1), brass = new(.55f, .40f, .16f, 1), rubber = new(.45f, .16f, .13f, 1);
        (float Z, float R, Vector4 Tone, bool Six)[] rings =
        [(0, .0001f, lead, false), (.0045f, .0010f, lead, false), (.0045f, .0010f, cut, false), (.0180f, r * .94f, cut, false), .. Enumerable.Range(0, 34).Select(k => (.0185f + k * .0365f / 33, r, paint, true)), (.055f, r * 1.05f, brass, false), (.0575f, r * .99f, brass, false), (.060f, r * 1.07f, brass, false), (.0625f, r * .99f, brass, false), (.066f, r * 1.05f, brass, false), (.066f, r * .95f, rubber, false), (.0692f, r * .90f, rubber, false), (.0706f, r * .55f, rubber, false), (.0709f, .0004f, rubber, false)]; const int n = 36;
        for (int k = 0; k < rings.Length; k++) for (int i = 0; i <= n; i++)
        {
            var (z, rad, tone, six) = rings[k]; float a = i / (float)n * Tau, part = (a / (PI / 3)) % 1 - .5f, shape = six ? Cos(PI / 6) / Cos(part * PI / 3) * 1.06f : 1, facet = six ? (Floor(a / (PI / 3) % 6) + .5f) * PI / 3 : a; facet = six ? a + (facet - a) * .8f : a;
            float slope = k is > 0 and <= 3 ? .24f : 0; if (tone == paint)
            {
                // Paint chips off at the ridges and where teeth have been, and time has made it uneven.
                float ridge = 1 - Abs(part) * 2, chew = Exp(-Pow((z - (bitten ? .043f : .047f)) / (bitten ? .012f : .009f), 2)); ridge = 1 - ridge; float chip = Sheet.Noise(a * 5.3f + 3, z * 330) * .6f + Sheet.Noise(a * 11, z * 810) * .4f + .10f * ridge + (bitten ? .42f : .17f) * chew; tone = Vector4.Lerp(paint * (.8f + .4f * Sheet.Noise(a * 3, z * 90)), cut * new Vector4(.72f, .72f, .72f, 1), Math.Clamp((chip - .88f) * 9, 0, 1)); tone.W = 1; rad -= .00035f * chew * Sheet.Noise(a * 5, z * 420); if (bitten) rad -= .0011f * chew * Pow(Sheet.Noise(a * 2.2f + 7, z * 520), 2);
            }
            float scallop = k == 4 ? .0016f * Cos(a * 6) : 0; v.Add(new(new(Cos(a) * rad * shape, Sin(a) * rad * shape + r, z + scallop), Vector3.Normalize(new(Cos(facet), Sin(facet), -slope)), tone, default));
        }
        for (int k = 0; k < rings.Length - 1; k++) for (int i = 0; i < n; i++) { uint a = (uint)(k * (n + 1) + i), b = a + 1, c = a + n + 1, d = c + 1; ids.AddRange([a, b, c, b, d, c]); }
        if (bitten)
        {
            // Four turns of wool below the brass, and the two ends of the knot.
            var red = new Vector4(.42f, .035f, .022f, 1); void Yarn(Vector3[] way) { var yarn = Keepsakes.Wire(null, null, way, t => .00062f, false, 8); uint at = (uint)v.Count; foreach (var p in yarn.Vertices) v.Add(p with { Color = red * new Vector4(new Vector3(.8f + .4f * Sheet.Noise(p.Position.Z * 4000, p.Position.X * 3000)), 1), UV = default }); foreach (uint q in yarn.Indices!) ids.Add(at + q); }
            Yarn([.. Enumerable.Range(0, 97).Select(k => { var (s, c) = SinCos(k / 24f * Tau); return new Vector3(c * (r + .0006f), s * (r + .0006f) + r, .0492f + k * .0046f / 96); })]);
            foreach (float side in (float[])[-1, 1]) Yarn([.. Enumerable.Range(0, 9).Select(k => { float t = k / 8f; return new Vector3(side * (.0012f + .0085f * t), r * 2 + .0009f + .0024f * Sin(t * PI) - (r * 2) * t * t, .0514f + side * .0022f * t - .003f * t * t); })]);
        }
        return new([.. v], [.. ids]) { Material = new PbrMaterial(Vector4.One, 0, bitten ? .55f : .38f) };
    }

    // ---- The pages

    private Leaf Open(string name, bool left)
    {
        string key = (left ? "<" : ">") + name; _used.Remove(key); _used.Add(key); if (_leaves.TryGetValue(key, out var leaf)) { Renew(leaf); return leaf; }
        // Six leaves are enough: two that lie, two that turn, two that are ready.
        if (_leaves.Count >= 6) { string old = _used.First(k => _leaves.ContainsKey(k)); leaf = _leaves[old]; _leaves.Remove(old); _used.Remove(old); }
        else { leaf = new(_paper.CreateMaterial(new PbrMaterial(Vector4.One, 0, .85f))); leaf.Paper = leaf.Paper.With("marks", new TextureMap(leaf.Marks, WrapS: 33071, WrapT: 33071, Anisotropy: 8)); }
        (leaf.Name, leaf.Seed) = (name, 1 + name.GetHashCodeStable() % 97); _leaves[key] = leaf; Renew(leaf); return leaf;
    }
    private void Renew(Leaf leaf) { var sheet = _pages.Get(leaf.Name); if (ReferenceEquals(sheet, leaf.Sheet)) return; leaf.Sheet = sheet; sheet.Pixels.CopyTo(leaf.Marks.Pixels, 0); leaf.Marks.MarkPixelsChanged(); }

    private void Page(Scene scene, in Place at, Vertex[] face, string name, bool left, float written, in OpenPages spread, Tip? tip = null)
    {
        var leaf = Open(name, left); float whole = Max(.01f, leaf.Sheet!.Seconds), before = left ? 0 : Open(spread.Left, true).Sheet!.Seconds; if (name != spread.Left && name != spread.Right) (written, before) = (1e6f, 0);
        float hand = (written - (left ? 0 : Min(before, 1.2f))) / whole; var mood = at.Mood;
        var paper = leaf.Paper.With("leaf", new Vector4(leaf.Seed, Math.Clamp(mood.Damp, 0, .99f) + Floor(Math.Clamp(mood.Snow, 0, 1) * 10) + (at.Gripped ? 100 : 0), mood.Frost, left ? 1 : 0)).With("written", new Vector4(Math.Clamp(hand, 0, 1.1f), Math.Clamp((written - Max(whole, 0) - .4f) * 2, 0, 1), at.Held && tip is { } point ? point.At.X / Sheet.Wide : 0, at.Held && tip is { } rests ? rests.At.Y / Sheet.Tall : 0)).With("pick", tip is { } on ? new Vector4(on.From, on.To, on.Under, 1) / Sheet.Wide : default).With("lies", at.Turn);
        scene.Add(new Mesh(face, _faceUp) { Shading = paper }, [new Instance(at.Matrix, new Vector4(at.Tone, at.Tone, at.Tone, 1))]);
    }

    /// <summary>The camera that reads the book.</summary>
    public static CameraPose Eye(float seconds, float close = 1) => new(new(.0015f * Sin(seconds * .31f), .40f, .150f + .0010f * Sin(seconds * .23f + 1)), new(0, 0, .0045f), .505f);

    private static readonly EnvironmentMap Room = EnvironmentMap.Bake(32, 16, [.. Enumerable.Range(0, 512).Select(i => { float u = (i % 32) / 32f, v = i / 32 / 16f; var cold = new Vector3(.05f, .075f, .11f) * (v < .6f ? 1.1f : .35f); float window = u is > .62f and < .74f && v is > .18f and < .42f ? 1 : 0, warm = Exp(-((u - .30f) * (u - .30f) * 60 + (v - .40f) * (v - .40f) * 40)); return cold + new Vector3(.9f, 1.15f, 1.5f) * window + new Vector3(1.5f, .72f, .24f) * warm; })]);
    private static readonly Matrix4x4 Beside = Matrix4x4.CreateRotationY(-.20f) * Matrix4x4.CreateTranslation(.161f, -.0032f, .022f); private static readonly PbrMaterial Silk = new(new(.30f, .042f, .022f, 1), 0, .72f);
    private const float Askew = -.055f;
    private static readonly Vector3[] Flame = [new(-.0035f, -.006f, .0025f), new(.0040f, -.002f, .0035f), new(-.0030f, .003f, -.0040f), new(.0025f, .008f, -.0020f)];
    private static float Q(float t, float seed) => Sheet.Noise(t, seed) - .5f;

    public void Draw(Scene scene, float aspect, float seconds, in OpenPages spread, Tip? tip = null)
    {
        var mood = _pages.Mood; Light(scene, aspect, seconds, mood); scene.Batches.AddRange(_props); Put(scene, new(Matrix4x4.Identity, mood), spread, tip);
    }

    private void Light(Scene scene, float aspect, float seconds, in Mood mood)
    {
        var pose = Eye(seconds); scene.Batches.Clear(); scene.ViewProjection = pose.ViewProjection(aspect, .02f, 6);
        var day = Vector3.Normalize(new Vector3(.75f, .62f, -.55f)); float flicker = 1 + .055f * Q(seconds * 3.1f, 1) + .035f * Q(seconds * 9.7f, 2) - .22f * Pow(Max(0, Q(seconds * .37f, 3) * 2), 6);
        scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, day, .7f), new(pose.Eye, seconds), new(day, 1), default, default); scene.SunLight = new Vector3(.20f, .28f, .42f) * mood.Day; scene.SunShadows = new SunShadows { Cascades = 1, Distance = 1.2f, Resolution = 2048, Softness = .003f, CasterReach = 1, ContactLength = .006f };
        scene.Environment = new EnvironmentLighting(Room, Intensity: .42f); scene.HdrExposure = 1; scene.ClearColor = new(.004f, .004f, .005f, 1); scene.Atmosphere = null; scene.AmbientOcclusion = new AmbientOcclusion(.9f, .02f); scene.Bloom = new Bloom(1.1f, .3f, .5f, .4f);
        var lamp = new Vector3(-.235f + .004f * Q(seconds * 2.3f, 5), .185f + .003f * Q(seconds * 1.9f, 6), -.215f); // A flame has a size, and so its shadows have soft edges: four points share its light.
        var flame = new Vector3(1, .60f, .27f) * .155f * flicker * mood.Lamp; scene.LocalLights = [.. Flame.Select(part => LocalLight.Point(lamp + part, flame / Flame.Length, 2.2f, shadows: true))];
        foreach (var (board, lies) in _table) scene.Add(board, [new Instance(lies, Vector4.One)]);
    }

    // ---- The end

    private Album? _album; private void Prints(Scene scene, in OpenPages spread, in Matrix4x4 at, float frost) { if (spread.Turn < .92f) return; if (spread.Left.StartsWith("plates:")) _album?.Lie(scene, spread.Left, at, new(Wide, Tall), Rise, frost); if (spread.Right.StartsWith("plates:")) _album?.Lie(scene, spread.Right, at, new(Wide, Tall), Rise, frost, true); }
    private readonly Mitts _old = new(left: false, dye: new(.36f, .34f, .36f), old: true); private Mesh? _leftBoard, _rightBoard, _spine;
    /// <summary>Half the thickness of the closed book, and with it the height at which one half turns over onto the other.</summary>
    private static readonly float Hinge = Enumerable.Range(0, 41).Max(i => Rise(i / 40f)) + .0004f;
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>The last page, at home in Arkham. Dyer closes the book himself, with the hand that he brought back, and it stays on the cover for a while. Then he puts out the lamp.</summary>
    /// <param name="gone">Seconds since the last word.</param>
    /// <param name="shut">Seconds since the hand came.</param>
    public void End(Scene scene, float aspect, float seconds, in OpenPages spread, float gone, float shut, Album album)
    {
        _album = album;
        float lamp = (1 - Ease((shut - LampOut) / .12f)) * (1 - .05f * Max(0, Q(seconds * 2.1f, 9) * 2)); var mood = new Mood(lamp, 1, .12f, 0); Light(scene, aspect, seconds, mood);
        float turn = shut <= 0 ? 0 : Ease((shut - .75f) / 1.05f); turn = PI * turn * (.35f + .65f * turn); var here = new Place(Matrix4x4.Identity, mood, Seconds: seconds); if (turn <= 0) { Put(scene, here, spread, null); if (shut > 0) Close(scene, 0, shut); return; }
        var over = Matrix4x4.CreateTranslation(0, -Hinge, 0) * Matrix4x4.CreateRotationZ(turn) * Matrix4x4.CreateTranslation(0, Hinge, 0); Instance[] lies = [new(Matrix4x4.Identity, Vector4.One)], moves = [new(over, Vector4.One)]; var there = here with { Matrix = over };
        scene.Add(new Mesh((_leftBoard ??= Board(-1)).Vertices, _leftBoard.Indices) { Shading = _leather.With("lies", here.Turn) }, lies); scene.Add(new Mesh((_rightBoard ??= Board(1)).Vertices, _rightBoard.Indices) { Shading = _leather.With("lies", there.Turn) }, moves);
        scene.Add(_leftStack, lies); scene.Add(_rightStack, moves); Page(scene, here, _leftFace, spread.Left, true, spread.Written, spread); Page(scene, there, _rightFace, spread.Right, false, spread.Written, spread);
        Prints(scene, spread, Matrix4x4.Identity, mood.Frost);
        // The back of the book opens out between the two boards.
        float r = Hinge + .0016f; Vector2 to = new(Sin(turn) * r, Hinge - Cos(turn) * r), from = new(0, -.0016f), way = to - from; float wide = way.Length(); if (wide > .001f)
            scene.Add(_spine ??= new Mesh([.. Solid.RoundedBox(new(1, .0030f, Tall + .009f), .0004f).Mesh.Vertices.Select(v => v with { Color = new(.35f, 0, 0, 1), UV = new(v.Position.X * .02f, v.Position.Z) })], Solid.RoundedBox(new(1, .0030f, Tall + .009f), .0004f).Mesh.Indices) { Shading = _leather }, [new(Matrix4x4.CreateScale(wide + .003f, 1, 1) * Matrix4x4.CreateRotationZ(Atan2(way.Y, way.X)) * Matrix4x4.CreateTranslation((from.X + to.X) / 2 + .0008f, (from.Y + to.Y) / 2, 0), Vector4.One)]);
        // The ribbon is caught between the leaves, and the pencil stays where it lay.
        Ribbon(0, seconds); scene.Add(new Mesh(_ribbon, _ribbonFaces) { Material = Silk }, [new(Matrix4x4.CreateTranslation(-.016f * Ease(turn / PI), 0, 0), Vector4.One)]); scene.Add(_pencil, [new(Beside, Vector4.One)]); Close(scene, turn, shut);
    }

    /// <summary>Seconds after the hand comes at which it lets go of the cover, and at which the lamp goes out.</summary>
    private const float LetGo = 7; public const float LampOut = 9.2f;
    // It comes from the right, takes the outer edge, turns the half of the book over and rests on it. Before it goes, it strokes the leather once.
    private void Close(Scene scene, float turn, float shut)
    {
        float come = Ease(shut / .75f) * (1 - Ease((shut - LetGo) / 1.3f)), flat = Ease((turn - .5f) / 1.9f), stroke = Ease((shut - 4.2f) / 1.8f) * flat, reach = Wide + .018f - .096f * flat; var normal = new Vector3(Sin(Max(turn, PI / 2 * .8f)), -Cos(Max(turn, PI / 2 * .8f)), 0);
        var palm = new Vector3(Cos(turn) * reach, Hinge + Sin(turn) * reach, .066f - .004f * flat) + normal * (.007f + .007f * (1 - flat)) + new Vector3(.010f, 0, .022f) * stroke + new Vector3(.20f, .07f, .16f) * (1 - come); if (come <= 0 && shut > LetGo) return;
        var fingers = Vector3.Normalize(new Vector3(-.55f, -.10f * (1 - flat), -1)); var back = Vector3.Normalize(normal - fingers * Vector3.Dot(normal, fingers)); var across = Vector3.Cross(back, -fingers);
        const float thin = .90f; var bar = Matrix4x4.CreateScale(thin) * new Matrix4x4(across.X, across.Y, across.Z, 0, back.X, back.Y, back.Z, 0, -fingers.X, -fingers.Y, -fingers.Z, 0, palm.X, palm.Y, palm.Z, 1); bool rests = turn >= PI * .98f; _old.Draw(scene, bar, palm + new Vector3(.15f, .09f, .22f), rests ? "flat" : "push", rests ? "loose" : "flat", rests ? .5f * Ease((shut - 1.9f) / .8f) : flat, near: false);
    }

    /// <summary>One board of the cover, closed on both sides. <paramref name="side"/> is -1 for the left one.</summary>
    private static Mesh Board(float side)
    {
        const float over = .0045f, high = .0032f, round = .010f, tight = .0008f; var rim = new List<Vector2>(); float w = Wide + over, h = Tall / 2 + over;
        foreach (var (cx, cz, r, from) in ((float, float, float, float)[])[(w - round, h - round, round, 0), (tight, h - tight, tight, PI / 2), (tight, -h + tight, tight, PI), (w - round, -h + round, round, 3 * PI / 2)]) for (int i = 0; i <= 8; i++) { float a = from + i / 8f * PI / 2; rim.Add(new((cx + Cos(a) * r) * side, cz + Sin(a) * r)); }
        if (side < 0) rim.Reverse(); int n = rim.Count; var v = new List<Vertex>(); var ids = new List<uint>(); var middle = new Vector2(side * w / 2, 0);
        (float In, float Up, float Lean)[] steps = [(-1, -high, -PI / 2), (.006f, -high, -PI / 2), (.0012f, -high, -1.4f), (.0004f, -high + .0003f, -.8f), (0, -high + .0009f, -.1f), (0, -.0009f, .1f), (.0004f, -.0003f, .8f), (.0012f, 0, 1.4f), (.006f, 0, PI / 2), (-1, 0, PI / 2)];
        foreach (var (inside, up, lean) in steps) for (int i = 0; i < n; i++)
        {
            var p = rim[i]; var next = rim[(i + 1) % n] - rim[(i + n - 1) % n]; var outward = Vector2.Normalize(new Vector2(next.Y, -next.X)); var q = inside < 0 ? middle : p - outward * inside; float corner = Max(0, 1 - (new Vector2(w, h) - Vector2.Abs(p)).Length() / .02f), edge = Math.Clamp(1.1f - Max(0, inside) / .004f, 0, 1);
            v.Add(new(new(q.X, up, q.Y), new(outward.X * Cos(lean), Sin(lean), outward.Y * Cos(lean)), new(inside < 0 ? 0 : edge * (.55f + corner), 0, 0, 1), new(q.X, q.Y)));
        }
        for (int s = 0; s < steps.Length - 1; s++) for (int i = 0; i < n; i++) { uint a = (uint)(s * n + i), b = (uint)(s * n + (i + 1) % n), c = a + (uint)n, d = b + (uint)n; ids.AddRange([a, c, b, b, c, d]); }
        return new([.. v], [.. ids]);
    }

    /// <summary>Where the book is in the world, and what has become of its paper there.</summary>
    private readonly record struct Place(Matrix4x4 Matrix, Mood Mood, bool Held = false, float Tone = 1, float Seconds = 0, bool Gripped = false)
    {
        /// <summary>How the book is turned, and the clock for the snow. The fourth number of a turn follows from the other three.</summary>
        public Vector4 Turn { get { var q = Quaternion.CreateFromRotationMatrix(Matrix); if (q.W < 0) q = -q; return new(q.X, q.Y, q.Z, Seconds % 600); } }
    }

    /// <summary>The book itself: cover, leaves, what is written on them, and the pencil.</summary>
    /// <param name="wind">How hard the wind pulls at the upper leaves, from 0 to 1.</param>
    private void Put(Scene scene, in Place at, in OpenPages spread, Tip? tip, float wind = 0, float seconds = 0)
    {
        // Shadow maps are far too coarse for a page in the hand. Its own shadows are in its surface.
        int first = scene.Batches.Count; Instance[] here = [new Instance(at.Matrix, Vector4.One)]; scene.Add(new Mesh(_cover.Vertices, _cover.Indices) { Shading = _leather.With("lies", at.Turn) }, here); scene.Add(_leftStack, here); scene.Add(_rightStack, here);
        if (spread.Turn >= 1 || spread.WasLeft == null)
        {
            var (left, right) = (_leftFace, _rightFace); if (wind > .01f) { Flutter(_leftFlies, _leftFace, wind, seconds, 0); Flutter(_rightFlies, _rightFace, wind, seconds, 7); (left, right) = (_leftFlies, _rightFlies); }
            Page(scene, at, left, spread.Left, true, spread.Written, spread); Page(scene, at, right, spread.Right, false, spread.Written, spread, tip);
        }
        else
        {
            // The leaf carries the old right page on its front and the new left page on its back, or the other way round.
            float t = spread.Turn * spread.Turn * (3 - 2 * spread.Turn); if (spread.Back) t = 1 - t; t = Math.Clamp(t, .0005f, .9995f); Lay(_frontFace, false, t); Lay(_backFace, true, t);
            for (int i = 0; i < _backFace.Length; i++) _backFace[i] = _backFace[i] with { Position = _backFace[i].Position + _backFace[i].Normal * .00012f };
            Page(scene, at, _leftFace, spread.Back ? spread.Left : spread.WasLeft, true, 0, spread); Page(scene, at, _rightFace, spread.Back ? spread.WasRight! : spread.Right, false, 0, spread);
            Page(scene, at, _frontFace, spread.Back ? spread.Right : spread.WasRight!, false, 0, spread); Page(scene, at, _backFace, spread.Back ? spread.WasLeft : spread.Left, true, 0, spread);
        }
        Prints(scene, spread, at.Matrix, at.Mood.Frost);
        // A page that was torn out of another book lies between these leaves.
        if (spread.Right.StartsWith("torn")) { const float x = .0660f, z = -.003f; Leaflet.Of("torn").Lie(scene, Matrix4x4.CreateRotationY(Askew) * Matrix4x4.CreateTranslation(x, .0026f, z) * at.Matrix, spread.Written - .6f, p => Rise(Math.Clamp((x + p.X * Cos(Askew) + p.Y * Sin(Askew)) / Wide, 0, 1))); }
        // The pencil lies on the page and points at what is chosen, or beside the book.
        var rest = Beside;
        if (tip is { } on) rest = Lies(on);
        if (tip != null || at.Matrix.IsIdentity) scene.Add(_pencil, [new Instance(rest * at.Matrix, new Vector4(at.Tone, at.Tone, at.Tone, 1))]);
        if (spread.Turn >= 1) { Ribbon(wind, seconds); scene.Add(new Mesh(_ribbon, _ribbonFaces) { Material = Silk }, [new Instance(at.Matrix, new Vector4(at.Tone, at.Tone, at.Tone, 1))]); }
        if (at.Held) for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Passes = RenderPass.Color };
    }

    // The stub lies on the page with its barrel. The page is no table: the pencil finds the two places that carry it. The paper shader knows the same angle.
    private static Matrix4x4 Lies(in Tip on)
    {
        float u = on.At.X / Sheet.Wide, x = u * Wide, z = (on.At.Y / Sheet.Tall - .5f) * Tall, part = Math.Clamp((Abs(u) - .5f) / .3f, 0, 1), turn = 1.62f - 1.47f * part * part * (3 - 2 * part), side = Sin(turn);
        float High(float t) => Rise(Math.Clamp(Abs(x + side * t) / Wide, 0, 1)); float edge = side > 0 ? Math.Min(.066f, (Wide - x) / side) : .066f, from = .018f, a = High(from), slope = (High(edge) - a) / Math.Max(.01f, edge - from), over = 0;
        for (float t = from; t < edge; t += .004f) over = Math.Max(over, High(t) - a - slope * (t - from));
        return Matrix4x4.CreateRotationX(-Atan(slope)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, a - slope * from + over + .0002f, z);
    }

    // A silk ribbon that marks the page: down the gutter, over the lower edge, and from there it hangs and swings.
    private const int Links = 40; private readonly Vertex[] _ribbon = new Vertex[(Links + 1) * 4]; private static readonly uint[] _ribbonFaces = Woven();
    private static uint[] Woven() { var ids = new List<uint>(); for (uint k = 0; k < Links; k++) { uint a = k * 4, b = a + 4; ids.AddRange([a, b, a + 1, a + 1, b, b + 1, a + 2, a + 3, b + 2, a + 3, b + 3, b + 2]); } return [.. ids]; }
    private void Ribbon(float wind, float seconds)
    {
        Span<Vector3> line = stackalloc Vector3[Links + 1]; const float half = Tall / 2, hang = .046f;
        for (int k = 0; k <= Links; k++)
        {
            float t = k / (float)Links, z = -half - .001f + t * (Tall + hang), over = Math.Clamp((z - half + .003f) / hang, 0, 1), x = .0040f + .0011f * Sin(z * 31 + 1) + .0006f * Sin(z * 67), y = Rise(Math.Clamp(x / Wide, 0, 1)) + .0011f;
            // Over the edge it falls behind the book, and the wind takes it to the side.
            y -= .050f * over * over * (1 - .5f * wind); x += over * over * (.006f + .034f * wind * (.7f + .5f * Sin(seconds * 6.1f - over * 3) * Sin(seconds * 2.3f)) + .003f * Sin(seconds * 1.3f)); z -= .010f * over * over * wind; line[k] = new(x, y, z);
        }
        for (int k = 0; k <= Links; k++)
        {
            var way = Vector3.Normalize(line[Math.Min(Links, k + 1)] - line[Math.Max(0, k - 1)]); float over = Math.Clamp((line[k].Z - half) / hang, 0, 1); var side = Vector3.Normalize(new Vector3(1, .08f * (1 - over) + .5f * Sin(seconds * 3.1f + k * .3f) * over * wind, 0)); side = Vector3.Normalize(side - way * Vector3.Dot(side, way)); var up = Vector3.Normalize(Vector3.Cross(way, side));
            if (up.Y < 0) up = -up; float wide = .0015f; for (int s = 0; s < 2; s++) { var at = line[k] + side * (s == 0 ? -wide : wide); float tone = .75f + .5f * Sheet.Noise(k * .9f, s * 3); if (k == Links && s == 1) at -= way * .004f; _ribbon[k * 4 + s] = new(at, up, new(tone, tone, tone, 1), default); _ribbon[k * 4 + 2 + s] = new(at - up * .00025f, -up, new(tone, tone, tone, 1), default); }
        }
    }

    // The outer half of a page lifts and shivers. Close to the spine and where a thumb lies on it, it keeps still.
    private static void Flutter(Vertex[] flies, Vertex[] rests, float wind, float seconds, float seed)
    {
        for (int i = 0; i < flies.Length; i++)
        {
            var v = rests[i]; float u = Abs(v.Position.X) / Wide, z = v.Position.Z / Tall + .5f, free = u * u * u * (1 - Exp(-(1 - z) * 3.5f)), beat = .55f + .45f * Sin(seconds * 23 + z * 5 + seed) * Sin(seconds * 7.3f + seed); float lift = wind * free * (.004f + .010f * beat);
            flies[i] = v with { Position = v.Position + new Vector3(0, lift, 0), Normal = Vector3.Normalize(v.Normal - new Vector3(Sign(v.Position.X) * lift * 3 / Wide * .6f, 0, 0)) };
        }
    }
    private readonly Vertex[] _leftFlies = Face(), _rightFlies = Face();

    // ---- In the hand

    /// <summary>How far the head bends over the book: the camera of somebody who looks from the world to the page.</summary>
    /// <param name="held">0 is the world, 1 is the page.</param>
    public static CameraPose Bend(CameraPose pose, float held)
    {
        if (held <= 0) return pose; float t = held * held * (3 - 2 * held); var way = Vector3.Normalize(pose.Target - pose.Eye); float yaw = Atan2(way.X, -way.Z), pitch = Asin(Math.Clamp(way.Y, -1, 1)), to = Math.Clamp(pitch, -.62f, -.40f); pitch += (to - pitch) * t;
        var look = new Vector3(Sin(yaw) * Cos(pitch), Sin(pitch), -Cos(yaw) * Cos(pitch)); return new(pose.Eye, pose.Eye + look, pose.FieldOfView + (.80f - pose.FieldOfView) * t, pose.Roll * (1 - t));
    }

    /// <summary>Hold the book up before the eyes, in the light and the weather of the place where somebody opens it.</summary>
    /// <param name="wind">Metres per second that pull at the leaves.</param>
    public void Hold(Scene scene, in CameraPose eye, float held, float seconds, float wind, Mood mood, Vector3 toSun, in OpenPages spread, Tip? tip, Leaflet? loose = null, bool hands = false)
    {
        float up = 1 - (1 - held) * (1 - held) * (1 - held); var look = Vector3.Normalize(eye.Target - eye.Eye); var right = Vector3.Normalize(Vector3.Cross(look, Vector3.UnitY)); var top = Vector3.Cross(right, look); float shiver = .0006f + .0014f * mood.Frost + .00010f * Min(wind, 18);
        // It comes up from the belt and leans back a little, and the arms are never quite still.
        var at = eye.Eye + look * (.300f + .02f * (1 - up)) - top * (.004f + .26f * (1 - up)) + right * (.0022f * Sin(seconds * .53f)) + top * (.0026f * Sin(seconds * .81f + 1)) + right * (shiver * (Q(seconds * 11, 3) + Q(seconds * 5, 8))) + top * (shiver * (Q(seconds * 12.7f, 5) + Q(seconds * 4.1f, 9)));
        float lean = .13f + .75f * (1 - up) + .008f * Sin(seconds * .67f), roll = -.022f + .006f * Sin(seconds * .43f + 2); var y = Vector3.Normalize(-look * Cos(lean) + top * Sin(lean)); var x = Vector3.Normalize(right * Cos(roll) + top * Sin(roll)); var z = Vector3.Normalize(Vector3.Cross(x, y)); y = Vector3.Cross(z, x);
        var matrix = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1); // Eyes get used to a page in the sun, and light comes through a page that has the sun behind it.
        float sun = Vector3.Dot(y, toSun), tone = sun > 0 ? 1 - .30f * Min(1, sun * 2.5f) : 1 + .22f * Min(1, -sun * 2);
        // A loose sheet comes as close as its writing needs.
        if (loose != null) loose.Rise(scene, Matrix4x4.CreateTranslation(0, .30f - 1.30f * loose.Tall, 0) * matrix, Math.Clamp(wind / 14, 0, 1), mood.Frost, mood.Snow, seconds, tone); else Put(scene, new(matrix, mood, true, tone, seconds, hands), spread, tip, Math.Clamp(wind / 14, 0, 1), seconds);
        if (hands && loose == null) foreach (bool left in (bool[])[true, false]) Grasp(scene, matrix, left, mood.Frost, seconds);
        scene.DepthOfField = new DepthOfField(.31f, .05f, .011f * held);
    }

    // Two mittens hold the book by its outer edges: the fingers lie flat behind the cover, the thumbs on the margins.
    private readonly Mitts _leftHand = new(true), _rightHand = new(false);
    private void Grasp(Scene scene, in Matrix4x4 book, bool left, float frost, float seconds)
    {
        float side = left ? -1 : 1; Vector3 fingers = Vector3.Normalize(new(-side * .45f, -.05f, -1)), back = new(side * .7f, -1, 0); back = Vector3.Normalize(back - fingers * Vector3.Dot(back, fingers)); var across = Vector3.Cross(back, -fingers);
        var palm = new Vector3(side * (Wide + .019f), -.004f, .070f + .0006f * Sin(seconds * .9f + side)); var bar = new Matrix4x4(across.X, across.Y, across.Z, 0, back.X, back.Y, back.Z, 0, -fingers.X, -fingers.Y, -fingers.Z, 0, palm.X, palm.Y, palm.Z, 1) * book;
        (left ? _leftHand : _rightHand).Draw(scene, bar, Vector3.Transform(palm + new Vector3(side * .12f, -.06f, .24f), book), "hold", frost: frost, near: false);
    }
}
