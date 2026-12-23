using System.Numerics;
using MantisProject;
using static System.MathF;
using static Shape;

/// <summary>The great hall's stones. Heights count from the hall's floor, and every piece stands around its own axis.</summary>
static class HallStone
{
    // ---- the pillar: four great shafts with a fillet, four lesser ones on the diagonals and eight thin ones in the hollows
    public static float Section(Vector2 p)
    {
        var a = Vector2.Abs(p); if (a.Y > a.X) a = new(a.Y, a.X);
        // One eighth is enough: great shaft on the axis, thin one at 22.5 degrees, lesser one at 45.
        float core = a.Length() - .515f, great = Circle(a, new(.520f, 0), .185f), thin = Circle(a, new(.5410f, .2241f), .052f), lesser = Circle(a, new(.415f, .415f), .118f);
        great = Min(great, Box(a - new Vector2(.66f, 0), new(.068f, .036f), .010f));
        return Blend(Blend(Blend(core, great, .020f), lesser, .020f), thin, .014f);
    }

    /// <summary>One course of the pillar: four stones around a core, laid with the joints in the hollows.</summary>
    public static (Field Field, Func<Vector3, int> Id) Course(int seed, float cut, float height = HallPlan.Drum)
    {
        uint s = (uint)seed * 31 + 5; var one = new Vector2(Cos(cut), Sin(cut));
        float Joint(Vector3 p) => Min(Abs(p.X * one.X + p.Z * one.Y), Abs(p.Z * one.X - p.X * one.Y));
        int Stone(Vector3 p) => (p.X * one.X + p.Z * one.Y > 0 ? 1 : 0) + (p.Z * one.X - p.X * one.Y > 0 ? 2 : 0);
        return (p =>
        {
            float plan = Section(new(p.X, p.Z)); if (Abs(plan) > .12f) return Max(plan, Max(-p.Y, p.Y - height));
            int stone = Stone(p); var q = p + new Vector3(stone * 7.3f, seed * 3.1f, 0);
            // Each stone sits a hair proud or shy of its neighbours.
            float joint = Joint(p), proud = .0022f * (Hash(stone, seed) - .5f), end = Min(p.Y, height - p.Y), d = plan - proud;
            d = Meet(d, Max(.0035f - joint, .003f - end), .016f);
            d += Dressing(q, s) + Chips(q, Min(joint, end), .030f, .56f, s) + .7f * Chips(q, Min(joint, end) + .012f, .085f, .30f, s + 9);
            return Max(Min(d, plan + .013f + .002f * Noise(p * 40, s)), Max(-p.Y, p.Y - height));
        }, p => Joint(p) < .0030f || p.Y < .002f || p.Y > height - .002f ? 0 : 1 + Stone(p));
    }

    static readonly Mould BaseLine = new Mould(-.2f, .40f).To(.215f, .40f).To(.215f, .70f).Arc(.190f, .725f, .41f).To(.165f, .735f).Arc(.165f, .855f, 1).To(.120f, .862f).To(.120f, .876f)
        .Arc(.072f, .955f, -.75f).To(.072f, .968f).To(.050f, .972f).Arc(.050f, 1.052f, 1).To(.020f, 1.058f).To(.020f, 1.070f).Arc(0, 1.12f, -.41f).To(-.2f, 1.12f).Close();
    static readonly Mould PlinthLine = new Mould(-.4f, 0).To(.045f, 0).To(.045f, .10f).Arc(0, .145f, -.41f).To(0, .335f).Arc(-.05f, .40f, .30f).To(-.4f, .40f).Close();
    const float BaseTall = HallPlan.Base, BaseReach = 1.0f;
    public static (Field, Func<Vector3, int>) Base(int seed)
    {
        uint s = (uint)seed * 77 + 1;
        float Joint(Vector3 p) => p.Y < .40f ? Min(Abs(p.X + p.Z) * .7071f, Abs(p.X - p.Z) * .7071f) : Min(Abs(p.X * .97f + p.Z * .243f), Abs(p.Z * .97f - p.X * .243f));
        int Stone(Vector3 p) => p.Y < .40f ? 1 + (p.X + p.Z > 0 ? 1 : 0) + (p.X - p.Z > 0 ? 2 : 0) : 5 + (p.X * .97f + p.Z * .243f > 0 ? 1 : 0) + (p.Z * .97f - p.X * .243f > 0 ? 2 : 0);
        return (p =>
        {
            var plan = new Vector2(p.X, p.Z); float section = Section(plan), oct = Regular(plan, 8, BaseReach - .045f); if (oct > .3f) return oct;
            float upper = BaseLine.At(section, p.Y), lower = PlinthLine.At(oct, p.Y), d = Min(upper, lower), joint = Joint(p), bed = Abs(p.Y - .40f);
            float groove = Min(joint, bed); d = Meet(d, .003f - groove, .014f); d = Min(d, Min(upper, lower) + .014f);
            // Feet and swords have worn the plinth: its edge is round and broken where people pass.
            float edge = Abs(oct) + Abs(p.Y - .36f) * .8f; int stone = Stone(p); var q = p + new Vector3(stone * 5.1f, seed * 2.3f, 0);
            d += Dressing(q, s, .0014f) + Chips(q, groove, .032f, .5f, s) + 1.2f * Chips(q, edge * .5f, .055f, .62f, s + 4) + Chips(q, Abs(section - .19f) * .6f + Abs(p.Y - .715f), .040f, .48f, s + 5);
            return Max(d, Max(-p.Y, p.Y - BaseTall));
        }, p => Joint(p) < .003f || Abs(p.Y - .40f) < .003f ? 0 : Stone(p));
    }

    // ---- the capital: a bell with two rows of curled leaves under an eight-sided abacus
    const float CapitalTall = HallPlan.Capital;
    static readonly Mould Neck = new Mould(-.2f, 0).To(.004f, 0).Arc(.004f, .072f, 1).To(-.2f, .072f).Close();
    static readonly Mould Abacus = new Mould(-.5f, .80f).To(-.075f, .80f).To(-.075f, .818f).Arc(-.022f, .878f, -.45f).To(-.022f, .892f).Arc(.012f, .952f, .62f).To(.012f, .968f).To(.034f, .972f).To(.034f, 1.046f).To(.028f, 1.05f).To(-.5f, 1.05f).Close();
    /// <summary>One leaf of five lobes. u runs across it, v up from its foot, w out of the bell. It leans out, and its tip rolls over into a bud.</summary>
    static float Leaf(float u, float v, float w, float tall, float wide, float curl, uint seed)
    {
        float t = Math.Clamp(v / tall, 0, 1.2f), lean = .25f * wide * t * t + curl * Pow(Max(0, t - .5f) / .5f, 2.2f); w -= lean + .020f - .55f * u * u / wide;
        float half = wide * (.34f + .68f * Smooth(0, .40f, t)) * Sqrt(Max(0, 1 - Pow(Math.Clamp((t - .42f) / .60f, 0, 1), 2.4f)));
        float lobe = .5f + .5f * Cos(Tau * (t * 2.7f - .38f - .8f * Abs(u) / wide)); half *= .74f + .34f * Pow(lobe, .7f);
        // Lobes swell between their veins, and the ribs of the leaf stand proud of it.
        float side = Abs(u) - half, thick = .023f + .012f * lobe, vein = .012f * Bell(u, .012f) * (1 - .5f * t); float blade = Meet(side * .75f, Abs(w) - thick - vein, .02f); blade = Max(blade, Max(-v, v - tall * 1.02f));
        float bud = Length(u * .85f, v - tall * .985f, w + .040f) - .062f - .007f * Cos(5 * Atan2(w + .04f, u));
        return Blend(blade, bud, .035f);
    }
    static float Length(float x, float y, float z) => Sqrt(x * x + y * y + z * z);
    public static (Field, Func<Vector3, int>) Capital(int seed)
    {
        uint s = (uint)seed * 101 + 3;
        return (p =>
        {
            var plan = new Vector2(p.X, p.Z); float section = Section(plan), oct = Regular(plan, 8, .985f); if (oct > .3f) return oct - .05f;
            float r = plan.Length(), flare = .02f + .20f * Pow(Math.Clamp(p.Y / .80f, 0, 1), 1.9f);
            float bell = Max(float.Lerp(section, r - .665f, Smooth(.05f, .55f, p.Y)) - flare, Max(-p.Y, p.Y - .82f));
            float leaves = 9; float back = .655f + flare;
            var a = Fold(plan, 8, out int i, PI / 8); if (a.X > .4f) leaves = Leaf(a.Y, p.Y - .075f, a.X - back + .035f, .36f, .19f, .15f, s + (uint)i);
            var b = Fold(plan, 8, out int k); if (b.X > .4f) leaves = Min(leaves, Leaf(b.Y, p.Y - .20f, b.X - back + .030f, .50f, .23f, .19f, s + 20 + (uint)k));
            float d = Blend(bell, leaves, .018f); d = Min(d, Neck.At(section, p.Y)); float top = Abacus.At(oct, p.Y); d = Min(d, top);
            float edge = Abs(oct - .034f) + Min(Abs(p.Y - .972f), Abs(p.Y - 1.05f)); d += Dressing(p + new Vector3(seed * 3.3f), s, .0011f) + 1.1f * Chips(p, edge * .6f, .05f, .5f, s);
            // Four hundred winters and one siege: some leaves have lost their tips.
            if (leaves < .05f) d += Max(0, .055f * (Noise(p * 5.5f, s + 8) - .42f)) * Smooth(.3f, .6f, p.Y);
            return Max(d, Max(-p.Y, p.Y - CapitalTall));
        }, p => p.Y > .80f ? 2 : 1);
    }

    // ---- rubble
    /// <summary>A quarter of a drum, broken along uneven faces.</summary>
    public static (Field, Func<Vector3, int>) Quarter(int seed)
    {
        var (drum, _) = Course(seed + 20, .59f); uint s = (uint)seed * 43 + 8;
        return (p =>
        {
            float d = drum(p), a = -p.X - .02f + .05f * Noise(p * 4.1f, s) + .018f * Noise(p * 15, s + 1), b = -p.Z - .02f + .05f * Noise(p * 3.7f, s + 2) + .018f * Noise(p * 17, s + 3); float corner = .10f - (p.X + p.Z) * .7071f + .04f * Noise(p * 6, s + 5);
            float ends = Max(-p.Y, p.Y - HallPlan.Drum) + .008f + .010f * Noise(p * 9, s + 6); return Meet(Max(d, ends), Max(Max(a, b), corner), .012f);
        }, _ => 1 + seed);
    }
    /// <summary>A lump with broken faces and one that a chisel has dressed.</summary>
    public static (Field, Func<Vector3, int>) Shard(int seed)
    {
        uint s = (uint)seed * 59 + 21; var random = new Random(seed * 7 + 3); var faces = new List<(Vector3 Way, float Far)>(); float size = .17f + .018f * seed;
        for (int i = 0; i < 11; i++) { float z = 1 - 2 * (i + .5f) / 11, r = Sqrt(1 - z * z), a = i * 2.39996f + seed; faces.Add((Vector3.Normalize(new Vector3(r * Cos(a), z * .9f, r * Sin(a)) + .35f * new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f)), size * (.72f + .62f * random.NextSingle()))); }
        return (p =>
        {
            float d = -9; for (int i = 0; i < faces.Count; i++) { var (way, far) = faces[i]; d = Meet(d, Vector3.Dot(p, way) - far + (i == 4 ? .003f * Noise(p * 40, s) : .030f * Noise(p * 6 + new Vector3(i * 3), s) + .010f * Noise(p * 19, s + 1)), .010f); }
            return (d + .003f * Noise(p * 60, s + 4)) * .9f;
        }, _ => 1 + seed);
    }
    /// <summary>What lies between the big stones: a thin drift of mortar dust, gravel in it, and a few chips as large as a fist.</summary>
    public static (Field, Func<Vector3, int>) Crumbs(int seed)
    {
        uint s = (uint)seed * 83 + 5; var random = new Random(seed * 31 + 9); var lumps = new List<(Vector3 At, float R, Vector3[] Ways, float[] Far)>();
        for (int i = 0; i < 120; i++)
        {
            float a = random.NextSingle() * Tau, far = .72f * Sqrt(random.NextSingle()) * (.45f + .55f * random.NextSingle()), r = i < 6 ? .040f + .022f * random.NextSingle() : i < 34 ? .019f + .014f * random.NextSingle() : .009f + .007f * random.NextSingle(); var ways = new Vector3[8]; var fars = new float[8];
            for (int k = 0; k < 8; k++) { float z = 1 - 2 * (k + .5f) / 8, w = Sqrt(1 - z * z), b = k * 2.39996f + i; ways[k] = Vector3.Normalize(new Vector3(w * Cos(b), z, w * Sin(b)) + .5f * new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f)); fars[k] = r * (.66f + .6f * random.NextSingle()); }
            lumps.Add((new(far * Cos(a), r * .38f, far * Sin(a)), r, ways, fars));
        }
        float Drift(Vector3 p) { float r = new Vector2(p.X, p.Z).Length(); return p.Y - (.026f * Smooth(.70f, .12f, r + .16f * Noise(new Vector3(p.X * 3.1f, seed, p.Z * 3.1f), s)) * (.55f + .6f * Noise(new Vector3(p.X * 8, seed, p.Z * 8), s + 1)) - .008f + .0016f * Noise(p * 70, s + 2)); }
        (float D, int Id) Near(Vector3 p)
        {
            var (d, id) = (Drift(p) * .8f, 0); for (int i = 0; i < lumps.Count; i++) { var (at, r, ways, far) = lumps[i]; var q = p - at; float round = q.Length() - r * 1.4f; if (round > Min(d, .03f)) continue; float e = -9; for (int k = 0; k < 8; k++) e = Max(e, Vector3.Dot(q, ways[k]) - far[k]); e += .12f * r * Noise(p * 45, s + 3); if (e < d) (d, id) = (e, 1 + i % 23); }
            return (d, id);
        }
        return (p => Near(p).D * .9f, p => Near(p).Id);
    }
}
