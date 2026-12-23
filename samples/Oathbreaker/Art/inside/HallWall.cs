using System.Numerics;
using MantisProject;
using static System.MathF;
using static Shape;

/// <summary>
/// The hall's inner walls. X runs along the wall, Y up from the floor and Z into the room, with the face at zero. Every wall is laid
/// in courses of 42 cm like the rest of the castle.
/// </summary>
static class HallWall
{
    public const float Row = .42f, Joint = .0035f;
    /// <summary>Distance to the nearest joint of a wall and the stone's number. Stones are a little longer than they are tall and never line up.</summary>
    public static (float Joint, int Stone) Courses(float x, float y, uint seed, float length = .86f)
    {
        int row = (int)Floor(y / Row); float bed = Min(y - row * Row, (row + 1) * Row - y), u = x / length + .5f * (row & 1) + .23f * Hash(row, 9, 0, seed); int i = (int)Floor(u); float End(int k) => k + .42f * (Hash(k, row, 1, seed) - .5f);
        if (u < End(i)) i--; else if (u >= End(i + 1)) i++; return (Min(bed, Min(u - End(i), End(i + 1) - u) * length), 1 + (int)(Hash(i, row, 2, seed) * 199));
    }
    /// <summary>Joints of an opening: long and short stones up the jambs, wedges around the arch.</summary>
    public static (float Joint, int Stone, bool Ring) Quoins(Vector2 p, float q, float half, float spring, float radius, float deep, uint seed)
    {
        int side = p.X < 0 ? 0 : 1;
        if (p.Y <= spring) { int row = (int)Floor(p.Y / Row); float reach = deep + ((row & 1) == 0 ? .22f : 0); return q > reach + .3f ? (9, 0, false) : (Abs(q - reach), 1 + (int)(Hash(row, side, 3, seed) * 199), q < reach); }
        float a = Atan2(p.Y - spring, Abs(p.X) + radius - half) * radius, k = Round(a / .36f); return q > deep + .3f ? (9, 0, false) : (Min(q < deep ? Abs(a - k * .36f) : 9, Abs(q - deep)), 1 + (int)(Hash((int)Floor(a / .36f), side, 4, seed) * 199), q < deep);
    }

    // ---- outlines. First number: into the wall from the opening's edge. Second: out of the wall
    public static readonly Mould Jamb = new Mould(0, -1.2f).To(9, -1.2f).To(9, 0).To(.60f, 0).To(.60f, .045f).Arc(.50f, .045f, .9f).To(.50f, 0).To(.47f, 0).Arc(.36f, -.12f, -.7f).To(.345f, -.13f)
        .Arc(.245f, -.23f, 1.25f).To(.24f, -.26f).Arc(.13f, -.37f, -.75f).To(.115f, -.385f).Arc(.055f, -.445f, 1.1f).To(.045f, -.47f).To(0, -.49f).Close();
    static readonly Mould NicheEdge = new Mould(0, -.5f).To(9, -.5f).To(9, 0).To(.125f, 0).Arc(.085f, -.035f, .8f).To(.080f, -.05f).Arc(.02f, -.105f, -.7f).To(0, -.115f).Close();
    static readonly Mould Bench = new Mould(-1, 0).To(.36f, 0).To(.36f, .10f).Arc(.33f, .14f, -.41f).To(.33f, .355f).Arc(.40f, .405f, -.5f).To(.42f, .415f).Arc(.42f, .485f, .85f).To(.40f, .50f).To(-1, .50f).Close();
    static readonly Mould Course = new Mould(-1, 3.60f).To(0, 3.60f).Arc(.06f, 3.665f, -.41f).To(.06f, 3.685f).Arc(.135f, 3.74f, .8f).To(.150f, 3.755f).To(.150f, 3.79f).To(.02f, 3.87f).To(-1, 3.87f).Close();

    // ---- the dado: a bench, and above it five trefoil niches on little columns
    const float Span = 1.25f, NicheHalf = .515f, NicheSpring = 2.35f, NicheBend = .82f;
    public static float Column(Vector3 p, float foot, float top, float r)
    {
        float l = new Vector2(p.X, p.Z).Length(), y = p.Y; if (l > r + .16f || y < foot - .1f || y > top + .1f) return Max(l - r - .12f, Max(foot - y, y - top));
        float shaft = l - r, b = y - foot, c = top - y; shaft = Min(shaft, Max(Length(l - r - .012f, b - .115f) - .024f, -9)); shaft = Min(shaft, Length(l - r - .030f, b - .055f) - .034f);
        shaft = Min(shaft, Box(new Vector2(Max(Abs(p.X), Abs(p.Z)), b), new(r + .068f, .035f), .006f)); shaft = Min(shaft, Length(l - r - .005f, c - .30f) - .018f);
        // The capital: a bell with eight buds.
        float flare = .062f * Pow(Math.Clamp((.30f - c) / .25f, 0, 1), 1.8f), bell = Max(l - r - flare, Max(c - .30f, .04f - c)); var f = Fold(new(p.X, p.Z), 8, out int _); float bud = Length(f.X - r - .062f, (c - .105f) * .8f, f.Y) - .026f; bud = Min(bud, Capsule(new(f.X, c, f.Y), new(r + .004f, .26f, 0), new(r + .058f, .12f, 0), .010f, .018f));
        shaft = Blend(Min(shaft, bell), bud, .018f); return Min(shaft, Box(new Vector2(Max(Max(Abs(p.X), Abs(p.Z)), (Abs(p.X) + Abs(p.Z)) * .76f), c - .025f), new(r + .080f, .025f), .008f));
    }
    static float Length(float x, float y, float z = 0) => Sqrt(x * x + y * y + z * z);

    static float Dado(Vector3 p, uint s, int niches, out int part)
    {
        float d = Max(p.Z, -.55f - p.Z); part = 0; float reach = niches * Span / 2; int i = (int)Floor(p.X / Span + niches * .5f);
        if (i >= 0 && i < niches && p.Y > .3f && p.Y < 3.6f)
        {
            float x = p.X + reach - (i + .5f) * Span; var at = new Vector2(x, p.Y); float q = Tracery.Pointed(at, NicheHalf, NicheSpring, NicheBend), edge = NicheEdge.At(q, p.Z);
            var l = new Vector2(Abs(x), p.Y - NicheSpring); float foil = Min(Min(Circle(l, new(0, .37f), .255f), Circle(l, new(.235f, .045f), .245f)), l.Y < 0 ? l.X - .478f : 9);
            float back = p.Z + .30f, cusp = Meet(p.Z + .13f, -foil, .02f); d = q < .13f ? Min(Max(edge, -.55f - p.Z), Min(back, Max(cusp, q - .05f))) : d;
            // A little carved flower in the corners between the arches.
            var c = new Vector2(Abs(x) - Span / 2, p.Y - 3.27f); if (c.Length() < .2f) { var f = Fold(c, 6, out int _); float petal = Ellipsoid(new(f.X - .075f, f.Y, p.Z), new(.062f, .036f, .034f)); petal = Min(petal, Sphere(new(c.X, c.Y, p.Z), default, .032f)); d = Blend(d, petal, .012f); }
            else if (q < 0 && Abs(p.Z + .3f) < .03f) part = 3;
        }
        float k = Math.Clamp(Round(p.X / Span + niches * .5f), 0, niches); float column = Column(new(p.X + reach - k * Span, p.Y, p.Z - .005f), .50f, NicheSpring, .062f); if (column < d) { d = column; part = 1; }
        float bench = Bench.At(p.Z, p.Y); if (bench < d) { d = Blend(d, bench, .01f); part = 2; }
        float cap = Course.At(p.Z, p.Y); if (cap < d) { d = Blend(d, cap, .008f); part = 2; }
        return d;
    }

    /// <summary>The lowest 4.2 m of a wall.</summary>
    public static (Field, Func<Vector3, int>) Foot(int seed, float half, int niches)
    {
        uint s = (uint)seed * 211 + 5;
        return (p =>
        {
            float box = Max(Abs(p.X) - half, Max(-p.Y, p.Y - 4.2f)); if (box > .1f) return box; float d = Dado(p, s, niches, out int part); if (Abs(d) > .1f) return Max(d, box);
            var (joint, stone) = Courses(p.X, p.Y, s); if (part == 1) (joint, stone) = (9, 3); else if (part == 2) joint = Min(joint, 9); var q = p + new Vector3(stone * 3.7f, 0, seed); float full = d;
            if (part != 1) { d += .004f * (Hash(stone, seed) - .5f); d = Min(Meet(d, Joint - joint, .014f), full + .012f); }
            d += Dressing(q, s, .0014f) + Chips(q, joint, .034f, .46f, s); float nose = Min(Length(p.Z - .42f, p.Y - .45f), Length(p.Z - .15f, p.Y - 3.77f)); d += 1.1f * Chips(p, nose * .5f, .05f, .55f, s + 5) + .8f * Chips(p + new Vector3(seed), part == 1 ? .02f : 9, .03f, .30f, s + 6);
            // The bench is worn hollow where people have waited for the count.
            if (part == 2 && p.Y < .6f) d += .016f * Smooth(.05f, .3f, p.Z) * Smooth(.2f, .7f, Noise(new(p.X * 1.1f, 0, seed), s) + .5f);
            return Max(d, box);
        }, p => { Dado(p, s, niches, out int part); if (part == 1) return 200; var (joint, stone) = Courses(p.X, p.Y, s); return joint < .0033f ? 0 : stone; });
    }

    /// <summary>Wall between two heights, around the side window if it has one.</summary>
    public static (Field, Func<Vector3, int>) Face(int seed, float half, float low, float high, bool window)
    {
        uint s = (uint)seed * 173 + 9;
        (float Joint, int Stone) Lines(Vector3 p)
        {
            var (joint, stone) = Courses(p.X, p.Y, s); if (!window) return (joint, stone); float q = Tracery.Pointed(new(p.X, p.Y), Tracery.Half, Tracery.Spring, Tracery.Bend); var (edge, own, ring) = Quoins(new(p.X, p.Y), q, Tracery.Half, Tracery.Spring, Tracery.Bend, .72f, s);
            if (own == 0) return (joint, stone); if (!ring) return (Min(joint, edge), stone); float bed = Abs(p.Y - Row * Round(p.Y / Row)); return (p.Y > Tracery.Spring ? edge : Min(edge, bed), own);
        }
        return (p =>
        {
            float box = Max(Abs(p.X) - half, Max(low - p.Y, p.Y - high)); if (box > .1f) return box; float d = Max(p.Z, -.55f - p.Z);
            if (window)
            {
                float q = Tracery.Pointed(new(p.X, p.Y), Tracery.Half, Tracery.Spring, Tracery.Bend); if (q < .75f) d = Jamb.At(q, p.Z);
                // Slim shafts stand in the hollow of the jamb and carry the roll of the arch.
                if (p.Y < Tracery.Spring + .02f && p.Y > 4.7f && q > -.2f && q < .6f) { d = Min(d, Column(new(q - .295f, p.Y, p.Z + .20f), 4.98f, Tracery.Spring, .068f)); }
                float slope = (p.Y - Tracery.Sill - .02f + .92f * (p.Z + .5f)) * .736f, sill = Max(slope, Max(p.Z - .055f, p.Y - Tracery.Sill - .1f)); sill = Max(sill, q - .62f); d = Min(d, Max(sill, -1.2f - p.Z)); d = Min(d, Max(Max(Abs(p.Y - 4.48f) - .055f, p.Z - .095f), q - .70f));
            }
            if (Abs(d) > .1f) return Max(d, box); var (joint, stone) = Lines(p); var at = p + new Vector3(stone * 3.7f, 0, seed); float full = d; d += .005f * (Hash(stone, seed) - .5f); d = Min(Meet(d, Joint - joint, .014f), full + .013f);
            return Max(d + Dressing(at, s, .0014f) + Chips(at, joint, .034f, .48f, s) + 1.3f * Chips(at, joint + .015f, .10f, .24f, s + 3), box);
        }, p => { var (joint, stone) = Lines(p); return joint < .0033f ? 0 : stone; });
    }

    /// <summary>The bars of a window, in front of its glass. Some are cracked and one has lost a piece.</summary>
    public static (Field, Func<Vector3, int>) Net(Tracery holes, Func<Vector2, float> rim, float thick, int seed, float low = -99, float high = 99)
    {
        uint s = (uint)seed * 97 + 2;
        return (p =>
        {
            var at = new Vector2(p.X, p.Y); float edge = Max(rim(at), Max(low - p.Y, p.Y - high)); if (edge > .1f || Abs(p.Z) > thick + .1f) return Max(edge, Abs(p.Z) - thick); float d = Tracery.Bars(holes.At(at), p.Z, thick);
            float bed = Abs(p.Y - .84f * Round(p.Y / .84f)); d = Max(d, .0015f - bed * .8f - Max(0, -d) * .2f); return Max(d + Dressing(p, s, .0010f) + .7f * Chips(p, Abs(Abs(p.Z) - thick * .9f) + .006f, .030f, .40f, s), edge);
        }, p => 1 + (int)(Hash((int)Floor(p.Y / .84f), (int)Floor(p.X / 1.1f), 0, s) * 90));
    }

    // ---- the two ends of the nave
    const float DoorHalf = 2.5f, DoorSpring = 3.6f, DoorBend = 3.6f, RoseTall = 12;
    static readonly Mould DoorJamb = new Mould(0, -1.1f).To(9, -1.1f).To(9, 0).To(1.20f, 0).To(1.20f, .06f).Arc(1.06f, .06f, .9f).To(1.06f, 0).To(1.02f, 0).Arc(.90f, -.10f, -.7f).To(.86f, -.10f).To(.86f, -.13f).Arc(.60f, -.37f, -.35f).To(.56f, -.37f).To(.52f, -.41f)
        .Arc(.30f, -.62f, -.35f).To(.26f, -.62f).To(.22f, -.66f).Arc(.10f, -.72f, .5f).To(0, -.80f).Close();
    static readonly Mould RoseEdge = new Mould(0, -1.2f).To(9, -1.2f).To(9, 0).To(.66f, 0).To(.66f, .06f).Arc(.52f, .06f, .9f).To(.52f, 0).To(.49f, 0).Arc(.37f, -.12f, -.7f).To(.35f, -.13f).Arc(.24f, -.24f, 1.25f).To(.235f, -.27f).Arc(.13f, -.38f, -.75f).To(.115f, -.39f).Arc(.04f, -.46f, 1.1f).To(0, -.48f).Close();

    /// <summary>The wall around the great door, from the floor up to 8.4 m, its eastern half.</summary>
    public static (Field, Func<Vector3, int>) Door(int seed)
    {
        uint s = (uint)seed * 173 + 9; float Q(Vector3 p) => Tracery.Pointed(new(p.X, p.Y), DoorHalf, DoorSpring, DoorBend);
        (float Joint, int Stone) Lines(Vector3 p)
        {
            var (joint, stone) = Courses(p.X, p.Y, s); float q = Q(p); if (q > 1.75f) return (joint, stone); int row = (int)Floor(p.Y / Row), side = p.X < 0 ? 0 : 1, ring = q < .56f ? 0 : q < .86f ? 1 : 2; float edge = Min(Abs(q - .56f), Abs(q - .86f)), bed = Min(p.Y - row * Row, (row + 1) * Row - p.Y);
            if (p.Y < DoorSpring) { float reach = 1.28f + ((row & 1) == 0 ? .24f : 0); return q > reach ? (Min(joint, q - reach), stone) : (Min(Min(edge, bed), reach - q), 1 + (int)(Hash(row, side, ring + 3, s) * 199)); }
            float a = Atan2(p.Y - DoorSpring, Abs(p.X) + DoorBend - DoorHalf) * DoorBend / .40f + ring * .5f; if (q > 1.28f) return (Min(joint, q - 1.28f), stone); return (Min(Min(edge, Abs(a - Round(a)) * .4f), 1.28f - q), 1 + (int)(Hash((int)Floor(a), side, ring + 4, s) * 199));
        }
        return (p =>
        {
            float box = Max(Max(-p.X, p.X - 8), Max(-p.Y, p.Y - 8.4f)); if (box > .1f) return box; float q = Q(p), d = q < 1.4f ? DoorJamb.At(q, p.Z) : Max(p.Z, -.55f - p.Z); bool shaft = false;
            if (p.Y < DoorSpring + .02f && q < 1.1f) foreach (var (at, z) in ((float, float)[])[(.42f, -.50f), (.73f, -.235f), (.975f, -.005f)]) { float c = Column(new(q - at, p.Y, p.Z - z + .02f), .42f, DoorSpring, .082f); if (c < d) { d = c; shaft = true; } }
            // The foot runs around everything.
            float foot = Max(Min(d - .055f, 9), p.Y - .42f + .3f * Max(0, .02f - Abs(p.Y - .42f))); d = Min(d, Max(d - .05f, p.Y - .40f)); _ = foot; if (Abs(d) > .1f) return Max(d, box);
            var (joint, stone) = Lines(p); if (shaft && p.Y > .42f) joint = 9; var u = p + new Vector3(stone * 3.7f, 0, seed); float full = d; d += .005f * (Hash(stone, seed) - .5f); d = Min(Meet(d, Joint - joint, .014f), full + .013f);
            return Max(d + Dressing(u, s, .0014f) + Chips(u, joint, .034f, .48f, s) + 1.3f * Chips(u, joint + .015f, .10f, .24f, s + 3) + Chips(p, .02f, .045f, .28f, s + 6), box);
        }, p => { var (joint, stone) = Lines(p); return joint < .0033f ? 0 : stone; });
    }

    /// <summary>The wall around the rose, its eastern half.</summary>
    public static (Field, Func<Vector3, int>) Eye(int seed, float low, float high)
    {
        uint s = (uint)seed * 173 + 9;
        (float Joint, int Stone) Lines(Vector3 p)
        {
            var (joint, stone) = Courses(p.X, p.Y, s); float q = Length(p.X, p.Y - RoseTall) - Tracery.Rose, a = Atan2(p.Y - RoseTall, p.X) * Tracery.Rose / .42f; if (q > .78f) return (Min(joint, q - .78f), stone); return (Min(Abs(a - Round(a)) * .42f, .78f - q), 1 + (int)(Hash((int)Floor(a), 5, 4, s) * 199));
        }
        return (p =>
        {
            float box = Max(Max(-p.X, p.X - 8), Max(low - p.Y, p.Y - high)); if (box > .1f) return box; float q = Length(p.X, p.Y - RoseTall) - Tracery.Rose, d = q < .85f ? RoseEdge.At(q, p.Z) : Max(p.Z, -.55f - p.Z);
            // Small flowers ride in the outer hollow.
            if (q > .3f && q < .6f) { var c = Fold(new(p.X, p.Y - RoseTall), 48, out int k, Tau / 96); var f = Fold(c - new Vector2(Tracery.Rose + .435f, 0), 4, out int _, PI / 4); float bud = Ellipsoid(new(f.X - .052f, f.Y, p.Z + .035f), new(.055f, .034f, .032f)); bud = Min(bud, Sphere(new(c.X - Tracery.Rose - .435f, c.Y, p.Z + .015f), default, .026f)); if (Hash(k, 3, 0, s) > .12f) d = Blend(d, bud, .012f); }
            if (Abs(d) > .1f) return Max(d, box); var (joint, stone) = Lines(p); var u = p + new Vector3(stone * 3.7f, 0, seed); float full = d; d += .005f * (Hash(stone, seed) - .5f); d = Min(Meet(d, Joint - joint, .014f), full + .013f);
            return Max(d + Dressing(u, s, .0014f) + Chips(u, joint, .034f, .48f, s) + 1.3f * Chips(u, joint + .015f, .10f, .24f, s + 3), box);
        }, p => { var (joint, stone) = Lines(p); return joint < .0033f ? 0 : stone; });
    }

    // ---- underfoot
    /// <summary>Four metres of floor in worn slabs. The rows run along X, and the edges fit any other tile. One slab in some tiles covers a grave.</summary>
    public static (Field, Func<Vector3, int>) Slabs(int seed, bool grave)
    {
        uint s = (uint)seed * 131 + 77; const float Side = 1;
        (float Joint, int Stone, Vector2 At, Vector2 Half) Lines(float x, float z)
        {
            if (grave && x is > -1 and < 1 && z is > -.5f and < .5f) return (Min(1 - Abs(x), .5f - Abs(z)), 7, new(x, z), new(1, .5f));
            int row = (int)Floor(z / Side + .5f); float edge = .5f - Abs(z / Side - row), at = -2; row = (row + 8) % 4 == 2 && z < 0 ? -2 : row; int i = 0;
            // The row on the seam is split between two tiles, so it has no joint of its own along the edge.
            while (true) { float next = at + .70f + .75f * Hash(i, row == -2 ? 2 : row, 5, s); if (next > 1.45f) next = 2; if (x < next || next >= 2) return (Min(edge * Side, Min(x - at, next - x)), 10 + (row + 3) * 20 + i, new(x - (at + next) / 2, z - row * Side), new((next - at) / 2, .5f)); at = next; i++; }
        }
        return (p =>
        {
            float box = Max(Max(Abs(p.X), Abs(p.Z)) - 2.004f, -.12f - p.Y); if (Max(box, p.Y) > .1f) return Max(box, p.Y); var (joint, stone, at, half) = Lines(Math.Clamp(p.X, -1.9999f, 1.9999f), Math.Clamp(p.Z, -1.9999f, 1.9999f)); float rim = 2 - Max(Abs(p.X), Abs(p.Z));
            float calm = Smooth(0, .12f, rim), lift = calm * (.007f * (Hash(stone, seed, 1) - .6f) + .004f * at.X / half.X * (Hash(stone, seed, 2) - .5f) + .004f * at.Y / half.Y * (Hash(stone, seed, 3) - .5f)), d = p.Y - lift, full = d;
            var q = p + new Vector3(stone * 2.9f, 0, seed * 5); d += .006f * calm * Smooth(-.2f, .6f, Noise(new(p.X * .7f, 0, p.Z * .7f + seed * 9), s)); d = Min(Meet(d, .004f - joint, .020f), full + .016f);
            // Some slabs have cracked under their load.
            if (Hash(stone, seed, 7) > .66f) { var (near, next, _) = Cells(new(p.X * .8f + seed, stone * 3.3f, p.Z * .8f), s); d = Min(Meet(d, .0016f - (next - near) * .42f - .004f * Noise(p * 9, s), .008f), full + .012f); }
            if (stone == 7 && grave)
            {
                // A border, a long cross and a sword, cut a centimetre deep and half walked away.
                float border = Abs(Box(at, new(.90f, .41f), .02f)) - .010f, cross = Min(Min(Box(at - new Vector2(.02f, 0), new(.66f, .022f)), Box(at - new Vector2(.34f, 0), new(.022f, .25f))), Abs(Circle(at, new(.34f, 0), .15f)) - .018f), cut = Min(border, cross); d += .010f * Smooth(.006f, -.008f, cut) * Smooth(-.75f, .25f, Noise(p * 2.3f, s + 4));
            }
            return Max(d + Dressing(q, s, .0010f) + .8f * Chips(q, joint, .036f, .5f, s) + Chips(q, joint + .02f, .11f, .20f, s + 3), box);
        }, p => { var (joint, stone, _, _) = Lines(Math.Clamp(p.X, -1.9999f, 1.9999f), Math.Clamp(p.Z, -1.9999f, 1.9999f)); return joint < .0038f && p.Y > -.03f ? 0 : stone; });
    }

    static readonly Mould Tread = new Mould(-1, -1).To(0, -1).To(0, .285f).Arc(.040f, .325f, -.5f).To(.045f, .333f).Arc(.045f, .392f, .85f).To(.035f, .40f).To(-1, .40f).Close();
    /// <summary>The three steps under the throne, their eastern half. Z runs from the back wall toward the hall.</summary>
    public static (Field, Func<Vector3, int>) Dais(int seed)
    {
        uint s = (uint)seed * 19 + 4;
        (float Joint, int Stone, float D) Tier(Vector3 p, int k)
        {
            float wide = 6 - k - .045f, deep = 8 - k - .045f, plan = Box(new Vector2(p.X, p.Z - deep / 2 + 4), new(wide, deep / 2 + 4), .03f), y = p.Y - .4f * k, d = Tread.At(plan, y); if (plan < -.9f) d = y - .4f;
            // Edge stones all around, slabs inside.
            float across = p.Z - deep > p.X - wide ? p.X : p.Z, u = across / 1.15f + .37f * k, joint = plan > -.62f ? Min(Abs(u - Round(u)) * 1.15f, Abs(plan + .62f)) : 9; int stone = 1 + k * 60 + ((int)Floor(u) + 8) * 2 + (across == p.X ? 1 : 0);
            if (Abs(p.X - wide - (p.Z - deep)) < 2 && plan > -.62f && p.X > wide - .62f && p.Z > deep - .62f) { joint = Min(Min(p.X - wide + .62f, p.Z - deep + .62f) is var c && c > 0 ? c : 9, 9); stone = 55 + k * 60; }
            if (plan <= -.62f) { var (j, own) = Flags(p.X, p.Z, s + (uint)k); joint = Min(j, Abs(plan + .62f)); stone = own; }
            return (joint, stone, d);
        }
        static (float, int) Flags(float x, float z, uint s) { int row = (int)Floor(z / .9f); float u = x / 1.2f + .5f * (row & 1) + .5f; return (Min(Min(z - row * .9f, (row + 1) * .9f - z), Abs(u - Round(u)) * 1.2f), 181 + (int)(Hash((int)Floor(u), row, 6, s) * 18)); }
        (float Joint, int Stone, float D) All(Vector3 p) { var best = Tier(p, 0); for (int k = 1; k < 3; k++) { var t = Tier(p, k); if (t.D < best.D) best = t; } return best; }
        return (p =>
        {
            float box = Max(-p.Y, Max(-p.X, -p.Z)); if (box > .1f) return box; var (joint, stone, d) = All(p); if (Abs(d) > .1f) return Max(d, box); float full = d; var q = p + new Vector3(stone * 2.7f, 0, 0); d += .004f * (Hash(stone, seed) - .5f); d = Min(Meet(d, .003f - joint, .012f), full + .012f);
            float up = p.Y - .4f * Floor(p.Y / .4f - .02f), nose = Abs(up - .40f); d += Dressing(q, s, .0010f) + Chips(q, joint, .034f, .5f, s) + 1.2f * Chips(p, nose * .7f + .01f, .05f, .42f, s + 2);
            // Four hundred years of feet, up the middle.
            return Max(d + .012f * Bell(p.X, 1.4f) * Smooth(.30f, .40f, up), box);
        }, p => { var (joint, stone, _) = All(p); return joint < .0028f ? 0 : stone; });
    }
}
