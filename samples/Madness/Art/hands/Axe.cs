using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>The steel of an ice axe of 1930: a forged pick with teeth, an adze, two straps with rivets, and the ferrule with its spike. The shaft lies along Y and the hand holds it at the origin; the pick looks along -Z.</summary>
static class Axe
{
    public const float Top = .430f, Low = -.250f;
    public static void Fire(string folder)
    {
        var kiln = new Kiln("axe", [("axe", -1, default)], [new("axe", default, V(0, .3f, 0), .02f)]); string[] on = ["axe"];
        // The pick bends down like a beak, thin at its lower side, with teeth in the outer half.
        float Pick(Vector3 p)
        {
            float t = Clamp01(-p.Z / .190f), mid = Top + .004f - 1.15f * t * t * .036f, high = Mix(.0150f, .0032f, Pow(t, 1.25f)), y = p.Y - mid; float tooth = t is > .52f and < .95f ? .0026f * (.5f + .5f * Cos((t - .52f) * 58)) : 0, down = -high + tooth;
            float thick = Mix(.0062f, .0022f, t) * Mix(.45f, 1, Smooth(-high, high * .2f, y)); float dy = MathF.Max(down - y, y - high), dx = Abs(p.X) - thick, dz = MathF.Max(-p.Z - .190f, p.Z - .004f); return MathF.Max(MathF.Max(dy, dx), dz) * .72f;
        }
        // The adze is broad and thin, a little hollow, and ground to an edge.
        float Adze(Vector3 p)
        {
            float t = Clamp01(p.Z / .098f), mid = Top + .006f - .026f * t * t + .10f * p.X * p.X / .06f, wide = Mix(.0085f, .0310f, Smooth(.05f, 1, t)), thick = Mix(.0085f, .0009f, Pow(t, .6f)); return MathF.Max(MathF.Max(Abs(p.Y - mid) - thick, Abs(p.X) - wide), MathF.Max(p.Z - .098f - .010f * (1 - p.X * p.X / .001f), -p.Z - .004f)) * .72f;
        }
        var head = new Clay(); head.Add(new Slab(V(0, Top, 0), V(.0135f, .0175f, .0215f), .006f), 0); head.Add(new Free(V(0, Top - .015f, -.095f), .115f, Pick), .006f); head.Add(new Free(V(0, Top, .05f), .075f, Adze), .006f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1]) { head.Add(new Slab(V(s * .0128f, Top - .070f, 0), V(.0016f, .066f, .0075f), .0012f), .003f); foreach (float y in (ReadOnlySpan<float>)[-.045f, -.085f, -.122f]) head.Add(new Egg(V(s * .0144f, Top + y, 0), V(.0018f, .0042f, .0042f)), .0006f); }
        // Hammer marks, and the stamp of the smith.
        head.Skin(.0006f, p => -.0003f * Smooth(.40f, .75f, Noise(p * 70)) - .0004f * Smooth(.0018f, .0008f, Abs(Vector2.Distance(new(p.Z + .034f, p.Y - Top - .002f), default) - .0055f)) * Smooth(.002f, .004f, Abs(p.X)));
        kiln.Clay("head", "metal", head, .0006f, 26000, on, paint: (p, n) => Clamp01(.25f + Smooth(-.10f, -.19f, p.Z) + Smooth(.06f, .098f, p.Z)));
        var foot = new Clay(); foot.Add(new Egg(V(0, Low + .030f, 0), V(.0135f, .040f, .0168f)), 0); foot.Cut(new Slab(V(0, Low + .092f, 0), V(.03f, .030f, .03f), .001f), .001f); foot.Cone(V(0, Low + .008f, 0), V(0, Low - .052f, 0), .0066f, .0012f, .004f); kiln.Clay("foot", "metal", foot, .0010f, 2200, on, paint: (p, n) => Smooth(Low, Low - .04f, p.Y));
        // Ash, oval in the hand, a little thicker at both ends.
        var thick = Curve((Low + .055f, .0126f), (Low + .12f, .0122f), (0, .0113f), (.25f, .0112f), (Top - .06f, .0122f), (Top - .01f, .0118f)); kiln.Add("shaft", "wood", Sheet.Loft(36, 60, (u, v) => { float a = u * Tau, y = Mix(Low + .055f, Top - .012f, v), r = thick(y); return V(Cos(a) * r, y, -Sin(a) * r * 1.34f); }, .5f), on, paint: (p, n) => .3f + .6f * Smooth(.16f, .03f, Abs(p.Y)));
        kiln.Fire(folder);
    }
}
