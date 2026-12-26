using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>
/// The head of Oyuki. Millimetres here, metres in the clay. The middle between the pupils is the origin, the corneas touch z = 0, she looks along +Z.
/// The measures are those of a small woman of sixty from the mountains: broad cheekbones, a low bridge, lids with a fold that has come down.
/// </summary>
static class Head
{
    public const float Ball = 12.1f; public static readonly Vector3 Eye = new(30.5f, 0, -12.6f);
    public static Vector3 Mm(float x, float y, float z) => new Vector3(x, y, z) / 1000;
    static Egg E(float x, float y, float z, float a, float b, float c, Quaternion? turn = null) => new(Mm(x, y, z), Mm(a, b, c), turn);
    static Vector4 K(float x, float y, float z, float r) => new Vector4(x, y, z, r) / 1000;

    // From the crown down the middle, and then section by section, from the front to the back.
    static readonly float[] Points =
    [
        // The middle, without the nose.
        0,95,-90, 0,92.5f,-60, 0,83,-30, 0,67,-9, 0,51,1.5f, 0,38,7, 0,22,7.4f, 0,6,2.4f, 0,-12,2.6f, 0,-30,6, 0,-46,10, 0,-57,12, 0,-66,10.5f, 0,-75,10, 0,-84,6, 0,-95,8.5f, 0,-103,4, 0,-108,-8, 0,-107,-28, 0,-108,-46, 0,-126,-61, 0,-160,-77, 0,-200,-88,
        0,8,-164, 0,50,-158, 0,77,-142, 0,91,-119, 0,-25,-153, 0,-60,-136, 0,-100,-128, 0,-160,-143, 0,-200,-160,
        24,92.5f,-90, 42,86,-90, 58,74,-91, 24,89.5f,-60, 42,82.5f,-63, 26,88,-119, 44,79.5f,-120,
        24,68,-10.5f, 44,71,-27, 60,69,-58, 66,68,-95, 57,70,-131, 30,72,-148,
        21,50,2, 40,49,-8, 55,47,-28, 66,46,-62, 71,45,-97, 64,45,-136, 34,46,-156,
        19,27,7, 33,25,4, 46,22,-6, 55,22,-23, 63,23,-52, 70,22,-95, 63,22,-137, 33,22,-160,
        8,4,1.2f, 9.5f,-8,3.2f, 11,-19,5, 14,-33,6.6f, 15,3,-3, 30,10,1, 45,4,-11, 53,3,-19, 61,-1,-37, 65,-5,-58, 67,-5,-82, 68,0,-108, 60,0,-137, 32,0,-157,
        18.5f,-14,0, 32,-17,-.5f, 46,-17,-9,
        16.5f,-26,5, 28,-30,5.5f, 43,-29,-2, 56,-26,-17, 63.5f,-22,-40, 66,-18,-62,
        14,-44,8, 25,-47,6, 38,-49,-3, 49,-49,-18, 57,-46,-41, 60,-44,-68,
        14,-60,9.5f, 24,-65,4, 35,-68,-6, 45,-68,-21, 52,-66,-44, 54,-62,-68,
        13,-86,4, 25,-86,-3, 35,-86,-15, 43,-84,-33, 49,-78,-58,
        12,-100,2.5f, 22,-99,-7, 31,-96,-20, 40,-91,-38, 48,-81,-64,
        15,-108,-20, 28,-103,-38, 37,-99,-58, 19,-116,-59, 19,-135,-69, 19,-165,-83, 23,-200,-92, 38,-108,-78, 34,-130,-92, 33,-165,-109, 37,-200,-124, 24,-125,-124, 23,-165,-138, 28,-200,-155,
        62,-30,-106, 55,-55,-108, 48,-82,-100, 31,-60,-130, 48,-30,-136
    ];

    // The opening between the lids, from the inner corner to the outer one, seen from the front and measured from the middle of the eye.
    static readonly Func<float, float> _upper = Curve((-13.2f, -1.9f), (-10, .6f), (-5, 2.7f), (0, 3.4f), (5, 3.0f), (9, 1.7f), (13, -.6f)), _lower = Curve((-13.2f, -2.1f), (-10, -3.4f), (-4, -4.7f), (2, -5), (7, -4.4f), (11, -2.7f), (13, -.8f));
    public static float Upper(float x) => _upper(x) + (Who.Is.Open - 1) * 3.4f * Max(0, 1 - x * x / 169) + Who.Is.Slant * Smooth(-6, 13, x);
    public static float Lower(float x) => _lower(x) - (Who.Is.Under - 1) * 4.8f * Max(0, 1 - x * x / 169) + Who.Is.Slant * Smooth(-6, 13, x);
    /// <summary>Where the lips meet.</summary>
    static readonly Func<float, float> _seam = Curve((0, -66.6f), (4, -66.1f), (9, -65.8f), (16, -66.2f), (22, -66.9f), (27, -67.6f));

    public static float Seam(float x) => _seam(x / Who.Is.MouthWide) + Who.Is.Corner * Smooth(9, 26, x);

    public static Clay Sculpt()
    {
        var clay = new Clay();
        float Rough(Vector3 p)
        {
            static float Egg(Vector3 p, Vector3 r) { float a = (p / r).Length(), b = (p / (r * r)).Length(); return b < 1e-9f ? -.05f : a * (a - 1) / b; }
            var q = p with { X = Abs(p.X) }; float d = Egg(p - Mm(0, 20, -80), Mm(73, 76, 89)); d = Melt(d, Egg(p - Mm(0, -48, -44), Mm(60, 62, 57)), .03f);
            var o = p - new Vector3(0, -.110f, Axis(p.Y) - .012f); return Melt(d, new Vector2(o.X / 1.05f, o.Z).Length() - .032f + .4f * Pow(Max(0, p.Y + .06f), 2) / .1f, .03f);
        }
        var points = new List<Vector3>(); for (int i = 0; i < Points.Length; i += 3) { var q = Who.Is.Moved(new(Points[i], Points[i + 1], Points[i + 2])); if (q.Y < -115) { float a = Axis(q.Y / 1000) * 1000; q = new(q.X * Who.Is.Neck, q.Y, a + (q.Z - a) * Who.Is.Neck); } points.Add(q / 1000); }
        var through = new Through(Rough, points); clay.Add(new Free(Mm(0, -45, -80), .21f, p => Max(through.At(p) * .8f, -.2f - p.Y)), 0);

        if (Who.Is.Bony > 0) { Bones.Under(clay); Bones.Nose(clay); Bones.Eyes(clay); Bones.Mouth(clay); } else { Nose(clay); Eyes(clay); Mouth(clay); }
        Ears(clay); Age(clay);
        return clay;
    }

    /// <summary>Where a ray from the front meets what is sculpted so far, or from her side when the third number is given.</summary>
    public static Vector3 Front(Clay c, float x, float y) { var p = Mm(x, y, 45); for (int i = 0; i < 90; i++) { float d = c.At(p); if (d < 1e-5f) break; p.Z -= Clamp(d * .7f); } return p; static float Clamp(float d) => Math.Clamp(d, 2e-5f, .01f); }
    /// <summary>The upright line in the middle of the head, around which its skin is unrolled.</summary>
    public static float Axis(float y) { float low = Max(0, -.100f - y); return -.078f - .46f * low * low / (low + .012f); }
    /// <summary>The outermost skin in a direction around the axis, in degrees from the front to her left, at a height in millimetres.</summary>
    public static Vector3 Around(Func<Vector3, float> clay, float degrees, float y, float from = .125f)
    {
        float a = degrees * PI / 180; var way = new Vector3(Sin(a), 0, Cos(a)); var axis = new Vector3(0, y / 1000, Axis(y / 1000)); float r = from; for (int i = 0; i < 160 && r > .002f; i++) { float d = clay(axis + way * r); if (d < 8e-6f) break; r -= Math.Clamp(d * .75f, 1e-5f, .008f); } return axis + way * r;
    }

    /// <summary>
    /// A fold in the skin along a line. It is deepest at peak and runs out at both ends. The flesh on the side of over hangs above it by its share of the depth.
    /// Everything is in millimetres.
    /// </summary>
    static void Fold(Clay c, float deep, float wide, float hang, Vector3 over, Vector3[] line, float peak = .5f, float ends = .8f) { if (Abs(deep) > .03f) c.Press(Line(deep, wide, hang, over, line, peak, ends)); }
    public static Shape Line(float deep, float wide, float hang, Vector3 over, Vector3[] line, float peak = .5f, float ends = .8f)
    {
        var p = Tube.Spline([.. line.Select(q => new Vector4(q, 0))], 9).Select(q => q.AsVector3()).ToArray(); var low = p.Aggregate(Vector3.Min); var high = p.Aggregate(Vector3.Max); float w = wide / 1000, h = deep / 1000, reach = w * (hang > 0 ? 4.5f : 2.4f);
        var way = new float[p.Length]; for (int i = 1; i < p.Length; i++) way[i] = way[i - 1] + Vector3.Distance(p[i], p[i - 1]); over = Vector3.Normalize(over); var ups = new Vector3[p.Length]; for (int i = 0; i < p.Length; i++) { var g = Vector3.Normalize(p[Math.Min(i + 1, p.Length - 1)] - p[Math.Max(i - 1, 0)]); ups[i] = Vector3.Normalize(over - g * Vector3.Dot(over, g)); }
        return new Free((low + high) / 2, Vector3.Distance(low, high) / 2 + reach, q =>
        {
            float best = 1e9f; for (int i = 0; i < p.Length; i++) best = Min(best, Vector3.DistanceSquared(q, p[i])); best = Sqrt(best); if (best > reach) return 0;
            // All of the line that is about as near has a say, so nothing breaks where a bend looks at itself.
            float all = 0, along = 0, s = 0; float loose = .5f * w + .25f * best; for (int i = 0; i < p.Length; i++) { float d = Vector3.Distance(q, p[i]) - best, k = Exp(-d / loose * 2); if (k < 1e-4f) continue; all += k; along += k * way[i] / way[^1]; s += k * Vector3.Dot(q - p[i], ups[i]); }
            along /= all; s /= all * w; float e = s;
            // The mean lies inside, so the ends are stretched out again.
            along = Clamp01((along - .06f) / .88f); along = along < peak ? along / peak * .5f : .5f + (along - peak) / (1 - peak) * .5f;
            float fade = Pow(Smooth(0, 1, 1 - Abs(along * 2 - 1)), ends) * Smooth(reach, reach * .55f, best); if (fade <= 0) return 0;
            return h * fade * (-Exp(-e * e) + (hang > 0 ? hang * Smooth(-.2f, 1.2f, s) * Exp(-(s - 1.5f) * (s - 1.5f) / 2.2f) : 0));
        });
    }

    /// <summary>How high above the eye the brow begins. On a face with bones it grows on the edge of the socket.</summary>
    /// <summary>The bow of a brow from its inner end, 0, to its outer one. It rises outward, and only then falls: the other way round everybody looks sad.</summary>
    public static float Bow(float t) => Who.Is.Bony > 0 ? -1.9f + 7.6f * Sin(Math.Clamp(t, 0, 1) * 2.05f) - 1.7f * t : 5.2f * Sin(Math.Clamp(t, 0, 1) * 2.25f) - 2.5f * t;
    public static float Arch => Who.Is.Bony > 0 ? 14.8f : 13.4f;
    public static void Both(Action<float> side) { side(1); side(-1); }

    /// <summary>How much further up the holes of a short nose are.</summary>
    public static float Short => Who.Is.Moved(new(0, -38, 14)).Y + 38 + .7f * Max(0, Who.Is.Lift);
    static void Nose(Clay c)
    {
        var who = Who.Is; float w = who.NoseWide, t = who.Tip, l = who.Lift, b = who.Bridge, u = Short; // a short nose has its holes further up
        c.Add(new Tube([K(0, 10, -3.2f + b * .6f, 4.8f), K(0, 0, -2.4f + b, 4.4f), K(0, -12, 1 + b, 4.5f), K(0, -24 + l * .5f, 5.2f + b * .6f, 4.9f), K(0, -34 + u * .5f + l, 8.6f + b * .2f, 5.2f * t)], 12), .014f);
        c.Add(E(0, -37.6f + u * .7f + l * .6f, 11, 6 * t, 5.4f * t, 6), .010f);
        Both(s =>
        {
            c.Add(E(s * 3 * t, -38 + u * .8f + l * .5f, 11.4f, 4 * t, 4 * t, 4.4f), .006f);
            // The wing is a lip of flesh that curls around the hole.
            c.Add(new Tube([K(s * w * 5.6f, -37.4f + u, 10, 3.1f), K(s * w * 10.4f, -38 + u, 7, 3.3f), K(s * w * 12.8f, -41.2f + u, 4.6f, 3.3f), K(s * w * 11, -44.8f + u, 5, 2.5f), K(s * w * 7.8f, -46 + u, 6.6f, 1.7f)], 4), .0060f);
        });
        c.Add(new Tube([K(0, -42 + u + l * .2f, 12.8f, 2.4f), K(0, -45.4f + u, 9.4f, 2.3f), K(0, -47.8f + u, 6.8f, 3.2f)], 3), .0045f);
        Both(s =>
        {
            // It sets itself off from the cheek.
            Fold(c, .9f, 2.2f, 0, Vector3.UnitY, [Front(c, s * w * 10, -32 + u), Front(c, s * w * 14.4f, -35.5f + u), Front(c, s * w * 16.8f, -41 + u), Front(c, s * w * 15.2f, -46 + u)]);
            c.Cut(new Tube([K(s * w * 6, -48 + u, 8, 1.9f), K(s * w * 6.2f, -43.6f + u, 8, 2.3f), K(s * w * 5, -37 + u, 4.4f, 2.5f)], 3, Vector3.Normalize(new(1, 0, s * .5f)), .8f), .0024f);
        });
    }

    static void Eyes(Clay c)
    {
        Both(s =>
        {
            var e = Eye with { X = Eye.X * s }; Vector3 On(float x, float y, float r) { x *= s; return (e + new Vector3(x, y, Sqrt(Max(0, r * r - x * x - y * y)))) / 1000; }
            float h = Who.Is.Hood * .6f + .4f, o = (Who.Is.Open - 1) * 3.2f;
            // Lids lie over the ball like cloth over a stone.
            c.Add(new Egg(e / 1000, new((Ball + 1.25f) / 1000)), .007f);
            // The roll of skin above the lid. In her it has come down and hangs over the outer corner.
            c.Add(new Tube([new(On(-14.5f, .5f, 14.8f), .0012f), new(On(-10, 5 + o, 14), .0019f * h), new(On(-3, 7.6f + o, 13.6f), .0024f * h), new(On(5, 7.4f + o, 13.6f), .0027f * h), new(On(10.5f, 4.4f + o * .7f, 13.4f), .0026f * h), new(Mm(s * 45, 1.2f + Who.Is.Slant, -13.5f), .0023f * h), new(Mm(s * 49, -3, -17.5f), .0015f)], 4), .0045f);
            Fold(c, .8f * h, .75f, .5f, Vector3.UnitY, [Front(c, e.X - s * 13, 1 + o * .4f), Front(c, e.X - s * 8, 4 + o), Front(c, e.X, 5.3f + o), Front(c, e.X + s * 7, 4.4f + o), Front(c, e.X + s * 12.5f, 1.2f + o * .6f), Front(c, e.X + s * 18, -4)], .5f, .5f);
            c.Cut(new Free(On(0, 0, 8), .017f, p =>
            {
                var q = p * 1000 - e; q.X *= s; if (q.Z < 0) return .01f; float x = Math.Clamp(q.X, -13.2f, 13), over = q.X - x;
                float open = Max(q.Y - Upper(x), Lower(x) - q.Y) * .8f; if (over != 0) open = Max(open, 0) + Abs(over) * .9f;
                return Max(open, Max(Ball - 1.4f, 0) - q.Length() + Max(0, 3.4f + 2.6f * Smooth(-8.5f, -12, q.X) + 1.4f * Smooth(10, 13, q.X) - q.Z) * 4) / 1000;
            }), .0011f);
            // The little red corner by the nose.
            c.Add(E(s * 17.9f, -2, -4.6f, 1.9f, 1.3f, 1.6f), .001f);
        });
    }

    static void Mouth(Clay c)
    {
        float w = Who.Is.MouthWide, e = Who.Is.Corner, a = Who.Is.UpperLip, b = Who.Is.LowerLip, u = (a - 1) * 3.5f, v = (b - 1) * 4;
        Both(s =>
        {
            c.Add(new Tube([K(0, -63.2f, 10.6f + u, 3.1f * a), K(s * w * 5, -62.6f + u * .4f, 10.4f + u, 3.1f * a), K(s * w * 11, -63.9f, 8.4f + u * .7f, 2.6f * a), K(s * w * 18, -65.6f + e, 4.2f, 2), K(s * w * 24, -66.8f + e, -.6f, 1.2f)], 14), .0035f);
            c.Add(new Tube([K(0, -70.2f - v * .3f, 9.8f + v, 3.7f * b), K(s * w * 7, -70 - v * .3f, 9 + v, 3.6f * b), K(s * w * 14, -69.7f, 6 + v * .6f, 2.8f * b), K(s * w * 20, -68.4f + e, 2.4f, 1.9f), K(s * w * 24, -67.1f + e, -.6f, 1.2f)], 14), .0035f);
            // The two ridges below the nose.
            Fold(c, -.7f, 1.7f, 0, Vector3.UnitX, [Front(c, s * 3.9f, -50), Front(c, s * 4.5f, -55), Front(c, s * 5.2f, -61)], .6f, .6f);
        });
        Fold(c, .9f, 2.4f, 0, Vector3.UnitX, [Front(c, 0, -50), Front(c, 0, -55), Front(c, 0, -61.5f)], .6f, .6f);
        c.Cut(E(0, -67, -17, 21, 13, 21), .001f);
        c.Cut(new Free(Mm(0, -67, 0), .03f, p => { float x = Abs(p.X) * 1000, y = p.Y * 1000, z = p.Z * 1000; return Max(Abs(y - Seam(x)) * .95f - (.36f + Who.Is.Parted) * (1 - Pow(Min(1, x / (24 * w)), 5)) - .02f * Max(0, 4 - z), Max(x - 23.6f * w, -14 - z)) / 1000; }), .0012f);
    }

    static void Ears(Clay c)
    {
        Both(s =>
        {
            // An ear is made flat, looking to the side, and then set on the head: x runs to the back, y up, z away from the head.
            var turn = Matrix4x4.CreateRotationZ(-.17f) * Matrix4x4.CreateRotationY(PI / 2 - .42f) * Matrix4x4.CreateTranslation(Mm(68, -12, -93)); var ear = new Clay();
            Vector4 P(float x, float y, float z, float r) => K(-x, y, z, r);
            ear.Add(E(-9, 0, 2, 13.5f, 26, 3.2f), .003f); ear.Add(E(-6, -21.5f, 2, 6.2f, 6.2f, 2.8f), .006f);
            ear.Cut(E(-7, -1, 7, 11, 21, 4.6f), .004f);
            ear.Add(new Tube([P(0, 1, 3.5f, 1.6f), P(-2, 9, 5, 2), P(0, 20, 5.5f, 2.3f), P(8, 27.5f, 6, 2.5f), P(17, 24, 7, 2.6f), P(22, 13, 7.8f, 2.5f), P(22, 0, 7.4f, 2.3f), P(18, -12, 6, 2.1f), P(12, -19, 4.5f, 2.1f), P(8, -24, 3.6f, 2.4f)], 5), .0022f);
            ear.Add(new Tube([P(9, 17, 3.5f, 1.7f), P(14, 9, 5, 2.2f), P(15.5f, -1, 5.6f, 2.2f), P(12, -11, 5.2f, 2.2f), P(7.5f, -14, 5, 1.9f)], 5), .003f); ear.Add(new Tube([P(14, 10, 5, 2), P(16, 17, 4.5f, 1.4f)]), .003f);
            ear.Cut(E(-7.5f, -3.5f, 5, 5.6f, 9, 7.5f), .0025f); ear.Add(new Tube([P(-1.5f, 2.5f, 4, 1.2f), P(5, 1.5f, 2, 1.4f), P(10, 3, 1.5f, 1.2f)], 3), .002f);
            if (Who.Is.Bony > 0) ear.Add(E(1.2f, -5, 3.6f, 3.2f, 5, 2.2f), .005f); else ear.Add(E(.6f, -5.5f, 5.2f, 2.6f, 4.2f, 2.6f), .003f);
            turn = Matrix4x4.CreateScale(Who.Is.Ears) * turn; var place = s > 0 ? turn : turn * Matrix4x4.CreateScale(-1, 1, 1);
            c.Add(new Joined(ear, place), .004f);
        });
    }

    static void Age(Clay c)
    {
        float y = Who.Is.Folds, k = Who.Is.Cords;
        Both(s =>
        {
            Vector3 F(float x, float up) => Front(c, s * x, up); var outward = new Vector3(s, .35f, 0);
            // Cheeks that hang a little over the jaw, and hollow temples.
            c.Raise(new Egg(Mm(s * 36, -88, -18), Mm(2, 2, 2)), .0016f * y, .018f); c.Raise(new Egg(Mm(s * 57, 27, -36), Mm(2, 2, 2)), -.0020f * y, .026f);
            // Bags below the eyes, and the groove that runs from them over the cheek.
            Fold(c, .75f * (y + Who.Is.Tired), 1.6f, .8f, Vector3.UnitY, [F(17, -7), F(23, -12.5f), F(31, -14.5f), F(39, -12.5f), F(45, -8)], .4f); Fold(c, .35f * (y + Who.Is.Tired), .8f, .3f, Vector3.UnitY, [F(19, -6.5f), F(26, -9.3f), F(34, -10), F(42, -7)], .4f);
            Fold(c, (Who.Is.Bony > 0 ? .5f : .8f) * y, 3, .4f, new(-s, 1, 0), [F(18, -17), F(25, -22), F(34, -28), F(42, -37)], .4f);
            // From the nose to the corner of the mouth, and from there to the chin.
            if (Who.Is.Bony > 0) Fold(c, 1.0f * y, 5.0f, 1.9f, outward, [F(18.5f, -34), F(22, -41), F(26, -49), F(29.5f, -59), F(32, -69), F(32.5f, -78)], .5f, 1); else Fold(c, 1.15f * y, 5.4f, 1.9f, outward, [F(16.5f, -29), F(21, -37), F(25.5f, -47), F(29, -58), F(31.5f, -68), F(32, -78)], .42f, .6f);
            Fold(c, .7f * y, 3.0f, 1.0f, outward, [F(24.5f, -68), F(27, -74), F(28.5f, -81), F(28.5f, -90)], .4f);
            Fold(c, .35f * y, 2.4f, .8f, outward, [F(37, -52), F(40.5f, -62), F(40, -74), F(37, -84)], .5f);
        });
        // Skin that has lost its hold: two cords from the chin to the collarbones, and the long muscle from the ear to the notch below the throat.
        Both(s =>
        {
            Vector3 A(float a, float up) => Around(q => c.At(q), s * a, up); var way = new Vector3(s, 0, 0);
            Fold(c, -1.7f * k, 3.4f, 0, way, [A(12, -112), A(15, -130), A(18, -150), A(20, -172), A(24, -194)], .45f, .6f); Fold(c, -.9f * k, 2.6f, 0, way, [A(30, -118), A(33, -138), A(35, -160), A(36, -180)], .5f, .8f);
            Fold(c, -2.6f * k, 6.5f, 0, way, [A(104, -84), A(86, -112), A(64, -142), A(42, -172), A(20, -198)], .55f, .5f);
        });
        c.Raise(new Egg(Mm(0, -141, -66), Mm(3.5f, 3.5f, 3.5f)), .0022f * k + Who.Is.Throat / 1000, .012f); c.Raise(new Egg(Mm(0, -196, -86), Mm(3, 3, 3)), -.0045f * (.4f + .6f * k), .014f);
        Fold(c, .8f * (.3f + .7f * y), 3.2f, 0, Vector3.UnitY, [Front(c, -13, -84.5f), Front(c, 0, -82), Front(c, 13, -84.5f)]);
    }
}
