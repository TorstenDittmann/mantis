using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The rice fields of Momiji. They lie like steps around the town, each as flat as water, with a bank of earth and grass between them. The harvest is over: what is
/// left is stubble in rows, sheaves on racks and stacks of straw. Everything comes from one grid that follows the street and is bent a little.
/// </summary>
internal static class Fields
{
    /// <summary>Metres along and across a field, and how far from the town the last one lies.</summary>
    private const float Long = 21, Broad = 13, Far_ = 142, Bank = .9f;
    private const int Many = 9;
    private static readonly Vector3 Town = Isle.Of("momiji").At, Way = Unit(new(89.46f, 0, -20.7f)), Over = new(-Way.Z, 0, Way.X);

    /// <summary>One field: how high it lies, its middle on the land and its dice. A field without rice keeps the land as it is.</summary>
    public readonly record struct Field(bool Rice, float High, Vector3 Middle, float Dice, float Turn);

    private static readonly Lazy<Field[,]> All = new(() =>
    {
        var all = new Field[2 * Many, 2 * Many + 6];
        for (int a = 0; a < all.GetLength(0); a++) for (int b = 0; b < all.GetLength(1); b++)
        {
            var on = new Vector2((a - Many + .5f) * Long, (b - Many - 3 + .5f) * Broad); var at = Land(on); float dice = SeededNoise.At(a, b, 611);
            float low = 999, high = -999; foreach (var (u, v) in (ReadOnlySpan<(float, float)>)[(0, 0), (-.4f, -.4f), (.4f, -.4f), (-.4f, .4f), (.4f, .4f)]) { var p = Land(on + new Vector2(u * Long, v * Broad)); float h = Isle.Before(p.X, p.Z); (low, high) = (MathF.Min(low, h), MathF.Max(high, h)); }
            bool rice = Far(at, Town) < Far_ && Street(at) > 27 && Isle.RoadOff(at.X, at.Z) > 10 && high - low < 5.2f && low > Isle.Sea + 2 && dice > .10f && !Isle.Places.Any(q => q.Id != "momiji" && Far(at, q.At) < q.Radius + 16);
            all[a, b] = new(rice, MathF.Floor(Isle.Before(at.X, at.Z) / .45f + .5f) * .45f, at, dice, SeededNoise.At(a, b, 612));
        }
        return all;
    });
    public static IEnumerable<Field> Rice => All.Value.Cast<Field>().Where(f => f.Rice);

    /// <summary>Metres from the street, from the maple to the gate.</summary>
    public static float Street(Vector3 p) => Ground.SegmentFar(p, Town - Scale(Way, 24), Town + Scale(Way, 62));
    private static Vector2 Bend(float x, float z) => new((SeededNoise.Value(new Vector2(x / 43, z / 43), 613) - .5f) * 15, (SeededNoise.Value(new Vector2(x / 43, z / 43), 614) - .5f) * 15);
    private static Vector2 Grid(float x, float z) { var p = new Vector3(x, 0, z) - Town; return new Vector2(Dot(p, Way), Dot(p, Over)) + Bend(x, z); }
    private static Vector3 Land(Vector2 on)
    {
        var p = Town; for (int i = 0; i < 6; i++) { var b = i == 0 ? default : Bend(p.X, p.Z); p = Town + Scale(Way, on.X - b.X) + Scale(Over, on.Y - b.Y); }
        return p with { Y = 0 };
    }
    private static float Smooth(float a, float b, float at) => Easing.Smooth((at - a) / (b - a));

    /// <summary>The field below a point, the one across the next bank in each direction, and how much of the point belongs to those.</summary>
    private static bool Find(float x, float z, out Field one, out Field side, out Field end, out Field corner, out float u, out float v, out float edge)
    {
        one = side = end = corner = default; u = v = edge = 0; if (MathF.Abs(x - Town.X) > Far_ + 24 || MathF.Abs(z - Town.Z) > Far_ + 24) return false;
        var g = Grid(x, z); float s = g.X / Long + Many, t = g.Y / Broad + Many + 3; int a = (int)MathF.Floor(s), b = (int)MathF.Floor(t); var all = All.Value; if (a < 1 || b < 1 || a >= all.GetLength(0) - 1 || b >= all.GetLength(1) - 1) return false;
        s -= a; t -= b; int na = s < .5f ? a - 1 : a + 1, nb = t < .5f ? b - 1 : b + 1; float along = MathF.Min(s, 1 - s) * Long, across = MathF.Min(t, 1 - t) * Broad;
        (one, side, end, corner) = (all[a, b], all[na, b], all[a, nb], all[na, nb]); u = .5f * (1 - Smooth(0, Bank, along)); v = .5f * (1 - Smooth(0, Bank, across)); edge = MathF.Min(along, across); return one.Rice || side.Rice && u > 0 || end.Rice && v > 0 || corner.Rice && u > 0 && v > 0;
    }

    /// <summary>The land with its steps, from the land before anybody dug there.</summary>
    public static float Shape(float x, float z, float h)
    {
        if (!Find(x, z, out var one, out var side, out var end, out var corner, out float u, out float v, out _)) return h;
        float Of(Field f) => f.Rice ? f.High : h; float near = Mix(Of(one), Of(side), u), next = Mix(Of(end), Of(corner), u);
        return Mix(near, next, v) + .32f * Smooth(.12f, .5f, MathF.Max(u, v));
    }

    /// <summary>1 where rice stood, 0 on the banks and everywhere else.</summary>
    public static float In(float x, float z) => Find(x, z, out var one, out _, out _, out _, out _, out _, out float edge) && one.Rice ? Smooth(Bank * .75f, Bank * 1.15f, edge) : 0;
    /// <summary>1 on the bank round a field, where grass grows.</summary>
    public static float Edge(float x, float z) => Find(x, z, out _, out _, out _, out _, out _, out _, out float edge) ? 1 - Smooth(Bank * .75f, Bank * 1.15f, edge) : 0;
    /// <summary>How much of the open land between the houses, the fields and the wood is meadow.</summary>
    public static float Meadow(float x, float z)
    {
        var p = new Vector3(x, 0, z); float far = Far(p, Town); if (far > 135) return 0; return Smooth(21, 26, Street(p)) * Smooth(135, 95, far) * (1 - In(x, z));
    }
    /// <summary>Whether the wood has to stay away.</summary>
    public static bool Taken(float x, float z) => Find(x, z, out _, out _, out _, out _, out _, out _, out _);
    /// <summary>The dice of the field at a point, and which way its rows run.</summary>
    public static (float Dice, float Turn) Kind(float x, float z) => Find(x, z, out var one, out _, out _, out _, out _, out _, out _) ? (one.Dice, one.Turn) : default;

    // ---------------------------------------------------------------- what the harvest left

    /// <summary>Sheaves on racks: the foot of the middle and the way along it. One rack is five metres long.</summary>
    public static readonly Lazy<(Vector3 Foot, Vector3 Along)[]> Racks = new(() => [.. Rice.Where(f => f.Dice is > .12f and < .52f).SelectMany(f =>
    {
        // Two in a row on a large field, along it.
        var at = f.Middle + Scale(Over, (f.Turn - .5f) * 5); (Vector3, Vector3)[] one = [(Ground.On(at), Way)], two = [(Ground.On(at - Scale(Way, 2.7f)), Way), (Ground.On(at + Scale(Way, 2.7f)), Way)]; return f.Dice < .34f ? two : one;
    })]);
    /// <summary>Stacks of straw round a pole, a little taller than a man.</summary>
    public static readonly Lazy<Vector3[]> Stacks = new(() => [.. Rice.Where(f => f.Dice > .60f).SelectMany(f => Enumerable.Range(0, f.Dice > .85f ? 3 : 1).Select(i => Ground.On(f.Middle + Scale(Way, (f.Turn - .5f) * 9 + i * 2.6f) + Scale(Over, (i & 1) * 1.1f - 3))))]);
    /// <summary>The oldest cedars of the town. They stand together behind the houses and are higher than every roof.</summary>
    public static readonly Lazy<Pillar[]> Grove = new(() => [.. new (float X, float Z, float R, float H)[] { (-41, -9, .84f, 27), (-46, -3, .66f, 24), (-44, 5, .74f, 25), (-38, 12, .60f, 22), (18, 25.5f, .62f, 21) }
        .Select(t => { var p = Town + Scale(Way, t.X) + Scale(Over, t.Z); return new Pillar(Ground.On(p), t.R, t.H, Pillar.Trunk); })]);

    /// <summary>What of it stops you.</summary>
    public static readonly Lazy<Pillar[]> Solids = new(() => [.. Racks.Value.SelectMany(r => Enumerable.Range(-3, 7).Select(i => new Pillar(Ground.On(r.Foot + Scale(r.Along, i * .75f)), .34f, 1.6f, Pillar.Post))), .. Stacks.Value.Select(p => new Pillar(p, .72f, 2.1f, Pillar.Post)), .. Grove.Value]);
}
