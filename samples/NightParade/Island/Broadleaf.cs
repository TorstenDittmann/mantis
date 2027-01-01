using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// A tree with broad leaves: a short trunk that forks into a few limbs, limbs that fork again and again, and boughs that lie in tiers above each other.
/// </summary>
/// <param name="Radius">Of the trunk at the height of a chest. What one bumps into has the same radius.</param>
/// <param name="Lift">How steeply the limbs climb, from 0 for a wide umbrella to 1 for a broom.</param>
/// <param name="Boughs">Which parts of the sheet it wears.</param>
internal sealed partial record Broadleaf(string Name, uint Seed, float Radius, float Height, float Lift, float Size, params Vector4[] Boughs)
{
    // Left, right, top and root of each bough on the sheet.
    internal static readonly Vector4 First = new(.012f, .488f, .012f, .488f), Second = new(.512f, .988f, .012f, .488f), Leathery = new(.030f, .470f, .505f, .940f), Bloom = new(.515f, .985f, .515f, .985f);
    private static readonly Vector4[] Brushes = [new(.02f, .48f, .02f, .49f), new(.52f, .98f, .02f, .49f), new(.02f, .48f, .52f, .99f), new(.52f, .98f, .52f, .99f)];
    public static readonly Broadleaf[] All =
    [
        new("maple", 4, .30f, 10.5f, .42f, 1.0f, First, Second), new("maple-old", 17, .42f, 12.5f, .30f, 1.05f, First, Second), new("oak", 29, .36f, 13.5f, .62f, 1.05f, Leathery), new("cherry", 41, .34f, 10, .34f, 1.0f, Bloom),
        new("pine", 47, .29f, 11.0f, .72f, 1.08f, Brushes), new("pine-old", 61, .43f, 11.5f, .42f, 1.22f, Brushes),
        // The one in the middle of Momiji. People sit on its roots.
        new("maple-ancient", 23, .70f, 14, .16f, 1.15f, First, Second)
    ];
    /// <summary>The orchard: small trees that somebody has pruned, in three shapes, and the oldest of them all. They stand where Homes puts them, so nobody draws them ahead.</summary>
    public static readonly Broadleaf[] Pears = [new("pear", 57, .135f, 4.3f, .24f, .60f, Bloom), new("pear-wide", 83, .15f, 4.0f, .16f, .62f, Bloom), new("pear-high", 101, .125f, 4.6f, .36f, .58f, Bloom)];
    public static readonly Broadleaf Eldest = new("pear-ancient", 71, .74f, 11.0f, .13f, 1.02f, Bloom);
    /// <summary>Whether there are only a few of it, so that no picture stands for it from afar.</summary>
    public bool Few => Ancient || Name.StartsWith("pear");
    /// <summary>Where the twigs end, for what hangs there, and where the thick limbs are, for what holds them up.</summary>
    public Vector3[] Twigs() => [.. Limbs().Where(l => l.Depth == 3).SelectMany(l => (Vector3[])[l.Line[^1], l.Line[^2]])];
    public (Vector3 From, Vector3 To, float Wide)[] Arms() => [.. Limbs().Where(l => l.Depth == 1).Select(l => (Vector3.Lerp(l.Line[2], l.Line[3], .3f), l.Line[^1], float.Lerp(l.Wide, l.Thin, .58f)))];

    public bool Ancient => Radius > .6f;

    private readonly record struct Limb(Vector3[] Line, float Wide, float Thin, int Depth, uint Seed);
    private List<Limb>? _limbs;

    /// <summary>The bones of the tree. Every level of detail hangs its leaves on the same ones.</summary>
    private List<Limb> Limbs()
    {
        if (_limbs != null) return _limbs; if (Needles) return _limbs = Bent(); var all = new List<Limb>(); var dice = new Dice(Seed);
        void Grow(Vector3 from, Vector3 way, float length, float wide, int depth)
        {
            const int Bits = 4; var line = new Vector3[Bits + 1]; line[0] = from; var turn = Vector3.Normalize(new(dice.Around(), dice.Around() * .4f, dice.Around()));
            for (int j = 1; j <= Bits; j++)
            {
                // Limbs swing from side to side on their way to the light, and the long ones sag.
                float lift = depth == 0 ? .10f : depth == 1 ? .10f + .25f * Lift : .02f; way = Vector3.Normalize(way + turn * (depth == 0 ? .10f : .20f) * Sin(j * 2.1f + dice.Next()) + new Vector3(0, lift, 0) + (Few || depth > 0 ? default : new Vector3(Sin(j * 1.9f + Seed), 0, Cos(j * 1.4f + Seed * 2)) * .26f)); if (depth >= 2) way = Vector3.Normalize(way with { Y = way.Y * .72f }); line[j] = line[j - 1] + way * length / Bits;
            }
            float end = wide * (depth == 0 ? .78f : .45f); all.Add(new(line, wide, end, depth, Seed * 977 + (uint)all.Count)); if (depth == 3) return;
            int forks = depth == 0 && Ancient ? 6 : 4; float first = dice.Next() * Tau;
            for (int k = 0; k < forks; k++)
            {
                bool tip = k == forks - 1 && depth > 0; float s = depth == 0 ? .74f + .26f * k / (forks - 1) : tip ? 1 : .34f + .56f * k / (forks - 1); int i = Math.Min((int)(s * Bits), Bits - 1); var at = Vector3.Lerp(line[i], line[i + 1], s * Bits - i);
                var axis = Vector3.Normalize(line[i + 1] - line[i]); var side = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Y) > .8f ? Vector3.UnitX : Vector3.UnitY)); var other = Vector3.Cross(side, axis); Vector3 next;
                if (depth == 0) { float a = first + k * Tau / forks + .4f * dice.Around(); next = Vector3.Normalize(new(Cos(a), .35f + 1.1f * Lift + .3f * dice.Next(), Sin(a))); }
                else { float a = tip ? 0 : (k % 2 == 0 ? 1 : -1) * dice.Between(.55f, 1.05f); next = Vector3.Normalize(axis * Cos(a) + side * Sin(a) + other * dice.Around() * .30f); }
                Grow(at, next, length * (depth == 0 ? .92f : dice.Between(.56f, .74f)), wide * (depth == 0 ? Few ? .40f : .54f : .52f), depth + 1);
            }
        }
        Grow(new(0, -.35f, 0), Vector3.Normalize(new(.10f * dice.Around(), 1, .10f * dice.Around())), Height * (Ancient ? .25f : .30f), Radius * 1.05f, 0); if (Ancient) Roots(all, dice); return _limbs = all;
    }

    /// <summary>Roots as thick as a thigh that lie on the ground, bend and dive into it.</summary>
    private void Roots(List<Limb> all, Dice dice)
    {
        for (int k = 0; k < 9; k++)
        {
            float a = k * Tau / 9 + .35f * dice.Around(), l = dice.Between(1.9f, 3.6f), turn = .5f * dice.Around(), w = dice.Between(.17f, .27f); var line = new Vector3[5];
            for (int j = 0; j < 5; j++) { float t = j / 4f, b = a + turn * t; line[j] = new Vector3(Cos(b), 0, Sin(b)) * (Radius * .45f + l * t) + new Vector3(0, float.Lerp(.86f, -.26f, Pow(t, .46f)) + .07f * t * Sin(t * 7 + k), 0); }
            all.Add(new(line, w * 1.5f, w * .55f, -1, Seed * 31 + (uint)k));
        }
    }

    /// <summary>The middle of the trunk at a height and how thick it is there, for what somebody ties around it.</summary>
    public (Vector3 Middle, float Radius) Girth(float y)
    {
        var trunk = Limbs()[0]; var line = trunk.Line; int i = 0; while (i < line.Length - 2 && line[i + 1].Y < y) i++; float s = Clamp01((y - line[i].Y) / (line[i + 1].Y - line[i].Y));
        return (Vector3.Lerp(line[i], line[i + 1], s), float.Lerp(trunk.Wide, trunk.Thin, (i + s) / (line.Length - 1)) * (1 + .55f * Exp(-y / (Radius * 1.1f))) + .06f);
    }
    private static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    /// <summary>A point of the bark of one limb, where it is <paramref name="t"/> along and <paramref name="a"/> around, and how high its middle is there.</summary>
    private (Vector3 At, float Y) Skin(Limb limb, int k, float t, float a, bool fine)
    {
        int bits = limb.Line.Length - 1; bool low = limb.Depth == 0, root = limb.Depth < 0;
        Vector3 At(float t) { float s = t * bits; int i = Math.Min((int)s, bits - 1); if (!fine) return Vector3.Lerp(limb.Line[i], limb.Line[i + 1], s - i); s -= i; Vector3 b = limb.Line[i], c = limb.Line[i + 1], a = i > 0 ? limb.Line[i - 1] : b * 2 - c, d = i + 2 <= bits ? limb.Line[i + 2] : c * 2 - b; return .5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (3 * b - a - 3 * c + d) * s * s * s); }
        var at = At(t); var way = Vector3.Normalize(At(Min(t + .12f, 1)) - At(Max(t - .12f, 0))); var side = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way);
        float wide = float.Lerp(limb.Wide, limb.Thin, t), y = Max(at.Y, 0); if (low) wide *= 1 + Exp(-y / (Radius * (Few ? 1.1f : 1.5f))) * (Few ? .30f : .38f) + Exp(-y / (Radius * 1.1f)) * ((Few ? .75f : 1.15f) * Pow(.5f + .5f * Cos(a * 5 + Seed), 1.6f)) + .06f * Sin(a * 3 + y * 1.4f + Seed);
        // The trunk closes between the limbs that it forks into, and each of them grows out of it with a neck. Else one sees the end of a pipe there.
        if (!fine && low) wide *= 1 - .86f * Pow(Clamp01((t - .74f) / .26f), 1.7f); else if (!fine && limb.Depth == 1) wide *= 1 + .55f * Exp(-t * 6);
        if (fine)
        {
            // An old trunk closes between its limbs, and limbs and roots grow out of it with a thick neck. Muscles run along all of them.
            float neck = Exp(-t * 7), knot = Mantis.Core.SeededNoise.Value(new Vector2(Cos(a) * 1.6f + t * 5, Sin(a) * 1.6f + k), limb.Seed) - .5f;
            if (low) wide *= 1 + .16f * knot * Clamp01((1.3f - y) * 2 + (y - 2.1f) * 2) - .80f * Pow(Clamp01((t - .74f) / .26f), 1.8f); else wide *= (root ? (1 + .55f * neck) * (.10f + .90f * Clamp01(t * 5.5f) * (2 - Clamp01(t * 5.5f))) : 1 + 1.25f * Exp(-t * 5)) * (1 + .30f * knot + .10f * Cos(a * 3 + limb.Seed + t * 4));
            if (root) up *= 1 + .7f * neck;
        }
        return (at + (side * Cos(a) + up * Sin(a)) * wide, y);
    }
    /// <summary>The bark of an old trunk at a height, seen from a side: 0 looks to -Z, and it goes on toward +X.</summary>
    public Vector3 Bark(float around, float y) { var trunk = Limbs()[0]; float low = 0, high = 1; for (int i = 0; i < 18; i++) { float t = (low + high) / 2; if (Skin(trunk, 1, t, around, true).Y < y) low = t; else high = t; } return Skin(trunk, 1, (low + high) / 2, around, true).At; }
    public Mesh Trunk(ShaderMaterial bark, int level)
    {
        var shape = new Shape(); float turns = Max(Round(Tau * Radius / .9f), 1); int k = 0;
        foreach (var limb in Limbs())
        {
            k++;
            int sides = level switch { 0 => (int[])[10, 6, 3, Boughs[0] == Bloom ? 3 : 0], 1 => [6, Needles ? 3 : 4, 0, 0], _ => [4, Needles ? 3 : 0, 0, 0] } is var n ? limb.Depth < 0 ? n[1] : n[limb.Depth] : 0; if (sides == 0) continue; bool low = limb.Depth == 0, root = limb.Depth < 0, fine = level == 0 && Ancient && limb.Depth < 2; int bits = limb.Line.Length - 1, rows = fine ? low ? 16 : 8 : low && level == 0 ? bits * 2 : level == 2 ? 2 : limb.Depth > 1 || level == 1 && !low ? Math.Min(bits, 2) : bits; if (fine) sides = low ? 30 : 9;
            shape.Grid(sides, rows, true, (i, j) =>
            {
                float t = (float)j / rows; var (at, y) = Skin(limb, k, t, (i % sides) * Tau / sides, fine);
                return (at, new Vector4(low || root ? Math.Clamp(.4f + y * 1.4f, .4f, 1) : .75f, root ? .55f : low ? .8f * Exp(-y / 1.6f) + .25f : .30f * (1 - t) * (limb.Depth == 1 ? 1 : 0), Math.Clamp(y / Height, 0, 1), 1), new Vector2((float)i / sides * Max(Round(turns * limb.Wide / Radius), .34f), -t * Vector3.Distance(limb.Line[0], limb.Line[^1]) / 1.8f));
            });
        }
        return shape.Done(bark);
    }

    /// <summary>What the sun and the moon see: the trunk, and wedges with gaps between them for the leaves. A shadow <paramref name="close"/> by shows the edge of a wedge as a straight line, so there each twig throws a handful of dabs instead, and the light breaks between them.</summary>
    public Mesh Shade(bool close = false)
    {
        var shape = new Shape(); int k = 0;
        foreach (var limb in Limbs())
        {
            if (limb.Depth < 0) continue; Vector3 a = limb.Line[0], b = limb.Line[^1];
            if (limb.Depth < 2) { var up = Vector3.Normalize(b - a); var side = Vector3.Normalize(Vector3.Cross(up, Abs(up.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var other = Vector3.Cross(side, up); shape.Grid(3, 1, true, (i, j) => { float t = i % 3 * Tau / 3; return ((j == 0 ? a : b) + (side * Cos(t) + other * Sin(t)) * (j == 0 ? limb.Wide : limb.Thin), Vector4.One, default); }); continue; }
            var flat = (b - a) with { Y = 0 }; if (flat.LengthSquared() < 1e-4f) continue; flat = Vector3.Normalize(flat); var right = new Vector3(-flat.Z, 0, flat.X) * Size; var end = b + flat * .45f * Size;
            if (close)
            {
                var dice = new Dice(limb.Seed);
                int dabs = limb.Depth == 2 ? 5 : 3; for (int n = 0; n < dabs; n++)
                {
                    var at = Vector3.Lerp(a, end, .30f + .68f * n / (dabs - 1)) + right * (dice.Around() * .62f) + new Vector3(0, .22f * Size * dice.Around(), 0); float turn = dice.Next() * Tau, l = Size * dice.Between(.30f, .56f) * (dabs == 3 ? 1.32f : 1), w = l * dice.Between(.42f, .70f); var along = new Vector3(Cos(turn), .5f * dice.Around(), Sin(turn)) * l; var across = new Vector3(-Sin(turn), .5f * dice.Around(), Cos(turn)) * w;
                    uint P(Vector3 p) => shape.Point(p, Vector3.UnitY, Vector4.One, default); uint p0 = P(at - along), p1 = P(at + across - along * (.3f * dice.Next())), p2 = P(at + along), p3 = P(at - across * dice.Between(.6f, 1) + along * (.4f * dice.Next())); shape.Face(p0, p2, p1); shape.Face(p0, p3, p2);
                }
                continue;
            }
            Cedar.Wedge(shape, a, end, right * (k++ % 2 == 0 ? .85f : -.85f));
        }
        return shape.Plain();
    }

    /// <summary>One head of the crown: a cloud of leaves around the ends of some twigs.</summary>
    private readonly record struct Head(Vector3 At, float Wide, float High, float Tone, uint Seed);

    /// <summary>
    /// What is near each other grows together. So the crown has one large head, some of middle size and a few small ones that stand out, with air between them, and not as many equal bunches as there are twigs.
    /// </summary>
    private List<Head> Heads()
    {
        var ends = Limbs().Where(l => l.Depth == 3).Select(l => (At: Vector3.Lerp(l.Line[^2], l.Line[^1], .7f), From: l.Line[0])).ToList(); var heads = new List<Head>(); var dice = new Dice(Seed * 71); bool maple = Boughs[0] == First, bloom = Boughs[0] == Bloom;
        while (ends.Count > 0)
        {
            var from = ends[(int)(dice.Next() * ends.Count)].At; float reach = Size * (bloom ? dice.Between(.9f, 1.7f) : dice.Between(1.2f, 2.3f)); var near = ends.Where(e => ((e.At - from) * new Vector3(1, maple ? 1.7f : 1.15f, 1)).Length() < reach).ToArray(); foreach (var e in near) ends.Remove(e);
            // A twig that is left alone wears a flat clump, close to the limb that carries it, because the twig itself is not drawn.
            var at = near.Length == 1 ? Vector3.Lerp(near[0].From, near[0].At, .3f) : near.Aggregate(Vector3.Zero, (sum, e) => sum + e.At) / near.Length; float wide = near.Max(e => ((e.At - at) with { Y = 0 }).Length()) * .8f + Size * (bloom ? .50f : .62f); heads.Add(new(at, wide, wide * (near.Length == 1 ? .30f : maple ? .46f : .80f), dice.Between(.84f, 1.14f), Seed * 131 + (uint)heads.Count));
        }
        return heads;
    }

    /// <summary>
    /// The crown. Every clump on the sheet is bent over its head like a petal, and all of them take the light of the head together: its top is bright, its foot and what lies deep in the tree is not. That makes a mass out of them.
    /// </summary>
    public Mesh Leaves(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        if (Needles) return Clouds(leaf, maps, level); var shape = new Shape(); var heads = Heads(); bool maple = Boughs[0] == First, bloom = Boughs[0] == Bloom; var heart = new Vector3(0, Height * .58f, 0); float spread = heads.Max(h => (h.At with { Y = 0 }).Length() + h.Wide), tall = Height * .42f;
        foreach (var h in heads)
        {
            int count = (h.Wide > 1.1f * Size ? maple ? 3 : 6 : maple ? 1 : 3) * level switch { 0 => maple ? 9 : 5, 1 => maple ? 4 : 3, _ => 2 } / 2 + 1, green = Few && bloom ? (count + 1) / 4 : 0; float most = Size * (maple ? .95f : bloom ? .38f : .54f) * level switch { 0 => maple ? 1 : 1.35f, 1 => maple ? 1.35f : 1.65f, _ => 1.9f };
            (Vector3, float) Light(Vector3 at, float high) { var from = (at - heart) / new Vector3(spread, tall, spread); float far = Min(from.Length(), 1.2f); return (from * .45f, Math.Clamp(.16f + .62f * high + .26f * far * far + .16f * from.Y, .22f, 1) * h.Tone); }
            int first = shape.Points; Puff(shape, h.At, h.Wide, h.High, Boughs, new(h.Seed), count - green, Light, most: most, stands: maple ? .45f : Few ? .62f : .25f, folds: level < 2, twist: bloom ? .24f : .42f); if (green == 0) continue;
            // A pear opens its first leaves together with its flowers. They are white and a little green, and that tells it from a cherry.
            shape.Dye(first, new(1, 1.10f, 1.02f)); first = shape.Points; Puff(shape, h.At, h.Wide * 1.02f, h.High * .95f, [Leathery], new(h.Seed + 5), green, (at, high) => Light(at, high) is var (way, open) ? (way, open * .45f) : default, most: most * .60f, stands: .7f, folds: level < 2, twist: .42f); shape.Dye(first, new(1, 1.06f, .84f));
        }
        return shape.Done(leaf, maps);
    }

    /// <summary>A cloud of leaves: clumps from the sheet that lie over each other like tiles, tilted this way and that, so that its edge is torn and one sees through between them. All of them take the light of the cloud.</summary>
    /// <param name="twist">How far a clump is turned like a leaf that dries. A flat one is a straight line for whoever looks along it, and at the edge of a crown that is a spike.</param>
    /// <param name="light">For a point and how high it lies in the cloud, from 0 to 1: where the light comes from besides its middle, and how open it is to the sky.</param>
    internal static void Puff(Shape shape, Vector3 middle, float wide, float tall, Vector4[] cuts, Dice dice, int count, Func<Vector3, float, (Vector3 Out, float Open)> light, float stands = .45f, float most = 9, bool folds = true, float twist = 0)
    {
        float first = dice.Next() * Tau, size = Min(1.45f, .62f + 2.0f / Sqrt(count + 1));
        for (int q = 0; q < count; q++)
        {
            // Seeds of a sunflower from the top down, and each looks up and outward.
            float s = (q + .5f) / count, a = first + q * 2.39996f, far = .74f * Sqrt(s), high_ = .55f - 1.0f * s + .18f * dice.Around(), turn = dice.Next() * Tau; var out_ = new Vector3(Cos(a), 0, Sin(a)); var at = new Vector3(out_.X * far * wide, high_ * tall, out_.Z * far * wide);
            var up = Vector3.Normalize(Vector3.UnitY * (1 - stands * s) + out_ * (stands + .5f * s) + new Vector3(dice.Around(), .3f * dice.Around(), dice.Around()) * .55f); var x = Vector3.Normalize(Vector3.Cross(up, Abs(up.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(x, up); (x, y) = (x * Cos(turn) + y * Sin(turn), y * Cos(turn) - x * Sin(turn));
            var cut = cuts[(int)(dice.Next() * (cuts.Length - .01f))]; float half = Min(.5f * size * wide, most) * dice.Between(.78f, 1.18f), tone = dice.Between(.88f, 1.12f); uint p = (uint)shape.Points; var trim = Cuts.Of[cut];
            // Folded along its middle, so that it never vanishes when one looks along it. From afar nobody looks for that.
            for (int j = 0; j < 2; j++) for (int i = 0; i < 3; i += folds ? 1 : 2)
            {
                var uv = folds ? trim.Fold[j * 3 + i] : trim.Four[j == 0 ? i / 2 : 3 - i / 2]; float u = (uv.X - cut.X) / (cut.Y - cut.X) * 2 - 1, v = (uv.Y - cut.Z) / (cut.W - cut.Z) * 2 - 1; var local = at + (x * u + y * v) * half + up * ((u * v * twist - (folds ? Abs(u) : 1) * .24f) * half); var (outward, open) = light(middle + local, Math.Clamp(local.Y / tall * .5f + .5f, 0, 1)); open *= tone;
                shape.Point(middle + local, Vector3.Normalize(new Vector3(local.X / wide, local.Y / tall, local.Z / wide) * .8f + outward + up * .35f), new(open, open, open, 1), uv);
            }
            if (folds) for (uint i = 0; i < 2; i++) { shape.Face(p + i, p + i + 3, p + i + 1); shape.Face(p + i + 1, p + i + 3, p + i + 4); } else { shape.Face(p, p + 2, p + 1); shape.Face(p + 1, p + 2, p + 3); }
        }
    }
}
