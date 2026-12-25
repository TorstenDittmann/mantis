using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Yokai.Clay;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Yokai;

/// <summary>
/// The body of the kappa as it was built: as tall as a child of eight, squatting a little, looking north (-Z), its left side at -X.
/// It is an old thing out of a mill pond: a snapping turtle's beak and shell, a toad's skin, the legs of a frog, arms that are too long.
/// </summary>
internal static class KappaBody
{
    public const int Pelvis = 0, Belly = 1, Chest = 2, Neck = 3, Skull = 4, Jaw = 5, Lid = 6, Eye = 8, Tail = 10, Arm = 11, ArmBones = 11, Leg = 33, LegBones = 4, Shell = 41, Throat = 42, Bones = 43;
    // What a point is made of, in w of the vertex color. From 0 to 1 skin turns into the plates of the belly.
    public const float Plate = 1, Horn = 2, Beak = 3, Ball = 4, Mouth = 5, Web = 6;

    public static readonly Vector3 Root = new(0, .405f, .055f), Waist = new(0, .50f, .035f), Heart = new(0, .60f, .010f), Nape = new(0, .735f, -.040f), Head = new(0, .845f, -.075f), Nose = new(0, .885f, -.29f), Hinge = new(0, .862f, -.105f), Chin = new(0, .835f, -.27f);
    /// <summary>The joints of the right arm: shoulder, elbow, wrist, knuckles. And of the right leg: hip, knee, ankle, ball of the foot, toes.</summary>
    public static readonly Vector3[] ArmAt = [new(.148f, .695f, -.030f), new(.310f, .525f, .035f), new(.415f, .335f, -.085f), new(.450f, .280f, -.125f)], LegAt = [new(.082f, .395f, .045f), new(.205f, .285f, -.120f), new(.172f, .075f, .035f), new(.196f, .026f, -.075f), new(.216f, .012f, -.175f)];
    /// <summary>From the thumb of the right hand to its last finger.</summary>
    public static readonly Vector3 Across = Vector3.Normalize(Vector3.UnitX - Palm * Palm.X);
    private static Vector3 Palm => Vector3.Normalize(ArmAt[3] - ArmAt[2]);
    /// <summary>The fingers of the right hand: root, middle, tip. The thumb comes first.</summary>
    public static readonly Vector3[][] Fingers = Grown();
    public static readonly Vector3 EyeAt = new(.080f, .930f, -.150f), Dish = new(0, .992f, -.082f), ShellAt = new(0, .585f, .060f), TailEnd = new(0, .345f, .205f);
    public const float EyeWide = .0300f, DishWide = .080f;
    /// <summary>The way that an eye looks when the kappa looks straight ahead.</summary>
    public static readonly Vector3 EyeWay = Vector3.Normalize(new(.62f, .06f, -.80f));
    private static readonly Quaternion Lean = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.20f), Upright = Quaternion.Conjugate(Lean);

    public static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;
    private static Vector3 Right(Vector3 p) => p with { X = Abs(p.X) };

    private static Vector3[][] Grown()
    {
        var way = Vector3.Normalize(ArmAt[3] - ArmAt[2]); var all = new Vector3[4][]; float[] turn = [-1.05f, -.36f, .02f, .40f], first = [.036f, .046f, .050f, .043f], last = [.034f, .042f, .046f, .040f], from = [-.020f, -.019f, 0, .019f], back = [-.045f, -.004f, 0, -.006f];
        for (int f = 0; f < 4; f++)
        {
            var (s, c) = SinCos(turn[f]); var out_ = way * c + Across * s; var root = ArmAt[3] + Across * from[f] + way * back[f]; var down = -Vector3.Normalize(Vector3.Cross(Across, way)); if (down.Y > 0) down = -down;
            all[f] = [root, root + out_ * first[f], root + out_ * first[f] + Vector3.Normalize(out_ + down * .35f) * last[f]];
        }
        return all;
    }

    /// <summary>A bone from one joint to the next, with the right side of the kappa as its X.</summary>
    public static (Vector3 At, Quaternion Turn) Frame(Vector3 from, Vector3 to, Vector3 right)
    {
        var y = Vector3.Normalize(to - from); var x = right - y * Vector3.Dot(right, y); x = x.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(x); var z = Vector3.Cross(x, y);
        return (from, Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }
    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Joints();
    public static readonly Joint[] Rest = [.. Bind.Select((b, i) => new Joint($"k{i}", -1, b.At, b.Turn, Vector3.One))];
    private static (Vector3, Quaternion)[] Joints()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Bones];
        b[Pelvis] = Frame(Root, Waist, x); b[Belly] = Frame(Waist, Heart, x); b[Chest] = Frame(Heart, Nape, x); b[Neck] = Frame(Nape, Head, x); b[Skull] = (Head, Quaternion.Identity); b[Jaw] = (Hinge, Quaternion.Identity); b[Tail] = Frame(new(0, .37f, .15f), TailEnd, x); b[Shell] = (ShellAt, Quaternion.Identity); b[Throat] = (new(0, .80f, -.13f), Quaternion.Identity);
        for (int s = 0; s < 2; s++)
        {
            b[Lid + s] = (Side(EyeAt, s), Quaternion.Identity); b[Eye + s] = (Side(EyeAt, s), Quaternion.Identity); int a = Arm + s * ArmBones, l = Leg + s * LegBones;
            for (int k = 0; k < 3; k++) b[a + k] = Frame(Side(ArmAt[k], s), Side(ArmAt[k + 1], s), x);
            for (int f = 0; f < 4; f++) for (int k = 0; k < 2; k++) b[a + 3 + f * 2 + k] = Frame(Side(Fingers[f][k], s), Side(Fingers[f][k + 1], s), x);
            for (int k = 0; k < 4; k++) b[l + k] = Frame(Side(LegAt[k], s), Side(LegAt[k + 1], s), x);
        }
        return b;
    }

    // ---------------------------------------------------------------- the clay

    /// <summary>The skin of everything but the beak, the shell and the claws.</summary>
    private static Clay Hide()
    {
        var c = new Clay(); var front = Vector3.UnitZ;
        // A lean old trunk: a pot belly under a narrow chest.
        c.Limb(Pelvis, new(0, .400f, .060f), new(0, .455f, .050f), .108f, .118f, .05f, .92f, front).Limb(Belly, new(0, .470f, .006f), new(0, .540f, .006f), .142f, .128f, .05f, 1f, front).Limb(Chest, new(0, .600f, .010f), new(0, .690f, -.020f), .118f, .094f, .05f, .86f, front)
         .Limb(Chest, new(-.10f, .702f, -.022f), new(.10f, .702f, -.022f), .050f, .050f, .05f)
         .Limb(Neck, new(0, .715f, -.035f), new(0, .850f, -.080f), .066f, .056f, .045f).Limb(Tail, new(0, .385f, .130f), TailEnd, .046f, .007f, .05f);
        // The head: broad and low like that of a toad, with a throat that breathes.
        c.Ball(Skull, new(0, .912f, -.088f), new(.112f, .078f, .108f), .03f).Ball(Skull, new(0, .885f, -.165f), new(.084f, .050f, .100f), .04f).Ball(Throat, new(0, .815f, -.120f), new(.066f, .040f, .072f), .045f)
         .Limb(Skull, new(-.030f, .915f, -.220f), new(.030f, .915f, -.220f), .012f, .012f, .03f);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(float x, float y, float z) => Side(new(x, y, z), side); Vector3 T(Vector3 v) => Side(v, side); var eye = T(EyeAt); var way = T(EyeWay);
            c.Limb(Skull, S(.066f, .872f, -.075f), S(.070f, .862f, -.150f), .040f, .026f, .035f).Limb(Skull, S(.045f, .905f, -.225f), S(.066f, .880f, -.175f), .013f, .019f, .03f)
             .Ball(Skull, eye - way * .004f, new(.0375f), .016f)
             // A heavy brow, and bags under the eyes.
             .Limb(Skull, S(.034f, .944f, -.200f), S(.088f, .967f, -.150f), .0090f, .0105f, .016f).Limb(Skull, S(.088f, .967f, -.150f), S(.122f, .944f, -.108f), .0105f, .007f, .016f)
             .Limb(Skull, eye + way * .020f + new Vector3(0, -.029f, 0) + T(new(-.018f, 0, -.014f)), eye + way * .012f + new Vector3(0, -.031f, 0) + T(new(.016f, 0, .014f)), .0065f, .0065f, .012f)
             .Limb(Skull, eye + way * .022f + new Vector3(0, -.042f, 0) + T(new(-.018f, 0, -.012f)), eye + way * .010f + new Vector3(0, -.044f, 0) + T(new(.018f, 0, .016f)), .0055f, .0060f, .012f);
            // Arms and hands.
            int a = Arm + s * ArmBones; Vector3 J(int k) => T(ArmAt[k]);
            c.Ball(Chest, S(.128f, .700f, -.026f), new(.054f, .050f, .050f), .04f).Limb(a, J(0), J(1), .040f, .027f, .045f).Limb(a, Vector3.Lerp(J(0), J(1), .25f) + new Vector3(0, .003f, -.010f), Vector3.Lerp(J(0), J(1), .62f) + new Vector3(0, 0, -.010f), .032f, .024f, .02f)
             .Ball(a + 1, J(1) + new Vector3(0, .002f, .010f), new(.024f, .024f, .022f), .012f).Limb(a + 1, J(1), J(2), .028f, .0175f, .020f).Limb(a + 1, Vector3.Lerp(J(1), J(2), .08f) + T(new(.010f, 0, 0)), Vector3.Lerp(J(1), J(2), .52f) + T(new(.006f, 0, 0)), .025f, .019f, .02f)
             .Ball(a + 2, J(2) + T(Across * .012f + new Vector3(0, .006f, .002f)), new(.0125f), .012f).Limb(a + 2, J(2), J(3), .0185f, .020f, .02f, .72f, Bump(ArmAt[2], ArmAt[3])).Limb(a + 2, Vector3.Lerp(J(2), J(3), .45f) - T(Across * .012f), J(3) - T(Across * .018f), .014f, .0115f, .016f).Limb(a + 2, Vector3.Lerp(J(2), J(3), .45f) + T(Across * .010f), J(3) + T(Across * .018f), .014f, .0110f, .016f);
            for (int f = 0; f < 4; f++) { var g = Fingers[f]; int b = a + 3 + f * 2; c.Limb(b, T(g[0]), T(g[1]), .0098f, .0078f, .010f).Ball(b + 1, T(g[1]), new(.0092f), .006f).Limb(b + 1, T(g[1]), T(g[2]), .0076f, .0066f, .006f).Ball(b + 1, T(Vector3.Lerp(g[1], g[2], .84f)), new(.0083f), .006f); }
            // Legs like those of a frog that has learned to stand.
            int l = Leg + s * LegBones; Vector3 K(int k) => T(LegAt[k]);
            c.Ball(Pelvis, S(.080f, .392f, .070f), new(.068f, .062f, .066f), .05f).Limb(l, K(0), K(1), .084f, .043f, .045f).Limb(l, Vector3.Lerp(K(0), K(1), .15f) + new Vector3(0, .022f, -.006f), Vector3.Lerp(K(0), K(1), .72f) + new Vector3(0, .014f, -.008f), .056f, .040f, .03f)
             .Ball(l + 1, K(1) + new Vector3(0, .006f, -.012f), new(.031f, .029f, .026f), .016f).Limb(l + 1, K(1), K(2), .040f, .0215f, .025f).Limb(l + 1, Vector3.Lerp(K(1), K(2), .12f) + new Vector3(0, 0, .020f), Vector3.Lerp(K(1), K(2), .55f) + new Vector3(0, 0, .016f), .034f, .024f, .02f)
             .Ball(l + 2, K(2) + T(new(.017f, .002f, 0)), new(.013f), .012f).Ball(l + 2, K(2) + T(new(-.016f, .006f, 0)), new(.013f), .012f).Ball(l + 2, K(2) + new Vector3(0, -.045f, .030f), new(.024f, .027f, .030f), .03f).Limb(l + 2, K(2) + new Vector3(0, -.015f, 0), K(3), .029f, .021f, .03f);
            for (int t = 0; t < 4; t++) { var g = Toe(t); c.Limb(l + 2, T(g[0]), T(g[1]), .0155f, .0125f, .016f).Ball(l + 3, T(g[1]) + new Vector3(0, .002f, 0), new(.0142f), .008f).Limb(l + 3, T(g[1]), T(g[2]), .0118f, .0088f, .010f); }
            // The hole for the eye, and a nostril.
            c.Cut(p => Vector3.Distance(p, eye) - EyeWide - .0008f, eye, EyeWide + .002f, .003f);
            // The slit between the lids: long, and a little higher at the outer end.
            var across = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var upward = Vector3.Cross(across, way); float tilt = side == 0 ? .16f : -.16f;
            c.Cut(p => { var q = p - eye - way * .030f; float x = Vector3.Dot(q, across), y = Vector3.Dot(q, upward); return Egg(new(x, y + tilt * x, Vector3.Dot(q, way)), new(.0275f, .0185f, .026f)); }, eye + way * .03f, .03f, .005f);
            // The drum of an ear lies behind the jaw.
            var drum = S(.103f, .893f, -.050f); c.Press(p => { float r = Vector3.Distance(p, drum); return -.0035f * Smooth(.017f, .013f, r) + .0025f * Ridge(r - .0165f, .0028f); }, drum, .03f);
        }
        // The place where the beak comes out of the skin, and the mouth behind it.
        c.Cut(p => MouthGap(p), new(0, .862f, -.200f), .13f, .006f);
        // The dish: a rim of bone and a hollow for the water.
        c.Add(Skull, p => { var q = p - (Dish + new Vector3(0, -.007f, 0)); float r = new Vector2(q.X, q.Z).Length() - DishWide - .004f; float wave = .0012f * Sin(Atan2(q.X, q.Z) * 5 + 1) + .0007f * Sin(Atan2(q.X, q.Z) * 13); return new Vector2(r, q.Y - wave).Length() - .0088f; }, Dish, DishWide + .02f, .016f)
         .Add(Skull, p => { var q = p - (Dish + new Vector3(0, -.022f, 0)); return new Vector2(new Vector2(q.X, q.Z).Length() - DishWide + .003f, q.Y * .8f).Length() - .0125f; }, Dish + new Vector3(0, -.022f, 0), DishWide + .02f, .022f)
         .Add(Skull, p => { var q = p - (Dish + new Vector3(0, -.042f, 0)); return new Vector2(new Vector2(q.X, q.Z).Length() - DishWide + .006f, q.Y * .8f).Length() - .0165f; }, Dish + new Vector3(0, -.042f, 0), DishWide + .02f, .03f)
         .Cut(p => Egg(p - (Dish + new Vector3(0, .006f, 0)), new(DishWide, .036f, DishWide)), Dish, DishWide + .01f, .005f);
        // Skin that is too large for it: rings around the neck, folds where limbs bend, knuckles.
        c.Press(p => { var q = Right(p); float neck = Smooth(.70f, .74f, p.Y) * Smooth(.865f, .83f, p.Y) * Smooth(-.17f, -.12f, p.Z); float a = p.Y * 1.0f + p.Z * .35f + .010f * Noise.At(p * 22); return neck * (-.0050f * Ridge((a / .021f - Floor(a / .021f)) - .5f, .20f) + .0015f); }, new(0, .79f, -.05f), .16f)
         .Press(p => Fold(p, 34, .0045f) * (.35f + .65f * Smooth(.05f, .11f, Abs(p.X))) * Smooth(.40f, .47f, p.Y) * Smooth(.66f, .58f, p.Y), new(0, .53f, 0), .20f)
         .Press(p => Fold(p * new Vector3(.55f, 1.7f, 1), 60, .0021f) * Smooth(.034f, .046f, Vector3.Distance(Right(p), EyeAt)) * Smooth(.80f, .85f, p.Y) * Smooth(.985f, .965f, p.Y), new(0, .90f, -.12f), .17f);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 T(Vector3 v) => Side(v, side);
            foreach (var (joint, reach, size) in ((Vector3, float, float)[])[(ArmAt[1], .070f, .0062f), (ArmAt[2], .048f, .0034f), (LegAt[1], .085f, .0055f), (LegAt[2], .065f, .0050f), (LegAt[0], .110f, .0070f), (ArmAt[0], .085f, .0060f)])
                c.Press(p => Fold(p * new Vector3(.8f, 1.5f, .9f), 58, size) * Smooth(reach, reach * .4f, Vector3.Distance(p, T(joint))), T(joint), reach);
            // Tendons on the back of the hand, warts on shoulders, arms and thighs.
            c.Press(p => Warts(p, 40, .0078f, .20f), T(new(.22f, .60f, 0)), .22f).Press(p => Warts(p, 38, .0085f, .20f), T(new(.15f, .28f, 0)), .22f);
            // Sinews: at the wrist and the heel they stand out like strings, on forearm and shin the muscle lies between them.
            void Sinews(Vector3 a, Vector3 b, Vector3 out_, float from, float to, float high) { var way = Vector3.Normalize(b - a); float l = Vector3.Distance(a, b); var x = Vector3.Normalize(Vector3.Cross(way, out_)); var z = Vector3.Cross(x, way); c.Press(p => { var q = p - a; float t = Vector3.Dot(q, way) / l, on = Smooth(from, from + .2f, t) * Smooth(to, to - .12f, t); if (on <= 0) return 0; float turn = Atan2(Vector3.Dot(q, x), Vector3.Dot(q, z)) + .25f * Sin(t * 7); return on * high * (1.5f * Ridge(turn, .20f) + Ridge(turn - .85f, .17f) + Ridge(turn + .80f, .17f) + .8f * Ridge(Abs(turn) - 2.2f, .2f) - .45f); }, Vector3.Lerp(a, b, (from + to) / 2), l * (to - from) * .6f + .03f); }
            Sinews(T(ArmAt[1]), T(ArmAt[2]), -Vector3.UnitZ, .30f, 1.12f, .0030f); Sinews(T(LegAt[1]), T(LegAt[2]), Vector3.UnitZ, .35f, 1.10f, .0042f); Sinews(T(LegAt[0]), T(LegAt[1]), Vector3.UnitY, .20f, .95f, .0042f); Sinews(T(ArmAt[0]), T(ArmAt[1]), Vector3.UnitX, .15f, .85f, .0030f);
        }
        c.Press(p => Warts(p, 46, .0034f) * Smooth(.90f, .93f, p.Y + .25f * (p.Z + .15f)) * Smooth(.982f, .965f, p.Y) * Smooth(.036f, .050f, Vector3.Distance(Right(p), EyeAt)), new(0, .93f, -.09f), .15f);
        return c;
    }
    private static float Fold(Vector3 p, float often, float deep) => deep * (Noise.Folds(p * often) - .75f);
    /// <summary>Warts of all sizes, thick where the noise says so. They sit on the back and the outside.</summary>
    private static float Warts(Vector3 p, float often, float high, float more = 0)
    {
        var q = p * often; var cell = new Vector3(Floor(q.X), Floor(q.Y), Floor(q.Z)); float best = 0;
        for (int i = 0; i < 27; i++)
        {
            var o = cell + new Vector3(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1); int a = (int)(o.X * 7 + o.Z * 131), b = (int)(o.Y * 13 + o.Z * 17); float size = Noise.Dice(a, b, 3); if (size < .62f) continue;
            var at = o + new Vector3(Noise.Dice(a, b, 4), Noise.Dice(a, b, 5), Noise.Dice(a, b, 6)) * .7f + new Vector3(.15f); float r = Vector3.Distance(q, at) / (.18f + .42f * (size - .62f) / .38f); if (r < 1) best = Max(best, (1 - r * r) * (1 - r * r) * (.35f + 1.6f * (size - .62f)));
        }
        return best * high * Smooth(.36f - more, .56f - more * .5f, Noise.At(p * 9 + new Vector3(4))) * Smooth(-.085f - more * .4f, -.02f, p.Z + .35f * Math.Max(0, Abs(p.X) - .13f) + (p.Y > .88f ? .12f : 0));
    }
    private static Vector3 Bump(Vector3 a, Vector3 b) => Vector3.Normalize(Vector3.Cross(Across, b - a));
    /// <summary>A toe of the right foot: root, joint, tip.</summary>
    public static Vector3[] Toe(int t)
    {
        float turn = -.62f + t * .40f, l = t is 1 or 2 ? 1.12f : .92f; var (s, c) = SinCos(turn + .20f); var way = new Vector3(s, 0, -c); var root = LegAt[2] + new Vector3(0, -.044f, -.025f) + way * .030f; var mid = root + way * .062f * l - new Vector3(0, .010f, 0); return [root, mid, mid + way * .066f * l + new Vector3(0, -.0065f, 0)];
    }

    // ---- The beak

    /// <summary>How high the edge of the upper beak is. It hangs down into a hook in front and rises toward the corner of the mouth.</summary>
    private static float Bite(Vector3 p) { float t = Smooth(-.250f, -.306f, p.Z); return .8605f + .0060f * Ridge(p.Z + .238f, .020f) - .040f * t * t * Ridge(p.X, .024f) - .0045f * Smooth(-.20f, -.13f, p.Z) + .0022f * Sin(p.Z * 95); }
    /// <summary>Above 0 outside of the gap of the mouth.</summary>
    private static float MouthGap(Vector3 p) { float to = Smooth(-.115f, -.150f, p.Z) * .010f - .0035f; return Max(Abs(p.Y - Bite(p) + .003f) - to, p.Z + .118f); }
    private static Clay Upper()
    {
        var c = new Clay(); c.Add(Skull, p =>
        {
            float narrow = 1 - .66f * Smooth(-.175f, -.315f, p.Z), outer = Egg((p - new Vector3(0, .872f, -.180f)) / new Vector3(narrow, 1, 1), new(.0850f, .0480f, .1300f)) * narrow, roof = Egg((p - new Vector3(0, .868f, -.180f)) / new Vector3(narrow, 1, 1), new(.0765f, .0400f, .1190f)) * narrow, behind = p.Z + .196f - .62f * Abs(p.X) - .55f * Math.Max(0, p.Y - .885f) + .004f * Sin(p.X * 130), cut = Bite(p) - p.Y;
            return Max(Max(outer, -roof), Max(behind, cut) * .85f);
        }, new(0, .875f, -.22f), .13f, .004f);
        // The hook, like that of a snapping turtle.
        c.Limb(Skull, new(0, .893f, -.272f), new(0, .866f, -.312f), .0140f, .0100f, .016f).Limb(Skull, new(0, .866f, -.312f), new(0, .828f, -.314f), .0100f, .0022f, .008f);
        // A ridge along the top, wear at the edge, and the nostrils.
        c.Press(p => .0045f * Ridge(p.X, .009f) * Smooth(.885f, .90f, p.Y) * Smooth(-.31f, -.27f, p.Z) + .0011f * Sin((p.Z + .3f * p.Y) * 240 + 3 * Noise.At(p * 30)) * Smooth(.865f, .885f, p.Y), new(0, .88f, -.23f), .12f);
        for (int s = 0; s < 2; s++) { var at = Side(new(.0145f, .9085f, -.262f), s); c.Cut(p => Cone(p, at + new Vector3(0, .006f, -.004f), at + new Vector3(0, -.012f, .014f), .0052f, .0040f), at, .02f, .004f); }
        return c;
    }
    private static Clay Lower()
    {
        var c = new Clay(); var chin = new Vector3(0, .868f, -.176f);
        c.Add(Jaw, p =>
        {
            float narrow = 1 - .66f * Smooth(-.175f, -.305f, p.Z), outer = Egg((p - chin) / new Vector3(narrow, 1, 1), new(.0760f, .046f, .1120f)) * narrow, floor = Egg((p - (chin + new Vector3(0, .012f, 0))) / new Vector3(narrow, 1, 1), new(.0685f, .039f, .103f)) * narrow, top = p.Y - (Bite(p with { Z = Math.Max(p.Z, -.262f) }) - .0035f + .012f * Smooth(-.255f, -.285f, p.Z)), behind = p.Z + .185f - .60f * Abs(p.X) - .3f * (.86f - p.Y);
            return Max(Max(outer, -floor), Max(behind, top) * .85f);
        }, new(0, .845f, -.21f), .12f, .004f);
        c.Press(p => .0010f * Sin((p.Z - .4f * p.Y) * 260 + 3 * Noise.At(p * 30)), new(0, .84f, -.22f), .12f); return c;
    }
    /// <summary>The soft underside of the jaw, and the tongue in it.</summary>
    private static Clay Chops()
    {
        var c = new Clay(); c.Ball(Jaw, new(0, .848f, -.160f), new(.070f, .024f, .088f), .02f); for (int s = 0; s < 2; s++) c.Limb(Jaw, Side(new(.062f, .852f, -.105f), s), Side(new(.048f, .844f, -.205f), s), .020f, .014f, .03f);
        c.Cut(p => Egg(p - new Vector3(0, .866f, -.180f), new(.062f, .024f, .095f)), new(0, .866f, -.18f), .10f, .006f); return c;
    }

    // ---- The shell

    /// <summary>The place on the shell: right, up along the back, and out of it.</summary>
    public static Vector3 OnShell(Vector3 p) => Vector3.Transform(p - ShellAt, Upright);
    public const float ShellHigh = .262f, ShellWide = .196f;
    /// <summary>The way to the seam between the two nearest plates, and the way to the middle of the nearest.</summary>
    public static (float Seam, float Middle, float Rim) Plates(Vector3 q)
    {
        float x = Abs(q.X), y = q.Y, one = 9, two = 9, r = Sqrt(x * x / (ShellWide * ShellWide) + y * y / (ShellHigh * ShellHigh));
        void Near(float px, float py, float wide) { float d = Sqrt((x - px) * (x - px) * wide + (y - py) * (y - py)); if (d < one) (one, two) = (d, one); else if (d < two) two = d; }
        for (int i = -2; i <= 2; i++) Near(0, i * .098f, .9f); for (int i = 0; i < 4; i++) Near(.112f, -.150f + i * .098f, 1.0f);
        float around = Atan2(x / ShellWide, y / ShellHigh) / PI * 12, side = Abs(around - Floor(around) - .5f), rim = r - .82f, seam = (two - one) * .5f;
        return rim > 0 ? (Math.Min(rim * .20f, (.5f - side) * .058f), one, rim) : (Math.Min(seam, -rim * .20f), one, rim);
    }
    private static Clay Back()
    {
        var c = new Clay(); c.Add(Shell, p =>
        {
            var q = OnShell(p); float around = Atan2(Abs(q.X) / ShellWide, q.Y / ShellHigh) / PI * 12, saw = Smooth(.35f, .9f, around / 12) * .010f * (Abs(around - Floor(around) - .5f) * -2 + .6f);
            float k = 1 + saw / .2f; float dome = Egg(q, new(ShellWide * k, ShellHigh * k, .134f)), under = -(q.Z + .018f - .020f * (q.X * q.X / (ShellWide * ShellWide) + q.Y * q.Y / (ShellHigh * ShellHigh)));
            // The rim turns up a little, like the brim of a hat.
            float r = Sqrt(q.X * q.X / (ShellWide * ShellWide) + q.Y * q.Y / (ShellHigh * ShellHigh)), brim = Max((r - 1.035f * k) * .19f, Abs(q.Z - .006f - .05f * Math.Max(0, r - .85f)) - .0085f); float d = Max(dome, under), h = Math.Max(0, .012f - Abs(d - brim)) / .012f; return Math.Min(d, brim) - h * h * .003f;
        }, ShellAt, .30f, .01f);
        c.Press(p =>
        {
            var q = OnShell(p); if (q.Z < -.004f) return 0; var (seam, middle, rim) = Plates(q); float grown = Smooth(0, .035f, seam), n = Noise.At(p * 26);
            // Three keels, each plate a hill, seams between them, and what stones have broken off in a hundred years.
            float hill = rim < 0 ? .0145f * (1 - Smooth(0, .068f, middle)) + .0060f * Ridge(q.X, .012f) * (1 - Smooth(.02f, .05f, middle)) : .002f;
            return -.0052f * Ridge(seam, .0032f) + .0035f * grown + hill + .0040f * (n - .5f) - .006f * Smooth(.66f, .74f, Noise.At(p * 13 + new Vector3(9))) * Smooth(.4f, .6f, Noise.At(p * 55));
        }, ShellAt, .32f);
        return c;
    }

    private static Clay Claws()
    {
        var c = new Clay(); for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 T(Vector3 v) => Side(v, side);
            for (int f = 0; f < 4; f++) { var g = Fingers[f]; var w = Vector3.Normalize(g[2] - g[1]); int b = Arm + s * ArmBones + 3 + f * 2 + 1; var a = g[2] - w * .010f + new Vector3(0, .0022f, 0); c.Limb(b, T(a), T(a + w * .013f), .0058f, .0044f, .004f).Limb(b, T(a + w * .013f), T(a + w * .025f + new Vector3(0, -.0055f, .002f)), .0044f, .0009f, .005f); }
            for (int t = 0; t < 4; t++) { var g = Toe(t); var w = Vector3.Normalize(g[2] - g[1]); int b = Leg + s * LegBones + 3; var a = g[2] - w * .010f + new Vector3(0, .0035f, 0); c.Limb(b, T(a), T(a + w * .014f), .0070f, .0052f, .004f).Limb(b, T(a + w * .014f), T(a + w * .029f + new Vector3(0, -.0065f, 0)), .0052f, .0011f, .006f); }
        }
        return c;
    }

    // ---------------------------------------------------------------- the mesh

    /// <param name="fine">1 for a face at arm's length, 2 and more for less.</param>
    public static SkinnedModel Build(ShaderMaterial? look, float fine)
    {
        Clay hide = Hide(), upper = Upper(), lower = Lower(), chops = Chops(), back = Back(), claws = Claws(); var flesh = new Flesh();
        float All(Vector3 p) => Math.Min(hide.Distance(p), Math.Min(back.Distance(p), Math.Min(upper.Distance(p), lower.Distance(p))));
        // The head, the hands and the feet have small shapes, the trunk has large ones. The nets overlap by a cell and lie on the same skin.
        // The grain of the skin is in its texture, so the trunk can do with fewer points than a face.
        const float o = .010f, Trunk = 1.35f;
        static float InHand(Vector3 p, int side) => Vector3.Dot(Side(p, side) - ArmAt[2], Palm) is var t && Vector3.Distance(Side(p, side), ArmAt[2]) < .22f ? t : -1;
        float Kind(Vector3 p, Vector3 n) => Plastron(p, n);
        var folds = (Vector3 p) => hide.Held(p, .016f); var small = (Vector3 p) => hide.Held(p, .005f);
        flesh.Add(hide, hide.Cast(.0058f * fine * Trunk, p => p.Y < .80f + o && p.Y > .085f - o && InHand(p, 0) < o && InHand(p, 1) < o), Kind, All, folds);
        flesh.Add(hide, hide.Cast(.0030f * fine, p => p.Y > .80f, new(-.16f, .79f, -.32f), new(.16f, 1.03f, .06f)), Kind, All, folds);
        flesh.Add(hide, hide.Cast(.0036f * fine, p => p.Y < .085f, new(-.36f, -.02f, -.24f), new(.36f, .095f, .14f)), Kind, All, small);
        for (int s = 0; s < 2; s++) { var w = Side(Fingers[2][1], s); int side = s; flesh.Add(hide, hide.Cast(.0024f * fine, p => InHand(p, side) > 0, w - new Vector3(.13f), w + new Vector3(.13f)), Kind, All, small); }
        flesh.Add(upper, upper.Cast(.0026f * fine), (_, _) => Beak, All, _ => new(Skull, 1)); flesh.Add(lower, lower.Cast(.0026f * fine), (_, _) => Beak, All, _ => new(Jaw, 1));
        flesh.Add(chops, chops.Cast(.0036f * fine), (p, n) => n.Y > .1f && p.Y < .868f && p.Z < -.13f && Clay.Egg(p - new Vector3(0, .866f, -.180f), new(.062f, .026f, .095f)) < .001f ? Mouth : 0, p => Math.Min(All(p), chops.Distance(p)), _ => new(Jaw, 1));
        flesh.Add(back, back.Cast(.0050f * fine * Trunk), (_, _) => Horn, All, _ => new(Shell, 1)); flesh.Add(claws, claws.Cast(.0022f * fine), (_, _) => Beak + .5f, _ => 1, p => claws.Held(p, .003f));
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 T(Vector3 v) => Side(v, side); var at = T(EyeAt); var ahead = T(EyeWay); var r = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)); var up = Vector3.Cross(r, ahead);
            // The eye: a ball that remembers which way it looks.
            flesh.Sheet(28, 20, (u, v) => { var (a, b) = SinCos(-u * Tau); var (q, w) = SinCos(v * PI); float bulge = 1 + .07f * Smooth(.75f, 1, w); return at + (r * b * q + up * a * q + ahead * w) * EyeWide * bulge; }, (_, _) => new(Eye + side, 1), (u, v, _) => { var (a, b) = SinCos(-u * Tau); var (q, w) = SinCos(v * PI); return new(b * q, a * q, w, Ball); }, (_, _) => new(1, 0), true);
            // The lid: the upper part of a shell around it, that rolls down.
            flesh.Sheet(20, 10, (u, v) => { var (a, b) = SinCos(PI * (u * 1.24f - .12f)); var (h, flat) = SinCos(v * PI * .5f); return at + (r * b * flat * (side == 0 ? -1 : 1) + up * h + ahead * a * flat) * (EyeWide + .0024f + .0012f * (1 - v)); }, (_, _) => new(Lid + side, 1), (u, v, p) => new(p, 0), (u, v) => new(.55f + .45f * v, .6f), side == 1);
            // Webs between the fingers and between the toes, hanging a little.
            for (int f = 0; f < 3; f++) { int k = f; Vector3[] a = Fingers[k], b = Fingers[k + 1]; int bone = Arm + side * ArmBones + 3; Web(a, b, bone + k * 2, bone + k * 2 + 1, bone + k * 2 + 2, bone + k * 2 + 3, k == 0 ? .74f : .80f, .010f, new Vector3(0, -.3f, .6f)); }
            for (int t = 0; t < 3; t++) { int k = t; int bone = Leg + side * LegBones + 2; Web(Toe(k), Toe(k + 1), bone, bone + 1, bone, bone + 1, .90f, .004f, new Vector3(0, 1, 0)); }
            void Web(Vector3[] a, Vector3[] b, int a0, int a1, int b0, int b1, float far, float slack, Vector3 way)
            {
                static Vector3 On(Vector3[] g, float t) => t < .5f ? Vector3.Lerp(g[0], g[1], t * 2) : Vector3.Lerp(g[1], g[2], t * 2 - 1);
                float Reach(float u) => far * (1 - .34f * Sin(u * PI)); Hold Held(float u, float v) { float t = v * Reach(u), k = Smooth(.40f, .60f, t); return new(a0, (1 - u) * (1 - k) + 1e-4f, a1, (1 - u) * k, b0, u * (1 - k), b1, u * k); }
                flesh.Sheet(10, 10, (u, v) => { float t = v * Reach(u), sag = Sin(u * PI) * slack * Sin(Math.Min(1, v * 1.1f) * PI * .8f); return T(Vector3.Lerp(On(a, t), On(b, t), u) + way * sag); }, Held, (u, v, p) => new(p, KappaBody.Web), (u, v) => new(1 - .5f * (1 - v) * (1 - v), v), side == 0);
            }
        }
        Triangles = flesh.Triangles; return new([flesh.Part("body", look, Bind)], Rest, []);
    }
    public static int Triangles { get; private set; }
    /// <summary>The plates of the belly: 1 on them, 0 on skin.</summary>
    private static float Plastron(Vector3 p, Vector3 n) => Smooth(-.25f, -.6f, n.Z) * Smooth(.105f, .085f, Abs(p.X) * (1 + .8f * Math.Max(0, p.Y - .60f) / .1f)) * Smooth(.395f, .415f, p.Y) * Smooth(.700f, .680f, p.Y) * Smooth(-.03f, -.05f, p.Z);
}
