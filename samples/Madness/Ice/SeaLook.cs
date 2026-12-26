using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>How the sea of chapter 1 looks: water, floes, brash ice, the boats, the pack out to the horizon, and what passes below.</summary>
internal sealed class SeaLook(Sea sea)
{
    private WaterGeometry? _water; private readonly Mesh[] _far = new Mesh[10]; private readonly Instance[][] _pack = new Instance[10][];
    private readonly Mesh[] _plates = new Mesh[4], _bits = new Mesh[4], _crumb = new Mesh[4], _close = new Mesh[4]; private readonly List<(Vector3 At, float Size, float Turn, int Kind)> _brash = []; private Mesh? _below, _bed, _eye;

    /// <summary>The water in a boat and from below, and what swims under the ice.</summary>
    public void Every(Scene scene) { _water?.AppendKinds(scene); foreach (var (mesh, passes) in ((Mesh?, RenderPass)[])[(_below, RenderPass.Both), (_eye, RenderPass.Color)]) if (mesh != null) scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = passes }); }

    public IEnumerable<float> Load(World world)
    {
        foreach (float part in Looks.Prepare()) yield return .02f * part; _cakes.Clear(); _brash.Clear(); foreach (float part in BoatLook.Load()) yield return .02f + .08f * part;
        int n = 0; foreach (var floe in sea.Floes.ToArray()) { var cake = Bake(floe, true); cake.Made[0] ??= Make(floe, 0); yield return .1f + .2f * n / sea.Floes.Count; _cakes.Add(cake); yield return .1f + .2f * ++n / sea.Floes.Count; }
        for (int k = 0; k < 5; k++)
        {
            var rim = new Vector2[11]; for (int i = 0; i < 11; i++) { float a = -i * MathF.Tau / 11 - .15f * SeededNoise.At(i, k, 1, 5), r = 5.2f + 2.4f * SeededNoise.At(i, k, 2, 5); rim[i] = new(MathF.Cos(a) * r, MathF.Sin(a) * r); }
            var one = new Shape(); FloeShape.Add(one, rim, 1.2f, (uint)k + 7, 0); _far[k] = one.Build(Looks.Floe).Drawn(); one = new(); FloeShape.Speck(one, rim, 1.2f, (uint)k + 7); _far[k + 5] = one.Build(Looks.Floe).Drawn(); (_pack[k], _pack[k + 5]) = Pack(k); yield return .3f + .02f * k;
        }
        for (int k = 0; k < 4; k++) { var bit = new Shape(); FloeShape.Chunk(bit, new(.5f, .30f, .42f), (uint)k * 31 + 3, 1, new(k == 0 ? .1f : .5f, k == 0 ? .5f : .1f, .5f, 1)); _bits[k] = bit.Build(Looks.Floe).Drawn(); bit = new Shape(); FloeShape.Chunk(bit, new(.5f, .30f, .42f), (uint)k * 53 + 8, 3, new(k == 0 ? .1f : .4f, k == 0 ? .5f : .2f, .4f, 1), .035f); _plates[k] = bit.Build(Looks.Floe).Drawn(); bit = new Shape(); FloeShape.Chunk(bit, new(.5f, .30f, .42f), (uint)k * 31 + 3, 3, new(k == 0 ? .1f : .5f, k == 0 ? .5f : .1f, .5f, 1)); _close[k] = bit.Build(Looks.Floe).Drawn(); var crumb = new Shape(); FloeShape.Chunk(crumb, new(.62f, .25f, .46f), (uint)k * 17 + 5, 0, new(k < 2 ? .5f : .1f, .05f + .1f * k, .4f, 1), .09f); _crumb[k] = crumb.Build(Looks.Floe).Drawn(); yield return .4f + .02f * k; }
        // Brash lies where floes grind on each other.
        for (int j = 0; j < 460; j++)
        {
            if (j % 20 == 19) yield return .48f + .1f * j / 460;
            for (int i = 0; i < 260; i++)
            {
                float x = -86 + (i + SeededNoise.At(i, j, 1, 91)) * .72f, z = -30 + (j + SeededNoise.At(i, j, 2, 91)) * .72f; if (SeededNoise.At(i, j, 3, 91) > .5f * MathF.Pow(SeededNoise.Value(new Vector2(x, z) / 7, 92), 2.2f)) continue; var (far, half, _) = South.Find(x, z); if (far > 76 || far < half * .55f) continue;
                var at = new Vector3(x, 0, z); float gap = 99; foreach (var floe in sea.Floes) gap = MathF.Min(gap, Sea.Gap(floe, at)); if (gap is < .05f or > 1.6f) continue; float s = SeededNoise.At(i, j, 4, 91); _brash.Add((at, .16f + .75f * s * s * MathF.Min(1, gap), SeededNoise.At(i, j, 5, 91) * MathF.Tau, (int)(SeededNoise.At(i, j, 6, 91) * 4)));
            }
        }
        yield return .58f; foreach (var made in Breaker()) { (_swell, _foam) = made; yield return .585f; }
        var deep = new Shape(); deep.Lump(default, new(1, 1, 1), 9, .10f, 20, 14); _below = deep.Build(Looks.Tar).Drawn(); yield return .59f; _eye = Geometry.Hull(ConvexHull.Ellipsoid(Vector3.One), new PbrMaterial(new(.1f, .3f, .2f, 1), 0, .3f, new Vector3(1.3f, 5.5f, 2.8f))); deep = new(); deep.Quad(new(-9000, -16, 9000), new(9000, -16, 9000), new(9000, -16, -9000), new(-9000, -16, -9000)); _bed = deep.Build(Looks.Tar).Drawn(); _bowl = Bowl().Drawn(); _water = new(sea.Water) { Distance = 9000, Sea = new WaterLook(new(.42f, .125f, .085f), new(.0035f, .0155f, .0225f), .035f, .3f, .05f, .8f) }; yield return .6f;
    }

    // ---- Floes in three sizes of detail. The finest is made when somebody comes near, off to the side, and forgotten later.

    private sealed class Cake(Floe floe) { public readonly Floe Floe = floe; public Mesh?[] Made = new Mesh?[3]; public Work.Slow<Mesh>? Soon; public int Level;
        /// <summary>What was ground off its edge and swims around it: where on the floe's own plane, how large, which way round.</summary>
        public required (Vector2 At, float Size, float Turn, int Kind)[] Crumbs;
        /// <summary>Plates that the pressure has set on end along the channel, on the floe's own plane.</summary>
        public required (Matrix4x4 At, int Kind)[] Plates; }
    // The same ice is laid again for every beat and after every fall. What was made for it behind the page stays until the chapter ends.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(uint, float, Vector2, int), (Mesh?[] Made, (Vector2, float, float, int)[] Crumbs, (Matrix4x4, int)[] Plates)> Baked = Stock.Passing(new System.Collections.Concurrent.ConcurrentDictionary<(uint, float, Vector2, int), (Mesh?[] Made, (Vector2, float, float, int)[] Crumbs, (Matrix4x4, int)[] Plates)>());
    private static Cake Bake(Floe floe, bool keep)
    {
        var rim = new HashCode(); foreach (var p in floe.Rim) rim.Add(p); var key = (floe.Seed, floe.Thick, floe.Flat ? default : floe.Home, rim.ToHashCode()); if (Baked.TryGetValue(key, out var old)) return new(floe) { Crumbs = old.Crumbs, Plates = old.Plates, Made = [old.Made[0], old.Made[1], null] };
        var cake = new Cake(floe) { Crumbs = Crumble(floe), Plates = Heave(floe) }; if (keep) { cake.Made[1] = Make(floe, 1); Baked[key] = (cake.Made, cake.Crumbs, cake.Plates); } return cake;
    }
    private static (Matrix4x4, int)[] Heave(Floe floe)
    {
        var rim = floe.Rim; var list = new List<(Matrix4x4, int)>(); int seed = (int)(floe.Seed % 99991); if (floe.Flat) return []; var middle = Vector2.Zero; foreach (var p in rim) middle += p / rim.Length;
        for (int i = 0; i < rim.Length; i++)
        {
            Vector2 a = rim[i], b = rim[(i + 1) % rim.Length]; float length = Vector2.Distance(a, b); if (length < .3f) continue; var way = (b - a) / length; var into = new Vector2(-way.Y, way.X); if (Vector2.Dot(into, middle - (a + b) / 2) < 0) into = -into;
            for (float t = .3f; t < length; t += .62f)
            {
                var edge = a + way * t; var (far, half, along) = South.Find(floe.Home.X + edge.X, floe.Home.Y + edge.Y); float share = South.Smooth(2.75f, 3.1f, along) * South.Smooth(5.15f, 4.75f, along); if (share <= 0 || far > half + 1.3f) continue;
                for (int row = 0; row < 3; row++)
                {
                    int k = i * 977 + (int)(t * 10) * 7 + row * 31; float R(int n) => SeededNoise.At(k, n, seed, 96); if (R(1) > .8f) continue; float high = share * (row == 0 ? .5f + .7f * R(2) : 1.1f + 1.7f * R(2) * R(2) + .5f * row * R(3)), size = high * (.8f + .5f * R(4)); var p = edge + into * (.55f + row * .95f + .4f * R(5)) + way * (R(6) - .5f) * .5f; if (!Within(rim, p, .25f)) continue;
                    float yaw = MathF.Atan2(-way.Y, way.X) + (R(7) - .5f) * 1.5f, lean = (row == 0 ? .5f : .95f) + .5f * (R(8) - .5f); list.Add((Matrix4x4.CreateScale(size * 1.5f, size * .62f, size * 1.25f) * Matrix4x4.CreateRotationX(lean * (R(9) < .7f ? 1 : -1)) * Matrix4x4.CreateRotationZ((R(10) - .5f) * .6f) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(p.X, floe.Thick / 2 + high * .22f, p.Y), (int)(R(11) * 4)));
                }
            }
        }
        return [.. list];
    }
    private static bool Within(Vector2[] rim, Vector2 p, float by) { int side = 0; for (int i = 0; i < rim.Length; i++) { Vector2 a = rim[i], d = rim[(i + 1) % rim.Length] - a; float off = ((p.X - a.X) * d.Y - (p.Y - a.Y) * d.X) / MathF.Max(.001f, d.Length()); if (MathF.Abs(off) < by) return false; int now = MathF.Sign(off); if (side != 0 && now != side) return false; side = now; } return true; }
    private static (Vector2, float, float, int)[] Crumble(Floe floe)
    {
        var rim = floe.Rim; var list = new List<(Vector2, float, float, int)>(); int seed = (int)(floe.Seed % 99991); float all = 0; for (int i = 0; i < rim.Length; i++) all += Vector2.Distance(rim[i], rim[(i + 1) % rim.Length]); float s = 0;
        for (int i = 0; i < rim.Length; i++)
        {
            Vector2 a = rim[i], b = rim[(i + 1) % rim.Length], way = Vector2.Normalize(b - a), o = new(-way.Y, way.X); if (Vector2.Dot(o, (a + b) / 2) < 0) o = -o; float long_ = Vector2.Distance(a, b);
            for (float t = 0; t < long_; t += .028f) { int k = list.Count + (int)(t * 100) * 7 + i * 5003; float R(int n) => SeededNoise.At(k, n, seed, 94); float thick = FloeShape.Murk(new Vector2(s + t, seed % 77) * .55f, 3, 95), r = R(3); if (R(1) > (thick - .38f) * 4.2f) continue; float out_ = -.16f + 1.5f * R(2) * R(2) * thick; list.Add((a + way * t + o * out_, .018f + .15f * r * r * r * r * r, R(4) * MathF.Tau, (int)(R(5) * 4))); } s += long_;
        }
        return [.. list];
    }
    /// <summary>The shader wants to know which way a floe lies, so that its pattern turns with it.</summary>
    private static Vector4 Lies(Quaternion turn, float swell = 0) { var x = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, turn) * new Vector3(1, 0, 1)); return new(x.X, x.Z, 1 + swell, 1); }
    // The height of the sea at the corner of a floe that is nearest to the eye.
    // How high the water stands beside a floe. It wets the side, and never as much as the snow on top, which would go blue and white with every wave.
    private float Swell(Floe floe, Vector3 at, Quaternion turn, Vector3 eye) { float best = float.MaxValue; var where = at; foreach (var p in floe.Rim) { var q = at + Vector3.Transform(new(p.X, 0, p.Y), turn); float far = Vector3.DistanceSquared(q, eye); if (far < best) (best, where) = (far, q); } return Math.Clamp(sea.Height((where * 3 + at) / 4), -.4f, .1f); }
    private static readonly Vector4 Loose = new(1, 0, 0, 1);
    private readonly List<Cake> _cakes = [];
    private static IEnumerable<Mesh?> Carve(Floe floe, int fine) { var shape = new Shape(); foreach (bool _ in FloeShape.Steps(shape, floe.Rim, floe.Thick, floe.Seed, fine, floe.Flat)) yield return null; yield return shape.Build(Looks.Floe).Drawn(); }
    private static Mesh Make(Floe floe, int fine) { var shape = new Shape(); FloeShape.Add(shape, floe.Rim, floe.Thick, floe.Seed, fine, floe.Flat); return shape.Build(Looks.Floe).Drawn(); }
    // While a level of detail is made, the next best one stands for it.
    private Mesh Pick(Cake cake, float gap)
    {
        int fine = gap < 17 ? 2 : gap < 60 ? 1 : 0; if (cake.Made[fine] is { } made) return made; if (Studio.Stage != null || (cake.Made[1] ?? cake.Made[0] ?? cake.Made[2]) is not { } other) return cake.Made[fine] = Make(cake.Floe, fine);
        _ = Looks.Floe; if (cake.Soon == null) (cake.Soon, cake.Level) = (new(Carve(cake.Floe, fine)), fine); if (cake.Soon.Look() is { } done) { cake.Soon = null; cake.Made[cake.Level] = done; if (cake.Level == fine) return done; } return other;
    }

    // The pack beyond the reach of any boat, closed in some places and open in others.
    private static (Instance[] Near, Instance[] Far) Pack(int kind)
    {
        List<Instance> list = [], horizon = [];
        for (int j = -14; j < 110; j++) for (int i = -80; i < 80; i++)
        {
            float x = (i + SeededNoise.At(i, j, 1, 41)) * 13, z = (j + SeededNoise.At(i, j, 2, 41)) * 13 - 10; if (SeededNoise.Hash(i, j, 3, 41) % 5 != kind) continue; var (far, _, _) = South.Find(x, z); if (far < 86 && z > -14 || z <= -14 && MathF.Abs(x) < 62 || MathF.Abs(x - South.Brig.X) < 40 && MathF.Abs(z - South.Brig.Z - 4) < 34 || x * x + (z - South.Brig.Z - 68) * (z - South.Brig.Z - 68) < 70 * 70 || x < -26 && x > -92 && z is > -8 and < 78) continue;
            float ground = South.Height(x, z); if (ground > -1.2f || z < South.Edge(x) + 14) continue; float open = FloeShape.Murk(new Vector2(x, z) / 160, 3, 43); if (open < .40f + .25f * South.Smooth(250, 900, z) - .06f * SeededNoise.At(i, j, 6, 41)) continue; float s = .75f + 1.0f * SeededNoise.At(i, j, 4, 41);
            (far < 150 ? list : horizon).Add(new(Matrix4x4.CreateScale(s, .9f, s) * Matrix4x4.CreateRotationY(SeededNoise.At(i, j, 5, 41) * MathF.Tau) * Matrix4x4.CreateTranslation(x, .31f - .6f + .02f, z), Lies(Quaternion.CreateFromAxisAngle(Vector3.UnitY, SeededNoise.At(i, j, 5, 41) * MathF.Tau))));
        }
        return ([.. list], [.. horizon]);
    }

    // A floe that is about to break wears the same skin with a line in it.
    private static Mesh Cracked(Floe floe, Mesh whole)
    {
        if (floe.Split.W <= 0) return whole; var (s, c) = MathF.SinCos(floe.Split.X); var far = FloeShape.Shift(floe.Seed);
        return new(whole.Vertices, whole.Indices) { Surface = whole.Surface, Shading = whole.Shading!.With("rift", new Vector4(floe.Split.X, floe.Split.Y + far.X * c + far.Y * s, floe.Split.Z - far.X * s + far.Y * c, floe.Split.W)) };
    }

    // ---- The surf throws its crest back over itself, and stands white on the beach.

    private Mesh? _swell, _foam;
    // A wave that is about to break, seventy metres wide and one metre high: dark water, and the white that slides down from its lip.
    private static IEnumerable<(Mesh?, Mesh?)> Breaker()
    {
        static Vector3 At(float u, float v, float off)
        {
            float x = (u - .5f) * 78, high = (.85f + .85f * FloeShape.Murk(new Vector2(x / 9, 3), 3, 98)) * South.Smooth(0, .12f, u) * South.Smooth(1, .88f, u), bow = .9f * MathF.Sin(x / 11) + .5f * MathF.Sin(x / 4.3f + 2), t = v * 2 - 1;
            // Long behind, steep and a little hollow in front.
            float y, z; if (t < 0) { z = -t * 5.2f; y = MathF.Pow(1 - South.Smooth(0, 1, -t), 1.25f); } else { z = -(.16f * MathF.Sin(t * 1.7f) + .95f * t * t * t); y = 1 - MathF.Pow(t, 1.7f); }
            return new(x, y * high - .06f + off * (t < 0 ? 1 : .5f), z * (.6f + .3f * high) + bow - (t > 0 ? off : 0));
        }
        float White(float u, float v)
        {
            float x = (u - .5f) * 78, t = v * 2 - 1, streak = FloeShape.Murk(new Vector2(x * 2.3f, t * 2.6f), 4, 99, .62f), broken = FloeShape.Murk(new Vector2(x / 6, 9), 2, 100), cut = float.Lerp(.95f, .40f, South.Smooth(-1, -.12f, t)) - .30f * (broken - .5f); float over = streak - cut; return Math.Clamp(over * .7f, -.09f, .06f) + (over > 0 ? .11f * FloeShape.Murk(new Vector2(x * 4, t * 9), 3, 101) : 0);
        }
        const int parts = 12; var swell = new Shape(); var foam = new Shape(); for (int k = 0; k < parts; k++) { int part = k; float Part(float u) => (part + u) / parts; swell.Sheet((w, v) => { float u = Part(w); return At(u, v, .07f * (FloeShape.Murk(new Vector2(u * 90, v * 14), 3, 102) - .5f)); }, 46, 40, (u, v) => new(Part(u) * 78, v * 5)); yield return (null, null); foam.Sheet((u, v) => At(Part(u), v, White(Part(u), v)), 100, 52, (u, v) => new(Part(u) * 78, v * 5)); yield return (null, null); }
        static Mesh Skin(Shape shape, PbrMaterial skin) { var made = shape.Build(Looks.Tar); return new Mesh(made.Vertices, made.Indices) { Material = skin }.Drawn(); } yield return (Skin(swell, new PbrMaterial(new(.085f, .135f, .155f, 1), 0, .34f)), Skin(foam, new PbrMaterial(new(.66f, .71f, .75f, 1), 0, .95f)));
    }
    private Mesh? _bowl;
    // Deep below the eye, and close under the water far away.
    private static Mesh Bowl()
    {
        (float Far, float Deep)[] rings = [(0, 5), (13, 5), (18, 3.6f), (26, 2.4f), (40, 1.7f), (80, 1.3f), (400, 1.3f), (9000, 1.3f)]; const int around = 48; var made = new Shape();
        Vector3 At(int ring, int k) { var (s, c) = MathF.SinCos(k * MathF.Tau / around); return new(rings[ring].Far * c, -rings[ring].Deep, rings[ring].Far * s); }
        for (int r = 1; r < rings.Length; r++) for (int k = 0; k < around; k++) made.Quad(At(r, k), At(r, k + 1), At(r - 1, k + 1), At(r - 1, k)); return made.Build(Looks.Tar);
    }
    private readonly List<ParticleEmitter> _spray = []; private ParticleEmitter? _shore;
    private static readonly ParticleEffect Crest = new() { Capacity = 900, Rate = 520, Lifetime = new(.7f, 1.7f), Shape = ParticleShape.Box, ShapeSize = new(36, .12f, .5f), Direction = Vector3.Normalize(new(0, .9f, .45f)), Spread = .5f, Speed = new(.8f, 3.2f), Gravity = new(0, -4.4f, 0), Drag = .8f, Size = new(.5f, 1.5f), SizeCurve = new(.5f, 1, 1.5f, 2.1f), Opacity = new(.9f, .65f, .3f, 0), StartColor = new(.80f, .85f, .90f), EndColor = new(.74f, .80f, .86f), Look = ParticleLook.Puff, SoftDistance = .3f };
    private static readonly ParticleEffect Beach = Crest with { Rate = 330, ShapeSize = new(60, .15f, 1.2f), Speed = new(.6f, 2.6f), Size = new(.6f, 1.7f) };
    private void Spray(Scene scene, in Sight sight)
    {
        if (!sea.Surf && sea.Crests.Count == 0) { _spray.Clear(); _shore = null; return; }
        _spray.RemoveAll(s => !sea.Crests.Any(z => MathF.Abs(z - s.Position.Z) < 2)); float x = sight.Eye.X;
        float ours = sea.Boats.Count > 0 ? sea.Boats[0].At.Z : 0; foreach (float crest in sea.Crests)
        {
            float z = crest + Sea.Runs * World.Dt * (1 - sight.Blend);
            // Near the boat the water itself rises. Farther off this stands for it, up to the beach.
            float full = MathF.Max(South.Smooth(5, 11, ours - z), South.Smooth(9, 14, z - ours)) * South.Smooth(10, -8, z) * South.Smooth(Sea.Shore - .5f, Sea.Shore + 5, z); if (full > .02f) { Instance[] here = [new(Matrix4x4.CreateScale(1, full, .4f + .6f * full) * Matrix4x4.CreateTranslation(4, 0, z), Vector4.One)]; scene.Batches.Add(new(_swell!, here) { Passes = RenderPass.Color, Id = "surf" }); scene.Batches.Add(new(_foam!, here) { Passes = RenderPass.Color, Id = "surf_foam" }); }
            var spray = _spray.Find(s => MathF.Abs(s.Position.Z - z) < 2); if (spray == null) { if (z > 7) continue; _spray.Add(spray = new(Crest, (uint)_spray.Count + 81, new(x, .6f, z), sight.Seconds)); }
            spray.Position = new(spray.Position.X, .62f, z); spray.Advance(sight.Seconds); spray.Draw(scene);
        }
        _shore ??= new(Beach, 91, new(0, .25f, Sea.Shore - 1), sight.Seconds - 1); _shore.Advance(sight.Seconds); _shore.Draw(scene);
    }

    // Hundreds of pieces go into these in every picture. New lists for each would keep the collector busy.
    private readonly List<Instance>[] _heaps = [.. Enumerable.Range(0, 16).Select(_ => new List<Instance>())]; private readonly Dictionary<(int, int), float> _levels = [];
    private Span<List<Instance>> Heaps(int from, int count) { var some = _heaps.AsSpan(from, count); foreach (var heap in some) heap.Clear(); return some; }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (_water == null) return; var still = new[] { new Instance(Matrix4x4.Identity, Vector4.One) };
        // The land ends some hundred metres out. Without ground below it the sea would take on the colour of the sky, because fog looks for what stands behind.
        // Mist does the same: it lies over the water as thick as over what stands behind it. So near the water the bed comes up to it, or whoever swims would stand out as a dark hole in white.
        scene.Batches.Add(sight.Eye.Y > 14 ? new(_bed!, still) { StaticTransforms = true, Passes = RenderPass.Color, Id = "seabed" } : new(_bowl!, [new(Matrix4x4.CreateTranslation(sight.Eye.X, 0, sight.Eye.Z), Vector4.One)]) { Passes = RenderPass.Color, Id = "seabed" });
        for (int k = 0; k < 10; k++) if (_pack[k].Length > 0) scene.Batches.Add(new(_far[k], _pack[k]) { StaticTransforms = true, Passes = RenderPass.Color, Id = "ice_far" });
        _cakes.RemoveAll(c => c.Floe.Gone); if (_cakes.Count != sea.Floes.Count) { var known = _cakes.Select(c => c.Floe).ToHashSet(); /* The shelf breaks into a dozen pieces at once. */ _ = Looks.Floe; _cakes.AddRange(Work.Each([.. sea.Floes.Where(known.Add)], floe => { var cake = Bake(floe, Wardrobe.Early); cake.Made[1] ??= Make(floe, 1); return cake; })); }
        foreach (var cake in _cakes) { var (at, turned) = cake.Floe.Place(sight.Blend); float gap = Vector3.Distance(at, sight.Eye) - cake.Floe.Radius; scene.Batches.Add(new(Cracked(cake.Floe, Pick(cake, gap)), [new(cake.Floe.Pose(sight.Blend), Lies(turned, gap < 40 ? Swell(cake.Floe, at, turned, sight.Eye) : 0))]) { StaticTransforms = cake.Floe.Held, Id = "ice_floe", Passes = gap < 48 ? RenderPass.Both : RenderPass.Color }); if (gap > 40) { cake.Made[2] = null; if (cake.Level == 2) cake.Soon = null; } }
        var plates = Heaps(0, 4); foreach (var cake in _cakes) if (cake.Plates.Length > 0 && Vector3.DistanceSquared(cake.Floe.At, sight.Eye) < 110 * 110) { var pose = cake.Floe.Pose(sight.Blend); foreach (var (at, kind) in cake.Plates) plates[kind].Add(new(at * pose, Loose)); }
        for (int k = 0; k < 4; k++) if (plates[k].Count > 0) scene.Batches.Add(new(_plates[k], [.. plates[k]]) { Id = "ice_plates" });
        Spray(scene, sight);
        // Crumbs of ice swim along every edge that is near.
        var crumbs = Heaps(4, 4); _levels.Clear(); float blend = sight.Blend; float Post(int i, int j) { if (!_levels.TryGetValue((i, j), out float h)) _levels[(i, j)] = h = sea.Height(new(i / .8f, 0, j / .8f), blend); return h; }
        float Level(Vector3 p) { float u = p.X * .8f, v = p.Z * .8f; int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v); return float.Lerp(float.Lerp(Post(i, j), Post(i + 1, j), u - i), float.Lerp(Post(i, j + 1), Post(i + 1, j + 1), u - i), v - j); }
        foreach (var cake in _cakes)
        {
            var (at, turned) = cake.Floe.Place(sight.Blend); if (Vector3.Distance(at, sight.Eye) - cake.Floe.Radius > 16) continue; var x = Vector3.Transform(Vector3.UnitX, turned); float yaw = MathF.Atan2(-x.Z, x.X); var (sin, cos) = MathF.SinCos(yaw);
            foreach (var (p, size, turn, kind) in cake.Crumbs) { var q = new Vector3(at.X + p.X * cos + p.Y * sin, 0, at.Z - p.X * sin + p.Y * cos); float far = Vector2.Distance(new(q.X, q.Z), new(sight.Eye.X, sight.Eye.Z)); if (far > 16 || far > 7 && size < .035f || Inside(q)) continue; q.Y = Level(q) - size * .12f; crumbs[kind].Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(turn * 5) * Matrix4x4.CreateRotationY(turn + yaw) * Matrix4x4.CreateTranslation(q), Loose)); }
        }
        for (int k = 0; k < 4; k++) if (crumbs[k].Count > 0) scene.Batches.Add(new(_crumb[k], [.. crumbs[k]]) { Passes = RenderPass.Color, Id = "ice_crumb" });
        bool Inside(Vector3 p) { foreach (var boat in sea.Boats) { var l = boat.In(p with { Y = boat.At.Y }, blend); if (MathF.Abs(l.Z) < Whaleboat.Long / 2 && MathF.Abs(l.X) < Whaleboat.Beam(l.Z / Whaleboat.Long * 2) + .05f) return true; } return false; }
        // Brash bobs, and makes way for a hull.
        var bits = Heaps(8, 8);
        foreach (var (at, size, turn, kind) in _brash)
        {
            var p = at; float dx = p.X - sight.Eye.X, dz = p.Z - sight.Eye.Z, far = dx * dx + dz * dz; if (far > 130 * 130 || far > 45 * 45 && size < .3f) continue; float tilt = 0; if (far < 40 * 40 || far < 60 * 60 && size > .5f) { p.Y = sea.Height(p, blend); if (far < 16 * 16) tilt = (sea.Height(p + new Vector3(.4f, 0, 0), blend) - p.Y) * 2; }
            foreach (var boat in sea.Boats) { var local = boat.In(p with { Y = boat.At.Y }, blend); float l = local.Z / (Whaleboat.Long / 2 + size), w = Whaleboat.Beam(Math.Clamp(l, -1, 1)) + size * .5f + .04f; if (MathF.Abs(l) > 1 || MathF.Abs(local.X) > w) continue; var side = boat.Out(new(local.X < 0 ? -w : w, 0, local.Z), blend); (p.X, p.Z) = (side.X, side.Z); }
            bits[far < 14 * 14 ? kind + 4 : kind].Add(new(Matrix4x4.CreateScale(size, size * .8f, size) * Matrix4x4.CreateRotationZ(tilt + .3f * MathF.Sin(turn * 7)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(p + new Vector3(0, -.03f * size, 0)), Loose));
        }
        for (int k = 0; k < 8; k++) if (bits[k].Count > 0) scene.Batches.Add(new(k < 4 ? _bits[k] : _close[k - 4], [.. bits[k]]) { Id = "ice_brash" });
        foreach (var boat in sea.Boats) BoatLook.Draw(scene, boat, sight);
        if (sea.Under(sight.Blend) is { } below && _below != null) { var chain = new Instance[15]; var side = Vector3.Normalize(Vector3.Cross(below.Way, Vector3.UnitY)); for (int k = 0; k < 15; k++) { float t = k / 14f, wide = 5.2f * sea.Bulk * MathF.Pow(MathF.Sin(MathF.Pow(1 - t, 1.5f) * 2.9f + .16f), .7f); var p = below.At - below.Way * (t * 46 - 20) + side * (MathF.Sin(t * 5 - sight.Seconds * .9f) * 3.4f * sea.Bulk * t) + new Vector3(0, -1.6f * sea.Bulk * t, 0); chain[k] = new(Matrix4x4.CreateScale(wide, wide * .55f, 3.6f) * Matrix4x4.CreateRotationY(MathF.Atan2(-below.Way.X, -below.Way.Z)) * Matrix4x4.CreateTranslation(p), new(.05f, .06f, .06f, 1)); }
            // Lights open along its back like eyes, look about for a second or two, and close again.
            var lights = new List<Instance>(); for (int k = 0; k < (sea.Bulk < 1 ? 90 : 420); k++)
            {
                float R(int n) => SeededNoise.At(k, n, 3, 97); float t = .06f + .84f * R(1), open = MathF.Sin(sight.Seconds * (.5f + .5f * R(2)) + 40 * R(3)); if (open < .25f) continue; float at = t * 14; int j = Math.Min(13, (int)at); var a = chain[j].Model; var b = chain[j + 1].Model; float wide = float.Lerp(a.M11 * a.M11 + a.M13 * a.M13, b.M11 * b.M11 + b.M13 * b.M13, at - j); wide = MathF.Sqrt(wide); float round = (R(4) - .5f) * 2.3f;
                var p = Vector3.Lerp(a.Translation, b.Translation, at - j) + side * (wide * .97f * MathF.Sin(round)) + new Vector3(0, wide * .53f * MathF.Cos(round), 0); lights.Add(new(Matrix4x4.CreateScale((.05f + .19f * R(5) * R(5)) * MathF.Pow(sea.Bulk, .3f) * MathF.Min(1, (open - .25f) * 3)) * Matrix4x4.CreateTranslation(p), Vector4.One));
            }
            scene.Batches.Add(new(_below, chain) { Id = "below" }); if (lights.Count > 0) scene.Batches.Add(new(_eye!, [.. lights]) { Passes = RenderPass.Color, Id = "below_eyes" }); }
        scene.Reflections ??= new ScreenReflections(1, 60); _water.Append(scene, sight.Blend); foreach (var boat in sea.Boats) { var (at, turn) = boat.Place(sight.Blend); _water.AppendHull(scene, boat.Hull, at, turn, sight.Blend); } scene.SortTransparent(sight.Eye);
    }
}
