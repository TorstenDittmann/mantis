using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// In the fir wood behind the umbrella maker a dead tree bends over the road, and in it hangs a yellow umbrella that the wind has taken. A flying squirrel sleeps under it. Who pulls the cord sees the umbrella sail
/// down the road, and the squirrel go round once through the air and into its hole. There it looks out in the evening. Facts: "blown" is pulled down.
/// </summary>
internal static class Blown
{
    internal static Vector3 At => new(-494, 0, 549.8f); private static readonly Lazy<Vector3> Foot = new(() => Ground.On(At)), Lands = new(() => Ground.On(new(-512, 0, 548.6f)));
    private const int Sails = 290, Leaps = 16, Glides = 190, Climbs = 60; private const float Large = 2.15f;
    /// <summary>X goes out over the road, and Z looks toward whoever comes from Amagaura.</summary>
    private static Matrix4x4 Set => Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(Foot.Value); private static Vector3 On(Vector3 p) => Vector3.Transform(p, Set);
    private static readonly Vector3 Caught = new(3.55f, 4.75f, .35f), End = new(3.35f, 1.55f, .45f), Hole = new(.52f, 3.45f, .26f);
    private sealed class Now { public int T = 1 << 20; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static float Since(ProjectGame w, float blend = 0) => w.Fact("blown") == "" ? -1 : Games.TryGetValue(w, out var n) ? Math.Min(n.T + blend, 1e6f) : 1e6f;

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.T > Sails + 60) return; n.T++; if (n.T == 10) { w.Cue("branch", On(Caught), .8f); w.Cue("cloth", On(Caught), .9f); } if (n.T == Leaps + 6) w.Cue("yip", On(Caught), .25f); if (n.T == 40) w.Cue("whoosh", On(Caught), .5f);
        if (n.T == Leaps + Glides) w.Cue("claws", On(new(.4f, 2.2f, .3f)), .7f); if (n.T == Sails) { w.Cue("paper", Lands.Value, .8f); w.Cue("bench", Lands.Value, .3f); } if (n.T == Sails + 20) w.Tell("A squirrel had moved in under it.", 240);
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Fact("blown") != "") yield break; var at = On(End); if (Vector3.Distance(at, w.Hunter.Feet) > 4) yield break;
        yield return new("blown.cord", at, "Pull the cord", g => { g.Facts["blown"] = "1"; Games.GetValue(g, _ => new()).T = 0; g.Cue("rope", at, .5f); }) { Reach = 2.5f };
    }
    private static float Off(Vector3 p, float x, float z) => Vector2.Distance(new(p.X, p.Z), new(x, z));
    internal static bool Open(Vector3 p) => Off(p, At.X, At.Z) < 5.5f || Off(p, -494, 544) < 6 || Off(p, -504, 546) < 4.5f || Off(p, -512, 548.6f) < 3; internal static bool Bare(Vector3 p) => Off(p, At.X, At.Z) < .9f || Off(p, -512, 548.6f) < .8f;
    internal static void Solids(Plan plan) => plan.Post(Foot.Value, .42f, 4);
    /// <summary>"blown" from the road, "blown:cord" below it, "blown:80" so many ticks after the cord was pulled.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1 && int.TryParse(words[1], out int t)) { w.Facts["blown"] = "1"; Games.GetValue(w, _ => new()).T = t; } var at = Ground.On(words.Length > 1 ? new(-487.5f, 0, 543.6f) : new(-462, 0, 541)); var to = At + new Vector3(0, 0, -3) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Bark = new("cedar", new Wear(.7f, .3f, .2f, .1f) { Uneven = 1, Relief = 1.5f, Tint = new(.62f, .56f, .52f, .9f) }), Fur = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(Vector4.One, 0, .9f) }, Eye = new("ash", default) { Plain = new(new(.015f, .012f, .012f, 1), 0, .1f) };
    private static readonly Vector3 Brown = new(.34f, .17f, .075f), Cream = new(.80f, .66f, .46f);
    private static readonly House Snag = new("blown-snag", (m, fine, _) =>
    {
        int sides = m.Coarse ? 7 : 12; m.Log(Bark, new(0, -.5f, 0), new(.50f, 3.3f, 0), .44f, .33f, new(-.10f, 0, .05f), null, .10f, sides); m.Log(Bark, new(.46f, 3.1f, 0), new(2.05f, 6.2f, .05f), .32f, .21f, new(-.18f, .12f, 0), null, .10f, sides); m.Log(Bark, new(1.98f, 6.1f, .05f), new(4.9f, 7.1f, .25f), .21f, .07f, new(0, .30f, 0), null, .09f, sides);
        // Branches that have lost their bark, and roots that hold on to the bank.
        foreach (var (a, b, r) in ((Vector3, Vector3, float)[])[(new(3.3f, 6.85f, .12f), new(4.1f, 5.3f, .55f), .07f), (new(1.5f, 5.2f, 0), new(.6f, 7.6f, -.5f), .09f), (new(2.9f, 6.7f, .1f), new(3.3f, 8.5f, -.3f), .07f), (new(.9f, 4.0f, 0), new(-.9f, 5.1f, .5f), .10f), (new(4.2f, 7.1f, .2f), new(5.9f, 6.5f, .7f), .05f)]) m.Log(Bark, a, b, r, r * .3f, new(0, .12f, .08f), new(1.15f), .08f, m.Coarse ? 5 : 8);
        for (int i = 0; i < 6; i++) { float a = i * 1.05f + .3f; m.Log(Bark, new(Cos(a) * .2f, .45f, Sin(a) * .2f), new(Cos(a) * 1.25f, -.28f, Sin(a) * 1.15f), .17f, .05f, new(0, .10f, 0), null, .10f, m.Coarse ? 5 : 8); }
        fine.Stone(Looks.Dark, Hole, new(.20f, .28f, .12f), 0, 0, null, 14); var rim = new Vector3[17]; for (int i = 0; i <= 16; i++) { float a = i * Tau / 16; rim[i] = Hole + new Vector3(.125f * Cos(a), .165f * Sin(a), .045f - .02f * Abs(Cos(a))); } fine.Tube(Bark, rim, _ => .032f, new(1.25f, 1.1f, .95f), 6);
    }, 5) { Plain = 50 };
    private static readonly House Cord = new("blown-cord", (m, _, _) => { m.Cord(Looks.Rope, .020f, Caught + new Vector3(.02f, .1f, .1f), new(3.5f, 3.2f, .48f), End); m.Lash(Looks.Rope, End + new Vector3(0, .10f, 0), Vector3.UnitY, .026f, .018f, 4); m.Timber(Looks.Hinoki, End - new Vector3(.13f, 0, 0), End + new Vector3(.13f, 0, 0), .045f, .045f, Vector3.UnitY, new(1.5f, 1.2f, .7f), .002f, default, .01f); }, 2) { Casts = 0b0011 };
    private static void Head(Maker m, Vector3 at)
    {
        m.Stone(Fur, at, new(.115f, .100f, .115f), 0, 0, Brown, 16); foreach (int s in (int[])[-1, 1]) { m.Stone(Fur, at + new Vector3(s * .034f, -.014f, .040f), new(.050f, .040f, .038f), 0, 0, Cream, 10); m.Stone(Eye, at + new Vector3(s * .031f, .012f, .046f), new(.034f, .036f, .022f), 0, 0, null, 12); m.Stone(Fur, at + new Vector3(s * .038f, .050f, -.005f), new(.030f, .040f, .018f), 0, 0, Brown * .8f, 8); } m.Stone(Eye, at + new Vector3(0, -.008f, .062f), new(.014f, .010f, .010f), 0, 0, null, 8);
    }
    /// <summary>In the air it is as broad as it is long: the skin between hands and feet, its head along Z and its tail behind.</summary>
    private static readonly House Glides_ = new("squirrel-glides", (m, _, _) =>
    {
        Vector3 Skin(float u, float v) { float x = u * 2 - 1, z = v * 2 - 1, r = 1 - .16f * (1 - Abs(x)) * Abs(z) - .22f * (1 - Abs(z)) * Abs(x); return new(x * .235f * (Abs(z) < .999f || true ? 1 - .22f * (1 - Abs(z)) : 1), .030f * (1 - x * x) - .012f * Abs(x), z * .205f * r); }
        m.Sheet(Fur, (u, v) => Skin(u, v) + new Vector3(0, .004f, 0), 14, 14, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Brown * (1.05f - .25f * Abs(u * 2 - 1)), 1)); m.Sheet(Fur, (u, v) => Skin(u, v) - new Vector3(0, .004f, 0), 14, 14, -Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Cream, 1));
        m.Stone(Fur, new(0, .026f, .01f), new(.125f, .080f, .34f), 0, 0, Brown, 16); Head(m, new(0, .040f, .215f)); foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) m.Stone(Fur, new(s * .235f, 0, e * .205f), new(.030f, .018f, .042f), 0, 0, Cream * .8f, 8); m.Tube(Fur, [new(0, .02f, -.15f), new(0, .03f, -.30f), new(0, .02f, -.46f), new(0, .01f, -.56f)], t => .018f + .034f * Sin(PI * Min(1, .12f + t * .9f)), Brown * .85f, 9, null, 0, true);
    }, .5f) { Casts = 0b0011 };
    /// <summary>Rolled up or on a trunk: its back along Y, its belly toward -Z.</summary>
    private static readonly House Clings = new("squirrel-clings", (m, _, _) => { m.Stone(Fur, new(0, 0, .02f), new(.165f, .25f, .14f), 0, 0, Brown, 16); Head(m, new(0, .145f, .045f)); m.Tube(Fur, [new(0, -.10f, .06f), new(.05f, -.20f, .09f), new(.04f, -.34f, .07f), new(0, -.44f, .09f)], t => .020f + .034f * Sin(PI * Min(1, .12f + t * .9f)), Brown * .85f, 9, null, 0, true); foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) m.Stone(Fur, new(s * .085f, e * .085f, -.015f), new(.045f, .055f, .035f), 0, 0, Cream * .8f, 8); }, .4f) { Casts = 0b0011 };
    private static readonly House Looks_ = new("squirrel-looks", (m, _, _) => Head(m, default), .2f) { Casts = 0 }, Tail = new("squirrel-tail", (m, _, _) => m.Tube(Fur, [default, new(0, -.02f, .07f), new(.01f, -.14f, .10f), new(0, -.30f, .08f)], t => .022f + .034f * Sin(PI * Min(1, .12f + t * .9f)), Brown * .85f, 9, null, 0, true), .3f) { Casts = 0 };
    private static House[] All => [Snag, Cord, Glides_, Clings, Looks_, Tail]; internal static IEnumerable<Action> Parts() { foreach (var one in All) yield return () => { while (one.Ahead()) { } }; }

    /// <summary>Once round the tree, lower and lower, and up its trunk at the end.</summary>
    private static Vector3 Flight(float s) { float a = -.35f + s * 5.75f, r = 3.6f + 2.6f * Sin(PI * s); var round = new Vector3(.35f + r * Cos(a), 5.3f - 3.1f * s + .5f * Sin(s * 9), r * Sin(a)); return Vector3.Lerp(Vector3.Lerp(Caught, round, Min(1, s * 6)), new(.42f, 2.15f, .42f), Easing.Smooth(Math.Clamp((s - .82f) / .18f, 0, 1))); }
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || !canvas.Sees(On(new(1, 4, 0)), 20, 210)) return; float t = canvas.Time, far = Vector3.Distance(canvas.Eye, On(new(2, 4, 0))), since = Since(w, canvas.Blend); var set = Set; Snag.Draw(canvas, set); if (far > 170) return;
        float gust = Sin(t * 1.1f) + .5f * Sin(t * 2.7f); Matrix4x4 hangs = Matrix4x4.CreateScale(Large) * Matrix4x4.CreateTranslation(0, -.35f * Large, 0) * Matrix4x4.CreateRotationX(.78f + .05f * gust) * Matrix4x4.CreateRotationZ(-.22f + .05f * Sin(t * .8f)) * Matrix4x4.CreateTranslation(Caught) * set, lies = Matrix4x4.CreateScale(Large) * Matrix4x4.CreateRotationX(1.05f) * Matrix4x4.CreateRotationY(1.9f) * Matrix4x4.CreateTranslation(Lands.Value + new Vector3(0, .03f, 0)); var at = hangs;
        if (since >= Sails) at = lies; else if (since > 10)
        {
            float s = Math.Clamp((since - 10) / (Sails - 10), 0, 1), e = Easing.Smooth(s) * .5f + s * .5f; Matrix4x4.Decompose(hangs, out _, out var q0, out var p0); Matrix4x4.Decompose(lies, out _, out var q1, out var p1); var on = Vector3.Lerp(p0, p1, e); on.Y = float.Lerp(p0.Y + 1.2f * Sin(PI * Min(1, s * 2.5f)), p1.Y, Pow(s, 1.35f)); on.Z += 1.9f * Sin(s * 8.5f) * (1 - s);
            at = Matrix4x4.CreateScale(Large) * Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(q0, q1, Easing.Smooth(Math.Clamp((s - .55f) / .45f, 0, 1)))) * Matrix4x4.CreateFromAxisAngle(Vector3.UnitX, .5f * Sin(s * 8.5f + .6f) * (1 - s)) * Matrix4x4.CreateTranslation(on);
        }
        var tint = new Vector4(Yellow, 1); Workshop.Open[1].Many(canvas, [new(at, tint)], "blown", far < 60 ? RenderPass.Both : RenderPass.Color); if (far < 50) Workshop.Under.Many(canvas, [new(at, Vector4.One)], "blown");
        if (since < 0 && far < 60) Cord.Draw(canvas, Matrix4x4.CreateTranslation(-End) * Matrix4x4.CreateRotationZ(.02f * gust) * Matrix4x4.CreateTranslation(End) * set); if (far > 60) return;
        const float size = 1.5f; var big = Matrix4x4.CreateScale(size); float flies = (since - Leaps) / Glides, climbs = (since - Leaps - Glides) / Climbs; bool night = w.Hour is > 17.6f or < 5.6f;
        if (since < Leaps) Clings.Draw(canvas, big * Matrix4x4.CreateRotationX(.35f + .03f * Sin(t * 1.3f)) * Matrix4x4.CreateRotationY(PI) * Matrix4x4.CreateTranslation(Caught + new Vector3(.02f, .05f, .16f)) * set, moves: true);
        else if (flies < 1) { var p = Flight(flies); var way = Vector3.Normalize(Flight(Min(1, flies + .01f)) - p); if (flies > .985f) way = -Vector3.UnitZ; float turn = Atan2(way.X, way.Z); Glides_.Draw(canvas, big * Matrix4x4.CreateRotationZ(.38f * (1 - flies)) * Matrix4x4.CreateRotationX(-Asin(Math.Clamp(way.Y, -1, 1)) - 1.0f * Easing.Smooth(Math.Clamp((flies - .86f) / .14f, 0, 1))) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(p) * set, moves: true); }
        else if (climbs < 1) Clings.Draw(canvas, big * Matrix4x4.CreateRotationZ(-.10f + .07f * Sin(since * .8f)) * Matrix4x4.CreateTranslation(Vector3.Lerp(new(.40f, 2.15f, .40f), Hole + new Vector3(0, -.05f, .08f), climbs)) * set, moves: true);
        else if (night) { float peeks = Easing.Smooth((Sin(t * .31f) + .55f) / .4f); Looks_.Draw(canvas, Matrix4x4.CreateScale(1.7f) * Matrix4x4.CreateRotationY(.5f * Sin(Floor(t * .6f) * 1.9f)) * Matrix4x4.CreateTranslation(Hole + new Vector3(.01f, -.02f, -.06f + .11f * peeks)) * set, moves: true); }
        else Tail.Draw(canvas, big * Matrix4x4.CreateRotationZ(.10f * gust * Max(0, Sin(t * .4f))) * Matrix4x4.CreateTranslation(Hole + new Vector3(.02f, -.05f, .02f)) * set, moves: true);
    }
    private static readonly Vector3 Yellow = new(.56f, .29f, .045f);
    private static float Min(float a, float b) => MathF.Min(a, b); private static float Max(float a, float b) => MathF.Max(a, b);
}
