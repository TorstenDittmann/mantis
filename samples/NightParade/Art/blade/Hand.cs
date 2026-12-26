using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>A bare right hand and the joints of its arm, in metres: larger than a real one, cut in planes like a hand of wood, with strong knuckles and clear nails. The brush does the rest.</summary>
static class Hand
{
    public const float Elbow = -.28f, Twist = -.41f, Wrist = -.54f;
    public static readonly Vector3 W = new(0, 0, Wrist);
    /// <summary>How much longer than a real hand it is.</summary>
    public const float Grown = 1.10f;
    /// <summary>Thumb, index, middle, ring and little finger: the first joint from the wrist, the way it points in degrees outward, its three lengths and its thickness.</summary>
    public static readonly (Vector3 At, float Fan, float Drop, float A, float B, float C, float Thick)[] Fingers =
    [.. new (Vector3, float, float, float, float, float, float)[]
    {
        (V(-.021f, -.010f, -.024f), -42, -14, .044f, .034f, .027f, .0138f), (V(-.0275f, .003f, -.092f), -9, 0, .045f, .027f, .0215f, .0114f), (V(-.0060f, .006f, -.0955f), -2, 0, .050f, .031f, .0225f, .0117f), (V(.0150f, .004f, -.0895f), 5, 0, .046f, .029f, .0225f, .0111f), (V(.0335f, -.001f, -.0800f), 13, 0, .036f, .021f, .0200f, .0098f),
    }.Select(f => (f.Item1 * Grown, f.Item2, f.Item3, f.Item4 * Grown, f.Item5 * Grown, f.Item6 * Grown, f.Item7))];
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
        static Vector3 P(float x, float y, float z) => W + V(x, y, z) * Grown;
        var c = new Clay(); c.Add(new Tube([new(V(0, 0, -.505f), .0215f), new(V(0, 0, -.521f), .0255f), new(P(0, 0, .012f), .0285f), new(P(.001f, 0, -.016f), .0315f)], 6, Vector3.UnitY, .74f), 0); c.Ball(P(.022f, .010f, .012f), .0100f, .008f);
        // The back of the hand is one plane that falls to the little finger, the palm another.
        c.Add(new Slab(P(.0025f, -.0030f, -.050f), V(.0405f, .0145f, .048f) * Grown, .0105f, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.10f)), .010f);
        c.Muscle(P(-.014f, -.012f, -.002f), Finger(0)[1] + V(.004f, -.002f, .008f), .0225f, .008f, ends: .55f, peak: .42f); c.Muscle(P(.027f, -.010f, -.004f), P(.0325f, -.010f, -.074f), .0170f, .008f, ends: .55f);
        c.Cone(P(-.022f, .000f, -.045f), P(-.031f, .000f, -.076f), .0110f, .0090f, .010f); // The skin between thumb and index finger.
        for (int f = 0; f < 5; f++)
        {
            var p = Finger(f); float r = Fingers[f].Thick; var way = Vector3.Normalize(p[1] - p[0]); var up = Up(f); var turn = Look(way, up);
            if (f > 0) c.Cone(P(Fingers[f].At.X / Grown * .55f, .004f, -.030f), p[0] + up * r * .05f, .0100f, r * 1.05f, .006f);
            // Three blocks, each a little narrower, with a square knuckle before the first and a hard edge at every joint.
            c.Add(new Slab(p[0] + up * r * .30f, V(r * 1.06f, r * 1.10f, r * 1.05f), r * .42f, turn), f == 0 ? .008f : .004f);
            for (int k = 0; k < 3; k++)
            {
                float thick = r * (k == 0 ? 1.02f : k == 1 ? .96f : .88f), l = Vector3.Distance(p[k], p[k + 1]); var m = (p[k] + p[k + 1]) / 2;
                c.Add(new Slab(m - way * (k == 2 ? thick * .10f : 0), V(thick * .93f, thick * .94f, l / 2 + thick * (k == 2 ? .10f : .45f)), thick * (k == 2 ? .70f : .52f), turn), .0022f);
                if (k > 0) c.Add(new Slab(p[k] + up * thick * .12f, V(thick * 1.03f, thick * .98f, thick * .62f), thick * .42f, turn), .0014f);
            }
            // The nail is a clear plate.
            var bed = Vector3.Lerp(p[2], p[3], .64f) + up * r * .80f; c.Add(new Slab(bed, V(r * .62f, .0016f, r * .82f), .0012f, Look(Vector3.Normalize(way - up * .12f), up)), .0004f);
        }
        return c;
    }
    static Vector3 Up(int f) { var p = Finger(f); var way = Vector3.Normalize(p[1] - p[0]); var up = f == 0 ? V(-.62f, .78f, 0) : Vector3.UnitY; return Vector3.Normalize(up - way * Vector3.Dot(up, way)); }
    static Quaternion Look(Vector3 way, Vector3 up) => Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, way, up));
    public static float Nails(Vector3 p, Vector3 n)
    {
        for (int f = 0; f < 5; f++) { var q = Finger(f); float r = Fingers[f].Thick; var way = Vector3.Normalize(q[1] - q[0]); var up = Up(f); var d = p - (Vector3.Lerp(q[2], q[3], .64f) + up * r * .80f); float a = Vector3.Dot(d, way) / (r * .84f), b = Vector3.Dot(d, Vector3.Cross(way, up)) / (r * .64f), h = Vector3.Dot(d, up); if (Abs(a) < 1 && Abs(b) < 1 && Abs(h) < .0035f && Vector3.Dot(n, up) > .4f) return .55f + .45f * Smooth(-.9f, .95f, a); }
        // How red it is: knuckles, tips and the palm.
        float red = 0; for (int f = 0; f < 5; f++) { var q = Finger(f); red = Max(red, Max(Bell(Vector3.Distance(p, q[0]), .014f) * (n.Y > 0 ? 1 : .4f), Max(Bell(Vector3.Distance(p, q[1]), .010f), Max(Bell(Vector3.Distance(p, q[2]), .008f), Bell(Vector3.Distance(p, q[3]), .013f))))); } return .45f * red;
    }
    /// <summary>How dark a finger is painted: its back is light, the side to the little finger is a second, darker plane, and where two fingers lie side by side there is a line of shade that stays there however they bend.</summary>
    public static float Between(Vector3 p, Vector3 n)
    {
        int best = 0; float least = 1, along = 0; for (int f = 0; f < 5; f++) { var q = Finger(f); var d = q[3] - q[0]; float t = Vector3.Dot(p - q[0], d) / d.LengthSquared(), far = Vector3.Distance(p, q[0] + d * Math.Clamp(t, 0, 1)) / Fingers[f].Thick; if (t > -.12f && far < least * 10) (best, least, along) = (f, far / 10, t); }
        if (least * 10 > 1.7f || along <= -.12f) return 0; { var q = Finger(best); var way = Vector3.Normalize(q[3] - q[0]); var out_ = Vector3.Cross(way, Up(best)); float a = Vector3.Dot(n, out_), side = Vector3.Dot(p - (q[0] + way * Vector3.Dot(p - q[0], way)), out_) / Fingers[best].Thick, from = Smooth(-.12f, .06f, along);
            float plane = .42f * Smooth(.15f, .45f, a), gap = Max(best is > 0 and < 4 ? Smooth(.62f, .92f, side) : 0, best > 1 ? Smooth(.62f, .92f, -side) : 0); return from * Max(plane, .92f * gap); }
    }
}
