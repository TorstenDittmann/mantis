using System.Numerics;
using MantisProject;
using static System.MathF;
using static Forms;

/// <summary>
/// A strigoi: a man who starved for years and did not die. Skin over ribs, arms too long, a jaw that was bound shut for the
/// grave and has torn free, and the shroud he was buried in.
/// </summary>
static class Strigoi
{
    static readonly (string Name, int Parent, Vector3 At)[] J = Frame.Strigoi.Joints;
    static Vector3 P(string n) => J.First(x => x.Name == n).At;

    static readonly Func<float, float> Half = Curve((.88f, .108f), (.93f, .136f), (.98f, .142f), (1.03f, .110f), (1.10f, .083f), (1.17f, .097f), (1.24f, .121f), (1.32f, .137f), (1.40f, .137f), (1.46f, .124f), (1.51f, .088f), (1.56f, .050f));
    static readonly Func<float, float> Front = Curve((.88f, .058f), (.93f, .070f), (.98f, .070f), (1.03f, .050f), (1.10f, .036f), (1.17f, .058f), (1.24f, .094f), (1.32f, .112f), (1.40f, .104f), (1.46f, .080f), (1.51f, .056f), (1.56f, .044f));
    static readonly Func<float, float> Back = Curve((.88f, .084f), (.93f, .096f), (.98f, .086f), (1.03f, .070f), (1.10f, .066f), (1.17f, .076f), (1.24f, .090f), (1.32f, .100f), (1.40f, .104f), (1.46f, .096f), (1.51f, .078f), (1.56f, .054f));
    static readonly Func<float, float> Middle = Curve((.88f, -.006f), (1.10f, -.006f), (1.30f, -.012f), (1.50f, -.020f), (1.56f, -.012f));

    // A point on the trunk by height and by degrees from the front.
    static Vector3 On(float y, float phi, float push = 0) { float a = phi * PI / 180, c = Cos(a); return V((Half(y) + push) * Sin(a), y, Middle(y) + ((c > 0 ? Front(y) : Back(y)) + push) * c); }

    static Clay Trunk()
    {
        var c = new Clay(); c.Add(Body.Trunk(.90f, 1.54f, Half, Front, Back, Middle, 2.15f, .035f), 0);
        // Neck, with the cords that hold up a hanging head.
        c.Add(new Tube([new(0, 1.50f, -.022f, .056f), new(0, 1.57f, -.016f, .044f), new(0, 1.66f, .004f, .041f)], 4), .035f);
        foreach (int s in (int[])[-1, 1])
        {
            Vector3 F(float x, float y, float z) => V(x * s, y, z);
            c.Muscle(F(.048f, 1.675f, -.012f), F(.016f, 1.500f, .050f), .0125f, .012f, F(.006f, 0, .004f), ends: .55f);   // From the ear to the breastbone.
            c.Muscle(F(.030f, 1.66f, -.040f), F(.120f, 1.500f, -.045f), .021f, .03f, F(0, -.004f, 0), ends: .5f);          // Trapezius.
            c.Add(new Tube([new(F(.012f, 1.492f, .046f), .0100f), new(F(.060f, 1.505f, .050f), .0088f), new(F(.115f, 1.507f, .022f), .0085f), new(F(.158f, 1.500f, -.006f), .0125f)], 5), .012f); // Collarbone.
            c.Cut(new Egg(F(.070f, 1.530f, .022f), V(.040f, .014f, .020f)), .022f);                                    // The pit above it.
            // Ribs. They leave the spine, sink around the side and rise again to the breastbone.
            for (int r = 0; r < 10; r++)
            {
                float top = 1.468f - .0295f * r, drop = Mix(.045f, .085f, Min(1, r / 5f)), rise = r < 7 ? Mix(.028f, .060f, r / 6f) : 0, last = r < 7 ? 16 + r * 2.5f : 40 + (r - 7) * 24;
                var line = new List<Vector3>(); for (int k = 0; k <= 9; k++) { float t = k / 9f, phi = Mix(171, last, t); float y = top - drop * Smooth(0, .72f, t) + rise * Smooth(.74f, 1, t); line.Add(On(y, phi) is var q ? V(q.X * s, q.Y, q.Z) : default); }
                c.Line(.0060f, .0135f, [.. line]);
            }
            // The arch of the lowest ribs over the empty belly.
            c.Line(.0050f, .016f, F(.012f, 1.275f, .098f), F(.045f, 1.225f, .088f), F(.082f, 1.175f, .050f), F(.098f, 1.150f, .005f));
            // Breast muscle, wasted to a strap from the arm to the breastbone.
            c.Muscle(F(.150f, 1.445f, .035f), F(.030f, 1.385f, .098f), .024f, .03f, F(0, 0, .010f), F(0, .3f, 1), .55f, .6f);
            c.Cut(new Egg(F(.125f, 1.395f, .085f), V(.022f, .030f, .016f)), .03f);
            // Shoulder blade like a wing under the skin.
            c.Add(new Slab(F(.088f, 1.405f, -.112f), V(.034f, .058f, .007f), .006f, Quaternion.CreateFromYawPitchRoll(-.30f * s, -.10f, -.16f * s)), .026f);
            c.Line(.0060f, .013f, F(.050f, 1.452f, -.118f), F(.100f, 1.470f, -.112f), F(.158f, 1.495f, -.040f));
            // Hip bones that stand out like handles, and the groove that runs from them.
            c.Add(new Tube([new(F(.040f, .985f, -.082f), .010f), new(F(.105f, 1.022f, -.055f), .012f), new(F(.140f, 1.012f, .000f), .012f), new(F(.122f, .975f, .050f), .012f)], 5), .020f);
            c.Cut(new Egg(F(.075f, .975f, .078f), V(.034f, .050f, .022f)), .03f); c.Line(-.004f, .014f, F(.115f, .965f, .055f), F(.070f, .920f, .068f), F(.030f, .885f, .066f));
            c.Muscle(F(.070f, .985f, -.070f), F(.095f, .860f, -.062f), .052f, .04f, ends: .4f);                            // What is left to sit on.
            c.Line(.0035f, .012f, F(.022f, 1.23f, .10f), F(.026f, 1.12f, .034f), F(.022f, 1.00f, .060f));                   // Cords of the belly.
        }
        // Breastbone and the spine, bead by bead.
        c.Line(-.004f, .012f, V(0, 1.480f, .060f), V(0, 1.400f, .094f), V(0, 1.300f, .102f)); c.Cut(new Egg(V(0, 1.215f, .110f), V(.035f, .055f, .034f)), .05f);
        c.Line(-.006f, .022f, V(0, 1.52f, -.095f), V(0, 1.35f, -.115f), V(0, 1.15f, -.082f), V(0, .98f, -.090f));
        for (int k = 0; k < 19; k++) { float y = 1.545f - .0305f * k; c.Ball(On(y, 180, -.001f), .0098f + .0020f * Sin(k * 1.9f), .010f); }
        return c;
    }

    /// <summary>One arm as it hangs.</summary>
    static Clay Arm(int s)
    {
        var c = new Clay(); {
            string k = s > 0 ? "L" : "R"; Vector3 sh = P("arm." + k), el = P("forearm." + k), wr = P("hand." + k); Vector3 O(Vector3 b, float x, float y, float z) => b + V(x * s, y, z);
            // Upper arm: bone, a string of biceps, a string of triceps, a knob for a shoulder.
            c.Ball(O(sh, .004f, .002f, 0), .040f, .03f); c.Add(new Tube([new(sh, .034f), new(O(sh, .004f, -.10f, 0), .027f), new(O(sh, .002f, -.23f, 0), .023f), new(O(el, 0, .03f, 0), .025f), new(el, .024f)], 4), .025f);
            c.Muscle(O(sh, .022f, .024f, 0), O(sh, .020f, -.135f, .006f), .024f, .02f, V(.010f * s, 0, 0), ends: .35f); c.Muscle(O(sh, -.008f, -.055f, .020f), O(el, -.002f, .035f, .018f), .017f, .014f, V(0, 0, .010f), ends: .3f); c.Muscle(O(sh, .004f, -.050f, -.022f), O(el, .002f, .045f, -.020f), .018f, .014f, V(0, 0, -.008f), ends: .3f);
            // Elbow: one point behind, two knobs beside.
            c.Ball(O(el, .002f, -.002f, -.022f), .0165f, .014f); c.Ball(O(el, .021f, .006f, .002f), .0135f, .012f); c.Ball(O(el, -.021f, .006f, .002f), .0145f, .012f);
            // Forearm: two bones with a valley between them.
            c.Add(new Tube([new(O(el, .010f, -.01f, .004f), .023f), new(O(el, .010f, -.09f, .006f), .0245f), new(O(el, .006f, -.20f, .006f), .0165f), new(O(wr, .002f, .02f, .012f), .0138f)], 5), .014f);
            c.Add(new Tube([new(O(el, -.002f, 0, -.020f), .0135f), new(O(el, -.002f, -.12f, -.018f), .0135f), new(O(wr, 0, .02f, -.018f), .0125f)], 5), .014f); c.Ball(O(wr, .010f, .012f, -.024f), .0110f, .010f);
            c.Muscle(O(el, -.012f, -.01f, .010f), O(wr, -.006f, .07f, .004f), .019f, .014f, ends: .25f, peak: .35f);
            foreach (float z in (float[])[-.006f, .006f]) c.Line(.0030f, .0065f, O(el, -.015f, -.16f, z), O(wr, -.0145f, .02f, z * .8f));
            Hand(c, k, s);
        }
        return Weathered(c);
    }

    public static readonly (float Z, float Long, float Curl)[] Fingers = [(.031f, .94f, .10f), (.0105f, 1.04f, .06f), (-.0105f, 1f, .08f), (-.031f, .84f, .14f)];
    /// <summary>The joints of a finger, hanging a little bent. The last two points are the root and the tip of the claw.</summary>
    public static Vector3[] Finger(string k, int f)
    {
        float s = k == "L" ? 1 : -1; var (z, length, curl) = Fingers[f]; var at = P("fingers." + k) + V(0, 0, z); var list = new List<Vector3> { at }; float bend = curl * .6f, fan = z * 3.4f;
        foreach (var (l, more) in ((float, float)[])[(.056f, .16f), (.040f, .22f), (.024f, .16f), (.086f, .30f)]) { at += V(-Sin(bend) * s, -Cos(bend) * Cos(fan * .5f), Sin(fan) * .55f) * (l * length); bend += more; list.Add(at); }
        return [.. list];
    }
    public static Vector3[] Thumb(string k) { float s = k == "L" ? 1 : -1; var a = P("thumb." + k); return [a, a + V(-.008f * s, -.036f, .024f), a + V(-.018f * s, -.066f, .038f), a + V(-.040f * s, -.122f, .056f)]; }

    static void Hand(Clay c, string k, float s)
    {
        Vector3 wr = P("hand." + k), kn = P("fingers." + k);
        // A long flat hand: a bone to every finger with skin sunken between them.
        c.Add(new Slab((wr + kn) / 2 + V(-.002f * s, .004f, 0), V(.0085f, .050f, .030f), .008f), .012f); c.Ball(wr + V(0, -.004f, 0), .0195f, .014f);
        for (int f = 0; f < 4; f++)
        {
            var p = Finger(k, f); c.Cone(wr + V(.006f * s, -.012f, Fingers[f].Z * .45f), p[0], .0080f, .0095f, .008f); c.Ball(p[0] + V(.003f * s, 0, 0), .0118f, .006f);
            c.Cone(p[0], p[1], .0092f, .0076f, .006f); c.Ball(p[1] + V(.0015f * s, 0, 0), .0098f, .005f); c.Cone(p[1], p[2], .0076f, .0066f, .005f); c.Ball(p[2], .0084f, .004f); c.Cone(p[2], p[3], .0068f, .0064f, .004f);
            c.Line(.0022f, .0055f, wr + V(.014f * s, .01f, Fingers[f].Z * .4f), p[0] + V(.012f * s, .012f, 0));
        }
        var t = Thumb(k); c.Cone(wr + V(-.004f * s, -.012f, .012f), t[0], .0130f, .0125f, .010f); c.Cone(t[0], t[1], .0112f, .0088f, .008f); c.Ball(t[1], .0105f, .005f); c.Cone(t[1], t[2], .0084f, .0072f, .005f);
        c.Muscle(wr + V(-.010f * s, -.018f, .010f), t[1] + V(-.004f * s, .008f, -.004f), .0125f, .010f, ends: .4f);
    }

    static void Leg(Clay c, string k, float s)
    {
        Vector3 hip = P("thigh." + k), kn = P("shin." + k), an = P("foot." + k); Vector3 O(Vector3 b, float x, float y, float z) => b + V(x * s, y, z);
        c.Add(new Tube([new(O(hip, .010f, .01f, 0), .050f), new(O(hip, .012f, -.08f, .002f), .046f), new(O(hip, .008f, -.22f, .006f), .036f), new(O(kn, .002f, .07f, .004f), .031f), new(O(kn, 0, 0, 0), .034f)], 4), .03f);
        c.Ball(O(hip, .045f, -.025f, -.008f), .024f, .03f); // The knob of the hip.
        c.Muscle(O(hip, .020f, -.03f, .032f), O(kn, .006f, .055f, .030f), .024f, .018f, V(0, 0, .010f), ends: .3f); c.Muscle(O(hip, .040f, -.05f, .006f), O(kn, .024f, .06f, .014f), .021f, .018f, V(.008f * s, 0, 0), ends: .3f); c.Muscle(O(hip, -.030f, -.05f, .010f), O(kn, -.022f, .045f, .012f), .021f, .018f, ends: .3f, peak: .62f);
        c.Muscle(O(hip, .010f, -.06f, -.036f), O(kn, .018f, .020f, -.026f), .024f, .02f, V(0, 0, -.006f), ends: .35f);
        // The knee is the widest part of the leg.
        c.Ball(O(kn, 0, .006f, .030f), .0215f, .012f); c.Ball(O(kn, .024f, .004f, .002f), .020f, .014f); c.Ball(O(kn, -.024f, .004f, .002f), .021f, .014f); c.Ball(O(kn, 0, -.052f, .032f), .0115f, .012f); c.Line(.003f, .008f, O(kn, 0, -.015f, .046f), O(kn, 0, -.05f, .042f));
        c.Cut(new Egg(O(kn, 0, 0, -.052f), V(.018f, .04f, .016f)), .02f);
        c.Add(new Tube([new(O(kn, 0, -.03f, .008f), .029f), new(O(kn, 0, -.16f, .004f), .023f), new(O(kn, 0, -.30f, .002f), .0175f), new(O(an, 0, .03f, -.002f), .0195f)], 4), .02f);
        c.Muscle(O(kn, .006f, -.02f, -.020f), O(an, 0, .16f, -.026f), .030f, .02f, V(0, 0, -.010f), ends: .3f, peak: .38f);
        c.Line(.0050f, .012f, O(kn, .002f, -.05f, .038f), O(kn, .001f, -.20f, .028f), O(an, -.004f, .06f, .022f)); c.Add(new Tube([new(O(an, 0, .14f, -.034f), .0075f), new(O(an, 0, .02f, -.040f), .0085f)]), .012f);
        // Foot: ankle knobs, a high dry instep, toes that grip.
        c.Ball(O(an, .020f, .002f, -.004f), .0145f, .010f); c.Ball(O(an, -.020f, .008f, .002f), .0140f, .010f); c.Add(new Egg(O(an, 0, -.062f, -.040f), V(.026f, .026f, .032f)), .02f);
        c.Add(new Tube([new(O(an, 0, -.020f, .004f), .028f), new(O(an, 0, -.040f, .060f), .0265f), new(O(an, 0, -.064f, .125f), .0215f)], 4, Vector3.UnitY, .8f), .022f); c.Add(new Slab(O(an, 0, -.074f, .085f), V(.034f, .012f, .060f), .011f), .018f);
        for (int t = 0; t < 5; t++)
        {
            var q = Toe(k, t); c.Cone(O(an, (.010f - .006f * t) * -1, -.030f, .030f), q[0], .0085f, .0100f, .012f); c.Ball(q[0], .0118f, .008f); c.Cone(q[0], q[1], .0098f, .0088f, .006f); c.Ball(q[1], .0100f, .004f); c.Cone(q[1], q[2], .0088f, .0080f, .005f);
        }
    }
    public static Vector3[] Toe(string k, int t)
    {
        float s = k == "L" ? 1 : -1, x = Mix(-.027f, .036f, t / 4f), z = Mix(.150f, .112f, Pow(t / 4f, 1.3f)), l = t == 0 ? 1.1f : 1 - .11f * t; var a = P("foot." + k) + V(x * s, -.070f, z);
        return [a, a + V(x * .15f * s, .010f, .030f * l), a + V(x * .25f * s, -.004f, .052f * l), a + V(x * .35f * s, -.018f, .088f * l)];
    }

    static Clay Head()
    {
        var c = new Clay();
        c.Add(new Egg(V(0, 1.762f, -.006f), V(.071f, .092f, .091f)), 0).Add(new Egg(V(0, 1.705f, .040f), V(.050f, .062f, .050f)), .03f); c.Cone(V(0, 1.60f, -.020f), V(0, 1.70f, -.012f), .040f, .044f, .03f);
        c.Add(new Tube([new(-.054f, 1.757f, .056f, .0105f), new(-.028f, 1.753f, .083f, .0125f), new(0, 1.741f, .090f, .0095f), new(.028f, 1.753f, .083f, .0125f), new(.054f, 1.757f, .056f, .0105f)], 4), .014f); // Brow.
        c.Add(new Tube([new(0, 1.745f, .086f, .0070f), new(0, 1.722f, .096f, .0085f)]), .008f); // What is left of the nose.
        foreach (int s in (int[])[-1, 1])
        {
            Vector3 F(float x, float y, float z) => V(x * s, y, z);
            c.Add(new Tube([new(F(.020f, 1.706f, .078f), .0095f), new(F(.045f, 1.716f, .062f), .0115f), new(F(.064f, 1.722f, .022f), .0080f)], 4), .010f); // Cheekbone.
            c.Cut(new Egg(F(.0275f, 1.732f, .090f), V(.0160f, .0120f, .030f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .22f * s)), .008f); c.Add(new Egg(F(.0265f, 1.731f, .0615f), V(.0095f, .0090f, .0090f)), .001f); // The eye lies deep.
            c.Cut(new Egg(F(.050f, 1.685f, .048f), V(.014f, .024f, .026f)), .018f); c.Cut(new Egg(F(.074f, 1.762f, .035f), V(.012f, .030f, .030f)), .022f); // Hollow cheek and temple.
            c.Cut(new Egg(F(.0065f, 1.715f, .101f), V(.0042f, .0070f, .012f)), .003f); // Nostrils.
            // Jaw, hanging open, and the strings of cheek that still hold it.
            c.Add(new Tube([new(F(.052f, 1.705f, .004f), .0095f), new(F(.050f, 1.650f, .012f), .0115f), new(F(.036f, 1.618f, .046f), .0105f), new(F(.013f, 1.602f, .076f), .0110f), new(F(0, 1.601f, .080f), .0115f)], 5), .009f);
            foreach (var (z, w, y) in ((float, float, float)[])[(.052f, .0032f, 1.628f), (.036f, .0040f, 1.634f), (.022f, .0052f, 1.640f)]) c.Add(new Tube([new(F(.047f - (z - .02f) * .28f, 1.688f, z + .004f), w * 1.5f), new(F(.044f - (z - .02f) * .30f, 1.660f, z - .002f), w * .55f), new(F(.045f - (z - .02f) * .30f, y, z), w * 1.4f)], 5), .005f);
            c.Muscle(F(.054f, 1.725f, .006f), F(.050f, 1.655f, .006f), .012f, .012f, ends: .6f);
        }
        // Gums above and below, a throat, a dry tongue.
        c.Cut(new Egg(V(0, 1.652f, .056f), V(.027f, .024f, .044f)), .008f); c.Add(new Tube([new(-.030f, 1.683f, .050f, .0075f), new(-.019f, 1.682f, .078f, .0080f), new(0, 1.682f, .086f, .0080f), new(.019f, 1.682f, .078f, .0080f), new(.030f, 1.683f, .050f, .0075f)], 5), .008f);
        c.Add(new Tube([new(-.026f, 1.622f, .050f, .0065f), new(-.015f, 1.618f, .070f, .0070f), new(0, 1.617f, .077f, .0070f), new(.015f, 1.618f, .070f, .0070f), new(.026f, 1.622f, .050f, .0065f)], 5), .006f); c.Add(new Tube([new(0, 1.625f, .010f, .012f), new(0, 1.632f, .045f, .0105f), new(0, 1.624f, .066f, .0060f)], 4, Vector3.UnitY, .55f), .004f);
        c.Skin(.0010f, p => .0014f * (Cloud(p * 95, 3) - .5f)); return c;
    }

    static Hide Teeth()
    {
        var parts = new List<Hide>(); var random = new Random(4);
        foreach (int row in (int[])[1, -1]) for (int i = -7; i <= 7; i++)
        {
            if (row < 0 && i is 3 or -5 || row > 0 && i == -4) continue; float t = i / 7.4f, a = t * 1.62f, w = row > 0 ? .030f : .026f, z0 = row > 0 ? .050f : .046f; bool fang = Math.Abs(i) is 3; var root = V(w * Sin(a), row > 0 ? 1.679f : 1.621f, z0 + (row > 0 ? .037f : .031f) * Cos(a));
            float length = (fang ? (row > 0 ? .024f : .017f) : .0095f + .004f * random.NextSingle()) , wide = fang ? .0044f : .0036f; var lean = V((random.NextSingle() - .5f) * .3f + Sin(a) * .25f, -row, .18f * Cos(a) + (random.NextSingle() - .5f) * .25f); lean = Vector3.Normalize(lean); var side = Vector3.Normalize(V(Cos(a), 0, -Sin(a))); var deep = Vector3.Cross(side, lean);
            parts.Add(Sheet.Loft(7, 5, (u, v) => { float r = wide * (fang ? Pow(1 - v, .75f) : Pow(1 - v * .92f, .45f)) * (.85f + .15f * Sin(PI * Min(1, v * 2))); return root - lean * .003f + lean * (length + .003f) * v + deep * (-.0035f * v * v * (fang ? 1.6f : .4f)) + side * (r * Cos(u * Tau)) + deep * (r * .8f * Sin(u * Tau)); }, .4f, tipB: true));
        }
        return Sheet.Join([.. parts]);
    }

    static Hide Claw(Vector3 root, Vector3 tip, Vector3 bow, float r) => Sheet.Loft(10, 9, (u, v) =>
    {
        var axis = Vector3.Normalize(tip - root); var up = Vector3.Normalize(bow - axis * Vector3.Dot(bow, axis)); var side = Vector3.Cross(axis, up); float w = r * Pow(1 - v, .62f) * (v < .12f ? .86f + v * 1.2f : 1), a = u * Tau; float ridge = 1 + .10f * Pow(Max(0, Sin(a)), 6);
        return Vector3.Lerp(root - axis * .008f, tip, v) + up * (.16f * Vector3.Distance(root, tip) * Sin(PI * v * .9f)) + side * (w * .72f * Cos(a)) + up * (w * ridge * Sin(a));
    }, .45f, tipB: true);

    public static void Fire(string folder, float detail, string name)
    {
        var kiln = new Kiln(name, J, Body.Marrow(J, .82f)) { Detail = detail, Spread = .80f };
        var body = Weathered(Trunk()); Leg(body, "L", 1); Leg(body, "R", -1); Clay armL = Arm(1), armR = Arm(-1);
        body.Add(new Joined(armL, kiln.Lifted("arm.L")), .030f).Add(new Joined(armR, kiln.Lifted("arm.R")), .030f);
        var head = Head();
        Matrix4x4.Invert(kiln.Lifted("arm.L"), out var hangL); Matrix4x4.Invert(kiln.Lifted("arm.R"), out var hangR);
        float Paint(Vector3 p, Vector3 n)
        {
            var hung = Abs(p.X) > .19f ? Vector3.Transform(p, p.X > 0 ? hangL : hangR) : p; bool far = Abs(p.X) > .19f && p.Y > .5f; float arm = far ? Smooth(1.0f, .62f, hung.Y) : 0, foot = Smooth(.32f, .06f, p.Y), blood = Smooth(.058f, .022f, Vector3.Distance(p, V(0, 1.632f, .075f)));
            float drip = Smooth(.05f, .015f, Abs(p.X + .012f * Sin(p.Y * 31))) * Smooth(1.30f, 1.50f, p.Y) * Smooth(1.66f, 1.62f, p.Y) * (p.Z > 0 ? 1 : 0) * (.4f + .8f * Cloud(p * V(60, 9, 60), 3)); float hands = far ? Smooth(.72f, .60f, hung.Y) * Smooth(.35f, .62f, Cloud(p * 30, 3)) : 0;
            return Clamp01(.5f - .42f * Max(arm, foot) * (.6f + .6f * Cloud(p * 14, 3)) + .5f * Clamp01(Max(blood * 1.2f, Max(drip, hands * 1.3f))));
        }
        kiln.Clay("body", "foes_flesh", body, .0036f, 37000, care: p => Abs(p.X) > .19f && p.Y > .5f && Vector3.Transform(p, p.X > 0 ? hangL : hangR).Y < .80f ? 5 : p.Y > 1.15f ? 2.2f : 1, paint: Paint);
        kiln.Clay("head", "foes_flesh", head, .0022f, 13000, ["head", "jaw", "neck"], .022f, paint: Paint);
        foreach (int s in (int[])[-1, 1]) kiln.Add("eye" + s, "foes_eye", Sheet.Loft(18, 12, (u, v) => { float a = u * Tau, b = v * PI; return V(.0265f * s, 1.731f, .0628f) + V(Cos(a) * Sin(b), Sin(a) * Sin(b), -Cos(b)) * .0092f; }, .2f, true, true), ["head"], paint: (p, n) => .5f + .5f * n.Z);
        kiln.Add("teeth", "foes_bone", Teeth(), ["head", "jaw"], .008f, (p, n) => .8f * Smooth(.004f, .0f, Abs(Abs(p.Y - 1.650f) - .030f)));
        void Hung(string part, string surface, Hide hide, string[] bones, Func<Vector3, Vector3, float> paint) => kiln.Add(part, surface, hide.Moved(kiln.Lifted(bones[0])), bones, paint: paint);
        foreach (string k in (string[])["L", "R"])
        {
            for (int f = 0; f < 4; f++) { var q = Finger(k, f); Hung($"claw{f}{k}", "foes_bone", Claw(q[3], q[4], V(k == "L" ? 1 : -1, 0, 0), .0072f), ["tips." + k], paint: (p, n) => .6f); }
            var t = Thumb(k); Hung("thumbclaw" + k, "foes_bone", Claw(t[2], t[3], V(k == "L" ? .8f : -.8f, .2f, .6f), .0078f), ["thumb." + k], paint: (p, n) => .6f);
            for (int f = 0; f < 5; f++) { var q = Toe(k, f); kiln.Add($"toeclaw{f}{k}", "foes_bone", Claw(q[2], q[3], V(0, 1, .2f), .0072f), ["toe." + k]); }
        }
        Cloth(kiln, body, head, armL, armR); kiln.Fire(folder);
    }

    // Dry skin is never even, and it folds over the knees and across the empty belly.
    static Clay Weathered(Clay c) => c.Skin(.0028f, p =>
    {
        float crease = Bell(p.Y - .555f, .030f) * (Abs(p.X) < .14f ? 1 : 0) + Bell(p.Y - 1.09f, .040f) * (Abs(p.X) < .10f ? 1 : 0);
        return .0032f * (Cloud(p * 34, 3) - .5f) + .0013f * (Cloud(p * 120, 2) - .5f) + .0008f * crease * Sin(p.Y * 520 + 9 * Cloud(p * 22, 2) + p.X * 60);
    });

    static void Cloth(Kiln kiln, Clay body, Clay head, Clay armL, Clay armR)
    {
        var skin = Mould.Of(body, .0075f); var skull = Mould.Of(head, .005f, .06f); float Both(Vector3 p) => Min(skin.At(p), skull.At(p)); int N(int n) => kiln.Lines((int)(n * .82f));
        // The bandage that bound his jaw: under the chin and over the crown, slack since it tore.
        float Chin(Vector3 p) => Melt(skull.At(p), new Egg(V(0, 1.70f, .005f), V(.055f, .085f, .035f)).At(p), .02f);
        kiln.Add("jawband", "foes_linen", Body.Wound(Chin, V(0, 1.712f, -.022f), V(0, 1.712f, .030f), 2.2f, .034f, .0016f, 3, .2f, .5f, N(40)), ["head", "jaw"], .02f, (p, n) => Smooth(1.70f, 1.62f, p.Y) * .9f);
        // Shreds that still hang before the mouth.
        for (int i = 0; i < 4; i++)
        {
            int n = i; float x = ((float[])[-.030f, -.021f, .012f, .031f])[n] + .004f * Sin(n * 7), l = .030f + .050f * Hash(n, 3, 5); kiln.Add($"shred{n}", "foes_linen", Sheet.Cut(3, N(10), (u, v) => V(x + (u - .5f) * .007f * (1 - .6f * v) + .004f * Sin(v * 5 + n), 1.690f - l * v, .0935f + .006f * Sin(v * 3) - Abs(x) * .5f), .0012f, (u, v) => .5f - Abs(u - .5f) - .35f * Noise(new(v * 14, n, 0)) * v), ["head"], paint: (p, m) => .9f);
        }
        // Linen on the forearms and shins, half unwound.
        foreach (string k in (string[])["L", "R"])
        {
            float s = k == "L" ? 1 : -1; Vector3 e = P("forearm." + k), w = P("hand." + k), kn = P("shin." + k), an = P("foot." + k); int seed = k == "L" ? 11 : 17;
            var arm = Mould.Of(k == "L" ? armL : armR, .0065f, .04f); var lift = kiln.Lifted("arm." + k); kiln.Add("wrist" + k, "foes_linen", Body.Wound(arm.At, Vector3.Lerp(e, w, k == "L" ? .42f : .60f), Vector3.Lerp(e, w, 1.02f), k == "L" ? 6.2f : 4.3f, .036f, .0016f, seed, .09f, .4f, N(22)).Moved(lift), ["forearm." + k, "hand." + k], .03f, (p, n) => .55f);
            if (k == "L") kiln.Add("shin" + k, "foes_linen", Body.Wound(skin.At, Vector3.Lerp(kn, an, .30f), Vector3.Lerp(kn, an, .88f), 6.4f, .046f, .0017f, seed + 2, .11f, .4f, N(22)), ["shin." + k], paint: (p, n) => .2f);
            else kiln.Add("shin" + k, "foes_linen", Body.Wound(skin.At, Vector3.Lerp(kn, an, .66f), Vector3.Lerp(kn, an, .96f), 3.2f, .040f, .0017f, seed + 2, .11f, .4f, N(22)), ["shin." + k], paint: (p, n) => .2f);
            // A loose end that swings from the wrist.
            var root = Vector3.Lerp(e, w, .97f) + V(.026f * s, 0, -.012f); kiln.Add("tail" + k, "foes_linen", Sheet.Cut(4, N(18), (u, v) => root + V((.004f + .012f * Sin(v * 4)) * s, -.20f * v, (u - .5f) * .030f * (1 - .4f * v) + .020f * Sin(v * 5 + seed) * v), .0014f, (u, v) => .5f - Abs(u - .5f) - .42f * v * Noise(new(v * 18, seed, 1)) + .02f).Moved(lift), ["forearm." + k], paint: (p, n) => .8f);
        }
        // The shroud over his head. It lies on the crown, hangs beside the face and rests on the shoulders.
        var brim = new Egg(V(0, 1.772f, .014f), V(.086f, .096f, .122f)); float Under(Vector3 p) => Min(Both(p), brim.At(p));
        var shroud = new Loom(74, 78, (u, v) => { float x = (u - .5f) * 1.02f, z = .165f - v * 1.02f; float top = 0; for (float y = 1.93f; y > 1.80f; y -= .002f) if (Under(V(x, y, z)) < .0056f) { top = y; break; } return V(x, top > 0 ? top : 1.86f - .10f * Abs(x), z); }, hold: (u, v) => { float x = (u - .5f) * 1.02f, z = .165f - v * 1.02f; return x * x / (.05f * .05f) + (z - .02f) * (z - .02f) / (.085f * .085f) < 1 ? .8f : 0; }, wide: (u, v) => 1.10f, bend: .035f) { Room = .0055f, Grip = .30f }.Settle(new Mould(Under, V(-.6f, .75f, -.5f), V(.6f, 2.0f, .45f), .007f), 300);
        var threads = new List<Hide>(); string[] over = ["head", "neck", "chest", "clavicle.L", "clavicle.R"]; Vector3 Near(Vector3 p) => p.Y > 1.70f ? V(p.X * .3f, p.Y, p.Z * .3f) : p;
        kiln.Add("shroud", "foes_linen", Sheet.Cut(N(82), N(86), shroud.Shape, .0024f, (u, v) =>
        {
            float x = u * 1.02f, y = v * 1.02f, side = Min(u, 1 - u) * 1.02f, back = (1 - v) * 1.02f; float hem = Min(back - Body.Torn(x, 2, .24f, .13f), side - Body.Torn(y, u < .5f ? 5 : 8, .16f, .12f)); hem = Min(hem, v * 1.02f - .010f * Noise(new(x * 40, 0, 1)));
            float hole = Cloud(new Vector3(x * 13, y * 13, 4), 3) - .265f - .10f * Smooth(.3f, 0, Min(back, side)); return Min(hem, hole * .1f);
        }, loose: .034f, fray: threads, below: 0), over, .085f, (p, n) => .15f + .5f * Smooth(1.55f, 1.2f, p.Y) * Cloud(p * 8, 3), Near); if (kiln.Detail > .5f) kiln.Add("shroudends", "foes_linen_hair", Sheet.Join([.. threads]), over, .085f, (p, n) => .15f, Near);
        // What is left of it around the hips, tied with a rope.
        Vector3 Waist(float a, float push) => V((Half(.985f) + push) * Sin(a), 1.000f + .012f * Sin(a * 2 + 1), Middle(.985f) + ((Cos(a) > 0 ? Front(.985f) : Back(.985f)) + push) * Cos(a));
        // The rope and the cloth that it holds move like the skin under it.
        string[] tied = ["hips", "spine", "belly", "thigh.L", "thigh.R"]; Vector3 Skin(Vector3 p) { for (int i = 0; i < 2; i++) p -= skin.Out(p) * Math.Clamp(skin.At(p), 0, .03f); return p; }
        var wrap = new Loom(84, 40, (u, v) => { float a = u * Tau, r = .024f + .10f * v; var q = Waist(a, r); q.Y += .055f - .55f * v; return q; }, true, (u, v) => 1.0f + .22f * Smooth(.05f, .5f, v), (u, v) => v < .02f ? .02f : Abs(v - .10f) < .014f ? .55f : 0, .04f) { Room = .0045f, Grip = .30f }.Settle(skin, 240);
        var ends = new List<Hide>(); Vector3 Held(Vector3 p) => Vector3.Lerp(p, Skin(p), Smooth(.90f, .97f, p.Y));
        kiln.Add("loincloth", "foes_linen", Sheet.Cut(N(112), N(44), wrap.Shape, .0024f, (u, v) =>
        {
            float a = u * Tau, front = Bell(IEEERemainder(a, Tau), .55f) + Bell(IEEERemainder(a - PI, Tau), .65f), low = Mix(.30f, 1.02f, Clamp01(front)); return (low - v) * .55f - Body.Torn(u * 1.1f, 3, .17f, .075f) * Smooth(.12f, .5f, v);
        }, true, loose: .038f, fray: ends), tied, .09f, (p, n) => .15f + .4f * Smooth(.95f, .6f, p.Y) * Cloud(p * 9, 3), Held); if (kiln.Detail > .5f) kiln.Add("loinends", "foes_linen_hair", Sheet.Join([.. ends]), tied, .09f, (p, n) => .2f, Held);
        kiln.Add("rope", "foes_rope", Rope(a => Waist(a, .0135f), .0065f, N(96), 1.35f), tied, .035f, weighAt: Skin);
        var knot = Waist(.5f, .020f); foreach (int e in (int[])[0, 1]) { int i = e; kiln.Add($"ropeend{i}", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, 7).Select(j => new Vector4(knot + V(.010f * i + .012f * Sin(j * .8f + i), -.045f * j * (1 - .25f * i), .006f + .004f * Sin(j * 1.3f)), .0060f))], 7, N(5), (u, v) => .14f * Sin(u * Tau * 3 - v * 70)), tied, .035f, weighAt: _ => Skin(knot)); }
        kiln.Add("knot", "foes_rope", Sheet.Rope([.. Enumerable.Range(0, 11).Select(j => { float t = j / 10f * Tau; return new Vector4(knot + V(.013f * Sin(t * 2), .012f * Cos(t), .006f + .008f * Sin(t)), .0070f); })], 7, N(3), (u, v) => .14f * Sin(u * Tau * 3 - v * 40)), tied, .035f, weighAt: _ => Skin(knot));
    }

    /// <summary>A twisted rope around a closed line, a little more than once.</summary>
    public static Hide Rope(Func<float, Vector3> line, float r, int steps, float turns) => Sheet.Rope([.. Enumerable.Range(0, steps + 1).Select(i => { float a = i / (float)steps * Tau * turns; return new Vector4(line(a) + V(0, .011f * i / steps * turns, 0), r); })], 8, 2, (u, v) => .15f * Sin(u * Tau * 3 - v * 260), 1);
}
