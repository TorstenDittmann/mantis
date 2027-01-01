using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// What tells in the hold of the stranger's ship who he is. On the mast are marks for the height of his daughter: four are cut, and those for the years at sea are chalk. Beside it stands the pump, and it still brings
/// up the sea. By day light falls through the hatch on both. Facts: "hold.pump" says that it has been worked, and that what came up swims in the tub.
/// </summary>
internal static class ShipsBelow
{
    private const float Floor = Stranger.Hold, Beat = 62, Strokes = 4, Runs = Beat * Strokes + 60, MastX = .99f, Round = .385f;
    private static readonly Vector3 Pump = new(-.50f, Floor, -1.15f), Tub = new(.24f, Floor, -1.52f), Lamp = new(-.50f, 2.28f, -1.02f);
    /// <summary>Its handle points at the free floor beside the mast.</summary>
    private const float Turn = 2.16f;
    /// <summary>The side of the mast that one sees when one climbs in.</summary>
    private const float Faces = -.62f;
    private static readonly float[] Cuts = [.72f, .85f, .96f, 1.05f], Chalks = [1.14f, 1.21f, 1.27f, 1.36f];
    private sealed class Now { public int T = -1; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Vector3 On(Vector3 p) => Stranger.In(p.X, p.Y, p.Z);

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.T < 0) return; n.T++; Vector3 at = On(Pump + new Vector3(0, .9f, 0)), tub = On(Tub + new Vector3(0, .2f, 0)); int k = n.T / (int)Beat, t = n.T % (int)Beat;
        if (k < Strokes) { if (t == 1) w.Cue("pump-stroke", at, .8f); if (t == 24 && k > 0) w.Cue("pour", tub, .5f + .15f * k); }
        if (n.T == 3 * (int)Beat + 40) { w.Cue("splash", tub, .35f); if (w.Fact("hold.pump") == "") w.Tell("Salt water, and a small silver fish that has come all this way.", 320); w.Facts["hold.pump"] = "1"; }
        if (n.T > Runs) n.T = -1;
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Hunter.Feet.Y > On(new(0, Stranger.Tween - .3f, 0)).Y) yield break; Vector3 grip = On(Pump + new Vector3(.33f, 1.10f, .50f)), cut = On(new(MastX + Round * Cos(Faces), Floor + 1.06f, Round * Sin(Faces)));
        if (Far(w.Hunter.Feet, grip) < 3.4f && !(Games.TryGetValue(w, out var n) && n.T >= 0)) yield return new("wreck.pump", grip, "Work the pump", g => Games.GetValue(g, _ => new()).T = 0) { Reach = 2.5f };
        if (Far(w.Hunter.Feet, cut) < 3.4f) yield return new("wreck.cuts", cut, "Look at the marks on the mast", g => { g.Cue("rub", cut, .3f); g.Tell(g.Fact("wreck.shoes") == "given" ? "The four lowest are cut with a knife. The rest is chalk, and the last of it is fresh." : "Four are cut with a knife. The three above them are chalk. He has guessed.", 330); }) { Reach = 2.4f };
    }
    private static float Far(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));
    /// <summary>"below" before the mast, "below:90" so many ticks after the pump was taken, and "below:tub" later on.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1) { if (int.TryParse(words[1], out int t)) Games.GetValue(w, _ => new()).T = t; else w.Facts["hold.pump"] = "1"; } var at = On(new(2.1f, Floor, -2.0f)); var to = On(new(.15f, 0, -.9f)) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Paint = new("cedar", new Wear(.2f, .15f) { Uneven = .6f, Tint = new(1, 1, 1, .9f) }), Wet = new("ash", default) { Plain = new(new(.34f, .48f, .50f, 1), 0, .12f) }, Silver = new("ash", default) { Plain = new(new(.80f, .86f, .88f, 1), .35f, .22f) };
    private static readonly Vector3 Fresh = new(.95f, .66f, .34f), White = new(1.5f, 1.5f, 1.42f), Deep = new(.10f, .055f, .035f);
    private static void Mark(Maker m, float high, int years, bool cut)
    {
        // A cut goes round a third of the mast, and its years stand beside it as short strokes.
        void Band(float a0, float a1, float y, float tall, Vector3 tint, float lift) => m.Sheet(Paint, (u, v) => { float a = Faces + float.Lerp(a0, a1, u), t = tall * (.55f + .45f * Sin(PI * Math.Clamp(u * 1.1f, 0, 1))); return new(MastX + (Round + lift) * Cos(a), Floor + y + (v - .5f) * t + .006f * Sin(u * 5 + high * 30), (Round + lift) * Sin(a)); }, 14, 1, new(Cos(Faces), 0, Sin(Faces)), (u, v) => new(u, v), (_, v) => new(tint * (cut && v < .5f ? .55f : 1), 1));
        if (cut) Band(-.48f, .34f, high - .016f, .030f, Deep, .004f); Band(-.48f, .34f, high, cut ? .036f : .026f, cut ? Fresh : White, .006f);
        for (int i = 0; i < years; i++) Band(.44f + i * .072f, .470f + i * .072f, high + .004f, .050f, cut ? Fresh : White, .006f);
    }
    private static readonly House Marks = new("wreck-marks", (m, _, _) => { for (int i = 0; i < 4; i++) Mark(m, Cuts[i], i + 1, true); for (int i = 0; i < 3; i++) Mark(m, Chalks[i], i + 5, false); }, 2) { Casts = 0 };
    private static readonly House Last = new("wreck-marks-last", (m, _, _) => Mark(m, Chalks[3], 8, false), 2) { Casts = 0 };
    private static readonly House Stands = new("wreck-pump", (m, _, _) =>
    {
        // A bored trunk with eight sides, held by iron, which leans a little as the whole ship does.
        m.Turned(Stranger.Beam, default, [new(.20f, 0), new(.20f, .10f), new(.155f, .13f), new(.135f, .92f), new(.165f, .96f), new(.165f, 1.03f), new(.09f, 1.03f), new(.09f, .92f)], new(1.25f, 1.05f, .85f), 8);
        foreach (float y in (float[])[.24f, .56f, .84f]) m.Turned(Looks.Iron, new(0, y, 0), [new(.13f, 0), new(.166f, 0), new(.166f, .045f), new(.13f, .045f)], null, 8);
        Things.Put(m, default, Turn, q => { foreach (int s in (int[])[-1, 1]) q.Timber(Stranger.Beam, new(-.05f, .92f, s * .085f), new(-.07f, 1.30f, s * .075f), .085f, .035f, Vector3.UnitX, new(1.1f, .95f, .8f), .003f, default, .008f); q.Tube(Looks.Iron, [new(-.07f, 1.24f, -.11f), new(-.07f, 1.24f, .11f)], _ => .014f, null, 8, null, 0, true); });
        var way = Vector3.Normalize(Tub - Pump); m.Tube(Stranger.Beam, [way * .10f + new Vector3(0, .70f, 0), way * .34f + new Vector3(0, .69f, 0), way * .56f + new Vector3(0, .64f, 0)], _ => .058f, new(1.1f, .95f, .78f), 8, null, 0, true); m.Lash(Looks.Iron, way * .52f + new Vector3(0, .65f, 0), way, .060f, .007f, 2, false); m.Stone(Looks.Dark, way * .562f + new Vector3(0, .64f, 0), new(.06f, .09f, .06f), 0, 0, null, 10);
    }, 1);
    /// <summary>The handle, from its pin. It is long on the side of whoever works it, and worn pale where the hands were.</summary>
    private static readonly House Arm = new("wreck-pump-arm", (m, _, _) => { m.Timber(Stranger.Beam, new(.17f, 0, 0), new(-.52f, .05f, 0), .070f, .050f, Vector3.UnitY, new(1.1f, .95f, .8f), .003f, default, .010f); m.Tube(Paint, [new(-.50f, .05f, 0), new(-.60f, .055f, 0), new(-.82f, .05f, 0)], t => .024f + .006f * Sin(t * PI), Fresh * .9f, 9, null, 0, true); m.Tube(Looks.Iron, [new(.13f, 0, 0), new(.09f, -.22f, 0), new(.07f, -.50f, 0)], _ => .010f, null, 6); }, 1) { Casts = 0b0011 };
    private static readonly House Basin = new("wreck-pump-tub", (m, _, _) => Things.Tub(m, .30f, .30f, false, .72f), 1);
    private static readonly House Stream = new("wreck-pump-stream", (m, _, _) => { var way = Vector3.Normalize(Tub - Pump); m.Tube(Wet, [default, way * .07f + new Vector3(0, -.06f, 0), way * .13f + new Vector3(0, -.20f, 0), way * .16f + new Vector3(0, -.43f, 0)], t => .034f - .012f * t, null, 8); }, .5f) { Casts = 0 };
    private static readonly House Fish = new("wreck-pump-fish", (m, _, _) =>
    {
        m.Sheet(Silver, (u, v) => { float a = v * Tau, body = Pow(Sin(PI * Pow(u, .72f)), .8f); return new((.5f - u) * .17f, .026f * body * Sin(a), .013f * body * Cos(a)); }, 18, 10, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(new(.20f, .30f, .36f), Vector3.One, .5f - .5f * Sin(v * Tau)), 1), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Sin(a), Cos(a))) < 0 ? -n : n; });
        m.Sheet(Silver, (u, v) => new(-.072f - .040f * u, (v - .5f) * .055f * (.2f + u), 0), 3, 2, Vector3.UnitZ, (u, v) => new(u, v)); m.Sheet(Silver, (u, v) => new(-.072f - .040f * u, (v - .5f) * .055f * (.2f + u), 0), 3, 2, -Vector3.UnitZ, (u, v) => new(u, v));
    }, .2f) { Casts = 0 };
    private static readonly House[] All = [Marks, Last, Stands, Arm, Basin, Stream, Fish];
    internal static IEnumerable<Action> Parts() { foreach (var one in All) yield return () => { while (one.Ahead()) { } }; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float far = Vector3.Distance(canvas.Eye, On(new(1, Floor + 1, 0))); if (far > 34) return; Matrix4x4 Set(Vector3 at) => Matrix4x4.CreateTranslation(On(at)); bool keeps = w.Fact("wreck.end") != "home";
        Marks.Draw(canvas, Set(default)); if (w.Fact("wreck.shoes") == "given") Last.Draw(canvas, Set(default)); Stands.Draw(canvas, Set(Pump)); Basin.Draw(canvas, Set(Tub));
        float t = Games.TryGetValue(w, out var n) && n.T >= 0 ? n.T + canvas.Blend : -1, k = Math.Clamp(t / Beat, 0, Strokes), part = k - Floor_(k); bool works = t >= 0 && k < Strokes;
        // Down goes fast and hard, and up slowly.
        float down = !works ? 0 : part < .42f ? Easing.Smooth(part / .42f) : 1 - Easing.Smooth((part - .42f) / .58f); Arm.Draw(canvas, Matrix4x4.CreateRotationZ(-.42f + .78f * down) * Matrix4x4.CreateTranslation(-.07f, 1.24f, 0) * Matrix4x4.CreateRotationY(Turn) * Set(Pump), moves: works);
        float runs = t < Beat ? 0 : Homestead.Smooth(0, .25f, part) * (1 - Homestead.Smooth(.62f, .98f, part)); if (!works) runs = 0; if (runs > .03f) { var way = Vector3.Normalize(Tub - Pump); float wide = .35f + .65f * runs; Stream.Draw(canvas, Matrix4x4.CreateScale(wide, 1, wide) * Set(Pump + way * .56f + new Vector3(0, .635f, 0)), RenderPass.Color, moves: true); }
        if (w.Fact("hold.pump") != "" && far < 14) { float a = canvas.Time * .55f + .5f * Sin(canvas.Time * .7f); Fish.Draw(canvas, Matrix4x4.CreateRotationY(-a - PI / 2 + .16f * Sin(canvas.Time * 9)) * Set(Tub + new Vector3(.155f * Cos(a), .222f, .155f * Sin(a))), RenderPass.Color, moves: true); }
        if (far > 26) return; float near = 1 - Homestead.Smooth(18, 26, far), eyes = Homestead.Glow(canvas), day = Homestead.Smooth(5.6f, 7.4f, w.Hour) * (1 - Homestead.Smooth(17.4f, 19.2f, w.Hour)); Vector3 from = new(7.2f, 4.95f, .5f), to = new(2.0f, Floor, -.5f);
        // One clear light through the hatch. By night it is the moon.
        canvas.Lights.Add(LocalLight.Spot(On(from), Vector3.Lerp(new(.38f, .56f, 1), new(1, .93f, .78f), day) * (Shaft * eyes * near * (.16f + .84f * day)), 13, Vector3.Normalize(to - from), .30f, .62f, true) with { Scatter = 4, Falloff = .8f, Specular = .2f });
        // What the bright floor gives back to the mast.
        canvas.Lights.Add(LocalLight.Point(On(new(2.25f, Floor + .55f, -.95f)), Vector3.Lerp(new(.38f, .56f, 1), new(1, .76f, .46f), day) * (.040f * Shaft * eyes * near * (.16f + .84f * day)), 4.2f, false) with { Scatter = .05f, Falloff = 1.1f, Specular = 0 });
        if (keeps) { Finds.Lantern(canvas, On(Lamp), .30f); canvas.Lights.Add(LocalLight.Point(On(Lamp) + new Vector3(.25f, -.10f, -.15f), new Vector3(1, .56f, .24f) * (1 + .05f * Sin(canvas.Time * 7.1f)) * (1.1f + 1.2f * day) * near, 5, false) with { Scatter = .08f, Falloff = 1.2f }); }
    }
    private static float Floor_(float x) => MathF.Floor(x);
    private const float Shaft = 62f;
}
