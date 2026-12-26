using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// An old hunter who sat down under a broken fir, off the road over the pass, with a paper on his knees and one stroke missing. The dog does not go near. His own prints lead to him, and beside them others, narrow and bare, that lead to him and not
/// away. Brush off the snow, hold his hand until it lets go, and finish the sign, or finish another one: with the stroke at the top it says for ever, with the one at its side it says ice.
/// Facts: "kihachi" is hat when the snow is off, open when his hand has let go. "kihachi.seen" when one has read his name. "astray.paper" is ice, ever or left. "water.hunter" is for the woman in Yunomori.
/// </summary>
internal sealed class Kihachi
{
    private static readonly ConditionalWeakTable<ProjectGame, Kihachi> Games = [];
    public static Kihachi Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private const float Warms = 420;
    private bool _laid; private float _warm; private int _rubs; private int _gone; private bool _knelt;
    /// <summary>How far his hand has thawed, from 0 to 1.</summary>
    public float Warm => _warm / Warms;

    public static Vector3 Feet => Ground.On(Astray.Paper.To);
    /// <summary>He looks back the way he came.</summary>
    private static Vector3 Ahead => Unit(Scale(Astray.On(Astray.Paper, Astray.Paper.Length - 2), -1) + Scale(Right(Astray.On(Astray.Paper, Astray.Paper.Length - 2)), .35f));
    private static Matrix4x4 His => Matrix4x4.CreateRotationY(MathF.Atan2(Ahead.X, Ahead.Z)) * Matrix4x4.CreateTranslation(Feet);
    private static Vector3 On(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), His);
    private static readonly Vector3 Sheet_ = new(.02f, .315f, .43f), Hat_ = new(.52f, .06f, .52f);

    /// <summary>What lies in the snow before one sees him. His steps become shorter. Hers do not: bare, narrow, straight on, and the last pair stands before his knees.</summary>
    private static void Trail(ProjectGame w)
    {
        var l = Astray.Paper; var snow = Snowed.Of(w); float all = l.Length, side; int k = 0;
        for (float s = MathF.Max(1, all - 74); s < all - 1.1f; s += .34f + .34f * MathF.Min(1, (all - s) / 40), k++) { var on = Astray.On(l, s); side = -.5f + .22f * SinCos(s * .7).Sin * MathF.Min(1, 20 / (all - s + 4)); snow.Foot(w, Astray.Point(l, s) + Scale(Right(on), side), on, k % 2 == 0); }
        for (float s = all - 46; s < all - 1.3f; s += .58f, k++) { var on = Astray.On(l, s); snow.Foot(w, Astray.Point(l, s) + Scale(Right(on), .62f * MathF.Min(1, (all - s - 1) / 8)), on, k % 2 == 0, .72f); }
        var before = On(0, 0, 1.12f); foreach (bool left in (bool[])[true, false]) snow.Foot(w, before, Scale(Ahead, -1), left, .72f);
    }

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); var h = w.Hunter; float far = Far(h.Feet, Feet); if (far > 250) n._laid = false; else if (!n._laid && far < 160) { n._laid = true; Trail(w); }
        // Thirty steps on somebody lays a bar before a door, behind you. There is no door.
        if (n._gone == 1 && far is > 25 and < 60 && w.VoiceTicks <= 0) { n._gone = 2; w.Cue("bar-behind", h.Feet - Scale(h.Ahead, 5) + new Vector3(0, 1.1f, 0), 1); w.Facts["kihachi.bar"] = "1"; }
        if (far < 2.4f && !n._knelt && h.Crouched) { n._knelt = true; w.Tell("He sat down while he could still write.", 240); }
        if (n._warm <= 0 || w.Fact("kihachi") != "hat") return;
        // Hands thaw slowly, and only from hands. Whoever gets up begins again, though not from nothing.
        if (far > 1.9f || Far(h.Feet, h.FeetBefore) > .012f || w.Rival != null) { n._warm = MathF.Max(0, n._warm - 6); return; }
        n._warm += h.Lamp is { Lit: true, Yours: true } ? 1.5f : 1; if ((int)n._warm % 130 < 2) w.Cue("cloth", On(0, .4f, .3f), .25f); if (n._warm < Warms) return;
        w.Facts["kihachi"] = "open"; w.Cue("ice", On(0, .4f, .3f), .35f); w.Cue("paper", On(0, .4f, .3f), .6f);
    }

    private static void Ends(ProjectGame w, string how)
    {
        w.Facts["astray.paper"] = how; Of(w)._gone = 1; w.Cue("brush", Vector3.Transform(Sheet_, His), .7f);
        if (how == "ice") { w.Facts["water.hunter"] = "1"; Tale.Heard.Tell(w, "yunomori", "The last sign on his paper was the one for ice."); }
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; if (Far(h.Feet, Feet) > 3.6f) yield break; var n = Of(w); string now = w.Fact("kihachi");
        if (now == "") { yield return new("kihachi.snow", On(0, .76f, .24f), n._rubs == 0 ? "Brush off the snow" : "Brush off the rest", g => { g.Cue("cloth", On(0, .75f, .24f), .6f); if (++n._rubs >= 3) g.Facts["kihachi"] = "hat"; }) { Reach = 2.5f }; yield break; }
        if (w.Fact("kihachi.seen") == "") yield return new("kihachi.hat", On(Hat_.X, Hat_.Y + .12f, Hat_.Z), "Look into his hat", g => { g.Facts["kihachi.seen"] = "1"; g.Cue("straw", On(Hat_.X, .1f, Hat_.Z), .5f); g.Tell("Inside, in ink that has run: Kihachi.", 240); }) { Reach = 2.5f };
        if (now == "hat" && n._warm <= 0) yield return new("kihachi.hand", On(.06f, .42f, .30f), "Hold his hand", g => { n._warm = 1; g.Cue("cloth", On(0, .4f, .3f), .4f); }) { Reach = 2.3f };
        if (now != "open" || Astray.Done(w, "paper")) yield break;
        // Two places are free beside the sign, and both make one.
        yield return new("kihachi.side", Vector3.Transform(Sheet_ + new Vector3(.050f, .045f, -.02f), His), "Add the stroke at the side", g => { Ends(g, "ice"); g.Tell("Ice.", 200); }) { Reach = 2.2f };
        yield return new("kihachi.top", Vector3.Transform(Sheet_ + new Vector3(0, .088f, -.085f), His), "Add the stroke at the top", g => { Ends(g, "ever"); g.Tell("For ever.", 200); }) { Reach = 2.2f };
        yield return new("kihachi.leave", Vector3.Transform(Sheet_ + new Vector3(-.09f, .01f, .10f), His), "Close his hand over it", g => { Ends(g, "left"); g.Cue("cloth", On(0, .4f, .3f), .5f); }) { Reach = 2.2f };
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 4301 + row);
    private static readonly Look Ink = new("lacquer", default) { Plain = new(new(.016f, .015f, .016f, 1), 0, .7f) }, Drift = new("clay", default) { Plain = new(new(.80f, .84f, .91f, 1), 0, .8f) }, Bark = new("cedar", new Wear(.5f, .1f, .15f) { Uneven = 1, Relief = 1.6f, Tint = new(.46f, .40f, .35f, 1) });
    private static float High(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - Feet.Y; }
    private static readonly House Snag = new("kihachi-snag", (m, fine, _) =>
    {
        // A fir that a storm broke at the height of a man. The splinters are grey, and the roots hold a stone.
        m.Log(Bark, new(.05f, -.4f, -.62f), new(-.05f, 1.92f, -.74f), .335f, .275f, new(.03f, 0, .01f), new(.62f, .56f, .50f), .10f, 22);
        for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = .245f * MathF.Sqrt((i + .5f) / 26); var foot = new Vector3(-.05f + MathF.Cos(a) * r, 1.84f, -.74f + MathF.Sin(a) * r); m.Log(Looks.Damp, foot, foot + new Vector3(.05f * (Dice(i, 1) - .5f), .10f + .42f * Dice(i, 2) * Dice(i, 3), .05f * (Dice(i, 4) - .5f)), .034f, .006f, default, new(1.0f, .86f, .66f), .1f, 6); }
        for (int i = 0; i < 6; i++) { float a = .4f + i * 1.05f; var from = new Vector3(.05f + MathF.Cos(a) * .24f, .22f, -.62f + MathF.Sin(a) * .24f); float x = .05f + MathF.Cos(a) * .85f, z = -.62f + MathF.Sin(a) * .85f; if (z > -.15f) continue; m.Tube(Bark, [from, Vector3.Lerp(from, new(x, High(x, z), z), .5f) + new Vector3(0, .02f, 0), new(x, High(x, z) - .08f, z)], t => .085f * (1 - .7f * t), new(.55f, .50f, .45f), 9, null, i, true); }
        for (int i = 0; i < 5; i++) { float a = 1.2f + i * 1.7f, y = .9f + .2f * i; Vector3 from = new(MathF.Cos(a) * .27f, y, -.70f + MathF.Sin(a) * .27f), to = from + new Vector3(MathF.Cos(a) * (.18f + .3f * Dice(i, 5)), .03f, MathF.Sin(a) * .3f); m.Log(Looks.Damp, from, to, .022f, .010f, default, new(.6f, .54f, .48f), .1f, 7); }
        // His sword leans at the wood, with ice on its cord, and his bundle lies beside it.
        m.Tube(Looks.Black, [new(-.40f, High(-.40f, -.30f), -.30f), new(-.41f, .46f, -.39f), new(-.39f, .90f, -.46f)], _ => .0155f, null, 9, null, 0, true); fine.Tube(Looks.Hemp, [new(-.39f, .90f, -.46f), new(-.375f, 1.14f, -.50f)], _ => .0150f, new(.30f, .28f, .32f), 9, null, 0, true); fine.Lash(Looks.Hemp, new(-.383f, 1.02f, -.48f), new(.05f, 1, -.17f), .015f, .0035f, 6);
        Things.Put(m, new(.52f, High(.52f, -.25f) - .01f, -.25f), .5f, q => Things.Basket(q, .17f, .26f));
        // Around him it lies as high as his hips, and higher on the side from which the wind came. It is the same snow as that of the land, so that nobody sees where it ends.
        m.Sheet(Drift, (u, v) => { float a = u * MathF.Tau, r = .30f + v * (.85f + .30f * Maker.Wave(MathF.Cos(a) * 1.7f, MathF.Sin(a) * 1.7f, 78) + .05f * Maker.Wave(MathF.Cos(a) * 5, MathF.Sin(a) * 5, 79)), x = MathF.Cos(a) * r, z = MathF.Sin(a) * r * .95f - .06f, front = MathF.Max(0, MathF.Sin(a)), high = (.24f - .15f * front + .10f * MathF.Max(0, MathF.Cos(a))) * MathF.Pow(1 - v, 1.35f) * (1 + .18f * Maker.Wave(x * 2, z * 2, 77)); return new(x, High(x, z) + high - .05f * v * v, z); }, 96, 20, Vector3.UnitY, (u, v) => new(u * 5, v));
    }, 2.4f) { Joined = 30 };
    private static readonly House Straw = new("kihachi-hat", (m, fine, _) => { Things.Put(m, default, 0, Things.Hat); }, .4f);
    private static readonly House Page = new("kihachi-paper", (m, fine, _) =>
    {
        // One sheet, folded in four before, with three signs above that the wet has taken, and the last one below: water, as anybody would read it.
        m.Sheet(Looks.Paper, (u, v) => new((u - .5f) * .19f, .0025f * MathF.Abs(MathF.Sin(u * MathF.PI)) - .006f * MathF.Exp(-MathF.Pow((v - .5f) / .03f, 2)) + .010f * MathF.Pow(MathF.Abs(u - .5f) * 2, 3), (v - .5f) * .27f), 24, 24, Vector3.UnitY, (u, v) => new(u * .2f, v * .3f), (u, v) => new(new Vector3(1.0f, .95f, .85f) * (.86f + .14f * MathF.Sin(u * 9 + v * 5)), 1), (_, _, n) => Snow.Aside(n));
        for (int i = 0; i < 9; i++) { float z = -.105f + .012f * i, x = .012f * MathF.Sin(i * 2.1f); Stroke(m, .0014f + .0010f * Dice(i, 7), new(x - .012f - .012f * Dice(i, 6), 0, z), new(x + .014f * Dice(i, 8), 0, z + .004f)); }
        // 水: the long one with its hook, two on the left in one go, two on the right.
        Stroke(m, .0042f, new(0, 0, .000f), new(.001f, 0, .045f), new(0, 0, .088f), new(-.012f, 0, .080f)); Stroke(m, .0034f, new(-.040f, 0, .028f), new(-.016f, 0, .025f), new(-.024f, 0, .050f), new(-.048f, 0, .073f)); Stroke(m, .0032f, new(.040f, 0, .016f), new(.026f, 0, .030f), new(.008f, 0, .040f)); Stroke(m, .0042f, new(.006f, 0, .040f), new(.024f, 0, .060f), new(.050f, 0, .074f));
    }, .3f), Side = new("kihachi-ice", (m, _, _) => Stroke(m, .0044f, new(-.034f, 0, .004f), new(-.026f, 0, .010f), new(-.021f, 0, .017f)), .2f), Top = new("kihachi-ever", (m, _, _) => Stroke(m, .0044f, new(-.008f, 0, -.022f), new(.001f, 0, -.016f), new(.007f, 0, -.008f)), .2f);
    private static void Stroke(Maker m, float wide, params Vector3[] way) { var path = Curve.Through(way); m.Sheet(Ink, (u, v) => { var p = path.At(u * path.Length); var on = Vector3.Normalize(path.At(MathF.Min(path.Length, u * path.Length + .001f)).Position - path.At(MathF.Max(0, u * path.Length - .001f)).Position); float w = wide * (.55f + .65f * MathF.Sin(MathF.PI * MathF.Pow(u, .7f)) + .25f * (1 - u)); return p.Position + new Vector3(-on.Z, 0, on.X) * ((v - .5f) * 2 * w) + new Vector3(0, .0042f + .010f * MathF.Pow(MathF.Abs(p.Position.X) / .095f, 3) - .006f * MathF.Exp(-MathF.Pow(p.Position.Z / .008f, 2)), 0); }, 22, 3, Vector3.UnitY, (u, v) => new(u, v), null, (_, _, n) => Snow.Aside(n)); }

    /// <summary>The snow of some days: on his head and shoulders, on his knees, and a drift against his back. What was brushed off is gone.</summary>
    private static Mesh Lies(bool brushed)
    {
        var s = new Snow(); if (!brushed)
        {
            s.Cap(new(0, .815f, .375f), .222f, .115f, 3); foreach (int k in (int[])[-1, 1]) s.Cap(new(k * .165f, .475f, .06f), .135f, .085f, 5 + k, .17f); s.Cap(new(0, .275f, .40f), .23f, .10f, 9, .24f);
        }
        s.Cap(new(-.05f, 1.93f, -.74f), .25f, .17f, 12); return s.Done();
    }
    private static readonly Lazy<Mesh> Deep = new(() => Lies(false)), Less = new(() => Lies(true));
    private const string Who = "mosuke/kihachi";

    public static IEnumerable<Action> Parts() { yield return () => { while (Snag.Ahead()) { } }; yield return () => { while (Straw.Ahead()) { } while (Page.Ahead()) { } while (Side.Ahead()) { } while (Top.Ahead()) { } }; yield return () => { _ = Deep.Value; _ = Less.Value; }; foreach (var piece in People.Ahead((Who, Likeness.Kind.Out, true))) yield return piece; }
    
    public static IEnumerable<Pillar> Solids() => [new(On(0, 0, -.66f), .36f, 2, Pillar.Post), new(Feet, .30f, .9f, Pillar.Post)];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Feet + new Vector3(0, .8f, 0), 2.2f, 120)) return; var his = His; string now = w.Fact("kihachi"), end = w.Fact("astray.paper"); Snag.Draw(canvas, his); canvas.Scene.Batches.Add(new((now == "" ? Deep : Less).Value, [new(his, Vector4.One)]) { Id = "kihachi-snow", Passes = RenderPass.Both });
        People.Draw(canvas, new(Who, Feet, Ahead, null, true, Bow: -.62f, Still: 1, Asleep: true, Holds: true)); if (Vector3.Distance(canvas.Eye, Feet) > 40) return;
        if (now == "") Straw.Draw(canvas, Matrix4x4.CreateScale(1.05f) * Matrix4x4.CreateRotationX(-MathF.PI / 2 + .20f) * Matrix4x4.CreateTranslation(0, .755f, .375f) * his); else Straw.Draw(canvas, Matrix4x4.CreateScale(1.05f) * Matrix4x4.CreateRotationX(MathF.PI / 2 - .22f) * Matrix4x4.CreateTranslation(Hat_ + new Vector3(0, High(Hat_.X, Hat_.Z) + .24f, 0)) * his);
        if (now == "" || end == "left") return; var page = (now == "open" ? Matrix4x4.CreateRotationX(.52f) * Matrix4x4.CreateTranslation(Sheet_) : Matrix4x4.CreateScale(.36f, 1, 1) * Matrix4x4.CreateRotationX(.52f) * Matrix4x4.CreateTranslation(Sheet_ - new Vector3(0, .01f, 0))) * his;
        Page.Draw(canvas, page); if (end == "ice") Side.Draw(canvas, page); if (end == "ever") Top.Draw(canvas, page);
    }
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("hat")) w.Facts["kihachi"] = "hat"; if (words.Contains("open")) w.Facts["kihachi"] = "open"; if (words.Contains("done")) { w.Facts["kihachi"] = "open"; w.Facts["astray.paper"] = "ice"; }
        if (words.Contains("before")) { w.Facts["seen.ridge"] = "1"; Astray.Eager = true; return (On(0, 0, 1.5f), Math.Atan2(Ahead.X, Ahead.Z)); } return Astray.Stage(w, Astray.Paper, words);
    }
}
