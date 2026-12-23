using System.Numerics;
using static System.MathF;
using static Shape;

/// <summary>
/// The painted windows, as colors that let light through. Alpha is zero where a pane is missing. Every saint of the hall has lost the face:
/// whoever did it was thorough.
/// </summary>
static class Glass
{
    static readonly Vector3 Ruby = new(.52f, .012f, .018f), Blue = new(.022f, .060f, .40f), Gold = new(.80f, .43f, .055f), Green = new(.045f, .20f, .085f), Violet = new(.20f, .030f, .24f), Pale = new(.40f, .47f, .38f), White = new(.72f, .70f, .58f), Skin = new(.62f, .42f, .27f);
    static readonly Vector3 Lead = new(.004f, .004f, .005f);

    sealed class Ink { public Vector3 Color; public float Line = 9; public bool Gone; public void Edge(float d) => Line = Min(Line, Abs(d)); }

    /// <summary>Paint one window. The box is what the image covers, in metres on the window's plane.</summary>
    public static byte[] Paint(int width, int height, Vector2 low, Vector2 high, Tracery holes, bool rose, int seed, float broken = 0, Vector4 hit = default)
    {
        var pixels = new byte[width * height * 4]; uint s = (uint)seed * 401 + 13;
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                var sum = Vector3.Zero; float solid = 0; for (int k = 0; k < 4; k++)
                {
                    var p = new Vector2(low.X + (x + .25f + .5f * (k & 1)) / width * (high.X - low.X), high.Y - (y + .25f + .5f * (k >> 1)) / height * (high.Y - low.Y)); float o = holes.At(p); var ink = new Ink { Color = Lead };
                    if (o < .02f) { if (rose) Wheel(p, o, holes.Pane(p), ink, s); else Lancet(p, o, holes.Pane(p), ink, s); }
                    if (broken > 0 && o < 0 && Smashed(p, o, broken, hit, s)) (ink.Line, ink.Gone) = (9, true);
                    if (o > -.010f) (ink.Line, ink.Gone) = (0, false); float lead = Shape.Smooth(.0085f, .0050f, ink.Line);
                    if (!ink.Gone) { var c = ink.Color * (.42f + .58f * Shape.Smooth(.004f, .045f, ink.Line)) * (.68f + .55f * Cloud(new(p * 3.1f, seed), 4, s)) * (.86f + .3f * Noise(new(p.X * 34, p.Y * 21, seed), s + 9)); sum += Vector3.Lerp(Vector3.Max(c, Lead), Lead, lead); solid++; }
                    else if (lead > .3f) { sum += Lead; solid++; }
                }
                var mean = solid > 0 ? sum / solid : Lead; int at = (y * width + x) * 4; for (int i = 0; i < 3; i++) { float v = Math.Clamp(i == 0 ? mean.X : i == 1 ? mean.Y : mean.Z, 0, 1); pixels[at + i] = (byte)(255 * (v <= .0031308f ? v * 12.92f : 1.055f * Pow(v, 1 / 2.4f) - .055f) + .5f); }
                pixels[at + 3] = (byte)(solid * 63.75f);
            }
        });
        return pixels;
    }

    /// <summary>A window after the siege. Splinters hold on along the stone, and nothing is left around the spot that was hit: its middle, and its reach in X and Y.</summary>
    static bool Smashed(Vector2 p, float o, float broken, Vector4 hit, uint s)
    {
        var (_, _, id) = Cells(new(p.X * 6.5f + p.Y * 1.7f, p.Y * 3.6f - p.X * 1.2f, .5f), s + 77); float keep = .55f + .9f * ((id >> 9 & 1023) / 1024f - .5f) + .55f * Shape.Smooth(-.17f, -.02f, o) + .7f * Noise(new(p * .55f, 1), s + 31) - broken;
        if (hit.Z > 0) keep -= 2 * Shape.Smooth(1.25f, .85f, new Vector2((p.X - hit.X) / hit.Z, (p.Y - hit.Y) / hit.W).Length()); return keep < 0;
    }
    static bool Lost(uint id, Vector2 p, uint s, float share) => (id >> 5 & 1023) / 1024f < share + .55f * Max(0, Noise(new(p * .8f, 3), s + 21) - .45f);
    static void Shards(Ink ink, Vector2 p, float sx, float sy, uint s, float lost, params ReadOnlySpan<Vector3> tints)
    {
        var (near, next, id) = Cells(new(p.X * sx, p.Y * sy, .5f), s); ink.Edge((next - near) / (sx + sy) * 1.1f); ink.Color = tints[(int)(id >> 16) % tints.Length] * (.7f + .6f * ((id >> 7 & 255) / 255f)); ink.Gone = Lost(id, p, s, lost);
    }
    /// <summary>A row of small panes along the stone.</summary>
    static bool Border(Ink ink, float o, float along, Vector3 a, Vector3 b, uint s)
    {
        if (o < -.066f) { ink.Edge(o + .066f); return false; } float k = along / .12f; ink.Edge(o + .066f); ink.Edge((k - Round(k)) * .12f); int i = (int)Floor(k); ink.Color = (i & 1) == 0 ? a : b * .8f; ink.Gone = Hash(i, 2, 0, s) < .05f; return true;
    }
    static void Quarries(Ink ink, Vector2 p, uint s)
    {
        float u = p.X / .150f + p.Y / .215f, v = p.X / .150f - p.Y / .215f; int i = (int)Floor(u), j = (int)Floor(v); float a = Min(u - i, i + 1 - u), b = Min(v - j, j + 1 - v); ink.Edge(Min(a, b) * .123f); float tint = Hash(i, j, 0, s);
        ink.Color = Vector3.Lerp(Pale, tint > .5f ? White : new(.30f, .42f, .36f), Abs(tint - .5f)) * (.55f + .5f * Hash(i, j, 1, s)); float dot = new Vector2(u - i - .5f, v - j - .5f).Length(); if (dot < .20f && (i + j * 2) % 3 == 0) ink.Color = Ruby; if (Abs(dot - .22f) < .035f) ink.Color *= .25f; ink.Gone = Hash(i, j, 4, s) < .055f + .5f * Max(0, Noise(new(p * .9f, 5), s + 21) - .35f);
    }

    static void Lancet(Vector2 p, float o, int pane, Ink ink, uint s)
    {
        if (pane is 1 or 2)
        {
            int side = pane - 1; var l = new Vector2(p.X - (side == 0 ? -.725f : .725f), p.Y); uint own = s + (uint)side * 71; float bar = l.Y - .62f * Round(l.Y / .62f);
            if (!Border(ink, o, l.Y + .06f, Ruby, side == 0 ? Gold : Blue * 1.5f, own)) Saint(l, ink, own, side);
            if (Abs(bar) < .009f) (ink.Line, ink.Gone) = (0, false); return;
        }
        if (Border(ink, Max(o, -.5f), p.X * 1.1f + p.Y, Gold, Ruby, s)) return; bool wheel = pane is 5 or 6 or 7; Shards(ink, p, 5.2f, 5.2f, s + (uint)pane, .05f, wheel ? Ruby : Blue, wheel ? Ruby * .6f : Violet, wheel ? Gold : Blue * .6f);
    }

    static void Saint(Vector2 l, Ink ink, uint s, int side)
    {
        const float foot = 5.95f, tall = 3.75f; float t = (l.Y - foot) / tall, x = Abs(l.X); var head = new Vector2(l.X, l.Y - foot - tall * .905f); bool mirror = side == 1; if (mirror) head.X = -head.X;
        // The robe widens toward the ground, and the shoulders slope.
        float robe = t < 0 ? -1 : t < .72f ? .235f + .115f * Pow(1 - t / .72f, 1.6f) + .014f * Sin(t * 21) : .235f * Sqrt(Max(0, 1 - Pow((t - .72f) / .125f, 2.4f))) + .05f; if (t > .845f) robe = .055f; if (t > .88f) robe = -1;
        float canopy = l.Y - foot - tall * 1.06f - .62f * (1 - x / .5f), face = Ellipsoid(new(head.X, head.Y, 0), new(.105f, .145f, 1)), halo = head.Length() - .245f; if (l.Y < foot - .16f || canopy > .42f) { ink.Edge(l.Y - foot + .16f); ink.Edge(canopy - .42f); Quarries(ink, l, s); return; }
        if (canopy > 0) { ink.Edge(canopy); ink.Edge(canopy - .42f); ink.Edge(canopy - .13f); Shards(ink, l, 7, 7, s, .04f, Gold, White, Gold * .6f); if (canopy > .13f) Shards(ink, l, 5, 5, s, .06f, Blue, Blue * .6f, Violet); return; }
        if (t < 0) { ink.Edge(l.Y - foot); ink.Edge(l.Y - foot + .16f); float k = l.X / .19f; ink.Edge((k - Round(k)) * .19f); ink.Color = White * .75f; if (Abs(l.Y - foot + .08f) < .045f && Hash((int)(l.X * 42), 3, 0, s) > .45f) ink.Color *= .08f; return; }
        if (face < 0) { ink.Edge(face); ink.Gone = true; return; }
        if (x < robe)
        {
            // An outer cloak, thrown open, over a long robe. A staff or a sword stands in front of it.
            float open = .055f + .10f * Shape.Smooth(.05f, .7f, 1 - t) + .02f * Sin(t * 17 + side), staff = l.X - (mirror ? -.19f : .19f); bool cloak = x > open; ink.Edge(x - robe); if (t < .80f) ink.Edge(x - open);
            var (near, next, id) = Cells(new(l.X * 5.5f, l.Y * 2.1f, side), s); ink.Edge((next - near) * .11f); var tint = cloak ? (side == 0 ? Ruby : Blue * 1.3f) : side == 0 ? White * .8f : Gold * .8f; float fold = .5f + .5f * Sin((l.X * (2.2f - 1.1f * t) + .03f * Sin(l.Y * 5)) * 95);
            ink.Color = tint * (.50f + .60f * fold) * (.75f + .5f * ((id >> 7 & 255) / 255f)); ink.Gone = Lost(id, l, s, .03f); float hands = Ellipsoid(new(l.X - (mirror ? -.09f : .09f), l.Y - foot - tall * .60f, 0), new(.10f, .055f, 1));
            if (Abs(staff) < .017f && t is > .04f and < .82f) { ink.Color = Gold; ink.Edge(Abs(staff) - .017f); ink.Gone = false; } if (hands < 0) { ink.Color = Skin; ink.Gone = false; } if (Abs(hands) < .2f) ink.Edge(hands * .8f); return;
        }
        if (robe > 0) ink.Edge(x - robe); if (t > .845f) ink.Edge(face);
        if (halo < 0) { ink.Edge(halo); ink.Color = Gold * (.8f + .35f * Cos(Atan2(head.Y, head.X) * 24)); ink.Edge(halo + .06f); return; }
        ink.Edge(halo); Shards(ink, l, 6.5f, 6.5f, s + 3, .045f, side == 0 ? Blue : Ruby * .8f, side == 0 ? Blue * .55f : Violet, side == 0 ? Green : Ruby * .5f);
    }

    static void Wheel(Vector2 p, float o, int pane, Ink ink, uint s)
    {
        float r = p.Length(), a = Atan2(p.Y, p.X); uint own = s + (uint)pane * 17;
        if (pane == 1) { ink.Edge(r - .20f); Shards(ink, p, 9, 9, own, 0, Gold, White); return; }
        if (pane >= 26) { ink.Color = pane % 2 == 0 ? Gold : Blue * 1.4f; ink.Gone = Hash(pane, 3, 0, s) < .2f; return; }
        if (pane is >= 8 and < 14) { Shards(ink, p, 7, 7, own, .05f, Gold, Gold * .6f); return; }
        if (Border(ink, o, r * 1.3f + a, pane < 8 ? Gold : Ruby * 1.2f, pane < 8 ? Ruby : White * .7f, own)) return; bool heart = o < -.24f; ink.Edge(o + .24f);
        if (pane < 8) Shards(ink, p, 4.6f, 4.6f, own, .035f, heart ? Ruby * 1.3f : Ruby * .8f, Ruby, heart ? Gold : Violet); else Shards(ink, p, 4.2f, 4.2f, own, .045f, heart ? Ruby * 1.2f : Blue, heart ? Ruby * .8f : Blue * .6f, heart ? Ruby : pane % 2 == 0 ? Violet : Blue);
    }
}
