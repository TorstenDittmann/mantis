using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>One arm from the shoulder to the finger tips, in metres.</summary>
static class Arm
{
    const float Elbow = -.28f, Twist = -.41f, Wrist = -.54f;
    static readonly Vector3 W = new(0, 0, Wrist);
    /// <summary>Thumb, index, middle, ring and little finger: the first joint from the wrist, the way it points in degrees outward, its three lengths and its thickness.</summary>
    static readonly (Vector3 At, float Fan, float Drop, float A, float B, float C, float Thick)[] Fingers =
    [
        (V(-.021f, -.010f, -.024f), -42, -14, .044f, .034f, .027f, .0112f), (V(-.0275f, .003f, -.092f), -9, 0, .045f, .027f, .0215f, .0092f), (V(-.0060f, .006f, -.0955f), -2, 0, .050f, .031f, .0225f, .0094f), (V(.0150f, .004f, -.0895f), 5, 0, .046f, .029f, .0225f, .0089f), (V(.0335f, -.001f, -.0800f), 13, 0, .036f, .021f, .0200f, .0078f),
    ];
    static Vector3[] Finger(int f)
    {
        var (at, fan, drop, a, b, c, _) = Fingers[f]; float turn = fan * PI / 180, down = drop * PI / 180; var way = V(Sin(turn) * Cos(down), Sin(down), -Cos(turn) * Cos(down)); var p = W + at; return [p, p + way * a, p + way * (a + b), p + way * (a + b + c)];
    }
    static (string, int, Vector3)[] Joints()
    {
        var list = new List<(string, int, Vector3)> { ("upper", -1, default), ("fore", 0, V(0, 0, Elbow)), ("twist", 1, V(0, 0, Twist)), ("hand", 2, W) };
        for (int f = 0; f < 5; f++) { var p = Finger(f); for (int k = 0; k < 3; k++) list.Add(($"f{f}{k}", k == 0 ? 3 : list.Count - 1, p[k])); } return [.. list];
    }
    static Marrow[] Bones()
    {
        var list = new List<Marrow> { new("upper", V(0, 0, .08f), V(0, 0, Elbow), .05f), new("fore", V(0, 0, Elbow), V(0, 0, (Elbow + Twist) / 2), .045f), new("twist", V(0, 0, (Elbow + Twist) / 2), W + V(0, 0, .03f), .035f), new("hand", W, W + V(-.012f, 0, -.07f), .022f), new("hand", W, W + V(.016f, 0, -.062f), .020f) };
        for (int f = 0; f < 5; f++) { var p = Finger(f); for (int k = 0; k < 3; k++) list.Add(new($"f{f}{k}", p[k], p[k + 1], Fingers[f].Thick)); } return [.. list];
    }
    static readonly string[] Hand = [.. new[] { "twist", "hand" }.Concat(Enumerable.Range(0, 15).Select(i => $"f{i / 3}{i % 3}"))];

    public static void Fire(string folder)
    {
        var kiln = new Kiln("arm", Joints(), Bones());
        kiln.Clay("sleeve", "sleeve", Sleeve(), .0021f, 17000, ["upper", "fore", "twist"], .085f, paint: (p, n) => Smooth(-.43f, -.452f, p.Z));
        kiln.Clay("knit", "knit", Knit(), .0018f, 3600, ["twist", "hand"], .05f);
        kiln.Clay("mitt", "mitt", Mitt(), .0013f, 24000, Hand, .022f, care: p => p.Z < Wrist ? 2 : 1, paint: Palm);
        kiln.Add("rim", "fur", Sheet.Loft(56, 14, (u, v) => { float a = -u * Tau, b = v * Tau, r = .0070f; var c = V(Cos(a) * .0660f, Sin(a) * .0580f, -.402f); var out_ = V(Cos(a), Sin(a), 0); return c + out_ * (Cos(b) * r) + V(0, 0, -Sin(b) * r * 1.8f); }, .2f, true, true), ["twist"]);
        kiln.Clay("bare", "bare", Bare(), .0010f, 30000, Hand, .013f, care: p => p.Z < Wrist - .06f ? 2.5f : 1, paint: Nails);
        kiln.Fire(folder);
    }

    // Folds run around the arm, gather in the elbow and above the cuff, and never close to a ring.
    static float Fold(Vector3 p)
    {
        float turn = Atan2(p.X, p.Y), z = p.Z, bent = Bell(z - Elbow, .080f), low = Smooth(-.30f, -.385f, z) * Smooth(-.462f, -.44f, z), high = Smooth(-.06f, .06f, z), hem = Smooth(-.462f, -.440f, z); var on = V(Sin(turn), Cos(turn), 0); float inner = .55f + .45f * Smooth(.6f, -.6f, on.Y);
        // Long soft waves with a sharp crest, slanted, each as long as a third of the way around.
        float Wave(float dense, float seed, float slant) { var q = V(on.X * .55f + seed, on.Y * .55f, z * dense + slant * Sin(turn + seed) + .9f * Noise(V(on.X + seed, on.Y, z * 9))); float x = 2 * Noise(q) - 1; return Exp(-x * x * 7); }
        float a = Wave(19, 3, .45f), b = Wave(31, 11, -.6f), c = Wave(52, 23, .5f); return hem * ((a - .42f) * .0088f * (.30f + bent * inner + .55f * low + .35f * high) + (b - .42f) * .0056f * (.16f + .9f * bent * inner + .8f * low) + (c - .4f) * .0020f * (.1f + bent + low) + (Noise(p * 13) - .5f) * .012f);
    }
    static Clay Sleeve()
    {
        var c = new Clay(); c.Add(new Tube([new(V(0, -.004f, .09f), .084f), new(V(0, -.002f, 0), .078f), new(V(0, 0, -.14f), .070f), new(V(0, -.003f, Elbow), .066f), new(V(0, -.002f, -.36f), .0600f), new(V(0, 0, -.42f), .0500f), new(V(0, 0, -.470f), .0440f)], 6, Vector3.UnitY, .93f), 0);
        // The hem: turned over, stitched, and open at the end.
        c.Cut(new Slab(V(0, 0, -.570f), V(.2f, .2f, .094f), .001f), .004f); c.Cut(new Tube([new(V(0, 0, -.45f), .0365f), new(V(0, 0, -.60f), .0385f)], 1, Vector3.UnitY, .93f), .004f);
        c.Raise(Ring(.0440f, -.4520f, .92f), -.0016f, .0035f); c.Skin(.016f, Fold); return c;
    }
    static Free Ring(float radius, float z, float flat) => new(V(0, 0, z), radius + .02f, p => { float r = Sqrt(p.X * p.X + p.Y * p.Y / (flat * flat)) - radius, d = p.Z - z; return Sqrt(r * r * .02f + d * d); });
    static Clay Knit()
    {
        var c = new Clay(); c.Add(new Tube([new(V(0, 0, -.42f), .034f), new(V(0, 0, -.48f), .0355f), new(V(0, .001f, -.515f), .0322f), new(V(0, .001f, -.548f), .0318f)], 5, Vector3.UnitY, .84f), 0); c.Cut(new Slab(V(0, 0, -.640f), V(.2f, .2f, .094f), .001f), .004f); c.Cut(new Tube([new(W + V(0, 0, .006f), .0275f), new(W + V(0, 0, -.05f), .0295f)], 1, Vector3.UnitY, .84f), .002f);
        c.Skin(.004f, p => (Cloud(V(p.X * 9, p.Y * 9, p.Z * 40), 2) - .5f) * .005f); return c;
    }

    static Clay Mitt()
    {
        var c = new Clay(); const float More = .0052f;
        // The gauntlet reaches over the sleeve.
        c.Add(new Tube([new(V(0, 0, -.395f), .0680f), new(V(0, 0, -.43f), .0640f), new(V(0, 0, -.485f), .0530f), new(W + V(0, .001f, .012f), .0400f), new(W + V(0, 0, -.02f), .0410f)], 6, Vector3.UnitY, .86f), 0);
        c.Add(new Slab(W + V(.003f, -.001f, -.050f), V(.046f, .0205f, .050f), .0195f), .020f); c.Muscle(W + V(-.012f, -.014f, .000f), Finger(0)[1] + V(.004f, -.004f, .006f), .0245f, .018f, ends: .6f); c.Muscle(W + V(.030f, -.010f, -.006f), W + V(.036f, -.010f, -.075f), .019f, .016f, ends: .6f);
        for (int f = 4; f >= 0; f--)
        {
            var p = Finger(f); float r = Fingers[f].Thick + More; var end = p[3] + Vector3.Normalize(p[3] - p[2]) * .003f; float soft = f >= 2 ? .017f : f == 1 ? .009f : .012f;
            c.Cone(p[0], p[1], r * 1.08f, r * 1.02f, soft); c.Cone(p[1], p[2], r * 1.02f, r * .98f, f == 1 ? .005f : soft); c.Cone(p[2], end - Vector3.Normalize(end - p[2]) * r * .6f, r * .98f, r * .90f, f == 1 ? .004f : soft);
        }
        // Between the last three fingers the leather is one piece.
        c.Add(new Slab((Finger(2)[1] + Finger(4)[2]) / 2 + V(0, 0, .010f), V(.026f, .0125f, .034f), .0115f, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.10f)), .014f);
        // The strap across the wrist and its buckle.
        c.Raise(Ring(.0400f, Wrist + .010f, .86f), -.0050f, .017f); var strap = new Free(W + V(0, 0, .010f), .06f, p => { float r = Sqrt(p.X * p.X + p.Y * p.Y / .72f) - .0375f, d = Abs(p.Z - Wrist - .010f) - .0075f; return Max(Abs(r) - .0022f, d) * .85f; }); c.Add(strap, .0015f);
        // Seams: around the thumb, along the index finger, over the back in three darts, and where the gauntlet is sewn on.
        var t = Finger(0); var i = Finger(1); c.Line(-.0014f, .0028f, W + V(-.034f, .012f, -.030f), W + V(-.044f, .004f, -.052f), W + V(-.043f, -.010f, -.070f), W + V(-.026f, -.022f, -.078f), W + V(-.006f, -.024f, -.058f), W + V(.000f, -.023f, -.024f));
        for (int k = 1; k < 4; k++) { var p = Finger(k); c.Line(.0021f, .0032f, W + V(Fingers[k].At.X * .72f, .0235f, -.028f), p[0] + V(0, .0190f, .012f), Vector3.Lerp(p[0], p[1], .55f) + V(0, .0160f, 0)); }
        c.Line(-.0012f, .0024f, i[0] + V(-.0155f, 0, .012f), i[1] + V(-.0145f, 0, 0), i[2] + V(-.0140f, 0, 0), i[3] + V(-.010f, 0, .004f)); c.Raise(Ring(.0510f, -.480f, .86f), -.0014f, .0030f);
        c.Skin(.008f, p =>
        {
            float turn = Atan2(p.X, p.Y), low = Smooth(-.60f, -.52f, p.Z), wrist = Bell(p.Z - Wrist - .030f, .030f) + .8f * Bell(p.Z - Wrist + .020f, .018f), knuckles = Bell(p.Z - Wrist + .105f, .02f) + Bell(p.Z - Wrist + .140f, .018f), palm = Smooth(.008f, -.010f, p.Y) * Smooth(Wrist, Wrist - .02f, p.Z);
            float a = Pow(1 - Abs(2 * Noise(V(Sin(turn) * 1.3f, Cos(turn) * 1.3f, p.Z * 46 + 3 * Cloud(p * 26, 2))) - 1), 2.4f), b = Pow(1 - Abs(2 * Cloud(V(p.X * 24, p.Y * 20 + 4, p.Z * 95), 2) - 1), 3); return (a - .35f) * .0040f * (.12f * low + wrist) + (b - .4f) * .0017f * (.25f + knuckles + .8f * palm) + (Cloud(p * 38, 3) - .5f) * .0045f;
        }); return c;
    }
    // The palm and the inside of the fingers are worn.
    static float Palm(Vector3 p, Vector3 n) => Clamp01(Smooth(.1f, -.5f, n.Y) * Smooth(Wrist + .01f, Wrist - .02f, p.Z) + (p.Z > Wrist + .0015f && p.Z < Wrist + .0185f && Sqrt(p.X * p.X + p.Y * p.Y / .72f) < .0415f ? .0f : 0));

    static Clay Bare()
    {
        var c = new Clay(); c.Add(new Tube([new(V(0, -.001f, -.455f), .0315f), new(V(0, 0, -.50f), .0290f), new(W + V(0, 0, .012f), .0268f), new(W + V(.001f, 0, -.016f), .0290f)], 6, Vector3.UnitY, .72f), 0); c.Ball(W + V(.021f, .009f, .012f), .0085f, .012f);
        c.Add(new Slab(W + V(.0035f, -.0025f, -.050f), V(.0385f, .0125f, .045f), .0120f), .016f);
        for (int f = 1; f < 5; f++) { var k = W + Fingers[f].At; var root = W + V(Fingers[f].At.X * .55f, .002f, -.012f); c.Cone(root, k, .0105f, Fingers[f].Thick * 1.05f, .012f); }
        c.Muscle(W + V(-.013f, -.010f, -.004f), Finger(0)[1] + V(.004f, -.002f, .008f), .0185f, .012f, ends: .55f, peak: .45f); c.Muscle(W + V(.026f, -.009f, -.006f), W + V(.0325f, -.009f, -.074f), .0145f, .012f, ends: .5f); c.Muscle(W + V(-.024f, -.012f, -.082f), W + V(.030f, -.012f, -.074f), .0085f, .010f, ends: .7f);
        c.Cone(W + V(-.022f, .000f, -.045f), W + V(-.030f, .000f, -.075f), .0100f, .0085f, .012f); // The skin between thumb and index finger.
        for (int f = 0; f < 5; f++)
        {
            var p = Finger(f); float r = Fingers[f].Thick; var way = Vector3.Normalize(p[1] - p[0]); float soft = f == 0 ? .008f : .005f; var up = Up(f);
            c.Ball(p[0] + up * .0012f, r * (f == 0 ? 1.12f : 1.17f), .008f); c.Cone(p[0], p[1], r * 1.04f, r * .96f, soft); c.Muscle(p[0] - up * r * .30f, p[1] - up * r * .22f, r * .86f, .004f, ends: .5f); c.Ball(p[1] + up * .0006f, r * 1.045f, .004f); c.Cone(p[1], p[2], r * .95f, r * .86f, .003f); c.Muscle(p[1] - up * r * .28f, p[2] - up * r * .20f, r * .76f, .003f, ends: .5f); c.Ball(p[2] + up * .0002f, r * .93f, .003f);
            var tip = p[3] - way * r * .74f; c.Cone(p[2], tip, r * .86f, r * .74f, .003f); c.Add(new Egg(Vector3.Lerp(p[2], p[3], .60f) - up * r * .22f, V(r * .82f, r * .68f, r * 1.25f), Look(way, up)), .004f);
            // The nail lies in its bed.
            var bed = Vector3.Lerp(p[2], p[3], .66f) + up * r * .60f; var at = Look(Vector3.Normalize(way - up * .10f), up); c.Cut(new Egg(bed + up * .0011f, V(r * .74f, .0016f, r * .98f), at), .0012f); c.Add(new Egg(bed + way * r * .06f - up * .0002f, V(r * .67f, .0011f, r * .92f), at), .0004f);
            // Folds over and under the joints.
            for (int k = 1; k < 3; k++) { if (f == 0 && k == 2) continue; var side = Vector3.Normalize(Vector3.Cross(way, up)); for (int j = -1; j <= 1; j++) { var m = p[k] + way * (j * .0026f) + up * r * .93f; c.Line(-.00055f, .0014f, m - side * r * .55f - up * r * .16f, m + way * .0006f * (j == 0 ? 0 : j), m + side * r * .55f - up * r * .16f); } var u = p[k] - up * r * .86f; c.Line(-.0011f, .0020f, u - side * r * .75f + up * r * .3f, u, u + side * r * .75f + up * r * .3f); }
            if (f > 0) { var side = Vector3.Normalize(Vector3.Cross(way, up)); var u = p[0] + way * .020f - up * r * .95f; c.Line(-.0012f, .0022f, u - side * r * .8f + up * r * .3f, u, u + side * r * .8f + up * r * .3f); c.Line(.0011f, .0040f, W + V(Fingers[f].At.X * .42f, .0165f, -.006f), W + V(Fingers[f].At.X * .8f, .0150f, -.055f), p[0] + V(0, r * 1.1f, .004f)); }
        }
        // Lines of the palm.
        c.Line(-.0013f, .0028f, W + V(-.030f, -.014f, -.072f), W + V(-.012f, -.0175f, -.062f), W + V(.004f, -.0170f, -.038f), W + V(.004f, -.0170f, -.012f)); c.Line(-.0012f, .0025f, W + V(-.030f, -.014f, -.074f), W + V(-.004f, -.0165f, -.068f), W + V(.034f, -.018f, -.050f)); c.Line(-.0012f, .0025f, W + V(-.014f, -.015f, -.090f), W + V(.008f, -.0165f, -.078f), W + V(.040f, -.014f, -.070f)); for (int j = 0; j < 2; j++) c.Line(-.0009f, .0020f, W + V(-.022f, -.013f, .004f + j * .006f), W + V(0, -.0205f, .001f + j * .006f), W + V(.022f, -.013f, .004f + j * .006f));
        // Veins over the back.
        c.Line(.0009f, .0030f, W + V(.012f, .0195f, .040f), W + V(.006f, .0185f, -.004f), W + V(.010f, .0165f, -.034f), W + V(.004f, .0155f, -.066f)); c.Line(.0008f, .0026f, W + V(.007f, .0180f, -.022f), W + V(-.010f, .0165f, -.044f), W + V(-.017f, .0145f, -.074f)); c.Line(.0007f, .0024f, W + V(.010f, .0165f, -.034f), W + V(.022f, .0145f, -.052f), W + V(.026f, .0115f, -.070f));
        c.Skin(.0008f, p => (Cloud(p * 120, 3) - .5f) * .0010f); return c;
    }
    static Vector3 Up(int f) { var p = Finger(f); var way = Vector3.Normalize(p[1] - p[0]); var up = f == 0 ? V(-.62f, .78f, 0) : Vector3.UnitY; return Vector3.Normalize(up - way * Vector3.Dot(up, way)); }
    static Quaternion Look(Vector3 way, Vector3 up) => Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, way, up));
    static float Nails(Vector3 p, Vector3 n)
    {
        for (int f = 0; f < 5; f++) { var q = Finger(f); float r = Fingers[f].Thick; var way = Vector3.Normalize(q[1] - q[0]); var up = Up(f); var d = p - (Vector3.Lerp(q[2], q[3], .66f) + up * r * .60f + way * r * .06f); float a = Vector3.Dot(d, way) / (r * .90f), b = Vector3.Dot(d, Vector3.Cross(way, up)) / (r * .64f), h = Vector3.Dot(d, up); if (a * a + b * b < 1 && Abs(h) < .003f && Vector3.Dot(n, up) > .5f) return .55f + .45f * Smooth(-.9f, .95f, a); }
        // How red it is: knuckles, tips and the palm.
        float red = 0; for (int f = 0; f < 5; f++) { var q = Finger(f); red = Max(red, Max(Bell(Vector3.Distance(p, q[0]), .014f) * (n.Y > 0 ? 1 : .4f), Max(Bell(Vector3.Distance(p, q[1]), .010f), Max(Bell(Vector3.Distance(p, q[2]), .008f), Bell(Vector3.Distance(p, q[3]), .013f))))); } return .45f * red;
    }
}
