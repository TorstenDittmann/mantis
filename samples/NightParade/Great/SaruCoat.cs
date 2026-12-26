using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>
/// The hair of Sarugami where one sees it, in large locks: a mane that stands round the red face like the rays of the sun on an old banner, brows like horns, a combed beard down to the belt,
/// and brown sheaves over the wrists. Its thirty monkeys have a brown cape and a small wreath of the same kind.
/// Vertex color: x from brown (0) to white (1), y a number of the lock, z how open to the light, w the way along the lock, and 2 more where the end is gilded.
/// </summary>
internal static class SaruCoat
{
    private sealed class Comb(Flesh flesh, Flesh? shade, int rings)
    {
        private int _seed; public float D(int k) => (_seed * 97.13f + k * 31.7f) * .6180339f % 1;
        public void Lock(Vector3 p, Vector3 n, Vector3 way, float length, float wide, float tone, Hold root, Hold tip, float lift, float fall, bool gilded = false, int pair = 0, float open = .9f, float sway = .5f)
        {
            _seed++; way = Vector3.Normalize(way); way = Vector3.Normalize(way - n * Vector3.Dot(way, n) * .6f); var side = Vector3.Normalize(Vector3.Cross(way, n)); float dice = D(3), bend = (D(2) - .5f) * sway;
            void Leaf(Vector3 q, Vector3 go, float turn, float long_, float broad, float white, float own, int parts) => ApeCoat.Leaf(flesh, parts, q, n, go, lift, fall, turn, long_, broad, own, (more, _, a) => new(Math.Clamp(white + more, .02f, .98f), own, open, a * .98f + (gilded ? 2 : 0)), root, tip);
            Leaf(p - n * wide * .10f, way, bend, length, pair > 0 ? wide * .75f : wide, tone, dice, rings); if (shade != null) ApeCoat.Leaf(shade, 2, p - n * wide * .10f, n, way, lift, fall, bend, length * .92f, wide * .8f, .5f, (_, _, _) => default, root, tip);
            for (int k = 0; k < pair; k++) { float s = k == 0 == D(5) > .5f ? 1 : -1; Leaf(p + side * s * wide * .27f - n * wide * .14f, Vector3.Normalize(way + side * s * (.12f + .14f * D(6 + k))), bend + s * .2f, length * (.60f + .28f * D(8 + k)), wide * (.42f + .14f * D(14 + k)), tone - .08f - .12f * k, D(16 + k), Math.Max(2, rings - 1)); }
        }
    }
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static Flesh Grow(Clay head, Clay body, float fine, Flesh shade)
    {
        var flesh = new Flesh(); var c = new Comb(flesh, shade, fine > 3 ? 3 : fine > 1.5f ? 4 : 6); int pair = fine > 3 ? 0 : fine > 1.5f ? 1 : 2; var skull = new Hold(S.Skull, 1); var jaw = new Hold(S.Jaw, 1);
        (Vector3 P, Vector3 N) Lands(Vector3 q, Vector3 out_) { out_ = Vector3.Normalize(out_); var p = head.Land(SaruClay.Out(q) + out_ * .3f, -out_, .3f); return (p, head.Normal(p)); }
        // ---- Three wheels of rays, the front one white with gilded ends, the last one brown. No ray grows under the chin, where the beard is.
        foreach (var (many, z, back, length, wide, tone, shift, gilded) in ((int, float, float, float, float, float, float, bool)[])[(17, -.020f, .10f, .235f, .070f, .97f, .5f, true), (16, .010f, .30f, .270f, .080f, .70f, 0, false), (14, .045f, .62f, .285f, .095f, .34f, .5f, false)])
            for (int i = 0; i < many; i++)
            {
                float a = ((i + shift + .2f * (c.D(9) - .5f)) / (many - 1 + 2 * shift) * 2 - 1) * 2.45f, low = Smooth(1.5f, 2.4f, Abs(a)), high = Smooth(.7f, 0, Abs(a)); var out_ = V(Sin(a), Cos(a), 0); var (p, n) = Lands(V(0, -.012f, z + .012f * high), out_); var root = p.Y < B.Head.Y - .07f ? new Hold(S.Jaw, .5f, S.Skull, .5f) : skull;
                c.Lock(p, Vector3.Normalize(V(-out_.X * .25f, -out_.Y * .25f, -1)), out_ * (1 - back * .4f) + V(0, -.25f * low, back), length * (.86f + .20f * (i & 1) + .10f * high) * (1 - .10f * low), wide, tone - .06f * (i & 1), root, back > .5f ? ApeCoat.Mix(root, new(S.Neck, 1), .3f) : root, .10f, .10f + .35f * low, gilded, back > .2f ? Math.Min(1, pair) : 0, .95f, .25f);
            }
        // The back of the head and the nape.
        for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) { float x = (i - 2.5f + .5f * (r & 1)) / 2.5f; var (p, n) = Lands(V(x * .030f, .055f - .055f * r, .04f), V(x * .9f, .75f - .75f * r, 1)); c.Lock(p, n, V(x * .8f, .35f - .75f * r, .7f), .25f + .03f * r, .100f, .30f - .08f * r + .08f * (i & 1), skull, r == 2 ? ApeCoat.Mix(skull, new(S.Neck, 1), .5f) : skull, .22f, .45f, false, Math.Min(1, pair), .9f, .3f); }
        for (int i = 0; i < 5; i++) { float x = (i - 2) / 2f; var (p, n) = Lands(V(x * .034f, .05f, .0f), V(x * .5f, 1, -.05f)); c.Lock(p, n, V(x * .5f, .8f, .55f), .21f, .080f, .85f - .10f * (i & 1), skull, skull, .2f, .2f, false, 0, .95f, .3f); }
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(float x, float y, float z) => Side(V(x, y, z), s); var (p, n) = Lands(M(.030f, .040f, -.05f), M(.2f, .35f, -1)); c.Lock(p, n, M(1, .85f, -.15f), .165f, .046f, .98f, skull, skull, .45f, -.35f, true); (p, n) = Lands(M(.044f, .034f, -.05f), M(.5f, .3f, -1)); c.Lock(p, n, M(1, .45f, -.05f), .125f, .038f, .90f, skull, skull, .45f, -.2f, true);
            // Whiskers from the pads of the cheeks.
            for (int i = 0; i < 3; i++) { (p, n) = Lands(M(.050f, -.040f - .022f * i, -.030f), M(1, -.15f * i, -.4f)); c.Lock(p, n, M(1, -.45f - .45f * i, -.10f), .165f, .050f, .94f - .06f * i, i < 1 ? skull : jaw, i < 1 ? skull : jaw, .35f, .45f, false, Math.Min(1, pair)); }
            // Forearms: two wheels over each wrist.
            var f = Vector3.Normalize(B.Wrist - B.Elbow); foreach (float t in (float[])[.55f, .70f]) for (int i = 0; i < 6; i++) { float turn = (i + t * 3) / 6 * Tau; var o = Vector3.Normalize(B.Body.Across * Cos(turn) - B.Body.Palm * Sin(turn)); var from = Vector3.Lerp(B.Elbow, B.Wrist, t); var q = body.Land(Side(from + o * .2f, s), Side(-o, s), .2f); c.Lock(q, body.Normal(q), Side(f + o * .22f, s), .095f, .062f, .10f + .08f * (i % 3), body.At(q, .02f).Hold, new(S.Fore + s, 1), .25f, .1f, false, Math.Min(1, pair), .85f); }
        }
        // ---- The beard: seven combed locks, the middle one down to the belt.
        for (int i = 0; i < 7; i++) { float x = (i - 3) / 3f; var p = head.Land(SaruClay.Out(SaruClay.Dropped(V(x * .034f, -.094f + .010f * x * x, -.080f))) with { Z = B.Head.Z - .4f }, Vector3.UnitZ, .5f); c.Lock(p, head.Normal(p), V(x * .35f, -1, -.30f), .40f - .17f * Abs(x), .062f, .97f - .10f * (i & 1), jaw, ApeCoat.Mix(jaw, new(S.Chest, 1), .35f), .20f, .55f, i == 3, 0, .95f, .3f); }
        return flesh;
    }

    /// <summary>A small one: a cape of about forty locks and a wreath, or a third of that from far away.</summary>
    public static Flesh Small(Clay head, Clay body, float fine)
    {
        var flesh = new Flesh(); var c = new Comb(flesh, null, fine < 1.5f ? 3 : 2); float more = fine < 1.5f ? 1 : fine < 3 ? 1.35f : 1.9f; int N(int n) => Math.Max(4, (int)(n / more)); var skull = new Hold(S.Skull, 1);
        void On(Vector3 from, Vector3 out_, Vector3 way, float length, float wide, float tone, float lift = .4f, float fall = .4f) { out_ = Vector3.Normalize(out_); var p = body.Land(from + out_ * .4f, -out_, .4f); var hold = body.At(p, .02f).Hold; c.Lock(p, body.Normal(p), way, length, wide * more, tone, hold, hold, lift, fall, false, 0, .8f); }
        foreach (var (many, y, l, tone) in ((int, float, float, float)[])[(11, .97f, .23f, .10f), (10, 1.12f, .25f, .18f), (10, 1.25f, .25f, .27f)]) for (int i = 0; i < N(many); i++) { float a = (i + y * 5 % 1) / N(many) * Tau; var o = V(Sin(a), .15f, Cos(a)); On(V(0, y, .04f), o, V(o.X * .5f, -1, o.Z * .5f), l, .16f, tone + .10f * (c.D(4) - .5f) + .12f * Smooth(.2f, -.8f, o.Z)); }
        for (int i = 0; i < N(7); i++) { float a = (i + .5f) / N(7) * 2 * 1.9f - 1.9f; On(S.Top + V(0, 0, .03f), V(Sin(a), .8f, Cos(a)), V(Sin(a), -.5f, Cos(a)), .24f, .14f, .36f, .5f, .5f); }
        for (int s = 0; s < 2; s++)
        {
            foreach (var (from, to, at) in ((Vector3, Vector3, float[])[])[(S.Shoulder, S.Elbow, [.1f, .55f]), (S.Elbow, S.Wrist, [.05f, .45f]), (S.Hip, S.Knee, [.25f, .7f]), (S.Knee, S.Ankle, [.2f])]) foreach (float t in at) for (int i = 0; i < N(4); i++) { float a = (i + t) / N(4) * Tau; var way = Vector3.Normalize(to - from); var x = Vector3.Normalize(Vector3.Cross(way, V(.3f, .1f, 1))); var o = x * Cos(a) + Vector3.Cross(x, way) * Sin(a); On(Side(Vector3.Lerp(from, to, t), s), Side(o, s), Side(way + o * .3f, s), .19f, .11f, .12f + .10f * (i & 1), .4f, .2f); }
        }
        for (int i = 0; i < N(15); i++) { float a = ((i + .5f) / N(15) * 2 - 1) * 2.75f; var o = V(Sin(a), Cos(a), 0); var p = head.Land(SaruClay.Out(V(0, -.012f, -.012f)) + o * .3f, -o, .3f); c.Lock(p, Vector3.Normalize(V(-o.X * .2f, -o.Y * .2f, -1)), o + V(0, 0, .45f), .125f + .05f * Abs(Sin(a)), .070f * more, .62f - .22f * Smooth(1, 0, Abs(a)), skull, skull, .15f, .2f, false, 0, .9f, .3f); }
        for (int i = 0; i < 3; i++) { var p = head.Land(SaruClay.Out(V((i - 1) * .02f, .10f, .0f + .03f * (i & 1))), -Vector3.UnitY, .3f); c.Lock(p, head.Normal(p), V((i - 1) * .4f, .1f, 1), .16f, .09f * more, .30f, skull, skull, .3f, .5f); }
        return flesh;
    }
}
