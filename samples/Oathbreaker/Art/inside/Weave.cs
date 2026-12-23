using System.Numerics;
using static System.MathF;
using static Shape;

/// <summary>
/// What the lord's weavers made: the banner of his house and the carpet that leads to his throne. Every thread is computed.
/// Color is stored as in a picture. Alpha says where the thread is gold.
/// </summary>
static class Weave
{
    static readonly Vector3 Red = new(.215f, .0085f, .014f), Deep = new(.115f, .004f, .010f), Black = new(.016f, .013f, .016f), Gold = new(.52f, .31f, .085f), Pale = new(.40f, .38f, .34f), Dull = new(.24f, .13f, .040f);

    /// <summary>One point of the cloth while it is being drawn: later threads cover earlier ones.</summary>
    struct Thread(float soft)
    {
        public Vector3 Color; public float Metal;
        /// <summary>Embroider wherever the distance is negative.</summary>
        public void Lay(float d, Vector3 color, float metal = 0, float strength = 1) { float a = strength * Smooth(soft, -soft, d); Color = Vector3.Lerp(Color, color, a); Metal = float.Lerp(Metal, metal, a); }
    }

    static byte[] Paint(int width, int height, Vector2 low, Vector2 high, Func<Vector2, Thread> draw)
    {
        var pixels = new byte[width * height * 4]; Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2(low.X + (x + .5f) / width * (high.X - low.X), high.Y - (y + .5f) / height * (high.Y - low.Y)); var t = draw(p); int at = (y * width + x) * 4;
                for (int i = 0; i < 3; i++) { float v = Math.Clamp(i == 0 ? t.Color.X : i == 1 ? t.Color.Y : t.Color.Z, 0, 1); pixels[at + i] = (byte)((int)(255 * (v <= .0031308f ? v * 12.92f : 1.055f * Pow(v, 1 / 2.4f) - .055f) + .5f) & 0xfe); } pixels[at + 3] = (byte)((int)(Math.Clamp(t.Metal, 0, 1) * 255) & 0xf8);
            }
        }); return pixels;
    }

    // ---- patterns
    /// <summary>A pomegranate between leaves inside a pointed oval, as velvet was woven for princes. Negative inside the raised pile.</summary>
    static float Damask(Vector2 p, float wide, float tall)
    {
        float row = Floor(p.Y / tall * 2), dx = p.X / wide + ((int)row & 1) * .5f; var a = One(new((dx - Round(dx)) * wide, p.Y - (row + .5f) * tall / 2), wide, tall); float up = row + 1, ex = p.X / wide + ((int)up & 1) * .5f; var b = One(new((ex - Round(ex)) * wide, p.Y - (up + .5f) * tall / 2), wide, tall); up = row - 1; ex = p.X / wide + ((int)up & 1) * .5f;
        return Min(Min(a, b), One(new((ex - Round(ex)) * wide, p.Y - (up + .5f) * tall / 2), wide, tall));
        static float One(Vector2 q, float wide, float tall)
        {
            q /= wide; float t = tall / wide, x = Abs(q.X), ogee = x + .26f * Cos(q.Y / t * Tau) * .5f + .5f * Pow(Abs(q.Y) / (t * .5f), 1.6f) - .40f; float ring = Abs(ogee) - .030f;
            float r = q.Length(), a = Atan2(q.X, q.Y + .02f), fruit = r - .105f - .020f * Cos(a * 7); fruit = Max(fruit, -(Abs(r - .070f) - .010f)); float crown = Max(Abs(q.Y - .150f) - .030f, x - .055f + .020f * Cos(q.X * 160));
            float leaf = 9; for (int k = 0; k < 3; k++) { var l = Turn(new Vector2(x, q.Y) - new Vector2(.035f, -.12f + .015f * k), .55f + .62f * k); leaf = Min(leaf, Max(Length(l.X - .10f, l.Y * 3.4f) - .10f, -(Abs(l.Y) - .006f))); }
            float stem = Max(x - .010f, Abs(q.Y + .22f) - .10f); return Min(Min(ring, Min(fruit, crown)), Min(leaf, stem)) * wide;
        }
    }
    static float Length(float x, float y) => Sqrt(x * x + y * y);
    /// <summary>A rose of the castle: five petals around a heart.</summary>
    public static float Rose(Vector2 p, float r) { float a = Atan2(p.X, p.Y), l = p.Length(), petal = Abs(((a / Tau * 5) % 1 + 1) % 1 - .5f) * 2; float outer = l - r * (.82f + .20f * Sqrt(Max(0, 1 - petal * petal))); return Max(outer, -(Abs(l - r * .46f) - r * .045f)); }
    /// <summary>A bramble that winds along X, one turn in a length of <paramref name="turn"/>.</summary>
    public static float Bramble(Vector2 p, float turn, float swing)
    {
        float k = p.X / turn * Tau, y = swing * Sin(k), slope = Cos(k) * swing / turn * Tau, d = Abs(p.Y - y) / Sqrt(1 + slope * slope) - .0042f; float u = p.X / turn * 6, own = Round(u); int side = ((int)own & 1) * 2 - 1; float x0 = own * turn / 6, k0 = x0 / turn * Tau; var q = new Vector2(p.X - x0, (p.Y - swing * Sin(k0)) * side);
        d = Min(d, Max(Abs(q.X - q.Y * .35f) + q.Y * .32f - .0075f, -q.Y)); float v = p.X / turn * 2, at = Round(v - .5f) + .5f; var r = new Vector2(p.X - at * turn / 2, p.Y - swing * Sin(at * PI)); r.Y *= 1; return Min(d, Rose(r + new Vector2(0, 0), .023f));
    }

    // The outline of the raven from the knight's shield, Knight/Heraldry.cs: the left half of its body with the other one mirrored, and the head.
    static readonly Vector2[][] Bird =
    [
        [new(0, .30f), new(.035f, .30f), new(.060f, .36f), new(.070f, .45f), new(.055f, .56f), new(.035f, .63f), new(.075f, .76f), new(.050f, .77f), new(.030f, .70f), new(.028f, .80f), new(0, .83f)],
        [new(.045f, .33f), new(.13f, .26f), new(.20f, .16f), new(.255f, .10f), new(.27f, .13f), new(.285f, .22f), new(.36f, .17f), new(.345f, .27f), new(.375f, .31f), new(.325f, .36f), new(.34f, .43f), new(.285f, .43f), new(.28f, .51f), new(.225f, .475f), new(.205f, .56f), new(.165f, .49f), new(.13f, .56f), new(.105f, .47f), new(.06f, .47f)],
        [new(.040f, .58f), new(.075f, .61f), new(.120f, .66f), new(.165f, .655f), new(.135f, .685f), new(.155f, .72f), new(.115f, .70f), new(.100f, .74f), new(.090f, .69f), new(.045f, .64f)],
    ];
    static readonly Vector2[] Head = [new(-.030f, .32f), new(-.032f, .25f), new(-.015f, .205f), new(.015f, .190f), new(.045f, .200f), new(.062f, .218f), new(.125f, .240f), new(.120f, .250f), new(.066f, .252f), new(.110f, .275f), new(.060f, .270f), new(.036f, .32f)];
    /// <summary>The raven on a field one wide, whose Y runs down. Negative inside.</summary>
    static float Raven(Vector2 p) { float d = Polygon(p with { X = p.X - .5f }, Head); var m = p with { X = Abs(p.X - .5f) }; foreach (var part in Bird) d = Min(d, Polygon(m, part)); return d; }

    /// <summary>
    /// The sign of the house: its raven, inside a dragon that bites its own tail, for an oath without an end.
    /// The ring's middle is the origin and its radius one.
    /// </summary>
    static (float Body, float Scale, float Wing, float Rib, float Raven, float Cut, float Drop) Sign(Vector2 p)
    {
        float r = p.Length(), turn = Atan2(-p.X, p.Y) / Tau; if (turn < 0) turn += 1; // From the head at the top, around by the left.
        float t = turn, thick = float.Lerp(.115f, .035f, Smooth(.45f, .97f, t)) * (.72f + .28f * Smooth(.02f, .20f, t)), body = Abs(r - 1) - thick; body = Max(body, (t - .955f) * 6);
        // A comb of spikes on its back.
        float c = t * 34, tooth = c - Floor(c); if (t is > .05f and < .93f) body = Min(body, Max(r - 1 - thick - .105f * (1 - tooth) * (1.1f - t), .9f - r) * .8f);
        // Two wings, open like a bat's: skin between fingers that end in claws.
        float wing = 9, bone = 9; foreach (int s in (int[])[-1, 1])
        {
            var q = new Vector2(p.X * s, p.Y) - new Vector2(.70f, .66f); float a = Atan2(q.X, q.Y), l = q.Length(); const float from = -.12f, to = 2.10f; float f = (a - from) / (to - from) * 4, k = Math.Clamp(Round(f), 0, 4), long_ = .90f - .085f * k, between = Abs(((f % 1) + 1) % 1 - .5f) * 2;
            wing = Min(wing, Max(l - long_ * (.70f + .30f * between * between), Max(from - a, a - to) * l)); var way = new Vector2(Sin(from + (to - from) * k / 4), Cos(from + (to - from) * k / 4)); bone = Min(bone, Segment(q, default, way * (long_ + .05f)) - .026f * (1.15f - l * .75f));
        }
        // The head comes over the ring's top and closes on the tail.
        var h = p - new Vector2(.10f, 1.02f); h = Turn(h, -.18f); float skull = Length(h.X * .60f + .02f, h.Y - .02f) - .150f, snout = Max(Max(h.X - .46f, -h.X), Abs(h.Y + .02f + .05f * h.X) - .115f + .11f * h.X); float jaw = Max(Max(h.X - .40f, -h.X), Abs(h.Y + .150f + .18f * h.X) - .045f + .05f * h.X); float head = Min(Min(skull, snout), jaw);
        head = Min(head, Segment(h, new(-.05f, .10f), new(-.38f, .30f)) - .035f - .05f * (h.X + .38f) * .3f); head = Min(head, Segment(h, new(-.12f, .02f), new(-.34f, .10f)) - .022f); head = Max(head, -(Length(h.X - .08f, (h.Y - .055f) * 1.5f) - .026f)); body = Min(body, head);
        float scale = Max(Abs(r - 1) - thick * .72f, Abs(((t * 58) % 1 + 1) % 1 - .5f) * .108f - .012f); scale = Min(scale, 9); if (t < .06f) scale = 9;
        // Inside the ring sits the raven of the house, with cuts between its feathers.
        float raven = Raven(new(p.X / 1.98f + .5f, .505f - p.Y / 1.98f)) * 1.98f, cut = 9, mx = Abs(p.X); for (int i = 0; i < 4; i++) cut = Min(cut, Segment(new(mx, p.Y), new(.187f + .051f * i, .242f - .019f * i), new(.28f + .107f * i, -.057f + .107f * i)) - .011f); cut = Min(cut, Segment(new(mx, p.Y), new(.084f, .167f), new(.047f, -.225f)) - .009f); cut = Min(cut, Length(p.X - .070f, p.Y - .554f) - .019f);
        float drop = 9; for (int k = 0; k < 3; k++) { var q = p - new Vector2((k - 1) * .20f, -2.02f - (k == 1 ? .16f : 0)); drop = Min(drop, Min(q.Length() - .055f, Max(Abs(q.X) * 1.5f + (q.Y - .15f) * .5f, -q.Y))); }
        return (body, scale, wing, bone, raven, cut, drop);
    }

    // ---- cloths
    /// <summary>A long banner. The box is 1.3 by 5.2 metres, with the top at zero.</summary>
    public static byte[] Banner() => Paint(640, 2560, new(-.65f, -5.2f), new(.65f, 0), p =>
    {
        var t = new Thread(.0014f) { Color = Red }; t.Lay(Damask(p + new Vector2(0, .11f), .325f, .52f), Deep); float edge = .65f - Abs(p.X), side = Min(edge, 9);
        // A black hem with a bramble, between cords of gold.
        t.Lay(edge - .155f, Black); t.Lay(Abs(edge - .155f) - .007f, Gold, 1); t.Lay(Abs(edge - .038f) - .005f, Gold, 1); t.Lay(Bramble(new(p.Y, edge - .097f), .52f, .026f), Dull, 1);
        // The sign stands in the upper third, a crowned rose below it, and bars toward the foot.
        var (body, scale, wing, bone, raven, cut, drop) = Sign((p - new Vector2(0, -1.42f)) / .30f); const float k = .30f; t.Lay(wing * k - .010f, Black); t.Lay(wing * k, Dull * .55f, .5f); t.Lay(bone * k - .005f, Black); t.Lay(bone * k, Gold, 1); t.Lay(body * k - .012f, Black); t.Lay(body * k, Gold, 1); t.Lay(scale * k, new(.12f, .055f, .016f), .4f); t.Lay(raven * k - .010f, Black); t.Lay(raven * k, Pale, .55f); t.Lay(Max(cut, raven) * k, Black); t.Lay(drop * k, Pale, .3f);
        for (int i = 0; i < 3; i++) { var q = p - new Vector2(0, -2.78f - .52f * i); float r = .115f - .016f * i; t.Lay(Rose(q, r) - .010f, Black); t.Lay(Rose(q, r), i == 0 ? Gold : Dull, 1); t.Lay(q.Length() - r * .26f, Deep); }
        if (edge > .16f) { float y = p.Y + 4.36f; t.Lay(Abs(Abs(y) - .055f) - .006f, Gold, 1); t.Lay(Max(Abs(y) - .045f, -9), Black); t.Lay(Bramble(new(p.X, y), .26f, .018f), Dull, 1); }
        return t;
    });

    /// <summary>Four metres of the carpet, 2.6 metres wide. It repeats along its length.</summary>
    public static byte[] Runner() => Paint(1024, 1576, new(-1.3f, -2), new(1.3f, 2), p =>
    {
        var t = new Thread(.0019f) { Color = Red }; float edge = 1.3f - Abs(p.X); t.Lay(Damask(p, .65f, 1), Deep); { float d = Damask(p, .65f, 1); t.Lay(Abs(d) - .0035f, new(.15f, .05f, .022f)); }
        t.Lay(edge - .34f, Black); t.Lay(Abs(edge - .34f) - .012f, Gold, .7f); t.Lay(Abs(edge - .305f) - .006f, Dull, .7f); t.Lay(Abs(edge - .055f) - .010f, Gold, .7f); t.Lay(edge - .03f, Deep);
        var q = new Vector2(p.Y, edge - .18f); t.Lay(Bramble(q * .5f, .5f, .040f) * 2, Gold, .7f); return t;
    });
}
