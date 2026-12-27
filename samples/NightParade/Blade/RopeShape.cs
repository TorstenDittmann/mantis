using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;

namespace MantisProject.Blade;

/// <summary>The rope of bast and the two hands on it: how it flies over the beam, how it hangs, and how one hand goes over the other. It follows the rules in <see cref="Hunter"/> and changes nothing.</summary>
internal static class RopeShape
{
    private const float Thick = .0118f, Piece = .12f;
    private static readonly Look Bast = new("rope", new Wear(.45f, 0) { Uneven = .7f, Relief = 1.3f, Tint = new(.66f, .50f, .31f, .9f) });
    /// <summary>Three strands, each of them twisted from the inner bark of a lime tree, and what stands off from them.</summary>
    private static readonly Lazy<Mesh[]> Laid_ = new(() => { var m = new Maker(); Laid.Rope(m, Bast, [default, new(0, 0, Piece / 2), new(0, 0, Piece)], _ => Thick, Piece / 2, 46, 7, Piece); return m.Done(casts: false); });
    /// <summary>The same from further away, without the hairs.</summary>
    private static readonly Lazy<Mesh[]> Plain = new(() => { var m = new Maker(); Laid.Rope(m, Bast, [default, new(0, 0, Piece / 2), new(0, 0, Piece)], _ => Thick, Piece / 2, 0, 7, Piece); return m.Done(casts: false); });
    public static void Make() { _ = Laid_.Value; _ = Plain.Value; Limbs.Around(default, -Vector3.UnitZ, Vector3.UnitY, Thick * .95f); }
    public static IEnumerable<Mesh> Meshes => [.. Laid_.Value, .. Plain.Value];

    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));
    private static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z);

    /// <summary>Pieces along a line, so that the strands go on from one to the next. The line starts where the strands stand still.</summary>
    private static void Lay(Canvas canvas, List<Vector3> line, bool near, float slips = 0)
    {
        var all = new List<Instance>(); float left = slips - MathF.Floor(slips / Piece) * Piece; var x = Vector3.Zero; Vector3 from = line[0]; int i = 0; float along = -left;
        // Even pieces, whatever the points of the line are.
        var points = new List<Vector3>(); float walked = 0, want = along; if (want < 0) { points.Add(line[0] + Vector3.Normalize(line[0] - line[1]) * -want); want += Piece; }
        for (; i + 1 < line.Count; i++) { float l = Vector3.Distance(line[i], line[i + 1]); while (l > 1e-5f && want <= walked + l) { points.Add(Vector3.Lerp(line[i], line[i + 1], (want - walked) / l)); want += Piece; } walked += l; } points.Add(line[^1]);
        for (i = 0; i + 1 < points.Count; i++)
        {
            var z = points[i + 1] - points[i]; float l = z.Length(); if (l < 1e-4f) continue; var n = z / l; if (x == default) x = MathF.Abs(n.Y) > .9f ? Vector3.UnitX : Vector3.UnitY; x = Vector3.Normalize(x - n * Vector3.Dot(x, n)); var y = Vector3.Cross(n, x); var s = n * (MathF.Min(l, Piece * 1.15f) / Piece * 1.01f); var p = points[i];
            all.Add(new(new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, s.X, s.Y, s.Z, 0, p.X, p.Y, p.Z, 1), Vector4.One));
        }
        if (all.Count == 0) return; int k = 0; foreach (var mesh in (near ? Laid_ : Plain).Value) canvas.Scene.Batches.Add(new(mesh, [.. all]) { FirstPerson = near, Layers = near ? 1 | Limbs.Layer : 1, Id = (near ? "bast-near-" : "bast-") + k++ });
    }

    /// <summary>How far the view leans over with the swing.</summary>
    public static float Roll(Hunter h, float blend) { float on = Easing.Smooth(float.Lerp(h.RopesBefore, h.Ropes, blend)); if (!h.Hanging || on <= 0) return 0; var line = Vector3.Normalize(h.Over.At - Vector3.Lerp(h.FeetBefore, h.Feet, blend) - new Vector3(0, 1.72f, 0)); return -.38f * MathF.Asin(Math.Clamp(Vector3.Dot(line, Exact.Right(h.Ahead)), -1, 1)) * on; }

    /// <summary>True when the rope has both hands, and then they are drawn.</summary>
    public static bool Hands(Canvas canvas, ProjectGame w, Limbs limbs, Vector3 eye, in Matrix4x4 eyes)
    {
        var h = w.Hunter; float free = float.Lerp(h.RopesBefore, h.Ropes, canvas.Blend); if (!h.Roped || free <= 0 || !Matrix4x4.Invert(eyes, out var back)) return false; free = Easing.Smooth(free); float t = h.Ties - 1 + canvas.Blend; var low = new Vector3(0, -.42f * (1 - free), .06f * (1 - free));
        if (t < Hunter.Catches) Throws(canvas, h, limbs, t, eyes, back, low); else Holds(canvas, h, limbs, t, eye, eyes, back, low);
        limbs.Bare = true; limbs.Shoulders = new Vector3(0, -.46f, .10f) + low; (limbs.Twist, limbs.Wide, limbs.Wring, limbs.Off, limbs.Over, limbs.Falls) = (0, .16f, 0, 0, 0, 0); limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }

    private static void Take(Limbs limbs, bool left, Vector3 on, Vector3 line, Vector3 outward, float open)
    {
        outward = Vector3.Normalize(outward - line * Vector3.Dot(outward, line)); var (at, turn, curl) = left ? Limbs.Around(Flip(on), Flip(line), Flip(outward), Thick * .95f) : Limbs.Around(on, line, outward, Thick * .95f);
        if (open > 0) { var loose = Curls.Of("loose"); var c = (float[])curl.Clone(); for (int i = 0; i < c.Length; i++) c[i] = float.Lerp(c[i], loose[i], .8f * MathF.Min(1, open)); curl = c; } if (left) limbs.Hand = (at, turn, curl, 1); else limbs.Right = (at, turn, curl, 1);
    }

    // The right hand swings the coil back past the hip, and throws it up from below. The left one lets the rest run out.
    private static void Throws(Canvas canvas, Hunter h, Limbs limbs, float t, in Matrix4x4 eyes, in Matrix4x4 back, Vector3 low)
    {
        float draws = Ease(0, 11, t), goes = Ease(11, Hunter.Casts + 5, t), falls = Ease(Hunter.Casts + 6, Hunter.Catches, t); var beam = Vector3.Transform(h.Over.At, back); var up = Vector3.Normalize(beam);
        var right = Vector3.Lerp(Vector3.Lerp(new(.20f, -.30f, -.40f), new(.36f, -.40f, -.12f), draws), new Vector3(.15f, -.02f, -.56f) + up * .06f, goes); right = Vector3.Lerp(right, new(.10f, -.12f, -.40f), falls) + low; var left = Vector3.Lerp(new(-.12f, -.27f, -.40f), new(-.03f, -.20f, -.38f), goes) + low;
        var line = Vector3.Normalize(Vector3.Lerp(new(-.2f, .3f, -.9f), up, goes)); Take(limbs, false, right, line, new(.75f, .45f, .55f), Ease(Hunter.Casts - 3, Hunter.Casts + 1, t) * (1 - falls)); Take(limbs, true, left, Vector3.Normalize(right - left), new(-.6f, .7f, .3f), .35f);
        var hand = Vector3.Transform(right, eyes); var other = Vector3.Transform(left, eyes); var down = Vector3.Transform(left + new Vector3(-.10f, -.55f, .08f), eyes);
        if (t < Hunter.Casts)
        {
            // Four turns of it hang from the hand, and they swing with it.
            float turns = MathF.Sin(t * .16f) * .5f * draws - 1.1f * goes; for (int k = 0; k < 4; k++)
            {
                var ring = new List<Vector3>(); float size = .135f + .012f * k; for (int i = 0; i <= 14; i++) { float a = MathF.Tau * i / 14f + .2f * k; var p = new Vector3(.018f * (k - 1.5f) + .02f * MathF.Sin(a), -size + size * MathF.Cos(a), size * .62f * MathF.Sin(a)); p = Vector3.Transform(p, Matrix4x4.CreateRotationX(turns + .05f * k)); ring.Add(Vector3.Transform(right + p, eyes)); }
                Lay(canvas, ring, true);
            }
            Lay(canvas, Curve(other, Vector3.Transform((left + right) * .5f + new Vector3(0, -.16f, .02f), eyes), hand, 8), true); Lay(canvas, Curve(other, Vector3.Lerp(other, down, .5f) , down, 6), true); return;
        }
        // It opens in the air, the end ahead and the rest in a bend after it, and it lies down over the beam.
        float s = (t - Hunter.Casts) / (Hunter.Catches - Hunter.Casts), fly = Easing.OutQuad(MathF.Min(1, s * 1.25f)); var top = h.Over.At + new Vector3(0, .02f, 0); var out_ = Vector3.Normalize(Exact.Flat(top - hand) + new Vector3(.001f, 0, 0)); var end = Vector3.Lerp(hand, top + new Vector3(0, .75f, 0) + out_ * .5f, fly); if (s > .8f) end = Vector3.Lerp(end, top + out_ * (h.Over.Thick + .12f) - new Vector3(0, 1.1f, 0), Ease(.8f, 1, s));
        var line_ = new List<Vector3>(); for (int i = 0; i <= 40; i++) { float u = i / 40f; var p = Vector3.Lerp(hand, end, u); float wave = MathF.Sin(MathF.PI * u); p.Y += wave * (.9f * (1 - s) + (s > .8f ? 1.2f * Ease(.8f, 1, s) * u * u : 0)) - .25f * MathF.Sin(MathF.PI * 2 * u) * (1 - s); p += Exact.Right(out_) * (.22f * MathF.Sin(u * 11 - t * .35f) * wave * (1 - .7f * s)); line_.Add(p); }
        Lay(canvas, line_, true); Lay(canvas, Curve(other, Vector3.Transform((left + right) * .5f + new Vector3(0, -.10f, 0), eyes), hand, 8), true); Lay(canvas, Curve(other, Vector3.Lerp(other, down, .5f), down, 6), true);
    }
    private static List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, int many) { var line = new List<Vector3>(); for (int i = 0; i <= many; i++) { float u = i / (float)many; line.Add(Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u)); } return line; }

    /// <summary>Metres of the rope from one grip of a hand to the next.</summary>
    private const float Beat = .92f;
    private static void Holds(Canvas canvas, Hunter h, Limbs limbs, float t, Vector3 eye, in Matrix4x4 eyes, in Matrix4x4 back, Vector3 low)
    {
        // The rope hangs before the breast, and it does not turn with the view, or only as far as the arms do.
        float tight = Ease(Hunter.Catches, Hunter.Tight, t), hangs = h.Hanging ? 1 : 0; var ahead = Vector3.Normalize(new Vector3(-eyes.M31, 0, -eyes.M33) + new Vector3(0, 0, .0001f)); var side = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); var beam = h.Over.At;
        var into = back; var chest = eye + ahead * .37f + side * .055f + new Vector3(0, -.16f, 0) + Vector3.TransformNormal(low, eyes); var up = Vector3.Normalize(beam - chest); if (hangs == 0) chest = eye + Vector3.TransformNormal(new Vector3(.03f, -.24f, -.40f) + low, eyes); up = Vector3.Normalize(beam - chest);
        // One hand holds while the other one lets go, reaches up past it, and takes hold.
        float climbed = float.Lerp(h.ClimbedBefore, h.Climbed, canvas.Blend), u = climbed / Beat; if (hangs == 0 && t < Hunter.Tight + 6) u = .5f * tight;
        (float High, float Off) Hand(float v) { v -= MathF.Floor(v); if (v < .5f) return (.17f - .34f * (v * 2), 0); float r = (v - .5f) * 2; return (-.17f + .34f * Easing.Smooth(r), MathF.Sin(MathF.PI * r)); }
        void One(bool left, (float High, float Off) k)
        {
            var on = Vector3.Transform(chest + up * (k.High * 1.15f + .02f) + (side * (left ? -1 : 1) - ahead * .6f) * (.05f * k.Off), into); var line = Vector3.Normalize(Vector3.TransformNormal(up, into)); Take(limbs, left, on, line, left ? new(-.62f, .10f, .62f) : new(.62f, .10f, .62f), k.Off * 1.5f);
        }
        One(false, Hand(u)); One(true, Hand(u + .5f));
        // Above the hands it is straight as a rod. Close to the eyes it has its hairs.
        float all = Vector3.Distance(chest, beam); float near = MathF.Min(all, 1.6f), hum = .004f * MathF.Sin(t * 1.9f) * MathF.Exp(-(t - Hunter.Catches) / 26); var mid = chest + up * near; var down = Vector3.Normalize(-Vector3.UnitY - Vector3.Lerp(default, h.Swung * 9, hangs)); if (hangs == 0) down = Vector3.Normalize(-Vector3.UnitY + ahead * -.12f);
        // Its strands go with the hands, because it does not move, but one does.
        float bends = (1 - tight) * .5f; var above = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float s = i / 12f; above.Add(chest + up * (near * s) + side * (hum * MathF.Sin(s * 3)) - new Vector3(0, bends * MathF.Sin(MathF.PI * s * near / all), 0)); }
        float whole = Vector3.Distance(beam, chest); Lay(canvas, above, true, -whole);
        var rest = new List<Vector3>(); int parts = 24; for (int i = 0; i <= parts; i++) { float s = near + (all - near) * i / parts; rest.Add(chest + up * s - new Vector3(0, bends * MathF.Sin(MathF.PI * s / all), 0) + new Vector3(0, .02f * Ease(all - .4f, all, s), 0)); } Lay(canvas, rest, false, near - whole);
        // Once round the beam, and the short end beside it.
        var along = Vector3.Normalize(h.Over.Along); var out_ = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); if (Vector3.Dot(out_, chest - beam) < 0) out_ = -out_; float thick = h.Over.Thick + Thick; var middle = beam - new Vector3(0, h.Over.Thick, 0); var round = new List<Vector3>(); for (int i = 0; i <= 26; i++) { var (sin, cos) = MathF.SinCos(MathF.Tau * 1.45f * i / 26f + .2f); round.Add(middle + (out_ * sin + Vector3.UnitY * cos) * thick + along * (.05f * (i / 26f - .3f) * 2)); } round.Add(round[^1] - new Vector3(0, .45f, 0) + along * .03f); Lay(canvas, round, false);
        // Below them hangs what is left of it, and it comes behind in every swing.
        float left_ = MathF.Max(.5f, Beams.Long - whole); if (hangs == 0) { float land = Vector3.Lerp(h.FeetBefore, h.Feet, canvas.Blend).Y; var hip = chest + down * MathF.Min(left_, chest.Y - land - .03f); var lies = new List<Vector3> { chest }; for (int i = 1; i <= 10; i++) lies.Add(Vector3.Lerp(chest, hip, i / 10f)); for (int i = 1; i <= 26 && left_ > 1.6f; i++) { float a = i * .62f, r = .17f + .003f * i; lies.Add(hip + new Vector3(MathF.Cos(a) * r - .17f, .004f * i, MathF.Sin(a) * r)); } Lay(canvas, lies, true, whole); }
        else { var below = new List<Vector3>(); int steps = Math.Max(6, (int)(left_ * 4)); var p = chest; for (int i = 0; i <= steps; i++) { below.Add(p); float s = i / (float)steps; p += Vector3.Normalize(Vector3.Lerp(-up, down, MathF.Min(1, s * 2.2f)) + side * (.05f * MathF.Sin(t * .05f + s * 6) * s)) * (left_ / steps); } Lay(canvas, below, true, whole); }
    }

    /// <summary>What the others see of it, and what is left of it for a moment after one has let go: it slips off the beam and comes home.</summary>
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var h = w.Hunter; float t = h.Freed_ + canvas.Blend; if (h.Roped || t > 46 || h.Over.Id == null) return; var beam = h.Over.At; var eye = canvas.Eye - new Vector3(0, .5f, 0); float s = t / 46; var line = new List<Vector3>(); var from = Vector3.Lerp(beam, eye, Easing.InQuad(MathF.Max(0, s * 1.25f - .25f))); float drop = MathF.Min(1, s * 2);
        for (int i = 0; i <= 24; i++) { float u = i / 24f; line.Add(Vector3.Lerp(from, Vector3.Lerp(beam - new Vector3(0, h.Rope_, 0), eye, Easing.Smooth(drop)), u) + new Vector3(.12f * MathF.Sin(u * 9 + t * .3f), .5f * MathF.Sin(MathF.PI * u) * s, .10f * MathF.Cos(u * 7 - t * .2f)) * MathF.Sin(MathF.PI * u)); } Lay(canvas, line, false);
    }
}
