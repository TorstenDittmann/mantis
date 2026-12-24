using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>A nickel-plated torch of 1930 with a ribbed barrel for three cells. Its middle is where the hand holds it, and it shines along -Z.</summary>
static class Torch
{
    public static void Fire(string folder)
    {
        var kiln = new Kiln("torch", [("torch", -1, default)], [new("torch", default, V(0, 0, -.1f), .02f)]);
        var body = Curve((-.115f, .0385f), (-.1145f, .0400f), (-.108f, .0400f), (-.106f, .0375f), (-.098f, .0370f), (-.070f, .0225f), (-.062f, .0190f), (-.058f, .0190f), (-.056f, .0180f), (.080f, .0180f), (.081f, .0195f), (.098f, .0195f), (.101f, .0170f), (.102f, .0100f));
        float Rib(float z, float a) => z > -.050f && z < .074f ? .0009f * Abs(Cos(a * 11)) : z > .083f && z < .096f || z > -.1135f && z < -.1085f ? .0006f * Cos(a * 40) : 0;
        kiln.Add("body", "metal", Sheet.Loft(132, 150, (u, v) => { float t = v < .22f ? v / .22f * .06f : v > .8f ? .90f + (v - .8f) / .2f * .10f : .06f + (v - .22f) / .58f * .84f, z = Mix(-.115f, .102f, t), a = u * Tau, r = body(z) + Rib(z, a); return V(Cos(a) * r, Sin(a) * r, z); }, .75f, true), ["torch"], paint: (p, n) => .3f);
        // The bowl of the mirror, the bulb and the glass.
        kiln.Add("bowl", "mirror", Sheet.Loft(48, 16, (u, v) => { float a = -u * Tau, r = Mix(.0375f, .004f, v); return V(Cos(a) * r, Sin(a) * r, -.1140f + .036f * (1 - r * r / (.0375f * .0375f))); }, .2f, true, true), ["torch"]);
        kiln.Add("bulb", "bulb", Sheet.Loft(20, 12, (u, v) => { float a = u * Tau, t = v * PI; return V(Cos(a) * Sin(t) * .0048f, Sin(a) * Sin(t) * .0048f, -.0910f - Cos(t) * .0070f); }, .2f), ["torch"]);
        kiln.Add("glass", "glass", Sheet.Loft(48, 6, (u, v) => { float a = u * Tau, r = Mix(.0372f, .0001f, 1 - v); return V(Cos(a) * r, Sin(a) * r, -.1128f - .0016f * (1 - r * r / (.0372f * .0372f))); }, .2f, true, true), ["torch"]);
        // The switch on top: a plate, a slide and a red button.
        var plate = new Clay(); plate.Add(new Slab(V(0, .0185f, -.018f), V(.0062f, .0022f, .021f), .0018f), 0); kiln.Clay("plate", "metal", plate, .0008f, 900, ["torch"], paint: (p, n) => .3f);
        var slide = new Clay(); slide.Add(new Slab(V(0, .0218f, -.026f), V(.0042f, .0020f, .0068f), .0014f), 0); for (int i = 0; i < 4; i++) slide.Line(-.0009f, .0011f, V(-.006f, .0240f, -.031f + i * .0033f), V(.006f, .0240f, -.031f + i * .0033f)); kiln.Clay("slide", "metal", slide, .0005f, 1200, ["torch"], paint: (p, n) => .9f);
        // The ring at the end to hang it from a belt.
        var ring = new Vector4[17]; for (int i = 0; i < 17; i++) { float a = i / 16f * Tau; ring[i] = new(V(Sin(a) * .0100f, .004f, .1105f - Cos(a) * .0100f), .0013f); } kiln.Add("ring", "metal", Sheet.Rope(ring, 10, 3), ["torch"], paint: (p, n) => .3f);
        kiln.Fire(folder);
    }
}
