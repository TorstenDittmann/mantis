using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>Black-tailed gulls over the bay. By day nine of them ride the wind in wide turns over the narrows and hardly beat, two stand on the red gate, and at night they are gone.</summary>
internal static class Gulls
{
    private const int Many = 9;
    private static Look Of(float r, float g, float b, float shine = .75f) => new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(r, g, b, 1), 0, shine) };
    private static readonly Look White = Of(.74f, .75f, .74f), Slate = Of(.115f, .125f, .14f), Black = Of(.014f, .014f, .016f), Bill = Of(.62f, .40f, .05f, .4f);
    /// <summary>The body with its tail, the beak along Z, half a metre long.</summary>
    private static readonly House Body = new("gull-body", (m, _, _) =>
    {
        float R(float t) => .066f * Pow(Sin(PI * Pow(Math.Clamp(t, .002f, .998f), 1.15f)), .8f) + .030f * Exp(-(t - .80f) * (t - .80f) * 130); Vector3 At(float a, float t) => new(R(t) * Cos(a), R(t) * .92f * Sin(a) + .030f * Easing.Smooth((t - .6f) / .3f), -.20f + .42f * t);
        m.Sheet(White, (u, v) => At(u * Tau, v), 12, 16, Vector3.UnitY, (u, v) => new(u, v), null, (u, v, n) => { var o = new Vector3(Cos(u * Tau), Sin(u * Tau), 0); return Vector3.Dot(n, o) < 0 ? -n : n; });
        m.Tube(Bill, [new(0, .030f, .205f), new(0, .028f, .245f), new(0, .018f, .262f)], t => .011f * (1.1f - t), null, 6, null, 0, true); foreach (int s in (int[])[-1, 1]) m.Box(Black, new(.004f, .010f, .010f), new Vector3(s * .030f, .040f, .170f));
        // The tail is white with a black band before its end.
        foreach (var (from, to, look) in ((float, float, Look)[])[(0, .55f, White), (.55f, .88f, Black), (.88f, 1, White)]) m.Sheet(look, (u, v) => { float t = float.Lerp(from, to, v); return new((u - .5f) * (.06f + .10f * t), .006f - .006f * Abs(2 * u - 1), -.15f - .15f * t); }, 4, 2, Vector3.UnitY, (u, v) => new(u, v));
    }, .35f) { Plain = 60 };
    /// <summary>One wing from the shoulder along X: the inner half, and the hand with its black end, which bends by itself.</summary>
    private static readonly House Arm = new("gull-arm", (m, _, _) => m.Sheet(Slate, (u, v) => new(.28f * u, .020f * Sin(PI * u) + .012f * Sin(PI * v), .065f + .035f * u - (.150f - .02f * u) * v), 6, 4, Vector3.UnitY, (u, v) => new(u, v)), .3f), Hand = new("gull-hand", (m, _, _) =>
    {
        foreach (var (from, to, look) in ((float, float, Look)[])[(0, .45f, Slate), (.45f, 1, Black)]) m.Sheet(look, (u, v) => { float t = float.Lerp(from, to, u); return new(.36f * t, .008f * Sin(PI * v), .100f - .13f * t * t - .130f * (1 - Pow(t, 2.2f)) * v - .004f); }, 6, 3, Vector3.UnitY, (u, v) => new(u, v));
    }, .4f);
    private static readonly House Legs = new("gull-legs", (m, _, _) => { foreach (int s in (int[])[-1, 1]) m.Tube(Bill, [new(s * .022f, -.05f, 0), new(s * .024f, -.15f, .005f), new(s * .026f, -.152f, .04f)], _ => .005f, null, 5); }, .2f);
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Body, Arm, Hand, Legs]) yield return () => { while (house.Ahead()) { } }; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Hour is < 5.2f or > 18.4f || Vector3.Distance(canvas.Eye, DryStep.Middle) > 420) return; float t = canvas.Time; var middle = DryStep.Middle + new Vector3(22, 0, 34);
        for (int i = 0; i < Many; i++)
        {
            // Each one has its own ring, its own height and its own moment to beat.
            float own = i * 2.4f, wide = 17 + 5.5f * (i % 4), pace = (6.2f + .5f * (i % 3)) / wide * (i % 3 == 0 ? -1 : 1), a = t * pace + own, high = 9 + 3.2f * (i % 5) + 1.8f * Sin(t * .23f + own); Vector3 At(float a) => middle + new Vector3(wide * Cos(a) + 12 * Sin(own * 3), high, wide * .72f * Sin(a) + 14 * Cos(own * 2)); var at = At(a); var way = At(a + .02f * Sign(pace)) - at; float beats = Easing.Smooth((Sin(t * .37f + own * 1.7f) - .45f) / .3f);
            Bird(canvas, at, Atan2(way.X, way.Z), -.34f * Sign(pace), .10f + .06f * Sin(t * .9f + own) + beats * .55f * Sin(t * 17 + own), -.16f + beats * .45f * Sin(t * 17 + own - 1.1f), false, i);
        }
        for (int i = 0; i < 2; i++) { var on = DryStep.On(i == 0 ? -1.9f : 1.15f, 4.98f + .15f, DryStep.Gate); float turns = DryStepTurn + (i == 0 ? .5f : -2.3f) + .4f * Sin(Floor(t * .17f + i * .4f) * 2.3f); Bird(canvas, on, turns, 0, 0, 0, true, Many + i); }
    }
    private static float DryStepTurn { get { var way = DryStep.On(0, 0, 1) - DryStep.On(0, 0, 0); return Atan2(way.X, way.Z); } }
    internal static void Bird(Canvas canvas, Vector3 at, float turn, float bank, float arm, float hand, bool stands, int copy)
    {
        if (!canvas.Sees(at, 1, 400)) return; var body = Matrix4x4.CreateScale(stands ? 1 : 1.35f) * Matrix4x4.CreateRotationZ(bank) * Matrix4x4.CreateRotationX(stands ? -.35f : 0) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Body.Draw(canvas, body, moves: true, copy: copy);
        if (stands) Legs.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), moves: true, copy: copy);
        foreach (int s in (int[])[-1, 1])
        {
            // Folded, the wings lie along the back and cross over the tail.
            var shoulder = stands ? Matrix4x4.CreateScale(s, 1, 1) * Matrix4x4.CreateRotationZ(-s * 1.15f) * Matrix4x4.CreateRotationY(s * 1.35f) * Matrix4x4.CreateTranslation(s * .046f, .045f, .05f) : Matrix4x4.CreateRotationZ(arm) * Matrix4x4.CreateTranslation(.045f, .025f, .02f) * Matrix4x4.CreateScale(s, 1, 1);
            Arm.Draw(canvas, shoulder * body, moves: true, copy: copy * 2 + (s + 1) / 2); Hand.Draw(canvas, Matrix4x4.CreateRotationZ(hand) * Matrix4x4.CreateTranslation(.275f, 0, 0) * shoulder * body, moves: true, copy: copy * 2 + (s + 1) / 2);
        }
    }
}
