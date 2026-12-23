using System.Numerics;
using MantisProject;
using static System.MathF;
using static Shape;

/// <summary>
/// The crypt under the chapel, older and rougher than everything above it: short pillars, a low groined vault, walls full of graves.
/// Wall pieces run along X, their face at zero looks along +Z.
/// </summary>
static class Crypt
{
    static float Length(float x, float y, float z = 0) => Sqrt(x * x + y * y + z * z);

    // ---- rough masonry. Rows differ in height, and every piece continues the rows of its neighbour
    static readonly float[] Rows = [0, .27f, .47f, .76f, .97f, 1.22f, 1.41f, 1.70f, 1.94f, 2.17f, CryptPlan.Storey];
    /// <summary>The nearest joint and the stone's number. The stones that lie across the seam between two pieces are alike in all of them.</summary>
    static (float Joint, int Stone) Lay(float x, float y, uint seed)
    {
        int storey = (int)Floor(y / CryptPlan.Storey); float v = y - storey * CryptPlan.Storey; int row = 0; while (row < 9 && v >= Rows[row + 1]) row++; float bed = Min(v - Rows[row], Rows[row + 1] - v), u = (x / CryptPlan.Module + .5f); u -= Floor(u); int line = row + storey * 10, n = 4 + (int)(Hash(line, 1, 0, seed) * 2.4f);
        float End(int k) => k <= 0 || k >= n ? (k <= 0 ? 0 : 1) + .055f + .07f * Hash(line, 2) : (k + .55f * (Hash(line, k, 3, seed) - .5f)) / n + .05f; int at = (int)(u * n); if (u < End(0)) return (Min(bed, Min(End(0) - u, 1) * CryptPlan.Module), 1 + (int)(Hash(line, 7) * 190));
        while (at > 0 && u < End(at)) at--; while (at < n - 1 && u >= End(at + 1)) at++; return (Min(bed, Min(u - End(at), End(at + 1) - u) * CryptPlan.Module), at == n - 1 ? 1 + (int)(Hash(line, 7) * 190) : 1 + (int)(Hash(line, at, 4, seed) * 190));
    }
    /// <summary>What a rough stone adds to a flat face: it bulges in its middle, stands out by its own amount, and the mortar has washed out.</summary>
    static float Rough(float d, float joint, int stone, Vector3 p, uint s, float amount = 1)
    {
        if (d > .09f || d < -.09f) return d; var q = p + new Vector3(stone * 2.7f, 0, stone * 1.3f); float bulge = .014f * Smooth(0, .085f, joint) + .016f * (Hash(stone, 5) - .5f) + .010f * Noise(q * 3.4f, s), groove = .020f * Smooth(.012f, .002f, joint);
        return d - amount * (bulge - groove) + Dressing(q, s, .0028f) + Chips(q, joint, .040f, .55f, s);
    }

    // ---- walls
    /// <summary>A plain piece of wall, one storey tall. Some stones have gone and left holes.</summary>
    public static (Field, Func<Vector3, int>) Plain(int seed)
    {
        uint s = (uint)seed * 131 + 3;
        return (p =>
        {
            float box = Max(Abs(p.X) - 1.004f, Max(-p.Y - .004f, p.Y - CryptPlan.Storey - .004f)); if (box > .1f) return box; var (joint, stone) = Lay(p.X, p.Y, s); float d = Max(p.Z, -.45f - p.Z); bool gone = Hash(stone, 77, 0, s) < .035f && Abs(p.X) < .8f; if (gone) d = Max(d, Min(p.Z + .11f, .03f - joint)); return Max(Rough(d, joint, stone, p, s), box);
        }, p => { var (joint, stone) = Lay(p.X, p.Y, s); return joint < .0045f ? 0 : stone; });
    }

    /// <summary>The free end of a wall, seventy centimetres wide, of stones that reach right through it.</summary>
    public static (Field, Func<Vector3, int>) End(int seed)
    {
        uint s = (uint)seed * 137 + 7; const float half = .35f, tall = 2 * CryptPlan.Storey;
        (float, int) Look(Vector3 p) { int storey = (int)Floor(Math.Clamp(p.Y, 0, tall - .01f) / CryptPlan.Storey); float v = p.Y - storey * CryptPlan.Storey; int row = 0; while (row < 9 && v >= Rows[row + 1]) row++; int line = row + storey * 10; float bed = Min(v - Rows[row], Rows[row + 1] - v), cut = (Hash(line, 3, 0, s) - .5f) * .30f; bool one = Hash(line, 4, 0, s) < .4f; return (one ? bed : Min(bed, Abs(p.X - cut)), 1 + (int)(Hash(line, one || p.X < cut ? 5 : 6, 0, s) * 190)); }
        return (p => { float box = Max(-p.Y - .004f, p.Y - tall); if (box > .1f) return box; var (joint, stone) = Look(p); float d = Meet(Abs(p.X) - half, p.Z, .025f); d = Max(d, -.30f - p.Z); return Max(Rough(d, joint, stone, p, s, .8f), box); }, p => { var (joint, stone) = Look(p); return joint < .0045f ? 0 : stone; });
    }

    /// <summary>The wall beside the lower steps that stand free in the room. It rises with them toward +X, under a sloping cap.</summary>
    public static (Field, Func<Vector3, int>) Cheek(int seed)
    {
        uint s = (uint)seed * 149 + 9; const float half = CryptPlan.CheekHalf, thick = .15f;
        float Shape(Vector3 p, out float joint, out int stone)
        {
            (joint, stone) = Lay(p.X, p.Y, s); float line = CryptPlan.CheekLow + (p.X + half) * .5f, over = (p.Y - line) * .894f; joint = Min(joint, Abs(over + .13f)); float d = Max(Max(Abs(p.Z) - thick, over + .13f), Abs(p.X) - half); d = Rough(d, joint, stone, p, s, .8f);
            // The cap: long stones with a rounded top, and a block to end them.
            float cap = Meet(Max(Abs(over + .065f) - .065f, Abs(p.X) - half), Abs(p.Z) - thick - .035f, .05f), run = (p.X + half) / .78f, k = Round(run); cap += .012f * Smooth(.012f, .003f, Abs(run - k) * .78f) + Dressing(p, s, .0018f) + Chips(p, Length(over, Abs(p.Z) - thick - .035f), .06f, .6f, s);
            float block = Extrude(Box(new Vector2(p.X + half - .11f, p.Z), new(.21f, .21f), .02f), p.Y, 0, .72f, .02f); block = Min(block, Max(Max(Abs(p.X + half - .11f), Abs(p.Z)) - .21f + (p.Y - .72f) * 1.1f, Max(.70f - p.Y, p.Y - .90f)) * .67f) + Dressing(p, s, .0018f) + 1.2f * Chips(p, Length(Max(Abs(p.X + half - .11f), Abs(p.Z)) - .21f, p.Y - .72f), .06f, .6f, s + 2);
            if (cap < d) { d = cap; joint = 9; stone = 40 + (int)Floor(run); } if (block < d) { d = block; joint = 9; stone = 60; } return Max(d, -p.Y);
        }
        return (p => Shape(p, out _, out _), p => { Shape(p, out float joint, out int stone); return joint < .0045f ? 0 : stone; });
    }

    static float Niche(Vector2 p, float sill) { float half = CryptPlan.ShelfHalf, tall = CryptPlan.ShelfTall; var q = p - new Vector2(0, sill); return Max(Box(q - new Vector2(0, tall / 2), new(half, tall / 2), .015f), q.Length() < 5 ? Circle(q, new(0, tall - 1.9f), 1.9f) : 9); }
    /// <summary>Three shelves for the dead. What closes them differs: 0 open, 1 a whole slab, 2 half a slab, 3 rough stones.</summary>
    public static (Field, Func<Vector3, int>) Graves(int seed, int[] closed)
    {
        uint s = (uint)seed * 157 + 11; float tall = 2 * CryptPlan.Storey, deep = CryptPlan.ShelfDeep;
        float Shape(Vector3 p, out int stone, out float joint, out bool slab)
        {
            (joint, stone) = Lay(p.X, p.Y, s); slab = false; float d = Max(p.Z, -.75f - p.Z), q = 9; int k = 0; for (int i = 0; i < 3; i++) { float n = Niche(new(p.X, p.Y), CryptPlan.Shelves[i]); if (n < q) (q, k) = (n, i); }
            // A lintel of one long stone, and a sill that sticks out.
            float sill = CryptPlan.Shelves[k], top = sill + CryptPlan.ShelfTall; if (q < .20f && p.Y > top - .06f) { float lintel = Box(new Vector2(p.X, p.Y - top - .04f), new(.94f, .095f)); if (lintel < 0) { stone = 191 + k; joint = Min(-lintel, Max(q, 0) + .03f); } else joint = Min(joint, lintel); }
            if (p.Z < -.02f && q < .03f) joint = 9; d = Carve(d, Max(q, -deep - p.Z), .012f); d = Rough(d, joint, stone, p, s, p.Z < -.04f ? .5f : 1);
            float ledge = Box(new Vector3(p.X, p.Y - sill + .035f, p.Z + .27f), new(.90f, .042f, .335f), .010f) + Dressing(p, s, .002f) + Chips(p, Length(p.Z - .065f, Abs(p.Y - sill + .035f) - .042f), .05f, .6f, s); if (ledge < d) { d = ledge; stone = 195 + k; joint = 9; slab = true; }
            if (closed[k] == 0 || q > .06f) return d;
            var c = new Vector2(p.X, p.Y - sill - CryptPlan.ShelfTall / 2);
            if (closed[k] == 3)
            {
                // Walled up in a hurry with whatever was at hand.
                var (near, next, id) = Cells(new(p.X * 5.2f, p.Y * 7.5f, 3 + k), s); float gap = (next - near) * .075f, own = p.Z + .055f - .05f * (id % 97 / 97f), fill = Max(Max(q, own - .02f * Smooth(0, .05f, gap) + .03f * Smooth(.012f, 0, gap)), -.30f - p.Z) + .006f * Noise(p * 14, s + 4); if (id % 11 == 0) fill = Max(fill, p.Z + .20f); if (fill < d) { d = fill; stone = gap < .006f ? 0 : 1 + (int)(id % 180); joint = 9; slab = true; } return d;
            }
            // A slab with a cross, its arms split at the ends, and lines of letters that damp has eaten.
            float plate = Max(q + .008f, Abs(p.Z + .045f) - .028f); float arms = Min(Box(c - new Vector2(-.52f, 0), new(.013f, .165f)), Box(c - new Vector2(-.52f, .045f), new(.095f, .012f))); for (int e = -1; e <= 1; e += 2) { arms = Min(arms, Abs(Circle(c, new(-.52f + e * .110f, .045f), .020f)) - .006f); arms = Min(arms, Abs(Circle(c, new(-.52f, .180f * e), .018f)) - .006f); }
            float text = 9; if (Abs(c.X - .13f) < .46f && Abs(c.Y) < .14f) { float line = Round(c.Y / .075f), x = c.X / .034f, y = c.Y - line * .075f; int letter = (int)Floor(x); if (Hash(letter, (int)line, k, s) > .16f) { float u = (x - letter - .5f) * .034f; int kind = (int)(Hash(letter, (int)line, k + 9, s) * 5); text = Max(Abs(y) - .022f, kind switch { 0 => Abs(u) - .003f, 1 => Abs(u - y * .35f) - .003f, 2 => Abs(Length(u, y) - .013f) - .003f, 3 => Min(Abs(u + .008f), Min(Abs(u - .008f), Abs(y))) - .003f, _ => Min(Abs(u + .006f), Max(Abs(Abs(y) - .017f), -u - .006f)) - .003f }); } }
            float worn = .5f + .5f * Noise(p * 4.5f, s + 8); plate = Meet(plate, -Max(Min(arms, text), .017f + .004f * worn * 2 - Abs(p.Z + .045f)), .003f); if (closed[k] == 2) { float crack = c.X * .8f + c.Y * 1.3f + .05f * Noise(p * 9, s) + .02f * Noise(p * 31, s) + .06f; plate = Meet(plate, crack, .008f); }
            plate += Dressing(p, s, .0014f) + Chips(p, Max(-q - .008f, 0), .05f, .5f, s + 1); if (plate < d) { d = plate; stone = 180 + k; joint = 9; slab = true; } return d;
        }
        return (p => { float box = Max(Abs(p.X) - 1.004f, Max(-p.Y - .004f, p.Y - tall)); return box > .1f ? box : Max(Shape(p, out _, out _, out _), box); }, p => { Shape(p, out int stone, out float joint, out bool slab); return joint < .0045f && !slab ? 0 : stone; });
    }

    /// <summary>A grave of honour: a round arch two metres wide, deep enough for a chest of stone.</summary>
    public static (Field, Func<Vector3, int>) Recess(int seed)
    {
        uint s = (uint)seed * 167 + 13; const float half = .86f, spring = 1.35f, deep = .92f, tall = 2 * CryptPlan.Storey;
        float Shape(Vector3 p, out int stone, out float joint)
        {
            (joint, stone) = Lay(p.X, p.Y, s); float q = p.Y > spring ? Circle(new(p.X, p.Y), new(0, spring), half) : Abs(p.X) - half, d = Max(p.Z, -1.1f - p.Z);
            if (q < .30f && q > -.05f) { bool arch = p.Y > spring; float a = arch ? Atan2(p.Y - spring, p.X) : 0, k = Round(a / (PI / 11) - .5f) + .5f; if (q < .26f) { joint = arch ? Min(Abs(a - Round(a / (PI / 11)) * PI / 11) * (half + .1f), .26f - q) : Min(joint, .26f - q); if (arch) stone = 60 + (int)k; } else joint = Min(joint, q - .26f); }
            d = Carve(d, Max(q, -deep - p.Z), .02f); float roll = Length(q - .055f, p.Z + .005f) - .045f; if (p.Y > .02f) d = Blend(d, roll, .012f); float band = Max(Abs(q - .235f) - .025f, p.Z - .040f); d = Blend(d, band, .02f);
            // Dogtooth between the two mouldings.
            float run = q is > .08f and < .22f ? (p.Y > spring ? Atan2(p.Y - spring, p.X) * (half + .145f) : p.Y * Sign(p.X)) / .105f : 0; if (run != 0) { float u = (run - Round(run)) * .105f; d = Min(d, (Abs(u) + Abs(q - .145f) + (p.Z - .030f) * 1.1f - .030f) * .56f); }
            return Rough(d, joint, stone, p, s, q < .27f ? .35f : 1);
        }
        return (p => { float box = Max(Abs(p.X) - 1.004f, Max(-p.Y - .004f, p.Y - tall)); return box > .1f ? box : Max(Shape(p, out _, out _), box); }, p => { Shape(p, out int stone, out float joint); return joint < .0045f ? 0 : stone; });
    }

    /// <summary>The doorway at the foot of the stairs, half as deep as its wall. The door's middle is at zero, and the piece reaches further on one side.</summary>
    public static (Field, Func<Vector3, int>) Door(int seed, float west, float east, float tall)
    {
        uint s = (uint)seed * 173 + 17; const float half = CryptPlan.DoorHalf, spring = CryptPlan.DoorSpring;
        float Shape(Vector3 p, out int stone, out float joint)
        {
            (joint, stone) = Lay(p.X + .3f, p.Y, s); float q = p.Y > spring ? Circle(new(p.X, p.Y), new(0, spring), half) : Abs(p.X) - half; float step = Smooth(0, .001f, .22f - q), d = Max(p.Z, -.505f - p.Z);
            // Two orders: the inner one stands back.
            float inner = Max(-q, p.Z + .24f), outer = Max(.24f - q, p.Z); d = Max(Min(inner, Max(outer, -q)), -.505f - p.Z);
            if (q < .62f) { bool arch = p.Y > spring; float a = arch ? Atan2(p.Y - spring, p.X) : 0; int n = q < .24f ? 13 : 15; if (q < .60f) { float edge = Min(Abs(q - .24f), .60f - q); joint = arch ? Min(Abs(a - Round(a / (PI / n)) * PI / n) * (half + q), edge) : Min(joint, edge); if (arch) stone = 60 + (int)Floor(a / (PI / n)) + n; else if (q > 0) stone = 100 + (int)Floor(p.Y / .3f) + (p.X > 0 ? 20 : 0) + (q < .24f ? 40 : 0); } else joint = Min(joint, q - .60f); }
            float roll = Length(q - .035f, p.Z + .275f) - .040f, lip = Length(q - .275f, p.Z + .035f) - .045f; if (p.Y > .30f) d = Blend(d, Min(roll, lip), .014f);
            // Imposts under the arch, and beasts' teeth around it.
            float post = Max(Max(Abs(p.Y - spring + .06f) - .06f, q - .66f), Max(p.Z - .05f, q < .24f ? p.Z + .19f : -9)); post = Max(post, -q - .05f); if (post < d) { d = Blend(d, post, .01f); joint = 9; stone = 199; }
            if (p.Y > spring + .03f && q is > .30f and < .60f) { float run = Atan2(p.Y - spring, p.X) * 11 / PI * 1.5f; float u = (run - Round(run)) * PI / 16.5f * (half + .43f); d = Min(d, (Abs(u) * .9f + Abs(q - .44f) + (p.Z - .055f) * 1.1f - .055f) * .56f); }
            return Rough(d, joint, stone, p, s, q < .61f ? .35f : 1);
        }
        return (p => { float box = Max(Max(west - p.X, p.X - east) - .004f, Max(-p.Y - .1f, p.Y - tall)); return box > .1f ? box : Max(Shape(p, out _, out _), box); }, p => { Shape(p, out int stone, out float joint); return joint < .0045f ? 0 : stone; });
    }

    // ---- pillars and vault
    /// <summary>A pillar as thick as it is short. Number 1 has grooves that wind around it.</summary>
    public static (Field, Func<Vector3, int>) Pier(int kind)
    {
        uint s = (uint)kind * 41 + 19; const float top = CryptPlan.Spring;
        return (p =>
        {
            float l = Length(p.X, p.Z), y = p.Y; if (l > .95f) return l - .8f; float side = Max(Abs(p.X), Abs(p.Z)), a = Atan2(p.Z, p.X), swell = .012f * Sin((y - .3f) / 1.1f * PI), r = .335f + swell;
            float shaft = l - r; if (kind == 1 && y is > .42f and < 1.36f) { float turn = (a * 8 / Tau + y * 3.1f) % 1; if (turn < 0) turn++; float u = Abs(turn - .5f) * Tau * r / 8 * .82f; float ends = Smooth(.42f, .47f, y) * Smooth(1.36f, 1.31f, y); shaft += .034f * ends * (1 - Smooth(.012f, .062f, u)); shaft *= .85f; }
            float joint = Min(Abs(y - .60f), Abs(y - 1.02f)); shaft += .010f * Smooth(.012f, .002f, joint); float d = Max(shaft, Max(.2f - y, y - 1.5f));
            // Plinth with a claw at each corner, then the ring of the base.
            float plinth = Extrude(Box(new Vector2(p.X, p.Z), new(.50f, .50f), .01f), y, -.12f, .17f, .02f); d = Min(d, plinth); d = Blend(d, Length(Max(l - .37f, 0), y - .24f) - .072f, .012f); d = Blend(d, Length(Max(l - .335f, 0), y - .355f) - .040f, .010f); var corner = new Vector3(Abs(p.X) - .40f, y - .185f, Abs(p.Z) - .40f); var c = Turn(new(corner.X, corner.Z), PI / 4); d = Blend(d, Ellipsoid(new(c.X + .02f, corner.Y, c.Y), new(.13f, .06f, .055f)), .03f);
            // A cushion: a ball cut to a square.
            d = Blend(d, Length(l - r - .012f, y - 1.385f) - .030f, .008f); float ball = Max(Ellipsoid(p - new Vector3(0, 1.80f, 0), new(.62f, .43f, .62f)), Max(side - .455f, y - 1.76f)); ball = Max(ball, 1.40f - y); if (ball < .1f) { float shield = Abs(Circle(new(side == Abs(p.X) ? p.Z : p.X, y), new(0, 1.72f), .29f)) - .010f; ball = Meet(ball, -Max(shield, Max(.445f - side, y - 1.735f)), .004f); } d = Blend(d, ball, .010f);
            float slab = Extrude(Box(new Vector2(p.X, p.Z), new(.52f, .52f), .01f), y, 1.755f, top, .012f); slab = Max(slab, (side - .455f + (1.755f - y) * .9f) * .74f); d = Min(d, slab); float arris = Min(Length(side - .52f, y - top + .02f), Length(side - .50f, y - .15f));
            return d + Dressing(p, s, .0022f) + 1.2f * Chips(p, arris, .055f, .62f, s) + Chips(p, joint, .035f, .5f, s + 2) + .006f * Noise(p * 5, s);
        }, p => p.Y < .29f ? 1 : p.Y < .60f ? 2 : p.Y < 1.02f ? 3 : p.Y < 1.36f ? 4 : 5);
    }

    /// <summary>One quarter of a bay's vault, from its middle to a pillar.</summary>
    public static (Field, Func<Vector3, int>) Shell(float halfZ, int seed)
    {
        uint s = (uint)seed * 53 + 23; const float halfX = CryptPlan.HalfX, rise = CryptPlan.Rise, foot = CryptPlan.Spring;
        // Rows run along each barrel, and the row's number counts up from the pillar.
        (float Void, float Joint, int Stone) Look(Vector3 p)
        {
            float a = halfX - CryptPlan.Corner, b = halfZ - CryptPlan.Corner, y = p.Y - foot; float Barrel(float x, float w) => y < 0 ? Abs(x) - w : Ellipsoid(new(x, y, 0), new(w, rise, 1e4f)); float ex = Barrel(p.X, a), ez = Barrel(p.Z, b); bool alongZ = ex < ez; float at = alongZ ? p.X / a : p.Z / b, run = alongZ ? p.Z : p.X, w = alongZ ? a : b, around = Atan2(Max(y, 0) / rise, Abs(at)) * (w + rise) * .5f + Min(y, 0);
            const float Row = .245f; float rows = around / Row; int row = (int)Floor(rows); float along = run / .52f + .5f * (row & 1) + .35f * Hash(row, 6, alongZ ? 1 : 0, s); int k = (int)Floor(along); float cut = .34f * (Hash(k, row, 2, s) - .5f); if (along - k < cut) k--; else if (along - k - 1 > .34f * (Hash(k + 1, row, 2, s) - .5f)) k++;
            float left = along - k - .34f * (Hash(k, row, 2, s) - .5f), right = k + 1 + .34f * (Hash(k + 1, row, 2, s) - .5f) - along; float joint = Min(Min(rows - row, row + 1 - rows) * Row, Min(left, right) * .52f); joint = Min(joint, Max(Abs(ex - ez), .02f)); return (Min(ex, ez), Max(joint, 0), 1 + (row * 13 + k * 5 + (alongZ ? 97 : 0) & 0x7fff) % 195);
        }
        return (p =>
        {
            float box = Max(Max(-p.X, p.X - halfX) - .004f, Max(Max(-p.Z, p.Z - halfZ) - .004f, Max(foot - p.Y - .002f, p.Y - foot - rise - .16f))); if (box > .12f) return box; var (hollow, joint, stone) = Look(p); float d = -hollow; if (Abs(d) < .09f) d = Rough(d, joint, stone, p, s, .9f); return Max(d, box);
        }, p => { var (_, joint, stone) = Look(p); return joint < .0045f ? 0 : stone; });
    }

    /// <summary>Half of a flat arch between two pillars: X runs from the crown to the pillar's middle.</summary>
    public static (Field, Func<Vector3, int>) Band(float half, int seed)
    {
        uint s = (uint)seed * 59 + 29; const float deep = CryptPlan.BandDeep, rise = CryptPlan.Rise - deep, wide = CryptPlan.BandHalf; float a = half - CryptPlan.Corner - deep;
        (float, float, int) Look(Vector3 p) { float y = p.Y - CryptPlan.Spring; float under = -(y < 0 ? Abs(p.X) - a : Ellipsoid(new(p.X, y, 0), new(a, rise, 1e4f))); float t = Atan2(Max(y, 0) / rise, p.X / a), n = Round((a + rise) * .5f * PI / 2 / .36f), k = t / (PI / 2) * n; return (under, Abs(k - Round(k)) * .36f, 1 + ((int)Floor(k) * 7 + seed * 31) % 190); }
        return (p =>
        {
            float box = Max(Max(-p.X, p.X - half), Max(CryptPlan.Spring - p.Y - .002f, p.Y - CryptPlan.Spring - rise - .30f)); if (box > .12f) return box; var (under, joint, stone) = Look(p); float d = Meet(Max(under, -(-under + .45f)), Abs(p.Z) - wide + .006f * (Hash(stone, seed) - .5f), .018f);
            if (Abs(d) < .08f) { var q = p + new Vector3(stone * 1.9f, 0, 0); d += .013f * Smooth(.014f, .002f, joint) - .008f * (Hash(stone, 3, seed) - .5f) + Dressing(q, s, .0022f) + 1.1f * Chips(q, Min(joint, Length(under, Abs(p.Z) - wide)), .055f, .55f, s); } return Max(d, box);
        }, p => { var (_, joint, stone) = Look(p); return joint < .005f ? 0 : stone; });
    }

    // ---- floor and steps
    /// <summary>Two metres of old paving. It has sunk where the water stands.</summary>
    public static (Field, Func<Vector3, int>) Paving(int seed)
    {
        uint s = (uint)seed * 61 + 31; float[] rows = seed % 2 == 0 ? [-1, -.42f, .28f, 1] : [-1, -.52f, -.02f, .55f, 1];
        (float, int) Look(Vector3 p) { int r = 0; while (r < rows.Length - 2 && p.Z >= rows[r + 1]) r++; float bed = Min(p.Z - rows[r], rows[r + 1] - p.Z); int n = 2 + (int)(Hash(r, 1, seed, 5) * 1.99f); float End(int k) => k <= 0 ? -1 : k >= n ? 1 : -1 + 2 * (k + .5f * (Hash(r, k, seed, 6) - .5f)) / n; int i = 0; while (i < n - 1 && p.X >= End(i + 1)) i++; return (Max(0, Min(bed, Min(p.X - End(i), End(i + 1) - p.X))), 1 + (r * 17 + i * 41 + seed * 23) % 190); }
        return (p =>
        {
            float box = Max(Abs(p.X), Abs(p.Z)) - 1.002f; if (box > .1f) return box; var (joint, stone) = Look(p); float R(int k) => Hash(stone, k, seed, 9) - .5f; float up = .016f * R(1) + .012f * R(2) * p.X + .012f * R(3) * p.Z - .010f * (1 - Smooth(0, .10f, joint)) + .010f * Noise(new Vector3(p.X, 0, p.Z) * 2.2f + new Vector3(stone), s) - .006f; up -= .030f * Smooth(.014f, .003f, joint);
            // A few slabs have cracked through.
            float crack = Abs(Noise(new Vector3(p.X * 1.3f, 3, p.Z * 1.3f) + new Vector3(seed * 5), s + 6)); if (stone % 3 == 0) up -= .016f * Smooth(.022f, .004f, crack); float d = Max(p.Y - up, -.12f - p.Y); return Max(d * .95f + Dressing(p, s, .0022f) + Chips(p, joint, .045f, .60f, s), box);
        }, p => { var (joint, stone) = Look(p); return joint < .008f && p.Y < -.012f ? 0 : stone; });
    }
    /// <summary>One step that a thousand funerals have hollowed. It rises toward -Z, its top at zero.</summary>
    public static (Field, Func<Vector3, int>) Step(float half, int stones, int seed)
    {
        uint s = (uint)seed * 67 + 37; float End(int k) => k <= 0 ? -half : k >= stones ? half : -half + 2 * half * (k + .3f * (Hash(k, seed, 1, 3) - .5f)) / stones; int At(float x) { int i = 0; while (i < stones - 1 && x >= End(i + 1)) i++; return i; }
        return (p =>
        {
            int i = At(p.X); float joint = Min(i == 0 ? 9 : p.X - End(i), i == stones - 1 ? 9 : End(i + 1) - p.X), worn = .020f * Bell(p.X, half * .55f) * Smooth(-CryptPlan.Tread, .02f, p.Z) + .008f * (Hash(i, seed, 2, 3) - .5f); var q = p + new Vector3(i * 3.1f, 0, 0); float nose = p.Z - .022f + .010f * Noise(p * new Vector3(3, 1, 1), s) + .006f * (Hash(i, seed, 7, 3) - .5f);
            float d = Meet(p.Y + worn, nose, .030f); d = Max(d, Max(-CryptPlan.Riser - .10f - p.Y, -CryptPlan.Tread - .05f - p.Z)); d += .014f * Smooth(.010f, .002f, joint) + Dressing(q, s, .0024f) + Chips(q, Min(joint, Length(p.Y + worn, nose)), .055f, .60f, s); return Max(d, Abs(p.X) - half - .02f);
        }, p => 1 + At(p.X) * 37 + seed * 7);
    }

    // ---- the chests of stone and wood
    static float Hall(float x, float y, float half, float spring) => y > spring ? Circle(new(x, y), new(0, spring), half) : Abs(x) - half;
    /// <summary>A chest of stone, open at the top, with mourners in arches along its sides. Nobody has left them a face.</summary>
    public static (Field, Func<Vector3, int>) Chest(int seed)
    {
        uint s = (uint)seed * 71 + 41;
        return (p =>
        {
            float x = Abs(p.X), z = Abs(p.Z); var plan = new Vector2(p.X, p.Z); float body = Extrude(Box(plan, new(1.00f, .37f), .01f), p.Y, .10f, .74f, .008f), foot = Extrude(Box(plan, new(1.07f, .44f), .01f), p.Y, -.04f, .09f, .014f), slope = Max(Box(plan, new(1.07f, .44f)) + (p.Y - .09f) * 1.0f, Max(.07f - p.Y, p.Y - .17f)) * .7f, rim = Extrude(Box(plan, new(1.045f, .415f), .01f), p.Y, .665f, .74f, .020f);
            if (p.Y is > .16f and < .68f && p.Y - .16f < 9)
            {
                bool side = z - .37f > x - 1.00f; float along = side ? p.X : p.Z, face = side ? z - .37f : x - 1.00f, step = side ? .285f : .37f, k = side ? Math.Clamp(Round(along / step - .5f), -3, 2) + .5f : Math.Clamp(Round(along / step - .5f), -1, 0) + .5f, u = along - k * step; float arch = Hall(u, p.Y, step * .40f, .47f); arch = Max(arch, .185f - p.Y);
                body = Carve(body, Max(arch, -.050f - face), .006f); body = Blend(body, Max(Abs(Hall(u, p.Y, step * .40f + .016f, .47f)) - .008f, Max(Abs(face) - .010f, .185f - p.Y)), .006f);
                // A hooded figure, hands together, head bowed.
                var q = new Vector3(u * (side ? 1 : .80f), p.Y - .19f, face + .046f); float lean = .010f * Sin(k * 2.7f + seed), robe = Ellipsoid(q - new Vector3(0, .10f, 0), new(.060f - .012f * q.Y * 4, .19f, .034f)); robe += .0035f * Cos(q.X * 260 + k) * Smooth(.22f, .05f, q.Y); float hood = Ellipsoid(q - new Vector3(lean, .285f, .008f), new(.032f, .040f, .032f)); hood = Carve(hood, Ellipsoid(q - new Vector3(lean, .275f, .046f), new(.020f, .027f, .020f)), .006f); float arms = Capsule(q with { X = Abs(q.X) }, new(.045f, .20f, .012f), new(.004f, .185f, .040f), .015f, .011f); body = Blend(body, Max(Blend(Blend(robe, hood, .018f), arms, .012f), -q.Y), .008f);
            }
            float d = Min(Min(body, foot), Min(slope, rim)); d = Max(d, -Extrude(Box(plan, new(.90f, .275f), .03f), p.Y, .16f, 2)); float arris = Min(Length(Box(plan, new(1.045f, .415f)), p.Y - .73f), Length(Box(plan, new(1.07f, .44f)), p.Y - .08f)); return d + Dressing(p, s, .0014f) + 1.2f * Chips(p, arris, .06f, .60f, s) + .003f * Noise(p * 7, s);
        }, _ => 1 + seed);
    }
    /// <summary>A knight of the order in stone on his own grave: hands folded over a sword, a beast under his feet, the face cut away.</summary>
    public static (Field, Func<Vector3, int>) Knight(int seed)
    {
        uint s = (uint)seed * 73 + 43;
        return (p =>
        {
            var plan = new Vector2(p.X, p.Z); float slab = Extrude(Box(plan, new(1.07f, .44f), .01f), p.Y, 0, .115f, .012f); slab = Max(slab, (Box(plan, new(1.07f, .44f)) + (.045f - p.Y) * 1.1f + .045f) * .7f); float groove = Length(Box(plan, new(.985f, .355f)), p.Y - .115f) - .009f; slab = Max(slab, -groove); if (p.Y < .02f && Box(plan, new(.86f, .24f)) > .05f) return slab + Dressing(p, s, .0014f);
            var q = p - new Vector3(0, .115f, 0); var m = q with { Z = Abs(q.Z) }; float d = Box(q - new Vector3(-.80f, .045f, 0), new(.135f, .048f, .20f), .042f) - .006f * Cos(q.Z * 60) * Bell(q.X + .80f, .1f);
            // Head in a hood of mail, chest under a surcoat, legs in mail.
            float mail = .0022f * Sin(q.X * 260) * Cos(q.Z * 260 + 1.2f * Sin(q.X * 130)); float head = Ellipsoid(q - new Vector3(-.80f, .175f, 0), new(.125f, .105f, .098f)); float torn = q.Y - .238f + .030f * Noise(q * 26, s) + .18f * (q.X + .8f) * (q.X + .8f); head = Meet(head + mail, torn, .006f);
            float neck = Capsule(q, new(-.70f, .13f, 0), new(-.62f, .10f, 0), .085f, .10f) + mail, chest = Ellipsoid(q - new Vector3(-.40f, .085f, 0), new(.30f, .115f, .215f)), hips = Ellipsoid(q - new Vector3(-.06f, .075f, 0), new(.24f, .10f, .185f)); float body = Blend(chest, hips, .08f), folds = .010f * Sin(q.Z * 52 + 2.2f * Sin(q.X * 5)) * Smooth(-.30f, .30f, q.X); float skirt = Max(Ellipsoid(q - new Vector3(.22f, .055f, 0), new(.30f, .105f, .20f)), q.X - .42f + .015f * Sin(q.Z * 60)); body = Blend(body, skirt, .06f) + folds; body = Blend(body, Max(Length(q.Y - .10f - .09f * Cos(q.Z * 5), q.X + .10f) - .020f, Abs(q.Z) - .19f), .012f);
            float legs = Min(Capsule(m, new(.30f, .065f, .085f), new(.60f, .060f, .080f), .070f, .056f), Capsule(m, new(.60f, .060f, .080f), new(.86f, .050f, .075f), .054f, .040f)) + mail; float feet = Capsule(m, new(.86f, .055f, .075f), new(.90f, .155f, .088f), .042f, .026f); float knees = Ellipsoid(m - new Vector3(.58f, .105f, .080f), new(.055f, .035f, .050f));
            float arms = Min(Capsule(m, new(-.56f, .11f, .205f), new(-.30f, .10f, .245f), .062f, .050f), Capsule(m, new(-.30f, .10f, .245f), new(-.40f, .215f, .050f), .048f, .034f)) + mail; float hands = Ellipsoid(q - new Vector3(-.44f, .245f, 0), new(.085f, .040f, .034f)); hands = Meet(hands, q.X + .46f + .04f * Noise(q * 20, s + 2) - 4 * (.26f - q.Y) * .1f - .03f, .01f) is var cut && cut > hands ? hands : hands;
            d = Blend(d, head, .010f); d = Blend(d, neck, .02f); d = Blend(d, body, .012f); d = Blend(d, legs, .012f); d = Blend(d, feet, .02f); d = Blend(d, knees, .012f); d = Blend(d, arms, .014f); d = Blend(d, hands, .010f);
            // The sword lies along the legs, the shield on his arm.
            float blade = Max(Box(new Vector2(q.Y - .185f + .10f * (q.X + .1f), q.Z), new(.010f, .028f * (1.05f - .3f * q.X)), .004f), Max(-.18f - q.X, q.X - .74f)) * .95f; d = Blend(d, Min(blade, Min(Box(q - new Vector3(-.19f, .205f, 0), new(.013f, .013f, .115f), .008f), Min(Capsule(q, new(-.19f, .205f, 0), new(-.32f, .222f, 0), .013f, .013f), Sphere(q, new(-.345f, .225f, 0), .026f)))), .006f);
            var h = q - new Vector3(-.16f, .115f, .285f); h = new(h.X, h.Y * .80f + h.Z * .60f, h.Z * .80f - h.Y * .60f); float heater = Max(Abs(h.Z) - .13f * Sqrt(Math.Clamp((.30f - h.X) / .44f, 0, 1)) - .002f, Max(-.17f - h.X, h.X - .30f)), plate = Max(heater, Abs(h.Y + 1.1f * h.Z * h.Z) - .014f) * .85f; plate = Min(plate, Max(Abs(heater + .012f) - .008f, Abs(h.Y + 1.1f * h.Z * h.Z - .012f) - .009f) * .85f); plate = Min(plate, Max(Max(Min(Abs(h.Z), Abs(h.X + .02f)) - .012f, heater), Abs(h.Y + 1.1f * h.Z * h.Z - .012f) - .008f) * .85f); d = Blend(d, plate, .010f);
            // A hound that has waited with him.
            float hound = Ellipsoid(q - new Vector3(.985f, .060f, 0), new(.060f, .065f, .175f)); hound = Blend(hound, Ellipsoid(q - new Vector3(.975f, .105f, .165f), new(.042f, .042f, .055f)), .03f); hound = Blend(hound, Ellipsoid(q - new Vector3(.94f, .085f, .205f), new(.036f, .024f, .022f)), .02f); hound = Blend(hound, Capsule(q, new(.99f, .14f, .15f), new(1.0f, .10f, .185f), .010f, .018f), .01f); hound = Blend(hound, Capsule(q, new(.98f, .03f, -.13f), new(.92f, .02f, -.03f), .018f, .010f), .02f); d = Blend(d, hound, .015f);
            return Blend(slab, Max(d, -q.Y), .010f) * .92f + Dressing(p, s, .0014f) + Chips(p, Length(Box(plan, new(1.07f, .44f)), p.Y - .09f), .06f, .55f, s) + .9f * Chips(q, .02f, .045f, .34f, s + 3);
        }, _ => 1 + seed);
    }
    /// <summary>A lid shaped like a low roof with a cross along its ridge. It broke when somebody pushed it aside.</summary>
    public static (Field, Func<Vector3, int>) Lid(int seed)
    {
        uint s = (uint)seed * 79 + 47;
        return (p =>
        {
            var plan = new Vector2(p.X, p.Z); float q = Box(plan, new(1.07f, .44f)), roof = Max((p.Y - .10f + (Abs(p.Z) - .42f) * .34f) * .94f, (p.Y - .10f + (Abs(p.X) - 1.05f) * .60f) * .85f), d = Max(Max(q, roof), -p.Y); d = Max(d, (q + (.045f - p.Y) * 1.0f + .035f) * .7f); float top = p.Y - .10f + (Abs(p.Z) - .42f) * .34f; float cross = Min(Max(Abs(p.Z) - .030f, Abs(p.X) - .92f), Max(Abs(p.X + .42f) - .030f, Abs(p.Z) - .33f)); cross = Min(cross, Abs(Circle(plan, new(-.42f, 0), .17f)) - .022f); d = Blend(d, Max(cross, Abs(top - .008f) - .016f), .010f);
            return d + Dressing(p, s, .0016f) + 1.3f * Chips(p, Length(q, p.Y - .08f), .07f, .62f, s) + .010f * Smooth(.018f, .003f, Abs(p.X * .9f + p.Z * .35f - .28f + .06f * Noise(p * 6, s)));
        }, p => p.X * .9f + p.Z * .35f - .28f > 0 ? 3 : 1);
    }

    /// <summary>A box of oak boards, narrow at the feet, that stands on its own or leans against a wall. X runs from head to feet.</summary>
    public static void Coffin(Vector3 p, Pile pile)
    {
        float wide = p.X < -.45f ? .24f + (p.X + 1.0f) * .22f : .361f - (p.X + .45f) * .125f, z = Abs(p.Z); float outer = Max((z - wide) * .98f, Abs(p.X) - 1.0f), wall = Max(outer, Max(-p.Y, p.Y - .44f)); wall = Max(wall, -Max(outer + .024f, .026f - p.Y)); float board = Abs(p.Y / .148f - Round(p.Y / .148f)) * .148f; wall += .004f * Smooth(.005f, .001f, board);
        pile.Add(p.Y < .026f ? wall : wall, Abs(p.X) > .976f ? Part.OakAcross + 3 + (int)(p.Y / .148f) : Part.OakAcross + (int)(p.Y / .148f) + (p.Z > 0 ? 6 : 12)); foreach (float x in (float[])[-.82f, -.10f, .74f]) { float band = Max(Max(Abs(outer - .002f) - .0045f, Abs(p.X - x) - .022f), Max(-p.Y, p.Y - .43f)); pile.Melt(band, Part.Iron + 1, .002f); float rivet = 9; for (int k = 0; k < 3; k++) rivet = Min(rivet, Length(p.X - x, p.Y - .08f - k * .14f, outer - .005f) - .010f); pile.Melt(rivet, Part.Iron, .003f); }
        // Rotten cloth over the edge, and dark earth inside.
        float earth = Max(Max(outer + .020f, p.Y - .10f - .035f * Noise(p * 7) - .012f * Noise(p * 23)), .02f - p.Y); pile.Add(earth * .8f, Part.Leather + 1);
    }
    public static void CoffinLid(Vector3 p, Pile pile)
    {
        float wide = p.X < -.45f ? .25f + (p.X + 1.0f) * .22f : .371f - (p.X + .45f) * .125f, outer = Max((Abs(p.Z) - wide) * .98f, Abs(p.X) - 1.012f); float rise = .050f * Smooth(0, -.10f, outer), top = p.Y - .022f - rise; float d = Max(outer, Max(top, -p.Y + rise * .6f - .001f)) * .85f; float seam = Abs(p.Z / .19f - Round(p.Z / .19f)) * .19f; d += .005f * Smooth(.005f, .001f, seam); pile.Add(d, Part.OakAcross + 18 + (int)Round(p.Z / .19f + 3)); float cross = Min(Max(Abs(p.Z) - .016f, Abs(p.X - .05f) - .62f), Max(Abs(p.X + .32f) - .016f, Abs(p.Z) - .17f)); pile.Melt(Max(cross, Abs(top) - .010f), Part.Iron + 2, .003f); foreach (float x in (float[])[-.82f, .74f]) pile.Melt(Max(Max(Abs(p.X - x) - .020f, outer), Abs(top) - .006f), Part.Iron + 1, .002f);
    }

    /// <summary>Roots of the thorn that grows over the graves have found their way through the vault. They hang from Y zero.</summary>
    public static Action<Vector3, Pile> Roots(int seed, int count, float reach, float tall)
    {
        uint s = (uint)seed * 83 + 53; var lines = new List<(Vector3 A, Vector3 B, float Ra, float Rb)>();
        void Grow(Vector3 at, Vector3 way, float r, float length, int depth, int id)
        {
            int steps = Math.Max(2, (int)(length / .07f)); for (int i = 0; i < steps; i++)
            {
                float R(int k) => Hash(id * 97 + i, k, depth, s) - .5f; way = Vector3.Normalize(way + new Vector3(R(1), .55f * R(2) - .10f, R(3)) * .72f); var next = at + way * .07f; float thin = Max(.0034f, r * (1 - .82f * (i + 1f) / steps)); lines.Add((at, next, Max(.0034f, r * (1 - .82f * i / steps)), thin)); if (depth < 2 && R(4) > .19f) Grow(next, Vector3.Normalize(way + new Vector3(R(5), -.1f, R(6)) * 2.2f), thin * .62f, length * (.30f + .3f * (R(7) + .5f)), depth + 1, id * 13 + i + 1); at = next;
            }
        }
        for (int i = 0; i < count; i++) { float R(int k) => Hash(i, k, 77, s); float r = Sqrt(R(1)) * reach, a = R(2) * Tau; Grow(new(r * Cos(a), .05f, r * Sin(a)), Vector3.Normalize(new(R(3) - .5f, -1.4f, R(4) - .5f)), .007f + .017f * R(5) * R(6), tall * (.35f + .65f * R(7)), 0, i + 1); }
        return (p, pile) => { float d = 99; int id = 0; for (int i = 0; i < lines.Count; i++) { var (a, b, ra, rb) = lines[i]; float far = Vector3.DistanceSquared(p, a); float bound = Max(d, .02f) + .10f; if (far > bound * bound) continue; float c = Capsule(p, a, b, ra, rb); if (c < d) (d, id) = (c, i); } if (d > 9) foreach (var (a, _, _, _) in lines) d = Min(d, Max(.05f, Vector3.Distance(p, a) - .09f)); pile.Add(d + .0014f * Noise(p * 90, s), Part.OakUp + 20 + id % 6); };
    }

    // ---- everything together
    static readonly float[] WallLevels = [15000, 3600, 700], PlainLevels = [6500, 1700, 380], Big = [26000, 7000, 1500], Small = [5000, 1400, 320];
    public static void Stones(Yard yard)
    {
        Func<Vector3, Vector3, bool> Back(float deep) => (p, n) => p.Z < .02f - deep || Abs(p.X) > .99f && Abs(n.X) > .8f || Abs(p.X) > .996f && p.Z < -.04f || Abs(n.Y) > .8f && (p.Y < .01f || Abs(p.Y - CryptPlan.Storey) < .01f || p.Y > 2 * CryptPlan.Storey - .02f);
        for (int i = 0; i < 3; i++) yard.Cut($"crypt_wall{i}", Plain(i + 1), new(-1, 0, -.45f), new(1, CryptPlan.Storey, .06f), .0125f, PlainLevels, far: .4f, hidden: Back(.45f));
        int[][] closed = [[0, 1, 0], [2, 0, 3], [0, 3, 1]]; for (int i = 0; i < 3; i++) yard.Cut($"crypt_graves{i}", Graves(i + 1, closed[i]), new(-1, 0, -.75f), new(1, 2 * CryptPlan.Storey, .08f), .0115f, WallLevels, hidden: Back(.75f));
        yard.Cut("crypt_recess", Recess(1), new(-1, 0, -1.1f), new(1, 2 * CryptPlan.Storey, .10f), .0115f, WallLevels, hidden: Back(1.1f));
        yard.Cut("crypt_door", Door(1, -1.72f, 2.40f, 6), new(-1.72f, 0, -.51f), new(2.40f, 6, .10f), .0125f, Big, hidden: (p, n) => p.Z < -.49f && n.Z < -.6f || p.X < -1.70f || p.X > 2.38f || p.Y > 5.98f);
        yard.Cut("crypt_end", End(1), new(-.38f, 0, -.30f), new(.38f, 2 * CryptPlan.Storey, .04f), .0125f, PlainLevels, far: .4f, hidden: (p, n) => p.Z < -.28f || p.Y > 2 * CryptPlan.Storey - .02f); yard.Cut("crypt_cheek", Cheek(1), new(-CryptPlan.CheekHalf - .12f, 0, -.24f), new(CryptPlan.CheekHalf, CryptPlan.CheekLow + 2 * CryptPlan.CheekHalf * .5f, .24f), .0125f, [12000, 3200, 700], far: .5f, hidden: (p, n) => p.Y < .01f || p.X > CryptPlan.CheekHalf - .01f);
        for (int i = 0; i < 2; i++) yard.Cut($"crypt_pier{i}", Pier(i), new(-.56f, 0, -.56f), new(.56f, CryptPlan.Spring, .56f), .0085f, [17000, 4200, 900], hidden: (p, n) => p.Y > CryptPlan.Spring - .01f && n.Y > .8f || p.Y < .01f);
        foreach (var (name, half, seed) in ((string, float, int)[])[("short", CryptPlan.Short, 1), ("long", CryptPlan.Long, 2)])
        {
            yard.Cut($"crypt_vault_{name}", Shell(half, seed), new(0, CryptPlan.Spring, 0), new(CryptPlan.HalfX, CryptPlan.Spring + CryptPlan.Rise + .1f, half), .0170f, [16000, 4000, 800], edge: .03f, hidden: (p, n) => p.Y > CryptPlan.Spring + CryptPlan.Rise + .07f || p.X < .01f && n.X < -.8f || p.Z < .01f && n.Z < -.8f || p.X > CryptPlan.HalfX - .01f && n.X > .8f || p.Z > half - .01f && n.Z > .8f);
            yard.Cut($"crypt_band_{name}", Band(half, seed), new(0, CryptPlan.Spring, -.32f), new(half, CryptPlan.Spring + CryptPlan.Rise + .16f, .32f), .0115f, [6500, 1700, 380], hidden: (p, n) => p.X < .01f || p.X > half - .01f);
        }
        for (int i = 0; i < 4; i++) yard.Cut($"crypt_floor{i}", Paving(i + 1), new(-1, -.12f, -1), new(1, .03f, 1), .0110f, [5200, 1300, 260], hidden: (p, n) => p.Y < -.07f || Max(Abs(p.X), Abs(p.Z)) > .998f && Abs(n.Y) < .3f);
        for (int i = 0; i < 2; i++) { yard.Cut($"crypt_step{i}", Step(1.5f, 4, i + 1), new(-1.52f, -.28f, -.40f), new(1.52f, .01f, .04f), .0095f, [4200, 1100, 240], hidden: (p, n) => p.Y < -.25f || p.Z < -.37f || Abs(p.X) > 1.51f); yard.Cut($"crypt_stair{i}", Step(1, 2, i + 5), new(-1.02f, -.28f, -.40f), new(1.02f, .01f, .04f), .0095f, [3000, 800, 180], hidden: (p, n) => p.Y < -.25f || p.Z < -.37f || Abs(p.X) > 1.01f); }
        yard.Cut("crypt_chest", Chest(1), new(-1.08f, 0, -.45f), new(1.08f, .75f, .45f), .0078f, Big, far: .5f, hidden: (p, _) => p.Y < .005f); yard.Cut("crypt_knight", Knight(1), new(-1.08f, 0, -.45f), new(1.08f, .42f, .45f), .0072f, Big, far: .3f, hidden: (p, _) => p.Y < .005f); yard.Cut("crypt_lid", Lid(1), new(-1.08f, 0, -.45f), new(1.08f, .27f, .45f), .0090f, [8000, 2200, 500], hidden: (p, _) => p.Y < .005f);
        yard.Pack("crypt"); yard.Show();
    }
    /// <summary>What lies about in the crypt: bones, wood and roots, all of the small things' material.</summary>
    public static void Leavings(Yard yard)
    {
        (Field, Func<Vector3, int>) Bone(Field f, uint seed) => (p => { float d = f(p); return d > .05f ? d : d + .0009f * Noise(p * 60, seed) + .0006f * Noise(p * 140, seed + 1); }, p => Part.Bone + (int)(Hash((int)Floor(p.X * 9), (int)Floor(p.Y * 9), (int)Floor(p.Z * 9), seed) * 12));
        yard.Cut("skull", Bone(p => Bones.Skull(p - new Vector3(0, .098f, 0), false), 1), new(-.09f, 0, -.12f), new(.09f, .21f, .11f), .0030f, [7000, 1800, 420], far: .12f, edge: .004f); yard.Cut("skull_jaw", Bone(p => Bones.Skull(p - new Vector3(0, .138f, 0)), 2), new(-.09f, 0, -.12f), new(.09f, .25f, .11f), .0030f, [8000, 2000, 460], far: .12f, edge: .004f); yard.Cut("long_bone", Bone(p => Bones.Long(p - new Vector3(-.22f, .028f, 0), .44f), 3), new(-.25f, -.01f, -.05f), new(.25f, .07f, .06f), .0034f, [1800, 520, 140], far: .1f, edge: .004f);
        for (int i = 0; i < 2; i++) yard.Cut($"rest{i}", Bone(p => Bones.Rest(p, (uint)i + 3), (uint)i + 5), new(-.86f, 0, -.32f), new(.94f, .24f, .32f), .0052f, [24000, 6000, 1300], far: .2f, edge: .006f);
        yard.Cut("scatter0", Bone(Bones.Heap(26, .62f, .02f, .62f, 11), 7), new(-.90f, 0, -.90f), new(.90f, .30f, .90f), .0058f, [13000, 3400, 800], far: .2f, edge: .006f); yard.Cut("scatter1", Bone(Bones.Heap(34, .80f, .05f, .50f, 12), 8), new(-1.08f, 0, -.80f), new(1.08f, .34f, .80f), .0058f, [15000, 3800, 900], far: .2f, edge: .006f);
        yard.Cut("heap", Bone(Bones.Heap(150, .72f, .50f, .55f, 13), 9), new(-1.0f, 0, -.85f), new(1.0f, .85f, .85f), .0072f, [30000, 8000, 1700], far: .4f, edge: .007f); yard.Cut("stack", Bone(Bones.Stack(1, 2.4f, 14), 10), new(-1, 0, -.12f), new(1, 2.4f, .09f), .0082f, [44000, 11000, 2200], far: .25f, edge: .008f, hidden: (p, n) => Abs(p.X) > .995f && Abs(n.X) > .8f);
        yard.Cut("coffin", Fittings.Of(Coffin, 21, .0016f), new(-1.02f, 0, -.38f), new(1.02f, .45f, .38f), .0070f, [11000, 2900, 650], far: .4f, edge: .006f); yard.Cut("coffin_lid", Fittings.Of(CoffinLid, 22, .0016f), new(-1.03f, -.01f, -.39f), new(1.03f, .10f, .39f), .0070f, [6500, 1700, 380], far: .3f, edge: .006f);
        yard.Cut("roots0", Fittings.Of(Roots(1, 16, .30f, 1.7f), 23, 0), new(-.95f, -1.75f, -.95f), new(.95f, .06f, .95f), .0062f, [16000, 4200, 900], far: .15f, edge: .006f); yard.Cut("roots1", Fittings.Of(Roots(2, 9, .18f, 1.1f), 24, 0), new(-.75f, -1.2f, -.75f), new(.75f, .06f, .75f), .0055f, [9000, 2400, 500], far: .15f, edge: .006f);
        yard.Pack("leavings"); yard.Show();
    }
}
