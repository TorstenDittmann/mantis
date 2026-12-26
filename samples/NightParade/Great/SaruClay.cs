using System.Numerics;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>The clay of Sarugami: the head of a very old macaque, with a heavy muzzle, a long upper lip and eyes that stand close together. All measures of the head are those of a man's head and grow by <see cref="B.Broad"/>.</summary>
internal static class SaruClay
{
    private static readonly Vector3 Down = -Vector3.UnitY, Behind = Vector3.Normalize(new(0, -.5f, 1));
    private static readonly Vector3 Hinge = (B.Body.Hinge - B.Head) / B.Broad;
    /// <summary>From the skin of the finished head to the measures below.</summary>
    public static Vector3 In(Vector3 p) => (p - B.Head) / B.Broad;
    public static Vector3 Out(Vector3 q) => B.Head + q * B.Broad;
    public static Vector3 Dropped(Vector3 q) => Vector3.Transform(q - Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -S.Open)) + Hinge;
    public static Vector3 Shut(Vector3 q) => Vector3.Transform(q - Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, S.Open)) + Hinge;

    /// <summary>The line of the mouth from the middle (0) to the corner (1): wide, thin, and going down at its ends like that of somebody who has listened to requests all his life.</summary>
    public static Vector3 Mouth(float t) => new(.0400f * Sin(t * 1.35f), -.0640f - .0060f * t * t, -.0530f - .0640f * Cos(t * 1.35f));

    public static Hold Holds(Clay head, Vector3 at)
    {
        var q = In(at); if (q.Z > -.004f || q.Y is > -.022f or < -.135f) return head.At(at, .013f).Hold;
        var half = Vector3.Transform(q - Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, S.Open / 2)) + Hinge; float x = Abs(q.X), wide = .0012f + .034f * Smooth(.0405f, .062f, x) + .022f * Smooth(-.050f, -.004f, q.Z), jaw = Smooth(wide, -wide, half.Y + .0668f + .0045f * Smooth(.01f, .036f, x)), throat = Smooth(-.030f, -.004f, q.Z) * Smooth(-.07f, -.11f, q.Y);
        return new(S.Skull, (1 - jaw) * (1 - throat), S.Jaw, jaw * (1 - throat), S.Neck, throat);
    }

    public static Clay HeadClay()
    {
        const float W = B.Broad; var c = new Clay(); var open = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -S.Open);
        void Egg(float x, float y, float z, float a, float b, float d, float soft = .012f, Vector3 flow = default, int bone = S.Skull, Quaternion? turn = null, bool cut = false)
        {
            for (int s = x == 0 ? 1 : 0; s < 2; s++) { var p = Side(new(x, y, z), s); var q = turn ?? Quaternion.Identity; if (s == 0) q = new(q.X, -q.Y, -q.Z, q.W); if (bone == S.Jaw) (p, q) = (Dropped(p), open * q); c.Egg(bone, Out(p), new Vector3(a, b, d) * W, soft * W, Side(flow, s), q, cut); }
        }
        void Rod(Vector3 a, Vector3 b, float ra, float rb, float soft = .010f, int bone = S.Skull, Vector3 flow = default, bool cut = false) { for (int s = a.X == 0 && b.X == 0 ? 1 : 0; s < 2; s++) { int side = s; Vector3 P(Vector3 v) => Out(bone == S.Jaw ? Dropped(Side(v, side)) : Side(v, side)); c.Rod(bone, P(a), P(b), ra * W, rb * W, soft * W, flow == default ? Behind : Side(flow, s), cut: cut); } }

        // A low skull that goes back from the brow at once, broad over the ears.
        Egg(0, .026f, .026f, .0700f, .0580f, .0820f, .02f, Behind); Egg(0, .034f, -.022f, .0560f, .0380f, .0440f, .025f, Behind); Egg(0, .000f, .030f, .0660f, .0540f, .0620f, .03f, Behind); Egg(0, -.006f, -.030f, .0520f, .0480f, .0420f, .025f, Down);
        // The brow is one beam from side to side. Under it the eyes stand close together.
        Rod(new(.0001f, .0300f, -.0700f), new(.0260f, .0330f, -.0720f), .0085f, .0100f, .014f); Rod(new(.0260f, .0330f, -.0720f), new(.0530f, .0210f, -.0500f), .0100f, .0080f, .016f);
        // Cheeks: a high bone, and on it the swollen pad that old males have, from the eye down to the corner of the mouth.
        Rod(new(.0300f, -.0120f, -.0700f), new(.0560f, -.0060f, -.0460f), .0110f, .0120f, .016f); Egg(.0420f, -.0320f, -.0560f, .0190f, .0290f, .0240f, .014f, Down, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .28f)); Egg(.0520f, -.0360f, -.0260f, .0170f, .0360f, .0230f, .016f, Down); Egg(.0480f, -.0700f, -.0380f, .0170f, .0240f, .0260f, .014f, Down, S.Jaw);
        // The muzzle is a box that comes forward: flat on top, square in front, with a long upper lip.
        Egg(0, -.0330f, -.0700f, .0400f, .0260f, .0400f, .016f, Down); Egg(0, -.0460f, -.0880f, .0385f, .0205f, .0300f, .012f, Down); Egg(.0170f, -.0500f, -.0960f, .0230f, .0150f, .0215f, .010f, Down); Rod(new(0, -.0200f, -.0820f), new(0, -.0330f, -.1080f), .0170f, .0145f, .014f);
        // A long narrow ridge from between the eyes, and at its end a flat nose whose holes stand slanted and close together.
        Rod(new(0, .0240f, -.0730f), new(0, -.0080f, -.0830f), .0075f, .0088f, .010f); Rod(new(0, -.0080f, -.0830f), new(0, -.0290f, -.1100f), .0088f, .0092f, .009f); Egg(.0085f, -.0330f, -.1110f, .0082f, .0064f, .0080f, .005f); Egg(0, -.0340f, -.1150f, .0050f, .0056f, .0060f, .004f);
        Egg(.0074f, -.0352f, -.1185f, .0026f, .0044f, .0070f, .0022f, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.75f), cut: true);
        // The holes of the eyes, with a rim on which the lids lie and two heavy bags.
        Egg(.0260f, .0116f, -.0800f, .0180f, .0145f, .0160f, .008f, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.16f), cut: true);
        for (int i = 0; i < 12; i++) { Vector3 R(int k) { var (sin, cos) = SinCos(k / 12f * Tau); return new Vector3(.0260f, .0120f, -.0640f) + new Vector3(cos * .0186f, sin * .0155f - .0004f, -.0074f + .0036f * Abs(cos) * (cos > 0 ? 1.6f : .3f)); } float r = .0030f + .0014f * Max(0, -Sin((i + .5f) / 12f * Tau)); Rod(R(i), R(i + 1), r, r, .005f); }
        Rod(new(.0150f, -.0115f, -.0790f), new(.0440f, -.0080f, -.0660f), .0032f, .0032f, .007f); Rod(new(.0190f, -.0160f, -.0780f), new(.0430f, -.0140f, -.0680f), .0028f, .0030f, .007f);
        // The mouth stands a little open here. When the jaw comes up the lips meet.
        Egg(0, -.0690f, -.0760f, .0270f, .0050f, .0400f, .003f, cut: true); Egg(0, -.0740f, -.0440f, .0240f, .0145f, .0280f, .004f, cut: true);
        for (int i = 0; i < 7; i++) { Vector3 a = Mouth(i / 7f), b = Mouth((i + 1) / 7f), up = new(0, .0024f, .0010f), low = new(0, -.0044f, .0022f); float r = .0034f - .0010f * i / 7f, q = .0034f - .0010f * (i + 1) / 7f; Rod(a + up, b + up, r, q, .005f, flow: Down); Rod(a + low, b + low, r * 1.25f, q * 1.25f, .005f, S.Jaw, Down); }
        // The web of skin in each corner of the mouth.
        Egg(.0420f, -.0620f, -.0630f, .0110f, .0170f, .0190f, .006f, Down);
        // A broad lower jaw, a chin that goes back, and a pouch under it.
        Egg(0, -.0790f, -.0850f, .0330f, .0130f, .0240f, .008f, Down, S.Jaw); Egg(0, -.0900f, -.0700f, .0340f, .0170f, .0320f, .014f, Down, S.Jaw); Egg(0, -.1030f, -.0560f, .0260f, .0150f, .0260f, .016f, Down, S.Jaw); Rod(new(.0240f, -.0930f, -.0640f), new(.0620f, -.0460f, -.0020f), .0130f, .0140f, .018f, S.Jaw, Down);
        // A neck like a post.
        c.Rod(S.Neck, Out(new(0, -.020f, .040f)), B.Top + new Vector3(0, -.02f, .015f), .0840f, .0980f, .04f, Down).Rod(S.Neck, Out(new(0, -.085f, -.020f)), B.Top + new Vector3(0, -.020f, -.070f), .0440f, .0520f, .04f, Down);

        c.Relief = (at, d) =>
        {
            if (Abs(d) > .016f) return d; var q = In(at); float x = Abs(q.X), skin = Smooth(.016f, .002f, Abs(d)); var l = q.Y < -.067f ? Shut(q) : q; float front = Smooth(.0f, -.030f, q.Z);
            // Furrows that go from the brow up over the forehead like the lines in sand, and three that stand between the eyes.
            float bend = q.Y - 5f * x * x + .0070f * Hill(x, .010f) + .0050f * (At(q * 40) - .5f); d += skin * front * .0016f * Smooth(.038f, .044f, q.Y) * Smooth(.080f, .060f, q.Y) * Smooth(.052f, .034f, x) * Pow(.5f + .5f * Cos(bend * 760), 3);
            d += skin * front * .0017f * (Hill(x - .0058f, .0019f) + .8f * Hill(x, .0016f)) * Smooth(.010f, .020f, q.Y) * Smooth(.046f, .034f, q.Y);
            // Creases along the bridge of the nose, as when somebody smells something, and the fan beside the eye.
            d += skin * front * .0013f * Smooth(.004f, .010f, x) * Smooth(.026f, .016f, x) * Smooth(.004f, -.004f, q.Y) * Smooth(-.030f, -.020f, q.Y) * Pow(.5f + .5f * Cos((q.Y - .55f * x) * 900), 2);
            var eye = new Vector2(x - .0390f, q.Y - .0120f); float far = eye.Length(), way = Atan2(eye.Y, eye.X); d += skin * .0010f * Smooth(.003f, .009f, far) * Smooth(.030f, .014f, far) * Smooth(1.4f, .7f, Abs(way + .15f)) * Pow(.5f + .5f * Cos(way * 9 + 2 * At(q * 60)), 2);
            // The deep fold from the nose round the muzzle, a second behind it, and upright lines over the long lip.
            float Fold(Vector2 a, Vector2 b, float bow, float wide) { var o = new Vector2(x, l.Y) - a; var w = b - a; float t = Math.Clamp(Vector2.Dot(o, w) / w.LengthSquared(), 0, 1); var n = Vector2.Normalize(new Vector2(-w.Y, w.X)); return Hill((o - w * t - n * bow * 4 * t * (1 - t)).Length(), wide) * Smooth(0, .15f, t) * Smooth(1, .85f, t); }
            d += skin * front * (.0034f * Fold(new(.0170f, -.0160f), new(.0470f, -.0720f), .0060f, .0032f) + .0020f * Fold(new(.0400f, -.0200f), new(.0600f, -.0760f), .0060f, .0036f) + .0016f * Fold(new(.0410f, -.0720f), new(.0360f, -.1000f), .0010f, .0030f));
            float round = Atan2(x, -(l.Z + .053f)); d += skin * .0008f * Smooth(-.044f, -.050f, l.Y) * Smooth(-.0610f, -.0575f, l.Y) * Smooth(1.3f, .9f, round) * front * Pow(.5f + .5f * Cos(round * 38 + 3 * At(q * 60)), 2); d += skin * front * .0014f * Hill(x, .0016f) * Smooth(-.038f, -.042f, l.Y) * Smooth(-.062f, -.056f, l.Y);
            return d + skin * .0018f * (At(q * 48) - .5f) + skin * .0010f * (At(q * 120) - .5f);
        };
        return c;
    }

    /// <summary>What the robes do not cover: breast, forearms, shins. The rest is there to fill them.</summary>
    public static Clay BodyClay()
    {
        var c = new Clay(); Vector3 V(float x, float y, float z) => new(x, y, z); var back = Vector3.Normalize(new(0, -.95f, .30f));
        c.Rod(S.Pelvis, V(0, .885f, .055f), V(0, .975f, .062f), .098f, .094f, .05f, Down, 1.30f).Rod(S.Loin, V(0, .985f, .060f), V(0, 1.120f, .070f), .088f, .098f, .05f, Down, 1.30f).Egg(S.Chest, V(0, 1.215f, .030f), V(.150f, .160f, .108f), .04f, Down).Egg(S.Chest, V(0, 1.275f, .070f), V(.130f, .110f, .076f), .05f, back);
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 a = M(B.Shoulder), b = M(B.Elbow), f = M(B.Wrist), arm = Vector3.Normalize(b - a), fore = Vector3.Normalize(f - b), lies = Vector3.Normalize(fore + M(new(.25f, 0, .35f)));
            c.Rod(S.Chest, M(V(.05f, 1.320f, .012f)), M(V(.180f, 1.330f, .000f)), .046f, .046f, .04f, back).Egg(S.Arm + s, a, V(.056f, .058f, .056f), .03f, arm).Rod(S.Arm + s, a, b, .046f, .034f, .03f, arm).Rod(S.Fore + s, b, f, .038f, .0265f, .02f, lies).Egg(S.Fore + s, b + fore * .13f, V(.044f, .13f, .040f), .025f, lies, Turn(fore));
            Vector3 h = M(S.Hip), k = M(S.Knee), n = M(S.Ankle); c.Rod(S.Thigh + s, h, k, .078f, .050f, .04f, Down).Rod(S.Shin + s, k, n, .046f, .030f, .03f, Down).Egg(S.Shin + s, k + Vector3.Normalize(n - k) * .12f + V(0, 0, .020f), V(.044f, .095f, .040f), .02f, Down, Turn(Vector3.Normalize(n - k)));
        }
        c.Relief = (p, d) => Abs(d) > .02f ? d : d + Smooth(.02f, .002f, Abs(d)) * .005f * (At(p * 14) - .5f); return c;
    }
    private static Quaternion Turn(Vector3 way) => Frame(Vector3.Zero, way, Vector3.UnitX).Turn;
}
