using System.Numerics;
using MantisProject;
using static System.MathF;
using static Shape;

/// <summary>Ribs and shells of the hall's vault. Everything here can fall, so every piece is whole on all sides.</summary>
static class HallVault
{
    // ---- ribs: half of the section, from the middle outward, and down from the shell
    static readonly Mould Slim = new Mould(-.1f, .06f).To(.185f, .06f).To(.185f, -.085f).To(.170f, -.10f).Arc(.090f, -.225f, -.55f).To(.090f, -.245f).To(.105f, -.255f).Arc(.075f, -.375f, .75f).Arc(.018f, -.425f, -.25f).Arc(-.1f, -.440f, 0).Close();
    static readonly Mould Broad = new Mould(-.1f, .06f).To(.30f, .06f).To(.30f, -.13f).Arc(.262f, -.168f, .41f).Arc(.180f, -.262f, -.6f).To(.180f, -.285f).To(.215f, -.292f).Arc(.150f, -.405f, .8f).Arc(.095f, -.455f, -.4f).To(.085f, -.47f).Arc(.055f, -.565f, .5f).To(-.1f, -.575f).Close();
    static readonly Mould Heavy = new Mould(-.1f, .06f).To(.47f, .06f).To(.47f, -.10f).Arc(.42f, -.15f, .41f).Arc(.335f, -.245f, -.55f).To(.335f, -.27f).Arc(.335f, -.37f, 1).Arc(.215f, -.47f, -.5f).To(.215f, -.50f).Arc(.150f, -.63f, .8f).To(.085f, -.65f).To(.085f, -.70f).To(-.1f, -.70f).Close();
    public enum Rib { Slim, Broad, Heavy }
    static Mould Line(Rib rib) => rib switch { Rib.Slim => Slim, Rib.Broad => Broad, _ => Heavy };
    public static float Deep(Rib rib) => rib switch { Rib.Slim => .44f, Rib.Broad => .575f, _ => .70f };
    public static float Wide(Rib rib) => rib switch { Rib.Slim => .185f, Rib.Broad => .30f, _ => .47f };

    /// <summary>
    /// A run of wedge stones along an arc about the origin, centred on the top: X along, Y away from the centre, Z across. The ends are broken unevenly.
    /// With a radius of zero it is a straight upright run from y = 0, its back toward +X.
    /// </summary>
    public static (Field, Func<Vector3, int>) Run(Rib kind, float radius, float length, int stones, int seed)
    {
        var line = Line(kind); uint s = (uint)seed * 57 + 11; float one = length / stones;
        (float U, float V, float W) Local(Vector3 p) => radius > 0 ? (Atan2(p.X, p.Y) * radius, Sqrt(p.X * p.X + p.Y * p.Y) - radius, p.Z) : (p.Y - length / 2, p.X, p.Z);
        return (p =>
        {
            var (u, v, w) = Local(p); float d = line.At(Abs(w), v); float along = Abs(u) - length / 2; if (Max(d, along) > .1f) return Max(d, along);
            float at = u + length / 2, k = Round(at / one), joint = k < .5f || k > stones - .5f ? .5f : Abs(at - k * one); int stone = (int)Floor(at / one); var q = p + new Vector3(stone * 5.7f + seed, 0, 0);
            d += .003f * (Hash(stone, seed, 1) - .5f); float full = d; d = Meet(d, .003f - joint, .014f); d = Min(d, full + .013f);
            d += Dressing(q, s, .0013f) + Chips(q, joint, .030f, .5f, s) + Chips(q, Abs(v + Deep(kind)) * .8f + .01f, .06f, .34f, s + 3);
            return Max(d, along + .004f);
        }, p => { var (u, _, _) = Local(p); float at = u + length / 2, k = Round(at / one); return Abs(at - k * one) < .003f && k > .5f && k < stones - .5f ? 0 : 1 + Math.Clamp((int)Floor(at / one), 0, 200) % 200; });
    }

    /// <summary>The shell over one quarter of a bay, broken along the noise between scattered points. Heights count from the capitals.</summary>
    public static (Field, Func<Vector3, int>) Shell(Vault vault, Vector2[] seeds, int chunk, int seed)
    {
        uint s = (uint)seed * 91 + 7; const float Row = .26f;
        // Along the shell: metres from the springing, over the ribs. Across: metres between the ribs.
        float reach = Sqrt(vault.X * vault.X + vault.Z * vault.Z);
        (int Row, float Bed, float Side) Course(Vector3 p)
        {
            float u = p.X / vault.X, v = p.Z / vault.Z; bool across = v >= u; float low = Math.Clamp(Min(u, v), 0, .9999f), inward = vault.Diagonal.Radius - vault.Diagonal.Half + low * reach;
            float run = vault.Diagonal.Radius * Acos(Math.Clamp(inward / vault.Diagonal.Radius, -1, 1)) / Row; int row = (int)Floor(run); float side = across ? p.Z : p.X;
            return (row + (across ? 1000 : 0), Abs(run - Round(run)) * Row, side / .62f + .5f * (row % 2) + .3f * Hash(row, 3));
        }
        return (p =>
        {
            float x = Max(p.X, 0), z = Max(p.Z, 0), h = vault.Height(x, z), e = .04f, gx = (vault.Height(x + e, z) - vault.Height(Max(0, x - e), z)) / (Min(x, e) + e), gz = (vault.Height(x, z + e) - vault.Height(x, Max(0, z - e))) / (Min(z, e) + e);
            float lean = 1 / Sqrt(1 + gx * gx + gz * gz), under = (p.Y - h) * lean, d = Abs(under - HallPlan.Shell / 2) - HallPlan.Shell / 2;
            // Its own part of the quarter: nearer to its seed than to any other, along a ragged line.
            var wobble = new Vector2(Noise(p * 2.1f, s) + .5f * Noise(p * 5.3f, s + 1) + .22f * Noise(p * 13, s + 2), Noise(p * 2.1f, s + 5) + .5f * Noise(p * 5.3f, s + 6) + .22f * Noise(p * 13, s + 7)) * .22f; var at = new Vector2(p.X, p.Z) + wobble;
            float own = Vector2.Distance(at, seeds[chunk]), part = -9; for (int i = 0; i < seeds.Length; i++) if (i != chunk) part = Max(part, (own * own - Vector2.DistanceSquared(at, seeds[i])) / (2 * Vector2.Distance(seeds[i], seeds[chunk])));
            float edge = Max(Max(-p.X, p.X - vault.X), Max(-p.Z, p.Z - vault.Z)); part = Max(part, edge) + .004f; if (Max(d, part) > .12f) return Max(d, part);
            if (under < .05f && Max(d, part) < .05f)
            {
                var (row, bed, side) = Course(p); float joint = Min(bed, Abs(side - Round(side)) * .62f); int stone = row * 31 + (int)Floor(side); float full = d + .006f * (Hash(stone, seed) - .5f);
                d = Meet(full, .003f - joint, .012f); d = Min(d, full + .011f); var q = p + new Vector3(stone % 17 * 3.1f, 0, 0); d += Dressing(q, s, .0014f) + .8f * Chips(q, joint, .030f, .45f, s);
            }
            else if (under > HallPlan.Shell - .06f) d -= .035f * (.5f + .5f * Noise(p * 6.5f, s + 11)) + .012f * Noise(p * 21, s + 12);
            else d += .008f * Noise(p * 17, s + 13);
            return Meet(d, part, .012f);
        }, p => { float h = vault.Height(p.X, p.Z); var (row, bed, side) = Course(p); if (p.Y > h + .06f) return 0; return Min(bed, Abs(side - Round(side)) * .62f) < .003f ? 0 : 1 + (row * 7 + (int)Floor(side) * 3 & 0x7fff) % 200; });
    }

    /// <summary>The stone that locks the ribs where they cross: a wreath of leaves around a face that somebody has cut away.</summary>
    public static (Field, Func<Vector3, int>) Boss(int seed)
    {
        uint s = (uint)seed * 13 + 2;
        return (p =>
        {
            var plan = new Vector2(p.X, p.Z); float r = plan.Length(), body = Extrude(r - .40f, p.Y, -.52f, .10f, .05f);
            float rim = Torus(p - new Vector3(0, -.40f, 0), .40f, .055f), leaves = 9; for (int ring = 0; ring < 2; ring++) { var a = Fold(plan, 10, out int k, ring * PI / 10); var c = a - new Vector2(.33f - ring * .10f, 0); float leaf = Ellipsoid(new(c.X, p.Y + .53f + ring * .035f + .5f * c.X, c.Y), new(.115f, .035f, .052f)); leaf -= .010f * Cos(c.X * 75) * Bell(c.Y, .03f); leaves = Min(leaves, leaf); }
            float d = Blend(Blend(body, rim, .03f), leaves, .03f); float face = Ellipsoid(p - new Vector3(0, -.55f, 0), new(.15f, .10f, .19f)); face = Meet(face, -(p.Y + .60f + .03f * Noise(p * 14, s) + .15f * p.X), .015f); d = Blend(d, face, .02f);
            return d + Dressing(p, s, .0016f) + Chips(p, Abs(r - .42f), .07f, .5f, s);
        }, _ => 1);
    }

    /// <summary>One stone of a rib, broken at both ends.</summary>
    public static (Field, Func<Vector3, int>) Bit(Rib kind, int seed)
    {
        var (run, _) = Run(kind, 0, .56f, 1, seed); uint s = (uint)seed * 23 + (uint)kind;
        return (p => Meet(run(p), Abs(p.Y - .28f) - .23f + .06f * Noise(p * 5, s) + .02f * Noise(p * 17, s + 1), .012f), _ => 1 + (int)kind);
    }
}
