using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// Three large nets, red from the bark they have been boiled in, hang on tall frames at the east end of the beach of Amagaura and dry like sails. The nearest lies down until somebody hauls it up, in three pulls.
/// What falls out of its last fold is for the heron that has waited for it. One mesh of the next one is tied with hair. Facts: "nets" counts the pulls.
/// </summary>
internal static class Nets
{
    private const float High = 5.35f, Wide = 6.2f, Drop = 4.25f, Turn = -.93f, Down = .78f; private const int Pulls = 3, Pull = 46;
    /// <summary>The middle of each, from the village on. X runs out to the sea, Z looks back to the village.</summary>
    private static readonly Lazy<Vector3[]> At_ = new(() => [.. new Vector3[] { new(-243, 0, 582), new(-234, 0, 584), new(-225, 0, 586.5f) }.Select(p => p with { Y = Ground.Height(p.X, p.Z) })]);
    internal static Vector3 At => new(-234, 0, 584); private static Matrix4x4 Set(int i) => Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(At_.Value[i]); private static Vector3 On(int i, Vector3 p) => Vector3.Transform(p, Set(i));
    private static Vector3 Rope => On(0, new(-Wide / 2 - .18f, 1.72f, .16f)); private static Vector3 Hair => new(-1.93f, 1.75f, .10f); private static Vector3 Falls => Ground.On(On(0, new(1.3f, 0, 1.1f)));
    private sealed class Now { public int T = 1 << 20, Eats = -1; public bool Here; public Vector3 Feet, Before; public float Yaw, YawBefore, Step, StepBefore; public Vector3 Head, HeadBefore; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static int Hauled(ProjectGame w) => w.Fact("nets") is { Length: > 0 } s && int.TryParse(s, out int n) ? n : 0;
    /// <summary>How high the first one hangs, from 0 on the ground to 1.</summary>
    private static float Up(ProjectGame w, float blend) { int n = Hauled(w); float t = (Of(w).T + blend) / Pull; return t >= 1 ? n / (float)Pulls : (n - 1 + Easing.Smooth(t)) / Pulls; }

    // ---------------------------------------------------------------- the heron

    private static readonly Lazy<Vector3> Home = new(() => Ground.On(new(-248.2f, 0, 585.4f)));
    /// <summary>Where the heron stands, and how far it is with its fish.</summary>
    internal static (Vector3 At, float Head, int Eats) Heron(ProjectGame w) { var n = Of(w); return (n.Feet, n.Head.Y, n.Eats); }
    internal static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); if (n.T < 1 << 20) n.T++; if (n.T == Pull && Hauled(w) >= Pulls) { n.Eats = 0; w.Cue("splash", Falls, .25f); }
        if (!n.Here) { (n.Here, n.Feet, n.Yaw, n.Head) = (true, Home.Value, 2.2f, Calm); } (n.Before, n.YawBefore, n.StepBefore, n.HeadBefore) = (n.Feet, n.Yaw, n.Step, n.Head); if (Vector3.Distance(w.Hunter.Feet, n.Feet) > 90) return; if (n.Eats >= 0) n.Eats++;
        // It goes to the fish as soon as it lies still, and keeps three steps between itself and a human.
        var away = n.Feet - w.Hunter.Feet; away.Y = 0; float near = away.Length(); bool eats = n.Eats is > 70 and < 900; var goal = eats ? Falls + Vector3.Normalize(Home.Value - Falls) * .95f : Home.Value; float pace = .013f; if (near < 2.8f && n.Eats is < 70 or > 560) { goal = n.Feet + away / Max(.1f, near); pace = .034f; }
        var way = goal - n.Feet; way.Y = 0; float far = way.Length(); bool goes = far > .12f && !(eats && n.Eats > 560); var look = Calm; float turn = goes ? Atan2(way.X, way.Z) : eats ? Atan2(Falls.X - n.Feet.X, Falls.Z - n.Feet.Z) : near < 7 ? Atan2(-away.X, -away.Z) + .9f : 2.2f + .25f * Sin(w.Tick * .004f);
        n.Yaw += Math.Clamp(Atan2(Sin(turn - n.Yaw), Cos(turn - n.Yaw)), -.035f, .035f); if (goes && Abs(Atan2(Sin(turn - n.Yaw), Cos(turn - n.Yaw))) < .8f) { var to = Ground.On(n.Feet + way / far * pace); if (to.Y > Isle.Sea - .45f) { n.Feet = to; n.Step += pace; } }
        if (eats && n.Eats < 561) n.Eats = goes ? Math.Min(n.Eats, 559) : 560; int eat = n.Eats - 560; if (near < 7 && !eats) look = Alert; if (n.Eats is >= 560 and < 900) look = eat < 40 ? new(0, .42f, .30f) : eat < 58 ? new(0, -.66f, .74f) : eat < 96 ? new(0, .30f, .55f) : new(0, .80f, .22f); if (eat == 52) { w.Cue("claws", Falls, .4f); } if (goes) look += new Vector3(0, 0, .05f * Sin(n.Step * 15));
        n.Head += (look - n.Head) * (eat is >= 40 and < 58 ? .34f : .07f);
    }
    private static readonly Vector3 Calm = new(0, .46f, .24f), Alert = new(0, .82f, .25f);

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Vector3.Distance(w.Hunter.Feet, At_.Value[0]) > 18) yield break; int n = Hauled(w);
        if (n < Pulls && Of(w).T >= Pull) yield return new("nets.haul", Rope, n == 0 ? "Haul the net up" : "Pull again", g => { g.Facts["nets"] = (Hauled(g) + 1).ToString(); Of(g).T = 0; g.Cue("rope", Rope, .9f); g.Cue("cloth", On(0, new(0, 2, 0)), .5f); }) { Reach = 2.5f };
        yield return new("nets.hair", On(1, Hair), "Look at the mended mesh", g => g.Tell("The hole is tied with hair instead of cord. It is black, and longer than any woman here is tall.", 320)) { Reach = 2.3f };
    }
    private static float Off(Vector3 p, Vector3 o) => Vector2.Distance(new(p.X, p.Z), new(o.X, o.Z)); internal static bool Open(Vector3 p) => Off(p, At) < 17; internal static bool Bare(Vector3 p) => Off(p, At) < 13;
    internal static void Solids(Plan plan) { for (int i = 0; i < 3; i++) foreach (int s in (int[])[-1, 1]) { var p = Ground.On(On(i, new(s * Wide / 2, 0, 0))); plan.Post(p, .16f, 6); } }
    /// <summary>"nets" from the foot of the pier, "nets:rope" before the rope, "nets:up" when all three hang, "nets:eat" while the heron goes to the fish, "nets:hair" before the mended mesh.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : ""; if (how is "up" or "eat" or "hair") w.Facts["nets"] = "3"; if (how == "eat") Of(w).T = 0; var (at, to) = how switch { "rope" => (On(0, new(-Wide / 2 - 1.2f, 0, 1.5f)), Rope), "eat" => (On(0, new(-2.4f, 0, 4.2f)), Falls), "hair" => (On(1, Hair + new Vector3(-.2f, 0, 1.6f)), On(1, Hair)), _ => (new Vector3(-262, 0, 581), At) };
        at = Ground.On(at with { Y = 0 }); to -= at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Cloth = new("rope", new Wear(.4f, 0) { Uneven = .8f, Both = true, Tint = new(1, 1, 1, .95f) }), Plain = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(Vector4.One, 0, .9f) };
    private static readonly Vector3 Rust = new(.64f, .22f, .075f), Ochre = new(.95f, .50f, .13f);
    private static readonly House Frame = new("nets-frame", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1])
        {
            float x = s * Wide / 2; m.Log(Looks.Cedar, new(x + s * .12f, -1.1f, 0), new(x, High + .35f, 0), .105f, .070f, new(s * .03f, 0, 0), new(1.15f, 1.0f, .85f), .03f, m.Coarse ? 6 : 10); foreach (int z in (int[])[-1, 1]) m.Log(Looks.Cedar, new(x + s * .05f, -.9f, z * 1.25f), new(x, 2.55f, z * .06f), .062f, .045f, default, new(1.0f, .88f, .74f), .03f, 6);
            fine.Lash(Looks.Rope, new(x, 2.45f, 0), Vector3.UnitY, .125f, .022f, 5); fine.Lash(Looks.Rope, new(x, High + .12f, 0), Vector3.UnitY, .085f, .018f, 4); m.Turned(Looks.Cedar, new(x, High + .30f, 0), [new(.02f, 0), new(.15f, .02f), new(.17f, .09f), new(.10f, .14f), new(.01f, .24f)], new(1.3f, 1.05f, .8f), m.Coarse ? 7 : 12);
            // The rope that lifts it runs over the top and down again, and is tied round a peg.
            fine.Tube(Looks.Rope, [new(x, High + .22f, .09f), new(x + s * .05f, 3.2f, .13f), new(x + s * .06f, 1.25f, .14f)], _ => .017f, null, 5); fine.Lash(Looks.Rope, new(x, 1.28f, .12f), Vector3.UnitX, .05f, .018f, 5); m.Timber(Looks.Hinoki, new(x - .17f, 1.28f, .12f), new(x + .17f, 1.28f, .12f), .05f, .05f, Vector3.UnitY, new(1.3f, 1.05f, .7f), .002f, default, .01f);
        }
    }, 4.5f) { Plain = 45 };
    /// <summary>A net from its bar down. It is gathered into broad folds, and what the brush sees from afar are these folds: between them lie the meshes.</summary>
    private static readonly House Net = new("nets-net", (m, fine, _) =>
    {
        const int across = 20, down = 13; float half = Wide / 2 - .14f;
        Vector3 P(float u, float v) { float fold = Sin(u * 21 + 1.3f * Sin(u * 7)), sag = .30f * Sin(PI * u) + .12f * Sin(u * 15 + 1); return new((u * 2 - 1) * half * (1 - .07f * v), -v * (Drop + sag - .3f), (.05f + .20f * v) * fold); }
        for (int i = -down; i <= across; i++) foreach (int s in (int[])[-1, 1])
        {
            var line = new List<Vector3>(); for (int k = 0; k <= down; k++) { float u = (s > 0 ? i + k : across - i - k) / (float)across; if (u is >= 0 and <= 1) line.Add(P(u, k / (float)down)); } if (line.Count > 1) m.Tube(Cloth, line.ToArray(), _ => .0115f, Rust * 1.1f, m.Coarse ? 3 : 4);
        }
        for (int i = 0; i < 9; i++) { float mid = (i + .5f) / 9 + .03f * Sin(i * 2.7f) + (i is 1 or 2 ? .012f : 0), wide = .020f + .010f * Sin(i * 4.1f + 1), ends = i % 3 == 1 ? .80f : 1; m.Sheet(Cloth, (u, v) => { float at = Math.Clamp(mid + .012f * Sin(v * 5.5f + i * 2) + (u * 2 - 1) * wide * (1 + .7f * v + .25f * Sin(v * 9 + i)), 0, 1); return P(at, v * ends) + new Vector3(0, 0, .055f * Cos((u - .5f) * PI)); }, m.Coarse ? 2 : 5, m.Coarse ? 6 : 14, Vector3.UnitZ, (u, v) => new(u, v * 6), (u, v) => new(Rust * (.72f + .5f * Abs(Sin(u * 9 + i)) + .25f * (1 - v)), 1)); }
        var hem = new Vector3[33]; for (int i = 0; i <= 32; i++) hem[i] = P(i / 32f, 1); m.Tube(Looks.Rope, hem, _ => .026f, new(.9f, .7f, .5f), 5); for (int i = 0; i < 11; i++) { var p = P((i + .5f) / 11, 1); m.Stone(Plain, p - new Vector3(0, .07f, 0), new(.13f, .17f, .13f), 0, 0, new(.16f, .17f, .21f), m.Coarse ? 6 : 9); }
    }, 4) { Plain = 32 };
    /// <summary>The bar from which it hangs, with its floats, and the heap in which it lies.</summary>
    private static readonly House Bar = new("nets-bar", (m, _, _) =>
    {
        const float half = Wide / 2 - .14f; m.Bamboo(Looks.Bamboo, new(-half - .3f, .05f, 0), new(half + .3f, .05f, 0), .045f, new(1.0f, .88f, .6f), m.Coarse ? 5 : 8); for (int i = 0; i < 11; i++) m.Stone(Plain, new(((i + .5f) / 5.5f - 1) * half, .02f - .03f * (i % 2), .10f), new(.30f, .15f, .15f), 0, 0, Ochre * (i % 4 == 2 ? new Vector3(.3f, .5f, 2.2f) : Vector3.One), m.Coarse ? 6 : 10);
    }, 3.5f) { Plain = 32 }, Heap = new("nets-heap", (m, _, _) =>
    {
        Vector3 P(float u, float v) { float a = PI * v, x = (u * 2 - 1) * 2.75f, end = Sqrt(Max(0, 1 - Pow(Abs(u * 2 - 1), 5))), fold = .5f + .5f * Sin(u * 26 + 2.4f * Sin(v * 3 + u * 5)); return new(x, (-.08f + .74f * Sin(a) * end) * (.72f + .36f * fold), (.72f + .22f * Sin(u * 9 + 1)) * -Cos(a) * (.75f + .3f * fold) * (.35f + .65f * end)); }
        m.Sheet(Cloth, P, m.Coarse ? 24 : 64, m.Coarse ? 6 : 12, Vector3.UnitY, (u, v) => new(u * 9, v * 3), (u, v) => new(Rust * (.55f + .55f * Pow(.5f + .5f * Sin(u * 26 + 2.4f * Sin(v * 3 + u * 5)), 1.4f)), 1)); for (int i = 0; i < 22; i++) foreach (int s in (int[])[-1, 1]) { var line = new Vector3[9]; for (int k = 0; k < 9; k++) line[k] = P(Math.Clamp((i + .5f) / 22 + s * (k - 4) * .022f, .01f, .99f), .06f + .11f * k) + new Vector3(0, .014f, 0); m.Tube(Cloth, line, _ => .011f, Rust * 1.5f, 3); }
    }, 3.2f) { Plain = 32 };
    /// <summary>The mended hole: a knot as black as ink from which ends hang.</summary>
    private static readonly House Mend = new("nets-hair", (m, _, _) => { for (int i = 0; i < 7; i++) { float a = i * .9f; m.Tube(Plain, [new(0, 0, .03f), new(.10f * Cos(a), .10f * Sin(a), .04f), new(.21f * Cos(a), .21f * Sin(a), 0)], _ => .010f, new(.012f, .010f, .016f), 5); } m.Stone(Plain, new(0, 0, .04f), new(.085f, .085f, .06f), 0, 0, new(.012f, .010f, .016f), 9); for (int i = 0; i < 5; i++) m.Tube(Plain, [new(.015f * (i - 2), 0, .05f), new(.03f * (i - 2), -.35f, .09f), new(.02f * (i - 2) + .03f, -.75f - .09f * i, .05f)], t => .011f * (1.05f - t), new(.012f, .010f, .016f), 4); }, .8f) { Casts = 1 };

    private static readonly Vector3 Grey = new(.30f, .35f, .43f), Pale = new(.78f, .78f, .76f), Ink = new(.018f, .020f, .030f);
    private static readonly House Body = new("heron-body", (m, _, _) =>
    {
        m.Stone(Plain, new(0, 0, -.03f), new(.25f, .27f, .58f), 0, 0, Pale, 18); foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Plain, (u, v) => { float z = .24f - .74f * u, tall = .155f * Pow(Sin(PI * Min(1, .12f + u * .80f)), .7f); return new(s * (.137f - .11f * u * u + .012f * Sin(v * PI)), .085f - .05f * u - tall * (v * 1.35f - .25f), z); }, 10, 5, new(s, 0, 0), (u, v) => new(u, v), (u, v) => new(v > .74f || u > .76f ? Ink : Grey * (.9f + .25f * Abs(Sin(u * 16 + v * 3))), 1));
            for (int i = 0; i < 4; i++) m.Tube(Plain, [new(s * .10f, .05f - .03f * i, .16f), new(s * .145f, -.06f - .03f * i, -.02f), new(s * .12f, -.15f - .02f * i, -.24f)], t => .010f * (1.1f - t), Pale, 4);
        }
        m.Sheet(Plain, (u, v) => new((u - .5f) * (.10f + .05f * v), .01f - .05f * v, -.26f - .22f * v), 3, 3, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(Grey * .8f, 1));
    }, .6f), Skull = new("heron-head", (m, _, _) =>
    {
        // The beak is a dagger, and two long black feathers hang from the back of the head.
        m.Stone(Plain, new(0, 0, .02f), new(.082f, .088f, .17f), 0, 0, Pale, 14); m.Tube(Plain, [new(0, -.006f, .08f), new(0, -.012f, .18f), new(0, -.022f, .31f)], t => .026f * (1.03f - t), new(.95f, .50f, .07f), 7, null, 0, true); foreach (int s in (int[])[-1, 1]) { m.Stone(Plain, new(s * .034f, .018f, .060f), new(.018f, .026f, .026f), 0, 0, new(1.0f, .72f, .08f), 8); m.Stone(Plain, new(s * .041f, .018f, .062f), new(.010f, .014f, .014f), 0, 0, Ink, 6); m.Tube(Plain, [new(s * .030f, .036f, .07f), new(s * .038f, .040f, 0), new(s * .020f, .030f, -.10f), new(s * .030f, -.02f, -.27f)], t => .016f * (1.08f - t), Ink, 6, null, 0, true); }
    }, .35f), Link = new("heron-neck", (m, _, _) => { m.Stone(Plain, default, new(1, 1, 1), 0, 0, Pale, 10); m.Stone(Plain, new(0, -.14f, 0), new(.34f, .80f, .92f), 0, 0, Ink, 6); }, 1) { Casts = 1 }, Bone = new("heron-leg", (m, _, _) => { m.Tube(Plain, [default, new(0, -1, 0)], _ => 1, new(.34f, .24f, .10f), 6); m.Stone(Plain, new(0, -1, 0), new(3.1f, .09f, 3.1f), 0, 0, new(.34f, .24f, .10f), 6); }, 1) { Casts = 1 }, Toes = new("heron-toes", (m, _, _) => { foreach (float a in (float[])[-.55f, 0, .55f, PI]) m.Tube(Plain, [new(0, .015f, 0), new(Sin(a) * .11f, .008f, Cos(a) * .11f)], t => .010f * (1.1f - t * .6f), new(.34f, .24f, .10f), 5); }, .2f) { Casts = 1 };
    private static House[] All => [Frame, Net, Bar, Heap, Mend, Body, Skull, Link, Bone, Toes]; internal static IEnumerable<Action> Parts() { foreach (var one in All) yield return () => { while (one.Ahead()) { } }; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || !canvas.Sees(At_.Value[1] + new Vector3(0, 3, 0), 15, 300)) return; float t = canvas.Time, far = Vector3.Distance(canvas.Eye, At_.Value[1]); var n = Of(w);
        for (int i = 0; i < 3; i++)
        {
            var set = Set(i); Frame.Draw(canvas, set, copy: i); float up = i == 0 ? Up(w, canvas.Blend) : 1, bar = float.Lerp(Down, High, up), gust = .6f + .4f * Sin(t * .31f + i * 1.9f); var sways = Matrix4x4.CreateRotationX(.055f * gust * Sin(t * 1.05f + i * 1.3f) * up - .05f * up * gust);
            // While it lies, most of it is the heap below the bar.
            var net = Matrix4x4.CreateScale(1, .10f + .90f * up, 1 + .5f * (1 - up)) * sways * Matrix4x4.CreateTranslation(0, bar, 0) * set; Net.Draw(canvas, net, far < 90 ? RenderPass.Both : RenderPass.Color, moves: true, copy: i); Bar.Draw(canvas, sways * Matrix4x4.CreateTranslation(0, bar, 0) * set, moves: true, copy: i); if (i == 0 && up < .97f) { float rest = Min(1, 1.15f * (1 - up)); Heap.Draw(canvas, Matrix4x4.CreateScale(.55f + .45f * rest, rest, .5f + .5f * rest) * Matrix4x4.CreateTranslation(0, .02f, 0) * set, moves: true); } if (i == 1 && far < 40) Mend.Draw(canvas, Matrix4x4.CreateTranslation(Hair - new Vector3(0, bar, 0)) * sways * Matrix4x4.CreateTranslation(0, bar, 0) * set, moves: true);
        }
        if (!n.Here || !canvas.Sees(n.Feet, 1.5f, 130)) return; float b = canvas.Blend; var feet = Vector3.Lerp(n.Before, n.Feet, b); float yaw = n.YawBefore + Atan2(Sin(n.Yaw - n.YawBefore), Cos(n.Yaw - n.YawBefore)) * b, step = float.Lerp(n.StepBefore, n.Step, b); var head = Vector3.Lerp(n.HeadBefore, n.Head, b); const float big = 1.25f;
        float stoops = Math.Clamp((.15f - head.Y) / .8f, 0, 1); const float legs = .60f; var place = Matrix4x4.CreateScale(big) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(feet); var tilt = Matrix4x4.CreateRotationX(-.30f + .62f * stoops) * Matrix4x4.CreateTranslation(0, legs + .10f - .05f * stoops, 0); Body.Draw(canvas, tilt * place, moves: true);
        // The neck is an S between the breast and the head.
        Vector3 root = Vector3.Transform(new(0, .05f, .24f), tilt), top = new Vector3(0, legs + .10f, 0) + head, a1 = root + new Vector3(0, .16f - .10f * stoops, .22f), a2 = top + new Vector3(0, -.24f + .16f * stoops, -.20f); Vector3 Neck(float s) { float q = 1 - s; return q * q * q * root + 3 * q * q * s * a1 + 3 * q * s * s * a2 + s * s * s * top; } var links = new Instance[11]; for (int i = 0; i < links.Length; i++) { float s = (i + .2f) / links.Length; var p = Neck(s); var way = Vector3.Normalize(Neck(Min(1, s + .05f)) - Neck(Max(0, s - .05f))); float thick = .115f - .055f * Pow(s, .6f); links[i] = new(Matrix4x4.CreateScale(thick, thick, .150f) * Matrix4x4.CreateRotationX(-Asin(Math.Clamp(way.Y, -1, 1))) * Matrix4x4.CreateRotationY(way.Z < 0 ? PI : 0) * Matrix4x4.CreateTranslation(p) * place, Vector4.One); } Link.Many(canvas, links, "heron", RenderPass.Both);
        Skull.Draw(canvas, Matrix4x4.CreateRotationX(.12f + .95f * stoops) * Matrix4x4.CreateTranslation(top) * place, moves: true);
        var bones = new List<Instance>(); var toes = new List<Instance>(); foreach (int s in (int[])[-1, 1])
        {
            // One foot stays on the ground while the other goes over it, and the joint bends back.
            float walk = step * 7.5f + (s > 0 ? PI : 0), lift = Max(0, Cos(walk)) * .13f; bool still = n.StepBefore == n.Step; Vector3 hip = new(s * .055f, legs - .01f, -.01f), foot = still ? new(s * .055f, 0, s * .02f) : new(s * .055f, lift, .16f * Sin(walk)); var along = foot - hip; float d = along.Length(), bend = Sqrt(Max(0, .32f * .32f - d * d / 4)); var knee = (hip + foot) / 2 + Vector3.Normalize(Vector3.Cross(Vector3.UnitX, along)) * bend; if (knee.Z > (hip.Z + foot.Z) / 2) knee = hip + foot - knee;
            void Put(Vector3 from, Vector3 to, float thick) { var way = from - to; float l = way.Length(); bones.Add(new(Matrix4x4.CreateScale(thick, l, thick) * Matrix4x4.CreateRotationX(Atan2(way.Z, way.Y)) * Matrix4x4.CreateTranslation(from) * place, Vector4.One)); } Put(hip, knee, .014f); Put(knee, foot, .0105f); toes.Add(new(Matrix4x4.CreateRotationX(lift * 4) * Matrix4x4.CreateTranslation(foot) * place, Vector4.One));
        }
        Bone.Many(canvas, [.. bones], "heron", RenderPass.Both); Toes.Many(canvas, [.. toes], "heron", RenderPass.Both);
        // The fish: out of the last fold, on the sand, and then crosswise in the beak until it goes down.
        if (n.Eats < 0 && !(Hauled(w) >= Pulls && n.T < Pull)) return; if (n.Eats is < 0 or > 690) return; float f = n.Eats + b; var fish = Angler.Swims[1]; if (f > 560 + 55) { var beak = Vector3.Transform(new(0, -.02f, .26f), Matrix4x4.CreateRotationX(.12f + .95f * stoops) * Matrix4x4.CreateTranslation(top) * place); float gone = Math.Clamp((f - 660) / 28, 0, 1); fish.Draw(canvas, Matrix4x4.CreateScale(1.5f * (1 - gone)) * Matrix4x4.CreateRotationY(yaw + PI / 2) * Matrix4x4.CreateTranslation(beak), moves: true); return; }
        float drop = Min(1, f / 26), flips = Max(0, 1 - f / 200) * Abs(Sin(f * .33f)); var lies = Falls + new Vector3(0, .05f + .22f * flips * (drop < 1 ? 0 : 1) + 3.4f * (1 - drop * drop), 0); fish.Draw(canvas, Matrix4x4.CreateScale(1.5f) * Matrix4x4.CreateRotationZ(PI / 2 + (drop < 1 ? f * .2f : .5f * flips)) * Matrix4x4.CreateRotationY(1 + .6f * flips) * Matrix4x4.CreateTranslation(lies), moves: true);
    }
    private static float Min(float a, float b) => MathF.Min(a, b); private static float Max(float a, float b) => MathF.Max(a, b);
}
