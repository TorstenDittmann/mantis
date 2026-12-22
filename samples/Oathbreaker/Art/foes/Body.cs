using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>What the sculptures share: trunks, bandages, straps, and how skin finds its bones.</summary>
static class Body
{
    /// <summary>A trunk or a limb given by its half width, its front and its back at every height.</summary>
    public static Shape Trunk(float low, float high, Func<float, float> half, Func<float, float> front, Func<float, float> back, Func<float, float> middle, float square = 2, float cap = .03f)
    {
        var center = new Vector3(0, (low + high) / 2, 0); return new Free(center, (high - low) / 2 + .22f, p =>
        {
            float y = Math.Clamp(p.Y, low, high), z = p.Z - middle(y), a = half(y), b = z > 0 ? front(y) : back(y), q = Pow(Pow(Abs(p.X) / a, square) + Pow(Abs(z) / b, square), 1 / square), d = (q - 1) * Min(a, b) * Mix(1, Max(a, b) / Min(a, b), Clamp01(q - 1) * .5f), over = Abs(p.Y - y);
            if (over <= 0) return d; d += cap; return d > 0 ? Sqrt(d * d + over * over) - cap : Max(d, over) - cap;
        });
    }

    /// <summary>The bones of a body as lines, for skin that finds its own weights.</summary>
    public static Marrow[] Marrow((string Name, int Parent, Vector3 At)[] j, float thin = 1)
    {
        Vector3 P(string n) => j.First(x => x.Name == n).At; var list = new List<Marrow>();
        void Line(string bone, Vector3 a, Vector3 b, float r) => list.Add(new(bone, a, b, r * thin));
        Line("hips", P("hips") + V(0, -.05f, 0), P("spine"), .11f); Line("hips", V(.07f, .93f, 0), V(-.07f, .93f, 0), .08f); Line("spine", P("spine"), P("belly"), .095f); Line("belly", P("belly"), P("chest"), .11f); Line("chest", P("chest"), V(0, 1.47f, -.01f), .125f);
        Line("neck", V(0, 1.53f, -.01f), P("head"), .045f); Line("head", P("head") + V(0, .03f, 0), P("head") + V(0, .16f, .01f), .075f);
        foreach (string k in (string[])["L", "R"])
        {
            float s = k == "L" ? 1 : -1; Vector3 arm = P("arm." + k), fore = P("forearm." + k), hand = P("hand." + k); Line("clavicle." + k, V(.05f * s, 1.49f, 0), arm + V(-.045f * s, 0, 0), .045f); Line("arm." + k, arm, fore, .042f); Line("forearm." + k, fore, hand, .034f);
            if (j.Any(x => x.Name == "fingers." + k))
            {
                Vector3 f = P("fingers." + k), t = P("tips." + k), u = P("thumb." + k); Line("hand." + k, hand, f, .026f); Line("hand." + k, hand, f + V(0, .02f, .022f), .018f); Line("hand." + k, hand, f + V(0, .02f, -.022f), .018f);
                foreach (float z in (float[])[.030f, .010f, -.010f, -.030f]) { Line("fingers." + k, f + V(0, 0, z), t + V(0, 0, z), .010f); Line("tips." + k, t + V(0, 0, z), t + V(-.02f * s, -.14f, z), .009f); } Line("thumb." + k, u, u + V(-.012f * s, -.06f, .035f), .012f);
            }
            else Line("hand." + k, hand, hand + V(0, -.16f, 0), .03f);
            Line("thigh." + k, P("thigh." + k), P("shin." + k), .062f); Line("shin." + k, P("shin." + k), P("foot." + k), .045f); Line("foot." + k, P("foot." + k), P("foot." + k) + V(0, -.05f, .08f), .035f); Line("foot." + k, P("foot." + k), P("foot." + k) + V(0, -.06f, -.03f), .035f); Line("toe." + k, P("toe." + k) + V(0, -.005f, .015f), P("toe." + k) + V(0, -.01f, .10f), .025f);
        }
        if (j.Any(x => x.Name == "jaw")) foreach (int s in (int[])[-1, 1]) list.Add(new("jaw", V(.045f * s, 1.645f, .035f), V(0, 1.612f, .075f), .016f));
        return [.. list];
    }

    /// <summary>Walk from outside toward a point until the surface is near.</summary>
    public static Vector3 Land(Func<Vector3, float> shape, Vector3 center, Vector3 outward, float far, float room)
    {
        float r = far; for (int i = 0; i < 48; i++) { float d = shape(center + outward * r) - room; if (d < .0002f) break; r -= d * .85f; if (r <= .001f) { r = .001f; break; } } return center + outward * r;
    }

    /// <summary>A strip of linen wound around a limb. It lies on what is below it and each turn covers the edge of the one before.</summary>
    public static Hide Wound(Func<Vector3, float> shape, Vector3 from, Vector3 to, float turns, float width, float thick, int seed, float far = .16f, float ragged = .25f, int per = 26, float start = 0, float over = .0022f, Func<float, float, float>? keep = null)
    {
        var axis = Vector3.Normalize(to - from); var x = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Z) < .9f ? Vector3.UnitZ : Vector3.UnitX)); var y = Vector3.Cross(axis, x); float length = Vector3.Distance(from, to);
        int columns = (int)(turns * per); return Sheet.Cut(columns, 5, (u, v) =>
        {
            float a = start + u * turns * Tau, wave = (Cloud(new Vector3(u * turns * 1.3f, seed * 7.7f, .5f), 3) - .5f) * width * .7f, w = width * (.82f + .36f * Noise(new(u * turns * 2.1f, seed * 3.1f, 1)));
            float h = Mix(0, length, u) + (v - .5f) * w + wave; var dir = x * Cos(a) + y * Sin(a); float fold = .0016f * Sin(v * 9 + 5 * Noise(new(u * turns * 3, v * 2, seed)) * 3);
            return Land(shape, from + axis * h, dir, far, thick * .5f + over * (.4f + v) + fold * .6f);
        }, thick, (u, v) => { float edge = Min(v, 1 - v), end = Min(u, 1 - u) * turns * 12; float k = Min(edge + .02f, end) - ragged * .16f * Pow(Noise(new(u * turns * 21, v * 2, seed * 5.3f)), 3); if (keep != null) k = Min(k, keep(u, v)); return k; });
    }

    /// <summary>How far a torn hem reaches up: long rips that follow the weave, small bites, loose threads.</summary>
    public static float Torn(float across, float seed, float rip, float every)
    {
        float x = across / every + seed * 13.7f; float cell = Floor(x), t = x - cell, deep = Hash((int)cell, (int)(seed * 97), 3), where = .25f + .5f * Hash((int)cell, (int)(seed * 31), 9), w = .10f + .22f * Hash((int)cell, 5, (int)(seed * 7));
        float slit = rip * Pow(deep, 1.6f) * Max(0, 1 - Abs(t - where) / w); return slit + rip * .22f * Cloud(new Vector3(across * 9, seed * 5, 0), 3) + rip * .06f * Noise(new(across * 160, seed, 2));
    }
}
