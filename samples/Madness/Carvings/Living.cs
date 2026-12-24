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
    private static readonly Dictionary<(string, int), ShaderMaterial> Dyed = [];
    private static ShaderMaterial Dye(string surface, float alive, float wet = 0, float tide = -100) { int step = (int)MathF.Round(Math.Clamp(alive, 0, 1) * 40); return Dyed.TryGetValue((surface, step), out var made) ? made : Dyed[(surface, step)] = Of(surface).With("alive", new Vector4(step / 40f, wet, tide, 0)); }

    // ---- The Old Ones

    private static SkinnedModel Near => field ??= ElderSkin.Build(Of("carving_figure"), Of("carving_figure"), .8f);
    private static SkinnedModel Far => field ??= ElderSkin.Build(Of("carving_figure"), Of("carving_figure"), .3f);

    /// <summary>One Old One in a history. It moves by the ticks of the history and only for the picture.</summary>
    internal sealed class Figure(int seed)
    {
        private readonly ElderMotion _motion = new(seed); private SkinPose? _near, _far; private int _done = -1, _since; private string? _was;
        /// <summary>It has lost its head.</summary>
        public bool Headless { set => _motion.Head = value ? 0 : 1; }
        /// <summary>Move it up to a tick. It stands at <paramref name="feet"/> and does an act of <see cref="ElderActs"/>, or nothing.</summary>
        public void Move(int tick, Vector3 feet, float yaw, string? act, Vector3? target, Vector3? watch, bool dead = false)
        {
            if (act != _was) (_was, _since) = (act, 0); if (_done < 0 || tick < _done || tick - _done > 90) _done = tick - 60;
            for (; _done < tick; _done++) _motion.Tick(new(feet, yaw, act, _since++, "none", 0, target, watch, false, dead), at => at with { Y = feet.Y });
        }
        public void Draw(Scene scene, Vector3 eye, float blend, float alive, string id)
        {
            var (from, to) = (_motion.PlaceBefore, _motion.Place); var at = Vector3.Lerp(from.At, to.At, blend); if (_motion.Bones[0].Name == null) return; bool near = Vector3.Distance(at, eye) < 9;
            var pose = near ? _near ??= Near.CreatePose(SkinningMode.Gpu) : _far ??= Far.CreatePose(SkinningMode.Gpu); pose.Blend(_motion.Before, _motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, Matrix4x4.CreateRotationY(-float.Lerp(from.Turn, to.Turn, blend)) * Matrix4x4.CreateTranslation(at), new(0, 0, alive, 1));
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
    private static readonly (Vertex[], uint[]) Heap = Net(110, 220), Arm = Net(70, 40), Ball = Net(28, 40);

    /// <summary>Everything of one or more shoggoths in a picture.</summary>
    internal sealed class Flesh
    {
        private readonly List<Instance> _heaps = [], _arms = [], _eyes = []; private readonly List<Vector4> _heapData = [], _armData = [];
        /// <param name="wide">Its half width at the ground, and how high it is.</param>
        /// <param name="time">Its own time in seconds. It stands still when that does.</param>
        public void Add(Vector3 at, float yaw, float wide, float tall, float skirt, float lean, float time, float number) { _heaps.Add(new(Matrix4x4.CreateRotationY(-yaw) * Matrix4x4.CreateTranslation(at), new(wide, tall, skirt * wide, lean))); _heapData.Add(new(0, time, number, wide * .40f)); }
        /// <summary>An arm along a curve, given by its two ends and two points that pull it.</summary>
        public void Reach(Vector3 from, Vector3 by, Vector3 past, Vector3 to, float root, float tip, float time, float number) { Vector3 a = by - from, b = past - from, c = to - from; _arms.Add(new(new(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, from.X, from.Y, from.Z, 1), new(root, tip, 0, 0))); _armData.Add(new(1, time, number, root * 1.1f)); }
        /// <summary>An eye that looks along <paramref name="way"/>.</summary>
        public void Eye(Vector3 at, Vector3 way, float size, float open, float bright, float number, float alive = 1) { var z = Vector3.Normalize(way); var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .95f ? Vector3.UnitX : Vector3.UnitY, z)); var y = Vector3.Cross(z, x); _eyes.Add(new(new(x.X * size, x.Y * size, x.Z * size, 0, y.X * size, y.Y * size, y.Z * size, 0, z.X * size, z.Y * size, z.Z * size, 0, at.X, at.Y, at.Z, 1), new(open, bright * alive, number, alive))); }
        private static readonly Mesh Lens = new([.. Ball.Item1.Select(v => { var (s, c) = MathF.SinCos(v.Position.Z * MathF.PI); var n = new Vector3(v.Position.X * s, v.Position.Y * s, c); return new Vertex(n, n, Vector4.One, new(v.Position.Z, v.UV.X)); })], [.. Ball.Item2]);
        public void Draw(Scene scene, float alive, string id)
        {
            var skin = Dye("carving_mass", alive); void Put((Vertex[], uint[]) net, List<Instance> parts, List<Vector4> data, string part) { if (parts.Count == 0) return; scene.Batches.Add(new(new Mesh(net.Item1, net.Item2) { Shading = skin }, [.. parts]) { Data = [.. data], Id = id + part, Passes = RenderPass.Color });
                // Its shadow is a little thinner than it is, or the blisters would throw stripes on themselves.
                scene.Batches.Add(new(new Mesh(net.Item1, net.Item2) { Shading = skin }, [.. parts.Select(p => p with { Color = p.Color * new Vector4(.95f, part == "-heap" ? .96f : .8f, 1, 1) })]) { Data = [.. data.Select(d => d with { W = d.W * .9f })], Id = id + part + "-shadow", Passes = RenderPass.Shadow });
            }
            Put(Heap, _heaps, _heapData, "-heap"); Put(Arm, _arms, _armData, "-arms"); if (_eyes.Count > 0) scene.Batches.Add(new(new Mesh(Lens.Vertices, Lens.Indices) { Shading = _lens ??= Of("carving_eye") }, [.. _eyes]) { Id = id + "-eyes" });
        }
        private static ShaderMaterial? _lens;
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
    /// <summary>Loose stone. Its color says how light it is, with alpha 0 for bare stone, .2 for verdigris and .3 for ochre.</summary>
    public static Batch Thing((Vertex[], uint[]) shape, Instance[] at, float alive, string id) => new(new Mesh(shape.Item1, shape.Item2) { Shading = Dye("carving_hall", alive, .8f, -199.3f) }, at) { Id = id };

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
