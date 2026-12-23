using System.Numerics;
using MantisProject;
using static System.MathF;
using static Shape;

/// <summary>What the shader makes of a part: every material has a range of part numbers. Oak needs to know which way its grain runs.</summary>
static class Part { public const int OakUp = 1, OakAcross = 30, OakAlong = 60, Iron = 90, Gold = 100, Wax = 105, Bone = 120, Velvet = 140, Leather = 150, Paper = 155, Ember = 160, Stone = 165; }

/// <summary>Several shapes in one field. The nearest one names the part.</summary>
sealed class Pile { public float D = 99; public int Id; public void Add(float d, int id) { if (d < D) (D, Id) = (d, id); } public void Melt(float d, int id, float k) { int own = d < D ? id : Id; D = Blend(D, d, k); Id = own; } }

/// <summary>Furniture and small things made of oak, iron, wax and gold.</summary>
static class Fittings
{
    public static (Field, Func<Vector3, int>) Of(Action<Vector3, Pile> shape, uint seed = 1, float rough = .0008f) =>
        (p => { var pile = new Pile(); shape(p, pile); return pile.D > .08f ? pile.D : pile.D + Dressing(p, seed, rough); }, p => { var pile = new Pile(); shape(p, pile); return pile.Id; });

    public static float Length(float x, float y, float z = 0) => Sqrt(x * x + y * y + z * z);
    /// <summary>A bent bar through three points.</summary>
    public static float Bow(Vector3 p, Vector3 a, Vector3 b, Vector3 c, float ra, float rb, int n = 10) { float d = 99; var last = a; for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; var at = a * (u * u) + b * (2 * u * t) + c * (t * t); d = Min(d, Capsule(p, last, at, ra + (rb - ra) * (i - 1f) / n, ra + (rb - ra) * t)); last = at; } return d; }
    /// <summary>A square bar twisted around the upright axis.</summary>
    static float Twist(Vector3 p, float half, float low, float high, float turns) { var q = Turn(new(p.X, p.Z), p.Y * turns); return Extrude(Box(q, new(half, half), half * .35f), p.Y, low, high, .003f) * .85f; }

    /// <summary>A candle that has burned for a while: guttered sides, a dished top and a black wick.</summary>
    internal static void Candle(Pile pile, Vector3 p, Vector3 foot, float tall, float r, int k)
    {
        var q = p - foot; float l = new Vector2(q.X, q.Z).Length(); if (l > r + .1f || q.Y < -.06f || q.Y > tall + .1f) { pile.Add(Max(l - r - .02f, Max(-q.Y - .02f, q.Y - tall - .02f)), Part.Wax + k % 8); return; }
        float a = Atan2(q.Z, q.X), drip = Noise(new(a * 2.4f + k * 7, q.Y * 5.5f, k)) + .5f * Noise(new(a * 5.1f, q.Y * 9, k + 5)), body = l - r - .0055f * drip - .008f * Smooth(.04f, 0, q.Y) - .004f * Bell(q.Y - tall + .008f, .012f), dish = Max(-(q.Y - tall + .006f - l * l * 9), -9);
        pile.Melt(Meet(body, Max(-dish, -q.Y - .02f), .006f), Part.Wax + k % 8, .008f); pile.Add(Max(l - .0022f, Max(tall - .01f - q.Y, q.Y - tall - .008f)), Part.Iron);
    }
    internal static void Cup(Pile pile, Vector3 p, Vector3 foot, float r)
    {
        var q = p - foot; float l = new Vector2(q.X, q.Z).Length(); if (l > r + .15f || Abs(q.Y) > .2f) { pile.Add(Max(l - r, Abs(q.Y) - .08f), Part.Iron); return; }
        pile.Melt(Max(Abs(Length(l, q.Y - r * .9f) - r) - .0035f, q.Y - .004f), Part.Iron + 1, .004f); pile.Melt(Length(l - r - .001f, q.Y) - .0048f, Part.Iron + 1, .004f); pile.Melt(Sphere(q, new(0, -.030f, 0), .015f), Part.Iron, .008f);
        // Wax has run over the rim and frozen there.
        float a = Atan2(q.Z, q.X), run = Max(0, Noise(new(a * 1.9f, foot.X * 9, foot.Z * 9))) * .11f; pile.Melt(Max(Length(l - r - .002f, 0) - .006f - .004f * Noise(q * 60), Max(-q.Y - run, q.Y - .004f)), Part.Wax + 8, .006f); pile.Melt(Max(l - r + .002f, Abs(q.Y - .001f) - .006f), Part.Wax + 8, .01f);
    }

    public static void Tree(Vector3 p, Pile pile)
    {
        float l = new Vector2(p.X, p.Z).Length(); pile.Add(Twist(p, .0125f, .34f, 1.50f, 11), Part.Iron); foreach (float y in (float[])[.36f, .78f, 1.22f, 1.40f]) { float r = y == .78f ? .034f : .026f; pile.Melt(Ellipsoid(p - new Vector3(0, y, 0), new(r, r * .72f, r)), Part.Iron + 2, .008f); pile.Melt(Torus(p - new Vector3(0, y - .028f, 0), .018f, .006f), Part.Iron, .004f); pile.Melt(Torus(p - new Vector3(0, y + .028f, 0), .018f, .006f), Part.Iron, .004f); }
        // Three feet that curl under, with a leaf where they part.
        var f = Fold(new(p.X, p.Z), 3, out int _, PI / 6); var q = new Vector3(f.X, p.Y, f.Y); pile.Melt(Bow(q, new(0, .36f, 0), new(.10f, .30f, 0), new(.20f, .10f, 0), .0125f, .011f), Part.Iron, .01f); pile.Melt(Bow(q, new(.20f, .10f, 0), new(.25f, -.01f, 0), new(.31f, .018f, 0), .011f, .012f), Part.Iron, .006f); pile.Melt(Bow(q, new(.31f, .018f, 0), new(.352f, .040f, 0), new(.325f, .068f, 0), .011f, .006f), Part.Iron, .004f);
        pile.Melt(Bow(q, new(.02f, .20f, 0), new(.10f, .17f, 0), new(.17f, .20f, 0), .007f, .006f), Part.Iron, .006f);
        // Arms sweep out in three pairs, with small curls between them.
        var s = p with { X = Abs(p.X) }; for (int i = 1; i <= 3; i++) { var end = Wicks.Tree[3 + i].Foot - new Vector3(0, .045f, 0); float from = 1.42f - .20f * (i - 1); pile.Melt(Bow(s, new(0, from, 0), new(end.X * 1.02f, from - .02f, 0), end, .0095f, .0085f), Part.Iron, .008f); }
        for (int i = 0; i < 2; i++) { float y = 1.33f - .20f * i, x = .10f + .10f * i; pile.Melt(Bow(s, new(0, y - .10f, 0), new(x + .03f, y - .08f, 0), new(x, y, 0), .006f, .005f), Part.Iron, .005f); pile.Melt(Sphere(s, new(x, y, 0), .011f), Part.Gold, .003f); }
        for (int i = 0; i < 7; i++) { var (foot, tall) = Wicks.Tree[i]; if (Abs(p.X - foot.X) > .14f || p.Y < 1.1f) continue; Cup(pile, p, foot, .042f); Candle(pile, p, foot, tall, .0165f, i); }
        if (l > .6f && pile.D > .3f) pile.D = Max(pile.D, .2f);
    }

    public static void Crown(Vector3 p, Pile pile)
    {
        float r = new Vector2(p.X, p.Z).Length(), a = Atan2(p.Z, p.X); float band = Box(new Vector2(r - 1.25f, p.Y), new(.007f, .055f), .003f);
        // The band is pierced with a row of arches and carries letters nobody can read any more.
        float k = a / Tau * 48, u = (k - Round(k)) * Tau / 48 * 1.25f; float hole = Min(Circle(new(u, p.Y - .012f), default, .026f), Box(new Vector2(u, p.Y + .012f), new(.026f, .024f))); band = Max(band, -hole); pile.Add(band, Part.Iron); foreach (float y in (float[])[-.055f, .055f]) pile.Melt(Length(r - 1.25f, p.Y - y) - .0105f, Part.Iron + 1, .004f);
        var f = Fold(new(p.X, p.Z), 12, out int i); var q = new Vector3(f.X - 1.25f, p.Y, f.Y); pile.Melt(Box(q - new Vector3(0, .005f, 0), new(.020f, .075f, .026f), .004f), Part.Iron + 2, .006f); pile.Melt(Sphere(q, new(0, -.088f, 0), .017f), Part.Gold, .006f); var (foot, tall) = Wicks.Crown[i]; Cup(pile, q, new(0, foot.Y, 0), .046f); Candle(pile, q, new(0, foot.Y, 0), tall, .0185f, i);
        // Little flames of iron stand between the candles.
        var g = Fold(new(p.X, p.Z), 24, out int _, Tau / 48); var h = new Vector3(g.X - 1.25f, p.Y - .055f, g.Y); pile.Melt(Max(Abs(h.X) - .0045f, Max(Abs(h.Z) - .030f * Sin(PI * Pow(Math.Clamp(h.Y / .10f, 0, 1), .75f)), -h.Y)) * .7f, Part.Iron, .004f);
        // Inside, four spokes to a small hub, and rods up to the ring that the chain holds.
        var c = Fold(new(p.X, p.Z), 4, out int _, PI / 12); var t = new Vector3(c.X, p.Y, c.Y); pile.Melt(Capsule(t, new(.10f, 0, 0), new(1.24f, 0, 0), .0085f, .0085f), Part.Iron, .006f); pile.Melt(Torus(p, .11f, .012f), Part.Iron, .006f); pile.Melt(Bow(t, new(1.24f, .05f, 0), new(.52f, .52f, 0), new(.06f, 1.86f, 0), .008f, .008f, 14), Part.Iron, .008f);
        pile.Melt(Ellipsoid(p - new Vector3(0, 1.88f, 0), new(.085f, .05f, .085f)), Part.Iron + 2, .012f); var o = p - new Vector3(0, 1.97f, 0); pile.Melt(Length(Length(o.X, o.Y) - .045f, o.Z) - .010f, Part.Iron, .008f);
    }

    /// <summary>The same crown after a fall of seven metres: the band has buckled, the rods lie folded over the spokes, and of most candles only a stump is left.</summary>
    public static void Buckled(Vector3 p, Pile pile)
    {
        // Undo the bend first: one side is pushed in, and the band rises and falls like the rim of a hat somebody sat on.
        float a = Atan2(p.Z, p.X), r = new Vector2(p.X, p.Z).Length(); float Near(float at) { float d = a - at; d -= Tau * Round(d / Tau); return Bell(d, .42f); } float Any(int k, int seed) { float e = Sin(k * 127.1f + seed * 311.7f) * 43758.547f; return e - Floor(e); }
        float bent = r + Smooth(.3f, 1.1f, r) * (.20f * Near(.9f) - .05f * Near(2.4f) + .07f * Near(-2.1f)), up = Smooth(.2f, 1.2f, r) * (.05f + .045f * Cos(2 * a + .8f) + .10f * Near(.9f)); var q = r > 1e-4f ? new Vector3(p.X * bent / r, p.Y - up, p.Z * bent / r) : p;
        float band = Box(new Vector2(bent - 1.25f, q.Y), new(.007f, .055f), .003f), k = a / Tau * 48, u = (k - Round(k)) * Tau / 48 * 1.25f, hole = Min(Circle(new(u, q.Y - .012f), default, .026f), Box(new Vector2(u, q.Y + .012f), new(.026f, .024f))); band = Max(band, -hole); pile.Add(band, Part.Iron);
        foreach (float y in (float[])[-.055f, .055f]) pile.Melt(Length(bent - 1.25f, q.Y - y) - .0105f, Part.Iron + 1, .004f);
        var f = Fold(new(q.X, q.Z), 12, out int i); var c = new Vector3(f.X - 1.25f, q.Y, f.Y); var (foot, tall) = Wicks.Crown[(i + 12) % 12]; pile.Melt(Box(c - new Vector3(0, .005f, 0), new(.020f, .075f, .026f), .004f), Part.Iron + 2, .006f); pile.Melt(Sphere(c, new(0, -.088f, 0), .017f), Part.Gold, .006f);
        // The cups lean outward now.
        var l = c - new Vector3(0, foot.Y, 0); float lean = .25f + .5f * Any(i, 8); l = new(l.X * Cos(lean) - l.Y * Sin(lean), l.X * Sin(lean) + l.Y * Cos(lean), l.Z); Cup(pile, l, default, .046f); Candle(pile, l, default, Any(i, 4) < .3f ? tall * .8f : .022f + .02f * Any(i, 5), .0185f, i);
        var g = Fold(new(q.X, q.Z), 24, out int n, Tau / 48); if (Any(n, 6) < .75f) { var h = new Vector3(g.X - 1.25f, q.Y - .055f, g.Y); pile.Melt(Max(Abs(h.X) - .0045f, Max(Abs(h.Z) - .030f * Sin(PI * Pow(Math.Clamp(h.Y / .10f, 0, 1), .75f)), -h.Y)) * .7f, Part.Iron, .004f); }
        var s = Fold(new(q.X, q.Z), 4, out int w, PI / 12); var t = new Vector3(s.X, q.Y + .05f * Bell(s.X - .6f, .35f), s.Y); pile.Melt(Capsule(t, new(.10f, 0, 0), new(1.24f, 0, 0), .0085f, .0085f), Part.Iron, .006f); pile.Melt(Torus(q, .11f, .012f), Part.Iron, .006f);
        // The four rods still hold the ring of the chain, which has come down beside the hub.
        var top = new Vector3(.34f, .055f, -.22f); for (int j = 0; j < 4; j++) { float at = PI / 12 + j * PI / 2; var from = new Vector3(1.245f * Cos(at), .045f, 1.245f * Sin(at)); var half = (from + top) / 2; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, top - from)); float room = (top - from).Length(), slack = Sqrt(Max(0, 2.1f - room)) * .34f; half += side * slack * (j % 2 * 2 - 1) * .8f + new Vector3(0, .05f + .10f * slack, 0); pile.Melt(Bow(q, from, half, top, .008f, .008f, 14), Part.Iron, .008f); }
        pile.Melt(Ellipsoid(q - top, new(.085f, .05f, .085f)), Part.Iron + 2, .012f); var o = q - top - new Vector3(.12f, .0f, 0); pile.Melt(Length(Length(o.X, o.Z) - .045f, o.Y) - .010f, Part.Iron, .008f);
    }
    /// <summary>The same length of chain on the ground.</summary>
    public static void Links(Vector3 p, Pile pile)
    {
        Vector3 Way(float t) => new((.085f + .045f * Sin(t * 1.7f + 1)) * Cos(t), .013f + .011f * (1 + Sin(t * 2.3f)), (.105f + .03f * Sin(t * 1.3f)) * Sin(t));
        float t = 0; for (int i = 0; i < 20; i++)
        {
            var at = Way(t); for (float gone = 0; gone < .036f; t += .02f) gone += Vector3.Distance(Way(t), Way(t + .02f)); var next = Way(t); var along = Vector3.Normalize(next - at); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, along)); var over = Vector3.Cross(along, side); float roll = (i % 2 * 2 - 1) * .7f;
            var q = p - (at + next) / 2; if (q.LengthSquared() > .01f && pile.D < .05f) continue; var flat = side * Cos(roll) + over * Sin(roll); var thick = Vector3.Cross(along, flat); float y = Max(Abs(Vector3.Dot(q, along)) - .019f, 0), x = Vector3.Dot(q, flat); pile.Add(Length(Length(x, y) - .0145f, Vector3.Dot(q, thick)) - .0052f, Part.Iron + (i & 3));
        }
    }

    /// <summary>Half a metre of chain: ten links, each turned against its neighbours.</summary>
    public static void Chain(Vector3 p, Pile pile)
    {
        for (int i = -1; i <= 10; i++) { var q = p - new Vector3(0, .025f + i * .05f, 0); if (i % 2 != 0) q = new(q.Z, q.Y, q.X); float y = Max(Abs(q.Y) - .019f, 0); pile.Add(Length(Length(q.X, y) - .0145f, q.Z) - .0052f, Part.Iron + (i & 3)); }
        pile.D = Max(pile.D, Max(-p.Y, p.Y - .5f));
    }

    public static void Brazier(Vector3 p, Pile pile)
    {
        float r = new Vector2(p.X, p.Z).Length(), a = Atan2(p.Z, p.X), y = p.Y; float bowl = Max(Abs(Length(r, (y - 1.08f) * 1.05f) - .40f) - .008f, y - .92f); float k = a / Tau * 16, u = (k - Round(k)) * Tau / 16 * r; bowl = Max(bowl, -Max(Abs(u) - .034f, Abs(y - .82f) - .055f)); pile.Add(bowl, Part.Iron);
        pile.Melt(Length(r - .372f, y - .925f) - .015f, Part.Iron + 1, .006f); pile.Melt(Length(r - .405f, y - 1.045f) - .012f, Part.Iron + 1, .004f); pile.Melt(Length(r - .345f, y - .745f) - .010f, Part.Iron + 1, .005f);
        var g = Fold(new(p.X, p.Z), 16, out int _); var h = new Vector3(g.X, y, g.Y); pile.Melt(Capsule(h, new(.375f, .92f, 0), new(.415f, 1.12f, 0), .0085f, .0065f), Part.Iron, .004f); pile.Melt(Ellipsoid(h - new Vector3(.418f, 1.135f, 0), new(.009f, .024f, .014f)), Part.Iron, .004f);
        var f = Fold(new(p.X, p.Z), 3, out int _, PI / 2); var q = new Vector3(f.X, y, f.Y); pile.Melt(Bow(q, new(.36f, .93f, 0), new(.46f, .52f, 0), new(.13f, .40f, 0), .016f, .014f), Part.Iron, .01f); pile.Melt(Bow(q, new(.13f, .40f, 0), new(.10f, .12f, 0), new(.36f, .020f, 0), .014f, .016f), Part.Iron, .01f); pile.Melt(Bow(q, new(.36f, .020f, 0), new(.44f, .03f, 0), new(.40f, .085f, 0), .015f, .008f), Part.Iron, .005f);
        pile.Melt(Torus(p - new Vector3(0, .40f, 0), .13f, .012f), Part.Iron, .008f); pile.Melt(Sphere(p, new(0, .665f, 0), .035f), Part.Iron, .02f);
        // The coals.
        if (r < .42f && y is > .68f and < 1.12f) { var (near, next, id) = Cells(p * 13, 5); float heap = y - .93f - .10f * Bell(r, .22f), coal = Max((near - .52f) / 13, heap); pile.Add(Max(Max(coal, Length(r, (y - 1.08f) * 1.05f) - .380f), r - .365f), (id & 7) < 5 ? Part.Ember + (int)(id & 3) : Part.OakUp + 28); } else pile.Add(Max(r - .37f, Abs(y - .90f) - .14f), Part.Ember);
    }

    public static (Field, Func<Vector3, int>) Hill(int which)
    {
        var candles = Wicks.Hills[which]; float reach = candles.Max(c => new Vector2(c.Foot.X, c.Foot.Z).Length()); uint s = (uint)which + 70;
        return Of((p, pile) =>
        {
            float r = new Vector2(p.X, p.Z).Length(), a = Atan2(p.Z, p.X), edge = reach + .10f + .07f * Noise(new(Cos(a) * 2.1f, which * 3, Sin(a) * 2.1f), s); float mound = Wicks.Mound(r, reach) * (1 + .25f * Noise(p * 9, s)); pile.Add(Meet((p.Y - mound - .012f) * .8f, r - edge, .03f), Part.Wax + 9);
            for (int i = 0; i < candles.Length; i++) { var (foot, tall, thick) = candles[i]; var q = p - foot; float l = new Vector2(q.X, q.Z).Length(), up = Wicks.Mound(new Vector2(foot.X, foot.Z).Length(), reach); if (l > thick + .14f) continue; Candle(pile, p, foot with { Y = up }, tall, thick, i); float skirt = Max(l - thick + .005f - .048f * Exp(-Max(0, p.Y - up) * 11), p.Y - up - tall * .92f); pile.Melt(skirt, Part.Wax + 9, .02f); }
            pile.D = Max(pile.D, -p.Y);
        }, s, .0005f);
    }

    /// <summary>
    /// The lord's seat: black oak, a back like a church window, and behind it the ribs of something that was never a man, spread like wings.
    /// </summary>
    public static void Throne(Vector3 p, Pile pile)
    {
        var s = p with { X = Abs(p.X) }; float x = s.X, y = p.Y, z = p.Z; const float half = .56f, spring = 2.35f, bend = 1.02f; float back = -.30f;
        // Plinth, seat and front.
        pile.Add(Box(p - new Vector3(0, .07f, .06f), new(.74f, .07f, .50f), .012f), Part.OakAcross); pile.Add(Box(p - new Vector3(0, .165f, .06f), new(.70f, .03f, .46f), .018f), Part.OakAcross + 3); pile.Add(Box(p - new Vector3(0, .335f, .05f), new(.60f, .155f, .38f), .008f), Part.OakAcross + 1); pile.Add(Box(p - new Vector3(0, .515f, .07f), new(.66f, .030f, .44f), .014f), Part.OakAcross + 6);
        // Three niches under the seat.
        if (z > .3f && x < .575f && y is > .15f and < .55f) { float u = x - .38f * Round(x / .38f), q = Tracery.Pointed(new(u, y), .135f, .30f, .20f); pile.D = Max(pile.D, -Max(q, Max(z - .44f, .39f - z))); pile.Melt(Max(Abs(q - .012f) - .010f, Abs(z - .43f) - .012f), Part.Gold, .004f); }
        // The cushion, and velvet on the back.
        pile.Melt(Box(p - new Vector3(0, .585f, .09f), new(.50f, .055f, .37f), .05f) - .012f * (1 - Smooth(0, .5f, Length(p.X, 0, z - .09f))), Part.Velvet, .004f); pile.Add(Length(Max(Abs(x) - .49f, 0), y - .585f, z - .45f) - .010f, Part.Gold);
        float q2 = Tracery.Pointed(new(p.X, y), half, spring, bend), panel = Max(Max(q2, .5f - y), Abs(z - back) - .035f);
        // Above the velvet the back opens into three flames and a wheel.
        if (y > 2.0f) { var h = new Vector2(p.X, y); float holes = 9; for (int k = 0; k < 3; k++) { var c = Turn(h - new Vector2(0, 2.86f), k * Tau / 3 + PI / 2); holes = Min(holes, Circle(c, new(.095f, 0), .082f)); } holes = Min(holes, Max(Tracery.Pointed(new(x - .235f, y), .165f, 2.36f, .27f), 2.18f - y)); holes = Max(holes, q2 + .075f); panel = Meet(panel, -holes - .3f * Max(0, .035f - Abs(z - back)), .012f); }
        pile.Add(panel, Part.OakUp + 4 + (int)((p.X + 1) * 5) % 9); float tuft = Cos(p.X * 21 + 1.57f) * Cos((y - .1f) * 14); if (y < 2.12f) pile.Melt(Max(Box(new Vector2(p.X, y - 1.38f), new(.43f, .70f), .02f), Abs(z - back - .035f) - .030f - .018f * tuft * tuft), Part.Velvet, .004f); pile.Melt(Max(Abs(Box(new Vector2(p.X, y - 1.38f), new(.45f, .72f), .02f)) - .014f, Abs(z - back - .045f) - .020f), Part.Gold, .004f);
        // The moulded frame around the back, with crockets climbing it.
        float frame = Max(Abs(q2) - .052f, Abs(z - back) - .072f); frame = Meet(frame, .5f - y, .01f); pile.Melt(frame, Part.OakUp + 2, .012f); pile.Melt(Max(Length(q2 + .005f, Abs(z - back) - .072f) - .018f, .55f - y), Part.OakUp + 3, .006f); pile.Melt(Max(Length(q2 + .047f, z - back - .066f) - .0085f, .6f - y), Part.Gold, .003f);
        if (y > spring - .15f) { float a = Atan2(y - spring, x + bend - half) * bend, k = Round(a / .155f); if (k >= 0 && k <= 6) { float at = k * .155f / bend; var c = new Vector2((bend + .085f) * Cos(at) - bend + half, spring + (bend + .085f) * Sin(at)); var o = new Vector3(x - c.X, y - c.Y, z - back); pile.Melt(Ellipsoid(o, new(.040f, .052f, .046f)) - .008f * Cos(5 * Atan2(o.Z, o.Y)), Part.OakUp + 5, .03f); } }
        float tip = spring + Sqrt(bend * bend - (bend - half) * (bend - half)); pile.Melt(Ellipsoid(p - new Vector3(0, tip + .14f, back), new(.060f, .12f, .060f)) - .010f * Cos(6 * Atan2(p.Z - back, p.X)), Part.Gold, .03f); pile.Melt(Capsule(p, new(0, tip + .1f, back), new(0, tip + .42f, back), .022f, .003f), Part.Gold, .02f);
        // Posts at both sides grow into pinnacles.
        var post = new Vector3(x - .665f, y, z - back); float turnt = Regular(new(post.X, post.Z), 8, .062f - .006f * Smooth(.5f, 2.6f, y)); foreach (float ring in (float[])[.62f, 1.10f, 1.72f, 2.30f, 2.62f]) turnt = Min(turnt, Max(Regular(new(post.X, post.Z), 8, .078f), Abs(y - ring) - .022f)); pile.Melt(Max(turnt, Max(.1f - y, y - 2.66f)), Part.OakUp + 7, .006f); float spire = Regular(new(post.X, post.Z), 8, .082f * Math.Clamp((3.36f - y) / .72f, 0, 1)); pile.Melt(Max(spire, Max(2.64f - y, y - 3.37f)) * .95f, Part.OakUp + 8, .006f); pile.Melt(Sphere(post, new(0, 3.39f, 0), .034f), Part.Gold, .01f);
        if (y is > 2.7f and < 3.3f) { float k = Round((y - 2.76f) / .125f), at = 2.76f + k * .125f, r = .092f * (3.40f - at) / .72f; var f = Fold(new(post.X, post.Z), 4, out int _, PI / 4); pile.Melt(Ellipsoid(new(f.X - r, y - at, f.Y), new(.022f, .026f, .018f)), Part.OakUp + 9, .012f); }
        // Arms: they swell forward and end in claws that hold a globe.
        float arm = Bow(s, new(.60f, 1.12f, back), new(.60f, 1.02f, .10f), new(.60f, 1.00f, .44f), .048f, .056f); arm = Min(arm, Bow(s, new(.60f, .53f, .40f), new(.63f, .80f, .30f), new(.60f, .98f, .40f), .052f, .044f)); pile.Melt(arm, Part.OakAlong + 2, .03f); pile.Melt(Sphere(s, new(.60f, .985f, .545f), .072f), Part.Gold, .004f);
        for (int k = 0; k < 4; k++) { float a = (k - 1.5f) * .62f; var d = new Vector3(Sin(a), .55f * Cos(a), 0); pile.Melt(Bow(s, new Vector3(.60f, 1.0f, .43f) + d * .03f, new Vector3(.60f, 1.05f, .55f) + d * .085f, new Vector3(.60f, .985f, .625f) + d * .045f, .021f, .008f), Part.OakAlong + 3, .012f); }
        var side = Max(Max(Abs(x - .60f) - .016f, Abs(y - .76f) - .24f), Abs(z - .04f) - .33f); { float u = (z + .3f) / .13f; float slit = Tracery.Pointed(new((u - Round(u)) * .13f, y), .040f, .86f, .07f); side = Max(side, -Max(slit, .60f - y)); } pile.Melt(side, Part.OakUp + 10, .01f);
        // The ribs.
        if (z < back + .1f) for (int k = 0; k < 6; k++)
        {
            float t = k / 5f, up = 1.05f + 1.75f * t, reach = 1.18f - .42f * t; var a = new Vector3(.05f, up - .18f, back - .13f); var b = new Vector3(reach * .72f, up + .10f + .25f * t, back - .46f); var c = new Vector3(reach, up + .62f + .22f * t, back + .02f); pile.Melt(Bow(s, a, b, c, .052f - .008f * t, .008f, 14), Part.OakUp + 12 + k, .02f);
        }
        if (z < back) for (int k = 0; k < 11; k++) pile.Melt(Ellipsoid(p - new Vector3(0, .72f + k * .20f, back - .115f), new(.072f, .070f, .062f)), Part.OakUp + 18, .025f);
        pile.D = Max(pile.D, -y);
    }

    public static void Carve(Yard yard)
    {
        float[] fine = [9000, 2600, 700]; void Cut(string name, (Field, Func<Vector3, int>) of, Vector3 low, Vector3 high, float cell, float[] levels, float far = .3f) => yard.Cut(name, of, low, high, cell, levels, far: far, edge: .006f);
        Cut("tree", Of(Tree), new(-.56f, 0, -.40f), new(.56f, 1.9f, .40f), .0050f, [16000, 4500, 1000]); Cut("crown", Of(Crown), new(-1.36f, -.12f, -1.36f), new(1.36f, 2.05f, 1.36f), .0062f, [24000, 6000, 1300]);
        Cut("chain", Of(Chain), new(-.03f, 0, -.03f), new(.03f, .5f, .03f), .0032f, [2400, 700, 160]); Cut("brazier", Of(Brazier), new(-.48f, 0, -.48f), new(.48f, 1.18f, .48f), .0056f, [15000, 4000, 900]);
        yard.Cut("buckled", Of(Buckled), new(-1.46f, -.14f, -1.46f), new(1.46f, .46f, 1.46f), .0062f, [20000, 5000], far: .3f, edge: .006f, whole: 400); Cut("links", Of(Links), new(-.17f, -.03f, -.17f), new(.17f, .09f, .17f), .0036f, [3600, 900, 200]);
        for (int i = 0; i < 3; i++) { float r = i == 1 ? .58f : i == 0 ? .44f : .34f; Cut($"hill{i}", Hill(i), new(-r, 0, -r), new(r, .56f, r), .0042f, i == 1 ? [15000, 4000, 900] : fine); }
        Cut("throne", Of(Throne, 3, .0012f), new(-1.26f, 0, -.80f), new(1.26f, 4.0f, .68f), .0080f, [34000, 9000, 2000], .5f);
        yard.Pack("fittings"); yard.Show();
    }
}
