using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>A bare right hand and the joints of its arm, in metres. It comes from Madness, where the player wears mittens over it.</summary>
static class Hand
{
    public const float Elbow = -.28f, Twist = -.41f, Wrist = -.54f;
    public static readonly Vector3 W = new(0, 0, Wrist);
    /// <summary>Thumb, index, middle, ring and little finger: the first joint from the wrist, the way it points in degrees outward, its three lengths and its thickness.</summary>
    public static readonly (Vector3 At, float Fan, float Drop, float A, float B, float C, float Thick)[] Fingers =
    [
        (V(-.021f, -.010f, -.024f), -42, -14, .044f, .034f, .027f, .0117f), (V(-.0275f, .003f, -.092f), -9, 0, .045f, .027f, .0215f, .0097f), (V(-.0060f, .006f, -.0955f), -2, 0, .050f, .031f, .0225f, .0099f), (V(.0150f, .004f, -.0895f), 5, 0, .046f, .029f, .0225f, .0094f), (V(.0335f, -.001f, -.0800f), 13, 0, .036f, .021f, .0200f, .0083f),
    ];
    public static Vector3[] Finger(int f)
    {
        var (at, fan, drop, a, b, c, _) = Fingers[f]; float turn = fan * PI / 180, down = drop * PI / 180; var way = V(Sin(turn) * Cos(down), Sin(down), -Cos(turn) * Cos(down)); var p = W + at; return [p, p + way * a, p + way * (a + b), p + way * (a + b + c)];
    }
    public static (string, int, Vector3)[] Joints()
    {
        var list = new List<(string, int, Vector3)> { ("upper", -1, default), ("fore", 0, V(0, 0, Elbow)), ("twist", 1, V(0, 0, Twist)), ("hand", 2, W) };
        for (int f = 0; f < 5; f++) { var p = Finger(f); for (int k = 0; k < 3; k++) list.Add(($"f{f}{k}", k == 0 ? 3 : list.Count - 1, p[k])); } return [.. list];
    }
    public static Marrow[] Bones()
    {
        var list = new List<Marrow> { new("upper", V(0, 0, .08f), V(0, 0, Elbow), .05f), new("fore", V(0, 0, Elbow), V(0, 0, (Elbow + Twist) / 2), .045f), new("twist", V(0, 0, (Elbow + Twist) / 2), W + V(0, 0, .03f), .035f), new("hand", W, W + V(-.012f, 0, -.07f), .022f), new("hand", W, W + V(.016f, 0, -.062f), .020f) };
        for (int f = 0; f < 5; f++) { var p = Finger(f); for (int k = 0; k < 3; k++) list.Add(new($"f{f}{k}", p[k], p[k + 1], Fingers[f].Thick)); } return [.. list];
    }
    public static readonly string[] All = [.. new[] { "twist", "hand" }.Concat(Enumerable.Range(0, 15).Select(i => $"f{i / 3}{i % 3}"))];

    public static Clay Bare()
    {
        var c = new Clay(); c.Add(new Tube([new(V(0, 0, -.514f), .0190f), new(V(0, 0, -.521f), .0240f), new(W + V(0, 0, .012f), .0268f), new(W + V(.001f, 0, -.016f), .0290f)], 6, Vector3.UnitY, .72f), 0); c.Ball(W + V(.021f, .009f, .012f), .0085f, .012f);
        c.Add(new Slab(W + V(.0035f, -.0025f, -.050f), V(.0385f, .0125f, .045f), .0120f), .016f);
        for (int f = 1; f < 5; f++) { var k = W + Fingers[f].At; var root = W + V(Fingers[f].At.X * .55f, .002f, -.012f); c.Cone(root, k, .0105f, Fingers[f].Thick * 1.05f, .012f); }
        c.Muscle(W + V(-.013f, -.010f, -.004f), Finger(0)[1] + V(.004f, -.002f, .008f), .0185f, .012f, ends: .55f, peak: .45f); c.Muscle(W + V(.026f, -.009f, -.006f), W + V(.0325f, -.009f, -.074f), .0145f, .012f, ends: .5f); c.Muscle(W + V(-.024f, -.012f, -.082f), W + V(.030f, -.012f, -.074f), .0085f, .010f, ends: .7f);
        c.Cone(W + V(-.022f, .000f, -.045f), W + V(-.030f, .000f, -.075f), .0100f, .0085f, .012f); // The skin between thumb and index finger.
        for (int f = 0; f < 5; f++)
        {
            var p = Finger(f); float r = Fingers[f].Thick; var way = Vector3.Normalize(p[1] - p[0]); float soft = f == 0 ? .008f : .005f; var up = Up(f);
            c.Ball(p[0] + up * .0012f, r * (f == 0 ? 1.10f : 1.08f), .008f); c.Cone(p[0], p[1], r * 1.05f, r * .985f, soft); c.Muscle(p[0] - up * r * .30f, p[1] - up * r * .22f, r * .86f, .004f, ends: .5f); c.Ball(p[1] + up * .0006f, r * .985f, .004f); c.Cone(p[1], p[2], r * .97f, r * .90f, .003f); c.Muscle(p[1] - up * r * .28f, p[2] - up * r * .20f, r * .76f, .003f, ends: .5f); c.Ball(p[2] + up * .0002f, r * .895f, .003f);
            var tip = p[3] - way * r * .74f; c.Cone(p[2], tip, r * .90f, r * .78f, .003f); c.Add(new Egg(Vector3.Lerp(p[2], p[3], .60f) - up * r * .22f, V(r * .82f, r * .68f, r * 1.25f), Look(way, up)), .004f);
            // The nail lies in its bed.
            var bed = Vector3.Lerp(p[2], p[3], .66f) + up * r * .60f; var at = Look(Vector3.Normalize(way - up * .10f), up); c.Cut(new Egg(bed + up * .0010f, V(r * .72f, .0007f, r * .95f), at), .0016f); c.Add(new Egg(bed + way * r * .06f - up * .0002f, V(r * .67f, .0011f, r * .92f), at), .0004f);
            // Folds over and under the joints.
            for (int k = 1; k < 3; k++) { if (f == 0 && k == 2) continue; var side = Vector3.Normalize(Vector3.Cross(way, up)); for (int j = -1; j <= 1; j++) { var m = p[k] + way * (j * .0026f) + up * r * .93f; c.Line(-.00055f, .0014f, m - side * r * .55f - up * r * .16f, m + way * .0006f * (j == 0 ? 0 : j), m + side * r * .55f - up * r * .16f); } var u = p[k] - up * r * .86f; c.Line(-.0011f, .0020f, u - side * r * .75f + up * r * .3f, u, u + side * r * .75f + up * r * .3f); }
            if (f > 0) { var side = Vector3.Normalize(Vector3.Cross(way, up)); var u = p[0] + way * .020f - up * r * .95f; c.Line(-.0012f, .0022f, u - side * r * .8f + up * r * .3f, u, u + side * r * .8f + up * r * .3f); c.Line(.0010f, .0075f, W + V(Fingers[f].At.X * .42f, .0165f, -.006f), W + V(Fingers[f].At.X * .8f, .0150f, -.055f), p[0] + V(0, r * 1.1f, .004f)); }
        }
        // Lines of the palm.
        c.Line(-.0013f, .0028f, W + V(-.030f, -.014f, -.072f), W + V(-.012f, -.0175f, -.062f), W + V(.004f, -.0170f, -.038f), W + V(.004f, -.0170f, -.012f)); c.Line(-.0012f, .0025f, W + V(-.030f, -.014f, -.074f), W + V(-.004f, -.0165f, -.068f), W + V(.034f, -.018f, -.050f)); c.Line(-.0012f, .0025f, W + V(-.014f, -.015f, -.090f), W + V(.008f, -.0165f, -.078f), W + V(.040f, -.014f, -.070f)); for (int j = 0; j < 2; j++) c.Line(-.0009f, .0020f, W + V(-.022f, -.013f, .004f + j * .006f), W + V(0, -.0205f, .001f + j * .006f), W + V(.022f, -.013f, .004f + j * .006f));
        // Veins over the back.
        c.Line(.0007f, .0052f, W + V(.012f, .0195f, .040f), W + V(.006f, .0185f, -.004f), W + V(.010f, .0165f, -.034f), W + V(.004f, .0155f, -.066f)); c.Line(.0006f, .0048f, W + V(.007f, .0180f, -.022f), W + V(-.010f, .0165f, -.044f), W + V(-.017f, .0145f, -.074f)); c.Line(.0005f, .0044f, W + V(.010f, .0165f, -.034f), W + V(.022f, .0145f, -.052f), W + V(.026f, .0115f, -.070f));
        c.Skin(.0008f, p => (Cloud(p * 120, 3) - .5f) * .0010f); return c;
    }
    static Vector3 Up(int f) { var p = Finger(f); var way = Vector3.Normalize(p[1] - p[0]); var up = f == 0 ? V(-.62f, .78f, 0) : Vector3.UnitY; return Vector3.Normalize(up - way * Vector3.Dot(up, way)); }
    static Quaternion Look(Vector3 way, Vector3 up) => Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, way, up));
    public static float Nails(Vector3 p, Vector3 n)
    {
        for (int f = 0; f < 5; f++) { var q = Finger(f); float r = Fingers[f].Thick; var way = Vector3.Normalize(q[1] - q[0]); var up = Up(f); var d = p - (Vector3.Lerp(q[2], q[3], .66f) + up * r * .60f + way * r * .06f); float a = Vector3.Dot(d, way) / (r * .90f), b = Vector3.Dot(d, Vector3.Cross(way, up)) / (r * .64f), h = Vector3.Dot(d, up); if (a * a + b * b < 1 && Abs(h) < .003f && Vector3.Dot(n, up) > .5f) return .55f + .45f * Smooth(-.9f, .95f, a); }
        // How red it is: knuckles, tips and the palm.
        float red = 0; for (int f = 0; f < 5; f++) { var q = Finger(f); red = Max(red, Max(Bell(Vector3.Distance(p, q[0]), .014f) * (n.Y > 0 ? 1 : .4f), Max(Bell(Vector3.Distance(p, q[1]), .010f), Max(Bell(Vector3.Distance(p, q[2]), .008f), Bell(Vector3.Distance(p, q[3]), .013f))))); } return .45f * red;
    }
}
