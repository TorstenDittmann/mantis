using System.Numerics;
using Mantis.Rendering;
using MantisProject.Great;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using H = MantisProject.Great.SaruBones;
using Lump = MantisProject.Great.Clay;
using Pelt = MantisProject.Great.Hide;
using Grasp = MantisProject.Great.Hold;
using Skins = MantisProject.Great.Flesh;
using GreatCast = MantisProject.Great.Cast;

namespace MantisProject.Hounds;

/// <summary>
/// A snow monkey as it lives above Yunomori: a long heavy trunk in thick winter fur, a dark cape over hunched shoulders, a stub of a tail, two red pads to sit on, large hands, and a bare pink face in a wreath of pale tufts. It has the bones of Satori, so it moves with <see cref="SatoriMotion"/>.
/// The head is built where Sarugami has his and then put on this body. Made ahead by Art/hounds/macaque.cs.
/// </summary>
internal static class MacaqueBody
{
    /// <summary>How much smaller it is than it was built: half a metre from the seat to the crown.</summary>
    public const float Size = .50f;
    private const float Grip = 1.06f;
    private static readonly Vector3 Top = new(0, 1.450f, .010f), Head = new(0, 1.592f, -.118f), Off = Head - H.Head;
    public static readonly Physique Body = new() { Hips = new(0, .900f, .050f), Back = new(0, 1.165f, .080f), Top = Top, Head = Head, Hinge = Head + (H.Body.Hinge - H.Head), EyeAt = H.Body.EyeAt, EarAt = H.Body.EarAt, Open = S.Open, Shoulder = Shoulder, Elbow = Elbow, Wrist = Wrist, Hip = S.Hip, Knee = S.Knee, Ankle = S.Ankle, Fingers = [.. S.Fingers.Select(f => f.Select(p => p * Grip).ToArray())] };
    private static Vector3 Shoulder => new(.158f, 1.405f, -.020f);
    private static Vector3 Elbow => Shoulder + (S.Elbow - S.Shoulder);
    private static Vector3 Wrist => Elbow + (S.Wrist - S.Elbow);
    public static Matrix4x4 Joint(int i) => Matrix4x4.CreateFromQuaternion(Body.Bind[i].Turn) * Matrix4x4.CreateTranslation(Body.Bind[i].At);
    private static readonly Vector3 Down = -Vector3.UnitY, Behind = Vector3.Normalize(new(0, -.45f, 1));
    private static Quaternion Turn(Vector3 way) => Frame(Vector3.Zero, way, Vector3.UnitX).Turn;

    // ---------------------------------------------------------------- the head, in the measures of SaruClay

    /// <summary>The line of the mouth from the middle (0) to the corner (1). At its ends it goes up a little, so all of them look content.</summary>
    private static Vector3 Mouth(float t) => new(.0350f * Sin(t * 1.35f), -.0610f + .0040f * t * t * t, -.0500f - .0570f * Cos(t * 1.35f));

    private static Lump HeadClay()
    {
        const float W = H.Broad; var c = new Lump(); var open = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -S.Open);
        void Egg(float x, float y, float z, float a, float b, float d, float soft = .014f, Vector3 flow = default, int bone = S.Skull, Quaternion? turn = null, bool cut = false)
        {
            for (int s = x == 0 ? 1 : 0; s < 2; s++) { var p = Side(new(x, y, z), s); var q = turn ?? Quaternion.Identity; if (s == 0) q = new(q.X, -q.Y, -q.Z, q.W); if (bone == S.Jaw) (p, q) = (SaruClay.Dropped(p), open * q); c.Egg(bone, SaruClay.Out(p), new Vector3(a, b, d) * W, soft * W, Side(flow, s), q, cut); }
        }
        void Rod(Vector3 a, Vector3 b, float ra, float rb, float soft = .012f, int bone = S.Skull, Vector3 flow = default) { for (int s = a.X == 0 && b.X == 0 ? 1 : 0; s < 2; s++) { int side = s; Vector3 P(Vector3 v) => SaruClay.Out(bone == S.Jaw ? SaruClay.Dropped(Side(v, side)) : Side(v, side)); c.Rod(bone, P(a), P(b), ra * W, rb * W, soft * W, flow == default ? Behind : Side(flow, s)); } }
        // A round skull, and a face that is flat from the brow to the cheek.
        Egg(0, .030f, .022f, .0660f, .0600f, .0760f, .02f, Behind); Egg(0, .036f, -.020f, .0560f, .0420f, .0460f, .025f, Behind); Egg(0, .000f, .028f, .0640f, .0540f, .0600f, .03f, Behind); Egg(0, -.008f, -.028f, .0550f, .0500f, .0420f, .025f, Down);
        Rod(new(.0001f, .0290f, -.0680f), new(.0250f, .0310f, -.0700f), .0088f, .0104f, .016f); Rod(new(.0250f, .0310f, -.0700f), new(.0500f, .0190f, -.0500f), .0104f, .0082f, .018f);
        Rod(new(.0290f, -.0100f, -.0670f), new(.0540f, -.0050f, -.0440f), .0095f, .0105f, .018f); Egg(.0400f, -.0300f, -.0500f, .0190f, .0270f, .0220f, .018f, Down); Egg(.0500f, -.0350f, -.0240f, .0160f, .0340f, .0220f, .018f, Down); Egg(.0450f, -.0660f, -.0340f, .0160f, .0220f, .0250f, .016f, Down, S.Jaw);
        // The muzzle is short and round, with a full upper lip.
        Egg(0, -.0330f, -.0640f, .0370f, .0260f, .0360f, .018f, Down); Egg(0, -.0450f, -.0790f, .0335f, .0190f, .0270f, .014f, Down); Egg(.0135f, -.0475f, -.0870f, .0205f, .0145f, .0190f, .012f, Down); Rod(new(0, -.0180f, -.0760f), new(0, -.0310f, -.0960f), .0150f, .0135f, .014f);
        Rod(new(0, .0220f, -.0710f), new(0, -.0080f, -.0800f), .0068f, .0080f, .012f); Rod(new(0, -.0080f, -.0800f), new(0, -.0280f, -.0990f), .0080f, .0084f, .010f); Egg(.0078f, -.0315f, -.0995f, .0074f, .0058f, .0070f, .005f); Egg(0, -.0325f, -.1030f, .0046f, .0050f, .0054f, .004f);
        Egg(.0066f, -.0338f, -.1062f, .0023f, .0040f, .0060f, .0022f, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.80f), cut: true);
        Egg(.0250f, .0116f, -.0800f, .0134f, .0108f, .0152f, .008f, turn: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.12f), cut: true);
        for (int i = 0; i < 12; i++) { Vector3 R(int k) { var (sin, cos) = SinCos(k / 12f * Tau); return new Vector3(.0250f, .0120f, -.0640f) + new Vector3(cos * .0136f, sin * .0114f - .0002f, -.0074f + .0036f * Abs(cos) * (cos > 0 ? 1.6f : .3f)); } float r = .0027f + .0007f * Max(0, -Sin((i + .5f) / 12f * Tau)); Rod(R(i), R(i + 1), r, r, .006f); }
        Rod(new(.0170f, -.0070f, -.0755f), new(.0410f, -.0040f, -.0640f), .0024f, .0024f, .008f);
        Egg(0, -.0650f, -.0700f, .0270f, .0060f, .0400f, .003f, cut: true); Egg(0, -.0700f, -.0400f, .0290f, .0150f, .0290f, .004f, cut: true);
        for (int i = 0; i < 7; i++) { Vector3 a = Mouth(i / 7f), b = Mouth((i + 1) / 7f), up = new(0, .0024f, .0010f), low = new(0, -.0042f, .0022f); float r = .0032f - .0010f * i / 7f, q = .0032f - .0010f * (i + 1) / 7f; Rod(a + up, b + up, r, q, .006f, flow: Down); Rod(a + low, b + low, r * 1.25f, q * 1.25f, .006f, S.Jaw, Down); }
        Egg(0, -.0750f, -.0760f, .0290f, .0125f, .0220f, .010f, Down, S.Jaw); Egg(0, -.0850f, -.0640f, .0310f, .0165f, .0300f, .016f, Down, S.Jaw); Egg(0, -.0960f, -.0520f, .0250f, .0150f, .0250f, .018f, Down, S.Jaw); Rod(new(.0220f, -.0880f, -.0580f), new(.0580f, -.0450f, -.0020f), .0130f, .0140f, .020f, S.Jaw, Down);
        // A short neck that goes straight over into the shoulders.
        var root = Top - Off; c.Rod(S.Neck, SaruClay.Out(new(0, -.015f, .035f)), root + new Vector3(0, -.02f, .015f), .0900f, .1150f, .05f, Down).Rod(S.Neck, SaruClay.Out(new(0, -.085f, -.020f)), root + new Vector3(0, -.035f, -.060f), .0500f, .0660f, .05f, Down);
        c.Relief = (at, d) =>
        {
            if (Abs(d) > .014f) return d; var q = SaruClay.In(at); float x = Abs(q.X), skin = Smooth(.014f, .002f, Abs(d)), front = Smooth(.0f, -.030f, q.Z); var l = q.Y < -.064f ? SaruClay.Shut(q) : q;
            // Fine folds: under the eyes, across the bridge of the nose, over the brow, and one round the muzzle.
            float bend = q.Y - 5f * x * x + .0050f * (At(q * 40) - .5f); d += skin * front * .0008f * Smooth(.038f, .044f, q.Y) * Smooth(.066f, .054f, q.Y) * Smooth(.050f, .030f, x) * Pow(.5f + .5f * Cos(bend * 980), 3); d += skin * front * .0010f * Hill(x - .0050f, .0018f) * Smooth(.010f, .020f, q.Y) * Smooth(.042f, .032f, q.Y);
            var eye = new Vector2(x - .0250f, q.Y - .0100f); float far = eye.Length(), way = Atan2(eye.Y, eye.X); d += skin * front * .0009f * Smooth(-.4f, -.9f, way) * Smooth(-2.9f, -2.3f, way) * Smooth(.013f, .016f, far) * Smooth(.026f, .020f, far) * Pow(.5f + .5f * Cos(far * 1500), 2);
            float Fold(Vector2 a, Vector2 b, float bow, float wide) { var o = new Vector2(x, l.Y) - a; var w = b - a; float t = Math.Clamp(Vector2.Dot(o, w) / w.LengthSquared(), 0, 1); var n = Vector2.Normalize(new Vector2(-w.Y, w.X)); return Hill((o - w * t - n * bow * 4 * t * (1 - t)).Length(), wide) * Smooth(0, .15f, t) * Smooth(1, .85f, t); }
            d += skin * front * (.0018f * Fold(new(.0160f, -.0180f), new(.0420f, -.0600f), .0060f, .0030f)); d += skin * front * .0011f * Hill(x, .0014f) * Smooth(-.036f, -.040f, l.Y) * Smooth(-.060f, -.054f, l.Y);
            return d + skin * .0010f * (At(q * 60) - .5f) + skin * .0006f * (At(q * 140) - .5f);
        };
        return c;
    }
    private static Grasp Holds(Lump head, Vector3 at)
    {
        var q = SaruClay.In(at); if (q.Z > -.004f || q.Y is > -.022f or < -.125f) return head.At(at, .013f).Hold; var hinge = (H.Body.Hinge - H.Head) / H.Broad;
        var half = Vector3.Transform(q - hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, S.Open / 2)) + hinge; float x = Abs(q.X), wide = .0012f + .034f * Smooth(.0355f, .058f, x) + .022f * Smooth(-.050f, -.004f, q.Z), jaw = Smooth(wide, -wide, half.Y + .0636f - .0030f * Smooth(.01f, .034f, x)), throat = Smooth(-.030f, -.004f, q.Z) * Smooth(-.07f, -.11f, q.Y);
        return new(S.Skull, (1 - jaw) * (1 - throat), S.Jaw, jaw * (1 - throat), S.Neck, throat);
    }
    /// <summary>Where the bare face ends: a heart, with a point of hair between the brows.</summary>
    private static float Hairy(Vector3 q)
    {
        float x = Abs(q.X), n = .007f * (At(q * 44) - .5f), top = Smooth(.036f, .046f, q.Y - .30f * x + 7 * x * x * -.6f + .35f * Max(0, q.Z + .055f) + .010f * Hill(x, .011f) + n), side = Smooth(.041f, .053f, x + .55f * Max(0, q.Z + .046f) - .10f * Max(0, q.Y) + n), chin = Smooth(-.084f, -.094f, q.Y + n) * Smooth(-.112f, -.080f, q.Z); return Math.Clamp(Max(Max(top, side), Max(chin, Smooth(-.02f, .005f, q.Z))), 0, 1);
    }

    // ---------------------------------------------------------------- the body

    private static Lump BodyClay()
    {
        var c = new Lump(); Vector3 V(float x, float y, float z) => new(x, y, z); var back = Vector3.Normalize(new(0, -.95f, .30f));
        // Heavy at the bottom, a full belly, a deep narrow chest, and shoulders that hang forward.
        c.Rod(S.Pelvis, V(0, .895f, .060f), V(0, 1.02f, .070f), .128f, .132f, .06f, back, 1.12f).Egg(S.Loin, V(0, 1.11f, .045f), V(.158f, .190f, .152f), .06f, Down).Egg(S.Loin, V(0, 1.05f, -.030f), V(.130f, .150f, .105f), .06f, Down).Egg(S.Chest, V(0, 1.31f, .035f), V(.142f, .175f, .132f), .06f, Down).Egg(S.Chest, V(0, 1.39f, .060f), V(.128f, .100f, .092f), .06f, back)
         .Rod(S.Neck, Top + V(0, -.02f, .015f), Head + V(0, -.02f, .045f), .112f, .088f, .05f, Down).Rod(S.Pelvis, V(0, .925f, .165f), V(0, .880f, .238f), .030f, .020f, .03f, V(0, -.5f, 1)); // and the stub of a tail
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 a = M(Shoulder), b = M(Elbow), f = M(Wrist), arm = Vector3.Normalize(b - a), fore = Vector3.Normalize(f - b), lies = Vector3.Normalize(fore + M(new(.20f, 0, .40f)));
            c.Rod(S.Chest, M(V(.05f, 1.400f, .012f)), M(V(.146f, 1.418f, .002f)), .078f, .076f, .05f, back).Egg(S.Arm + s, a + arm * .02f, V(.080f, .086f, .084f), .04f, arm).Rod(S.Arm + s, a, b, .064f, .046f, .035f, arm).Egg(S.Arm + s, a + arm * .15f, V(.050f, .100f, .056f), .03f, arm, Turn(arm)).Rod(S.Fore + s, b, f, .043f, .027f, .025f, lies).Egg(S.Fore + s, b + fore * .085f, V(.056f, .104f, .054f), .025f, lies, Turn(fore));
            Vector3 h = M(S.Hip), k = M(S.Knee), n = M(S.Ankle), thigh = Vector3.Normalize(k - h), shin = Vector3.Normalize(n - k);
            c.Rod(S.Thigh + s, h, k, .100f, .058f, .05f, Down).Egg(S.Thigh + s, h + thigh * .14f + V(0, 0, .010f), V(.082f, .160f, .092f), .04f, Down, Turn(thigh)).Rod(S.Shin + s, k, n, .052f, .030f, .03f, Down).Egg(S.Shin + s, k + shin * .11f + V(0, 0, .018f), V(.046f, .095f, .046f), .03f, Down, Turn(shin)).Egg(S.Pelvis, M(V(.050f, .868f, .142f)), V(.044f, .046f, .040f), .025f, Down);
        }
        c.Relief = (p, d) => Abs(d) > .02f ? d : d + Smooth(.02f, .002f, Abs(d)) * .007f * (At(p * 13) - .5f); return c;
    }
    /// <summary>The two pads on which it sits have no hair, and in winter they are as red as the face.</summary>
    private static float Pads(Vector3 p) => Smooth(.056f, .040f, (new Vector3(Abs(p.X), p.Y, p.Z) - new Vector3(.050f, .852f, .176f)).Length());

    // ---------------------------------------------------------------- the coat: a skin where the hair ends, and solid tufts where the outline breaks

    private static bool OnArm(Vector3 q) => q.X > .20f && q.Y < Shoulder.Y - .05f && q.X > Mix(.17f, .22f, (Shoulder.Y - q.Y) * 3);
    private static float Deep(Vector3 p)
    {
        var q = Side(p, p.X < 0 ? 0 : 1); if (OnArm(q)) return .036f * Smooth(1.0f, .55f, Vector3.Dot(q - Elbow, S.Along) / Body.LowerArm); float cape = Smooth(1.18f, 1.36f, p.Y); return (.030f + .020f * cape) * Smooth(.10f, .26f, p.Y) * (1 - Pads(p));
    }
    /// <summary>From dark (0) over tawny (.5) to pale (1): a cape on back and shoulders, dark sleeves and shins, a pale breast and belly.</summary>
    private static float Tone(Vector3 p, Vector3 n)
    {
        var q = Side(p, p.X < 0 ? 0 : 1); float cloud = .10f * (Cloud(p * 6) - .5f); if (OnArm(q)) return .5f - .4f * Smooth(.45f, .60f, Vector3.Dot(q - Elbow, S.Along) / Body.LowerArm + cloud);
        float front = Smooth(-.030f, -.060f, p.Z + cloud) * Smooth(.125f, .105f, q.X + cloud) * Smooth(.84f, .90f, p.Y), cape = Smooth(1.20f, 1.25f, p.Y + cloud - .25f * Max(0, -p.Z)) * Smooth(-.05f, -.02f, p.Z + cloud), shin = Smooth(.27f, .22f, p.Y + cloud); return Math.Clamp(.5f + .5f * front - .5f * Max(cape, shin) * (1 - front), 0, 1);
    }
    private static float Mix(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);

    /// <summary>One solid tuft, broad soon after its root and with a point that turns away.</summary>
    private static void Tuft(Skins to, Vector3 p, Vector3 n, Vector3 lie, float length, float broad, float lift, float tone, float dice, Grasp hold)
    {
        lie -= n * Vector3.Dot(lie, n); if (lie.LengthSquared() < 1e-5f) return; lie = Vector3.Normalize(lie); lie = Vector3.Normalize(lie + Vector3.Cross(n, lie) * (dice - .5f) * .6f); var side = Vector3.Normalize(Vector3.Cross(lie, n)); length *= .8f + .45f * (dice * 13.7f % 1); broad *= .85f + .3f * (dice * 7.3f % 1); var from = p - lie * length * .22f;
        to.Sheet(6, 4, true, (u, v) =>
        {
            var (sn, cs) = SinCos(u * Tau); float wide = broad * .5f * Pow(Max(.004f, Sin(PI * Pow(.10f + .90f * v, .62f))), .8f); var core = from + lie * length * v + n * (length * (.10f * Sin(v * PI * .75f) + lift * v * v)) + new Vector3(0, -.10f * length * v * v, 0); return core + side * cs * wide + n * sn * wide * .62f;
        }, (_, _) => hold, (_, _) => new(0, tone, 0, 1), new(broad, length));
    }
    private static void Grow(Skins low, Skins high, Lump head, Pelt face, Lump body, Pelt trunk, float fine)
    {
        float large = fine > 3 ? 1.5f : fine > 1.5f ? 1.2f : 1; var taken = new List<(Vector3 At, float Room)>(); bool Room(Vector3 p, float broad) { broad *= .98f * large; foreach (var (at, room) in taken) if (Vector3.DistanceSquared(at, p) < (room + broad) * (room + broad) * .25f) return false; taken.Add((p, broad)); return true; }
        foreach (var (p, n, dice) in trunk.Scatter(5200, 77))
        {
            var q = Side(p, p.X < 0 ? 0 : 1); if (Pads(p) > .1f || p.Y < .17f || p.Y > Top.Y + .02f) continue; float fore = Vector3.Dot(q - Elbow, S.Along) / Body.LowerArm; var (hold, flow) = body.At(p, .028f); (float Long, float Broad, float Lift) = (0, 0, 0);
            // A cape over back and shoulders, sleeves that hang from the elbows, breeches behind the thighs, and the stub of the tail. Breast and belly stay calm.
            if (OnArm(q)) { if (fore is > -.95f and < .75f && (n.Z > .05f || q.Y > Elbow.Y && n.X * MathF.Sign(p.X) > .2f)) (Long, Broad, Lift) = (.120f, .052f, fore > -.25f ? .30f : .16f); }
            else if (p.Y > 1.17f && p.Z > -.06f) (Long, Broad, Lift) = (.165f, .068f, .18f); else if (Vector3.Distance(p, new(0, .890f, .225f)) < .045f) (Long, Broad, Lift) = (.110f, .044f, .25f);
            else if (p.Y is > .84f and < 1.17f && p.Z > .11f) (Long, Broad, Lift) = (.140f, .062f, .12f); else if (p.Y is > .17f and < .84f && n.Z > .30f) (Long, Broad, Lift) = (.120f, .052f, .22f); else if (p.Z < -.09f && p.Y > 1.22f && q.X < .09f) (Long, Broad, Lift) = (.120f, .056f, .16f);
            if (Long > 0 && Room(p, Broad)) Tuft(low, p + n * Deep(p) * .55f, n, flow, Long * large, Broad * large, Lift, Tone(p, n), dice, hold);
        }
        taken.Clear();
        foreach (var (p, n, dice) in face.Scatter(3600, 191))
        {
            // From the brow the hair goes back. From the cheeks it stands out like the petals of a flower, and there it is palest.
            var q = SaruClay.In(p); float hairy = Hairy(q), x = Abs(q.X), s = q.X < 0 ? -1 : 1; if (hairy < .35f || q.Z > .055f || q is { Z: < -.01f, Y: < .036f and > -.080f } && x < .036f) continue; if ((new Vector3(x, q.Y, q.Z) - (H.Body.EarAt / H.Broad + new Vector3(.0125f, .010f, .004f))).Length() < .026f) continue;
            bool cheek = q.Y < .030f; float top = Smooth(.02f, .06f, q.Y), chin = Smooth(-.070f, -.095f, q.Y) * Smooth(.0f, -.05f, q.Z); var flow = Vector3.Normalize(new Vector3(s * (cheek ? 1.5f : .25f), .30f * top - .75f * (1 - top) - .9f * chin, cheek ? .9f - .9f * chin : 1)); var hold = q.Y < -.05f && q.Z > 0 ? head.At(p, .02f).Hold : chin > .5f ? new Grasp(S.Jaw, 1) : new Grasp(S.Skull, .9f, S.Neck, .1f);
            var (Long, Broad, Lift) = cheek ? (.066f, .030f, .52f) : (.050f, .028f, q.Z < -.02f ? .40f : .16f); (Long, Broad) = (Long * H.Broad, Broad * H.Broad); if (Room(p, Broad)) Tuft(high, p + n * .004f, n, flow, Long * large, Broad * large, Lift, cheek || q.Z < -.040f ? 1 : .30f, dice, hold);
        }
    }

    /// <param name="fine">1 beside you, 2 across the pool, 4 from the road.</param>
    public static GreatCast[] Build(float fine)
    {
        var head = HeadClay(); var body = BodyClay(); var skin = new Skins(); var face = head.Skin(.0040f * fine, p => p.Y > H.Head.Y - .20f && p.Z < H.Head.Z + .11f);
        skin.Add(face, p => Holds(head, p), (p, n) => { var q = SaruClay.In(p); float x = Abs(q.X); return new(Math.Clamp(.62f + .30f * (Cloud(q * 24) - .5f) + .30f * Hill((new Vector2(x, q.Y) - new Vector2(.040f, -.022f)).Length(), .018f) + .16f * Hill((new Vector2(x, q.Y) - new Vector2(0, -.026f)).Length(), .012f) - .30f * Hill((new Vector2(x, q.Y) - new Vector2(.025f, .010f)).Length(), .014f) - .18f * Smooth(-.045f, -.060f, q.Y), 0, 1), Mix((.5f * ApeBody.Light(head, p, n, .008f) + .5f * ApeBody.Light(head, p, n, .022f)) * (1 - .9f * Smooth(.0165f, .0120f, new Vector2(x - .0250f, (q.Y - .0116f) * 1.15f).Length())) * (1 - .8f * Smooth(.0042f, .0018f, Abs(q.Y + .0625f - .10f * Max(0, x - .015f))) * Smooth(.036f, .030f, x) * Smooth(-.055f, -.065f, q.Z)), q.Y < .030f || q.Z < -.040f ? 1 : .30f, Hairy(q)), SaruFace.Skin, Hairy(q)); }, (p, n) => { var q = p - H.Head; return new Vector2(Atan2(q.X, -q.Z) * .115f, q.Y); });
        var rest = new Skins(); SaruFace.Parts(rest, true); var limbs = new Skins(); var trunk = body.Skin(.015f * fine);
        int begins = limbs.Vertices.Count; limbs.Add(trunk, p => body.At(p, .028f).Hold, (p, n) => { float pad = Smooth(.35f, .65f, Pads(p)); return new(.9f * pad, pad > .5f ? 1 : Tone(p, n), 0, 1 - pad); }, (p, n) => new(p.X + p.Z, p.Y));
        for (int i = begins; i < limbs.Vertices.Count; i++) { var v = limbs.Vertices[i]; limbs.Vertices[i] = v with { Position = v.Position + v.Normal * Deep(v.Position) }; }
        for (int s = 0; s < 2; s++)
        {
            var hand = SatoriClay.HandClay(s); var foot = SatoriClay.FootClay(s); var from = Side(S.Wrist, s); var to = Side(Wrist, s); int first = limbs.Vertices.Count;
            limbs.Add(hand.Skin(.0066f * fine), p => hand.At(p, .0045f).Hold, (p, n) => { float hair = Smooth(-.01f, -.04f, Vector3.Dot(Side(p, s) - S.Wrist, S.Along)); return new(.10f, .8f - .7f * hair, 0, hair); }, (p, n) => new(p.X + p.Z, p.Y)); for (int i = first; i < limbs.Vertices.Count; i++) { var v = limbs.Vertices[i]; var q = Side(v.Position - from + Side(S.Wrist, 0), s) - S.Wrist; float past = Max(0, Vector3.Dot(q, S.Along) - .075f); limbs.Vertices[i] = v with { Position = to + (v.Position - from - Side(S.Along, s) * (past * .34f) + v.Normal * (.0032f * Smooth(0, .03f, past))) * Grip }; } // Short thick fingers: long ones are a human hand.
            limbs.Add(foot.Skin(.0095f * fine), p => foot.At(p, .006f).Hold, (p, n) => { float hair = Smooth(.08f, .11f, p.Y); return new(.10f, .8f - .7f * hair, 0, hair); }, (p, n) => new(p.X, p.Z));
        }
        var tufts = new Skins(); var wreath = new Skins(); Grow(tufts, wreath, head, face, body, trunk, fine); void Up(Skins f) { for (int i = 0; i < f.Vertices.Count; i++) f.Vertices[i] = f.Vertices[i] with { Position = f.Vertices[i].Position + Off }; }
        Up(skin); Up(rest); Up(wreath); return [skin.Part("face", SaruFace.Bend(face)).Less((int)(9000 / fine)), rest.Part("mouth"), limbs.Part("limbs").Less((int)(9000 / fine)), tufts.Part("coat"), wreath.Part("wreath")];
    }
}
