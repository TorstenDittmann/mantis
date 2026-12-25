using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>The clay of Satori: a head between an old man and a snow monkey, a trunk on which one counts the ribs, long hands and long feet.</summary>
internal static class SatoriClay
{
    private static readonly Vector3 Down = -Vector3.UnitY, Behind = Vector3.Normalize(new(0, -.6f, 1));

    /// <summary>A point of the lower jaw as the mouth stands open in the built pose.</summary>
    public static Vector3 Dropped(Vector3 p) => Vector3.Transform(p + B.Head - B.Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -B.Open)) + B.Hinge - B.Head;
    /// <summary>The same point with the mouth shut.</summary>
    public static Vector3 Shut(Vector3 p) => Vector3.Transform(p + B.Head - B.Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, B.Open)) + B.Hinge - B.Head;

    /// <summary>The line of the mouth from the middle (0) to the corner (1). It sinks at its ends.</summary>
    public static Vector3 Mouth(float t) => new(.0305f * Sin(t * 1.30f), -.0560f - .0035f * t * t, -.0560f - .0440f * Cos(t * 1.30f));

    /// <summary>The bones that hold a point of the face. Between the lips it is one jaw or the other, and further back the cheek stretches from one to the other.</summary>
    public static Hold Holds(Clay head, Vector3 at)
    {
        var p = at - B.Head; if (p.Z > -.004f || p.Y is > -.018f or < -.125f) return head.At(at, .010f).Hold;
        var half = Vector3.Transform(at - B.Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, B.Open / 2)) + B.Hinge - B.Head; float wide = .0012f + .030f * Smooth(.0315f, .052f, Abs(p.X)) + .020f * Smooth(-.050f, -.004f, p.Z), jaw = Smooth(wide, -wide, half.Y + .0585f), throat = Smooth(-.030f, -.004f, p.Z) * Smooth(-.06f, -.10f, p.Y);
        return new(B.Skull, (1 - jaw) * (1 - throat), B.Jaw, jaw * (1 - throat), B.Neck, throat);
    }

    public static Clay HeadClay()
    {
        var c = new Clay(); var open = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -B.Open);
        void Egg(float x, float y, float z, float a, float b, float d, float soft = .012f, Vector3 flow = default, int bone = B.Skull, Quaternion? turn = null, bool cut = false)
        {
            for (int s = x == 0 ? 1 : 0; s < 2; s++) { var p = Side(new(x, y, z), s); var q = turn ?? Quaternion.Identity; if (s == 0) q = new(q.X, -q.Y, -q.Z, q.W); if (bone == B.Jaw) (p, q) = (Dropped(p), open * q); c.Egg(bone, B.Head + p, new(a, b, d), soft, Side(flow, s), q, cut); }
        }
        void Rod(Vector3 a, Vector3 b, float ra, float rb, float soft = .010f, int bone = B.Skull, Vector3 flow = default, bool cut = false) { for (int s = a.X == 0 && b.X == 0 ? 1 : 0; s < 2; s++) { int side = s; Vector3 P(Vector3 v) => B.Head + (bone == B.Jaw ? Dropped(Side(v, side)) : Side(v, side)); c.Rod(bone, P(a), P(b), ra, rb, soft, flow == default ? Behind : Side(flow, s), cut: cut); } }

        // A high skull, narrow at the temples and long behind. Nothing lies between skin and bone any more.
        Egg(0, .050f, .020f, .0690f, .0720f, .0860f, .02f, Behind); Egg(0, .070f, -.030f, .0540f, .0480f, .0420f, .025f, Behind); Egg(0, .010f, .035f, .0620f, .0560f, .0640f, .03f, Behind);
        Egg(0, .000f, -.030f, .0500f, .0520f, .0420f, .025f, Down);
        // A brow of bone over the deep eyes, thin and bent.
        Rod(new(.0060f, .0290f, -.0800f), new(.0300f, .0335f, -.0800f), .0078f, .0086f, .016f); Rod(new(.0300f, .0335f, -.0800f), new(.0540f, .0235f, -.0560f), .0086f, .0072f, .016f);
        Egg(0, .0440f, -.0660f, .0480f, .0170f, .0180f, .016f, Behind);
        // Cheekbones stand out, and under them the cheeks have fallen in.
        Rod(new(.0310f, -.0200f, -.0770f), new(.0560f, -.0105f, -.0530f), .0100f, .0100f, .016f); Rod(new(.0560f, -.0105f, -.0530f), new(.0660f, -.0070f, -.0100f), .0092f, .0070f, .016f);
        Egg(.0390f, -.0360f, -.0450f, .0190f, .0280f, .0260f, .016f, Down); Egg(.0400f, -.0640f, -.0360f, .0160f, .0220f, .0260f, .014f, Down, B.Jaw); Egg(.0480f, -.0420f, -.0180f, .0140f, .0340f, .0200f, .016f, Down);
        // The muzzle is short, but it is a muzzle.
        Egg(0, -.0400f, -.0620f, .0375f, .0270f, .0420f, .016f, Down); Egg(0, -.0370f, -.0820f, .0270f, .0165f, .0220f, .014f, Down);
        // The nose: a narrow ridge that sinks at its root, and a flat tip with holes that look ahead.
        Rod(new(0, .0200f, -.0830f), new(0, -.0100f, -.0960f), .0062f, .0072f, .010f); Rod(new(0, -.0100f, -.0960f), new(0, -.0215f, -.1040f), .0072f, .0086f, .008f); Egg(.0098f, -.0225f, -.0985f, .0078f, .0066f, .0092f, .006f);
        Egg(.0068f, -.0265f, -.1070f, .0036f, .0030f, .0062f, .0025f, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .5f), cut: true);
        // Deep eye holes, and two bags under each.
        Egg(.0316f, .0084f, -.0840f, .0148f, .0112f, .0150f, .010f, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.10f), cut: true);
        for (int i = 0; i < 12; i++)
        {
            // A soft rim of skin round the ball, on which the lids lie. Below it swells to a bag.
            Vector3 R(int k) { var (sin, cos) = SinCos(k / 12f * Tau); return B.EyeAt + new Vector3(cos * .0148f, sin * .0122f - .0006f, -.0088f + .0042f * Abs(cos) * (cos > 0 ? 1.5f : .5f)); } float r = .0030f + .0012f * Max(0, -Sin((i + .5f) / 12f * Tau)); Rod(R(i), R(i + 1), r, r, .006f);
        }
        Rod(new(.0190f, -.0150f, -.0790f), new(.0480f, -.0130f, -.0690f), .0028f, .0030f, .007f);
        // The mouth stands a little open here. When the jaw comes up the lips meet.
        Egg(0, -.0605f, -.0700f, .0300f, .0068f, .0400f, .003f, cut: true); Egg(0, -.0640f, -.0400f, .0260f, .0150f, .0260f, .004f, cut: true);
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = Mouth(i / 6f), b = Mouth((i + 1) / 6f), up = new(0, .0026f, .0010f), low = new(0, -.0042f, .0022f); float r = .0036f - .0014f * i / 6f, q = .0036f - .0014f * (i + 1) / 6f; Rod(a + up, b + up, r, q, .005f, flow: Down); Rod(a + low, b + low, r * 1.25f, q * 1.25f, .005f, B.Jaw, Down);
        }
        // The lower jaw: a small sharp chin and a thin line back to the ear.
        Egg(0, -.0690f, -.0790f, .0235f, .0120f, .0150f, .008f, Down, B.Jaw); Egg(0, -.0800f, -.0660f, .0260f, .0170f, .0280f, .014f, Down, B.Jaw); Egg(0, -.0920f, -.0790f, .0135f, .0100f, .0110f, .012f, Down, B.Jaw); Rod(new(.0180f, -.0860f, -.0620f), new(.0560f, -.0450f, -.0020f), .0105f, .0115f, .018f, B.Jaw, Down);
        // A thin neck with two cords, and the throat between them.
        var root = B.Top - B.Head; c.Rod(B.Neck, B.Head + new Vector3(0, -.015f, .040f), B.Top + new Vector3(0, -.02f, .010f), .0440f, .0520f, .03f, Down).Rod(B.Neck, B.Head + new Vector3(0, -.075f, -.030f), B.Top + new Vector3(0, -.015f, -.060f), .0150f, .0170f, .022f, Down);
        for (int s = 0; s < 2; s++) c.Rod(B.Neck, B.Head + Side(new(.0480f, -.040f, .026f), s), B.Top + Side(new(.0220f, .000f, -.072f), s), .0100f, .0088f, .012f, Down);
        c.Egg(B.Neck, Vector3.Lerp(B.Head + new Vector3(0, -.075f, -.030f), B.Top + new Vector3(0, -.015f, -.060f), .42f) + new Vector3(0, 0, -.010f), new(.0100f, .0130f, .0090f), .008f, Down);

        c.Relief = (at, d) =>
        {
            if (Abs(d) > .012f) return d; var p = at - B.Head; float x = Abs(p.X), skin = Smooth(.012f, .0015f, Abs(d)); var q = p.Y < -.057f ? Shut(p) : p; float front = Smooth(.0f, -.030f, p.Z);
            // Long furrows across the forehead that bend down between the brows.
            float bend = p.Y - 7f * x * x + .0050f * Hill(x, .012f) + .0060f * (At(p * 38) - .5f), brow = Smooth(.040f, .048f, p.Y) * Smooth(.098f, .070f, p.Y) * Smooth(.058f, .036f, x); d += skin * front * brow * .0015f * Pow(.5f + .5f * Cos(bend * 640), 3) * Smooth(.25f, .6f, At(p * 30 + new Vector3(4, 0, 0)));
            d += skin * front * .0012f * Hill(x - .0070f, .0024f) * Smooth(.018f, .026f, p.Y) * Smooth(.046f, .036f, p.Y);
            // Creases that fan out from the eyes, down over the cheekbones.
            var eye = new Vector2(x - .0480f, p.Y - .0080f); float far = eye.Length(), way = Atan2(eye.Y, eye.X); d += skin * .0017f * Smooth(.004f, .010f, far) * Smooth(.034f, .016f, far) * Smooth(1.5f, .8f, Abs(way + .25f)) * Pow(.5f + .5f * Cos(way * 9 + 2 * At(p * 60)), 2);
            // The folds from the nose round the mouth, a second one behind it, and the lines that pull the corners down.
            float Fold(Vector2 a, Vector2 b, float bow, float wide) { var o = new Vector2(x, q.Y) - a; var w = b - a; float t = Math.Clamp(Vector2.Dot(o, w) / w.LengthSquared(), 0, 1); var n = Vector2.Normalize(new Vector2(-w.Y, w.X)); return Hill((o - w * t - n * bow * 4 * t * (1 - t)).Length(), wide) * Smooth(0, .15f, t) * Smooth(1, .85f, t); }
            d += skin * front * (.0021f * Fold(new(.0150f, -.0180f), new(.0380f, -.0640f), .0060f, .0034f) + .0014f * Fold(new(.0400f, -.0260f), new(.0500f, -.0740f), .0050f, .0036f) + .0013f * Fold(new(.0300f, -.0600f), new(.0290f, -.0860f), .0010f, .0026f));
            // Fine upright lines over the lips, as on people who have not spoken for a long time.
            float round = Atan2(x, -(q.Z + .056f)); d += skin * .0005f * Smooth(.022f, .012f, Abs(q.Y + .056f)) * Smooth(.004f, .009f, Abs(q.Y + .058f)) * Smooth(1.2f, .9f, round) * front * Pow(.5f + .5f * Cos(round * 34 + 3 * At(p * 70)), 2);
            // Bone under thin skin: the temple is hollow and a vein crosses it.
            d += .0040f * Hill((new Vector3(x, p.Y, p.Z) - new Vector3(.0600f, .036f, -.036f)).Length(), .017f); d -= skin * .0009f * Hill(p.Y - .050f - .30f * (p.Z + .03f) - .006f * Sin(p.Z * 210), .0018f) * Smooth(.044f, .054f, x) * Smooth(-.066f, -.050f, p.Z) * Smooth(.01f, -.01f, p.Z);
            return d + skin * .0012f * (At(p * 55) - .5f) + skin * .0008f * (At(p * 130) - .5f);
        };
        return c;
    }

    public static Clay BodyClay()
    {
        var c = new Clay(); Vector3 V(float x, float y, float z) => new(x, y, z); var back = Vector3.Normalize(new(0, -.95f, .30f));
        // A pelvis, a waist that one could close two hands around, a small belly, the cage of the ribs and a round back.
        c.Rod(B.Pelvis, V(0, .885f, .055f), V(0, .975f, .062f), .088f, .082f, .05f, Down, 1.35f).Rod(B.Loin, V(0, .985f, .060f), V(0, 1.120f, .066f), .072f, .082f, .05f, Down, 1.32f).Egg(B.Loin, V(0, 1.005f, .010f), V(.094f, .085f, .068f), .04f, Down)
         .Egg(B.Chest, V(0, 1.215f, .030f), V(.134f, .150f, .098f), .04f, Down).Egg(B.Chest, V(0, 1.262f, .075f), V(.112f, .105f, .066f), .05f, back).Rod(B.Neck, B.Top + V(0, -.02f, .015f), B.Head + V(0, -.02f, .045f), .054f, .043f, .03f, Down);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(float x, float y, float z) => Side(new(x, y, z), side); Vector3 M(Vector3 v) => Side(v, side); var out_ = M(Vector3.Normalize(new(.5f, -.85f, .1f)));
            c.Rod(B.Collar + s, S(.012f, 1.318f, -.070f), S(.090f, 1.338f, -.052f), .0088f, .0080f, .012f, out_).Rod(B.Collar + s, S(.090f, 1.338f, -.052f), S(.160f, 1.340f, -.018f), .0080f, .0105f, .014f, out_)
             .Rod(B.Chest, S(.040f, 1.318f, .010f), S(.150f, 1.328f, .000f), .0350f, .0300f, .03f, back)
             // What is left of the breast muscles hangs, and the shoulder blades stand off like wings.
             .Egg(B.Chest, S(.066f, 1.232f, -.052f), V(.060f, .050f, .022f), .025f, Down).Egg(B.Chest, S(.088f, 1.240f, .126f), V(.040f, .066f, .017f), .018f, back, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, s == 1 ? .22f : -.22f)).Rod(B.Chest, S(.05f, 1.302f, .10f), S(.150f, 1.330f, .030f), .0170f, .0150f, .03f, back)
             .Rod(B.Chest, S(.115f, 1.12f, .03f), S(.150f, 1.29f, .015f), .030f, .036f, .04f, Down).Egg(B.Pelvis, S(.060f, .862f, .110f), V(.062f, .070f, .052f), .035f, Down).Egg(B.Pelvis, S(.092f, .958f, .010f), V(.020f, .034f, .030f), .025f, Down);
            Vector3 a = M(B.Shoulder), b = M(B.Elbow), f = M(B.Wrist); var arm = Vector3.Normalize(b - a); var fore = Vector3.Normalize(f - b); var lies = Vector3.Normalize(fore * .3f + M(new(.6f, -.4f, .6f)));
            c.Egg(B.Arm + s, a + arm * .006f, V(.041f, .044f, .043f), .03f, out_).Rod(B.Arm + s, a, b, .0310f, .0225f, .02f, arm).Egg(B.Arm + s, a + arm * .15f + V(0, 0, -.012f), V(.0260f, .075f, .0240f), .018f, arm, Turn(arm)).Egg(B.Arm + s, a + arm * .15f + V(0, 0, .014f), V(.0250f, .085f, .0230f), .018f, arm, Turn(arm))
             .Egg(B.Fore + s, b + V(0, 0, .010f), V(.0265f, .0260f, .0240f), .010f, lies).Rod(B.Fore + s, b, b + fore * .30f, .0245f, .0170f, .018f, lies).Egg(B.Fore + s, b + fore * .080f, V(.0310f, .085f, .0270f), .018f, lies, Turn(fore));
            Vector3 h = M(B.Hip), k = M(B.Knee), n = M(B.Ankle); var thigh = Vector3.Normalize(k - h); var shin = Vector3.Normalize(n - k);
            c.Rod(B.Thigh + s, h, k, .0640f, .0390f, .04f, Down).Egg(B.Thigh + s, h + thigh * .15f + V(0, 0, -.018f), V(.050f, .130f, .042f), .03f, Down, Turn(thigh)).Egg(B.Shin + s, k + V(0, .004f, -.014f), V(.0400f, .0430f, .0370f), .014f, Down).Rod(B.Shin + s, k, n, .0340f, .0225f, .02f, Down).Egg(B.Shin + s, k + shin * .115f + V(0, 0, .022f), V(.0360f, .088f, .0320f), .02f, Down, Turn(shin));
        }
        c.Relief = (p, d) =>
        {
            if (Abs(d) > .02f) return d; float skin = Smooth(.02f, .002f, Abs(d)), x = Abs(p.X);
            // Ribs that run forward and down, the arch below them, the breast bone, and the row of the spine.
            float cage = Smooth(1.075f, 1.110f, p.Y + .9f * Max(0, .07f - x) * Smooth(0, -.03f, p.Z)) * Smooth(1.335f, 1.300f, p.Y) * Smooth(.004f, .030f, x) * Smooth(.158f, .140f, x), rib = p.Y + .42f * (p.Z - .03f) + .16f * x; d -= skin * cage * .0062f * (Pow(.5f + .5f * Cos(rib * Tau / .0275f), 1.4f) - .45f);
            d += skin * .0040f * Hill(x, .0085f) * Smooth(-.02f, -.05f, p.Z) * Smooth(1.09f, 1.13f, p.Y); d -= skin * .0075f * Hill(x, .0100f) * Smooth(.08f, .11f, p.Z) * Smooth(.94f, 1.0f, p.Y) * Pow(.5f + .5f * Cos(p.Y * Tau / .036f), 1.5f);
            // Skin that has become too large, in folds across the belly.
            d += skin * .0024f * Smooth(1.09f, 1.05f, p.Y) * Smooth(.93f, .97f, p.Y) * Smooth(.03f, -.02f, p.Z) * Pow(.5f + .5f * Cos(p.Y * 260 + 5 * x * 9 + 2 * At(p * 12)), 3);
            return d + skin * .0030f * (At(p * 16) - .5f);
        };
        return c;
    }

    private static Quaternion Turn(Vector3 way) => Frame(Vector3.Zero, way, Vector3.UnitX).Turn;

    /// <summary>One hand from the middle of the forearm on: bones, sinews and knuckles, and fingers a hand longer than yours.</summary>
    public static Clay HandClay(int s)
    {
        var c = new Clay(); Vector3 P(float x, float y, float z) => Side(B.OnHand(x, y, z), s); var along = Side(B.Along, s); var across = Side(B.Across, s); int hand = B.Hand + s;
        c.Rod(B.Fore + s, P(0, -.105f, 0), P(0, -.020f, 0), .0190f, .0172f, .012f, along, 1.18f, across).Egg(B.Fore + s, P(-.0170f, -.018f, -.0080f), new(.0088f, .0088f, .0088f), .007f, along).Rod(hand, P(0, -.015f, 0), P(.002f, .020f, 0), .0178f, .0170f, .014f, along, 1.25f, across)
         .Rod(hand, P(.012f, .022f, .000f), P(.0225f, .088f, -.002f), .0125f, .0108f, .012f, along).Rod(hand, P(.004f, .022f, -.001f), P(.0075f, .092f, -.003f), .0125f, .0108f, .012f, along).Rod(hand, P(-.006f, .022f, -.001f), P(-.0090f, .089f, -.002f), .0125f, .0105f, .012f, along).Rod(hand, P(-.013f, .020f, .001f), P(-.0230f, .080f, .001f), .0120f, .0100f, .012f, along)
         .Rod(hand, P(.018f, .018f, .008f), P(.0330f, .044f, .014f), .0125f, .0110f, .012f, along).Rod(hand, P(-.017f, .020f, .008f), P(-.0215f, .060f, .009f), .0095f, .0085f, .010f, along);
        for (int f = 0; f < 5; f++)
        {
            var j = B.Fingers[f]; bool thumb = f == 4; float r = thumb ? .0094f : f == 3 ? .0076f : .0086f;
            for (int k = 0; k < j.Length - 1; k++)
            {
                int bone = B.Piece(s, f, k); Vector3 a = P(j[k].X, j[k].Y, j[k].Z), b = P(j[k + 1].X, j[k + 1].Y, j[k + 1].Z); bool last = k == j.Length - 2; if (last) b = Vector3.Lerp(a, b, .93f); float ra = r * (1 - .10f * k), rb = r * (last ? .70f : .84f - .08f * k);
                c.Egg(bone, a, new(ra * (k == 0 ? 1.18f : 1.20f)), .0045f, along).Rod(bone, a, b, ra * .90f, rb, .0035f, along); if (last) c.Egg(bone, Vector3.Lerp(a, b, .72f), new(ra * .92f), .004f, along);
            }
        }
        c.Relief = (p, d) =>
        {
            if (Abs(d) > .008f) return d; var q = Side(p, s) - B.Wrist; float x = Vector3.Dot(q, B.Across), y = Vector3.Dot(q, B.Along), z = Vector3.Dot(q, B.Palm), skin = Smooth(.008f, .001f, Abs(d));
            d += skin * Smooth(.003f, .008f, z) * Smooth(.095f, .085f, y) * (.0016f * Hill(y - .056f - .20f * x, .0018f) + .0016f * Hill(y - .040f + .35f * x, .0018f) + .0014f * Hill(x - .016f + .35f * (y - .05f), .0016f));
            // The back of an old hand: sinews to every knuckle, hollows between them and veins that cross.
            for (int f = 0; f < 4; f++) { float at = float.Lerp(.009f - f * .006f, B.Fingers[f][0].X, Math.Clamp(y / .09f, 0, 1)); d -= skin * Smooth(0, -.006f, z) * .0024f * Hill(x - at, .0021f) * Smooth(.0f, .02f, y) * Smooth(.098f, .080f, y); }
            d += skin * Smooth(0, -.006f, z) * .0012f * Smooth(.02f, .05f, y) * Smooth(.09f, .07f, y); d -= skin * Smooth(0, -.006f, z) * .0011f * Hill(x + .004f - .010f * Sin(y * 60), .0016f) * Smooth(.01f, .03f, y) * Smooth(.08f, .06f, y);
            return d + skin * .0007f * (At(p * 110) - .5f);
        };
        return c;
    }

    /// <summary>One foot from above the ankle on. It is long and flat, and its toes could hold a cup.</summary>
    public static Clay FootClay(int s)
    {
        var c = new Clay(); Vector3 P(float x, float y, float z) => Side(new(B.Ankle.X + x, y, B.Ankle.Z + z), s); int foot = B.Foot + s, toes = B.Toes + s; var front = new Vector3(0, -.2f, -1);
        c.Rod(B.Shin + s, Side(Vector3.Lerp(B.Knee, B.Ankle, .72f), s), P(0, .095f, 0), .0235f, .0215f, .012f, Down).Egg(foot, P(-.022f, .088f, .002f), new(.0105f, .0115f, .0120f), .009f, Down).Egg(foot, P(.022f, .078f, .008f), new(.0095f, .0110f, .0110f), .009f, Down).Rod(foot, P(0, .080f, .006f), P(0, .032f, .034f), .0205f, .0200f, .016f, front).Egg(foot, P(0, .026f, .040f), new(.0245f, .0250f, .0260f), .012f, front)
         .Rod(foot, P(-.008f, .066f, -.012f), P(-.016f, .024f, -.125f), .0195f, .0140f, .016f, front).Rod(foot, P(.008f, .060f, -.012f), P(.016f, .021f, -.120f), .0185f, .0130f, .016f, front).Rod(foot, P(.014f, .022f, .025f), P(.026f, .018f, -.105f), .0150f, .0120f, .014f, front);
        for (int t = 0; t < 4; t++) { float x = .036f - t * .0165f, l = t switch { 0 => .030f, 1 => .038f, 2 => .044f, _ => .048f }; c.Rod(toes, P(x, .020f, -.125f), P(x * 1.06f, .020f, -.125f - l * .55f), .0090f, .0082f, .006f, front).Egg(toes, P(x * 1.07f, .0145f, -.125f - l), new(.0086f, .0092f, .0125f), .006f, front); }
        c.Rod(foot, P(-.020f, .024f, -.070f), P(-.036f, .020f, -.118f), .0155f, .0130f, .012f, front).Rod(toes, P(-.036f, .020f, -.118f), P(-.043f, .017f, -.165f), .0125f, .0110f, .006f, front);
        c.Relief = (p, d) => { if (Abs(d) > .01f) return d; float skin = Smooth(.01f, .001f, Abs(d)); d += skin * .0014f * (At(p * 80) - .5f); return Max(d, .002f - p.Y); };
        return c;
    }
}
