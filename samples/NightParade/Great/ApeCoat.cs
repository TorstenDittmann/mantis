using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;

namespace MantisProject.Great;

/// <summary>
/// The coat of the giant ape: a dark short pelt, and over it large locks, white as straw in the snow around head and shoulders, so that from behind it looks
/// like somebody in a rain cape. A lock holds on to the bones where it grows, and the cape swings on chains of its own.
/// </summary>
internal static class ApeCoat
{
    private const int Kinds = 4;

    /// <summary>For the smaller beasts: four tufts side by side, with their roots at the top. Red varies the hairs, alpha cuts them out.</summary>
    public static Atlas Tufts()
    {
        const int Wide = 256, High = 1024; var pixels = new byte[Wide * Kinds * High * 4]; var much = new float[Wide * Kinds * High]; var tone = new float[much.Length];
        for (int kind = 0; kind < Kinds; kind++)
        {
            var random = new Random(kind * 31 + 5); int hairs = 84;
            for (int h = 0; h < hairs; h++)
            {
                // Hairs gather in two or three points, and some leave the tuft.
                float root = (h + random.NextSingle()) / hairs * .92f + .04f, point = (random.Next(3) + .5f) / 3 * .62f + .19f + (random.NextSingle() - .5f) * .10f, end = float.Lerp(root, point, .55f + .35f * random.NextSingle()), length = .42f + .58f * Sqrt(random.NextSingle()), wave = (random.NextSingle() - .5f) * .10f, phase = random.NextSingle() * Tau, dark = .35f + .65f * random.NextSingle(), thick = 1.35f + 1.35f * random.NextSingle();
                for (int y = 0; y < length * High; y++)
                {
                    float t = y / (length * High), x = (float.Lerp(root, end, t * t * (1.6f - .6f * t)) + wave * Sin(t * 5 + phase) * t) * Wide, r = thick * (1 - .80f * t * t) + .12f;
                    for (int i = (int)(x - r - 1); i <= x + r + 1; i++) { if (i < 1 || i >= Wide - 1) continue; float a = Math.Clamp(r - Abs(i + .5f - x) + .5f, 0, 1); int at = y * Wide * Kinds + kind * Wide + i; if (a > much[at]) { much[at] = a; tone[at] = dark * (.80f + .20f * Sqrt(Max(0, 1 - (i + .5f - x) * (i + .5f - x) / (r * r)))); } }
                }
            }
        }
        for (int i = 0; i < much.Length; i++) { pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = (byte)(255 * (much[i] > 0 ? tone[i] : .55f)); pixels[i * 4 + 3] = (byte)(255 * much[i]); }
        return new(Wide * Kinds, High, pixels);
    }

    // ---------------------------------------------------------------- the painted coat

    /// <summary>Hair at the face stays with the skull or the jaw. Only what grows at the back follows the neck.</summary>
    private static Hold OnFace(Vector3 q, Hold hold) => q.Z > .05f ? hold : hold.Of(Jaw) > .4f ? new(Jaw, 1) : new(Skull, 1);

    /// <summary>The short pelt on the body: 0 dark umber, 1 straw. The back has gone grey, and breast and belly are paler than the arms.</summary>
    private static float BodyTone(Vector3 p)
    {
        float back = Smooth(.10f, .28f, p.Z) * Smooth(1.0f, 1.3f, p.Y) * Smooth(.36f, .20f, Abs(p.X)), front = Smooth(-.12f, -.26f, p.Z) * Smooth(.30f, .20f, Abs(p.X)) * Smooth(1.05f, 1.2f, p.Y); return .08f + .18f * back + .16f * front;
    }

    /// <summary>Head, chest, belly, two arms and two legs.</summary>
    public const int Regions = 7;

    private static int Region(in Hold hold, Vector3 p)
    {
        int bone = hold.A; float best = hold.a; foreach (var (b, w) in ((int, float)[])[(hold.B, hold.b), (hold.C, hold.c), (hold.D, hold.d)]) if (w > best) (bone, best) = (b, w);
        return bone is >= Arm and < Thigh ? ApeBody.InArm + bone % 2 : bone is >= Thigh and < Thumb ? ApeBody.InLeg + bone % 2 : p.Y > 1.42f ? ApeBody.InChest : ApeBody.InBelly;
    }

    /// <summary>One lock or one broad feather: a solid leaf with a ridge above and one below, narrow at the root and with one long point. The coordinates are metres, along it first.</summary>
    /// <param name="paint">The colour of a point: how much lighter this side is, how far across it lies from -1 to 1, and how far along from 0 to 1.</param>
    public static void Leaf(Flesh flesh, int n, Vector3 at, Vector3 normal, Vector3 way, float lift, float fall, float sway, float length, float wide, float dice, Func<float, float, float, Vector4> paint, Hold root, Hold tip)
    {
        var side = Vector3.Normalize(Vector3.Cross(way, normal)); int first = flesh.Vertices.Count; float along = 0;
        for (int k = 0; k <= n; k++)
        {
            float t = k / (float)n; var go = Vector3.Normalize(way + normal * lift * (1 - 1.1f * t) + side * sway * (t - .35f) + new Vector3(0, -fall * t * t, 0)); var s = Vector3.Normalize(side - go * Vector3.Dot(side, go)); var up = Vector3.Cross(s, go);
            // Narrow at the root, broad before the middle, and then one long point.
            float w = wide * .5f * (t < .42f ? .60f + .40f * Smooth(0, .42f, t) : Pow(Max(0, 1 - (t - .42f) / .58f), .90f)), high = w * .62f; var hold = Mix(root, tip, Smooth(.12f, .85f, t)); Vector3 left = at - s * w, right = at + s * w, ridge = at + up * high + s * w * (.30f * (dice - .5f)), under = at - up * high * .45f;
            void Put(Vector3 q, Vector3 m, float more, float x) => flesh.Put(new(q, Vector3.Normalize(m), paint(more, x, t), new(along, x * w + dice * 7)), hold);
            Vector3 nl = up * .9f - s * .75f, nr = up * .9f + s * .75f; Put(left, nl, -.05f, -1); Put(ridge, nl, -.02f, 0); Put(ridge, nr, .06f, 0); Put(right, nr, .03f, 1); Put(right, -up, -.18f, 1); Put(under, -up, -.18f, 0); Put(left, -up, -.18f, -1);
            if (k > 0) for (int c = 0; c < 6; c++) if (c is 0 or 2 or 4 or 5) { uint a = (uint)(first + (k - 1) * 7 + c), b = a + 1, d = a + 7, e = d + 1; flesh.Indices.AddRange([a, e, b, a, d, e]); }
            at += go * length / n; along += length / n;
        }
    }

    /// <summary>
    /// The coat in about a hundred and thirty large locks over a short pelt. Each lock is a solid leaf with a ridge and a point, and most have a smaller one beside
    /// them. They lie over each other like the straw of a rain cape: pale over head and shoulders, dark at elbows, wrists, hips and heels.
    /// </summary>
    /// <param name="resting">Takes places on top of the cape where a leaf stays, with the way out of the hair.</param>
    /// <param name="shade">Takes the large locks once more, a little smaller, to throw the shadow.</param>
    public static Flesh[] Grow(Clay head, Clay body, float fine, List<(Vector3 At, Vector3 Out, Vector3 Way, Hold Hold, float Dice)> resting, Flesh shade)
    {
        var regions = Enumerable.Range(0, Regions).Select(_ => new Flesh()).ToArray(); int rings = fine > 3 ? 3 : fine > 1.5f ? 5 : 7, seed = 0; float R(int k) => (seed * 97.13f + k * 31.7f) * .6180339f % 1; Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---- The pelt itself, cut into its regions
        {
            var skin = body.Skin(fine > 3 ? .075f : fine > 1.5f ? .046f : .032f, p => p.Y > .13f); var holds = skin.At.Select(p => body.At(p, .035f).Hold).ToArray(); var part = skin.At.Select((p, i) => Region(holds[i], p)).ToArray(); var put = new Dictionary<(int, int), uint>();
            uint Of(int r, int i)
            {
                if (put.TryGetValue((r, i), out uint n)) return n; var (p, q) = (skin.At[i], skin.Normal[i]); float open = ApeBody.Light(body, p, q, .12f); return put[(r, i)] = (uint)regions[r].Put(new(p, q, new(BodyTone(p), .5f, r + .02f + .88f * open, 1), new(p.Y, p.X + p.Z)), holds[i]);
            }
            for (int i = 0; i < skin.Faces.Length; i += 3) { int a = (int)skin.Faces[i], b = (int)skin.Faces[i + 1], c = (int)skin.Faces[i + 2], r = part[a] == part[b] ? part[a] : part[c]; regions[r].Indices.AddRange([Of(r, a), Of(r, b), Of(r, c)]); }
        }

        void Leafy(Flesh flesh, int n, Vector3 p, Vector3 normal, Vector3 way, float lift, float fall, float sway, float length, float wide, float tone, float dice, float light, Hold root, Hold tip) =>
            Leaf(flesh, n, p - normal * .035f, normal, way, lift, fall, sway, length, wide, dice, (more, _, t) => new(Math.Clamp(tone + more, .02f, .98f), dice, light, t), root, tip);
        void Lock(Vector3 p, Vector3 normal, Vector3 way, float length, float wide, float tone, int part, Hold root, Hold tip, float lift = .45f, float fall = .5f, bool pair = true, float open = .9f)
        {
            seed++; way = Vector3.Normalize(way); way = Vector3.Normalize(way - normal * Vector3.Dot(way, normal) * .8f); var side = Vector3.Normalize(Vector3.Cross(way, normal)); float l = length * (.88f + .26f * R(1)), sway = (R(2) - .5f) * .9f, dice = R(3), light = part + .02f + .88f * open;
            // Three strands grow from one root. The middle one lies on top and is the longest, so that the end is ragged as of wet straw.
            float t = tone + .10f * (R(4) - .5f), whole = fine > 3 || !pair ? 1 : .70f; Leafy(regions[part], rings, p, normal, way, lift, fall, sway, l, wide * whole, t, dice, light, root, tip); Leafy(shade, 3, p - normal * .012f, normal, way, lift, fall, sway, l * .94f, wide * .82f, 0, .5f, 0, root, tip);
            if (pair && fine < 3) for (int k = 0; k < (fine > 1.5f ? 1 : 2); k++) { float s = k == 0 == R(5) > .5f ? 1 : -1; Leafy(regions[part], rings - 1, p + side * s * wide * .27f - normal * .010f, normal, Vector3.Normalize(way + side * s * (.10f + .12f * R(6 + k))), lift * (.8f + .4f * R(10 + k)), fall, sway * .5f + s * (.15f + .3f * R(12 + k)), l * (.66f + .26f * R(8 + k)), wide * (.44f + .12f * R(14 + k)), t - .06f - .10f * k, R(16 + k), light, root, tip); }
        }

        // ---- The cape: three rows over neck, shoulders and back, longest behind. The locks of the mane carry the tips.
        (Vector3, Vector3) Trunk(Vector3 from, Vector3 out_, float far = 1.1f) { var p = body.Land(from + out_ * far, -out_, far); return (p, body.Normal(p)); }
        (Hold Root, Hold Tip) Hung(Vector3 p, float a) { float place = Math.Clamp(a / 2.55f, -1, 1) * ((ManeChains - 1) / 2f) + (ManeChains - 1) / 2f; int l = Math.Min((int)place, ManeChains - 2); float mix = place - l; var root = body.At(p, .05f).Hold; float all = root.a + root.b + root.c + root.d, arm = (root.Of(Arm) + root.Of(Arm + 1)) / all;
            // What grows on the arm goes up with it, or a raised arm would pull the lock into a wire.
            return (root, Mix(new Hold(Mane + l * 2 + 1, 1 - mix, Mane + l * 2 + 3, mix), new Hold(p.X < 0 ? Arm : Arm + 1, 1), Smooth(.15f, .5f, arm))); }
        foreach (var (count, lean, high, most, length, wide, tone, shift) in ((int, float, float, float, float, float, float, float)[])[(11, -.10f, -.14f, 2.30f, .58f, .27f, .58f, 0), (12, .32f, -.04f, 2.75f, .54f, .26f, .70f, .5f), (12, .72f, .04f, 2.90f, .48f, .23f, .82f, 0), (9, 1.05f, .10f, 2.95f, .44f, .21f, .92f, 0)])
            for (int i = 0; i < count; i++)
            {
                float a = ((i + .5f + (R(9) - .5f) * .35f) / count * 2 - 1) * most, back = Smooth(2.4f, .5f, Abs(a)); var (s, c) = SinCos(a); var (e, f) = SinCos(lean); var (p, n) = Trunk(Top + V(0, high, .04f), V(s * f, e, c * f)); var (root, tip) = Hung(p, a);
                Lock(p, n, V(s * .55f, -1, c * .55f), length * (.72f + .42f * back), wide * (.85f + .30f * back), tone - .10f * (1 - back) * R(10), ApeBody.InChest, root, tip, .26f, .45f);
                if (fine < 3 && lean > 0 && Abs(a) < 1.9f && seed % 5 == 0) resting.Add((p + n * .085f + V(s * .05f, -.10f, c * .05f), n, V(0, -1, 0), Mix(root, tip, .5f), R(11)));
            }

        // ---- Head: a ruff around the face with the largest locks at the cheeks, a second one behind it, and a crest that lies back.
        void Ruff(float round, float z, float length, float wide, float back, float tone, float drop = 0)
        {
            for (int side = 0; side < (round is 0 or 180 ? 1 : 2); side++)
            {
                float a = round * PI / 180 * (side == 0 ? -1 : 1); var out_ = V(Sin(a), Cos(a), 0); var p = head.Land(Head + V(0, 0, z) + out_ * .5f, -out_, .5f); var n = Vector3.Normalize(head.Normal(p) + out_ * .3f); var q = p - Head; var hold = OnFace(q, head.At(p, .03f).Hold); float far = Smooth(.02f, .14f, q.Z);
                var tip = far > 0 ? new Hold(hold.A, hold.a * (1 - .45f * far) + .001f, Chest, .45f * far) : hold; if (far == 0) tip = hold; seed += side; Lock(p, n, out_ * (1 - back) + V(0, -drop, back), length * (side == 0 ? .94f : 1.05f), wide, tone, ApeBody.InHead, hold, tip, .55f, .25f + drop);
            }
        }
        Ruff(180, -.10f, .30f, .17f, .10f, .90f, .8f); Ruff(152, -.06f, .30f, .15f, .30f, .82f, .5f); Ruff(127, -.03f, .36f, .17f, .42f, .90f, .35f); Ruff(101, -.02f, .43f, .19f, .45f, .97f, .20f); Ruff(74, -.02f, .33f, .15f, .55f, .86f); Ruff(48, -.035f, .30f, .15f, .66f, .92f); Ruff(21, -.045f, .30f, .14f, .74f, .84f);
        Ruff(116, .07f, .46f, .20f, .60f, .70f, .55f); Ruff(84, .07f, .46f, .20f, .66f, .74f, .25f); Ruff(54, .06f, .46f, .20f, .74f, .80f, .05f); Ruff(20, .05f, .44f, .18f, .78f, .76f);
        Ruff(96, .15f, .52f, .22f, .62f, .60f, .8f); Ruff(50, .16f, .54f, .22f, .70f, .66f, .6f); Ruff(0, .17f, .56f, .22f, .75f, .70f, .4f);
        Ruff(0, -.100f, .30f, .14f, .42f, .97f, -.35f); Ruff(16, -.090f, .30f, .14f, .46f, .88f, -.30f); Ruff(32, -.075f, .30f, .14f, .50f, .94f, -.20f); Ruff(0, .00f, .40f, .14f, .66f, .97f); Ruff(0, .09f, .44f, .15f, .60f, .90f);
        // Two white brows that stand up like horns.
        for (int s = 0; s < 2; s++) { Vector3 M(float x, float y, float z) => Side(V(x, y, z), s); var hold = new Hold(Skull, 1); Lock(Head + M(.070f, .108f, -.150f), Vector3.Normalize(M(.1f, .5f, -.8f)), M(.80f, .80f, .10f), .21f, .066f, .98f, ApeBody.InHead, hold, hold, .5f, -.3f, false); Lock(Head + M(.108f, .100f, -.118f), Vector3.Normalize(M(.4f, .5f, -.7f)), M(1, .50f, .25f), .17f, .054f, .94f, ApeBody.InHead, hold, hold, .5f, -.2f, false); }

        // ---- What is dark: the ridge of the back, a short tail, flanks and belly
        (Vector3, Vector3, Hold) At(Vector3 from, Vector3 out_) { var (p, n) = Trunk(from, Vector3.Normalize(out_), .55f); return (p, n, body.At(p, .035f).Hold); }
        void Dark(Vector3 from, Vector3 out_, Vector3 way, float length, float wide, float tone, float lift = .4f, float fall = .4f, int part = -1) { var (p, n, hold) = At(from, out_); Lock(p, n, way, length, wide, tone, part >= 0 ? part : Region(hold, p), hold, hold, lift, fall); }
        foreach (var (y, x, l) in ((float, float, float)[])[(1.50f, .13f, .34f), (1.40f, 0, .36f), (1.27f, .15f, .32f), (1.16f, 0, .34f)]) for (int s = x == 0 ? 1 : 0; s < 2; s++) Dark(Side(V(x, y, .05f), s), Side(V(x * 1.2f, .25f, 1), s), Side(V(.12f, -1, .15f), s), l, .20f, .32f);
        // A skirt of eleven hangs over hips and thighs, or the legs look like those of a man.
        for (int i = 0; i < 11; i++) { float turn = (i + .5f) / 11 * Tau, far = .5f + .5f * Cos(turn); var o = V(Sin(turn), .10f, Cos(turn)); Dark(V(0, 1.10f - .04f * (i & 1), .10f), o, V(o.X * .45f, -1, o.Z * .45f), .38f + .06f * far, .30f - .06f * far, .14f + .10f * (i % 3) + .06f * far, .35f, .3f); }
        Dark(V(0, 1.06f, .15f), V(0, .15f, 1), V(0, .25f, 1), .36f, .17f, .30f, .2f, 1.3f);
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(float x, float y, float z) => Side(V(x, y, z), s); Vector3 N(Vector3 v) => Side(v, s); int arm = ApeBody.InArm + s, leg = ApeBody.InLeg + s;
            Dark(M(0, 1.36f, -.02f), M(1, 0, -.15f), M(.15f, -1, .05f), .34f, .17f, .20f); Dark(M(0, 1.24f, .02f), M(1, 0, .45f), M(.15f, -1, .15f), .32f, .17f, .16f); Dark(M(.10f, 1.10f, .0f), M(.9f, 0, -.7f), M(.2f, -1, -.1f), .28f, .14f, .22f);
            // The cape runs out over each shoulder in four great locks.
            foreach (var (o, w, l) in ((Vector3, Vector3, float)[])[(V(-.15f, 1, .25f), V(.9f, -.25f, .25f), .52f), (V(.0f, 1, -.55f), V(.75f, -.55f, -.35f), .48f), (V(.15f, .8f, .9f), V(.7f, -.7f, .45f), .50f), (V(.7f, 1, 0), V(.8f, -.9f, 0), .46f)]) { var (p, normal, hold) = At(N(Shoulder), N(o)); Lock(p, normal, N(w), l, .25f, .80f, ApeBody.InChest, hold, new(Arm + s, 1), .10f, 1.1f); }
            // The arm: a cape of its own over the shoulder, a sheaf at the elbow that points back, and a cuff over the hand. Below the elbow it is straw, so that a raised arm stands out from rock and trees.
            Vector3 b = Elbow, f = Vector3.Normalize(Fist - Elbow), u = Vector3.Normalize(Elbow - Shoulder);
            Dark(N(Shoulder + u * .20f), M(1, .3f, -.35f), N(u), .36f, .19f, .18f, .4f, .4f, arm); Dark(N(Shoulder + u * .24f), M(1, .2f, .55f), N(u), .38f, .19f, .24f, .4f, .4f, arm); Dark(N(Shoulder + u * .42f), M(.9f, .4f, .1f), N(u), .36f, .17f, .30f, .4f, .4f, arm);
            foreach (var (o, w, l, wide) in ((Vector3, Vector3, float, float)[])[(V(.55f, .3f, 1), V(.35f, -.10f, 1), .44f, .17f), (V(1, .3f, .35f), V(.95f, -.25f, .55f), .36f, .15f), (V(.1f, -.1f, 1), V(-.05f, -.45f, 1), .34f, .14f), (V(1, 0, -.3f), V(.9f, -.8f, .1f), .26f, .12f)]) Dark(N(b + f * .03f), N(o), N(w), l, wide, l > .33f ? .74f : .40f, .55f, .55f, arm);
            foreach (var (t, l) in ((float, float)[])[(.16f, .30f), (.30f, .27f), (.43f, .24f)]) { Dark(N(b + f * t), M(.8f, 0, .8f), N(f + V(.45f, 0, .55f)), l, .14f, t > .2f ? .70f : .30f, .4f, .2f, arm); Dark(N(b + f * (t + .06f)), M(1, .1f, -.6f), N(f + V(.35f, 0, -.05f)), l, .13f, .18f, .35f, .2f, arm); }
            for (int i = 0; i < 4; i++) { float turn = i * 1.6f + .3f, down = .10f + .13f * i; var o = V(Sin(turn), .05f, Cos(turn)); Dark(N(Vector3.Lerp(Hip, Knee, .55f + down * .5f)), N(o), N(Vector3.Normalize(Knee - Hip) + o * .25f), .30f, .17f, .12f + .07f * i, .35f, .3f, leg); }
            foreach (float turn in (float[])[-1.9f, -.7f, .5f, 1.7f]) { var o = Across * Cos(turn) - Palm * Sin(turn); Dark(N(b + f * .52f), N(o), N(f + o * .30f), .21f, .12f, .80f, .3f, 0, arm); }
            // The leg: three at the back of the thigh, and a spur at the heel.
            var h = Hip; var k = Vector3.Normalize(Knee - Hip); var n = Vector3.Normalize(Ankle - Knee);
            Dark(N(h + k * .20f), M(1, .1f, .5f), N(k + V(.15f, 0, .35f)), .32f, .17f, .20f, .4f, .4f, leg); Dark(N(h + k * .22f), M(.3f, 0, 1), N(k + V(0, -.3f, .7f)), .30f, .16f, .26f, .4f, .5f, leg); Dark(N(h + k * .34f), M(.8f, .3f, -.6f), N(k), .28f, .15f, .22f, .4f, .4f, leg);
            Dark(N(Knee + n * .20f), M(.5f, .1f, 1), N(n + V(.1f, 0, .35f)), .30f, .14f, .24f, .45f, .3f, leg); Dark(N(Knee + n * .27f), M(1, .1f, .1f), N(n + V(.3f, 0, .1f)), .24f, .12f, .28f, .4f, .3f, leg); Dark(N(Knee + n * .27f), M(-.8f, .1f, .5f), N(n + V(-.2f, 0, .3f)), .22f, .11f, .20f, .4f, .3f, leg);
        }
        return regions;
    }

    public static Hold Mix(in Hold a, in Hold b, float t)
    {
        if (t <= 0 || a == b) return a; Span<(int Bone, float W)> all = [(a.A, a.a * (1 - t)), (a.B, a.b * (1 - t)), (a.C, a.c * (1 - t)), (a.D, a.d * (1 - t)), (b.A, b.a * t), (b.B, b.b * t), (b.C, b.c * t), (b.D, b.d * t)];
        for (int i = 0; i < 8; i++) for (int j = i + 1; j < 8; j++) if (all[j].Bone == all[i].Bone) { all[i].W += all[j].W; all[j] = (-1, 0); }
        all.Sort((x, y) => y.W.CompareTo(x.W)); return new(all[0].Bone, all[0].W, all[1].Bone, all[1].W, all[2].Bone, all[2].W, all[3].Bone, all[3].W);
    }
}
