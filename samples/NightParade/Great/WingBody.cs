using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using W = MantisProject.Great.Wings;

namespace MantisProject.Great;

/// <summary>
/// The feathers of the wings, every one a thin bowed blade of its own, made ahead by Art/great/tengu.cs.
/// Color of a vertex: x which of four torn edges it has (whole) and how far across the feather it is, from .05 to .95, y how open to the light, z how far out along it, w what it is (1 long feather, 2 short one, 3 skin) and by its fraction how old it is.
/// UV: metres across from the quill and along it.
/// </summary>
internal static class WingBody
{
    private static readonly Random Dice = new(7);

    /// <summary>The edges: a feather is closed where its hooks hold and splits where one has pulled at it. Four of them, side by side, white, so that they change no color.</summary>
    public static Atlas Edges()
    {
        const int one = 256, many = 4, high = 1024; var pixels = new byte[one * many * high * 4]; Array.Fill(pixels, (byte)255); var random = new Random(12);
        for (int n = 0; n < many; n++)
        {
            // A split runs from the edge inward against the way in which the barbs grow, and it is widest at the edge.
            var splits = Enumerable.Range(0, 5 + 5 * n).Select(_ => (Right: random.Next(2) == 1, At: .22f + .78f * random.NextSingle(), Deep: .12f + .62f * MathF.Pow(random.NextSingle(), 1.6f), Wide: .003f + .010f * random.NextSingle())).ToArray();
            for (int y = 0; y < high; y++) for (int x = 0; x < one; x++)
            {
                float across = (x + .5f) / one * 2 - 1, along = (y + .5f) / high, e = Abs(across), inner = 1 - e; bool there = true; float ragged = .035f * At(new Vector3((along - .10f * e) * 90, n * 9.1f, across > 0 ? 3 : 7)) + .020f * At(new Vector3((along - .10f * e) * 330, n * 5.3f, across > 0 ? 1 : 9)); if (inner < ragged - .012f) there = false;
                foreach (var s in splits) if (s.Right == across > 0 && inner < s.Deep) { float middle = s.At - .13f * inner; if (Abs(along - middle) < s.Wide * (1 - inner / s.Deep)) there = false; }
                if (e < .10f) there = true; pixels[(y * one * many + n * one + x) * 4 + 3] = (byte)(there ? 255 : 0);
            }
        }
        return new(one * many, high, pixels);
    }

    /// <summary>One feather, from its root along its way.</summary>
    /// <param name="front">The side that cuts the air: it is the narrow one.</param>
    /// <param name="lead">How much of the width lies on that side.</param>
    /// <param name="finger">0 round at the end, 1 cut narrow from the middle on, like the longest feathers of a crow.</param>
    internal static void Quill(Flesh flesh, Vector3 root, Vector3 way, Vector3 up, Vector3 front, float length, float wide, float lead, float finger, float bow, float cup, int columns, int rows, Func<float, Hold> hold, Func<float, float> open, int kind, float age, float quill)
    {
        way = Vector3.Normalize(way); up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); front = Vector3.Normalize(front - way * Vector3.Dot(front, way) - up * Vector3.Dot(front, up)); int torn = Dice.Next(4), first = flesh.Vertices.Count; age = Math.Clamp(age, .02f, .95f);
        // How wide it is on either side, from the bare quill to the end.
        float Half(float t, bool on) { float begin = Smooth(.03f, .20f, t), end = Sqrt(Max(0, 1 - Pow(Smooth(on ? .62f : .70f, 1.0f, t) * .995f, 2.2f))), cut = 1 - finger * (on ? .58f : .52f) * Smooth(on ? .42f : .48f, on ? .60f : .66f, t); return Max(.0012f, wide * (on ? lead : 1 - lead) * begin * end * cut); }
        float a = (float)(Dice.NextDouble() * .12 - .06); var side = Vector3.Cross(up, way); if (Vector3.Dot(side, front) < 0) side = -side;
        for (int r = 0; r <= rows; r++)
        {
            float t = r / (float)rows, back = bow * length * t * t, bend = a * length * t * t * .35f, h1 = Half(t, true), h2 = Half(t, false); var middle = root + way * (length * t) - up * back - side * bend;
            for (int c = 0; c <= columns; c++)
            {
                float u = c / (float)columns * 2 - 1; bool on = u < 0; float x = Abs(u), off = x * (on ? h1 : h2), down = cup * (x * x * .8f) * (on ? h1 : h2) - (c * 2 == columns ? quill * (1 - .8f * t) : 0);
                var at = middle + side * (on ? off : -off) - up * down; var n = Vector3.Normalize(up + side * ((on ? 1 : -1) * cup * 1.6f * x + (on ? .10f : -.10f)) + way * (2 * bow * t)); if (c * 2 == columns) n = Vector3.Normalize(up + way * (2 * bow * t));
                flesh.Put(new(at, n, new(torn + .5f + .45f * u, open(t) * (1 - .15f * x), t, kind + age), new(on ? off : -off, length * t)), hold(t));
            }
        }
        // Which way round, so that its face is on the side of up.
        bool turned = Vector3.Dot(Vector3.Cross(-side, way), up) < 0; int w = columns + 1;
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) { uint p = (uint)(first + r * w + c), q = p + (uint)w; if (turned) flesh.Indices.AddRange([p, q, q + 1, p, q + 1, p + 1]); else flesh.Indices.AddRange([p, p + 1, q + 1, p, q + 1, q]); }
    }

    /// <param name="fine">1 up close, 2 across a yard and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        int Few(int near, int middle, int far) => fine > 3 ? far : fine > 1.5f ? middle : near; var long_ = new Flesh(); var small = new Flesh(); var skin = new Flesh();
        for (int s = 0; s < 2; s++)
        {
            int first = s * W.Side_; Vector3 M(Vector3 v) => Side(v, s); (Vector3 At, Vector3 Y, Vector3 Z) B(int bone) { var (at, turn) = W.Bind[first + bone]; return (at, Vector3.Transform(Vector3.UnitY, turn), Vector3.Transform(Vector3.UnitZ, turn)); }
            var tip = M(Vector3.UnitX);
            for (int i = 0; i < W.Feathers; i++)
            {
                var (_, _, length, wide) = W.Plan[i]; int bone = first + W.Feather + i * 2; var (root, way, face) = B(W.Feather + i * 2); var front = i < W.Primaries ? Vector3.Normalize(tip * .6f - Vector3.UnitZ) : Vector3.Normalize(tip); float finger = Smooth(6.5f, 4f, i), old = Dice.NextSingle() * .88f; length *= .97f + .06f * Dice.NextSingle();
                // Two have broken off in three hundred years, and one on the left has grown back white.
                if (s == 1 && i == 13 || s == 0 && i == 4) length *= .74f; if (s == 0 && i == 12) old = .945f;
                Quill(long_, root - way * .03f, way, face, front, length, wide, i < W.Primaries ? .30f : .38f, finger, .030f + .02f * (1 - finger), .22f, Few(8, 4, 2), Few(18, 9, 4), t => { float k = Smooth(W.Bends - .22f, W.Bends + .22f, t); return new(bone, 1 - k, bone + 1, k); }, t => .35f + .65f * Smooth(.10f, .55f, t), 1, old, .0035f);
                // Four rows of short ones over its root, and two below.
                var (at, go, up) = B(W.Covert + i * W.Rows); int row1 = first + W.Covert + i * W.Rows, row2 = row1 + 1; int next = Math.Min(i + 1, W.Feathers - 1); float grows = length / 1.3f;
                void Short(Vector3 from, Vector3 way, Vector3 up, float length, float wide, Hold hold, float open) => Quill(small, from, Vector3.Normalize(way + tip * ((length < .2f ? .42f : .10f) * (Dice.NextSingle() - .5f))), up, front, length * (.92f + .16f * Dice.NextSingle()), wide, .46f, 0, .06f, .30f, Few(4, 2, 2), Few(7, 4, 2), _ => hold, t => open * (.45f + .55f * Smooth(.15f, .75f, t)), 2, Dice.NextSingle() * .9f, .0014f);
                if (true) Short(root + face * .012f, way, Vector3.Normalize(up + way * -.03f), .47f * grows, wide * .92f, new(bone, .85f, row1, .15f), 1);
                Short(root - face * .014f, way, -face, .40f * grows, wide * .85f, new(bone, 1), .8f); if (fine < 3) Short(root - face * .026f - go * .05f, go, -up, .24f, .13f, new(row1, 1), .8f);
                for (int half = 0; half < Few(2, 1, 1); half++)
                {
                    var (at2, go2, up2) = B(W.Covert + next * W.Rows); var from = Vector3.Lerp(at, at2, half * .5f); int own = half == 0 ? row1 : first + W.Covert + next * W.Rows; var h = new Hold(row1, 1 - half * .5f, own, half * .5f + .001f);
                    Short(from + up * .010f, Vector3.Lerp(go, go2, half * .5f), Vector3.Normalize(up - go * .06f), .27f, .125f, h, 1);
                    var (bt, bo, bu) = B(W.Covert + i * W.Rows + 1); var (bt2, bo2, _) = B(W.Covert + next * W.Rows + 1); int own2 = first + W.Covert + next * W.Rows + 1, limb = first + W.Plan[i].Bone; var g = new Hold(row2, 1 - half * .5f, own2, half * .5f + .001f); var start = Vector3.Lerp(bt, bt2, half * .5f); var way2 = Vector3.Lerp(bo, bo2, half * .5f);
                    // Over the front edge they become as small as scales.
                    for (int r = 0; r < Few(5, 4, 2); r++) { float k = r / (Few(5, 4, 2) - 1f), round = -.35f + 1.9f * k; var (sin, cos) = SinCos(round); var ahead = -Vector3.Normalize(bo); var o = ahead * (sin * .045f + .012f * r) + bu * ((cos - 1) * .045f + .006f); var n = Vector3.Normalize(bu * Max(cos, .05f) + ahead * sin); for (int two = 0; two < Few(2, 1, 1); two++) Short(start + o + M(new(.022f * (two - .5f) + .02f * (Dice.NextSingle() - .5f), .008f * (Dice.NextSingle() - .5f), .012f * (Dice.NextSingle() - .5f))), Vector3.Normalize(way2 - n * Vector3.Dot(way2, n) * .9f + bu * (.02f + .3f * Max(0, sin) * (r > 2 ? 1 : .2f))), Vector3.Normalize(n + bu * .15f), float.Lerp(.190f, .100f, k), float.Lerp(.088f, .060f, k), r > 1 ? new Hold(limb, r > 2 ? .65f : .4f, row2, r > 2 ? .35f : .6f) : g, 1); }
                }
            }
            // Feathers from the spine over the shoulder, which close the gap between back and wing.
            var (ca, cw, cu) = B(W.Scapular); for (int r = 0; r < 4; r++) for (int i = 0; i < Few(9, 6, 4); i++) { float k = i / (Few(9, 6, 4) - 1f), l = .52f - .11f * r + .06f * Dice.NextSingle(); var from = ca + tip * float.Lerp(-.115f, .245f, k) - cw * (.050f + .055f * r - .02f * k) + cu * (.030f + .012f * r); float far = Smooth(.5f, 1, k) * .6f; Quill(small, from, Vector3.Normalize(cw + tip * (.10f * (k - .4f) + .16f * (Dice.NextSingle() - .5f)) - cu * .05f), Vector3.Normalize(cu + tip * (.35f * (k - .3f))), tip, l, .150f - .02f * r, .48f, 0, .10f, .3f, Few(4, 2, 2), Few(8, 5, 3), _ => new(first + W.Scapular, 1 - far, first + W.Covert + (W.Feathers - 1) * W.Rows, far), t => .4f + .6f * Smooth(.1f, .7f, t), 2, Dice.NextSingle() * .85f, .0018f); }
            // A knot of small ones over the wrist, where the wing is bent double.
            var (wa, wy, wz) = B(W.Hand); for (int i = 0; i < Few(46, 24, 10); i++) { float a = Dice.NextSingle() * Tau, o = Sqrt(Dice.NextSingle()); var (sin, cos) = SinCos(a); var from = wa + tip * (cos * .11f * o) - Vector3.UnitZ * (sin * .055f * o + .01f) + wz * (.050f - .020f * o); Quill(small, from, Vector3.Normalize(Vector3.UnitZ + tip * (.5f * (Dice.NextSingle() - .2f)) + wz * .06f), Vector3.Normalize(wz - Vector3.UnitZ * (.5f * sin * o)), tip, .13f + .05f * Dice.NextSingle(), .075f, .48f, 0, .14f, .35f, Few(4, 2, 2), Few(6, 4, 2), _ => new(first + W.Hand, .5f, first + W.Fore, .5f), t => .5f + .5f * Smooth(.1f, .7f, t), 2, Dice.NextSingle() * .85f, .0012f); }
            // The thumb of the wing: four stiff feathers that a bird lifts when it is about to fall.
            var (ta, tw, tu) = B(W.Alula); for (int i = 0; i < 4; i++) Quill(small, ta + tw * (.02f * i) + tu * (.036f - .004f * i) - Vector3.UnitZ * .035f, Vector3.Normalize(tw + Vector3.UnitZ * (.10f + .09f * i)), tu, -Vector3.UnitZ, .36f - .05f * i, .075f, .34f, .2f, .03f, .25f, 4, Few(9, 5, 3), _ => new(first + W.Alula, 1), t => .5f + .5f * t, 1, Dice.NextSingle() * .8f, .002f);
            // What carries them, and shows nowhere but at the shoulder.
            var joints = new[] { M(new(.03f, -.02f, .06f)), W.Bind[first + W.Upper].At, W.Bind[first + W.Fore].At, W.Bind[first + W.Hand].At, W.Bind[first + W.Hand].At + B(W.Hand).Y * W.HandLong }; int[] bones = [W.Root, first + W.Upper, first + W.Fore, first + W.Hand]; float[] thick = [.085f, .072f, .056f, .040f, .012f];
            for (int k = 0; k < 4; k++) { int n = k; Vector3 from = joints[k], to = joints[k + 1], y = Vector3.Normalize(to - from), x = Vector3.Normalize(Vector3.Cross(y, Vector3.UnitY)), z = Vector3.Cross(x, y); skin.Sheet(Few(12, 8, 5), Few(6, 4, 2), true, (u, v) => { var (sin, cos) = SinCos(u * Tau); return Vector3.Lerp(from, to, v) + (x * cos + z * (sin * .72f)) * float.Lerp(thick[n], thick[n + 1], v); }, (_, v) => v < .3f && n > 0 ? new(bones[n], .5f + v / .6f, bones[n - 1], .5f - v / .6f) : new(bones[n], 1), (u, v) => new(.5f, .3f, v, 3.2f), new(.3f, .6f)); }
        }
        return [long_.Part("long"), small.Part("small"), skin.Part("arm")];
    }
}
