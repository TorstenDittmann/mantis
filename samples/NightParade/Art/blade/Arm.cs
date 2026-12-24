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
        var kiln = new Kiln("arm", Joints(), Bones());
        kiln.Clay("skin", "skin", _hand, .0009f, 30000, All, .013f, care: p => p.Z < Wrist - .06f ? 2.5f : 1, paint: Nails);
        kiln.Clay("sleeve", "cloth", _sleeve, .0013f, 22000, ["upper", "fore", "twist", "hand"], .06f, paint: (_, _) => .2f);
        kiln.Clay("back", "cloth", Back(), .0008f, 12000, ["twist", "hand"], .016f, paint: (_, _) => .6f);
        kiln.Clay("wrap", "cloth", Wrap(), .0009f, 7000, ["twist", "hand"], .013f, paint: (_, _) => .12f);
        // The iron of the left arm, and the beads of the right one.
        kiln.Clay("splints", "iron", Splints(), .0007f, 15000, ["fore", "twist"], .05f, paint: (_, _) => .2f);
        kiln.Clay("plate", "iron", Plate(), .0006f, 9000, ["hand"], paint: (_, _) => .8f);
        kiln.Add("beads", "beads", Beads(), ["twist"]);
        kiln.Add("cords", "cord", Cords(), Wristed, .045f); kiln.Add("loop", "cord", Loop(), ["f20"]);
        kiln.Fire(folder);
    }

    // ---- hemp

    static Clay Limb(float more = 0)
    {
        var c = new Clay();
        c.Add(new Tube([new(V(0, -.004f, .02f), .0600f + more), new(V(0, -.003f, -.10f), .0580f + more), new(V(0, -.002f, -.20f), .0555f + more), new(V(0, -.002f, Elbow), .0530f + more), new(V(0, -.003f, -.335f), .0500f + more), new(V(0, -.002f, -.39f), .0455f + more), new(V(0, 0, -.45f), .0375f + more), new(V(0, 0, -.50f), .0325f + more), new(V(0, 0, -.545f), .0315f + more)], 6, Vector3.UnitY, .87f), 0);
        return c;
    }
    // Pulled tight by the lacing: small creases that run around, gather in the elbow and at the ties.
    static float Fold(Vector3 p)
    {
        float turn = Atan2(p.X, p.Y), z = p.Z, bent = Bell(z - Elbow, .05f), tie = Bell(z + .352f, .020f) + Bell(z + .505f, .018f); var on = V(Sin(turn), Cos(turn), 0); float under = .5f + .5f * Smooth(.5f, -.7f, on.Y);
        float Wave(float dense, float seed, float slant) { var q = V(on.X * .8f + seed, on.Y * .8f, z * dense + slant * Sin(turn + seed) + .8f * Noise(V(on.X + seed, on.Y, z * 14))); float x = 2 * Noise(q) - 1; return Exp(-x * x * 7); }
        return (Wave(38, 3, .5f) - .42f) * .0042f * (.18f + 1.2f * bent * under + .5f * tie) + (Wave(66, 11, -.6f) - .42f) * .0022f * (.25f + bent + .9f * tie) + (Noise(p * 18) - .5f) * .0035f;
    }
    static Clay Sleeve()
    {
        var c = Limb(); c.Cut(new Slab(V(0, 0, -.640f), V(.2f, .2f, .100f), .001f), .003f); c.Cut(new Tube([new(V(0, 0, -.51f), .0275f), new(V(0, 0, -.60f), .0285f)], 1, Vector3.UnitY, .84f), .002f);
        // Its hem is folded over once, and the ties pull it in.
        c.Raise(Ring(.0330f, -.5335f), .0016f, .0048f); c.Raise(Ring(.0480f, -.352f), -.0030f, .0100f); c.Raise(Ring(.0325f, -.505f), -.0014f, .0070f);
        // The slit under the arm, held shut by the lacing.
        c.Line(-.0030f, .0060f, V(.006f, -.0445f, -.37f), V(.006f, -.0395f, -.40f), V(.005f, -.0335f, -.44f), V(.004f, -.0290f, -.485f)); c.Line(.0014f, .0075f, V(.014f, -.0425f, -.37f), V(.0135f, -.0375f, -.40f), V(.012f, -.0315f, -.44f), V(.011f, -.0270f, -.485f)); c.Line(.0014f, .0075f, V(-.002f, -.0445f, -.37f), V(-.0015f, -.0395f, -.40f), V(-.002f, -.0335f, -.44f), V(-.003f, -.0290f, -.485f));
        c.Skin(.009f, Fold); return c;
    }
    static Free Ring(float radius, float z, float flat = .87f) => new(V(0, 0, z), radius + .02f, p => { float r = Sqrt(p.X * p.X + p.Y * p.Y / (flat * flat)) - radius, d = p.Z - z; return Sqrt(r * r * .02f + d * d); });

    /// <summary>A layer on top of another shape, cut to an outline: how far outside of it a point is, measured along the surface.</summary>
    static Clay Layer(Clay below, float from, float to, Vector3 center, float radius, Func<Vector3, float> outline, float round = .0012f, Func<Vector3, float>? swell = null)
    {
        var c = new Clay(); c.Add(new Free(center, radius, p => { float d = below.At(p), top = to + (swell?.Invoke(p) ?? 0), a = Max(d - top, from - d) + round, b = outline(p) + round; return Min(Max(a, b), 0) + Sqrt(Max(a, 0) * Max(a, 0) + Max(b, 0) * Max(b, 0)) - round; }), 0); return c;
    }

    // The flap over the back of the hand, a shield whose tip a loop holds on the middle finger.
    static float Shield(Vector3 p, float less = 0)
    {
        float z = Wrist - p.Z, x = p.X - .002f - .03f * Max(z, 0) * .3f, half = .0400f - .0030f * Smooth(.00f, .05f, z) - .0320f * Pow(Clamp01((z - .040f) / .058f), 2.1f) - less; return Max(Max(Abs(x) - half, z - .0985f + less), -z - .022f) * .82f;
    }
    /// <summary>A strip of hemp wound around the wrist three times, where the sleeve ends and the wrist bends.</summary>
    static Clay Wrap()
    {
        var c = Layer(_hand, .0006f, .0030f, W + V(0, 0, .002f), .05f, p => Max(p.Z - (Wrist + .0340f), Wrist - .0150f - p.Z), .0012f, p => .0011f * Abs(2 * (((p.Z - Wrist) / .0125f + Atan2(p.X, p.Y) / Tau + 20) % 1) - 1));
        c.Skin(.0016f, p => (Noise(V(p.X * 50, p.Y * 50, p.Z * 260)) - .5f) * .0012f); return c;
    }
    static Clay Back()
    {
        var both = new Clay(); both.Add(new Free(W, .16f, p => Melt(_hand.At(p), _sleeve.At(p) - .0006f, .012f)), 0);
        var c = Layer(both, .0010f, .0040f, W + V(0, .01f, -.035f), .085f, p => Max(Shield(p), (.0015f - p.Y + .10f * Max(0, Wrist - p.Z)) * .9f), .0014f);
        // A border that was turned over and sewn down.
        c.Raise(new Free(W, .2f, p => Abs(Shield(p) + .0050f)), -.0009f, .0016f); c.Skin(.0016f, p => (Noise(p * 60) - .5f) * .0010f + (Noise(V(p.X * 40, p.Y * 40, p.Z * 95)) - .5f) * .0012f); return c;
    }

    // ---- iron

    static readonly Clay _backed = new Clay().Add(new Free(W, .2f, p => Min(_sleeve.At(p), _hand.At(p) - .0040f)), 0);
    static float Angle(Vector3 p) => Atan2(p.X, p.Y / .87f);
    static Clay Splints()
    {
        var c = new Clay(); const float From = -.372f, To = -.489f;
        for (int i = -2; i <= 2; i++)
        {
            float a = i * .46f, z0 = From - .006f * Abs(i), z1 = To + .007f * Abs(i); float Across(Vector3 p) { float t = (p.Z - From) / (To - From), wide = Mix(.0074f, .0056f, t); return Abs(Angle(p) - a) * Mix(.0465f, .0335f, t) - wide; }
            float Out(Vector3 p) { float x = Across(p), y = Max(p.Z - z0, z1 - p.Z); float k = .0040f, u = Max(x + k, 0), v = Max(y + k, 0); return Min(Max(x, y), 0) + Sqrt(u * u + v * v) - k; }
            c.Add(new Joined(Layer(_sleeve, .0008f, .0030f, V(0, 0, -.43f), .10f, Out, .0008f, p => .0013f * Smooth(0, -.0050f, Across(p))), Matrix4x4.Identity), .0004f);
            foreach (float z in (float[])[z0 - .0065f, z1 + .0065f]) { float r = z > -.42f ? .0465f : .0340f; var p = On(_sleeve, V(Sin(a) * r, Cos(a) * r * .87f, z)); c.Add(new Egg(p + Normal(_sleeve, p) * .0040f, V(.0021f, .0021f, .0021f)), .0004f); }
        }
        // Two straps of iron hold the splints together.
        foreach (float z in (float[])[-.402f, -.458f]) c.Add(new Joined(Layer(_sleeve, .0004f, .0052f, V(0, 0, z), .06f, p => Max(Abs(p.Z - z) - .0036f, (Abs(Angle(p)) - 1.12f) * .04f), .0008f), Matrix4x4.Identity), .0005f);
        return c;
    }
    static Clay Plate()
    {
        float Out(Vector3 p) { float z = Wrist - p.Z, x = Abs(p.X - .001f) - Mix(.0265f, .0225f, Clamp01((z - .01f) / .06f)), y = Max(z - .0700f - .0040f * Bell(p.X, .014f), .0110f - z), k = .008f, u = Max(x + k, 0), v = Max(y + k, 0); return Min(Max(x, y), 0) + Sqrt(u * u + v * v) - k; }
        // Domed, with a rolled rim and a crescent moon hammered out of it.
        var c = Layer(_hand, .0036f, .0060f, W + V(0, .012f, -.04f), .07f, p => Max(Out(p), .004f - p.Y), .0010f, p => .0018f * Smooth(0, -.018f, Out(p))); c.Raise(new Free(W, .1f, p => Abs(Out(p) + .0016f)), .0011f, .0017f);
        c.Raise(new Free(W, .1f, p => { var q = new Vector2(p.X - .001f, Wrist - p.Z - .040f); return Max(0, Max(q.Length() - .0125f, .0108f - (q - new Vector2(.0048f, .0035f)).Length())); }), .0016f, .0018f);
        foreach (var (x, z) in ((float, float)[])[(-.0195f, .0175f), (.0215f, .0175f), (-.0165f, .0635f), (.0185f, .0635f)]) { var p = On(_hand, W + V(x, .02f, -z)); c.Add(new Egg(p + Normal(_hand, p) * .0062f, new(.0022f)), .0005f); }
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
    static Hide Braid(Vector4[] p, float r, int smooth) { float long_ = 0; for (int i = 1; i < p.Length; i++) long_ += Vector3.Distance(p[i].AsVector3(), p[i - 1].AsVector3()); return Sheet.Rope(p, 8, smooth, (u, v) => .13f * Sin(u * Tau * 2 + v * long_ / r * 1.6f) * Sin(u * Tau * 2 - v * long_ / r * 1.6f)); }
    static IEnumerable<Vector3> Turns(float r, float z, float turns, float climb, float start) => Enumerable.Range(0, (int)(turns * 26) + 1).Select(i => { float t = i / 26f, a = start + t * Tau; return V(Sin(a) * r, Cos(a) * r * .87f, z + climb * t + .0010f * Sin(a * 1.7f)); });
    static Hide Cords()
    {
        const float R = .0017f; var parts = new List<Hide>
        {
            // Three turns under the elbow, two at the wrist, both with a knot on the side of the thumb.
            Cord(_sleeve, Turns(.050f, -.3465f, 3, -.0037f, -1.9f), R), Cord(_backed, Turns(.0345f, -.5035f, 2, -.0036f, -1.9f), R * .92f),
        };
        // The lacing goes from side to side under the arm.
        for (int i = 0; i < 7; i++) { float z = -.374f - i * .0165f, r = Mix(.0445f, .030f, i / 6f), y = -r * .92f; foreach (int s in (int[])[-1, 1]) parts.Add(Cord(_sleeve, Enumerable.Range(0, 7).Select(k => V(.005f + s * (k / 6f - .5f) * .021f, y, z - k / 6f * .0165f)), R * .8f)); }
        foreach (var (z, r, big) in ((float, float, float)[])[(-.3520f, .049f, .80f), (-.5060f, .0335f, .66f)])
        {
            var on = z < -.5f ? _backed : _sleeve; var at = On(on, V(Sin(-1.55f) * r, Cos(-1.55f) * r * .87f, z)); var n = Normal(on, at); var along = V(0, 0, 1); var side = Vector3.Normalize(Vector3.Cross(n, along)); Vector3 P(float a, float b, float c) => at + side * a * big + along * b * big + n * (c * big + R);
            Vector4 Q(float a, float b, float c) => new(P(a, b, c), R * big);
            // A bow: the knot, two loops that hang and two ends.
            parts.Add(Braid([Q(-.004f, .002f, .001f), Q(-.002f, -.004f, .003f), Q(.003f, -.003f, .0035f), Q(.004f, .003f, .003f), Q(-.001f, .005f, .0025f), Q(-.004f, .001f, .001f)], R, 4));
            foreach (int s in (int[])[-1, 1]) { parts.Add(Braid([Q(0, 0, .002f), Q(.008f, .010f * s, .0042f), Q(.020f, .016f * s, .0028f), Q(.027f, .010f * s, .0015f), Q(.020f, .004f * s, .0022f), Q(.008f, .001f * s, .0035f), Q(0, 0, .002f)], R, 4)); parts.Add(Braid([Q(0, 0, .002f), Q(.010f, -.006f * s, .004f), Q(.022f, -.009f * s, .0022f), Q(.036f, (-.006f - .004f * s) * 1.2f, .0010f)], R, 4)); }
        }
        return Sheet.Join([.. parts]);
    }
    static Hide Loop()
    {
        var m = Finger(2); var way = Vector3.Normalize(m[1] - m[0]); var c = m[0] + way * .015f; const float r = .0105f; var ring = Enumerable.Range(0, 25).Select(i => { float a = i * Tau / 24; return c + V(Cos(a) * r, Sin(a) * r, 0) - way * (.006f * Max(0, Sin(a))); });
        return Cord(_hand, ring, .0013f);
    }
    static Hide Beads()
    {
        // Sandalwood, a little too long for the wrist, so it hangs toward the hand on the lower side.
        var parts = new List<Hide>(); const int N = 23; for (int i = 0; i < N; i++)
        {
            float a = i * Tau / N + .3f, low = .5f - .5f * Cos(a - 2.4f); var p = On(_backed, V(Sin(a) * .036f, Cos(a) * .031f, -.523f - .007f * low)); bool big = i is 0; float r = big ? .0066f : .0049f; p += Normal(_backed, p) * (r * .97f + .0012f * low);
            parts.Add(Sheet.Loft(14, 9, (u, v) => { float t = v * PI, k = Sin(t); return p + V(Sin(u * Tau) * k, Cos(u * Tau) * k, Cos(t) * .92f) * r; }, .2f, true, true));
        }
        return Sheet.Join([.. parts]);
    }
}
