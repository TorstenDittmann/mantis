using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>
/// The white coat of Satori in about a hundred large locks: a cape over a bent back, sheaves at the elbows, trousers that end ragged at the knee, a mane, and hair that falls over
/// the blind eyes. Below it stand thin dark shins, and out of it come two long dark hands. Vertex color: x from grey (0) to white (1), y a number of the lock, z how open to the light, w the way along the lock.
/// </summary>
internal static class SatoriCoat
{
    /// <summary>How thick the hair stands on the body: nothing below the knees and the elbows, where the skin shows.</summary>
    public static float Thick(Vector3 p) => Smooth(.40f, .46f, p.Y);

    /// <param name="shade">Takes the locks once more, a little smaller, to throw the shadow.</param>
    public static Flesh Grow(Clay head, Clay body, float fine, Flesh shade)
    {
        var flesh = new Flesh(); int rings = fine > 3 ? 3 : fine > 1.5f ? 4 : 6, seed = 0; float D(int k) => (seed * 97.13f + k * 31.7f) * .6180339f % 1; Vector3 V(float x, float y, float z) => new(x, y, z);
        void Lock(Vector3 p, Vector3 n, Vector3 way, float length, float wide, float tone, Hold root, Hold tip, float lift = .45f, float fall = .5f, bool pair = true, float open = .9f)
        {
            seed++; way = Vector3.Normalize(way); way = Vector3.Normalize(way - n * Vector3.Dot(way, n) * .8f); var side = Vector3.Normalize(Vector3.Cross(way, n)); float l = length * (.86f + .30f * D(1)), sway = (D(2) - .5f) * .9f, dice = D(3), t = tone + .12f * (D(4) - .5f); var at = p - n * .014f;
            void Leaf(Vector3 q, Vector3 go, float bend, float long_, float broad, float white, float own, int parts) => ApeCoat.Leaf(flesh, parts, q, n, go, lift, fall, bend, long_, broad, own, (more, _, a) => new(Math.Clamp(white + more, .02f, .98f), own, open, a), root, tip);
            Leaf(at, way, sway, l, wide * (fine > 3 || !pair ? 1 : .72f), t, dice, rings); ApeCoat.Leaf(shade, 3, at, n, way, lift, fall, sway, l * .92f, wide * .8f, .5f, (_, _, _) => default, root, tip);
            if (pair && fine < 3) for (int k = 0; k < (fine > 1.5f ? 1 : 2); k++) { float s = k == 0 == D(5) > .5f ? 1 : -1; Leaf(at + side * s * wide * .27f - n * .004f, Vector3.Normalize(way + side * s * (.10f + .14f * D(6 + k))), sway * .5f + s * (.15f + .3f * D(12 + k)), l * (.62f + .28f * D(8 + k)), wide * (.42f + .14f * D(14 + k)), t - .08f - .12f * k, D(16 + k), rings - 1); }
        }
        (Vector3 P, Vector3 N, Hold Hold) At(Vector3 from, Vector3 out_) { out_ = Vector3.Normalize(out_); var p = body.Land(from + out_ * .4f, -out_, .4f); return (p, body.Normal(p), body.At(p, .02f).Hold); }
        void On(Vector3 from, Vector3 out_, Vector3 way, float length, float wide, float tone, float lift = .4f, float fall = .4f, float open = .8f, Hold? tip = null) { var (p, n, hold) = At(from, out_); Lock(p, n, way, length, wide, tone, hold, tip ?? hold, lift, fall, true, open); }

        // ---- The cape: four rows that lie over each other, longest behind.
        foreach (var (count, lean, high, most, length, wide, tone) in ((int, float, float, float, float, float, float)[])[(9, -.05f, -.17f, 2.20f, .30f, .145f, .50f), (10, .25f, -.09f, 2.60f, .30f, .140f, .66f), (10, .60f, -.03f, 2.75f, .27f, .125f, .82f), (8, .95f, .02f, 2.80f, .24f, .115f, .95f)])
            for (int i = 0; i < count; i++)
            {
                float a = ((i + .5f + (D(9) - .5f) * .4f) / count * 2 - 1) * most, back = Smooth(2.3f, .4f, Abs(a)); var (s, c) = SinCos(a); var (e, f) = SinCos(lean); var (p, n, root) = At(B.Top + V(0, high, .03f), V(s * f, e, c * f)); float arm = Smooth(.10f, .17f, Abs(p.X)); var hold = root;
                Lock(p, n, V(s * .60f, -1, c * .60f), length * (.72f + .42f * back), wide * (.85f + .30f * back), tone - .12f * (1 - back) * D(10), hold, ApeCoat.Mix(root, new(p.X < 0 ? B.Arm : B.Arm + 1, 1), .75f * arm), .34f, .40f);
            }
        // Three on the neck stand up like the comb of an old boar.
        for (int i = 0; i < 4; i++) On(B.Top + V((i - 1.5f) * .035f, .02f, .02f), V((i - 1.5f) * .3f, .8f, .8f), V((i - 1.5f) * .3f, .25f, 1), .20f, .085f, .92f, .7f, .35f, .95f);

        // ---- Flanks and belly are thin and grey, so that the cape stands out.
        for (int i = 0; i < 7; i++) { float a = (i - 3) * .42f; On(V(0, 1.12f - .03f * (i & 1), .0f), V(Sin(a), 0, -Cos(a)), V(Sin(a) * .3f, -1, -.05f), .20f, .095f, .22f, .22f, .3f, .55f); }
        for (int i = 0; i < 5; i++) { float a = (i - 2) * .5f; On(V(0, 1.13f, .06f), V(Sin(a), .1f, Cos(a)), V(Sin(a) * .4f, -1, .2f), .22f, .11f, .34f, .4f, .4f, .6f); }
        for (int i = 0; i < 6; i++) { float a = (i - 2.5f) * .36f; On(V(0, 1.225f - .02f * (i & 1), .0f), V(Sin(a), .1f, -Cos(a)), V(Sin(a) * .4f, -1, -.05f), .19f, .095f, .40f, .22f, .3f, .65f); }
        // The trousers begin as a skirt over the hips.
        for (int i = 0; i < 11; i++) { float turn = (i + .5f) / 11 * Tau; var o = V(Sin(turn), .1f, Cos(turn)); On(V(0, .95f - .02f * (i & 1), .055f), o, V(o.X * .5f, -1, o.Z * .5f), .20f, .115f, .30f + .14f * (i % 3), .4f, .3f, .7f); }
        for (int s = 0; s < 2; s++)
        {
            Vector3 N(Vector3 v) => Side(v, s); var u = Vector3.Normalize(B.Elbow - B.Shoulder); var f = Vector3.Normalize(B.Wrist - B.Elbow); var arm = new Hold(B.Arm + s, 1);
            // Over the shoulder and down the upper arm.
            foreach (var (o, w, l) in ((Vector3, Vector3, float)[])[(V(-.1f, 1, .3f), V(.9f, -.3f, .25f), .25f), (V(.1f, 1, -.6f), V(.75f, -.6f, -.35f), .23f), (V(.3f, .8f, .9f), V(.7f, -.7f, .45f), .25f), (V(.8f, 1, 0), V(.8f, -.9f, 0), .24f)]) On(N(B.Shoulder), N(o), N(w), l, .120f, .86f, .20f, .9f, .95f, arm);
            foreach (var (t, o, l) in ((float, Vector3, float)[])[(.35f, V(1, .2f, -.4f), .19f), (.40f, V(.8f, .2f, .8f), .22f), (.62f, V(1, .2f, .2f), .20f), (.66f, V(.2f, 0, 1), .22f)]) On(N(B.Shoulder + (B.Elbow - B.Shoulder) * t), N(o), N(u + o * .25f), l, .095f, .60f, .4f, .4f, .8f, arm);
            // The sheaf at the elbow, which points back, and a ragged cuff half way down.
            foreach (var (o, w, l) in ((Vector3, Vector3, float)[])[(V(.5f, .2f, 1), V(.35f, -.25f, 1), .25f), (V(1, .2f, .3f), V(.95f, -.5f, .5f), .21f), (V(-.2f, -.1f, 1), V(-.05f, -.7f, .8f), .20f)]) On(N(B.Elbow + f * .02f), N(o), N(w), l, .095f, .78f, .5f, .5f, .85f);
            for (int i = 0; i < 6; i++) { float turn = i * Tau / 6 + .3f; var o = B.Across * Cos(turn) - B.Palm * Sin(turn); On(N(B.Elbow + f * (.07f + .035f * (i & 1))), N(o), N(f + o * .32f), .165f, .080f, .52f + .10f * (i % 3), .35f, .15f, .8f); }
            // The thigh in three rings, the last of which hangs over the knee.
            var k = Vector3.Normalize(B.Knee - B.Hip); foreach (var (t, many, l) in ((float, int, float)[])[(.22f, 6, .20f), (.50f, 6, .19f), (.76f, 6, .18f)]) for (int i = 0; i < many; i++) { float turn = (i + t) / many * Tau; var o = V(Sin(turn), .05f, Cos(turn)); if (o.X < -.8f && t < .3f) continue; On(N(Vector3.Lerp(B.Hip, B.Knee, t)), N(o), N(k + o * .30f), l, .100f, .36f + .13f * (i % 3), .4f, .25f, .75f); }
        }

        // ---- The head. The mane stands out around the cheeks, and leaves the ears free.
        void Hair(float x, float y, float z, Vector3 out_, Vector3 way, float length, float wide, float tone, float lift, float fall, int side, float neck = 0)
        {
            out_ = Vector3.Normalize(Side(out_, side)); var p = head.Land(B.Head + Side(V(x, y, z), side) + out_ * .2f, -out_, .2f); var n = Vector3.Normalize(head.Normal(p) + out_ * .3f); var root = p.Y < B.Head.Y - .055f && p.Z < B.Head.Z + .01f ? new Hold(B.Jaw, 1) : new Hold(B.Skull, 1); Lock(p, n, Side(way, side), length, wide, tone, root, neck > 0 ? new Hold(root.A, 1 - neck, B.Chest, neck) : root, lift, fall, length > .07f);
        }
        for (int s = 0; s < 2; s++)
        {
            // Cheeks, from the temple to below the chin, and a second row behind them.
            Hair(.05f, -.045f, -.035f, V(1, -.2f, -.2f), V(.85f, -.75f, .10f), .135f, .052f, .97f, .6f, .4f, s); Hair(.045f, -.070f, -.045f, V(.8f, -.7f, -.2f), V(.60f, -1, .0f), .135f, .052f, .90f, .5f, .4f, s); Hair(.05f, -.050f, .02f, V(1, -.4f, .1f), V(.8f, -.8f, .5f), .165f, .065f, .80f, .6f, .4f, s, .25f); Hair(.04f, -.045f, .06f, V(.7f, -.4f, .8f), V(.5f, -.9f, .8f), .18f, .070f, .70f, .6f, .4f, s, .35f);
            Hair(.05f, .035f, .05f, V(.8f, .3f, .6f), V(.75f, -.35f, 1), .17f, .070f, .84f, .6f, .5f, s, .1f); Hair(.03f, .00f, .08f, V(.4f, 0, 1), V(.3f, -.8f, 1), .19f, .075f, .74f, .6f, .5f, s, .35f);
            // From the crown it falls forward over the brow and the eyes. One end leaves a gap through which an eye gleams.
            Hair(.012f, .105f, -.045f, V(.2f, 1, -.5f), V(.18f, -.45f, -1), .135f, .044f, .95f, .20f, 1.25f, s); Hair(.034f, .092f, -.040f, V(.5f, 1, -.5f), V(.42f, -.55f, -.9f), s == 0 ? .150f : .115f, .042f, .88f, .20f, 1.25f, s); Hair(.050f, .070f, -.035f, V(.8f, .7f, -.5f), V(.70f, -.75f, -.6f), .125f, .042f, .96f, .25f, 1.2f, s);
            Hair(.020f, .110f, .00f, V(.3f, 1, .1f), V(.7f, .15f, .8f), .150f, .060f, .92f, .5f, .7f, s); Hair(.024f, .112f, -.018f, V(.35f, 1, -.1f), V(.55f, .2f, .75f), .120f, .060f, .90f, .18f, .5f, s); Hair(.045f, .085f, .03f, V(.7f, .8f, .4f), V(.85f, -.1f, .8f), .150f, .060f, .82f, .5f, .7f, s);
            // Brows that grow past the temples.
            Hair(.030f, .034f, -.09f, V(.2f, .1f, -1), V(1, .22f, -.35f), .105f, .026f, .98f, .5f, .25f, s);
        }
        Hair(0, .112f, -.02f, V(0, 1, -.2f), V(.1f, .35f, 1), .15f, .060f, .97f, .6f, .7f, 1); Hair(0, .105f, -.050f, V(0, 1, -.6f), V(-.12f, -.35f, -1), .110f, .040f, .98f, .25f, 1.2f, 1); Hair(0, .06f, .08f, V(0, .4f, 1), V(0, -.4f, 1), .20f, .080f, .88f, .6f, .6f, 1, .2f);
        // The beard in three points.
        for (int i = 0; i < 5; i++) { float x = (i - 2) * .013f; seed++; var p = head.Land(B.Head + SatoriClay.Dropped(V(x * 1.3f, -.076f + .25f * Abs(x), -.080f)) with { Z = -.25f }, Vector3.UnitZ, .3f); var jaw = new Hold(B.Jaw, 1); Lock(p, head.Normal(p), V(x * 9, -1, -.25f), .17f - .035f * Abs(i - 2), .040f, .96f - .08f * (i & 1), jaw, jaw, .25f, .4f, false); }
        return flesh;
    }

    /// <summary>Four long locks of few thin hairs. They cling together at the root and part toward the ends, and between them one sees through.</summary>
    public static Atlas Locks()
    {
        const int kinds = 4, wide = 128, high = 512; var pixels = new byte[wide * kinds * high * 4]; var much = new float[wide * kinds * high]; var tone = new float[much.Length];
        for (int kind = 0; kind < kinds; kind++)
        {
            var random = new Random(kind * 47 + 11); float D() => random.NextSingle();
            for (int h = 0; h < 30; h++)
            {
                float root = .5f + (D() - .5f) * .62f, end = .5f + ((h % 3 - 1) * .24f) + (D() - .5f) * .30f, length = .45f + .55f * Sqrt(D()), wave = (D() - .5f) * .16f, phase = D() * Tau, dark = .45f + .55f * D(), thick = 1.5f + 1.5f * D();
                for (int y = 0; y < length * high; y++)
                {
                    float t = y / (length * high), x = (float.Lerp(root, end, t) + wave * Sin(t * 6 + phase) * t) * wide, r = thick * (1 - .72f * t * t);
                    for (int i = (int)(x - r - 1); i <= x + r + 1; i++) { if (i < 2 || i >= wide - 2) continue; float a = Math.Clamp(r - Abs(i + .5f - x) + .5f, 0, 1); int at = y * wide * kinds + kind * wide + i; if (a > much[at]) { much[at] = a; tone[at] = dark; } }
                }
            }
        }
        for (int i = 0; i < much.Length; i++) { pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = (byte)(255 * (much[i] > 0 ? tone[i] : .7f)); pixels[i * 4 + 3] = (byte)(255 * much[i]); }
        return new(wide * kinds, high, pixels);
    }

    internal static Flesh Mesh(List<(Vector3[] Points, Vector3 Side, float Width, Vector4 Color, Hold Hold)> cards)
    {
        var flesh = new Flesh(); foreach (var (points, side0, width, color, hold) in cards.OrderBy(c => c.Color.Y).ThenBy(c => c.Points[0].X))
        {
            int first = flesh.Vertices.Count, n = points.Length - 1, kind = (int)(color.Y * 977) % 4; var side = side0; float left = kind / 4f + .004f, right = (kind + 1) / 4f - .004f; if (color.Y * 53 % 1 > .5f) (left, right) = (right, left);
            for (int k = 0; k <= n; k++)
            {
                var way = Vector3.Normalize(points[Math.Min(k + 1, n)] - points[Math.Max(k - 1, 0)]); side = Vector3.Normalize(side - way * Vector3.Dot(side, way)); var up = Vector3.Cross(side, way); float t = k / (float)n, half = width * .5f * (.45f + 1.3f * t - 1.05f * t * t);
                for (int c = -1; c <= 1; c += 2) flesh.Put(new(points[k] + side * c * half, Vector3.Normalize(up + side * c * .55f), color with { W = t }, new(float.Lerp(left, right, c * .5f + .5f), t)), hold); if (k == 0) continue; uint a = (uint)(first + (k - 1) * 2), b = a + 1, d = a + 2, e = a + 3; flesh.Indices.AddRange([a, b, e, a, e, d]);
            }
        }
        return flesh;
    }
}
