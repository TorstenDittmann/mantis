using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// Young bamboo, as thick as a thumb, where one fights: at the edge of the clearing, in the den of the ape, and by the mill pond. It holds nobody. A blade that
/// goes through it leaves a stump with a slanted top, and what stood above slides off and falls. It stays cut for as long as the game lasts.
/// </summary>
internal static class Stems
{
    /// <summary>One stem: where it stands, how high, how thick, and which way it leans.</summary>
    internal readonly record struct One(Vector3 Foot, Vector3 Way, float High, float Thick, int Seed) { public Vector3 Top => Foot + Scale(Way, High); }
    private const float Step = .04f, Knot = .27f;
    /// <summary>The middle of each group, how far it reaches and how many stand there.</summary>
    private static readonly (Vector3 At, float Wide, int Many)[] Groups =
    [
        (Island.Valley.Litter + new Vector3(6.4f, 0, -6.2f), 1.5f, 10), (Island.Valley.Litter + new Vector3(-7.2f, 0, -9.5f), 1.7f, 11),
        (Island.Valley.Den + new Vector3(-8.2f, 0, 3.4f), 1.6f, 11), (Island.Valley.Den + new Vector3(3.6f, 0, -8.6f), 1.5f, 10), (Island.Valley.Den + new Vector3(8.6f, 0, 6.6f), 1.7f, 11),
        (new(-251.4f, 0, -431.6f), 1.6f, 10), (new(-258.6f, 0, -416.4f), 1.5f, 9)
    ];
    private static One[]? _all;
    internal static One[] All => _all ??= [.. Groups.SelectMany((g, k) => Enumerable.Range(0, g.Many).Select(i =>
    {
        int seed = k * 40 + i; float R(int n) => SeededNoise.At(seed + 5000, n); var (s, c) = SinCos(i * 2.39996); float far = g.Wide * MathF.Sqrt((i + .5f) / g.Many);
        var foot = Ground.On(g.At + new Vector3(c * far + .3f * (R(1) - .5f), 0, s * far + .3f * (R(2) - .5f)));
        return new One(foot, Unit(new(.16f * c * R(3) + .06f * (R(4) - .5f), 1, .16f * s * R(3) + .06f * (R(5) - .5f))), 2.1f + 1.5f * R(6), .010f + .009f * R(7), seed);
    })).Where(o => Yokai.MillPond.Depth(o.Foot, 0) <= 0 && Island.Woods.Free(o.Foot.X, o.Foot.Z) > .35f)];

    private sealed class Falls { public readonly Dictionary<int, (long Tick, Vector3 Way)> When = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Falls> Fell = new();

    // The height of each cut is one letter in a fact, so that a saved game keeps it.
    private static float Cut(string all, int i) => i < all.Length && all[i] != '.' ? (all[i] - '0' + 1) * Step : 0;

    /// <summary>How many have been cut. Tests ask it.</summary>
    internal static int Gone(ProjectGame w) => w.Fact("stems").Count(c => c != '.');

    /// <summary>The blade has gone from one place to another. Whatever stands between falls.</summary>
    public static void Sweep(ProjectGame w, Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1)
    {
        var all = All; string cut = w.Fact("stems"); int fell = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var o = all[i]; if (Far(o.Foot, h1) > 2.4f || Cut(cut, i) > 0) continue;
            for (int k = 0; k <= 4; k++)
            {
                float t = k / 4f; var (_, along, off) = Closest(Mix(h0, h1, t), Mix(t0, t1, t), o.Foot, o.Top); float high = along * o.High; if (off > o.Thick + .05f || high is < .15f or > 2.9f) continue;
                var row = cut.PadRight(all.Length, '.').ToCharArray(); row[i] = (char)('0' + Math.Clamp((int)(high / Step) - 1, 0, 70)); cut = new(row); fell++;
                Fell.GetOrCreateValue(w).When[i] = (w.Tick, Unit(Flat(t1 - t0) + new Vector3(0, .001f, 0))); w.Cue("stem", o.Foot + Scale(o.Way, high), 1); break;
            }
        }
        if (fell > 0) { w.Facts["stems"] = cut; w.Hunter.Shake = MathF.Max(w.Hunter.Shake, .12f); }
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Mesh Cane = Solid.Turned([new(0, 0), new(1.0f, 0), new(1.18f, .02f), new(1.16f, .05f), new(.96f, .08f), new(.93f, .5f), new(.96f, .94f), new(1.0f, 1), new(0, 1)], 9).With(new PbrMaterial(Vector4.One, 0, .42f)),
        Slant = Solid.Turned([new(0, 0), new(1, 0), new(.92f, .4f), new(.70f, .45f), new(.66f, .1f), new(0, .1f)], 9).With(new PbrMaterial(Vector4.One, 0, .7f));
    private static readonly Mesh Spray = Leaves();
    /// <summary>For the loading bar.</summary>
    internal static IEnumerable<Mesh> Meshes => [Cane, Slant, Spray];

    // A twig with narrow leaves that hang from it.
    private static Mesh Leaves()
    {
        var points = new List<Vertex>(); var corners = new List<uint>(); const int Many = 13;
        void Blade(Vector3 root, Vector3 way, Vector3 side, float l, float w, float tone)
        {
            uint k = (uint)points.Count; var n = Vector3.Normalize(Vector3.Cross(side, way)); if (n.Y < 0) n = -n; n = Vector3.Normalize(n + new Vector3(0, .4f, 0)); var color = new Vector4(tone * .9f, tone, tone * .8f, 1); var sag = new Vector3(0, -.16f * l, 0);
            points.Add(new(root, n, color, default)); points.Add(new(root + way * l * .32f - side * w, n, color, default)); points.Add(new(root + way * l * .32f + side * w, n, color, default)); points.Add(new(root + way * l + sag, n, color, default));
            corners.AddRange([k, k + 1, k + 2, k, k + 2, k + 1, k + 1, k + 3, k + 2, k + 1, k + 2, k + 3]);
        }
        Blade(default, new(0, .35f, .94f), new(1, 0, 0), .52f, .003f, .8f);
        for (int i = 0; i < Many; i++) { float R(int n) => SeededNoise.At(i + 7100, n); float t = .15f + .85f * i / Many, a = (i % 2 * 2 - 1) * (.5f + .6f * R(1)); var way = Vector3.Normalize(new(MathF.Sin(a), .15f - .55f * R(2), MathF.Cos(a))); Blade(new Vector3(0, .35f, .94f) * (.52f * t), way, Vector3.Normalize(Vector3.Cross(way, new(.2f * R(3), 1, 0))), .13f + .10f * R(4), .0085f + .004f * R(5), .7f + .6f * R(6)); }
        return new([.. points], [.. corners]) { Material = new(Vector4.One, 0, .5f) };
    }

    private static readonly List<Instance> Canes = [], Ends = [], Sprays = [];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var all = All; string cut = w.Fact("stems"); Canes.Clear(); Ends.Clear(); Sprays.Clear(); Fell.TryGetValue(w, out var falls);
        for (int i = 0; i < all.Length; i++)
        {
            var o = all[i]; if (Vector3.DistanceSquared(o.Foot, canvas.Eye) > 60 * 60) continue; float high = Cut(cut, i), sway = MathF.Sin(canvas.Time * 1.3f + o.Seed) * .010f + MathF.Sin(canvas.Time * .47f + o.Foot.X) * .014f;
            var up = Vector3.Normalize(o.Way + new Vector3(sway, 0, sway * .6f)); var stands = Canvas.Upright(up) * Matrix4x4.CreateTranslation(o.Foot);
            if (high <= 0) { Part(o, 0, o.High, stands); continue; }
            Part(o, 0, high, stands); var fresh = new Vector4(.62f, .58f, .36f, 1); Ends.Add(new(Matrix4x4.CreateScale(o.Thick, o.Thick * 1.6f, o.Thick) * Matrix4x4.CreateTranslation(0, high, 0) * stands, fresh));
            // What was above slides off, drops on its foot and topples the way the blade went.
            var (tick, way) = falls != null && falls.When.TryGetValue(i, out var found) ? found : (-99999, Unit(new Vector3(MathF.Sin(o.Seed * 2.4f), 0, MathF.Cos(o.Seed * 2.4f)))); float t = (w.Tick - tick + canvas.Turns) / 60, drop = MathF.Min(high, 4.9f * t * t), lean = MathF.Min(1, .9f * t * t + .10f * t); lean *= lean * (3 - 2 * lean) / MathF.Max(lean, .001f);
            float slid = MathF.Min(1, t * 1.8f); var foot = o.Foot + o.Way * (high - drop) + way * (.35f * slid); foot.Y = MathF.Max(foot.Y, Ground.Height(foot.X, foot.Z) + o.Thick);
            var end = foot + way * (o.High - high) * .8f; var flat = Vector3.Normalize(end with { Y = Ground.Height(end.X, end.Z) + .10f } - foot); var stem = Vector3.Normalize(Vector3.Lerp(o.Way, flat, lean));
            Part(o, high, o.High, Matrix4x4.CreateTranslation(0, -high, 0) * Canvas.Upright(stem) * Matrix4x4.CreateTranslation(foot)); Ends.Add(new(Matrix4x4.CreateScale(o.Thick, -o.Thick * .4f, o.Thick) * Canvas.Upright(stem) * Matrix4x4.CreateTranslation(foot), fresh));
        }
        if (Canes.Count > 0) canvas.Scene.Batches.Add(new(Cane, [.. Canes]) { Id = "stems" }); if (Ends.Count > 0) canvas.Scene.Batches.Add(new(Slant, [.. Ends]) { Id = "stem-ends", Passes = RenderPass.Color }); if (Sprays.Count > 0) canvas.Scene.Batches.Add(new(Spray, [.. Sprays]) { Id = "stem-leaves" });
    }

    // One piece of a stem, from one height to another, knot by knot.
    private static void Part(in One o, float from, float to, in Matrix4x4 at)
    {
        float tone = .75f + .4f * SeededNoise.At(o.Seed, 31); var green = new Vector4(.115f * tone, .165f * tone, .050f, 1);
        for (int k = (int)(from / Knot); k * Knot < to; k++)
        {
            float a = MathF.Max(from, k * Knot), b = MathF.Min(to, (k + 1) * Knot), thin = o.Thick * (1 - .62f * a / o.High); if (b - a < .004f) continue;
            Canes.Add(new(Matrix4x4.CreateScale(thin, b - a, thin) * Matrix4x4.CreateTranslation(0, a, 0) * at, green));
            // Twigs stand at the knots of the upper half, on both sides in turn.
            if (a < o.High * .42f || k * Knot < from) continue;
            for (int s = 0; s < 2; s++) { float turn = k * 1.9f + s * 2.6f + o.Seed, size = .75f + .55f * SeededNoise.At(o.Seed * 7 + k, s); Sprays.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(0, k * Knot, 0) * at, new Vector4(.105f * tone, .160f * tone, .045f, 1))); }
        }
        if (to >= o.High) for (int s = 0; s < 3; s++) Sprays.Add(new(Matrix4x4.CreateScale(.9f) * Matrix4x4.CreateRotationX(-.7f) * Matrix4x4.CreateRotationY(s * 2.1f + o.Seed) * Matrix4x4.CreateTranslation(0, o.High, 0) * at, new Vector4(.115f, .170f, .05f, 1)));
    }
}
