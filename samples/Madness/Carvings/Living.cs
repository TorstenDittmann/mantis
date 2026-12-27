using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// What the histories are made of: carved stone that lives. The figures are the bodies of the real Old Ones in stone and old paint, a shoggoth is a heap
/// of discs as the best carvers cut it, and the places are laid of dressed blocks. Art/carvings/stonework.glsl is the stone of them all.
/// </summary>
internal static class Living
{
    private static ShaderMaterial Of(string surface, MaterialState? state = null) => Stock.Core.Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f), state ?? new MaterialState { Blend = MaterialBlend.Opaque });
    /// <summary>How much paint has come back into the stone, from 0 to 1. The materials are few, so it goes in steps.</summary>
    private static readonly Dictionary<(string, int), ShaderMaterial> Dyed = Stock.Passing(new Dictionary<(string, int), ShaderMaterial>());
    private static ShaderMaterial Dye(string surface, float alive, float wet = 0, float tide = -100) { int step = (int)MathF.Round(Math.Clamp(alive, 0, 1) * 40); return Dyed.TryGetValue((surface, step), out var made) ? made : Dyed[(surface, step)] = Of(surface).With("alive", new Vector4(step / 40f, wet, tide, 0)); }

    // ---- The Old Ones

    private static SkinnedModel Near => s_near ??= ElderSkin.Build(Of("carving_figure"), Of("carving_figure"), .8f).Drawn();
    private static SkinnedModel Far => s_far ??= ElderSkin.Build(Of("carving_figure"), Of("carving_figure"), .3f).Drawn();

    public static void Forget() => s_near = s_far = null;
    /// <summary>Builds both behind the page, a little at a time. A page is trimmed, so each history must stand here by its name.</summary>
    public static IEnumerable<bool> Load() { yield return Far != null; RuntimeHelpers.RunClassConstructor(typeof(Coming).TypeHandle); yield return true; RuntimeHelpers.RunClassConstructor(typeof(Rebellion).TypeHandle); yield return true; RuntimeHelpers.RunClassConstructor(typeof(Wars).TypeHandle); yield return true; RuntimeHelpers.RunClassConstructor(typeof(Cold).TypeHandle); yield return true; if (s_near == null) foreach (var step in ElderSkin.Steps(Of("carving_figure"), Of("carving_figure"), .8f)) { s_near = step ?? s_near; yield return true; } }
    private static SkinnedModel? s_near, s_far;

    /// <summary>One Old One in a history. It moves by the ticks of the history and only for the picture.</summary>
    internal sealed class Figure(int seed)
    {
        private readonly ElderMotion _motion = new(seed); private SkinPose? _near, _far; private int _done = -1, _since; private string? _was;
        /// <summary>It has lost its head.</summary>
        public bool Headless { set => _motion.Head = value ? 0 : 1; }
        /// <summary>Move it up to a tick. It stands at <paramref name="feet"/> and does an act of <see cref="ElderActs"/>, or nothing.</summary>
        public void Move(int tick, Vector3 feet, float yaw, string? act, Vector3? target, Vector3? watch, bool dead = false)
        {
            if (_settles is { } settles) { if (settles.IsCompleted || Thrift.Curtain || Heaven.Still) { settles.Wait(); _settles = null; } else return; }
            if (act != _was) (_was, _since) = (act, 0); int came = tick - _seen; _seen = tick; if (_done < 0 || tick < _done || tick - _done > 90) (_done, came) = (tick - 60, 0);
            // A second goes by before it is seen, so that nothing about it still swings into place. For a crowd that is too much for one picture: a worker does it, or a browser in a few pictures.
            _behind = false;
            if (tick - _done > 12 && !Thrift.Curtain && !Heaven.Still)
            {
                if (!Work.Alone) { _settles = Task.Run(Steps); return; }
                int most = _done + Math.Max(6, came * 2); if (_behind = tick > most) tick = most;
            }
            Steps();
            void Steps() { for (; _done < tick; _done++) _motion.Tick(new(feet, yaw, act, _since++, "none", 0, target, watch, false, dead), at => at with { Y = feet.Y }); }
        }
        private Task? _settles; private int _seen; private bool _behind;
        public void Draw(Scene scene, Vector3 eye, float blend, float alive, string id, float crude = 0, float close = 9, float size = 1)
        {
            if (_settles != null || _behind) return; var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, blend); if (_motion.Bones[0].Name == null) return; bool near = Vector3.Distance(at, eye) < close;
            var pose = near ? _near ??= Near.CreatePose(SkinningMode.Gpu) : _far ??= Far.CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(-float.Lerp(from.Turn, to.Turn, blend)) * Matrix4x4.CreateTranslation(at), new(0, crude, alive, 1));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = id };
        }
    }

    // ---- The shoggoths

    // Rings from the top to the ground, or from the root to the tip of an arm. The position says only which vertex it is.
    private static (Vertex[], uint[]) Net(int rings, int round)
    {
        var points = new Vertex[(rings + 1) * (round + 1)]; var order = new List<uint>();
        for (int i = 0; i <= rings; i++) for (int j = 0; j <= round; j++) { var (s, c) = MathF.SinCos(j * MathF.Tau / round); points[i * (round + 1) + j] = new(new(c, s, i / (float)rings), Vector3.UnitZ, Vector4.One, new(j / (float)round, i / (float)rings)); if (i < rings && j < round) { uint a = (uint)(i * (round + 1) + j), b = a + (uint)round + 1; order.AddRange(a, a + 1, b, a + 1, b + 1, b); } }
        return (points, [.. order]);
    }
    private static readonly (Vertex[], uint[]) Heap = Net(110, 220), Arm = Net(70, 40), Smooth = Net(110, 72), Ball = Net(28, 40);

    /// <summary>Everything of one or more shoggoths in a picture.</summary>
    internal sealed class Flesh
    {
        private readonly List<Instance> _heaps = [], _arms = [], _eyes = []; private readonly List<Vector4> _heapData = [], _armData = [];
        /// <summary>How far what is added next has grown, from 0 that obeys to 4 that does not. See <see cref="Growth"/>.</summary>
        public float Stage = 4;
        private float Named(float number) => MathF.Floor(number) + Math.Clamp(Stage, 0, 4) / 5;
        /// <param name="wide">Its half width at the ground, and how high it is.</param>
        /// <param name="time">Its own time in seconds. It stands still when that does.</param>
        /// <param name="block">How far it has made itself a block with edges, up to 1. A block has no skirt and does not lean.</param>
        public void Add(Vector3 at, float yaw, float wide, float tall, float skirt, float lean, float time, float number, float block = 0) { _heaps.Add(new(Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at), block > 0 ? new(wide, tall, -MathF.Min(block, 1), 1) : new(wide, tall, skirt * wide, lean))); _heapData.Add(new(0, time, Named(number), wide * .40f)); }
        /// <summary>One that has been pulled into a shape, with the size that it has on each side. <paramref name="block"/> is how far it has made itself a block with edges, up to 1.</summary>
        public void Mound(Vector3 at, Vector3 size, float time, float number, float block = 0) { _heaps.Add(new(Matrix4x4.CreateTranslation(at), new(size.X * (.56f - .01f * block), size.Y, -Math.Clamp(block, .001f, 1), size.Z / size.X))); _heapData.Add(new(0, time, Named(number), MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * .33f)); }
        /// <summary>An arm along a curve, given by its two ends and two points that pull it.</summary>
        public void Reach(Vector3 from, Vector3 by, Vector3 past, Vector3 to, float root, float tip, float time, float number) { Vector3 a = by - from, b = past - from, c = to - from; _arms.Add(new(new(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, from.X, from.Y, from.Z, 1), new(root, tip, 0, 0))); _armData.Add(new(1, time, Named(number), root * 1.1f)); }
        /// <summary>An eye that looks along <paramref name="way"/>.</summary>
        public void Eye(Vector3 at, Vector3 way, float size, float open, float bright, float number, float alive = 1) { var z = Vector3.Normalize(way); var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .95f ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Cross(z, x); _eyes.Add(new(new(x.X * size, x.Y * size, x.Z * size, 0, y.X * size, y.Y * size, y.Z * size, 0, z.X * size, z.Y * size, z.Z * size, 0, at.X, at.Y, at.Z, 1), new(open, bright * alive, number, alive))); }
        private static readonly Mesh Lens = new([.. Ball.Item1.Select(v => { var (s, c) = MathF.SinCos(v.Position.Z * MathF.PI); var n = new Vector3(v.Position.X * s, v.Position.Y * s, c); return new Vertex(n, n, Vector4.One, new(v.Position.Z, v.UV.X)); })], [.. Ball.Item2]);
        /// <summary>What came from outside: the same matter, but green and dark, with gold in its wounds.</summary>
        public void Foreign(Scene scene, float hurt, string id) { int step = (int)(Math.Clamp(hurt, 0, 1) * 8); if (!Wounds.TryGetValue(step, out var skin)) Wounds[step] = skin = Of("carving_mass").With("alive", new Vector4(1, 1, step / 8f, 0)); Draw(scene, 1, id, skin); }
        private static readonly Dictionary<int, ShaderMaterial> Wounds = Stock.Passing(new Dictionary<int, ShaderMaterial>());
        public void Young(Scene scene, string id) => Draw(scene, 1, id, Pale ??= Of("carving_mass").With("alive", new Vector4(1, 0, 0, 1))); private static ShaderMaterial? Pale;
        public void Draw(Scene scene, float alive, string id, ShaderMaterial? own = null)
        {
            var skin = own != null ? own : alive < 0 ? _nothing ??= Of("carving_mass").With("alive", new Vector4(-1, 0, 0, 0)) : Dye("carving_mass", alive); void Put((Vertex[], uint[]) net, List<Instance> parts, List<Vector4> data, string part) { if (parts.Count == 0) return; scene.Batches.Add(new(new Mesh(net.Item1, net.Item2) { Shading = skin }, [.. parts]) { Data = [.. data], Id = id + part, Passes = RenderPass.Color });
                // The smooth body inside it throws its shadow, or the blisters would throw stripes on themselves.
                scene.Batches.Add(new(new Mesh(net.Item1, net.Item2) { Shading = skin }, [.. parts]) { Data = [.. data.Select(d => d with { X = d.X + .25f })], Id = id + part + "-shadow", Passes = RenderPass.Shadow });
            }
            Put(Heap, _heaps, _heapData, "-heap"); Put(_arms.Count > 16 ? Arm : Smooth, _arms, _armData, "-arms"); if (_eyes.Count > 0) scene.Batches.Add(new(new Mesh(Lens.Vertices, Lens.Indices) { Shading = _lens ??= Of("carving_eye") }, [.. _eyes]) { Id = id + "-eyes" });
            // The batches hold copies. The next picture starts empty.
            _heaps.Clear(); _heapData.Clear(); _arms.Clear(); _armData.Clear(); _eyes.Clear(); Stage = 4;
        }
        private static ShaderMaterial? _lens, _nothing;
    }

    // ---- Things of stone

    /// <summary>A shape that is put together from bands and boxes, with UV in metres. The alpha of its color is 0, so that no joints are drawn on it.</summary>
    internal sealed class Shape
    {
        private readonly List<Vertex> _points = []; private readonly List<uint> _order = [];
        /// <summary>A turned or bent rod through some points, with a width at each. <paramref name="round"/> is how many sides it has.</summary>
        public Shape Rod(ReadOnlySpan<Vector3> at, ReadOnlySpan<float> wide, int round, Vector4 tone)
        {
            int first = _points.Count; float along = 0; var x = Vector3.UnitX;
            for (int i = 0; i < at.Length; i++)
            {
                var way = Vector3.Normalize(at[Math.Min(i + 1, at.Length - 1)] - at[Math.Max(i - 1, 0)]); x -= way * Vector3.Dot(x, way); if (x.LengthSquared() < .01f) x = Vector3.Cross(way, MathF.Abs(way.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY); x = Vector3.Normalize(x); var y = Vector3.Cross(way, x); if (i > 0) along += Vector3.Distance(at[i], at[i - 1]);
                float slope = (wide[Math.Min(i + 1, at.Length - 1)] - wide[Math.Max(i - 1, 0)]) / MathF.Max(.001f, Vector3.Distance(at[Math.Min(i + 1, at.Length - 1)], at[Math.Max(i - 1, 0)]));
                for (int j = 0; j <= round; j++) { var (s, c) = MathF.SinCos(j * MathF.Tau / round); var n = x * c + y * s; _points.Add(new(at[i] + n * wide[i], Vector3.Normalize(n - way * slope), tone, new(j / (float)round * wide[i] * MathF.Tau, along))); }
            }
            uint w = (uint)round + 1; for (uint i = 0; i + 1 < at.Length; i++) for (uint j = 0; j < round; j++) { uint a = (uint)first + i * w + j, b = a + w; _order.AddRange([a, a + 1, b, a + 1, b + 1, b]); } return this;
        }
        /// <summary>A flat outline in X and Y that stands out along Z, with a slanted edge.</summary>
        public Shape Plate(ReadOnlySpan<Vector2> outline, Vector2 middle, float back, float front, float slant, Vector4 tone)
        {
            int n = outline.Length; uint top = (uint)_points.Count; _points.Add(new(new(middle, front), Vector3.UnitZ, tone, middle)); foreach (var p in outline) { var inner = p + (middle - p) * slant; _points.Add(new(new(inner, front), Vector3.UnitZ, tone, inner)); } for (uint i = 0; i < n; i++) _order.AddRange([top, top + 1 + i, top + 1 + (i + 1) % (uint)n]);
            for (int i = 0; i < n; i++) { Vector2 a = outline[i], b = outline[(i + 1) % n], c = a + (middle - a) * slant, d = b + (middle - b) * slant; Vector3 p = new(a, back), q = new(b, back), r = new(d, front), s = new(c, front); var up = Vector3.Normalize(Vector3.Cross(q - p, s - p)); uint f = (uint)_points.Count; float l = Vector2.Distance(a, b), h = front - back; _points.AddRange([new(p, up, tone, new(0, 0)), new(q, up, tone, new(l, 0)), new(r, up, tone, new(l, h)), new(s, up, tone, new(0, h))]); _order.AddRange([f, f + 1, f + 2, f, f + 2, f + 3]); } return this;
        }
        public static Vector2[] Star(Vector2 at, float far, float near, float turn = 0) => [.. Enumerable.Range(0, 10).Select(i => { var (s, c) = MathF.SinCos(turn + i * MathF.PI / 5); return at + new Vector2(-s, c) * (i % 2 == 0 ? far : near); })];
        public static Vector2[] Box(Vector2 low, Vector2 high) => [low, new(high.X, low.Y), high, new(low.X, high.Y)];
        public Shape Turned(Matrix4x4 way, Action<Shape> more) { int first = _points.Count; more(this); for (int i = first; i < _points.Count; i++) _points[i] = _points[i] with { Position = Vector3.Transform(_points[i].Position, way), Normal = Vector3.Normalize(Vector3.TransformNormal(_points[i].Normal, way)) }; return this; }
        public (Vertex[], uint[]) Done() => ([.. _points], [.. _order]);
    }
    private static readonly Dictionary<string, (Vertex[], uint[])> Large = Stock.Passing(new Dictionary<string, (Vertex[], uint[])>());
    /// <summary>A large shape that only the chapter of the histories needs. It is made when it is first seen, and let go when the next chapter begins.</summary>
    public static (Vertex[], uint[]) Kept(string id, Func<(Vertex[], uint[])> make) => Large.TryGetValue(id, out var made) ? made : Large[id] = make();
    /// <summary>Loose stone. Its color says how light it is, with alpha 0 for bare stone, .2 for verdigris and .3 for ochre.</summary>
    public static Batch Thing((Vertex[], uint[]) shape, Instance[] at, float alive, string id) => new(new Mesh(shape.Item1, shape.Item2) { Shading = Dye("carving_hall", alive, .8f, -199.3f) }, at) { Id = id };

    /// <summary>Tones for loose things: bare stone, and stone painted with ochre or verdigris.</summary>
    public static readonly Vector4 Bare = new(1.7f, 1.62f, 1.42f, 0), Ochre = new(3.2f, 3.0f, 2.6f, .3f), Green = new(2.2f, 2.2f, 2.0f, .2f);
    // The weapon: a star with five points in a ring, in the fingers of an arm that branches as theirs do. The middle of the star is at zero, and +Z looks back at the eye.
    private static readonly (Vertex[], uint[]) Weapon = new Shape().Plate(Shape.Star(default, .125f, .042f), default, -.012f, .014f, .5f, Ochre).Turned(Matrix4x4.Identity, s =>
    {
        s.Rod([.. Enumerable.Range(0, 31).Select(i => .088f * new Vector3(MathF.Cos(i * MathF.Tau / 30), MathF.Sin(i * MathF.Tau / 30), 0))], [.. Enumerable.Repeat(.0085f, 31)], 8, Bare);
        Vector3 wrist = new(.15f, -.27f, .10f), elbow = new(.40f, -.62f, .34f); s.Rod([.. Enumerable.Range(0, 41).Select(i => Bend(elbow, new(.34f, -.36f, .30f), wrist, i / 40f))], [.. Enumerable.Range(0, 41).Select(i => (.062f - .026f * i / 40f) * (i % 4 == 0 ? .86f : 1))], 14, Green);
        for (int k = 0; k < 5; k++) { float a = -.9f + k * .62f - MathF.PI / 2; var grip = .088f * new Vector3(MathF.Cos(a), MathF.Sin(a), 0); var tip = grip * .62f + new Vector3(0, 0, .03f); s.Rod([.. Enumerable.Range(0, 25).Select(i => i / 24f).Select(t => t < .75f ? Bend(wrist, wrist * .5f + grip * 1.1f + new Vector3((k - 2) * .035f, -.02f, -.05f), grip * 1.12f + new Vector3(0, 0, -.012f), t / .75f) : Bend(grip * 1.12f + new Vector3(0, 0, -.012f), grip * 1.25f + new Vector3(0, 0, .035f), tip, (t - .75f) / .25f))], [.. Enumerable.Range(0, 25).Select(i => (.018f - .0135f * i / 24f) * (i % 3 == 0 ? .84f : 1))], 9, Green); }
    }).Done();
    /// <summary>A point of a curve from a to c that b pulls.</summary>
    public static Vector3 Bend(Vector3 a, Vector3 b, Vector3 c, float t) => a * ((1 - t) * (1 - t)) + b * (2 * t * (1 - t)) + c * (t * t);

    /// <summary>The weapon in one of the five arms of the player, before the eye. <paramref name="low"/> takes it down, and its points show the charge.</summary>
    public static void Hold(Scene scene, in Sight sight, float kick, float time, float low, float charge, float alive)
    {
        var back = -sight.Forward; var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); var top = Vector3.Cross(right, sight.Forward); var hand = sight.Eye - back * (.72f - kick * .12f) + right * .30f - top * (.24f + MathF.Sin(time * .03f) * .006f + .10f * low);
        var held = Matrix4x4.CreateRotationZ(-.18f) * Matrix4x4.CreateRotationY(-.38f) * new Matrix4x4(right.X, right.Y, right.Z, 0, top.X, top.Y, top.Z, 0, back.X, back.Y, back.Z, 0, hand.X, hand.Y, hand.Z, 1); scene.Batches.Add(Thing(Weapon, [new(held, Vector4.One)], alive, "history-weapon") with { Passes = RenderPass.Color });
        var sparks = new List<Instance>(); for (int i = 0; i < 5; i++) if (charge > i + .99f) { var (s, c) = SinCos(i * Math.Tau / 5); sparks.Add(new(Matrix4x4.CreateScale(.0085f) * Matrix4x4.CreateTranslation(Vector3.Transform(new Vector3(-s * .118f, c * .118f, .012f), held)), Vector4.One)); }
        if (sparks.Count > 0) scene.Batches.Add(new(Spark, [.. sparks]) { Id = "history-sparks", Passes = RenderPass.Color });
    }
    /// <summary>A shot of the weapon as a carver cuts it: leaves of gold along its way, laid like the strokes of a chisel, and the same strokes along the floor. They crack and fall.</summary>
    public static void Cuts(Scene scene, List<(Vector3 From, Vector3 To, int At)> rays, float time, Func<Vector3, float> floor)
    {
        var leaves = new List<Instance>(); foreach (var (from, to, at) in rays)
        {
            float age = time - at, metres = Vector3.Distance(from, to); if (age is < 0 or > 24 || metres < .2f) continue; var way = (to - from) / metres; var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var top = Vector3.Cross(side, way); int count = Math.Min(110, (int)(metres / .16f));
            for (int i = 0; i < count; i++)
            {
                // The front runs along it in five ticks, and what it leaves behind breaks from the hand on.
                float along = (i + .5f) / count, own = age - along * 5; if (own < 0) continue; float crack = Math.Clamp((own - 4) / 15, 0, 1), size = (1 - crack * crack) * (.7f + .3f * MathF.Sin(i * 2.4f)); if (size < .02f) continue; int k = i % 2 * 2 - 1;
                var turn = Matrix4x4.CreateFromAxisAngle(Vector3.UnitZ, k * (.42f + crack * 1.4f)) * Matrix4x4.CreateFromAxisAngle(Vector3.UnitX, crack * (i % 5 - 2)); Matrix4x4 Frame(Vector3 x, Vector3 y, Vector3 z, Vector3 o) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, o.X, o.Y, o.Z, 1);
                var spot = Vector3.Lerp(from, to, along) + side * k * (.02f + crack * .22f) + top * (.03f * MathF.Sin(i * 1.7f)) - Vector3.UnitY * crack * crack * .7f; leaves.Add(new(Matrix4x4.CreateScale(new Vector3(1.3f, 1.45f, 1.3f) * size) * turn * Frame(top, way, side, spot), Vector4.One));
                if (i % 2 == 0 || i < 4) continue; var ground = spot with { Y = floor(spot) + .015f }; if (Vector3.DistanceSquared(ground, spot) > 9) continue; var flat = way with { Y = 0 }; if (flat.LengthSquared() < .05f) continue; flat = Vector3.Normalize(flat); k = i / 2 % 2 * 2 - 1; ground += side * k * .11f; leaves.Add(new(Matrix4x4.CreateScale(new Vector3(1.6f, 1.7f, .5f) * (1 - crack)) * Matrix4x4.CreateRotationZ(-k * .75f) * Frame(side, flat, Vector3.UnitY, ground), Vector4.One));
            }
            // Where it lands, the strokes stand round the place like the rays of a star.
            float hit = age - 5; if (hit > 0) for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10, open = MathF.Min(1, hit / 4), gone = Math.Clamp((hit - 5) / 13, 0, 1); var out_ = top * MathF.Cos(a) + side * MathF.Sin(a); var across = Vector3.Cross(out_, way); var spot = to - way * (.06f + gone * .3f) + out_ * (.16f + (i % 2 == 0 ? .26f : .14f) * open) - Vector3.UnitY * gone * gone * .5f; leaves.Add(new(Matrix4x4.CreateScale((i % 2 == 0 ? 1.5f : .9f) * open * (1 - gone)) * new Matrix4x4(across.X, across.Y, across.Z, 0, out_.X, out_.Y, out_.Z, 0, -way.X, -way.Y, -way.Z, 0, spot.X, spot.Y, spot.Z, 1), Vector4.One)); }
        }
        if (leaves.Count > 0) scene.Batches.Add(new(Gilt, [.. leaves]) { Id = "history-cuts", Passes = RenderPass.Color });
    }
    // A stroke of the chisel: long, pointed at both ends, with a ridge.
    private static readonly Mesh Gilt = Stroke();
    private static Mesh Stroke() { var (points, order) = new Shape().Plate([new(0, -.17f), new(.032f, -.03f), new(.022f, .09f), new(0, .17f), new(-.022f, .09f), new(-.032f, -.03f)], default, -.006f, .010f, .75f, Vector4.One).Plate([new(0, .17f), new(.022f, .09f), new(.032f, -.03f), new(0, -.17f), new(-.032f, -.03f), new(-.022f, .09f)], default, -.006f, -.012f, .75f, Vector4.One).Done(); return new(points, order) { Material = new PbrMaterial(new(1, .72f, .30f, 1), 1, .28f, new(1.5f, .62f, .10f)) }; }
    private static readonly Mesh Spark = new([.. Net(6, 10).Item1.Select(v => { var (s, c) = MathF.SinCos(v.Position.Z * MathF.PI); var n = new Vector3(v.Position.X * s, v.Position.Y * s, c); return new Vertex(n, n, Vector4.One, default); })], Net(6, 10).Item2) { Material = new PbrMaterial(Vector4.One, 0, .4f, new(2.4f, 1.4f, .45f)) };

    /// <summary>Stone that nobody finished, under snow: bare, roughly pointed, with the lines of the carver still on it.</summary>
    public static Batch Raw((Vertex[], uint[]) shape, Instance[] at, string id) => new(new Mesh(shape.Item1, shape.Item2) { Shading = _raw ??= Of("carving_hall").With("alive", new Vector4(0, 0, -1000, 1)).With("crude", new Vector4(1, 0, 0, 0)) }, at) { Id = id };
    private static ShaderMaterial? _raw, _fire;
    /// <summary>Flames, cut like the leaves of a flower, that burn. The color of an instance is how hot it is, how far the wind bends it, and a number.</summary>
    public static Batch Fire(List<(Vector3 At, float Size, float Hot, float Bend)> at, string id) => new(new Mesh(Flame.Item1, Flame.Item2) { Shading = _fire ??= Of("carving_flame") }, [.. at.Select((f, i) => new Instance(Matrix4x4.CreateScale(f.Size) * Matrix4x4.CreateTranslation(f.At), new(f.Hot, f.Bend, i * .37f, 1)))]) { Id = id, Passes = RenderPass.Color };
    /// <summary>Flames that lie as their matrix says. The color is again how hot, how bent, and a number.</summary>
    public static Batch Blaze(Instance[] at, string id) => new(new Mesh(Flame.Item1, Flame.Item2) { Shading = _fire ??= Of("carving_flame") }, at) { Id = id, Passes = RenderPass.Color };
    /// <summary>The bed of a sea that nobody has built on.</summary>
    public static Batch Bed((Vertex[], uint[]) shape, Instance[] at, string id) => new(new Mesh(shape.Item1, shape.Item2) { Shading = _bed ??= Of("carving_hall").With("alive", new Vector4(1, 0, -1000, 0)).With("crude", new Vector4(0, 1, 0, 0)) }, at) { Id = id, Passes = RenderPass.Color };
    /// <summary>The young earth, seen from above its pole.</summary>
    public static Batch Globe((Vertex[], uint[]) shape, Instance[] at, string id) => new(new Mesh(shape.Item1, shape.Item2) { Shading = _globe ??= Of("carving_globe") }, at) { Id = id, Passes = RenderPass.Color };
    private static ShaderMaterial? _bed, _globe;
    /// <summary>One stroke at a place, as long as its way.</summary>
    public static Instance Line(Vector3 at, Vector3 way, float wide) { float far = way.Length(); var y = way / far; var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(y.X) > .9f ? Vector3.UnitY : Vector3.UnitX, y)); var z = Vector3.Cross(x, y); x *= wide; z *= wide; y *= far / .34f; return new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), Vector4.One); }
    /// <summary>A shape that is not really there: a black hole in the picture.</summary>
    public static Batch Shade((Vertex[], uint[]) shape, Instance[] at, string id) => new(new Mesh(shape.Item1, shape.Item2) { Shading = _shade ??= Of("carving_hall").With("alive", new Vector4(-1, 0, -1000, 0)) }, at) { Id = id, Passes = RenderPass.Color };
    /// <summary>The vault behind a picture, around the eye: a sky with a low sun, that goes out with the air, or a sea.</summary>
    public static Batch Vault(Vector3 eye, float air, bool sea) { int step = sea ? -1 : (int)(Math.Clamp(air, 0, 1) * 24); if (!Airs.TryGetValue(step, out var made)) Airs[step] = made = Of("carving_vault").With("alive", new Vector4(step / 24f, sea ? 1 : 0, 0, 0)); return new(new Mesh(Around.Item1, Around.Item2) { Shading = made }, [new(Matrix4x4.CreateScale(600) * Matrix4x4.CreateTranslation(eye), Vector4.One)]) { Id = "history-vault", Passes = RenderPass.Color }; }
    private static readonly Dictionary<int, ShaderMaterial> Airs = Stock.Passing(new Dictionary<int, ShaderMaterial>()); private static ShaderMaterial? _shade;
    private static readonly (Vertex[], uint[]) Around = Ring(); private static (Vertex[], uint[]) Ring()
    {
        var points = new List<Vertex>(); var order = new List<uint>(); for (uint i = 0; i <= 24; i++) for (uint j = 0; j <= 48; j++) { var (s, c) = MathF.SinCos(j * MathF.Tau / 48); var (r, up) = MathF.SinCos(i * MathF.PI / 24); var way = new Vector3(c * r, up, s * r); points.Add(new(way, -way, new(way * .5f + new Vector3(.5f), 1), default)); if (i == 24 || j == 48) continue; uint a = i * 49 + j, b = a + 49; order.AddRange([a, b, a + 1, a + 1, b, b + 1]); } return ([.. points], [.. order]);
    }
    /// <summary>Strokes of gold by themselves.</summary>
    public static Batch Strokes(Instance[] at, string id) => new(Gilt, at) { Id = id, Passes = RenderPass.Color };
    private static readonly (Vertex[], uint[]) Flame = Leaves();
    private static (Vertex[], uint[]) Leaves()
    {
        // Five long leaves around a middle one. UV is around and along, and the color says which leaf it is.
        var shape = new Shape(); for (int k = 0; k < 11; k++) { bool inner = k >= 5; var (s, c) = MathF.SinCos((k % 5 + (inner ? .5f : 0)) * MathF.Tau / 5); float far = k == 10 ? 0 : inner ? .11f : .24f, high = k == 10 ? 1.5f : inner ? 1.15f : .78f; shape.Rod([.. Enumerable.Range(0, 15).Select(i => i / 14f).Select(t => new Vector3(s * far * (.35f + 2.2f * t * (1 - t)), t * high, c * far * (.35f + 2.2f * t * (1 - t))))], [.. Enumerable.Range(0, 15).Select(i => i / 14f).Select(t => .105f * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Pow(t, .62f))), .9f) + .002f)], 12, new(k / 11f, inner ? 1 : 0, 0, 1)); } return shape.Done();
    }

    /// <summary>A little of everything that only comes late in a history, before the eye. See <see cref="Remember"/>.</summary>
    public static void Every(Scene scene, in Sight sight)
    {
        var at = sight.Eye + sight.Forward * 6; var flesh = new Flesh(); flesh.Add(at, 0, 1, 1, .3f, 0, 0, 1); flesh.Reach(at, at + Vector3.UnitX, at + Vector3.One, at + Vector3.UnitY * 2, .3f, .1f, 0, 2); flesh.Eye(at, -sight.Forward, .2f, 1, 1, 1); flesh.Draw(scene, 1, "every-mass");
        // A figure of its own is still settling while the page is read, so one that has nothing to settle stands here for all of them.
        foreach (var body in (SkinnedModel[])[Near, Far]) body.CreatePose(SkinningMode.Gpu).AddTo(scene, Matrix4x4.CreateTranslation(at), new(0, 0, 1, 1));
        scene.Batches.Add(Fire([(at, 1, 1, 0)], "every-fire")); scene.Batches.Add(Vault(sight.Eye, 1, false)); Shallows.Draw(scene, sight, sight.Eye.Y + 20, 0, .5f, 1);
    }

    /// <summary>Boxes of dressed blocks, from corner to corner, as one mesh. The joints come from where they stand.</summary>
    public static (Vertex[], uint[]) Blocks(IEnumerable<(Vector3 Low, Vector3 High)> boxes)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); foreach (var (low, high) in boxes) { uint first = (uint)points.Count; foreach (var v in Geometry.Cube.Vertices) points.Add(new((low + high) / 2 + v.Position * (high - low), v.Normal, Vector4.One, default)); foreach (uint i in Geometry.Cube.Indices) order.Add(first + i); } return ([.. points], [.. order]);
    }
}

/// <summary>MAD_STAGE=show:living turns an Old One and a shoggoth of stone under a raking light.</summary>
internal static class LivingShow
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Add()
    {
        Living.Figure? one = null; var flesh = new Living.Flesh(); var floor = Living.Blocks([(new(-9, -.6f, -9), new(9, 0, 9)), (new(-9, 0, -4.6f), new(9, 6, -4))]);
        Show.Add("living", (scene, tick) =>
        {
            float t = tick / 60; one ??= new(4); one.Move((int)tick, new(-1.9f, 0, .4f), 2.6f, null, new Vector3(1, 2, 0), new Vector3(1.5f, 1.5f, 0)); scene.Batches.Clear(); scene.Batches.Add(Living.Thing(floor, [new(Matrix4x4.Identity, Vector4.One)], 1, "floor")); one.Draw(scene, new(0, 1.6f, 6), 1, 1, "one");
            flesh.Add(new(1.6f, 0, -.6f), 2.8f, 1.7f, 2.5f, .55f, .15f, t, 1); flesh.Reach(new(.6f, 1.3f, 0), new(-.4f, 1.6f, .8f), new(-.6f, 3.2f, .4f), new(.6f, 3.5f, .3f), .36f, .15f, t, 2); flesh.Reach(new(2.7f, 1.2f, 0), new(3.7f, 1.5f, .6f), new(4, 3.2f, .5f), new(2.7f, 3.5f, .3f), .36f, .15f, t, 3);
            flesh.Eye(new(1.3f, 1.55f, 1.05f), new(-.1f, .15f, 1), .26f, 1, 1, 1); flesh.Eye(new(2.1f, 1.0f, 1.25f), new(.2f, .05f, 1), .2f, .5f, 1, 2); flesh.Draw(scene, 1, "mass");
            scene.ViewProjection = (Studio.Eye ?? new CameraPose(new(.2f, 1.9f, 6.4f), new(.2f, 1.6f, 0), .95f)).ViewProjection(16f / 9, .02f, 100); scene.SunLight = default; scene.SunShadows = null; scene.Environment = new EnvironmentLighting(Dim); scene.HdrExposure = .4f; scene.LocalLights = [LocalLight.Spot(new(-6, 4.5f, 4), new Vector3(1, .74f, .46f) * 130, 30, Vector3.Normalize(new(7, -3, -4)), .4f, 1, shadows: true), LocalLight.Point(new(6, 1, 3), new Vector3(.25f, .6f, .62f) * 9, 14)];
        });
    }
    private static readonly EnvironmentMap Dim = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.018f, .022f, .024f), 128)]);
}
