using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// Whoever waits in the cave until the sea is full has company: an arm comes up beside the boat, in the hunter's own sleeve, and holds out a shell.
/// One can take it, point at one of the seven stars that close, or at the eighth that has a gap. Only a closed star keeps it out. Whoever does nothing sees it go down again.
/// Facts: "cave.twin" is "star" when it was kept out, "gap" or "took" when it had its way, "cave.shell" when Isa has seen the shell, "cave.whole" when the eighth star is closed.
/// </summary>
internal sealed partial class Cave
{
    private const int Opens_ = 40, Up = 230, Leaves = 2700; private int _comes, _answered, _goes, _side = 1; private string _answer = ""; private bool _visited; private string _says = "";
    /// <summary>Whether it is there and waits for an answer.</summary>
    public bool Asks => _comes > Up && _answer == "";
    internal Vector3 Beside => new(.94f * _side, .62f, -1.0f);

    private bool Comes(ProjectGame w, Mine boat)
    {
        if (_visited || w.Fact("cave.twin") == "star") return false; w.Hour = w.Hour is > 9 and < 17 ? 12.4f : 1.2f; (_comes, _answer, _answered, _goes, _visited) = (1, "", 0, 0, true);
        // It comes on the side where the hole in the rock is.
        var way = boat.To(Vector3.UnitX) - boat.To(default); var light = On(Hall.X - 8, 0, Hall.Z + 6) - boat.To(default); _side = Dot(way, light) > 0 ? 1 : -1; return true;
    }
    private void Visit(ProjectGame w, Mine boat)
    {
        var h = w.Hunter; h.Seated = true; h.Low = Mix(h.Low, .64f, .06f); int t = _comes++; var at = boat.To(Beside);
        if (t == 2) { var to = at - h.Eyes; h.Yaw = h.YawBefore = Math.Atan2(-to.X, -to.Z); h.Pitch = h.PitchBefore = -.14; }
        if (t == 70) w.Cue("drip", at, .5f); if (t == 118) w.Cue("wade", at, .45f); if (t == Up) w.Speak("It has your sleeve on.", 300); if (t > Up && t % 260 == 0 && _answer == "") w.Cue("drip", at, .4f);
        if (t == Up + 10 && _says != "") (_answer, _says) = (_says, ""); if (_answer == "" && t >= Leaves) _answer = "waits"; if (_answer == "") return; int s = _answered++;
        switch (_answer)
        {
            case "waits": if (s == 20) { w.Speak("It takes the shell down again.", 300); w.Cue("wade", at, .35f); } if (s > 330) Ends(w); break;
            case "star":
                if (s == 60) w.Speak("Its finger goes along the thread, five points, and is back where it began.", 420); if (s == 330) { w.Cue("cup", boat.To(new(.35f * _side, .2f, -1.1f)), .5f); w.Speak("It lets go of the shell.", 260); } if (s == 390) w.Cue("wade", at, .4f);
                if (s == 330) w.Facts["cave.twin"] = "star"; if (s > 640) Ends(w); break;
            default:
                int grips = _answer == "gap" ? 300 : 24; if (_answer == "gap" && s == 60) w.Speak("Its finger goes along the thread, and through the gap.", 380);
                if (s == grips) { w.Cue("flesh", at, .5f); w.Cue("wade", at, .7f); } if (s == grips + 34) { w.Cue("splash", at, .8f); h.Health = MathF.Max(20, h.Health - 45); w.Facts["cave.twin"] = _answer; } if (s > grips + 60) Ends(w); break;
        }
    }
    private void Ends(ProjectGame w) { _goes = _answer is "star" or "waits" ? 0 : 1; _comes = 0; }
    private void Wakes(ProjectGame w) { _visited = false; if (_goes == 0) return; _goes = 0; w.Speak("The shell is shut and weighs nothing. Your arm is wet to the shoulder.", 460); }
    private float Shut(float blend)
    {
        float t = _comes - 1 + blend, s = _answered - 1 + blend, open = 1 - Easing.Smooth(Math.Clamp((t - Opens_) / 90, 0, 1)); if (_answer == "") return open; float from = _answer switch { "waits" => 250, "star" => 540, "gap" => 312, _ => 36 }, takes = _answer is "waits" or "star" ? 75 : 20;
        return MathF.Max(open, Easing.Smooth(Math.Clamp((s - from) / takes, 0, 1)));
    }

    private static IEnumerable<Handle> Answers(ProjectGame w, Cave n, Mine boat)
    {
        if (!n.Asks) yield break; void Says(ProjectGame g, string what) { var c = Of(g); if (c.Asks) (c._answer, c._answered) = (what, 0); }
        yield return new("twin.take", boat.To(n.Beside + new Vector3(0, .12f, 0)), "Take the shell", g => Says(g, "took")) { Reach = 4 };
        if (w.Fact("cave.cloths") != "") yield return new("twin.star", boat.To(n.Beside + new Vector3(0, .60f, .75f)), "Point at one of the seven stars", g => Says(g, "star")) { Reach = 4 };
        if (w.Fact("cave.open") != "") yield return new("twin.gap", boat.To(n.Beside + new Vector3(0, .60f, -.75f)), "Point at the eighth star", g => Says(g, "gap")) { Reach = 4 };
    }
    private static IEnumerable<Handle> Shells(ProjectGame w)
    {
        if (w.Fact("cave.twin") == "" || w.Fact("cave.shell") == w.Fact("cave.twin") || w.Running != null || Neighbours.Of(w)["isa"] is not { Settled: true } isa || Far(isa.Feet, w.Hunter.Feet) > 5) yield break;
        yield return new("cave.shell", isa.Feet + new Vector3(0, .8f, 0), "Show Isa the shell", g =>
        {
            g.Facts["cave.shell"] = g.Fact("cave.twin"); if (g.Fact("cave.twin") == "star") { g.Friends++; g.Speak("“It is full,” says Isa, and shuts it again with her thumb. “Then she has read the star. Close the eighth for me, the needle is still in it.”", 620); } else g.Speak("“Put it down,” says Isa, from behind the table. “And now tell me what I gave you to eat on the first evening.”", 560);
        }) { Reach = 3 };
    }
    private static IEnumerable<Handle> Stitches(ProjectGame w)
    {
        if (w.Fact("cave.shell") == "star" && w.Fact("cave.whole") == "") yield return new("cave.stitch", On(Shelf.X + 1.75f, Shelf.Y + 1.2f, Shelf.Z), "Make the last stitch", g => { g.Facts["cave.whole"] = "1"; g.Friends++; g.Cue("cloth", On(Shelf.X + 1.75f, Shelf.Y + 1.2f, Shelf.Z), .5f); g.Speak("The thread is just long enough.", 340); }) { Reach = 9 };
    }

    // ---------------------------------------------------------------- the picture

    private readonly Limbs _arm = new() { Own = "twin-" }; private static readonly float[] Spread = Curls.Of("open"), Holds = [.30f, .05f, .12f, .10f, .22f, .30f, .12f, .26f, .32f, .14f, .28f, .34f, .18f, .32f, .38f, .22f, .75f], Points = [.90f, .10f, .40f, .06f, .04f, .06f, .04f, 1.05f, 1.25f, .66f, 1.12f, 1.30f, .70f, 1.18f, 1.30f, .72f, .10f];
    private static readonly Look Nacre = new("glaze", new Wear(.25f, .3f) { Uneven = .8f, Both = true, Tint = new(.70f, .95f, .92f, .5f) }), Crust = new("fieldstone", new Wear(.5f, .3f) { Uneven = 1, Both = true, Tint = new(.62f, .42f, .36f, .8f) }), Black = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.006f, .008f, .012f, 1), 0, .35f) };
    /// <summary>A sea ear as long as a hand: rough outside, and inside the colours of the water.</summary>
    internal static readonly House Ear = new("cave-ear", (m, _, _) =>
    {
        Vector3 P(float u, float v, float deep) { float a = u * MathF.Tau, r = v * (1 + .14f * MathF.Cos(a - .6f)); return new(MathF.Cos(a) * r * .072f, .040f * v * v - deep + .004f * MathF.Sin(a * 5 + v * 6) * v, MathF.Sin(a) * r * .105f); }
        m.Sheet(Nacre, (u, v) => P(u, v, 0), 22, 6, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(new Vector3(.9f + .3f * MathF.Sin(u * 14 + v * 5), 1.05f, 1.0f + .3f * MathF.Cos(u * 11)) * .52f, 1)); m.Sheet(Crust, (u, v) => P(u, v * 1.05f, .008f * (1.3f - v)), 22, 6, -Vector3.UnitY, (u, v) => new(u, v));
        m.Turned(new("washi", default) { Plain = new(new(.72f, .52f, .34f, 1), 0, .35f) }, new(.004f, .006f, .004f), [new(.050f, 0), new(.055f, .014f), new(.035f, .024f), new(0, .027f)], null, 14);
    }, .3f);
    /// <summary>Long hair that lies on the water where the head must be.</summary>
    internal static readonly House Hair = new("cave-hair", (m, _, _) =>
    {
        for (int i = 0; i < 30; i++) { float a = i * 2.4f, l = .42f + .42f * Maker.Dice(i, 4990), bends = .5f * (Maker.Dice(i, 4991) - .5f) + .35f; var line = new Vector3[8]; for (int k = 0; k < 8; k++) { float t = k / 7f, turn = a + bends * t * 1.8f; line[k] = new(MathF.Cos(turn) * l * t, .010f - .05f * (1 - t) * (1 - t), MathF.Sin(turn) * l * t); } m.Tube(Black, line, t => .020f * (1 - .8f * t), null, 5, null, 0, true); }
    }, 1);
    private static readonly Look Strands = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.015f, .018f, .028f, 1), 0, .34f) };
    private static readonly Look Sodden = new("indigo", default) { Plain = new(new(.018f, .036f, .075f, 1), 0, .30f) };
    /// <summary>What is above the water of whoever holds the arm up: the crown of a head under wet hair that hides the face, and one shoulder in the hunter's own blue. The arm comes out of it at zero, and it looks along -Z.</summary>
    internal static readonly House Body = new("cave-body", (m, _, _) =>
    {
        // The shoulders are one slope, as cloth lies when it is full of water.
        m.Sheet(Sodden, (u, v) => { float a = u * MathF.Tau, r = v; return new(-.27f + MathF.Cos(a) * r * .40f, .15f * MathF.Sqrt(MathF.Max(0, 1 - r * r)) - .06f + .018f * MathF.Sin(a * 4 + r * 7) * r, .04f + MathF.Sin(a) * r * .20f); }, 18, 6, Vector3.UnitY, (u, v) => new(u * 2, v));
        // The head is bent, and thick strands fall from its crown on all sides.
        var head = new Vector3(-.30f, .17f, -.05f); m.Sheet(Strands, (u, v) => { float a = u * MathF.Tau, b = v * MathF.PI * .62f; return head + new Vector3(MathF.Cos(a) * MathF.Sin(b) * .098f, MathF.Cos(b) * .125f, MathF.Sin(a) * MathF.Sin(b) * .118f); }, 14, 8, Vector3.UnitY, (u, v) => new(u, v), null, (u, v, n) => n);
        for (int i = 0; i < 16; i++) { float a = i * MathF.Tau / 16 + .5f * Maker.Dice(i, 4992), wide = .020f + .034f * Maker.Dice(i, 4993); var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); m.Tube(Strands, [head + new Vector3(0, .128f, 0) + o * .012f, head + o * .085f + new Vector3(0, .085f, 0), head + o * .114f + new Vector3(0, -.03f, 0), head + o * (.095f + .04f * Maker.Dice(i, 4994)) + new Vector3(0, -.20f, 0)], t => wide * (.55f + .45f * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.2f))), null, 5, null, 0, true); }
    }, .8f);
    internal static void Shows(Canvas canvas, ProjectGame w, Mine boat, Water water)
    {
        var n = Of(w); if (n._comes == 0) return; float t = n._comes - 1 + canvas.Blend, s = n._answer == "" ? 0 : n._answered - 1 + canvas.Blend, time = canvas.Time; static float S(float a, float b, float x) => Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
        float rises = S(95, 215, t), points = 0, pulls = 0, shell = 1; switch (n._answer) { case "waits": rises *= 1 - S(10, 120, s); break; case "star": points = S(10, 60, s) * (1 - S(270, 320, s)); shell = s < 330 ? 1 : 0; rises *= 1 - S(370, 520, s); break; case "gap": points = S(10, 60, s) * (1 - S(270, 300, s)); pulls = S(296, 316, s); break; case "took": pulls = S(14, 40, s); break; }
        var side = Unit(Flat(boat.To(Vector3.UnitX * n._side) - boat.To(default))); var bow = Unit(Flat(boat.To(Vector3.UnitZ) - boat.To(default))); float sea = Tides.Level(w); var foot = boat.To(n.Beside) with { Y = sea };
        // The space of the arm: -Z goes to the boat, and the shoulder is under water.
        var to = Matrix4x4.CreateWorld(foot + side * .22f, -side, Vector3.UnitY); float up = MathF.Sin(time * .9f) * .018f; var hand = new Vector3(.02f, -.62f + 1.14f * rises + up, -.10f - .10f * rises); var turn = Limbs.Facing(new(0, .18f, -1), new(.10f, -1, -.16f));
        if (points > 0) { var far = On(Shelf.X + (n._answer == "gap" ? 1.75f : -.9f), Shelf.Y + 1.2f, Shelf.Z) - foot; var star = Unit(new(Dot(far, Unit(Cross(-side, Vector3.UnitY))), far.Y, Dot(far, side))) + new Vector3(MathF.Sin(time * 1.7f), MathF.Cos(time * 1.7f), 0) * .09f; hand = Vector3.Lerp(hand, new(star.X * .16f, .50f + star.Y * .1f, -.12f), points); turn = Quaternion.Slerp(turn, Limbs.Facing(star, new(0, 1, .2f)), points); }
        if (pulls > 0) { var eye = canvas.Eye - (foot + side * .22f); var there = new Vector3(Dot(eye, Unit(Vector3.Cross(-side, Vector3.UnitY))), eye.Y - .16f, Dot(eye, side)) / 1.32f; there -= Vector3.Normalize(there) * .30f; hand = Vector3.Lerp(hand, there, pulls); turn = Quaternion.Slerp(turn, Limbs.Facing(there with { Y = there.Y * .4f }, Vector3.UnitY), pulls); }
        var curl = new float[Holds.Length]; for (int i = 0; i < curl.Length; i++) curl[i] = float.Lerp(float.Lerp(Holds[i], Points[i], points), Spread[i], pulls); n._arm.Wet = 1; n._arm.Time = time; n._arm.Reaches(canvas.Scene, hand, turn, new(.10f, hand.Y - .50f, .05f), curl, Matrix4x4.CreateScale(1.32f) * to);
        if (pulls > .25f) { } else if (shell > 0 && points < .02f) { var palm = Matrix4x4.CreateScale(1.32f) * to; Ear.Draw(canvas, Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateRotationX(-.55f) * Matrix4x4.CreateTranslation(hand + new Vector3(0, .058f, -.02f)) * palm, moves: true); } else Ear.Draw(canvas, Matrix4x4.CreateRotationY(.8f) * Matrix4x4.CreateTranslation(boat.To(new(.30f * n._side, Boat.Line(.3f, 0).Y + .09f, -1.10f))), moves: true);
        // It comes no higher than the shoulder, and only an edge of light from the hole in the rock behind it tells that somebody is there.
        float lifts = S(150, 260, t) * rises, away_ = n._answer == "took" || n._answer == "gap" ? 1 - pulls : 1; Body.Draw(canvas, Matrix4x4.CreateScale(1.32f) * Matrix4x4.CreateRotationZ(.05f * MathF.Sin(time * .7f)) * to * Matrix4x4.CreateTranslation(side * .16f + Vector3.UnitY * .09f - Vector3.UnitY * ( .62f * (1 - lifts * away_) + .012f * MathF.Sin(time * .9f))), moves: true);
        var back = Unit(Flat(foot - canvas.Eye)); foreach (int e in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(foot + side * .30f + back * .50f + Cross(back, Vector3.UnitY) * (e * .62f) + Vector3.UnitY * .80f, new Vector3(.30f, .90f, 1) * (e < 0 ? 1.9f : .9f) * lifts, 1.7f) with { Scatter = 0, Specular = .8f });
        Hair.Draw(canvas, Matrix4x4.CreateScale(.3f + .7f * rises) * Matrix4x4.CreateRotationY(.12f * MathF.Sin(time * .5f)) * Matrix4x4.CreateTranslation(foot + side * .62f + bow * .16f - Vector3.UnitY * .25f * (1 - rises)), moves: true);
        canvas.Lights.Add(LocalLight.Point(foot + side * .5f - Vector3.UnitY * .7f, new Vector3(.20f, .75f, 1) * (.8f - .6f * CavePicture.Sun(w)) * rises, 3.2f) with { Scatter = 0 }); canvas.Lights.Add(LocalLight.Point(foot - side * .35f + Vector3.UnitY * 1.35f - bow * .3f, new Vector3(.62f, .80f, 1) * 1.35f * rises, 2.6f) with { Scatter = 0 });
    }
}
