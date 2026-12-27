using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// What is left in the hold of the stranger's ship. A cask lies loose, and whoever pushes it sees it roll toward the bow and hit the first one of the row, and that one loses its lid. In the straw lie two small
/// wooden shoes that he was bringing to somebody. Facts: "wreck.cask" is pushed, "wreck.shoes" has or given.
/// </summary>
internal static class ShipsHold
{
    private const float Floor = Stranger.Hold, Round = .345f, Lane = 1.72f, From = 1.9f, Row = 7.6f, Beside = 1.45f, Until = Row - 2 * Round + .02f;
    private const int Rolls = 132, Rests = 60, Falls = 40; private static readonly Vector3 Table = new(-10.72f, 5.05f + .77f, .27f);
    /// <summary>How many ticks ago it was pushed. Whoever opens a saved game finds it where it came to lie.</summary>
    private sealed class Push { public int T = int.MaxValue / 2; }
    private static readonly ConditionalWeakTable<ProjectGame, Push> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static float Since(ProjectGame w, float blend = 0) => w.Fact("wreck.cask") == "" ? -1 : Games.TryGetValue(w, out var p) ? MathF.Max(0, p.T - 1 + blend) : 1e6f;

    /// <summary>Slow at first, then with its whole weight, a little slower toward the end, and back by a hand's width after the blow.</summary>
    private static readonly float[] Way = Rolled(); private static float[] Rolled() { var way = new float[Rolls + 1]; for (int i = 1; i <= Rolls; i++) way[i] = way[i - 1] + MathF.Min(1, i / 26f) * (1 - .30f * i / Rolls); for (int i = 0; i <= Rolls; i++) way[i] = way[i] / way[Rolls] * (Until - From); way[0] = 0; return way; }
    private static float Along(float t) { if (t <= 0) return From; if (t < Rolls) { int i = (int)t; return From + Mix(Way[i], Way[i + 1], t - i); } float k = Math.Clamp((t - Rolls) / Rests, 0, 1); return Until - .34f * (1 - (1 - k) * (1 - k)); }

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var p) || p.T > Rolls + Rests + 60) return; float was = Along(p.T), now = Along(++p.T); var at = Stranger.In(now, Floor + Round, Lane);
        // A cask is not quite round, so one hears each half turn.
        if (p.T <= Rolls && (int)((was - From) / 1.08f) != (int)((now - From) / 1.08f)) w.Cue("trunk", at, 1.3f); if (p.T is 1 or 30 or 74) w.Cue("bench", at, .5f);
        if (p.T == Rolls) { var row = Stranger.In(Row, Floor + .6f, Beside); w.Cue("bar-knock", row, 1); w.Cue("thud", row, .8f); w.Cue("wood", row, .8f); } if (p.T is Rolls + Falls or Rolls + Falls + 9) w.Cue("bench", Stranger.In(Row + .75f, Floor, Beside - .6f), p.T == Rolls + Falls ? .8f : .4f);
        if (p.T == Rolls + 80) w.Tell("The lid has come off the first one. There is straw in it, and something red.", 300);
        // Nobody stands where it comes along.
        var h = w.Hunter; if (p.T < Rolls + Rests && !h.Seated && h.Feet.Y < at.Y + .6f && MathF.Abs(h.Feet.Z - at.Z) < .75f && h.Feet.X > at.X - .1f && h.Feet.X < at.X + .75f) h.Feet = Ground.Walk(h.Feet, new(0, 0, -.06f), .3f);
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; var feet = w.Hunter.Feet; if (feet.Y > Stranger.In(0, Stranger.Tween - .3f, 0).Y) yield break; Vector3 cask = Stranger.In(From, Floor + Round, Lane), row = Stranger.In(Row, Floor + .80f, Beside);
        if (w.Fact("wreck.cask") == "" && Far(feet, cask) < 3.4f) yield return new("wreck.cask", cask, "Give the barrel a push", g => { g.Facts["wreck.cask"] = "1"; Games.GetValue(g, _ => new()).T = 0; g.Cue("rub", cask, .7f); }) { Reach = 2.6f };
        if (Since(w) > Rolls + Falls && w.Fact("wreck.shoes") == "" && Far(feet, row) < 3.4f) yield return new("wreck.shoes", row, "Take what lies in the straw", g =>
        {
            g.Facts["wreck.shoes"] = "has"; g.Cue("straw", row, .8f); g.Cue("geta", row, .5f);
            g.Tell(g.Fact("wreck.end") == "home" ? "Two small wooden shoes, painted red. Nobody has ever worn them. He has left without them." : "Two small wooden shoes, painted red. Nobody has ever worn them. They are for somebody who reaches to your belt.", 460);
        }) { Reach = 2.6f };
    }
    /// <summary>What he does when somebody brings them to him.</summary>
    internal static Handle? Gives(ProjectGame w, Vector3 him, Vector3 at) => w.Fact("wreck.shoes") != "has" ? null : new("wreck.gives", at, "Give him the small shoes", g =>
    {
        g.Facts["wreck.shoes"] = "given"; g.Friends++; g.Cue("geta", him + new Vector3(0, .6f, 0), .6f); g.Cue("sigh", him, .7f);
        g.Speak("He holds his hand as high as the table, to show you how tall she is. Then he thinks for a long time, and holds it a little higher.", 620);
    }) { Reach = 3.2f };

    // ---------------------------------------------------------------- shapes

    private static readonly Look Red = new("cedar", new Wear(.10f, .15f) { Uneven = .4f, Tint = new(.62f, .075f, .045f, .85f) }), Pale = new("cedar", new Wear(.05f, .1f) { Uneven = .4f, Tint = new(.80f, .62f, .38f, .6f) });
    private static readonly House Lies = new("wreck-cask", (m, _, _) => Things.Put(m, new(0, 0, -.45f), 0, q => { var one = new Maker { Coarse = q.Coarse }; Stranger.Cask(one); q.Join(one, Matrix4x4.CreateRotationX(MathF.PI / 2)); }), 1);
    private static readonly House Stands = new("wreck-cask-open", (m, _, _) =>
    {
        Stranger.Staves(m, [new(0, .02f), new(.25f, .02f), new(.27f, 0), new(.32f, .22f), new(.345f, .45f), new(.32f, .68f), new(.27f, .90f), new(.245f, .90f), new(.285f, .68f), new(.29f, .55f)]);
        m.Stone(Looks.Straw, new(0, .60f, 0), new(.60f, .15f, .60f), 0, 0, new(.75f, .66f, .42f), 20);
        for (int i = 0; i < 90; i++) { float a = i * 2.39996f, r = .255f * MathF.Sqrt((i + .5f) / 90), turn = a + 1.2f + Maker.Dice(i, 1501); var at = new Vector3(MathF.Cos(a) * r, .675f - .10f * r + .02f * Maker.Dice(i, 1502), MathF.Sin(a) * r); m.Stalk(Looks.Straw, at, at + new Vector3(MathF.Cos(turn) * .13f, .02f + .05f * Maker.Dice(i, 1503), MathF.Sin(turn) * .13f), .011f, new Vector3(1.3f, 1.12f, .70f) * (.7f + .5f * Maker.Dice(i, 1504))); }
    }, 1);
    private static readonly House Lid = new("wreck-lid", (m, _, _) => { m.Turned(Stranger.Beam, default, [new(0, 0), new(.262f, 0), new(.262f, .028f), new(0, .028f)], new(1.2f, 1.1f, 1.0f), 24); m.Box(Stranger.Beam, new(.40f, .02f, .07f), new Vector3(0, .038f, 0), new(1.0f, .9f, .8f)); }, 1);
    /// <summary>Two shoes for a child, each cut from one piece, with a toe that turns up. They look along X.</summary>
    internal static readonly House Shoes = new("wreck-shoes", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) Things.Put(m, new(s * .008f, 0, s * .048f), s * .07f, q =>
        {
            // From the heel to the toe: how wide, how high its back, and how high its sole.
            q.Sheet(Red, (u, v) =>
            {
                float a = v * MathF.Tau, x = -.085f + .185f * u, end = MathF.Pow(1 - MathF.Pow(MathF.Abs(u * 2 - 1), u < .5f ? 7 : 2.3f), .5f), wide = (.031f + .008f * MathF.Sin(u * 4.2f)) * end, up = .010f + .026f * MathF.Pow(MathF.Max(0, u - .62f) / .38f, 2), tall = (.030f + .009f * MathF.Sin(MathF.Max(0, u - .30f) * 3.6f)) * end;
                return new(x, up + tall * (1 + MathF.Sin(a)), MathF.Cos(a) * wide);
            }, 22, 14, Vector3.UnitY, (u, v) => new(u, v), null, (u, v, n) => { float a = v * MathF.Tau; var out_ = new Vector3((u - .5f) * .8f, MathF.Sin(a), MathF.Cos(a)); return Vector3.Dot(n, out_) < 0 ? -n : n; });
            // One looks into it from above, and its edge is bare wood.
            q.Stone(Pale, new(-.030f, .062f, 0), new(.092f, .014f, .050f), 0, 0, null, 18); q.Stone(Looks.Dark, new(-.030f, .066f, 0), new(.076f, .012f, .037f), 0, 0, null, 16); for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5; q.Stone(Pale, new(.052f + .008f * MathF.Cos(a), .083f, .008f * MathF.Sin(a)), new(.009f, .006f, .009f), 0, 0, new(1.3f, 1.3f, 1.2f), 8); }
        });
    }, 1);

    internal static bool Beside_() => Lies.Beside() | Stands.Beside() | Lid.Beside() | Shoes.Beside(); internal static bool Ahead() => Lies.Ahead() | Stands.Ahead() | Lid.Ahead() | Shoes.Ahead();

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        float t = Since(w, canvas.Blend), x = Along(t), hit = t - Rolls; Matrix4x4 Set(Vector3 at) => Matrix4x4.CreateTranslation(at);
        // It lies a little askew until somebody pushes it, and then it runs straight.
        float skew = .35f * (1 - Math.Clamp(t / 24, 0, 1)); Lies.Draw(canvas, Matrix4x4.CreateRotationZ(-(x - From) / Round) * Matrix4x4.CreateRotationY(skew) * Set(Stranger.In(x, Floor + Round, Lane)), moves: t is >= 0 and < Rolls + Rests + 2);
        float rocks = hit is > 0 and < 120 ? .13f * MathF.Exp(-hit * .040f) * MathF.Sin(hit * .26f) : 0; var foot = Matrix4x4.CreateRotationZ(-rocks) * Set(Stranger.In(Row, Floor + .02f, Beside)); bool moves = rocks != 0; Stands.Draw(canvas, foot, moves: moves);
        // The lid jumps off toward the middle of the hold, comes down on its edge, and lies.
        float fly = Math.Clamp(hit / Falls, 0, 1), drop = Easing.Smooth(Math.Clamp((hit - Falls) / 9, 0, 1)); Vector3 on = Stranger.In(Row, Floor + .895f, Beside), down = Stranger.In(Row + .80f, Floor + .012f, Beside - .72f);
        if (hit <= 0) Lid.Draw(canvas, foot with { M42 = foot.M42 + .875f }); else { var at = Mix(on, down, fly) + new Vector3(0, 1.5f * fly * (1 - fly) + .20f * (fly - drop) * MathF.Min(1, fly * 2), 0); Lid.Draw(canvas, Matrix4x4.CreateRotationX(-MathF.Sin(fly * MathF.PI * .5f) * .9f * (1 - drop)) * Matrix4x4.CreateRotationY(fly * 1.9f) * Set(at), moves: hit < Falls + 12); }
        string shoes = w.Fact("wreck.shoes"); if (shoes == "" && hit > 0) Shoes.Draw(canvas, Matrix4x4.CreateRotationZ(.12f) * Matrix4x4.CreateRotationY(2.2f) * Matrix4x4.CreateTranslation(0, .69f, 0) * foot, moves: moves);
        // He has put them on the table, where he can see them. When he goes home, they go with him.
        if (shoes == "given" && w.Fact("wreck.end") != "home") Shoes.Draw(canvas, Matrix4x4.CreateRotationY(-.7f) * Set(Stranger.In(Table.X, Table.Y, Table.Z)));
    }

    /// <summary>"wreck:cask" behind the loose one, "wreck:rolls" just pushed, "wreck:straw" before the open one.</summary>
    internal static (Vector3 At, double Yaw)? Stage(ProjectGame w, string word)
    {
        if (word is not ("cask" or "rolls" or "straw" or "shoes")) return null; if (word is "straw" or "rolls") w.Facts["wreck.cask"] = "1"; if (word == "shoes") { w.Facts["wreck.cask"] = "1"; w.Facts["wreck.shoes"] = "given"; w.Facts["wreck.end"] = "kept"; }
        if (word == "rolls") w.Facts["wreck.push"] = "1"; var (at, to) = word switch { "straw" => (Stranger.In(6.4f, Floor, .3f), Stranger.In(Row, 0, Beside)), "shoes" => (Stranger.In(-9.3f, 5.05f, .9f), Stranger.In(Table.X, 0, Table.Z)), _ => (Stranger.In(.1f, Floor, .55f), Stranger.In(5, 0, Lane)) }; return (at, Math.Atan2(at.X - to.X, at.Z - to.Z));
    }
    /// <summary>A stage begins before the game does, so the push comes with the first ticks.</summary>
    internal static void Staged(ProjectGame w) { if (w.Since > 20 && w.Facts.Remove("wreck.push")) Games.GetValue(w, _ => new()).T = 0; }
}
