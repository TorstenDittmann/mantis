using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// Three carps of cloth swim in the wind over the road to the ropeway, one for each of a family. The smallest hangs down until the hands free its cord. A cat sleeps at the foot of the pole, and from then on it
/// watches the tail of the small one, and runs after its shadow. Facts: "carps" is freed.
/// </summary>
internal static class Carps
{
    internal static Vector3 At => new(-556, 0, 559.2f); private static readonly Lazy<Vector3> Foot = new(() => Ground.On(At)), Bed = new(() => Ground.On(new(-555.2f, 0, 557.5f)));
    private const int Frees = 130, Pieces = 7; private const float Tall = 12.4f, Cleat = 1.25f;
    /// <summary>X is where the wind goes, over the road, and Z looks toward whoever comes from Amagaura.</summary>
    private static Matrix4x4 Set => Matrix4x4.CreateRotationY(PI / 2 + .18f) * Matrix4x4.CreateTranslation(Foot.Value); private static Vector3 Hand => Vector3.Transform(new(.12f, Cleat, .10f), Set);
    private static readonly (float High, float Long, Vector3 Tint)[] Three = [(11.3f, 5.4f, new(.02f, .048f, .175f)), (9.3f, 4.5f, new(.50f, .17f, .035f)), (7.6f, 3.1f, new(.05f, .24f, .27f))];
    private sealed class Now { public int T = 1 << 20; public readonly CatMotion Body = new(.2f, 5); public CatSight? Sight; public Vector3 Feet, Ahead = new(.6f, 0, -.8f); public CatAct Act = CatAct.Sleeps; public int Acts; public Vector3 Tail; public bool Here; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); bool free = w.Fact("carps") != ""; if (n.T <= Frees + 40) { n.T++; if (n.T is 8 or 46) w.Cue("rope", Hand, .5f); if (n.T == 70) w.Cue("cloth", Vector3.Transform(new(1, 7, 0), Set), .9f); if (n.T == Frees) w.Tell("A name is sewn into its seam, in new thread.", 200); }
        if (!n.Here) (n.Here, n.Feet) = (true, Bed.Value); float near = Vector3.Distance(w.Hunter.Feet, n.Feet); bool night = w.Hour is > 20.5f or < 5; int round = (int)(w.Tick % 900); var act = CatAct.Sleeps; Vector3? look = null;
        // It looks up, and every quarter of a minute it thinks that it can catch the shadow.
        if (near < 3.2f && (!free || night)) { act = CatAct.Rests; look = w.Hunter.Eyes; }
        else if (free && !night && n.T > 100) { act = round is > 620 and < 850 ? CatAct.Goes : CatAct.Stares; look = n.Tail; }
        if (act == CatAct.Goes)
        {
            float s = (round - 620) / 230f, a = s * Tau; var at = Ground.On(Bed.Value + new Vector3(1.5f * Sin(a), 0, -1.3f * (1 - Cos(a)))); var way = at - n.Feet; way.Y = 0; if (way.Length() > .002f) n.Ahead = Vector3.Normalize(Vector3.Lerp(n.Ahead, Vector3.Normalize(way), .25f)); n.Feet = at; look = at + n.Ahead;
        }
        n.Acts = act == n.Act ? n.Acts + 1 : 0; n.Act = act; n.Body.Tick(n.Feet, Atan2(n.Ahead.X, -n.Ahead.Z), act, n.Acts, look, night ? 1 : .1f);
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Fact("carps") != "" || Vector3.Distance(Hand, w.Hunter.Feet) > 4) yield break;
        yield return new("carps.cord", Hand, "Free the cord of the small one", g => { g.Facts["carps"] = "1"; Of(g).T = 0; }) { Reach = 2.4f };
    }
    private static float Off(Vector3 p, float x, float z) => Vector2.Distance(new(p.X, p.Z), new(x, z));
    /// <summary>How far it is to the line from the bend of the road to the pole: along it the trees leave the view free.</summary>
    private static float Along(Vector3 p) { Vector2 a = new(-512, 546), way = new Vector2(At.X, At.Z) - a, q = new Vector2(p.X, p.Z) - a; return Vector2.Distance(q, way * Math.Clamp(Vector2.Dot(q, way) / way.LengthSquared(), 0, 1)); }
    internal static bool Open(Vector3 p) => Off(p, -556, 555) < 12 || Off(p, -546, 551) < 6 || Along(p) < 5.5f; internal static bool Bare(Vector3 p) => Off(p, At.X, At.Z) < .7f || Off(p, -555.2f, 556.3f) < 1.7f;
    internal static void Solids(Plan plan) => plan.Post(Foot.Value, .17f, 8);
    /// <summary>"carps" from the road, "carps:cord" before the pole, "carps:60" so many ticks after the cord was freed, "carps:free" much later.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1 && words[1] != "cord") { w.Facts["carps"] = "1"; if (int.TryParse(words[1], out int t)) Of(w).T = t; } var at = Ground.On(words.Length > 1 ? new(-552.5f, 0, 554.6f) : new(-520, 0, 546.3f)); var to = At - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Cloth = new("canvas", new Wear(.06f, 0) { Both = true, Uneven = .3f, Tint = new(1, 1, 1, .95f) }), Flat = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(Vector4.One, 0, .95f) };
    /// <summary>How high a carp of the length one is at one place, from the mouth to the root of its tail.</summary>
    private static float Thick(float s) => s < .22f ? float.Lerp(.085f, .118f, Sin(s / .22f * PI / 2)) : float.Lerp(.118f, .036f, Pow((s - .22f) / .78f, 1.25f));
    private const float Body = .84f;
    /// <summary>One piece of the body, from its own joint along X. Scales are painted in rows, and the belly is pale.</summary>
    private static readonly House[] Rings = [.. Enumerable.Range(0, Pieces).Select(i => new House($"carp-{i}", (m, _, _) =>
    {
        float from = i / (float)Pieces, to = Min(1, (i + 1.12f) / Pieces); m.Sheet(Cloth, (u, v) => { float s = float.Lerp(from, to, v), a = u * Tau, r = Thick(s); return new((s - from) * Body, r * Cos(a), r * .56f * Sin(a)); }, 22, 7, Vector3.UnitY, (u, v) => new(u, v), (u, v) =>
        {
            float s = float.Lerp(from, to, v), a = u * Tau, up = Cos(a); if (s < .17f) return new(s > .145f ? new Vector3(2.6f) : new Vector3(1.25f), 1); float row = s * 26, cell = u * 14 + (Floor(row) % 2) * .5f; float x = cell - Floor(cell) - .5f, y = row - Floor(row); bool rim = y > .62f - 1.5f * x * x; return new(Vector3.One * (rim ? 2.0f : 1.0f) * (up < -.55f ? 1.8f : 1), 1);
        }, (u, v, n) => { var o = new Vector3(0, Cos(u * Tau), Sin(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        if (i is 2 or 4) foreach (int s in (int[])[-1, 1]) m.Sheet(Cloth, (u, v) => new((u * .6f + v * .7f) * .11f, (i == 2 && s > 0 ? 1 : -1) * (Thick(from + .05f) * .9f + v * .07f * (1 - u * .4f)), s * .012f), 3, 3, new(0, 0, s), (u, v) => new(u, v), (_, v) => new(Vector3.One * (1 + v), 1));
    }, 1) { Casts = 0b0011 })];
    private static readonly House Tail = new("carp-tail", (m, _, _) => m.Sheet(Cloth, (u, v) => { float s = v * 2 - 1, far = .10f + .16f * Abs(s) * Abs(s); return new(u * far, s * (.034f + .105f * u), .012f * Sin(u * 5)); }, 7, 12, Vector3.UnitZ, (u, v) => new(u, v), (u, v) => new(Vector3.One * (Abs(Sin(v * 20)) > .8f ? 2.6f : 1.1f), 1)), 1) { Casts = 0b0011 };
    /// <summary>The hoop in its mouth, and two large round eyes.</summary>
    private static readonly House Face = new("carp-face", (m, _, _) =>
    {
        var hoop = new Vector3[17]; for (int i = 0; i <= 16; i++) { float a = i * Tau / 16; hoop[i] = new(0, .086f * Cos(a), .049f * Sin(a)); } m.Tube(Looks.Cane, hoop, _ => .0045f, null, 5); m.Tube(Looks.Rope, [new(0, .08f, 0), new(-.06f, .03f, 0), new(0, -.08f, 0)], _ => .0028f, null, 4);
        foreach (int s in (int[])[-1, 1]) foreach (var (r, tint, lift) in ((float, Vector3, float)[])[(.036f, new(.92f, .88f, .76f), .002f), (.021f, new(.02f, .02f, .03f), .005f)]) m.Sheet(Flat, (u, v) => { float a = u * Tau, x = .075f + r * v * Cos(a), y = .030f + r * v * Sin(a), t = Thick(x / Body); return new(x, y, s * (.56f * Sqrt(Max(0, t * t - y * y)) + lift)); }, 16, 2, new(0, 0, s), (u, v) => new(u, v), (_, _) => new(tint, 1));
    }, 1) { Casts = 0 };
    private static readonly House Pole = new("carp-pole", (m, fine, _) =>
    {
        // A bamboo as long as the wood had one, held by three stakes, with a ball of basket at its top that shines, and a wheel under it.
        m.Bamboo(Looks.Green, new(0, -.4f, 0), new(.10f, Tall, 0), .075f, new(1.1f, 1.0f, .6f), m.Coarse ? 6 : 10); foreach (float a in (float[])[.4f, 2.5f, 4.6f]) { m.Log(Looks.Cedar, new(Cos(a) * .75f, -.25f, Sin(a) * .75f), new(Cos(a) * .07f, 1.75f, Sin(a) * .07f), .05f, .035f, default, null, .05f, 7); } fine.Lash(Looks.Rope, new(0, 1.62f, 0), Vector3.UnitY, .115f, .02f, 5);
        m.Stone(Looks.Bamboo, new(.10f, Tall + .22f, 0), new(.46f, .46f, .46f), 0, 0, new(1.9f, 1.35f, .45f), m.Coarse ? 8 : 14); foreach (var (high, _, _) in Three) m.Lash(Looks.Rope, new(.10f * high / Tall, high, 0), Vector3.UnitY, .078f, .014f, 3); fine.Tube(Looks.Rope, [new(.16f, 11.3f, .03f), new(.15f, 6, .07f), new(.09f, Cleat, .09f)], _ => .009f, null, 4); fine.Timber(Looks.Hinoki, new(-.06f, Cleat, .10f), new(.26f, Cleat + .03f, .10f), .05f, .05f, Vector3.UnitY, new(1.5f, 1.2f, .8f), .002f, default, .01f); fine.Lash(Looks.Rope, new(.08f, Cleat + .01f, .10f), Vector3.UnitX, .038f, .013f, 5);
    }, 7) { Plain = 60 };
    internal static IEnumerable<Action> Parts() { foreach (var one in (House[])[Pole, Tail, Face, .. Rings]) yield return () => { while (one.Ahead()) { } }; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || !canvas.Sees(Vector3.Transform(new(1.5f, 7, 0), Set), 8, 300)) return; var set = Set; float t = canvas.Time, far = Vector3.Distance(canvas.Eye, Foot.Value); Pole.Draw(canvas, set); var n = Of(w); float since = w.Fact("carps") == "" ? -1 : Min(n.T + canvas.Blend, 1e6f);
        var rings = new List<Instance>[Pieces]; for (int i = 0; i < Pieces; i++) rings[i] = []; List<Instance> tails = [], faces = [];
        for (int k = 0; k < 3; k++)
        {
            var (high, size, tint) = Three[k]; float flies = k < 2 ? 1 : since < 0 ? 0 : Easing.Smooth(Math.Clamp((since - 30) / (Frees - 30f), 0, 1)), wind = .85f + .15f * Sin(t * .43f + k) + .10f * Sin(t * 1.1f + k * 2), droop = float.Lerp(1.42f, .10f + .26f * (1 - wind), flies), beat = t * (2.5f + .35f * k) + k * 1.7f;
            var joint = Matrix4x4.CreateRotationZ(-droop) * Matrix4x4.CreateRotationY(.13f * Sin(t * .7f + k) * flies) * Matrix4x4.CreateTranslation(.10f * high / Tall + .22f, high, .03f) * set; var color = new Vector4(tint, 1); faces.Add(new(Matrix4x4.CreateScale(size) * joint, Vector4.One));
            for (int i = 0; i < Pieces; i++)
            {
                if (i > 0) joint = Matrix4x4.CreateRotationY((.06f + .035f * i) * Sin(beat - i * .85f) * (.25f + .75f * flies)) * Matrix4x4.CreateRotationZ(.055f * Sin(beat * .7f - i * .7f + 1) * flies - .01f) * Matrix4x4.CreateTranslation(Body / Pieces * size, 0, 0) * joint; rings[i].Add(new(Matrix4x4.CreateScale(size) * joint, color));
            }
            joint = Matrix4x4.CreateRotationY(.34f * Sin(beat - Pieces * .85f) * (.25f + .75f * flies)) * Matrix4x4.CreateTranslation(Body / Pieces * size, 0, 0) * joint; tails.Add(new(Matrix4x4.CreateScale(size) * joint, color)); if (k == 2) n.Tail = joint.Translation;
        }
        var passes = far < 70 ? RenderPass.Both : RenderPass.Color; for (int i = 0; i < Pieces; i++) Rings[i].Many(canvas, [.. rings[i]], "all", passes); Tail.Many(canvas, [.. tails], "all", passes); Face.Many(canvas, [.. faces], "all"); if (n.Here && canvas.Sees(n.Feet, .6f, 60)) (n.Sight ??= new(n.Body, CatCoat.Tabby)).Draw(canvas.Scene, canvas.Eye, canvas.Blend);
        // At night a lantern hangs on the same cord, so that they are found from the sea and from the hill.
        float dark = Max(Easing.Smooth((w.Hour - 17.6f) / .8f), Easing.Smooth((6.0f - w.Hour) / .9f)); if (dark < .02f) return; var lamp = Vector3.Transform(new Vector3(.55f, 6.4f, .1f), set); if (far < 120) Island.Finds.Lantern(canvas, lamp, .9f); var lit = new List<Instance>(); if (Wayside.Burning(canvas, lamp, .9f, .011f, 1.3f * dark * (1 + .05f * Sin(t * 5.1f)), 84) is { } one) lit.Add(one); Wayside.Flames(canvas, lit, "carps-flame"); if (far < 130) canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .5f, 0), new Vector3(1, .58f, .26f) * 4 * dark, 12, false) with { Scatter = .10f, Falloff = 1 });
    }
    private static float Min(float a, float b) => MathF.Min(a, b); private static float Max(float a, float b) => MathF.Max(a, b);
}
