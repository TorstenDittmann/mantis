using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The kite of the stranger. His ship stands behind the hills, and nobody sees it from the water. So he flies what he has seen of this village, one laughing face, as high as the line goes, and at night a lantern below it.
/// Every now and then a letter climbs up the line. The wind blows from the sea.
/// </summary>
internal static class Kite
{
    private const float Wide = 6.4f, High = 8.2f, Seen = 900; private const int Beads = 22, Strips = 12, Every = 24;
    private static readonly Look Paper = new("washi", new Wear(.15f, .1f) { Uneven = .5f, Both = true, Tint = new(1.16f, 1.05f, .84f, .7f) }), Ink = new("ash", default) { Plain = new(new(.030f, .045f, .135f, 1), 0, .95f) }, Cheek = new("ash", default) { Plain = new(new(.72f, .33f, .10f, 1), 0, .95f) };
    private static readonly Mesh Piece = Solid.Box(Vector3.One).With(new PbrMaterial(new(1, 1, 1, 1), 0, .95f));

    /// <summary>Six corners, as the kites of the north have: the upper and the lower edge are half as wide as the shoulders.</summary>
    private static float Half(float v) => Wide * .5f * (v < .22f ? Mix(.52f, 1, v / .22f) : v > .78f ? Mix(1, .52f, (v - .78f) / .22f) : 1);
    private static Vector3 On(float x, float y, float off) => new(x, y, off + .55f * (1 - x * x / (Wide * Wide * .25f)));
    /// <summary>A stroke of a broad brush, pressed in the middle, on both sides of the paper.</summary>
    private static void Stroke(Maker m, Look look, float wide, params Vector2[] way)
    {
        Vector2 At(float u) { float s = u * (way.Length - 1); int i = Math.Min(way.Length - 2, (int)s); return Vector2.Lerp(way[i], way[i + 1], s - i); }
        foreach (int side in (int[])[1, -1]) m.Sheet(look, (u, v) => { var a = At(MathF.Max(0, u - .03f)); var b = At(MathF.Min(1, u + .03f)); var on = Vector2.Normalize(b - a); var p = At(u) + new Vector2(-on.Y, on.X) * (v - .5f) * wide * (.45f + .55f * MathF.Sin(MathF.PI * (.12f + .80f * u))); return On(p.X, p.Y, side * .035f); }, 26, 2, new(0, 0, side), (u, v) => new(u, v));
    }
    private static Vector2[] Arc(float x, float y, float rx, float ry, float from, float to) => [.. Enumerable.Range(0, 15).Select(i => { float a = Mix(from, to, i / 14f) * MathF.PI; return new Vector2(x + MathF.Cos(a) * rx, y + MathF.Sin(a) * ry); })];

    internal static readonly House Made = new("stranger-kite", (m, _, _) =>
    {
        m.Sheet(Paper, (u, v) => On((u * 2 - 1) * Half(v), (v - .5f) * High, 0), 18, 18, Vector3.UnitZ, (u, v) => new(u * 3, v * 4));
        // Canes: one down the middle, two across, and the bow that a kite is bent with.
        m.Bamboo(Looks.Cane, On(0, -High * .52f, -.10f), On(0, High * .52f, -.10f), .05f); foreach (float v in (float[])[.22f, .78f]) for (int i = 0; i < 6; i++) { float a = -1 + i / 3f, b = -1 + (i + 1) / 3f, y = (v - .5f) * High; m.Bamboo(Looks.Cane, On(a * Wide * .5f, y, -.12f), On(b * Wide * .5f, y, -.12f), .045f); }
        // Two eyes closed from laughing, brows, a nose that is one stroke, a mouth as wide as the face, and cheeks.
        foreach (int s in (int[])[-1, 1]) { Stroke(m, Ink, .46f, Arc(s * 1.32f, .75f, .92f, .80f, .94f, .06f)); Stroke(m, Ink, .30f, Arc(s * 1.40f, 2.05f, .95f, .55f, .86f, .14f)); Stroke(m, Cheek, .95f, new Vector2(s * 2.35f - .42f, -.42f), new(s * 2.35f, -.36f), new(s * 2.35f + .42f, -.42f)); }
        Stroke(m, Ink, .26f, new Vector2(.12f, .55f), new(-.16f, -.15f), new(-.34f, -.52f), new(.12f, -.62f)); Stroke(m, Ink, .56f, Arc(0, -1.05f, 1.72f, 1.62f, 1.04f, 1.96f)); Stroke(m, Ink, .26f, new Vector2(-1.62f, -1.12f), new(-.6f, -1.32f), new(.6f, -1.32f), new(1.62f, -1.12f));
    }, 9) { Throws = false };

    // ---------------------------------------------------------------- where it flies

    private static Vector3 Hangs(float t) => Island.Stranger.Ring + new Vector3(-46 + 2.6f * MathF.Sin(t * .23f), 58 + 1.7f * MathF.Sin(t * .37f + 1), -7 + 4.5f * MathF.Sin(t * .17f + 2));
    /// <summary>A point of the line, 0 at the ring and 1 at the kite.</summary>
    private static Vector3 Line(Vector3 to, float s, float t) { var p = Mix(Island.Stranger.Ring, to, s); p.Y -= 5.5f * s * (1 - s) + .10f * MathF.Sin(t * 2.1f + s * 9) * s; return p; }

    internal static bool Flies(ProjectGame w) => w.Chapter == Chapter.Free && Island.Stranger.Stays(w);
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Flies(w) || Vector3.Distance(w.Hunter.Feet, Island.Stranger.Ring) > 2.2f) yield break;
        yield return new("kite.line", Island.Stranger.Ring + new Vector3(0, .25f, 0), "Look at the line", g => { g.Facts["kite.line"] = "1"; g.Cue("paper", Island.Stranger.Ring, .5f); g.Tell("He sends letters up the line, folded small. At the top the wind takes them, and always the wrong way.", 420); }) { Reach = 2.4f };
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Flies(w)) return; float t = canvas.Time; var at = Hangs(t); float far = Vector3.Distance(canvas.Eye, at); if (far > Seen || !canvas.Sees(at, 18, Seen)) return; if (Made.Beside()) { if (Show.Stage == null) return; while (Made.Ahead()) { } }
        // It looks down the line and out to the bay.
        var front = Vector3.Normalize(new Vector3(.93f, -.30f, -.30f) + new Vector3(0, .05f * MathF.Sin(t * .9f), .07f * MathF.Sin(t * .6f))); float roll = .07f * MathF.Sin(t * .71f) + .03f * MathF.Sin(t * 1.9f); var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, front)); var up = Vector3.Cross(front, right); (right, up) = (right * MathF.Cos(roll) + up * MathF.Sin(roll), up * MathF.Cos(roll) - right * MathF.Sin(roll));
        const float large = 1.7f; var set = Matrix4x4.CreateScale(large) * new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, front.X, front.Y, front.Z, 0, at.X, at.Y, at.Z, 1); Made.Draw(canvas, set, moves: true);
        var all = new List<Instance>(); void Bar(Vector3 a, Vector3 b, float wide, float thick, Vector4 tint) { var on = b - a; float l = on.Length(); on /= l; var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(on.Y) > .97f ? front : Vector3.UnitY, on)); var top = Vector3.Cross(on, side); all.Add(new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, top.X * thick, top.Y * thick, top.Z * thick, 0, on.X * l, on.Y * l, on.Z * l, 0, (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, 1), tint)); }
        // Two tails of knotted cloth, one light and one dark piece in turn.
        foreach (int s in (int[])[-1, 1])
        {
            Vector3 Tail(int i) { float k = i / (float)Strips; return Vector3.Transform(new Vector3(s * Wide * .25f, -High * .5f, 0), set) + large * new Vector3(-3.2f * k * k + .5f * k * MathF.Sin(t * 2.2f - i * .62f + s), -8.6f * k, 1.1f * k * MathF.Sin(t * 1.7f - i * .8f + s * 2)); }
            for (int i = 0; i < Strips; i++) Bar(Tail(i), Tail(i + 1), .72f - .02f * i, .06f, i % 2 == 0 ? new(.70f, .36f, .10f, 1) : new(.045f, .065f, .17f, 1));
        }
        float near = Vector3.Distance(canvas.Eye, Island.Stranger.Ring); if (MathF.Min(far, near) < 330) { var was = Line(at, 0, t); for (int i = 1; i <= Beads; i++) { var now = Line(at, i / (float)Beads, t); float thin = MathF.Max(.028f, .0010f * Vector3.Distance(canvas.Eye, now)); Bar(was, now, thin, thin, new(.32f, .27f, .20f, 1)); was = now; } }
        // A letter climbs, and at the top it is gone with the wind.
        float since = t % Every, climbs = since / 13; if (far < 260 && climbs < 1.5f) { var p = climbs < .9f ? Line(at, climbs, t) : Line(at, .9f, t) + new Vector3(-26, -5, 4) * (climbs - .9f) * 1.6f + new Vector3(0, 1.2f * MathF.Sin(climbs * 31), 0); var on = Vector3.Normalize(new Vector3(MathF.Sin(t * 3.1f), .4f, MathF.Cos(t * 2.3f))) * .17f; Bar(p - on, p + on, .26f, .012f, new(.92f, .88f, .76f, 1)); }
        canvas.Scene.Batches.Add(new(Piece, [.. all]) { Id = "stranger-kite-tails", Passes = RenderPass.Color });

        float dark = MathF.Max(Easing.Smooth((w.Hour - 17.6f) / 1.0f), Easing.Smooth((6.2f - w.Hour) / .9f)); if (dark < .02f) return;
        var lamp = Line(at, .86f, t) - new Vector3(0, .7f, 0); var lit = new List<Instance>(); if (far < 160) Island.Finds.Lantern(canvas, lamp, 1.5f); if (Island.Wayside.Burning(canvas, lamp, 1.5f, .012f, 1.5f * dark * (1 + .05f * MathF.Sin(t * 5.3f)), 71) is { } flame) lit.Add(flame); Island.Wayside.Flames(canvas, lit, "stranger-kite-flame");
        canvas.Lights.Add(LocalLight.Point(at + front * 7 - up * 6, new Vector3(1, .60f, .28f) * 7 * dark, 26, false) with { Scatter = 0, Falloff = 1.2f });
    }
}
