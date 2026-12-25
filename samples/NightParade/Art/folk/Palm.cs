using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>
/// An old right hand, made around the bones of the hand that Madness and the hunter have. It lies along -Z with the back up and the thumb at -X, and the fingers can be bent.
/// Work has made the joints thick, and the flesh between them has gone.
/// </summary>
sealed class Palm
{
    static readonly (Vector3 At, float Fan, float Drop, float A, float B, float C, float Thick)[] Fingers =
    [
        (V(-.021f, -.010f, -.024f), -38, -18, .0425f, .0320f, .0255f, .0099f), (V(-.0275f, .003f, -.092f), -3.5f, 0, .0415f, .0250f, .0210f, .0080f), (V(-.0060f, .006f, -.0955f), -1, 0, .0455f, .0285f, .0218f, .0082f), (V(.0150f, .004f, -.0895f), 2.5f, 0, .0420f, .0267f, .0218f, .0078f), (V(.0335f, -.001f, -.0800f), 6.5f, 0, .0330f, .0195f, .0190f, .0069f),
    ];
    readonly Vector3[][] _p = new Vector3[5][]; readonly Vector3[][] _way = new Vector3[5][], _up = new Vector3[5][]; readonly Vector3 _elbow;

    /// <param name="bend">For each finger how far its three joints are bent, in degrees.</param>
    /// <param name="elbow">Where the arm comes from, in the space of the hand.</param>
    /// <param name="thumb">How far the thumb is swung forward and to the inside, in degrees.</param>
    /// <param name="spread">How far the fingers stand apart, 1 for a hand that lies open.</param>
    public Palm(Vector3[] bend, Vector3 elbow, Vector2 thumb = default, float spread = 1)
    {
        _elbow = elbow; for (int f = 0; f < 5; f++)
        {
            var (at, fan, drop, a, b, c, _) = Fingers[f]; if (f == 0) (fan, drop) = (fan + thumb.X, drop + thumb.Y); else fan *= spread; float turn = fan * PI / 180, down = drop * PI / 180; var way = V(Sin(turn) * Cos(down), Sin(down), -Cos(turn) * Cos(down)); var up = f == 0 ? V(-.62f, .78f, 0) : Vector3.UnitY; up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); var side = Vector3.Normalize(Vector3.Cross(way, up));
            var p = new Vector3[4]; var ways = new Vector3[3]; var ups = new Vector3[3]; p[0] = at; float sum = 0; for (int k = 0; k < 3; k++) { sum += (k == 0 ? bend[f].X : k == 1 ? bend[f].Y : bend[f].Z) * PI / 180; var q = Quaternion.CreateFromAxisAngle(side, -sum); ways[k] = Vector3.Transform(way, q); ups[k] = Vector3.Transform(up, q); p[k + 1] = p[k] + ways[k] * (k == 0 ? a : k == 1 ? b : c); }
            (_p[f], _way[f], _up[f]) = (p, ways, ups);
        }
    }

    /// <param name="young">Whether no work has marked the hand yet: no sinews, no veins, no thick joints, and hardly a crease.</param>
    public Clay Clay(bool young = false)
    {
        float marks = young ? .28f : 1, joint = young ? .93f : 1; var c = new Clay(); var on = Vector3.Normalize(_elbow); c.Add(new Tube([new(on * .14f, .0310f), new(on * .07f, .0245f), new(on * .022f, .0230f), new(V(0, 0, .010f), .0240f), new(V(.001f, 0, -.016f), .0270f)], 6, Vector3.UnitY, .74f), 0); c.Ball(V(.021f, .010f, .014f), .0085f, .009f);
        c.Add(new Slab(V(.0035f, -.0022f, -.050f), V(.0375f, .0108f, .045f), .0105f), .016f);
        for (int f = 1; f < 5; f++) { var k = _p[f][0]; c.Cone(V(k.X * .55f, .002f, -.012f), k, .0095f, Fingers[f].Thick * 1.02f, .012f); }
        c.Muscle(V(-.013f, -.010f, -.004f), _p[0][1] + V(.004f, -.002f, .008f), .0165f, .012f, ends: .55f, peak: .45f); c.Muscle(V(.026f, -.009f, -.006f), V(.0325f, -.009f, -.074f), .0125f, .012f, ends: .5f); c.Muscle(V(-.024f, -.012f, -.082f), V(.030f, -.012f, -.074f), .0080f, .010f, ends: .7f); c.Cone(V(-.022f, 0, -.045f), V(-.030f, 0, -.075f), .0085f, .0070f, .012f);
        for (int f = 0; f < 5; f++)
        {
            var p = _p[f]; var w = _way[f]; var u = _up[f]; float r = Fingers[f].Thick, soft = f == 0 ? .008f : .005f;
            c.Ball(p[0] + u[0] * .0018f, r * 1.10f * joint, .008f); c.Cone(p[0], p[1], r * 1.0f, r * .96f, soft); c.Muscle(p[0] - u[0] * r * .30f, p[1] - u[0] * r * .22f, r * .82f, .004f, ends: .5f); c.Ball(p[1] + u[0] * .0008f, r * 1.03f * joint, .006f); c.Cone(p[1], p[2], r * .95f, r * .86f, .004f); c.Muscle(p[1] - u[1] * r * .28f, p[2] - u[1] * r * .20f, r * .74f, .003f, ends: .5f); c.Ball(p[2] + u[1] * .0005f, r * .91f * joint, .005f);
            c.Cone(p[2], p[3] - w[2] * r * .62f, r * .86f, r * .62f, .004f); c.Add(new Egg(Vector3.Lerp(p[2], p[3], .60f) - u[2] * r * .22f, V(r * .62f, r * .50f, r * 1.25f), Look(w[2], u[2])), .004f);
            var bed = Vector3.Lerp(p[2], p[3], .66f) + u[2] * r * .60f; var at = Look(Vector3.Normalize(w[2] - u[2] * .10f), u[2]); c.Cut(new Egg(bed + u[2] * .0008f, V(r * .72f, .0006f, r * .84f), at), .0018f); c.Add(new Egg(bed + w[2] * r * .04f - u[2] * .0007f, V(r * .66f, .0011f, r * .84f), at), .0007f);
            for (int k = 1; k < 3; k++) { if (f == 0 && k == 2) continue; var side = Vector3.Normalize(Vector3.Cross(w[k], u[k])); var mid = Vector3.Normalize(u[k - 1] + u[k]); for (int j = -2; j <= 2; j++) { var m = p[k] + w[k] * (j * .0019f) + mid * r * 1.02f; c.Line(-.0009f * marks, .0012f, m - side * r * .6f - mid * r * .20f, m + w[k] * .0005f * j, m + side * r * .6f - mid * r * .20f); } var l = p[k] - mid * r * .86f; c.Line(-.0011f * marks, .0020f, l - side * r * .75f + mid * r * .3f, l, l + side * r * .75f + mid * r * .3f); }
            // Sinews from the wrist to the knuckles.
            if (f > 0 && !young) c.Line(.0030f, .0052f, V(Fingers[f].At.X * .42f, .0150f, -.006f), V(Fingers[f].At.X * .8f, .0135f, -.055f), p[0] + V(0, r * 1.05f, .004f));
        }
        if (!young) c.Line(-.0013f, .0028f, V(-.030f, -.014f, -.072f), V(-.012f, -.0165f, -.062f), V(.004f, -.0160f, -.038f), V(.004f, -.0160f, -.012f)); c.Line(-.0012f, .0025f, V(-.030f, -.014f, -.074f), V(-.004f, -.0155f, -.068f), V(.034f, -.016f, -.050f)); c.Line(-.0012f, .0025f, V(-.014f, -.014f, -.090f), V(.008f, -.0155f, -.078f), V(.040f, -.013f, -.070f)); for (int j = 0; j < 3; j++) c.Line(-.0010f, .0020f, V(-.022f, -.012f, .002f + j * .006f), V(0, -.0185f, -.001f + j * .006f), V(.022f, -.012f, .002f + j * .006f));
        // Between two fingers there is a web: seen from the palm a finger begins half way along its first bone, and from the back a little earlier.
        for (int f = 1; f < 4; f++)
        {
            Vector3 a = (_p[f][0] + _p[f + 1][0]) / 2, w = Vector3.Normalize(_way[f][0] + _way[f + 1][0]), u = Vector3.Normalize(_up[f][0] + _up[f + 1][0]); float apart = Vector3.Distance(_p[f][0] + _way[f][0] * .02f, _p[f + 1][0] + _way[f + 1][0] * .02f);
            c.Cone(a - w * .012f - u * .0030f, a + w * (apart > .024f ? .010f : .0155f) - u * .0046f, .0074f, .0044f, .0065f);
        }
        if (young) { c.Skin(.0004f, p => (Cloud(p * 90, 2) - .5f) * .0002f); return c; }
        // Veins stand out over the back.
        c.Line(.0024f, .0042f, V(.012f, .0175f, .050f), V(.006f, .0170f, -.004f), V(.012f, .0145f, -.034f), V(.004f, .0135f, -.066f)); c.Line(.0021f, .0038f, V(.007f, .0165f, -.022f), V(-.010f, .0145f, -.044f), V(-.019f, .0125f, -.076f)); c.Line(.0019f, .0036f, V(.012f, .0145f, -.034f), V(.024f, .0125f, -.052f), V(.026f, .0100f, -.072f)); c.Line(.0017f, .0034f, V(-.004f, .0165f, .045f), V(-.010f, .0165f, .010f), V(-.004f, .0160f, -.014f), V(.007f, .0165f, -.022f));
        c.Skin(.0010f, p => (Cloud(p * 120, 3) - .5f) * .0005f - .00016f * Smooth(.10f, 0, Abs(Noise(p * new Vector3(260, 260, 420)) - .5f)) * Smooth(-.004f, .008f, p.Y)); return c;
    }
    /// <summary>Where a place on this hand goes when the same hand takes the bends of another. The back of the hand stays, and the skin at a joint follows both of its bones.</summary>
    public Vector3 Carry(Vector3 p, Palm to)
    {
        static float Far(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; return Vector3.Distance(p, a + ab * Clamp01(Vector3.Dot(p - a, ab) / ab.LengthSquared())); }
        Span<float> near = stackalloc float[5]; float best = 1; for (int f = 0; f < 5; f++) { near[f] = Min(Far(p, _p[f][0], _p[f][1]), Min(Far(p, _p[f][1], _p[f][2]), Far(p, _p[f][2], _p[f][3]))) - Fingers[f].Thick; best = Min(best, near[f]); }
        var sum = Vector3.Zero; float all = 0; for (int f = 0; f < 5; f++)
        {
            float w = Exp((best - near[f]) / .0030f); if (w < .002f) continue; var at = p; for (int k = 0; k < 3; k++)
            {
                var along = k == 0 ? _way[f][0] : Vector3.Normalize(_way[f][k - 1] + _way[f][k]); float wide = Fingers[f].Thick * (k == 0 ? 1.3f : .8f), much = Smooth(-wide, wide, Vector3.Dot(p - _p[f][k], along)); if (much == 0) break;
                var d = p - _p[f][k]; Vector3 a = _way[f][k], b = _up[f][k], c = Vector3.Cross(a, b), A = to._way[f][k], B = to._up[f][k], C = Vector3.Cross(A, B); at = Vector3.Lerp(at, to._p[f][k] + A * Vector3.Dot(d, a) + B * Vector3.Dot(d, b) + C * Vector3.Dot(d, c), much);
            }
            sum += at * w; all += w;
        }
        return sum / all;
    }
    static Quaternion Look(Vector3 way, Vector3 up) => Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(Vector3.Zero, way, up));

    /// <summary>Over .5 it is a nail, below it is how red the skin is: knuckles, tips and the inside.</summary>
    public float Paint(Vector3 p, Vector3 n)
    {
        for (int f = 0; f < 5; f++) { var q = _p[f]; float r = Fingers[f].Thick; var way = _way[f][2]; var up = _up[f][2]; var d = p - (Vector3.Lerp(q[2], q[3], .66f) + up * r * .60f + way * r * .04f); float a = Vector3.Dot(d, way) / (r * .81f), b = Vector3.Dot(d, Vector3.Cross(way, up)) / (r * .64f), h = Vector3.Dot(d, up); if (a * a + b * b < 1 && Abs(h) < .0035f && Vector3.Dot(n, up) > .5f) return .60f + .40f * Smooth(-.9f, .95f, a); }
        float red = .35f * Smooth(.2f, -.6f, n.Y); for (int f = 0; f < 5; f++) { var q = _p[f]; red = Max(red, Max(Bell(Vector3.Distance(p, q[0]), .014f) * (n.Y > 0 ? 1 : .4f), Max(Bell(Vector3.Distance(p, q[1]), .010f), Max(Bell(Vector3.Distance(p, q[2]), .008f), Bell(Vector3.Distance(p, q[3]), .013f))))); } return .45f * red;
    }
}
