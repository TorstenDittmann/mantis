using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// What the camp has to say on the morning after. Nobody explains it. Whoever came out of Lake's tent wanted to know what these things are for, and has laid
/// everything out in five heaps: one, two, three, five and eight. A few things are to be turned in the hands, and each has a side that tells.
/// </summary>
internal sealed class Traces : Place
{
    /// <summary>What can be picked up, and in which order somebody finds it who walks the shortest way.</summary>
    public static readonly string[] Things = ["corral", "plane", "furs", "tins"];
    private static readonly int[] Heaps = [1, 2, 3, 5, 8];
    private static readonly Vector3 Engine = new(9.4f, 0, 41.2f), Bench = new(-24.4f, 0, 7.2f), Mess = Plan.Mess + new Vector3(-2.75f, .80f, 0), Hearth = Plan.Mess + new Vector3(1.9f, 0, .75f), Table = Plan.Lab + new Vector3(0, .915f, 0);
    /// <summary>A row of the dead lies in the lee of the wall for the planes, and somebody has poured salt around them.</summary>
    private static readonly Vector3 Shelter = new(-7.7f, 0, 36.6f);

    private Level _level = null!; private readonly HashSet<string> _held = []; private readonly Standing _standing = new(); private readonly Dictionary<string, (Finish Finish, Mesh Mesh)[]> _made = []; private Mesh[]? _tin; private bool _ready;
    private Vector3 On(Vector3 at) => _level.On(at.X, at.Z) + new Vector3(0, at.Y, 0);
    /// <summary>From 0 to 1, how far somebody has lifted the sheet on Lake's table.</summary>
    public float Lifted { get; set; }
    /// <summary>Where the one that stayed behind holds a tin out, or null.</summary>
    public Vector3? Offered { get; set; }
    /// <summary>It has let the tin fall, and there it lies.</summary>
    public bool Fell { get; set; }
    /// <summary>What it has laid beside the dead while everybody was at the graves.</summary>
    public List<Vector3> Given { get; } = [];
    public static Traces Of(World world) => world.Level.Places.OfType<Traces>().First();

    public override void Lay(World world, Level level)
    {
        _level = level; (Offered, Fell) = (null, false); Given.Clear(); _held.Clear(); Crate(Engine, .40f, .27f, .32f); Crate(Bench, .52f, .25f, .40f); Crate(Hearth, .34f, .22f, .30f);
        // What stays bare must not be a solid that never moves, because the snow would pile up against it.
        void Crate(Vector3 at, float x, float y, float z) => level.Made(level.Rigid.Add(RigidMotion.Kinematic, [RigidShape.Box(new(x, y, z))], level.On(at.X, at.Z) + new Vector3(0, y, 0), null, friction: .8f), Stuff.Wood);
    }

    /// <summary>Where a thing lies, for whoever wants to look at it.</summary>
    public Vector3 Spot(string thing) => thing switch
    {
        "corral" => On(Plan.Corral + new Vector3(-5.4f, .5f, 3.2f)), "plane" => On(Engine) + new Vector3(0, .60f, 0), "furs" => On(Bench) + new Vector3(0, .54f, 0), "tins" => On(Mess) + new Vector3(.30f, .05f, .18f), "matches" => On(Hearth) + new Vector3(0, .46f, 0),
        "stone" => On(Table) + new Vector3(.05f, .02f, .62f), "book" => On(Plan.Lab) + new Vector3(-1.5f, .49f, -.6f), "sheet" => On(Table) + new Vector3(.45f, .08f, .30f), "salt" => On(Shelter + new Vector3(1.2f, 0, 1.75f)) + new Vector3(0, .12f, 0), _ => throw new ArgumentException($"There is no trace '{thing}'."),
    };

    /// <summary>Make a thing ready to be taken.</summary>
    public void Offer(World world, string thing)
    {
        var at = Spot(thing); var line = Lines06.At(thing);
        if (thing is "corral" or "matches" or "salt") { world.Level.Add(new(thing, at, thing switch { "corral" => "Look at the broken wall", "matches" => "Look at the matches", _ => "Touch the white grains" }, w => { w.Know("graves." + thing); w.Speak(line); }) { Hold = .8f, Reach = 2.8f, Grip = thing == "corral" ? "wipe" : "touch" }); return; }
        var (text, size, mark) = thing switch { "plane" => ("Pick up the cover of the magneto", .17f, new Vector3(0, 0, -1)), "furs" => ("Lift the coat", .52f, new Vector3(0, 0, -1)), "tins" => ("Pick up a tin", .10f, new Vector3(0, .15f, -1)), "stone" => ("Pick up the green stone", .13f, new Vector3(0, -.88f, .48f)), _ => ("Pick up the sheet", .24f, new Vector3(0, 0, -1)) };
        world.Level.Add(new(thing, at, text, w =>
        {
            _held.Add(thing); w.Be(new Examine(at, (scene, m) => Show(scene, thing, m), mark, x => { x.Know("graves." + thing); x.Speak(line); }, size, "Look at it") { });
        }) { Hold = .4f, Reach = 2.5f, Grip = "take" });
    }
    /// <summary>It stays in his pocket. Everything else goes back to where it lay.</summary>
    public void Take(string thing) => _held.Add(thing);

    public override void Tick(World world) { if (_held.Count > 0 && world.Role is Walk) _held.RemoveWhere(thing => thing != "stone"); }

    // ---- The things themselves

    private static readonly Vector3 Copper = Maker.Tone(0xb46a3c), Brass = Maker.Tone(0xb0883c), Ash = Maker.Tone(0x8f7a55), Hide = Maker.Tone(0x5d4c3a), Char = Maker.Tone(0x18130f), Pale = Maker.Tone(0xd8c49a), Black = Maker.Tone(0x1c1b1a), Leaf = Maker.Tone(0xd6cbae), Lead = Maker.Tone(0x2c2c30), Steel = Maker.Tone(0xb8bcc0), Salt = Maker.Tone(0xd9d2c4);
    private static Matrix4x4 At(float x, float y, float z, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(x, y, z);
    private static float Hash(int a, int b = 0) => Maker.Hash(a, b);
    /// <summary>The places of the pieces in five heaps along X, each heap in short rows. The number of a heap comes with each.</summary>
    private static IEnumerable<(int Heap, int Piece, float X, float Z)> Laid(float step, float gap)
    {
        float x = 0; var all = new List<(int, int, float, float)>(); for (int h = 0; h < 5; h++) { int n = Heaps[h], rows = n > 3 ? 2 : 1, columns = (n + rows - 1) / rows; for (int i = 0; i < n; i++) all.Add((h, i, x + i % columns * step, (i / columns - (rows - 1) / 2f) * step)); x += (columns - 1) * step + gap; } float middle = (x - gap) / 2; return all.Select(p => (p.Item1, p.Item2, p.Item3 - middle, p.Item4));
    }

    /// <summary>The brass cover of a magneto. Somebody has unwound the coil behind it and laid the wire back in another shape.</summary>
    private static Maker Cover()
    {
        var m = new Maker(); var flat = Matrix4x4.CreateRotationX(MathF.PI / 2); m.Add(Finish.Brass, Solid.Turned([new(.001f, 0), new(.070f, 0), new(.078f, .004f), new(.080f, .020f), new(.0765f, .021f), new(.0745f, .006f), new(.068f, .0036f), new(.001f, .0036f)], 72), flat, Brass);
        foreach (int i in Enumerable.Range(0, 3)) { var (s, c) = SinCos(i * Math.Tau / 3 + .4); m.Add(Finish.Brass, Solid.Turned([new(.0035f, 0), new(.0085f, 0), new(.009f, .0015f), new(.009f, .0055f), new(.0085f, .007f), new(.0035f, .007f)], 24), flat * At(s * .083f, c * .083f, .006f), Brass * .9f); }
        // Outside: the maker's plate and what the ice has done to it. Inside: the wire.
        m.Add(Finish.Enamel, Solid.RoundedBox(new(.052f, .020f, .0016f), .0007f, 2), At(0, .018f, -.0004f), Black); for (int i = 0; i < 3; i++) m.Add(Finish.Brass, Solid.Box(new(.036f - i * .008f, .0014f, .0004f)), At(0, .024f - i * .0055f, -.0014f), Brass); for (int i = 0; i < 9; i++) { var (s, c) = SinCos(i * Math.Tau / 9); m.Add(Finish.Iron, Solid.Cylinder(.0032f, .0016f, 12), flat * At(s * .056f, c * .056f, -.0008f), Lead); }
        const int turns = 11, n = 60; var wire = new Vector3[turns * n + 1]; for (int i = 0; i < wire.Length; i++)
        {
            float t = i / (float)(wire.Length - 1), a = i * MathF.Tau / n, part = MathF.Tau / 5, k = a - MathF.Round(a / part) * part, point = 1 - MathF.Abs(k) / (part / 2), r = (.016f + .048f * t) * (.52f + .48f * point * (.75f + .25f * point)); var (s, c) = SinCos(a); wire[i] = new(s * r, c * r, .0052f + .0012f * Hash(i / 9, 4));
        }
        m.Add(Finish.Brass, Solid.Tube(Curve.Through(wire), .00125f, sides: 6), Matrix4x4.Identity, Copper); return m;
    }
    /// <summary>A coat of reindeer, cut open and sewn together again for a body that has five arms.</summary>
    private static Maker Coat(bool far = false) { var m = new Maker(); foreach (float _ in Coat(m, far)) { } return m; }
    private static IEnumerable<float> Coat(Maker m, bool far)
    {
        // The skins, as one shape: a barrel, and five sleeves around its middle.
        var skin = Sculpture.Of(p =>
        {
            float t = (p.Y + .30f) / .60f, wide = .115f + .045f * MathF.Sin(Math.Clamp(t, 0, 1) * MathF.PI), body = MathF.Max(MathF.Sqrt(p.X * p.X + p.Z * p.Z * 12) - wide, MathF.Abs(p.Y) - .27f); float all = body;
            for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5 + .3); var way = new Vector3(s, c, 0); float along = Math.Clamp(Dot(p, way), 0, .36f), droop = .06f * along * along / .13f; var q = p - way * along + new Vector3(0, droop, 0); float far = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z * 5), sleeve = far - (.066f - .030f * along); float h = MathF.Max(.05f - MathF.Abs(all - sleeve), 0) / .05f; all = MathF.Min(all, sleeve) - h * h * .0125f; }
            return all * .5f;
        }, new(-.46f, -.46f, -.12f), new(.46f, .46f, .12f), 1.6f);
        // The folds come afterwards, along the normals, because noise in every cell takes seconds.
        string which = far ? "far-" : ""; var mesh = Casts.Of(which + "coat", () => Solid.Sculpted(skin, far ? 46 : 120, parts: 1).Mesh); yield return .2f; float Fold(Vector3 p) => -.012f * SeededNoise.Fractal(p * 9, 3, 5) - .004f * SeededNoise.Fractal(p * 40, 2, 6);
        m.Add(Finish.Fur, new Mesh([.. mesh.Vertices.Select(v => { var n = v.Normal; const float e = .004f; float here = Fold(v.Position); var slope = new Vector3(Fold(v.Position + new Vector3(e, 0, 0)) - here, Fold(v.Position + new Vector3(0, e, 0)) - here, Fold(v.Position + new Vector3(0, 0, e)) - here) / e; return v with { Position = v.Position + n * here, Normal = Vector3.Normalize(n - (slope - n * Vector3.Dot(slope, n))), UV = new(v.Position.X * 1.6f, v.Position.Y * 1.6f) }; })], mesh.Indices), Matrix4x4.Identity, Hide); yield return .4f;
        // Pale fur at each opening, and nothing in it. The hood has been turned into the fifth.
        for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5 + .3); var end = new Vector3(s * .405f, c * .405f - .062f, 0); var turn = Matrix4x4.CreateRotationZ(-(float)(i * Math.Tau / 5 + .3)); float wide = i == 2 ? .070f : .047f; var ring = new Vector3[25]; for (int k = 0; k <= 24; k++) { var (a, b) = SinCos(k * Math.Tau / 24); ring[k] = Vector3.Transform(new Vector3(a * wide, .004f * MathF.Sin(k * 2.7f), b * .026f), turn) + end; } int n = i; var fringe = Casts.Of($"{which}cuff-{i}", () => Solid.Sculpted(Sculpture.Path(ring, Enumerable.Repeat(.0125f, 25).ToArray(), .004f).Rough(.016f, .013f, 2, (uint)n + 3).Rough(.012f, .05f, 2, (uint)n), far ? 18 : 60, parts: 1).Mesh); yield return .4f + i * .1f; m.Add(Finish.Fur, new Mesh([.. fringe.Vertices.Select(v => v with { UV = new(v.Position.X * 3, v.Position.Y * 3 + v.Position.Z * 3) })], fringe.Indices), Matrix4x4.Identity, Maker.Tone(0x9c8c74)); m.Add(Finish.Dark, Solid.Sphere(1), Matrix4x4.CreateScale(wide, .010f, .024f) * turn * Matrix4x4.CreateTranslation(end), Black * .1f); }
        // Seams of the furriers, straight ones, which the slashes cross.
        foreach (float x in (ReadOnlySpan<float>)[-.045f, .045f]) foreach (float side in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Leather, Solid.Tube(Curve.Through([new(x * 1.3f, .24f, side * .036f), new(x, .08f, side * .056f), new(x, -.10f, side * .056f), new(x * 1.5f, -.25f, side * .036f)]), .0045f, sides: 6), Matrix4x4.Identity, Hide * .45f);
        // Slashes that run straight through a sleeve that did not fit, laced with rope through holes that were punched and not cut.
        for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * Math.Tau / 5 + .3); for (int k = 0; k < 5; k++) { float r = .085f + k * .021f; var a = new Vector3(s * r - c * .030f, c * r + s * .030f, -.052f); var b = new Vector3(s * (r + .012f) + c * .030f, c * (r + .012f) - s * .030f, -.052f); m.Add(Finish.Rope, Solid.Tube(Curve.Through([a + new Vector3(0, 0, .022f), a, (a + b) / 2 - new Vector3(0, 0, .008f), b, b + new Vector3(0, 0, .022f)]), .0042f, sides: 6), Matrix4x4.Identity, Pale * .8f); } } yield return 1;
    }
    /// <summary>A sheet out of Lake's book. On one side he has drawn one of them. On the other somebody has tried the ink.</summary>
    private static Maker Ink()
    {
        var m = new Maker(); float Bend(float u, float v) => .006f * MathF.Sin(u * 3 + .4f) + .004f * MathF.Sin(v * 5 + u * 2); foreach (float side in (ReadOnlySpan<float>)[1, -1]) m.Sheet(Finish.Paper, (u, v) => new((u - .5f) * .20f * side, (.5f - v) * .27f, side * .0002f + Bend(side > 0 ? u : 1 - u, v)), new(.20f, .27f), 16, 20, Leaf);
        void Line(float thick, params Vector2[] way) => m.Add(Finish.Ink, Solid.Tube(Curve.Through([.. way.Select(p => new Vector3(p.X, p.Y, Bend(p.X / .20f + .5f, .5f - p.Y / .27f) + .0003f))]), thick, sides: 4), Matrix4x4.Identity, Lead * 1.5f);
        // His drawing: a barrel with ridges, five arms and the star of the head, and lines of notes beside it.
        foreach (float x in (ReadOnlySpan<float>)[-1, -.45f, .1f, .6f, 1]) Line(.0005f, new(x * .010f - .03f, .060f), new(x * .028f - .03f, .010f), new(x * .012f - .03f, -.050f)); for (int i = 0; i < 5; i++) { var (s, c) = SinCos((i - 2) * .55); Line(.0006f, new(-.03f, .062f), new(-.03f + s * .018f, .068f + c * .012f), new(-.03f + s * .032f, .070f + c * .024f)); Line(.0005f, new(-.03f + s * .012f, -.050f), new(-.03f + s * .034f, -.066f - c * .006f)); } foreach (float s in (ReadOnlySpan<float>)[-1, 1]) Line(.0005f, new(-.03f + s * .026f, .018f), new(-.03f + s * .046f, .026f), new(-.03f + s * .060f, .010f));
        for (int i = 0; i < 11; i++) { float y = .100f - i * .0145f, x = .038f; int words = 2 + (int)(Hash(i, 3) * 2); for (int w = 0; w < words && x < .085f; w++) { float far = .010f + .012f * Hash(i, w); var way = new Vector2[7]; for (int k = 0; k < 7; k++) way[k] = new(x + far * k / 6, y + (k % 2 == 0 ? -.0012f : .0018f * (.5f + Hash(i * 7 + w, k)))); Line(.00032f, way); x += far + .005f; } }
        // The other side: blots with a fringe, five heaps of them, and a last one where the paper gave way.
        foreach (var (heap, piece, x, z) in Laid(.017f, .030f)) { float r = .0052f + .0022f * Hash(heap * 9 + piece, 5); var at = At(-x * .95f, .02f - z + (Hash(heap, 6) - .5f) * .05f, 0); Blot(at, r, heap * 9 + piece); } Blot(At(.045f, -.085f, 0), .016f, 77); Blot(At(-.05f, -.095f, 0), .011f, 78);
        void Blot(Matrix4x4 at, float r, int seed) { const int n = 28; var v = new Vertex[n + 1]; var ids = new List<uint>(); float x0 = at.Translation.X, y0 = at.Translation.Y; Vertex P(float x, float y) => new(new(x, y, Bend(x / .20f + .5f, .5f - y / .27f) - .0011f), -Vector3.UnitZ, Vector4.One, new(x, y)); v[n] = P(x0, y0); for (int i = 0; i < n; i++) { var (s, c) = SinCos(i * Math.Tau / n); float far = r * (i % 2 == 0 ? .82f : 1.05f + .55f * Hash(seed, i)); v[i] = P(x0 + s * far, y0 + c * far); ids.AddRange([(uint)n, (uint)i, (uint)((i + 1) % n)]); } m.Add(Finish.Ink, new Mesh(v, [.. ids]), Matrix4x4.Identity, Black * .5f); }
        return m;
    }

    private (Finish Finish, Mesh Mesh)[] Made(string thing) { if (!_made.TryGetValue(thing, out var made)) _made[thing] = made = (thing switch { "plane" => Cover(), "furs" => Coat(), _ => Ink() }).Done(false, inside: true); foreach (var (_, mesh) in made) mesh.Drawn(); return made; }
    private Mesh[] Tin => _tin ??= [.. Finds.Tin().Select(part => Matter.Dress(part, Matter.Of("tin", new Wear(Dirt: .55f, Edges: .5f) { Uneven = .45f, Relief = .4f, Tint = new(.40f, .39f, .37f, 1) }, .16f), 11))];
    /// <summary>One of them, turned so that its plain side looks along +Z.</summary>
    private void Show(Scene scene, string thing, Matrix4x4 at, bool near = true)
    {
        if (thing == "stone") { Treasure.Draw(scene, Treasure.Star, Matrix4x4.CreateRotationX(near ? -.5f : 0) * at, near); return; }
        if (thing == "tins") { var turned = Matrix4x4.CreateTranslation(0, -.049f, 0) * Matrix4x4.CreateRotationY(MathF.PI) * at; foreach (var part in Tin) scene.Batches.Add(new(part, [new(turned, Vector4.One)]) { Id = "trace-tin", FirstPerson = near }); return; }
        foreach (var (finish, mesh) in thing == "furs" && !near && Vector3.DistanceSquared(at.Translation, _eye) > 20 ? _plain ??= Coat(true).Done(false, inside: true) : Made(thing)) scene.Batches.Add(new(mesh, [new((thing == "furs" ? Matrix4x4.CreateScale(near ? 1 : 1.35f) : Matrix4x4.Identity) * at, Vector4.One)]) { Id = "trace-" + thing, FirstPerson = near });
    }

    // ---- What only lies there

    public override IEnumerable<float> Load(World world)
    {
        Made("plane"); yield return .1f; var coat = new Maker(); foreach (float part in Coat(coat, false)) yield return .1f + part * .2f; _made.TryAdd("furs", coat.Done(false, inside: true)); foreach (var (_, mesh) in _made["furs"]) mesh.Drawn(); yield return .3f; Made("book"); yield return .35f; _ = Tin; yield return .4f; _ = Treasure.Star; yield return .5f; Strew(); yield return .8f; Sheet(0); yield return .85f; _plain ??= Coat(true).Done(false, inside: true); yield return .9f; if (_parcels == null) { var wrapped = new Maker(); foreach (float part in Parcels(wrapped)) yield return .9f + part * .09f; _parcels = wrapped.Done(false, inside: true); } yield return 1;
    }
    private void Strew()
    {
        if (_ready) return; _ready = true; var m = new Maker(); void Put(Maker what, Vector3 at, float turn) => m.Join(what, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at));
        Put(Wares.Of("crate", new(.40f, .265f, .32f), 31), On(Engine), 0); Put(Wares.Of("crate", new(.52f, .25f, .40f), 45), On(Bench), 0); Put(Wares.Of("crate", new(.34f, .22f, .30f), 58), On(Hearth), 0);
        // Screws and nuts out of the engine, the small ones first.
        var top = On(Engine) + new Vector3(0, .535f, .17f); foreach (var (heap, piece, x, z) in Laid(.036f, .075f)) { float size = 1.7f - heap * .22f; var at = Matrix4x4.CreateScale(size) * At(top.X + x, top.Y, top.Z + z, Hash(heap, piece) * 6); m.Add(Finish.Iron, Solid.Cylinder(.0075f, .006f, 6), Matrix4x4.CreateTranslation(0, .003f, 0) * at, Steel * .8f).Add(Finish.Iron, Solid.Cylinder(.0036f, .020f, 12), Matrix4x4.CreateTranslation(0, .016f, 0) * at, Steel * .7f); }
        // Matches beside the cold stove. Each burnt a little longer than the one before it, until he knew how.
        top = On(Hearth) + new Vector3(0, .445f, 0); foreach (var (heap, piece, x, z) in Laid(.022f, .062f)) { int n = Heaps[..heap].Sum() + piece; float burnt = n / 18f; var from = top + new Vector3(x, .0015f, z * 3.1f - .022f); var to = from + new Vector3(.003f * (Hash(n, 2) - .5f), 0, .046f); var middle = Vector3.Lerp(to, from, .08f + .84f * burnt); m.Beam(Finish.Planks, from, middle, .0031f, .0031f, Pale); m.Beam(Finish.Timber, middle, to + new Vector3(.004f * burnt * (Hash(n, 3) - .5f), .003f * burnt, 0), .0027f, .0027f, Char * .3f); }
        m.Add(Finish.Paper, Solid.RoundedBox(new(.056f, .017f, .036f), .001f, 2), At(top.X - .19f, top.Y + .009f, top.Z - .14f, .5f), Maker.Tone(0x7c3a2c)); m.Add(Finish.Paper, Solid.RoundedBox(new(.050f, .010f, .034f), .001f, 2), At(top.X - .13f, top.Y + .006f, top.Z - .17f, .9f), Pale);
        // The knives on Lake's table are clean, cleaner than he ever left them, and lie by their length.
        top = On(Table) + new Vector3(0, 0, .98f); foreach (var (heap, piece, x, z) in Laid(.036f, .100f)) { float far = .085f + heap * .022f; var a = top + new Vector3(x, .005f, z * 4.4f + far / 2); var b = a - new Vector3(0, 0, far * .55f); m.Beam(Finish.Steel, a, b, .0090f, .0055f, Steel); if (heap % 2 == 0) m.Sheet(Finish.Steel, (u, v) => new(b.X + (v - .5f) * .016f * (1 - u * u), b.Y + .0012f, b.Z - u * far * .45f), new(far * .45f, .01f), 8, 2, Steel); else m.Beam(Finish.Steel, b, b - new Vector3(.004f, 0, far * .45f), .0022f, .0022f, Steel); }
        _standing.Add("traces", m, false, inside: true);
        // Salt out of the stores, as a ring around those whom they have finished with, and the sack that it came in.
        var white = new Maker(); var middleOf = On(Shelter); white.Sheet(Finish.Snow, (u, v) => { float a = u * MathF.Tau, r = 1 + (v - .5f) * (.055f + .035f * SeededNoise.Gradient(u * 40, 3)); var (s, c) = SinCos(a); var p = new Vector3(middleOf.X + s * r * 5.1f, 0, middleOf.Z + c * r * 1.75f); return _level.On(p.X, p.Z) + new Vector3(0, .055f * MathF.Pow(MathF.Max(0, 1 - 4 * (v - .5f) * (v - .5f)), .6f) * (.75f + .5f * SeededNoise.Gradient(u * 90, 7)) + .012f, 0); }, new(20, .4f), 220, 8, Salt * .55f); _standing.Add("salt", white, false, false);
    }
    // Seven parcels lie on the table, by size, with the same space between them. Each is wrapped in canvas and tied with wire, five times around.
    private static (float Z, float Half, float High) Parcel(int i) => (-1.02f + i * .235f, .30f - i * .024f, .152f - i * .014f);
    private static Maker Parcels() { var m = new Maker(); foreach (float _ in Parcels(m)) { } return m; }
    private static IEnumerable<float> Parcels(Maker m)
    {
        for (int i = 0; i < 7; i++)
        {
            var (at, half, high) = Parcel(i); int seed = i * 17; float deep = .080f - i * .004f; Vector3 Skin(float u, float v, float off) { float x = (u - .5f) * 2, a = v * MathF.Tau, end = MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(x), 5)), .5f), tie = 0; for (int k = -2; k <= 2; k++) tie += MathF.Exp(-MathF.Pow((x - k * .34f) * 15, 2)); var (s, c) = SinCos(a); float lump = 1 + .13f * SeededNoise.Fractal(new Vector3(x * 2.2f, s, c + seed), 3, 6) - .13f * tie + .035f * MathF.Sin(a * 6 + x * 9) * (1 - tie * .5f); return new(x * half, high / 2 + c * (high / 2 * end * lump + off), at + s * (deep * end * lump + off)); }
            m.Sheet(Finish.Canvas, (u, v) => Skin(u, v, 0), new(half * 2, .5f), 72, 40, Vector3.Lerp(Maker.Tone(0x8f8568), Maker.Tone(0x4a3226), .25f + .5f * Hash(i, 8)));
            for (int k = -2; k <= 2; k++) { var wire = new Vector3[33]; for (int j = 0; j <= 32; j++) wire[j] = Skin(.5f + k * .17f + .004f * MathF.Sin(j * .9f + k), j / 32f, .0015f); m.Add(Finish.Brass, Solid.Tube(Curve.Through(wire), .0017f, sides: 6), Matrix4x4.Identity, Copper); }
            yield return i / 7f;
        }
    }
    private float _was = -1; private (Finish, Mesh)[] _sheet = []; private static float[] _hangs = [];
    // The sheet over them. Somebody takes it by its near edge and turns it back.
    private (Finish, Mesh)[] Sheet(float lift)
    {
        if (_was == lift) return _sheet; _was = lift; float Under(float x, float z) { float high = 0; for (int i = 0; i < 7; i++) { var (at, half, tall) = Parcel(i); float far = (z - at) / (.086f - i * .004f), side = x / (half + .015f); high = MathF.Max(high, (tall + .004f) * MathF.Sqrt(MathF.Max(0, 1 - far * far)) * MathF.Sqrt(MathF.Max(0, 1 - side * side * side * side))); } return high; }
        // Cloth hangs between what holds it up. Where it hangs is worked out once, because every step of the fold asks for all of it again.
        const int wide = 192, deep = 300; const float step = .006f; if (_hangs.Length == 0) { var all = new float[wide * deep]; for (int k = 0; k < deep; k++) for (int j = 0; j < wide; j++) for (int i = -4; i <= 4; i++) all[k * wide + j] = MathF.Max(all[k * wide + j], Under((j - wide / 2) * step, k * step - 1.27f + i * .022f) - .0045f * i * i); _hangs = all; }
        float Cloth(float x, float z) { float a = Math.Clamp(x / step + wide / 2, 0, wide - 1.001f), b = Math.Clamp((z + 1.27f) / step, 0, deep - 1.001f); int j = (int)a, k = (int)b * wide + j; a -= j; b -= (int)b; return float.Lerp(float.Lerp(_hangs[k], _hangs[k + 1], a), float.Lerp(_hangs[k + wide], _hangs[k + wide + 1], a), b); }
        const float near = .50f; float fold = near - lift * .80f; var on = On(Table); _sheet = new Maker().Sheet(Finish.Tarp, (u, v) =>
        {
            // Beyond the fold the cloth goes on in the other direction, around a loose bend.
            float x = (u - .5f) * 1.44f, z = -1.24f + v * (near + 1.24f), up = 0; if (z > fold) { float past = z - fold; const float r = .045f; if (past < r * MathF.PI) { var (s, c) = SinCos(past / r); up = r * (1 - c); z = fold + r * s; } else { up = r * 2 + .012f * MathF.Sin(x * 9 + past * 14) - MathF.Min(.03f, past * .05f); z = fold - (past - r * MathF.PI); } }
            float over = MathF.Max(0, MathF.Abs(x) - .56f), wave = .010f * MathF.Sin(z * 21 + x * 3) * MathF.Min(1, over * 9); if (over > 0) return on + new Vector3(MathF.Sign(x) * (.565f + .10f * over + wave + up * .3f), .012f - over * .95f + up * .6f, z); return on + new Vector3(x, .014f + Cloth(x, z) + .002f * MathF.Sin(x * 40 + z * 23) + up, z);
        }, new(1.44f, near + 1.24f), 60, 110, Maker.Tone(0x7d745c)).Done(false, inside: true); return _sheet;
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Given.Count > 0 && Close(Given[0], 60)) foreach (var part in Tin) scene.Batches.Add(new(part, [.. Given.Select((at, i) => new Instance(Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(at), Vector4.One))]) { Id = "trace-given" });
        if (Offered is { } held) foreach (var part in Tin) scene.Batches.Add(new(part, [new(Matrix4x4.CreateRotationY(.6f) * Matrix4x4.CreateTranslation(held + new Vector3(0, Fell ? 0 : .012f * SinCos(world.Tick * .03f).Item1, 0)), Vector4.One)]) { Id = "trace-offered" });
        Strew(); _standing.AppendTo(scene); bool Close(Vector3 at, float far) => Vector3.DistanceSquared(at, _eye) < far * far; _eye = sight.Eye;
        if (Close(On(Table), 14)) foreach (var (finish, mesh) in Sheet(MathF.Round(Lifted * 40) / 40)) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "trace-sheet" }); if (Lifted > 0) foreach (var (finish, mesh) in _parcels ??= Parcels().Done(false, inside: true)) scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(On(Table) + new Vector3(0, .004f, 0)), Vector4.One)]) { Id = "trace-parcels" });
        if (Close(On(Mess), 24)) { var tins = new List<Instance>(); foreach (var (heap, piece, x, z) in Laid(.094f, .235f)) if (heap != 4 || piece != 7 || !_held.Contains("tins")) tins.Add(new(Matrix4x4.CreateRotationY(MathF.PI * .5f + (Hash(heap, piece) - .5f) * .5f) * Matrix4x4.CreateTranslation(On(Mess) + new Vector3(x, .004f, z)), Vector4.One)); foreach (var part in Tin) scene.Batches.Add(new(part, [.. tins]) { Id = "trace-tins" }); }
        if (!_held.Contains("plane")) Lies("plane", Matrix4x4.CreateRotationX(MathF.PI / 2) * At(0, 0, -.12f, .4f)); if (!_held.Contains("furs")) Lies("furs", Matrix4x4.CreateRotationX(-MathF.PI / 2) * At(0, .035f, 0, .5f)); if (!_held.Contains("book")) Lies("book", Matrix4x4.CreateRotationX(-MathF.PI / 2) * At(0, 0, 0, .5f)); if (!_held.Contains("stone")) Lies("stone", At(0, 0, 0, .3f));
        void Lies(string thing, Matrix4x4 how) { var at = Spot(thing) - new Vector3(0, thing == "plane" ? .045f : thing == "furs" ? .005f : thing == "stone" ? .005f : 0, 0); if (Close(at, 30)) Show(scene, thing, how * Matrix4x4.CreateTranslation(at), false); }
    }
    private Vector3 _eye; private (Finish Finish, Mesh Mesh)[]? _plain; private (Finish Finish, Mesh Mesh)[]? _parcels;
}
