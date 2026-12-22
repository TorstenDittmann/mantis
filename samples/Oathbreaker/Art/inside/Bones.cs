using System.Numerics;
using static System.MathF;
using static Shape;

/// <summary>What is left of the dead. Lengths are those of real bones, in metres.</summary>
static class Bones
{
    static float Bow(Vector3 p, Vector3 a, Vector3 b, Vector3 c, float ra, float rb, int n = 8) { float d = 99; var last = a; for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; var at = a * (u * u) + b * (2 * u * t) + c * (t * t); d = Min(d, Capsule(p, last, at, ra + (rb - ra) * (i - 1f) / n, ra + (rb - ra) * t)); last = at; } return d; }

    /// <summary>A skull that looks along +Z, with its middle at the origin.</summary>
    public static float Skull(Vector3 p, bool jaw = true)
    {
        float far = p.Length(); if (far > .24f) return far - .16f;
        var s = p with { X = Abs(p.X) }; float d = Ellipsoid(p - new Vector3(0, .022f, -.014f), new(.071f, .073f, .090f));
        d = Blend(d, Ellipsoid(p - new Vector3(0, -.032f, .040f), new(.047f, .046f, .046f)), .030f); d = Blend(d, Capsule(s, new(.010f, .002f, .074f), new(.046f, -.002f, .058f), .010f, .010f), .014f);
        d = Blend(d, Capsule(s, new(.028f, -.044f, .066f), new(.060f, -.034f, .030f), .0095f, .008f), .012f);
        d = Carve(d, Ellipsoid(s - new Vector3(.082f, -.014f, .028f), new(.022f, .036f, .032f)), .02f); d = Blend(d, Capsule(s, new(.060f, -.034f, .030f), new(0.0695f, -.030f, -.020f), .0062f, .0055f), .006f);
        d = Carve(d, Ellipsoid(s - new Vector3(.0290f, -.020f, .078f), new(.0190f, .0165f, .034f)), .008f);
        d = Carve(d, Min(Ellipsoid(p - new Vector3(0, -.053f, .086f), new(.0125f, .010f, .024f)), Ellipsoid(p - new Vector3(0, -.040f, .084f), new(.0065f, .014f, .020f))), .006f);
        // The upper jaw with its teeth.
        float a = Atan2(p.X, p.Z - .028f), arc = new Vector2(p.X, (p.Z - .028f) * .92f).Length() - .036f, tooth = Abs(Sin(a * 11)); float gum = Box(new Vector2(arc, p.Y + .076f), new(.0075f, .013f), .006f); if (p.Z > .024f) { d = Blend(d, gum, .008f); d = Min(d, Box(new Vector2(arc, p.Y + .091f), new(.0042f + .0012f * tooth, .0070f), .003f) + .0022f * (1 - tooth)); }
        if (jaw)
        {
            float j = Capsule(s, new(.057f, -.042f, -.004f), new(.050f, -.098f, .006f), .0085f, .0095f); j = Blend(j, Bow(s, new(.050f, -.098f, .006f), new(.045f, -.122f, .066f), new(0, -.126f, .074f), .0100f, .0125f), .012f);
            if (p.Z > .024f) j = Min(j, Box(new Vector2(arc + .001f, p.Y + .108f), new(.0040f + .0010f * tooth, .0075f), .003f) + .0022f * (1 - tooth)); d = Min(d, j);
        }
        return d;
    }

    /// <summary>A long bone from the origin along +X.</summary>
    public static float Long(Vector3 p, float length, float thick = .0125f)
    {
        if (p.X < -.12f || p.X > length + .12f || Abs(p.Y) + Abs(p.Z) > .20f) return Max(Max(-p.X, p.X - length), Max(Abs(p.Y), Abs(p.Z))) - .045f;
        float d = Bow(p, new(.02f, 0, 0), new(length * .5f, .016f, 0), new(length - .02f, 0, 0), thick, thick * 1.05f, 6); d = Blend(d, Capsule(p, new(.03f, 0, 0), new(.012f, .020f, .022f), thick * 1.1f, thick), .018f); d = Blend(d, Sphere(p, new(.006f, .012f, .036f), thick * 1.65f), .012f);
        float foot = Min(Ellipsoid(p - new Vector3(length - .012f, -.004f, .017f), new(.027f, .023f, .017f)), Ellipsoid(p - new Vector3(length - .012f, -.004f, -.017f), new(.027f, .022f, .017f))); return Blend(d, foot, .024f);
    }
    public static float Rib(Vector3 p, float size) => Bow(p * new Vector3(1, 1, 1), new(0, 0, 0), new(size * 1.25f, .02f, size * .15f), new(size * .75f, -.03f, size * 1.15f), .0062f, .0052f, 7);
    static float Pelvis(Vector3 p)
    {
        var s = p with { X = Abs(p.X) }; float wing = Max(Abs(Ellipsoid(s - new Vector3(.055f, 0, .02f), new(.085f, .060f, .085f))) - .006f, Max(-.02f - s.X + .03f, p.Y - .030f)); float d = Min(wing, Capsule(s, new(.03f, -.03f, -.05f), new(.075f, -.03f, -.035f), .014f, .017f)); return Min(d, Ellipsoid(p - new Vector3(0, -.03f, .03f), new(.040f, .022f, .055f)));
    }
    public static Vector3 Spin(Vector3 p, Vector3 turn) => Vector3.Transform(p, Quaternion.Conjugate(Quaternion.CreateFromYawPitchRoll(turn.X, turn.Y, turn.Z)));

    /// <summary>Someone who was laid down on their back long ago, the head toward -X. The ribs have sunk in and a hand has come loose.</summary>
    public static float Rest(Vector3 p, uint seed)
    {
        float R(int k) => Hash(k, 3, 1, seed) * 2 - 1; float d = 99; void Add(float x) => d = Min(d, x);
        Add(Skull(Spin(p - new Vector3(-.70f, .088f, .02f * R(1)), new(-PI / 2 + .35f * R(2), -PI / 2 + .30f, 0)), false)); Add(Capsule(p with { Z = Abs(p.Z - .02f * R(1)) }, new(-.655f, .030f, .035f), new(-.595f, .022f, 0), .010f, .011f));
        for (int k = 0; k < 17; k++) { float x = -.57f + k * .034f; Add(Ellipsoid(p - new Vector3(x, .024f, .012f * Sin(k * .55f + R(3)) + .006f * R(20 + k)), new(.0145f, .020f, .022f))); }
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 0; k < 9; k++) { float x = -.50f + k * .036f, wide = .085f + .055f * Sin((k + 1) * .30f); var q = p - new Vector3(x + .01f * R(40 + k + side * 10), .03f, 0); q.Z *= side; float fall = .055f + .030f * R(60 + k * 2 + side); Add(Bow(q, new(0, 0, .012f), new(.02f, fall * 1.7f, wide * 1.25f), new(.05f + .02f * R(80 + k), fall, wide * .30f), .0058f, .0050f, 7)); }
            Add(Ellipsoid(p - new Vector3(-.50f, .020f, side * .115f), new(.065f, .009f, .045f))); Add(Capsule(p, new(-.555f, .045f, side * .03f), new(-.575f, .050f, side * .150f), .0065f, .0065f));
            Add(Long(Spin(p - new Vector3(-.55f, .022f, side * (.170f + .012f * R(5))), new(side * .06f + .08f * R(6 + side), 0, 0)), .30f, .0098f)); var elbow = new Vector3(-.24f, .020f, side * .185f); Add(Capsule(p, elbow, new(.0f, .055f, side * (.07f + .03f * R(8 + side))), .0080f, .0062f)); Add(Capsule(p, elbow + new Vector3(.01f, 0, side * .018f), new(.005f, .052f, side * (.095f + .03f * R(8 + side))), .0062f, .0068f));
            for (int k = 0; k < 9; k++) Add(Capsule(p, new(.02f + .018f * k % .07f, .045f - .01f * (k % 3), side * (.045f + .012f * k % .05f)), new(.045f + .018f * k % .08f, .040f - .008f * (k % 4), side * (.030f + .017f * k % .06f)), .0045f, .0036f));
            Add(Long(Spin(p - new Vector3(.035f, .024f, side * .085f), new(-side * .05f + .05f * R(12 + side), 0, 0)), .42f)); Add(Long(Spin(p - new Vector3(.475f, .022f, side * (.105f + .02f * R(14 + side))), new(side * .04f, 0, 0)), .33f, .0105f)); Add(Capsule(p, new(.48f, .020f, side * .135f), new(.80f, .018f, side * .125f), .0055f, .0055f));
            for (int k = 0; k < 7; k++) Add(Capsule(p, new(.82f, .020f + .008f * (k % 2), side * (.09f + .012f * k)), new(.87f + .01f * (k % 3), .035f + .02f * R(30 + k), side * (.085f + .016f * k)), .0085f, .0050f));
        }
        Add(Pelvis(Spin(p - new Vector3(.035f, .055f, 0), new(PI / 2, 0, 0)))); return d;
    }

    /// <summary>Bones thrown on top of each other. Each entry of the list lies on a mound of the given height.</summary>
    public static Field Heap(int count, float reach, float tall, float deep, uint seed)
    {
        var all = new (Vector3 At, Vector3 Turn, int Kind, float Size)[count];
        for (int i = 0; i < count; i++)
        {
            float R(int k) => Hash(i, k, 5, seed); float r = Sqrt(R(1)), a = R(2) * Tau; var at = new Vector3(r * reach * Cos(a), 0, r * deep * Sin(a)); at.Y = Max(.025f, tall * (1 - r * r) * (.35f + .65f * R(3))); int kind = R(4) < .16f ? 0 : R(4) < .30f ? 1 : 2; if (kind == 0) at.Y += .055f;
            all[i] = (at, kind == 0 ? new(R(5) * Tau, (R(6) - .5f) * 1.6f - .2f, (R(7) - .5f) * 1.7f) : new(R(5) * Tau, 0, (R(6) - .5f) * (.25f + 1.6f * tall)), kind, .24f + .22f * R(8));
        }
        return p =>
        {
            float d = 99; foreach (var (at, turn, kind, size) in all)
            {
                float far = Vector3.Distance(p, at) - (kind == 0 ? .15f : size * .56f + .03f); if (far > .10f) { d = Min(d, far); continue; } var q = Spin(p - at, turn);
                d = Min(d, kind == 0 ? Skull(q, false) : kind == 1 ? Rib(q + new Vector3(size * .3f, 0, size * .3f), size * .62f) : Long(q + new Vector3(size / 2, 0, 0), size, .0095f + .006f * (size - .24f) / .22f));
            }
            return d;
        };
    }

    /// <summary>
    /// The ossuary: the ends of thigh bones stacked like firewood, rows of skulls between them, and one cross of skulls. X runs along the wall,
    /// the face lies near zero and looks along +Z.
    /// </summary>
    public static Field Stack(float half, float tall, uint seed)
    {
        const float skull = .158f, end = .056f; float[] rows = [.62f, 1.36f, 2.10f];
        return p =>
        {
            float box = Max(Abs(p.X) - half, Max(-p.Y, p.Y - tall)); if (box > .08f || p.Z > .16f) return Max(box, p.Z - .10f); if (p.Z < -.15f) return Max(box, Max(p.Z + .095f, -.24f - p.Z));
            float d = 99; bool Cross(float x, float y) => Abs(x) < .09f && y is > .80f and < 2.0f || Abs(x) < .40f && Abs(y - 1.73f) < .09f; int line = -1; for (int i = 0; i < 3; i++) if (Abs(p.Y - rows[i]) < Abs(p.Y - rows[Math.Max(line, 0)]) || line < 0) line = i;
            // Skulls: three shelves and the cross.
            void Head(float cx, float cy, int id) { float R(int k) => Hash(id, k, 9, seed) - .5f; var q = p - new Vector3(cx + .012f * R(1), cy + .010f * R(2), -.045f + .025f * R(3)); if (q.LengthSquared() > .05f) return; d = Min(d, Skull(Spin(q, new(.35f * R(4), .20f * R(5) + .06f, .28f * R(6))), false)); }
            for (int i = -1; i <= 1; i++) { float k = Round(p.X / skull) + i, x = k * skull; if (Abs(x) < half) Head(x, rows[line], (int)k + line * 100); }
            for (int i = -1; i <= 1; i++) { float y = 1.73f + (Round((p.Y - 1.73f) / skull) + i) * skull; if (Cross(0, y)) Head(0, y, 500 + (int)Round(y * 9)); float x = (Round(p.X / skull) + i) * skull; if (Cross(x, 1.73f)) Head(x, 1.73f, 600 + (int)Round(x * 9)); }
            // Ends of long bones fill the rest.
            int r0 = (int)Floor(p.Y / (end * .87f)); for (int j = r0 - 1; j <= r0 + 2; j++) { float shift = (j & 1) * .5f; int c0 = (int)Floor(p.X / end - shift); for (int i = c0 - 1; i <= c0 + 2; i++)
            {
                float R(int k) => Hash(i, j, k, seed) - .5f; float x = (i + shift + .30f * R(1)) * end, y = (j + .25f * R(2)) * end * .87f; bool taken = Cross(x, y); foreach (float row in rows) taken |= Abs(y - row) < .082f; if (taken || Abs(x) > half - .015f) continue;
                float z = -.030f + .050f * R(3), a = R(4) * 2.4f; var q = p - new Vector3(x, y, z); var (sin, cos) = SinCos(a); var t = new Vector3(q.X * cos + q.Y * sin, q.Y * cos - q.X * sin, q.Z); bool knob = R(5) > .12f;
                d = Min(d, knob ? Blend(Ellipsoid(t - new Vector3(.0125f, 0, 0), new(.0155f, .0195f, .024f)), Ellipsoid(t + new Vector3(.0125f, 0, 0), new(.0155f, .0195f, .024f)), .010f) : Sphere(t, default, .022f)); d = Min(d, Capsule(t, new(0, 0, -.01f), new(0, 0, -.10f), .013f, .013f));
            } }
            // Dark filling behind them.
            return Max(Min(d, p.Z + .095f), box);
        };
    }
}
