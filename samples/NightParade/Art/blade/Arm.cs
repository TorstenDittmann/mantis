using System.Numerics;
using static System.MathF;
using static Forms;
using static Hand;

/// <summary>What the hunter wears on the arm. Everything that lies on something else is made from the shape below it, so nothing floats and nothing cuts in.</summary>
static class Arm
{
    static readonly Clay _hand = Bare(), _sleeve = Sleeve();
    static readonly string[] Lower = ["upper", "fore", "twist"], Wristed = ["fore", "twist", "hand"];

    public static void Fire(string folder)
    {
        var kiln = new Kiln("arm", Joints(), Bones()); kiln.Sometimes.UnionWith(["splints", "plate", "beads"]);
        kiln.Clay("skin", "skin", _hand, .0011f, 6500, All, .011f, care: p => p.Z < Wrist - .06f ? 2 : 1, paint: Nails, dark: Between);
        kiln.Clay("sleeve", "cloth", _sleeve, .0018f, 3600, ["upper", "fore", "twist", "hand"], .06f, paint: (_, _) => .2f);
        kiln.Clay("wrap", "cloth", Wrap(), .0011f, 2600, ["twist", "hand"], .013f, paint: (_, _) => .95f); kiln.Clay("palm", "cloth", Strip(), .0011f, 1600, ["hand"], paint: (_, _) => .95f);
        // The iron of the left arm, and the beads of the right one.
        kiln.Clay("splints", "iron", Splints(), .0010f, 2600, ["fore", "twist"], .05f, paint: (_, _) => .2f);
        kiln.Clay("plate", "iron", Plate(), .0008f, 1800, ["hand"], paint: (_, _) => .8f);
        kiln.Add("beads", "beads", Beads(), ["twist"]);
        kiln.Add("cords", "cord", Cords(), Wristed, .045f);
        kiln.Fire(folder);
    }

    // ---- hemp

    static Clay Limb(float more = 0)
    {
        // Full below the elbow and thin at the wrist, much more than an arm is.
        var c = new Clay();
        c.Add(new Tube([new(V(0, -.004f, .02f), .0600f + more), new(V(0, -.003f, -.10f), .0570f + more), new(V(0, -.002f, -.20f), .0535f + more), new(V(0, -.002f, Elbow), .0545f + more), new(V(0, -.003f, -.335f), .0590f + more), new(V(0, -.002f, -.385f), .0560f + more), new(V(0, 0, -.44f), .0430f + more), new(V(0, 0, -.49f), .0335f + more), new(V(0, 0, -.545f), .0315f + more)], 6, Vector3.UnitY, .87f), 0);
        return c;
    }
    // A few large folds that run around the arm at a slant, sharp on their backs, deepest in the elbow and above the cord.
    static float Fold(Vector3 p)
    {
        float turn = Atan2(p.X, p.Y), z = p.Z, bent = Bell(z - Elbow, .06f), tie = Bell(z + .455f, .030f), run = z * 26 + .55f * Sin(turn + 1.1f) + .30f * Sin(turn * 2 + 4) + .35f * Noise(p * 9), f = run - Floor(run); float ridge = f < .30f ? f / .30f : 1 - (f - .30f) / .70f;
        return (ridge - .45f) * .0085f * (.30f + .9f * bent + .7f * tie) * (.75f + .25f * Sin(turn - 2)) * Smooth(-.512f, -.480f, z);
    }
    static Clay Sleeve()
    {
        var c = Limb(); c.Cut(new Slab(V(0, 0, -.640f), V(.2f, .2f, .100f), .001f), .003f); c.Cut(new Tube([new(V(0, 0, -.51f), .0275f), new(V(0, 0, -.60f), .0285f)], 1, Vector3.UnitY, .84f), .002f);
        c.Raise(Ring(.0340f, -.487f), -.0030f, .0090f); c.Skin(.009f, Fold); return c;
    }
    static Free Ring(float radius, float z, float flat = .87f) => new(V(0, 0, z), radius + .02f, p => { float r = Sqrt(p.X * p.X + p.Y * p.Y / (flat * flat)) - radius, d = p.Z - z; return Sqrt(r * r * .02f + d * d); });

    /// <summary>A layer on top of another shape, cut to an outline: how far outside of it a point is, measured along the surface.</summary>
    static Clay Layer(Clay below, float from, float to, Vector3 center, float radius, Func<Vector3, float> outline, float round = .0012f, Func<Vector3, float>? swell = null)
    {
        var c = new Clay(); c.Add(new Free(center, radius, p => { float d = below.At(p), top = to + (swell?.Invoke(p) ?? 0), a = Max(d - top, from - d) + round, b = outline(p) + round; return Min(Max(a, b), 0) + Sqrt(Max(a, 0) * Max(a, 0) + Max(b, 0) * Max(b, 0)) - round; }), 0); return c;
    }

    /// <summary>A broad strip of pale linen, wound around the wrist: three turns, each lying on the one before it like the steps of a stair.</summary>
    static Clay Wrap() => Layer(_hand, .0004f, .0034f, W + V(0, 0, .010f), .06f, p => Max(p.Z - (Wrist + .0400f), Wrist - .0120f - p.Z), .0014f, p => .0032f * Step((p.Z - Wrist) / .0175f + Atan2(p.X, p.Y) / Tau * .5f + 20.3f));
    static float Step(float x) { x -= Floor(x); return x < .85f ? x / .85f : 1 - (x - .85f) / .15f; }
    /// <summary>And twice around the palm, between the thumb and the knuckles.</summary>
    static Clay Strip() => Layer(_hand, .0004f, .0026f, W + V(.004f, 0, -.074f), .07f, p => { float lean = p.X * .16f; return Max(Max(p.Z + lean - (Wrist - .0560f), Wrist - .0880f - p.Z - lean), -p.X - .0475f); }, .0012f, p => .0024f * Step((p.Z + p.X * .16f - Wrist) / .0165f + .9f + 20));

    // ---- iron

    static readonly Clay _plain = Limb();
    static readonly Clay _backed = new Clay().Add(new Free(W, .2f, p => Min(_sleeve.At(p), _hand.At(p) - .0050f)), 0);
    static float Angle(Vector3 p) => Atan2(p.X, p.Y / .87f);
    static Clay Splints()
    {
        // Three broad ones, the middle one longest, each with a ridge along it.
        var c = new Clay(); const float From = -.350f, To = -.474f;
        for (int i = -1; i <= 1; i++)
        {
            float a = i * .74f, z0 = From - .012f * Abs(i), z1 = To + .012f * Abs(i); float Across(Vector3 p) { float t = (p.Z - From) / (To - From); return Abs(Angle(p) - a) * Mix(.0580f, .0370f, t) - Mix(.0190f, .0118f, t); }
            float Out(Vector3 p) { float x = Across(p), y = Max(p.Z - z0, z1 - p.Z); float k = .0060f, u = Max(x + k, 0), v = Max(y + k, 0); return Min(Max(x, y), 0) + Sqrt(u * u + v * v) - k; }
            c.Add(new Joined(Layer(_plain, .0004f, .0052f, V(0, 0, -.41f), .12f, Out, .0010f, p => .0050f * Smooth(0, -.0170f, Across(p))), Matrix4x4.Identity), .0004f);
            foreach (float z in (float[])[z0 - .0125f, z1 + .0125f]) { float r = z > -.42f ? .056f : .038f; var p = On(_plain, V(Sin(a) * r, Cos(a) * r * .87f, z)); c.Add(new Egg(p + Normal(_plain, p) * .0098f, new(.0042f)), .0004f); }
        }
        // One broad strap of iron holds them together.
        c.Add(new Joined(Layer(_plain, .0004f, .0078f, V(0, 0, -.412f), .07f, p => Max(Abs(p.Z + .412f) - .0068f, (Abs(Angle(p)) - 1.30f) * .04f), .0014f), Matrix4x4.Identity), .0006f);
        return c;
    }
    static Clay Plate()
    {
        float Out(Vector3 p) { float z = Wrist - p.Z, x = Abs(p.X - .001f) - Mix(.0330f, .0370f, Clamp01((z - .01f) / .07f)), y = Max(z - .0850f - .0060f * Bell(p.X, .018f), .0120f - z), k = .012f, u = Max(x + k, 0), v = Max(y + k, 0); return Min(Max(x, y), 0) + Sqrt(u * u + v * v) - k; }
        // Domed, with a thick rim and a crescent moon hammered out of it.
        var c = Layer(_hand, .0046f, .0082f, W + V(0, .014f, -.05f), .085f, p => Max(Out(p), .005f - p.Y), .0014f, p => .0032f * Smooth(0, -.024f, Out(p))); c.Raise(new Free(W, .14f, p => Abs(Out(p) + .0030f)), .0022f, .0036f);
        c.Raise(new Free(W, .14f, p => { var q = new Vector2(p.X - .001f, Wrist - p.Z - .050f); return Max(0, Max(q.Length() - .0190f, .0165f - (q - new Vector2(.0085f, .0060f)).Length())); }), .0030f, .0022f);
        return c;
    }

    // ---- cords and beads

    public static Vector3 Normal(Clay c, Vector3 p) { const float e = .0008f; return Vector3.Normalize(V(c.At(p + V(e, 0, 0)) - c.At(p - V(e, 0, 0)), c.At(p + V(0, e, 0)) - c.At(p - V(0, e, 0)), c.At(p + V(0, 0, e)) - c.At(p - V(0, 0, e))) + V(0, 1e-9f, 0)); }
    public static Vector3 On(Clay c, Vector3 p) { for (int i = 0; i < 14; i++) { float d = c.At(p); if (Abs(d) < .00004f) break; p -= Normal(c, p) * (d * .8f); } return p; }
    /// <summary>A braided cord that lies on a shape.</summary>
    static Hide Cord(Clay on, IEnumerable<Vector3> path, float r, float lift = .55f, float twist = 0)
    {
        var p = path.Select(q => { var s = On(on, q); return new Vector4(s + Normal(on, s) * (r * lift), r); }).ToArray(); return Braid(p, r, 2);
    }
    static Hide Braid(Vector4[] p, float r, int smooth) { float long_ = 0; for (int i = 1; i < p.Length; i++) long_ += Vector3.Distance(p[i].AsVector3(), p[i - 1].AsVector3()); return Sheet.Rope(p, 6, smooth, (u, v) => .13f * Sin(u * Tau * 2 + v * long_ / r * 1.6f) * Sin(u * Tau * 2 - v * long_ / r * 1.6f)); }
    static IEnumerable<Vector3> Turns(float r, float z, float turns, float climb, float start) => Enumerable.Range(0, (int)(turns * 26) + 1).Select(i => { float t = i / 26f, a = start + t * Tau; return V(Sin(a) * r, Cos(a) * r * .87f, z + climb * t + .0010f * Sin(a * 1.7f)); });
    static Hide Cords()
    {
        // One thick cord, twice around where the arm is thinnest, with a bow on the side of the thumb. It is the red that one sees.
        const float R = .0037f; var parts = new List<Hide> { Cord(_backed, Turns(.0365f, -.4835f, 2, -.0072f, -1.9f), R) };
        var at = On(_backed, V(Sin(-1.0f) * .037f, Cos(-1.0f) * .037f * .87f, -.487f)); var n = Normal(_backed, at); var along = V(0, 0, 1); var side = Vector3.Normalize(Vector3.Cross(n, along)); Vector4 Q(float a, float b, float c, float r = 1) => new(at + side * a + along * b + n * (c + R * 1.6f), R * r);
        parts.Add(Braid([Q(-.007f, .003f, .002f, 1.6f), Q(0, -.005f, .006f, 2.0f), Q(.006f, .003f, .006f, 1.9f), Q(-.001f, .006f, .003f, 1.5f)], R, 4));
        // Two loops as wide as the wrist and two ends that hang between them.
        foreach (int s in (int[])[-1, 1])
        {
            parts.Add(Braid([Q(0, .003f * s, .005f), Q(-.004f, .018f * s, .0110f, 1.15f), Q(.004f, .034f * s, .0090f, 1.3f), Q(.017f, .037f * s, .0050f, 1.35f), Q(.022f, .024f * s, .0045f, 1.2f), Q(.010f, .006f * s, .0060f)], R, 5));
            parts.Add(Braid([Q(.004f, .001f * s, .005f), Q(.022f, .003f * s, .0080f), Q(.040f, .008f * s, .0040f, 1.05f), Q(.054f, .010f * s, .0015f, 1.2f), Q(.060f, .011f * s, .0010f, 2.0f), Q(.072f, .013f * s, 0, .5f)], R, 4));
        }
        return Sheet.Join([.. parts]);
    }
    static Hide Beads()
    {
        // Sandalwood, large and few, a little too long for the wrist, so it hangs toward the hand on the lower side.
        var parts = new List<Hide>(); const int N = 13; for (int i = 0; i < N; i++)
        {
            float a = i * Tau / N + .3f, low = .5f - .5f * Cos(a - 2.4f); var p = On(_backed, V(Sin(a) * .037f, Cos(a) * .032f, -.519f - .012f * low)); float r = i == 0 ? .0118f : .0086f + .0009f * (i % 3 - 1); p += Normal(_backed, p) * (r * .72f + .0016f * low);
            parts.Add(Sheet.Loft(9, 6, (u, v) => { float t = v * PI, k = Sin(t); return p + V(Sin(u * Tau) * k, Cos(u * Tau) * k, Cos(t) * .86f) * r; }, .2f, true, true));
        }
        return Sheet.Join([.. parts]);
    }
}
