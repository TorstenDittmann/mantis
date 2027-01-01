using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// Where the way to the stranger's ship leaves the road stands the top of its mast, as the wave left it: upright, with a rag of the sail, and two gulls on it. The ship's bell hangs on it, and who rings it
/// hears the ship answer, as long as he lives there. Facts: "topmast.rung".
/// </summary>
internal static class Topmast
{
    private static readonly Lazy<Vector3> Foot = new(() => Ground.On(new(-437.5f, 0, 676.5f)));
    internal static Vector3 At => new(-437.5f, 0, 676.5f);
    private const float Tall = 9.2f, Yard = 6.5f, Hangs = 1.62f, Large = 1.35f; private const int Swings = 300, Answer = 170, Up = 900;
    /// <summary>It leans toward the ship, and its broad side looks down the road.</summary>
    private static Matrix4x4 Set => Matrix4x4.CreateScale(Large) * Matrix4x4.CreateRotationZ(.11f) * Matrix4x4.CreateRotationY(2.25f) * Matrix4x4.CreateTranslation(Foot.Value);
    private static Vector3 Bell => Vector3.Transform(new(.62f, Hangs - .20f, 0), Set);
    private sealed class Now { public int T = 1 << 20; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.T > Up) return; n.T++; if (n.T is 1 or 62) w.Cue("sea-bell", Bell, n.T == 1 ? .9f : .6f); if (n.T == 8) w.Cue("wings", Vector3.Transform(new(0, Yard, 0), Set), .8f);
        bool stays = Stranger.Stays(w); if (stays && n.T is Answer or Answer + 62) w.Cue("sea-bell", Stranger.In(-9, 8, 0), .8f);
        if (n.T == Answer + 100 && w.Fact("topmast.rung") != (stays ? "1" : "gone")) { w.Facts["topmast.rung"] = stays ? "1" : "gone"; w.Tell(stays ? "The ship in the meadow answers, two strokes." : "Nothing answers. He has sailed.", 280); }
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Games.TryGetValue(w, out var n) && n.T < Swings || Vector3.Distance(w.Hunter.Feet, Bell) > 4) yield break;
        yield return new("topmast.bell", Bell, "Ring the ship's bell", g => Games.GetValue(g, _ => new()).T = 0) { Reach = 2.5f };
    }
    internal static bool Open(Vector3 p) => Vector2.DistanceSquared(new(p.X, p.Z), new(At.X, At.Z)) < 36; internal static bool Bare(Vector3 p) => Vector2.DistanceSquared(new(p.X, p.Z), new(At.X, At.Z)) < 1.4f;
    internal static void Solids(Plan plan) => plan.Post(Foot.Value, .34f, 6);
    /// <summary>"topmast" from the road, "topmast:bell" before the bell, "topmast:60" so many ticks after it was rung.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1 && int.TryParse(words[1], out int t)) Games.GetValue(w, _ => new()).T = t; var at = Ground.On(words.Length > 1 ? new(-434.9f, 0, 674.6f) : new(-412, 0, 656.5f)); var to = At - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Sail = new("canvas", new Wear(.3f, .1f) { Uneven = .8f, Both = true, Tint = new(1.0f, .94f, .82f, .95f) }), Blue = new("canvas", new Wear(.2f, .1f) { Uneven = .5f, Both = true, Tint = new(.10f, .22f, .42f, .95f) }), Gold = new("ash", default) { Plain = new(new(.78f, .47f, .12f, 1), .5f, .38f) };
    private static readonly House Mast = new("topmast", (m, fine, _) =>
    {
        // It has broken off in long splinters, and they stand in the ground like the roots of a tooth.
        m.Log(Stranger.Beam, new(0, -.5f, 0), new(0, Tall, 0), .24f, .11f, new(.05f, 0, .04f), new(1.25f, 1.05f, .82f), .02f, m.Coarse ? 7 : 12); for (int i = 0; i < 7; i++) { float a = i * .9f, h = .5f + .7f * Maker.Dice(i, 1701); m.Timber(Stranger.Beam, new(Cos(a) * .42f, -.1f, Sin(a) * .42f), new(Cos(a) * .23f, h, Sin(a) * .23f), .15f, .05f, new(-Sin(a), 0, Cos(a)), new(1.5f, 1.15f, .8f), .004f, default, .02f); }
        m.Log(Stranger.Beam, new(-2.5f, Yard - .55f, .22f), new(2.2f, Yard + .50f, .22f), .10f, .065f, new(0, .05f, 0), new(1.1f, .95f, .78f), .02f, m.Coarse ? 6 : 10); foreach (float y in (float[])[Yard - .16f, Yard + .10f, 2.5f, 3.9f]) m.Lash(Looks.Rope, new(0, y, .05f), Vector3.UnitY, .24f - .012f * y, .03f, 3, false);
        // The ring on which the lookout stood, painted red like the rail of the ship.
        m.Turned(Stranger.Beam, new(0, Yard + 1.15f, 0), [new(.12f, 0), new(.62f, 0), new(.68f, .05f), new(.62f, .10f), new(.12f, .10f)], new(1.3f, 1.05f, .8f), m.Coarse ? 10 : 18); m.Turned(Looks.Smoked, new(0, Yard + 1.17f, 0), [new(.68f, 0), new(.72f, 0), new(.72f, .06f), new(.68f, .06f)], new(1, .8f, .7f), 18);
        foreach (int s in (int[])[-1, 1]) fine.Tube(Looks.Rope, [new(0, Tall - .5f, 0), new(s * .9f, 4.6f, -.9f), new(s * 1.9f, .5f, -1.9f), new(s * 2.1f, .03f, -2.5f), new(s * 1.5f, .03f, -2.9f)], _ => .024f, null, 5);
        m.Timber(Stranger.Beam, new(0, Hangs + .16f, 0), new(.80f, Hangs + .20f, 0), .09f, .09f, Vector3.UnitY, new(1.2f, 1, .8f), .004f, default, .01f); m.Timber(Stranger.Beam, new(.12f, Hangs - .30f, 0), new(.52f, Hangs + .14f, 0), .06f, .06f, Vector3.UnitY, new(1.2f, 1, .8f), .004f, default, .01f); fine.Tube(Looks.Iron, [new(.62f, Hangs + .20f, 0), new(.62f, Hangs, 0)], _ => .016f, null, 6);
    }, 5) { Plain = 60 };
    /// <summary>What is left of the sail, from the middle of the yard down: one corner is whole, the rest is torn into three strips.</summary>
    private static readonly House Rag = new("topmast-sail", (m, _, _) =>
    {
        float Low(float x) => x < -.9f ? 3.0f : x < -.1f ? 2.15f - .4f * (x + .9f) : x < .8f ? 3.4f - 1.1f * (x + .1f) : 1.3f; foreach (var (a, b, k) in ((float, float, int)[])[(-2.3f, -.95f, 0), (-.9f, -.14f, 1), (-.08f, .78f, 2), (.84f, 1.9f, 3)])
            m.Sheet(Sail, (u, v) => { float x = float.Lerp(a, b, u), high = Low(x) + .30f * Sin(x * 9 + k) * v, belly = .55f * Sin(PI * Min(1, v * .8f)) + .12f * Sin(x * 4 + k + v * 3); return new(x + .12f * v * Sin(k * 2.1f), x * .223f - .08f - high * v, belly); }, 8, 12, Vector3.UnitZ, (u, v) => new(u, v * 2), (u, v) => new(Vector3.One * (1.06f - .22f * v + .08f * Sin(u * 9 + k)), 1));
        for (int i = 0; i < 6; i++) { float x = -2.1f + i * .8f; m.Lash(Looks.Rope, new(x, x * .223f, 0), new(1, .22f, 0), .10f, .018f, 2, false); }
    }, 3) { Plain = float.PositiveInfinity };
    private static readonly House Flag = new("topmast-flag", (m, _, _) => m.Sheet(Blue, (u, v) => new(2.5f * u, (v - .5f) * .62f * (1 - .75f * u) - .25f * u * u, .16f * u * Sin(u * 7)), 16, 3, Vector3.UnitZ, (u, v) => new(u * 2, v)), 2);
    private static readonly House Cup = new("topmast-bell", (m, _, _) => { m.Turned(Gold, new(0, -.36f, 0), [new(.205f, 0), new(.185f, .035f), new(.140f, .12f), new(.122f, .24f), new(.085f, .31f), new(.03f, .335f), new(0, .335f)], null, 22); m.Turned(Looks.Dark, new(0, -.35f, 0), [new(0, .20f), new(.10f, .18f), new(.19f, 0)], null, 18); m.Tube(Looks.Rope, [new(0, -.16f, 0), new(0, -.42f, 0), new(.015f, -.62f, .01f)], t => .012f + .012f * t, null, 7, null, 0, true); }, .5f);
    private static House[] All => [Mast, Rag, Flag, Cup]; internal static IEnumerable<Action> Parts() { foreach (var one in All) yield return () => { while (one.Ahead()) { } }; foreach (var one in Gulls.Parts()) yield return one; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || !canvas.Sees(Foot.Value + new Vector3(0, 5, 0), 6, 320)) return; float far = Vector3.Distance(canvas.Eye, Foot.Value), t = canvas.Time, since = Games.TryGetValue(w, out var n) ? n.T + canvas.Blend : 1e6f; var set = Set; Mast.Draw(canvas, set);
        float gust = Sin(t * .9f) + .5f * Sin(t * 2.3f); Rag.Draw(canvas, Matrix4x4.CreateRotationX(-.10f - .05f * gust) * Matrix4x4.CreateTranslation(0, Yard, .30f) * set, moves: true); Flag.Draw(canvas, Matrix4x4.CreateRotationZ(-.10f + .05f * gust) * Matrix4x4.CreateRotationY(-.5f + .16f * Sin(t * 1.7f)) * Matrix4x4.CreateTranslation(0, Tall - .35f, 0) * set, moves: true);
        float swing = since < Swings ? .55f * Exp(-since * .012f) * Sin(since * .105f) : .02f * gust; if (far < 90) Cup.Draw(canvas, Matrix4x4.CreateRotationZ(swing) * Matrix4x4.CreateTranslation(.62f, Hangs, 0) * set, moves: true);
        if (w.Hour is > 5.2f and < 18.6f) for (int i = 0; i < 2; i++)
        {
            // One sits on the ring and one on the yard. The bell frightens them, they go round once and come down again.
            var seat = Vector3.Transform(i == 0 ? new Vector3(-.42f, Yard + 1.40f, 0) : new(1.75f, Yard + .62f, .22f), set); float fly = Math.Clamp((since - 8 - i * 9) / (Up - 60f), 0, 1);
            if (since > Up || fly <= 0 || fly >= 1) { Gulls.Bird(canvas, seat, 2.1f + i * 1.9f + .5f * Sin(Floor(t * .19f + i * .4f) * 2.3f), 0, 0, 0, true, 20 + i); continue; }
            Vector3 Path(float f) { float a = f * Tau * 2 + i * PI * .7f, r = 11 * Sin(PI * Min(1, f * 1.02f)); return seat + new Vector3(r * Cos(a), 6.5f * Sin(PI * f), r * Sin(a)); } var at = Path(fly); var way = Path(Min(1, fly + .004f)) - at; float beat = fly is < .2f or > .85f ? .7f : .16f;
            Gulls.Bird(canvas, at, Atan2(way.X, way.Z), -.32f, .12f + beat * Sin(t * 16 + i), -.14f + beat * .8f * Sin(t * 16 + i - 1.1f), false, 20 + i);
        }
        // In the evening he sets a light on the ring, for whoever comes from the village.
        float dark = Max(Easing.Smooth((w.Hour - 17.4f) / .8f), Easing.Smooth((6.0f - w.Hour) / .9f)); if (dark < .02f || !Stranger.Stays(w)) return; var lamp = Vector3.Transform(new Vector3(.45f, Yard + .78f, .30f), set); if (far < 120) Island.Finds.Lantern(canvas, lamp, .75f); var lit = new List<Instance>(); if (Wayside.Burning(canvas, lamp, .8f, .011f, 1.3f * dark * (1 + .05f * Sin(t * 5.7f)), 83) is { } one) lit.Add(one); Wayside.Flames(canvas, lit, "topmast-flame"); if (far < 110) canvas.Lights.Add(LocalLight.Point(lamp - new Vector3(0, .3f, 0), new Vector3(1, .56f, .24f) * 2.4f * dark, 11, false) with { Scatter = .12f, Falloff = 1.1f });
    }
    private static float Min(float a, float b) => MathF.Min(a, b); private static float Max(float a, float b) => MathF.Max(a, b);
}
