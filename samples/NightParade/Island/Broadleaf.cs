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
    private static readonly Vector4 First = new(.020f, .480f, .020f, .4925f), Second = new(.515f, .985f, .017f, .4925f), Leathery = new(.012f, .488f, .5155f, .9925f), Bloom = new(.515f, .985f, .5495f, .9925f);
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

    private bool Ancient => Radius > .6f;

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
                float lift = depth == 0 ? .10f : depth == 1 ? .10f + .25f * Lift : .02f; way = Vector3.Normalize(way + turn * (depth == 0 ? .10f : .20f) * Sin(j * 2.1f + dice.Next()) + new Vector3(0, lift, 0)); if (depth >= 2) way = Vector3.Normalize(way with { Y = way.Y * .72f }); line[j] = line[j - 1] + way * length / Bits;
            }
            float end = wide * (depth == 0 ? .78f : .45f); all.Add(new(line, wide, end, depth, Seed * 977 + (uint)all.Count)); if (depth == 3) return;
            int forks = depth == 0 && Ancient ? 6 : 4; float first = dice.Next() * Tau;
            for (int k = 0; k < forks; k++)
            {
                bool tip = k == forks - 1 && depth > 0; float s = depth == 0 ? .74f + .26f * k / (forks - 1) : tip ? 1 : .34f + .56f * k / (forks - 1); int i = Math.Min((int)(s * Bits), Bits - 1); var at = Vector3.Lerp(line[i], line[i + 1], s * Bits - i);
                var axis = Vector3.Normalize(line[i + 1] - line[i]); var side = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Y) > .8f ? Vector3.UnitX : Vector3.UnitY)); var other = Vector3.Cross(side, axis); Vector3 next;
                if (depth == 0) { float a = first + k * Tau / forks + .4f * dice.Around(); next = Vector3.Normalize(new(Cos(a), .35f + 1.1f * Lift + .3f * dice.Next(), Sin(a))); }
                else { float a = tip ? 0 : (k % 2 == 0 ? 1 : -1) * dice.Between(.55f, 1.05f); next = Vector3.Normalize(axis * Cos(a) + side * Sin(a) + other * dice.Around() * .30f); }
                Grow(at, next, length * (depth == 0 ? .92f : dice.Between(.56f, .74f)), wide * (depth == 0 ? .40f : .52f), depth + 1);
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
        float wide = float.Lerp(limb.Wide, limb.Thin, t), y = Max(at.Y, 0); if (low) wide *= 1 + Exp(-y / (Radius * 1.1f)) * (.30f + .75f * Pow(.5f + .5f * Cos(a * 5 + Seed), 1.6f)) + .06f * Sin(a * 3 + y * 1.4f + Seed);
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
            int sides = level switch { 0 => (int[])[16, 9, 5, 3], 1 => [8, 5, 3, 0], _ => [5, 3, 0, 0] } is var n ? limb.Depth < 0 ? n[1] : n[limb.Depth] : 0; if (sides == 0) continue; bool low = limb.Depth == 0, root = limb.Depth < 0, fine = level == 0 && Ancient && limb.Depth < 2; int bits = limb.Line.Length - 1, rows = fine ? low ? 22 : 14 : low && level == 0 ? bits * 3 : level == 2 ? 2 : bits; if (fine) sides = low ? 44 : 16;
            shape.Grid(sides, rows, true, (i, j) =>
            {
                float t = (float)j / rows; var (at, y) = Skin(limb, k, t, -(i % sides) * Tau / sides, fine);
                return (at, new Vector4(low || root ? Math.Clamp(.4f + y * 1.4f, .4f, 1) : .75f, root ? .55f : low ? .8f * Exp(-y / 1.6f) + .25f : .30f * (1 - t) * (limb.Depth == 1 ? 1 : 0), Math.Clamp(y / Height, 0, 1), 1), new Vector2((float)i / sides * Max(Round(turns * limb.Wide / Radius), .34f), -t * Vector3.Distance(limb.Line[0], limb.Line[^1]) / 1.8f));
            });
        }
        return shape.Done(bark);
    }

    /// <summary>What the sun and the moon see: the trunk, and wedges with gaps between them for the leaves.</summary>
    public Mesh Shade()
    {
        var shape = new Shape(); int k = 0;
        foreach (var limb in Limbs())
        {
            if (limb.Depth < 0) continue; Vector3 a = limb.Line[0], b = limb.Line[^1];
            if (limb.Depth < 2) { var up = Vector3.Normalize(b - a); var side = Vector3.Normalize(Vector3.Cross(up, Abs(up.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var other = Vector3.Cross(side, up); shape.Grid(3, 1, true, (i, j) => { float t = i % 3 * Tau / 3; return ((j == 0 ? a : b) + (side * Cos(t) + other * Sin(t)) * (j == 0 ? limb.Wide : limb.Thin), Vector4.One, default); }); continue; }
            var flat = (b - a) with { Y = 0 }; if (flat.LengthSquared() < 1e-4f) continue; flat = Vector3.Normalize(flat); var right = new Vector3(-flat.Z, 0, flat.X) * Size; var end = b + flat * .45f * Size; Cedar.Wedge(shape, a, end, right * (k++ % 2 == 0 ? .85f : -.85f));
        }
        return shape.Plain();
    }

    /// <summary>
    /// The crown of an evergreen: many round heads of leaves, one around the end of every twig, with air between them. The sprays of a head stand out from its middle to all sides, so none lies like a plate.
    /// Light falls into the crown from above and between the heads: the top of each is bright, and what lies below it and deep in the tree is not.
    /// </summary>
    private Mesh Heads(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); var heart = new Vector3(0, Height * .60f, 0); float spread = Limbs().Max(l => (l.Line[^1] with { Y = 0 }).Length()) + .8f, tall = Height * .42f;
        foreach (var limb in Limbs().Where(l => l.Depth >= 2))
        {
            var dice = new Dice(limb.Seed); bool end = limb.Depth == 3; var middle = end ? limb.Line[^1] : limb.Line[2]; float big = Size * (end ? 1.02f : .80f) * dice.Between(.72f, 1.22f), tone = dice.Between(.84f, 1.16f), first = dice.Next() * Tau;
            int count = (end, level) switch { (true, 0) => 7, (true, 1) => 4, (true, _) => 2, (_, 0) => 4, (_, 1) => 2, _ => 0 }; float size = big * level switch { 0 => 1.02f, 1 => 1.36f, _ => 1.95f };
            for (int q = 0; q < count; q++)
            {
                // Seeds of a sunflower on a ball that is flat below.
                float up = level == 2 ? .45f - .5f * q : 1 - (q + .5f) / count * 1.42f, a = first + q * 2.4f, flat = Sqrt(Max(1 - up * up, 0)); var out_ = Vector3.Normalize(new Vector3(Cos(a) * flat, up * .9f, Sin(a) * flat) + new Vector3(dice.Around(), dice.Around() * .5f, dice.Around()) * .28f);
                // A spray lies across the direction in which it stands out, half turned toward the light.
                var along = Vector3.Normalize(Vector3.Cross(out_, new Vector3(Sin(a * 1.7f), .3f, Cos(a * 1.3f)))); var way = Vector3.Normalize(along * .80f + out_ * .60f); var across = Vector3.Normalize(Vector3.Cross(way, out_)); float l = size * dice.Between(.80f, 1.15f);
                Cedar.Card(shape, middle + out_ * big * .34f - way * l * .5f, way, across, l, Boughs[0], level == 0 ? 2 : 1, .10f * l, p =>
                {
                    var from = (p - heart) / new Vector3(spread, tall, spread); float high = Math.Clamp((p.Y - middle.Y) / big + .5f, 0, 1), far = Min(from.Length(), 1.2f); return (Vector3.Normalize((p - middle) / big + from * .7f + new Vector3(0, .35f, 0)), Math.Clamp(.20f + .50f * high + .34f * far * far + .18f * from.Y, .26f, 1) * tone);
                });
            }
        }
        return shape.Done(leaf, maps);
    }

    public Mesh Leaves(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        if (Needles) return Clouds(leaf, maps, level); if (Boughs[0] == Leathery) return Heads(leaf, maps, level);
        var shape = new Shape(); var middle = new Vector3(0, Height * .60f, 0); float spread = Limbs().Where(l => l.Depth == 3).Max(l => (l.Line[^1] with { Y = 0 }).Length()) + .5f, tall = Height * .45f;
        // Blossoms sit close, so small bunches keep the air between them.
        foreach (var limb in Limbs().Where(l => l.Depth >= 2))
        {
            var dice = new Dice(limb.Seed); int count = limb.Depth == 2 ? level switch { 0 => 4, 1 => 2, _ => 1 } : level switch { 0 => 6, 1 => 3, _ => 2 }; float size = Size * level switch { 0 => .84f, 1 => 1.15f, _ => 1.42f }; if (Ancient) { bool bloom = Boughs[0] == Bloom; count = count * (bloom ? 16 : 27) / 5; size *= bloom ? .98f : 1.14f; } if (Boughs[0] == Bloom) { count = count * 9 / 5 + 1; size *= .66f; } int bits = limb.Line.Length - 1;
            for (int q = 0; q < count; q++)
            {
                float s = count == 1 ? .75f : .25f + .75f * q / (count - 1); int i = Math.Min((int)(s * bits), bits - 1); var at = Vector3.Lerp(limb.Line[i], limb.Line[i + 1], s * bits - i); var ahead = Vector3.Normalize(limb.Line[i + 1] - limb.Line[i]); var flat = Vector3.Normalize(ahead with { Y = .02f }); var right = new Vector3(-flat.Z, 0, flat.X);
                bool last = q == count - 1; float fan = last ? .25f * dice.Around() : (q % 2 == 0 ? 1 : -1) * dice.Between(.45f, 1.1f); var way = Vector3.Normalize(flat * Cos(fan) + right * Sin(fan) + new Vector3(0, dice.Between(-.32f, .22f), 0));
                // Most boughs lie flat, and some stand, or the tree would vanish when one looks at it from the side.
                float roll = dice.Next() < .36f ? dice.Between(.8f, 1.4f) * (dice.Next() < .5f ? -1 : 1) : .45f * dice.Around(); var level0 = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(level0, way); float l = size * dice.Between(.7f, 1.2f), tone = dice.Between(.62f, 1.12f);
                Cedar.Card(shape, at - way * l * .14f, way, level0 * Cos(roll) + up * Sin(roll), l, Boughs[(int)(dice.Next() * (Boughs.Length - .01f))], level == 0 ? 2 : 1, .13f * l, p =>
                {
                    var from = (p - middle) / new Vector3(spread, tall, spread); float far = from.Length(); return (Vector3.Normalize(from + new Vector3(0, .30f, 0)), Math.Clamp(.30f + .60f * far * far + .22f * from.Y, .22f, 1) * tone);
                });
            }
        }
        return shape.Done(leaf, maps);
    }
}
