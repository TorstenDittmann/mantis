using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The twelve pillars of the great hall in chapter 9, two rows of six: blocks that go round the corner in turn, tablets with histories before the eyes, a foot, and
/// a head that carries the roof. One has been split by its load, and out of one a corner has fallen. There are four of them, each turned another way.
/// </summary>
internal sealed class Pillars : Place
{
    /// <summary>How far a side is from the middle, for the rules, and the floor and the roof of the hall.</summary>
    private const float Half = 1.2f, Floor = -9, High = 18.3f;
    private const int Whole = 0, Other = 1, Split = 2, Fallen = 3;
    // The shaft stands a little inside of what the rules know, and the foot a little outside.
    private const float Shaft = 1.10f, Foot = .45f, First = .60f, Tablets = Foot + First, Neck = 16.5f; private const int Rows = 15; private const float Row = (Neck - Tablets - 2 * Relief.Course) / Rows;

    private static Vector3 Stand(int i) => new(i % 2 == 0 ? -16 : 16, Floor, -82 - i / 2 * 10);
    private static (int Kind, int Turn) Which(int i) => i switch { 2 => (Fallen, 0), 7 => (Split, 2), _ => (i * 5 % 3 == 1 ? Other : Whole, i * 7 % 4) };

    /// <summary>What has fallen out of one of them, and small stuff at the foot of each.</summary>
    public static void Strew(Rubble rubble)
    {
        for (int i = 0; i < 12; i++)
        {
            var at = Stand(i); foreach (var (x, z) in ((float, float)[])[(1, 0), (0, 1), (-1, 0), (0, -1)]) { var out_ = new Vector3(x, 0, z) * (Half + .1f); var side = new Vector3(-z, 0, x) * Half; rubble.Scatter(at + out_ + side, at + out_ - side, i == 7 ? .9f : .55f, i is 2 or 7 ? 14 : 7, i == 7 ? .29f : .22f, 700 + i * 4 + (int)(x + 2 * z)); }
        }
        rubble.Heap(Stand(2) + new Vector3(2.5f, 0, .2f), 1.3f, .8f, 26, .95f, 760);
    }

    public override void Lay(World world, Level level) { for (int i = 0; i < 12; i++) level.Solid([RigidShape.Box(new(Half, High / 2, Half))], Stand(i) + new Vector3(0, High / 2, 0), null, Stuff.Stone); }

    // ---- The picture

    private readonly List<Batch> _drawn = [];

    // The stones of one pillar around the middle of its foot. In every course two lie side by side, the next two across them.
    private static IEnumerable<(Marks.Block Stone, bool Near)> Stones(int kind)
    {
        float H(int a, int b) => Masonry.Hash(a, b, 640 + kind); const float Gap = .004f;
        Marks.Block Put(float x, float y, float z, float wide, float tall, float deep, float raw, float turn = 0, float tip = 0) { var (s, c) = MathF.SinCos(turn); var (ts, tc) = MathF.SinCos(tip); var right = new Vector3(c * tc, ts, s * tc); var way = new Vector3(-s, 0, c); return new(new(x, y, z), right, Vector3.Cross(way, right), way, new(wide / 2 - Gap, tall / 2 - Gap, deep / 2 - Gap), raw); }
        IEnumerable<Marks.Block> Course(int k, float low, float tall, float half, float raw, Vector2 off = default, float turn = 0)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // The joint is not in the middle.
                float cut = (H(k, 1) - .5f) * .5f * half, deep = s < 0 ? half + cut : half - cut, mid = s < 0 ? (cut - half) / 2 : (cut + half) / 2, own = raw * (.7f + .8f * H(k, 5 + s)); float slip = (H(k, 8 + s) - .5f) * .02f;
                bool gap = kind == Fallen && k is >= 4 and <= 7; if (gap && s > 0) continue;
                yield return k % 2 == 0 && !gap ? Put(off.X + slip, low + tall / 2, off.Y + mid, half * 2, tall, deep, own, turn) : Put(off.X + mid, low + tall / 2, off.Y + slip, deep, tall, half * 2, own, turn);
            }
        }
        foreach (var b in Course(-2, -.06f, Foot + .06f, Half + .08f, .5f)) yield return (b, true); foreach (var b in Course(-1, Foot, First, Shaft + .02f, .35f)) yield return (b, true);
        // Behind the tablets the stone is plain.
        for (int k = 0; k < 2; k++) foreach (var b in Course(k, Tablets + k * Relief.Course, Relief.Course, Shaft, .25f)) yield return (b, true);
        for (int k = 2; k < Rows + 2; k++)
        {
            float low = Tablets + 2 * Relief.Course + (k - 2) * Row, raw = .22f; var off = default(Vector2); float turn = 0;
            if (kind == Fallen && k is >= 3 and <= 9) raw = 1.5f;
            // Above the break everything has slid a hand's breadth, and it has turned.
            if (kind == Split && k >= 3) { float up = MathF.Min(1, (k - 3) / 3f), far = MathF.Max(0, 1 - MathF.Max(0, k - 8) / 8f); off = new Vector2(.09f, -.05f) * up * far; turn = .045f * up * far; raw = k is >= 3 and <= 7 ? 1.4f : .5f; }
            foreach (var b in Course(k, low, Row, Shaft - .003f * (k - 2), raw, off, turn)) yield return (b, k < 4 || kind >= Split && k < 8);
        }
        // The head grows out toward the roof in three steps.
        for (int k = 0; k < 3; k++) foreach (var b in Course(40 + k, Neck + k * .6f, k == 2 ? .66f : .6f, 1.30f + .27f * k, .4f)) yield return (b, false);
    }

    /// <summary>Every step is a short one, so that a browser goes on drawing.</summary>
    public override IEnumerable<float> Load(World world)
    {
        _drawn.Clear(); var tone = new RoomMood().Tone * .95f; var frosty = DeepFinish.Stone(new(.95f, .15f, .5f, 0), .55f); var dry = DeepFinish.Stone(new(.18f, .3f, .55f, 0), .2f); float done = 0;
        for (int kind = 0; kind < 4; kind++)
        {
            var all = Enumerable.Range(0, 12).Where(i => Which(i).Kind == kind).Select(i => new Instance(Matrix4x4.CreateRotationY(Which(i).Turn * MathF.PI / 2) * Matrix4x4.CreateTranslation(Stand(i)), Vector4.One)).ToArray(); int seed = 6400 + kind * 100;
            void Add(Mesh mesh, string id) => _drawn.Add(new(mesh.Drawn(), all) { Id = id, StaticTransforms = true });
            // The foot stands in the cold air of the floor, and frost grows on it.
            foreach (bool low in (bool[])[true, false])
            {
                var points = new List<Vertex>(); var order = new List<uint>(); if (!low) Core(points, order, kind);
                foreach (var (b, near) in Stones(kind).Where(b => b.Stone.At.Y < Tablets == low)) { float own = .88f + .24f * Masonry.Hash(seed, 1, 77); Marks.Hew(points, order, b, seed++, new Vector4(tone * own, 1), near ? .11f : .38f, .05f); if (seed % 3 == 0) yield return done += .003f; }
                Add(new([.. points], [.. order]) { Shading = low ? frosty : dry }, low ? "pillar-foot" : "pillar"); yield return done += .003f;
            }
            // Two courses of carving on each side, one stone each or two. They run on around the corner.
            for (int k = 0; k < 2; k++)
            {
                var mason = new Mason(6500 + kind * 2 + k); const float Wide = 2.10f; for (int side = 0; side < 4; side++)
                {
                    var (s, c) = side switch { 0 => (0, 1), 1 => (1, 0), 2 => (0, -1), _ => (-1, 0) }; var out_ = new Vector3(s, 0, c); var right = new Vector3(c, 0, -s); var face = new Face(out_ * (Shaft + .014f) - right * (Wide / 2) + new Vector3(0, Tablets + k * Relief.Course, 0), right, Vector3.UnitY); float cut = (side + k) % 2 == 0 ? Wide : Wide * (.35f + .3f * mason.Next());
                    foreach (var (a, b) in ((float, float)[])[(0, cut), (cut, Wide)]) if (b > a) mason.Stone(face, [new(a, .012f), new(b, .012f), new(b, Relief.Course - .012f), new(a, Relief.Course - .012f)], tone, 0, 1, 0, .03f, true, .38f, new(side * Wide + kind * 11, 0));
                }
                if (mason.Mesh((k == 0 ? Relief.Band("ornament", 3, 60) : Relief.Band("story", 1, 60, "wars")) ?? dry) is { } tablets) Add(tablets, "pillar-band"); yield return done += .003f;
            }
        }
        _drawn.Add(Hoar.Foot(Half + .08f, Shaft + .02f, Foot, [.. Enumerable.Range(0, 12).Select(i => Matrix4x4.CreateTranslation(Stand(i)))])); yield return 1;
    }
    // Between the stones it is dark.
    private static void Core(List<Vertex> points, List<uint> order, int kind)
    {
        float In = kind >= Split ? Shaft - .40f : Shaft - .16f; foreach (var (low, high, x0) in ((float, float, float)[])(kind == Fallen ? [(0, 4.7f, In), (4.7f, 8.3f, -.5f), (8.3f, High, In)] : [(0, High, In)]))
        {
            Vector3[] c = [new(-In, low, In), new(x0, low, In), new(x0, low, -In), new(-In, low, -In)]; var up = new Vector3(0, high - low, 0); var middle = new Vector3((x0 - In) / 2, 0, 0);
            for (int i = 0; i < 4; i++) { var (a, b) = (c[i], c[(i + 1) % 4]); var n = Vector3.Normalize(Vector3.Cross(b - a, up)); uint at = (uint)points.Count; foreach (var p in (Vector3[])[a, b, b + up, a + up]) points.Add(new(p, n, new(.06f, .06f, .06f, .3f), new(p.X + p.Z, p.Y))); order.AddRange([at, at + 1, at + 2, at, at + 2, at + 3]); }
        }
    }
    public override void Draw(Scene scene, World world, in Sight sight) { if (sight.Eye.Y < -1 && sight.Eye.Z < -55) foreach (var batch in _drawn) scene.Batches.Add(batch); }
}
