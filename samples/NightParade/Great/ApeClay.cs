using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;

namespace MantisProject.Great;

/// <summary>The clay of the giant ape: head, trunk, hands and feet. Points of the face are measured from the middle of the head, in metres.</summary>
internal static class ApeClay
{
    private static readonly Vector3 Down = -Vector3.UnitY, Behind = Vector3.Normalize(new(0, -.55f, 1));

    /// <summary>A point of the lower jaw as the mouth stands open in the built pose.</summary>
    public static Vector3 Dropped(Vector3 p) => Vector3.Transform(p + Head - Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Open)) + Hinge - Head;

    // ---------------------------------------------------------------- the head

    /// <summary>How far down the upper lip a point of the face lies: 0 under the nose and 1 at its edge. Below 0 there is no lip.</summary>
    public static float LipShare(Vector3 p)
    {
        float a = Abs(Atan2(p.X, -(p.Z + .07f))) / LipWide; if (a > 1.2f || p.Z > 0) return -1;
        var (top, low) = LipRows(a); return (top - p.Y) / (top - low);
    }
    /// <summary>Half the angle that the upper lip spans around the muzzle.</summary>
    public const float LipWide = 1.16f;
    /// <summary>Where the lip begins under the nose and where it ends, from the middle (0) to the corner of the mouth (1).</summary>
    public static (float Top, float Low) LipRows(float a) { a = Min(1, a); return (-.102f - .016f * a * a, -.176f + .030f * a * a * a); }

    /// <param name="lip">With the upper lip as part of the face, to lay the real one on. Without it one sees gums.</param>
    public static Clay HeadClay(bool lip)
    {
        var c = new Clay();
        Clay Egg(float x, float y, float z, float a, float b, float d, float soft = .03f, Vector3 flow = default, int bone = Skull, Quaternion? turn = null)
        {
            Vector3 P(int s) => Head + (bone == Jaw ? Dropped(Side(new(x, y, z), s)) : Side(new(x, y, z), s)); var t = bone == Jaw ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Open) * (turn ?? Quaternion.Identity) : turn;
            c.Egg(bone, P(1), new(a, b, d), soft, flow, t); if (x != 0) { var q = t ?? Quaternion.Identity; c.Egg(bone, P(0), new(a, b, d), soft, flow with { X = -flow.X }, new(q.X, -q.Y, -q.Z, q.W)); } return c;
        }
        void Rod(Vector3 a, Vector3 b, float ra, float rb, float soft = .02f, int bone = Skull, bool cut = false, float wide = 1, Vector3 across = default)
        {
            for (int s = a.X == 0 && b.X == 0 ? 1 : 0; s < 2; s++) { Vector3 P(Vector3 v) => Head + (bone == Jaw ? Dropped(Side(v, s)) : Side(v, s)); c.Rod(bone, P(a), P(b), ra, rb, soft, Behind, wide, across == default ? default : Side(across, s), cut); }
        }
        void Hole(Vector3 at, Vector3 size, float soft, Quaternion? turn = null) { for (int s = at.X == 0 ? 1 : 0; s < 2; s++) { var q = turn ?? Quaternion.Identity; c.Egg(Skull, Head + Side(at, s), size, soft, default, s == 1 ? q : new(q.X, -q.Y, -q.Z, q.W), true); } }

        // Skull, with a crest that the jaw muscles pull on, and the neck behind it.
        Egg(0, .075f, .050f, .158f, .140f, .180f, .05f, Behind); Egg(0, .150f, .085f, .055f, .055f, .120f, .07f, Behind);
        Egg(.105f, .045f, .045f, .070f, .105f, .100f, .05f, Behind); Egg(0, -.020f, -.060f, .130f, .125f, .110f, .05f, Down);
        // The brow is a heavy bar that sinks to the root of the nose and hangs over the eyes.
        Egg(0, .098f, -.085f, .128f, .062f, .088f, .05f, Behind);
        Rod(new(.010f, .044f, -.186f), new(.078f, .080f, -.180f), .0270f, .0360f, .020f); Rod(new(.078f, .080f, -.180f), new(.152f, .074f, -.095f), .0360f, .0220f, .030f);
        // Cheekbones, and the hollow under them.
        Rod(new(.074f, -.044f, -.160f), new(.156f, -.012f, -.070f), .031f, .036f, .028f); Egg(.108f, -.075f, -.050f, .055f, .065f, .075f, .05f, Down);
        // The muzzle, long and broad.
        Egg(0, -.090f, -.165f, .098f, .064f, .125f, .040f, Down); Egg(0, -.070f, -.205f, .070f, .050f, .085f, .035f);
        // The nose: a narrow bridge, a wide flat tip and two holes that look ahead.
        Rod(new(0, .040f, -.186f), new(0, -.040f, -.252f), .0185f, .024f, .018f); Rod(new(0, -.040f, -.252f), new(0, -.068f, -.288f), .024f, .025f, .014f);
        Egg(.0310f, -.068f, -.276f, .0250f, .0205f, .0240f, .012f); Rod(new(.012f, -.052f, -.290f), new(.036f, -.056f, -.275f), .0085f, .0100f, .012f);
        Hole(new(.0215f, -.0750f, -.3000f), new(.0130f, .0095f, .0190f), .005f, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .55f));
        // Eye holes under the brow, and bags below them.
        Hole(new(.0640f, .0130f, -.1810f), new(.0440f, .0330f, .0460f), .010f, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .22f));
        Rod(new(.034f, -.0230f, -.188f), new(.104f, -.0140f, -.150f), .0095f, .0110f, .010f);
        if (lip) { Egg(0, -.128f, -.182f, .100f, .056f, .128f, .035f); Egg(0, -.156f, -.196f, .090f, .024f, .112f, .02f); }

        // The mouth, open as far as in the built pose. Everything in it is dark and wet.
        if (!lip)
        {
            for (int s = 0; s < 2; s++) c.Rod(Skull, Head + Side(new(0, -.180f, -.330f), s), Head + Side(new(.040f, -.170f, -.075f), s), .034f, .030f, .012f, default, 1.75f, Vector3.UnitX, true);
            // The arch of the upper gums, and the throat behind the tongue.
            for (int i = 0; i < 6; i++) { Vector3 G(float t) => new(.074f * Sin(t), -.127f + .008f * t * t, -.150f - .118f * Cos(t)); Rod(G(i * .25f), G(i * .25f + .25f), .0235f, .0235f, .02f); }
            Egg(0, -.165f, .010f, .100f, .110f, .075f, .05f, Down, Neck);
        }
        // The lower jaw: chin, the line back to the hinge, and a lip that stands out.
        Egg(0, -.216f, -.172f, .082f, .044f, .096f, .035f, Down, Jaw); Egg(0, -.238f, -.215f, .054f, .036f, .048f, .03f, Down, Jaw); Rod(new(.056f, -.206f, -.140f), new(.112f, -.100f, .012f), .040f, .048f, .045f, Jaw);
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * 1.22f, b = (i + 1) / 7f * 1.22f; Vector3 L(float t) => new(.092f * Sin(t), -.184f + .012f * t * t, -.140f - .122f * Cos(t)); Rod(L(a), L(b), .0165f - i * .0009f, .0165f - (i + 1) * .0009f, .012f, Jaw);
        }
        // The neck goes back into the mane.
        c.Rod(Neck, Head + new Vector3(0, -.02f, .10f), Top + new Vector3(0, -.05f, .02f), .150f, .20f, .08f, Down);

        c.Relief = (q, d) =>
        {
            if (Abs(d) > .03f) return d; var p = q - Head; float x = Abs(p.X);
            // The space for the real lip, which lies on top of the gums.
            if (!lip) { float s = LipShare(p), side = Atan2(x, -(p.Z + .07f)) / LipWide; if (s > 0) d += .0165f * Smooth(0, .30f, s) * Smooth(1.02f, .84f, side) * Smooth(1.35f, 1.0f, s); }
            float skin = Smooth(.03f, .004f, Abs(d)) * Smooth(.03f, -.05f, p.Z); if (skin == 0) return d;
            // Three swollen ridges run down each side of the muzzle, with broad grooves between them.
            float round = Atan2(x, p.Y + .100f), ridge = (round - .42f - .5f * (p.Z + .20f)) / .27f, on = Smooth(-.10f, .20f, ridge) * Smooth(3.25f, 2.9f, ridge) * Smooth(-.125f, -.165f, p.Z) * Smooth(-.290f, -.255f, p.Z);
            d -= skin * on * (.0190f * (Sqrt(Sin(ridge * PI) * Sin(ridge * PI) + .10f) - .20f) - .0040f);
            // Two deep folds stand between the brows, and two bend over them.
            d += skin * .0110f * Hill(x - .0140f - .12f * (p.Y - .05f), .0065f) * Smooth(.030f, .048f, p.Y) * Smooth(.135f, .090f, p.Y); foreach (float up in (float[])[.128f, .152f]) d += skin * .0070f * Hill(p.Y - up + .5f * x * x, .0055f) * Smooth(.105f, .06f, x);
            // A long fold from the nose to the corner of the mouth.
            var a = new Vector2(.052f, -.070f); var b = new Vector2(.112f, -.150f); var o = new Vector2(x, p.Y) - a; var w = b - a; float t = Math.Clamp(Vector2.Dot(o, w) / w.LengthSquared(), 0, 1); return d + skin * .0100f * Hill((o - w * t).Length(), .0085f) * Smooth(0, .25f, t) * Smooth(-.03f, -.08f, p.Z);
        };
        return c;
    }

    // ---------------------------------------------------------------- the trunk

    /// <summary>The body with its pelt on: narrow at the hips, and from there one line up over the back to a hump behind the neck. Shoulders and forearms are far too heavy.</summary>
    public static Clay BodyClay()
    {
        var c = new Clay(); var back = Vector3.Normalize(new(0, -.9f, .35f));
        c.Rod(Pelvis, Hips + new Vector3(0, .0f, -.01f), Back, .235f, .255f, .08f, Down, 1.15f).Rod(Loin, Back, Vector3.Lerp(Back, Top, .55f), .260f, .345f, .08f, Down, 1.18f)
         .Egg(Chest, Top + new Vector3(0, -.14f, .02f), new(.480f, .330f, .345f), .08f, Down).Egg(Chest, Top + new Vector3(0, .10f, .15f), new(.400f, .230f, .250f), .08f, back).Egg(Loin, new(0, 1.30f, -.080f), new(.250f, .250f, .200f), .06f, Down)
         .Rod(Neck, Top + new Vector3(0, .02f, .02f), Head + new Vector3(0, -.01f, .15f), .260f, .170f, .10f, Down);
        for (int s = 0; s < 2; s++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), s); Vector3 M(Vector3 v) => Side(v, s); var out_ = M(Vector3.Normalize(new(.6f, -.8f, .1f)));
            // Two broad plates on the breast, the shoulder blades and the seat.
            c.Egg(Chest, S(.190f, 1.630f, -.330f), new(.205f, .150f, .110f), .025f, Down).Egg(Chest, S(.23f, 1.78f, .26f), new(.17f, .22f, .12f), .05f, back).Egg(Pelvis, S(.155f, 1.000f, .235f), new(.175f, .175f, .165f), .06f, Down);
            c.Rod(Collar + s, S(.10f, 1.88f, -.13f), S(.44f, 1.97f, -.10f), .100f, .120f, .09f, out_);
            Vector3 a = M(Shoulder), b = M(Elbow), f = M(Fist); var arm = Vector3.Normalize(b - a); var fore = Vector3.Normalize(f - b); var front = Vector3.Normalize(new Vector3(0, 0, -1) + arm * arm.Z);
            c.Egg(Arm + s, a + arm * .05f, new(.225f, .235f, .230f), .07f, out_).Rod(Arm + s, a, b, .150f, .100f, .05f, arm).Egg(Arm + s, a + arm * .37f + front * .055f, new(.105f, .190f, .100f), .03f, arm, Turn(arm)).Egg(Arm + s, a + arm * .37f - front * .065f, new(.105f, .205f, .100f), .03f, arm, Turn(arm));
            // The forearm is the heaviest part of the arm, as on all great apes, and thin again at the wrist.
            c.Rod(Fore + s, b, b + fore * .60f, .118f, .092f, .05f, fore).Egg(Fore + s, b + fore * .24f, new(.170f, .250f, .155f), .05f, fore, Turn(fore)).Rod(Hand + s, b + fore * .56f, b + fore * .68f, .088f, .082f, .04f, fore);
            Vector3 h = M(Hip), k = M(Knee), n = M(Ankle); var thigh = Vector3.Normalize(k - h); var shin = Vector3.Normalize(n - k);
            c.Rod(Thigh + s, h + new Vector3(0, -.02f, 0), k, .185f, .118f, .08f, Down).Egg(Thigh + s, h + thigh * .22f + new Vector3(0, 0, -.05f), new(.175f, .25f, .155f), .05f, Down, Turn(thigh)).Rod(Shin + s, k, n, .115f, .076f, .04f, Down).Egg(Shin + s, k + shin * .19f + new Vector3(0, 0, .045f), new(.108f, .165f, .108f), .04f, Down, Turn(shin)).Rod(Foot + s, k + shin * .50f, n, .076f, .078f, .03f, Down);
        }
        // The pelt lies in broad waves.
        c.Relief = (p, d) => Abs(d) > .06f ? d : d + .026f * (At(p * new Vector3(6.5f, 3.2f, 6.5f)) - .5f); return c;
    }

    /// <summary>The turn that lays the Y of an egg along a direction.</summary>
    private static Quaternion Turn(Vector3 way) => Frame(Vector3.Zero, way, Vector3.UnitX).Turn;

    /// <summary>One hand from the middle of the forearm on: a long palm, thick fingers and a short thumb.</summary>
    public static Clay HandClay(int s)
    {
        var c = new Clay(); Vector3 P(float x, float y, float z) => Side(OnHand(x, y, z), s); var along = Side(Along, s); var across = Side(Across, s); int hand = Hand + s;
        c.Rod(Fore + s, P(0, -.24f, 0), P(0, -.05f, 0), .072f, .060f, .03f, along).Rod(hand, P(0, -.05f, 0), P(0, .03f, 0), .058f, .052f, .04f, along, 1.25f, across);
        // The back of the hand, the ball of the thumb and the heel.
        c.Rod(hand, P(.030f, .02f, -.006f), P(.048f, .150f, -.004f), .052f, .045f, .04f, along).Rod(hand, P(-.018f, .02f, -.006f), P(-.036f, .145f, -.002f), .052f, .044f, .04f, along).Rod(hand, P(.010f, .05f, -.004f), P(.010f, .150f, -.004f), .048f, .043f, .04f, along)
         .Rod(hand, P(.048f, .035f, .022f), P(.080f, .080f, .034f), .034f, .029f, .03f, along).Rod(hand, P(-.042f, .030f, .020f), P(-.050f, .115f, .018f), .030f, .024f, .03f, along);
        for (int f = 0; f < 5; f++)
        {
            Vector3 J(int k) { var p = Fingers[f][k]; return P(p.X, p.Y, p.Z); } bool thumb = f == 4; float r = thumb ? .0320f : f == 3 ? .0275f : .0325f; int bone = thumb ? Thumb + s * 2 : Finger + s * 8 + f * 2; var tip = Vector3.Lerp(J(1), J(2), .93f); var mid = Vector3.Lerp(J(1), J(2), .46f);
            c.Rod(bone, J(0), J(1), r * 1.02f, r * .90f, .010f, along).Egg(bone, J(0), new(r * 1.20f), .014f, along).Egg(bone + 1, J(1), new(r * 1.10f), .008f, along).Rod(bone + 1, J(1), mid, r * .88f, r * .86f, .008f, along).Egg(bone + 1, mid, new(r * 1.00f), .008f, along).Rod(bone + 1, mid, tip, r * .84f, r * .74f, .008f, along);
        }
        c.Relief = (p, d) =>
        {
            if (Abs(d) > .02f) return d; var q = Side(p, s) - Wrist; float x = Vector3.Dot(q, Across), y = Vector3.Dot(q, Along), z = Vector3.Dot(q, Palm); float skin = Smooth(.02f, .003f, Abs(d));
            // Lines in the palm and folds over the knuckles.
            d += skin * Smooth(.008f, .022f, z) * (.0036f * Hill(y - .100f - .20f * x, .0045f) + .0036f * Hill(y - .072f + .35f * x, .0045f) + .0030f * Hill(x - .040f + .35f * (y - .09f), .0040f)) * Smooth(.175f, .15f, y);
            // Sinews run from the wrist to each knuckle.
            for (int f = 0; f < 4; f++) { float at = float.Lerp(.022f - f * .014f, Fingers[f][0].X, Math.Clamp(y / .16f, 0, 1)); d -= skin * Smooth(.0f, -.02f, z) * .0040f * Hill(x - at, .0060f) * Smooth(.01f, .05f, y) * Smooth(.17f, .13f, y); } return d;
        };
        return c;
    }

    /// <summary>One foot from above the ankle on: a long heel, a big toe that stands off like a thumb and four toes.</summary>
    public static Clay FootClay(int s)
    {
        var c = new Clay(); Vector3 P(float x, float y, float z) => Side(new(Ankle.X + x, y, Ankle.Z + z), s); int foot = Foot + s, toes = Toes + s; var front = new Vector3(0, -.2f, -1);
        c.Rod(Shin + s, Side(Vector3.Lerp(Knee, Ankle, .66f), s), P(0, .135f, 0), .064f, .060f, .03f, Down).Rod(foot, P(0, .125f, .005f), P(0, .050f, .060f), .058f, .050f, .04f, front).Egg(foot, P(0, .046f, .078f), new(.054f, .046f, .056f), .03f, front)
         .Rod(foot, P(.022f, .090f, -.03f), P(.040f, .045f, -.200f), .054f, .040f, .04f, front).Rod(foot, P(-.018f, .090f, -.03f), P(-.022f, .046f, -.200f), .054f, .042f, .04f, front).Rod(foot, P(.02f, .036f, .05f), P(.030f, .034f, -.16f), .036f, .034f, .03f, front);
        for (int t = 0; t < 4; t++) { float x = .064f - t * .032f, l = t switch { 0 => .062f, 1 => .078f, 2 => .084f, _ => .080f }; c.Rod(toes, P(x, .042f, -.205f), P(x * 1.06f, .040f, -.205f - l * .6f), .0225f, .0215f, .012f, front).Egg(toes, P(x * 1.07f, .031f, -.205f - l), new(.0205f, .0225f, .0260f), .012f, front); }
        c.Rod(foot, P(-.040f, .044f, -.085f), P(-.098f, .038f, -.165f), .036f, .028f, .03f, front).Rod(toes, P(-.098f, .038f, -.165f), P(-.112f, .032f, -.235f), .027f, .026f, .012f, front);
        c.Relief = (p, d) =>
        {
            if (Abs(d) > .03f) return d;
            // It stands flat on the ground.
            return Max(d, .004f - p.Y);
        };
        return c;
    }
}
