using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Pass;

/// <summary>
/// The yard before the great bath of Yunomori: the hot pool, the channel that carries its water under the village, the rail with eleven towels, a stone lantern and the ways that are kept free.
/// X is east and Z is south, in metres from the middle of the village.
/// </summary>
internal static class BathYard
{
    private static float Dice(int k) => Maker.Dice(k, 970);
    private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x);
    public static readonly Vector2 Pool = new(-13.5f, -10.6f), Lantern = new(-16.9f, -13.9f), Stove = new(-1.05f, -19.0f);
    /// <summary>How high the water stands over the land.</summary>
    public const float Level = .17f;
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Isle.Of("yunomori").At + new Vector3(x, 0, z), up);
    /// <summary>The same from the middle of the village, for what is drawn there.</summary>
    internal static Vector3 P(float x, float z, float up = 0) => On(x, z, up) - On(0, 0);
    internal static Vector3 P(Vector2 p, float up = 0) => P(p.X, p.Y, up);

    /// <summary>The edge of the pool in a direction.</summary>
    private static float Edge(float a) => 1 + .10f * Sin(a * 2 + .7f) + .07f * Sin(a * 3 + 2) + .04f * Sin(a * 5);
    private const float Wide = 3.7f, Deep = 2.7f;
    private static Vector2 Rim(float a, float out_ = 0) => Pool + new Vector2(Cos(a) * (Wide * Edge(a) + out_), Sin(a) * (Deep * Edge(a) + out_));
    internal static Vector2 Edge_(float a) => Rim(a);
    /// <summary>Metres from the water of the pool. Below zero in it.</summary>
    public static float FromPool(float x, float z) { var d = new Vector2(x, z) - Pool; float a = Atan2(d.Y / Deep, d.X / Wide), r = Sqrt(d.X * d.X / Wide / Wide + d.Y * d.Y / Deep / Deep); return (r - Edge(a)) * (Wide + Deep) / 2; }

    private static readonly Vector2[] Channel = [new(-10.1f, -9.0f), new(-8.7f, -7.7f), new(-6.8f, -6.9f), new(-4.4f, -6.5f), new(-1.6f, -5.9f), new(1.6f, -5.6f), new(6, -6.0f), new(11, -8.4f), new(17.5f, -12.2f), new(24, -15.3f), new(31, -17.6f), new(39, -20.0f)];
    private static readonly Curve Run = Curve.Through([.. Channel.Select(c => new Vector3(c.X, 0, c.Y))]);
    /// <summary>A place in the running water: 0 at the pool, 1 where it leaves the village.</summary>
    public static Vector3 Stream(float q) { var p = Run.At(q * Run.Length).Position; return On(p.X, p.Z, .20f); }
    /// <summary>How long it is.</summary>
    public static float Long => Run.Length;
    private static readonly Vector2[] Way = [new(-1.6f, -1.2f), new(-3.9f, -3.6f), new(-5.4f, -6.7f), new(-6.7f, -9.8f), new(-7.6f, -13), new(-8, -16.6f)];
    private static readonly Vector2[] Side = [new(-7.7f, -14.4f), new(-5.4f, -16.2f), new(-2.6f, -17.0f), new(-.6f, -17.3f)], Bathers = [new(-7.2f, -12), new(-8.6f, -11.3f), new(-9.7f, -10.9f)], Village = [new(-1.9f, -.6f), new(2.5f, -2.6f), new(8, -4.4f), new(15, -8.6f), new(22, -12.4f), new(30, -15.0f), new(38, -17.4f)], First = [new(16.3f, -9.6f), new(16.9f, -13.4f), new(17, -17.6f)], Second = [new(26.6f, -13.9f), new(27.2f, -18.4f), new(28.6f, -24)], Hang = [new(-6.2f, -9.2f), new(-4.4f, -9.0f), new(-2.4f, -9.6f)];
    /// <summary>The trodden street from the last house to the gate of the yard, for whoever walks on it.</summary>
    internal static IEnumerable<Vector3> Lane => Village.Reverse().Select(p => On(p.X, p.Y));
    /// <summary>From the street to the doors that look at it. Whoever lives there has trodden it every morning.</summary>
    private static readonly Lazy<Vector2[][]> Doors = new(() => [.. Pass.Street.Facing.Select(h => new Vector2[] { h, Nearest(h) })]); // Later, because the street asks this class for its wood.
    private static Vector2 Nearest(Vector2 p) { var best = Village[0]; for (int i = 0; i + 1 < Village.Length; i++) for (int k = 0; k <= 20; k++) { var q = Vector2.Lerp(Village[i], Village[i + 1], k / 20f); if (Vector2.DistanceSquared(q, p) < Vector2.DistanceSquared(best, p)) best = q; } return best; }
    private static float ToDoor(float x, float z) { float best = 99; foreach (var d in Doors.Value) best = Min(best, Off(d, x, z)); return best; }
    private static float Off(Vector2[] line, float x, float z) { float best = 99; for (int i = 0; i + 1 < line.Length; i++) best = Min(best, Ground.SegmentFar(new(x, 0, z), new(line[i].X, 0, line[i].Y), new(line[i + 1].X, 0, line[i + 1].Y))); return best; }

    /// <summary>What lies at a point: how deep the snow is, how far it has melted and how much it is trodden.</summary>
    private static (float High, float Melt, float Trod) Lies(float x, float z)
    {
        float wave = Maker.Wave(x * .9f, z * .9f, 971), small = Maker.Wave(x * 2.7f, z * 2.7f, 972), pool = FromPool(x, z), stream = Off(Channel, x, z), way = Off(Way, x, z), side = Min(Off(Side, x, z), Min(Off(Bathers, x, z), Min(Off(Hang, x, z), x < -3 ? 99 : Min(Off(Village, x, z) - .35f + .12f * wave, Min(Off(First, x, z), Min(Off(Second, x, z), ToDoor(x, z))))))), stove = Vector2.Distance(new(x, z), Stove + new Vector2(0, 1.2f));
        float melt = Max(1 - Smooth(.75f, 1.75f, pool + .30f * wave), Max(1 - Smooth(.42f, .95f, stream + .16f * wave), Max(1 - Smooth(.50f, 1.25f, way + .18f * small), 1 - Smooth(1.0f, 2.1f, stove + .3f * wave))));
        float trod = Max(1 - Smooth(.65f, 1.15f, way + .15f * small), 1 - Smooth(.40f, .75f, side + .14f * small));
        // What has been shovelled lies in a bank along the way.
        float bank = .17f * Exp(-Pow((way - 1.75f) / .46f, 2)) * (.6f + .5f * small) + .12f * Exp(-Pow((pool - 2.1f) / .4f, 2)) * (.7f + .5f * small);
        float high = .27f + .07f * wave + .025f * small + bank; high *= 1 - .74f * trod; high *= 1 - melt; high = Min(Max(high, 0), .34f + .1f * high);
        // Along the street it has been shovelled to both sides, except where a path leaves it.
        if (x > 3)
        {
            // Heap beside heap, as a shovel throws them: steep to the street, long behind, and no two alike.
            float road = Off(Village, x, z), out_ = Min(Min(Off(First, x, z), Off(Second, x, z)), ToDoor(x, z)), open = Smooth(.7f, 1.6f, out_ + .15f * small), from = road - 1.95f - .22f * wave, heaps = .45f + .55f * Pow(Abs(Sin(x * 1.05f + z * .35f + 1.2f * wave)), .7f);
            high += .66f * Exp(-Pow(from / (from < 0 ? .34f : .95f), 2)) * heaps * open * Smooth(3, 6, x) * (1 - melt) * Smooth(1.0f, 1.8f, stream);
            // What slid from the roofs lies before the walls in one long back.
            float wall = Pass.Street.FromHouses(x, z); high += .52f * Exp(-Pow((wall - 1.75f - .25f * wave) / .55f, 2)) * (.7f + .45f * small) * open * (1 - melt) * Smooth(1.6f, 2.6f, road) * Smooth(1.0f, 1.8f, stream);
        }
        // Below the eaves lies little of it, and the drops have made it hard.
        if (x > 8) high *= .24f + .76f * Smooth(.55f, 1.8f, Pass.Street.FromHouses(x, z) + .25f * wave);
        // The wind heaps it up at the feet of the rail and of the lantern.
        foreach (var foot in (ReadOnlySpan<Vector2>)[RailA, RailB, Lantern]) high += .13f * Exp(-Vector2.DistanceSquared(new(x, z), foot) / .11f) * (1 - melt);
        return (high + .045f, melt, trod * (1 - melt));
    }

    /// <summary>A place on top of the snow, a little pressed in.</summary>
    public static Vector3 Stand(float x, float z) => On(x, z, Lies(x, z).High - .02f);
    private const float West = -27, East = 9, North = -33, South = 5.5f;
    /// <summary>The floor of the yard. At its border it sinks below the land, whose own snow goes on from there.</summary>
    public static Mesh Floor()
    {
        const float step = .125f; int columns = (int)((East - West) / step), rows = (int)((South - North) / step); var snow = new Snow(); Vector2 At(float u, float v) => new(float.Lerp(West, East, u), float.Lerp(North, South, v));
        return snow.Sheet(columns, rows, (u, v) =>
        {
            var p = At(u, v); var (high, _, _) = Lies(p.X, p.Y); float edge = Min(Min(p.X - West, East - p.X), Min(p.Y - North, South - p.Y)), fade = Smooth(.2f, 4.5f, edge + 1.1f * Maker.Wave(p.X * .4f, p.Y * .4f, 973)); return P(p, float.Lerp(-.10f, high, fade));
        }, (u, v) => { var p = At(u, v); var (_, melt, trod) = Lies(p.X, p.Y); return new(melt, trod, 0, 1); }, (u, v) => { var p = At(u, v); return FromPool(p.X, p.Y) < -.5f || Abs(p.X + 8) < 5.60f && Abs(p.Y + 22) < 3.75f; }).Done(.21f, true);
    }

    /// <summary>The street along the channel, from the yard to the last house. It sinks below the land on both sides like the yard does.</summary>
    public static Mesh Street()
    {
        const float north = 6.2f, south = 10.5f, step = .17f; var snow = new Snow(); var line = Run; float from = 0; while (line.At(from).Position.X < 3.2f) from += .1f; float l = line.Length - from - .3f; int long_ = (int)(l / step), across = (int)((north + south) / step);
        Vector2 At(float u, float v) { float d = from + l * v; var p = line.At(d).Position; var way = Vector3.Normalize(line.At(Min(line.Length, d + .6f)).Position - line.At(Max(0, d - .6f)).Position); return new Vector2(p.X, p.Z) + new Vector2(-way.Z, way.X) * (u * (north + south) - north); }
        return snow.Sheet(across, long_, (u, v) =>
        {
            var p = At(u, v); float side = Min(u, 1 - u) * (north + south), end = Min(v * l + .4f, (1 - v) * l), fade = Smooth(.05f, 1.7f, side + .5f * Maker.Wave(p.X * .5f, p.Y * .5f, 973)) * Smooth(0, 1.6f, end); return P(p, float.Lerp(-.10f, Lies(p.X, p.Y).High - .012f, fade));
        }, (u, v) => { var p = At(u, v); var (_, melt, trod) = Lies(p.X, p.Y); return new(melt, trod, 0, 1); }).Done(.34f, true);
    }

    // The flakes come slanting from the west, so the cover reaches further on that side.
    private static bool Warm(float x, float z) { for (float q = 0; q < .9f; q += .22f) if (Lies(x + q, z - q * .4f).Melt > .38f) return true; return false; }
    /// <summary>What hangs unseen over the warm ground, so that the falling snow does not stay on its stones.</summary>
    public static Mesh Thaw()
    {
        const float step = .25f; var v = new List<Vertex>(); var ix = new List<uint>();
        for (float x = West + 5; x < 40; x += step) for (float z = -22; z < South - 1; z += step) if ((x < East || z < -4) && Warm(x + step / 2, z + step / 2)) { uint n = (uint)v.Count; const float up = .66f; foreach (var (a, b) in ((int, int)[])[(0, 0), (1, 0), (1, 1), (0, 1)]) v.Add(new(P(x + a * step, z + b * step, up), Vector3.UnitY, Vector4.One, default)); ix.AddRange([n, n + 2, n + 1, n, n + 3, n + 2]); }
        return new([.. v], [.. ix]);
    }

    public static Mesh Water()
    {
        // Out of the pool it runs faster, and the channel takes it along.
        var v = new List<Vertex>(); var ix = new List<uint>(); var aside = new Vector3(.96f, .28f, 0); const int round = 72, rings = 9;
        for (int r = 0; r <= rings; r++) for (int i = 0; i <= round; i++) { float a = i * Tau / round, q = r / (float)rings; var at = Pool + (Rim(a, .22f) - Pool) * q; v.Add(new(P(at, Level), aside, new(Pow(q, 5), 1, 0, 1), new(.02f, .03f))); }
        for (uint r = 0; r < rings; r++) for (uint i = 0; i < round; i++) { uint q = r * (round + 1) + i, n = q + round + 1; ix.AddRange([q, q + 1, n, q + 1, n + 1, n]); }
        uint first = (uint)v.Count; var path = Curve.Through([.. Channel.Select(c => new Vector3(c.X, 0, c.Y))]); int steps = (int)(path.Length / .2f);
        for (int s = 0; s <= steps; s++) { var on = path.At(s * path.Length / steps); var way = Vector3.Normalize(path.At(Min(path.Length, s * path.Length / steps + .1f)).Position - path.At(Max(0, s * path.Length / steps - .1f)).Position); foreach (int side in (int[])[-1, 1]) { var p = on.Position + new Vector3(-way.Z, 0, way.X) * (side * .25f); v.Add(new(P(p.X, p.Z, Level - .02f - .035f * s / steps), aside, new(.55f, .1f, 0, 1), new(way.X * .5f, way.Z * .5f))); } }
        for (uint s = 0; s < steps; s++) { uint q = first + s * 2; ix.AddRange([q, q + 1, q + 2, q + 1, q + 3, q + 2]); }
        // Each triangle looks up.
        for (int i = 0; i < ix.Count; i += 3) { var (a, b, c) = (v[(int)ix[i]].Position, v[(int)ix[i + 1]].Position, v[(int)ix[i + 2]].Position); if (Vector3.Cross(b - a, c - a).Y < 0) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]); } return new([.. v], [.. ix]) { Shading = Snow.Spring };
    }

    // ---------------------------------------------------------------- what stands in it

    internal static readonly Look Wet = new("fieldstone", new Wear(.35f, .3f, .22f, .75f) { Tint = new(1.12f, 1.04f, .98f, 1) }, 1, true), Pale = new("hinoki", new Wear(.05f, .1f) { Tint = new(1.25f, 1.12f, .92f, 1) }), Old = new("cedar", new Wear(.7f, .5f, .2f) { Uneven = 1, Tint = new(.60f, .56f, .52f, 1) }), Grey = new("granite", new Wear(.45f, .55f, .30f) { Tint = new(.80f, .81f, .84f, 1) }, 1, true);

    public static void Stones(Maker m, Maker fine, Snow snow)
    {
        // Boulders around the water, no two alike. Those that stand back from it carry snow.
        const int many = 25; for (int i = 0; i < many; i++)
        {
            float a = (i + .5f * (Dice(i) - .5f)) * Tau / many, big = .62f + .50f * Dice(i + 40), tall = .42f + .42f * Pow(Dice(i + 80), 2) + (Sin(a) < -.3f ? .22f : 0); if (i == 0 || Vector2.Distance(Rim(a), Channel[0]) < .5f) continue; var at = Rim(a, .30f + .10f * Dice(i + 120));
            m.Stone(Wet, P(at, .10f + tall * .16f), new(big, tall, big * (.72f + .3f * Dice(i + 160))), -a + PI / 2, .75f, null, 36); if (Dice(i + 200) > .45f) m.Stone(Wet, P(Rim(a + .10f, .72f + .2f * Dice(i + 220)), .08f), new Vector3(.34f, .24f, .30f) * (.7f + .7f * Dice(i + 240)), i, .7f, null, 22);
            if (Sin(a) < -.3f && Dice(i + 260) > .25f) snow.Cap(P(at + (at - Pool) * .03f, .10f + tall * .62f), big * .34f, .13f + .05f * Dice(i + 280), i, big * .28f);
        }
        // One flat stone leads into the water, and it is worn where one sits down.
        m.Slab(Grey, P(Rim(.55f, .45f), .16f), new(1.25f, .24f, .80f), -.9f, null, 5, p => .16f * Exp(-p.X * p.X * 3 - p.Z * p.Z * 3));
        // Two rows of kerbs lead the channel. In one place somebody has lifted a slab and laid it back crooked.
        var path = Curve.Through([.. Channel.Select(c => new Vector3(c.X, 0, c.Y))]); int n = (int)(path.Length / .62f);
        for (int i = 0; i < n; i++) foreach (int s in (int[])[-1, 1])
        {
            float d = (i + .5f) * path.Length / n; var way = Vector3.Normalize(path.At(Min(path.Length, d + .1f)).Position - path.At(Max(0, d - .1f)).Position); var p = path.At(d).Position + new Vector3(-way.Z, 0, way.X) * (s * (.33f + .02f * Dice(i * 2 + s + 300))); m.Slab(Grey, P(p.X, p.Z, .12f + .02f * Dice(i + 320)), new(.60f, .26f, .20f + .05f * Dice(i + 340 + s)), Atan2(-way.Z, way.X) + .08f * (Dice(i * 3 + s + 360) - .5f), new Vector3(.75f + .4f * Dice(i * 5 + s + 380)), 6, null, 18);
        }
        // Flat stones from the gate to the door.
        var walk = Curve.Through([.. Way.Select(c => new Vector3(c.X, 0, c.Y))]); for (int i = 0; i < 24; i++) { float d = (i + .5f) * walk.Length / 24; var p = walk.At(d).Position; if (Off(Channel, p.X, p.Z) < .55f) continue; m.Slab(Grey, P(p.X + .14f * (Dice(i + 400) - .5f), p.Z, .055f), new(.70f + .36f * Dice(i + 420), .13f, .48f + .10f * Dice(i + 440)), .3f * (Dice(i + 460) - .5f) - .25f, new Vector3(.8f + .35f * Dice(i + 480)), 5, p2 => .10f * Exp(-p2.X * p2.X * 4), 30); }
        var cross = new Vector2(-5.5f, -6.68f); m.Slab(Grey, P(cross, .27f), new(1.25f, .17f, .95f), -.2f, null, 6, p => .20f * Exp(-p.X * p.X * 3));
        // Before each door a slab leads over it.
        foreach (var (x, z, turn) in ((float, float, float)[])[(26.9f, -16.3f, -.32f), (9.0f, -7.5f, -.45f)]) m.Slab(Grey, P(x, z, .27f), new(1.30f, .17f, 1.0f), turn, null, 6, p => .18f * Exp(-p.X * p.X * 3));
        StoneLantern(m, snow);
        // Buckets, stacked as they are after the last guest, one still out, and the ladle over the edge.
        void Bucket(float x, float z, float up, float lean = 0) => Put(m, P(x, z, up), x * 7, q => Tub(q, .15f, .17f), lean); for (int row = 0; row < 3; row++) for (int k = 0; k < 3 - row; k++) Bucket(-9.35f + (k + row * .5f) * .335f, -13.55f - .05f * row, .05f + row * .175f); Bucket(-9.55f, -11.75f, .10f, .0f); Put(fine, P(-9.52f, -11.72f, .24f), 1.2f, Ladle);
    }

    private static void StoneLantern(Maker m, Snow snow)
    {
        // Six-sided, moss below and soot above its window, as such lanterns stand before old baths.
        var at = P(Lantern, .02f); void Six(float up, params ReadOnlySpan<Vector2> line) => m.Turned(Grey, at + new Vector3(0, up, 0), line, new(1.05f, 1.04f, 1), 6);
        Six(0, new(0, 0), new(.44f, 0), new(.46f, .05f), new(.44f, .17f), new(.33f, .21f), new(.30f, .27f), new(.19f, .31f), new(0, .31f)); m.Turned(Grey, at + new Vector3(0, .30f, 0), [new(.150f, 0), new(.165f, .03f), new(.145f, .08f), new(.128f, .32f), new(.130f, .40f), new(.155f, .43f), new(.155f, .47f), new(.130f, .50f), new(.128f, .75f), new(.150f, .88f), new(.165f, .92f)], new(1, 1, 1), 26);
        Six(1.20f, new(0, 0), new(.17f, 0), new(.27f, .07f), new(.38f, .13f), new(.385f, .20f), new(.30f, .22f), new(0, .22f)); for (int i = 0; i < 6; i++) { float a = i * Tau / 6; m.Timber(Grey, at + new Vector3(Cos(a) * .215f, 1.41f, Sin(a) * .215f), at + new Vector3(Cos(a) * .215f, 1.74f, Sin(a) * .215f), .075f, .065f, new(Cos(a), 0, Sin(a)), new(.8f, .78f, .75f), .003f); }
        Six(1.72f, new(0, 0), new(.24f, 0), new(.50f, .035f), new(.525f, .085f), new(.40f, .13f), new(.26f, .24f), new(.12f, .34f), new(0, .36f)); m.Turned(Grey, at + new Vector3(0, 2.06f, 0), [new(.07f, 0), new(.10f, .03f), new(.085f, .06f), new(.115f, .12f), new(.10f, .19f), new(.03f, .26f), new(0, .28f)], null, 18);
        snow.Cap(at + new Vector3(0, 1.80f, 0), .56f, .47f, 5); snow.Cap(at + new Vector3(.02f, 2.27f, 0), .105f, .12f, 6);
    }
    public static readonly House Flame = new("yunomori-stone-light", (m, _, _) => m.Turned(Looks.Lit, default, [new(.165f, 0), new(.168f, .16f), new(.165f, .31f)], null, 6), 1);
    public static Vector3 Light => On(Lantern.X, Lantern.Y, 1.43f);

    // ---------------------------------------------------------------- the rail with the towels

    private static readonly Vector2 RailA = new(-5.1f, -9.95f), RailB = new(-1.35f, -10.75f); private const float High = 1.52f;
    private static readonly Look Cotton = new("canvas", new Wear(.12f, .1f) { Both = true, Uneven = .5f, Tint = new(.80f, .77f, .70f, .35f), Thin = new(.30f, .28f, .24f) }, 1.3f);
    /// <summary>The one that has been hanging there for eight years.</summary>
    public const int Frozen = 1; public const int Towels = 11;
    /// <summary>The middle of the upper edge of a towel, how it hangs along the rail, and where its front is.</summary>
    private static (Vector3 At, Vector3 Along, Vector3 Out) Towel(int i)
    {
        Vector3 a = P(RailA, High), b = P(RailB, High), along = Vector3.Normalize(b - a), out_ = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); if (out_.Z < 0) out_ = -out_; return (Vector3.Lerp(a, b, (i + .62f + .10f * (Dice(i + 700) - .5f)) / (Towels + .25f)), along, out_);
    }
    /// <summary>The end of the rail, where a lamp hangs beside the frozen towel every night.</summary>
    public static Vector3 Hook { get { var (_, along, out_) = Towel(0); return P(RailA, High) + On(0, 0) - along * .17f + out_ * .02f; } }
    public static Vector3 Steams(int i) { var (at, _, _) = Towel(i); return at + On(0, 0) - new Vector3(0, .25f, 0); }

    public static void Rail(Maker m, Maker fine, Snow snow)
    {
        Vector3 a = P(RailA, High), b = P(RailB, High), along = Vector3.Normalize(b - a), out_ = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); if (out_.Z < 0) out_ = -out_;
        foreach (var (end, s) in ((Vector3, int)[])[(a, -1), (b, 1)])
        {
            var foot = end with { Y = end.Y - High }; m.Timber(Looks.Damp, foot - new Vector3(0, .1f, 0), end + new Vector3(0, .20f, 0), .10f, .10f, along, new(.8f, .74f, .68f), .004f); m.Timber(Looks.Damp, foot + out_ * .42f + new Vector3(0, .06f, 0), foot - out_ * .42f + new Vector3(0, .06f, 0), .11f, .10f, Vector3.UnitY, new(.7f, .65f, .6f), .004f);
            foreach (int k in (int[])[-1, 1]) m.Timber(Looks.Damp, foot + out_ * (.36f * k) + new Vector3(0, .10f, 0), foot + out_ * (.04f * k) + new Vector3(0, .62f, 0), .05f, .05f, along, new(.7f, .65f, .6f), .002f); fine.Lash(Looks.Rope, end + new Vector3(0, .02f, 0), Vector3.Normalize(along + new Vector3(0, .4f, 0)), .070f, .007f, 5); snow.Cap(end + new Vector3(0, .19f, 0), .085f, .10f, 20 + s);
        }
        m.Bamboo(Looks.Bamboo, a - along * .22f, b + along * .22f, .024f); m.Bamboo(Looks.Bamboo, a - along * .16f - new Vector3(0, .92f, 0), b + along * .16f - new Vector3(0, .92f, 0), .018f);
        for (int i = 0; i < Towels; i++) if (i != Frozen) Hanging(m, i);
    }

    /// <summary>The eleventh towel: a board of ice, or when nobody comes any more who used it, a towel as the others.</summary>
    internal static readonly House Eleventh = new("yunomori-eleventh", (m, fine, _) => Board(m, fine, Frozen), 14) { Casts = 0b0011 }, Dry = new("yunomori-dry", (m, _, _) => Hanging(m, Frozen), 14) { Casts = 0b0011 };

    /// <summary>Cotton, still warm. It hangs in soft folds over the rail, one end longer than the other, and each house has its own pattern.</summary>
    private static void Hanging(Maker m, int i)
    {
        var (top, along, out_) = Towel(i); float wide = .295f, front = .60f + .14f * Dice(i + 720), back = .34f + .16f * Dice(i + 740), all = front + back, slant = .05f * (Dice(i + 760) - .5f); int kind = i % 5;
        Vector3 At(float u, float v)
        {
            float s = v * all - back, down = Abs(s), x = (u - .5f) * wide * (1 - .10f * Min(1, down * 2)) + slant * down; float fold = .020f * Min(1, down * 5) * Sin(u * 9.5f + i * 1.7f + .8f * Sin(down * 3)) + .010f * Min(1, down * 4) * Sin(u * 21 + i);
            // Around the bamboo it makes a small arch.
            float r = .029f, turn = Math.Clamp(s / r, -PI / 2, PI / 2), rest = Max(0, down - r * PI / 2) * Sign(s); return top + along * x + out_ * (r * Sin(turn) + fold + .02f * rest) + new Vector3(0, r * Cos(turn) - Abs(rest) - .012f * Cos(u * 9.5f + i * 1.7f) * Min(1, down * 3), 0);
        }
        var blue = new Vector3(.055f, .10f, .26f); m.Sheet(Cotton, At, 26, 44, out_, (u, v) => new(u * wide, v * all), (u, v) =>
        {
            float s = v * all - back, y = Abs(s), x = (u - .5f) * wide; bool ink = kind switch { 0 => y > front - .10f && y < front - .06f || y > front - .045f && y < front - .030f, 1 => (int)MathF.Floor((x + 9) / .037f) % 2 == 0 && y > front * .55f, 2 => Pow((x % .075f + .075f) % .075f - .037f, 2) + Pow(y % .075f - .037f, 2) < .00028f, 3 => Abs(((y * 14 + Abs(((x * 14) % 1 + 1) % 1 - .5f) * 1.4f) % 1) - .5f) < .13f, _ => y > front - .22f };
            return new((ink ? blue * (1.1f + .5f * Dice(i + 780)) : Vector3.One * (.92f + .12f * Dice(i + 800))) * (1 - .10f * Min(1, y)), 1);
        }, (u, v, n) => { float s = v * all - back; var o = s >= 0 ? out_ : -out_; return Abs(s) < .05f ? (n.Y < 0 ? -n : n) : Vector3.Dot(n, o) < 0 ? -n : n; });
    }

    /// <summary>The eleventh. It froze in the wind of one night and has kept the shape of that wind.</summary>
    private static void Board(Maker m, Maker fine, int i)
    {
        var (top, along, out_) = Towel(i); const float wide = .31f, front = .74f, back = .30f, all = front + back;
        Vector3 At(float u, float v, float thick)
        {
            float s = v * all - back, down = Abs(s); float blown = s > 0 ? .52f * s * s + .10f * s : .06f * down, x = (u - .5f) * wide, ripple = .022f * Min(1, down * 4) * Sin(u * 7 + down * 5) + .003f * Maker.Wave(u * 19, v * 41, 975); float r = .032f, turn = Math.Clamp(s / r, -PI / 2, PI / 2), rest = Max(0, down - r * PI / 2);
            return top + along * (x + .05f * down) + out_ * (r * Sin(turn) + (s > 0 ? 1 : -1) * blown * Min(1, down * 3) + ripple + thick) + new Vector3(0, r * Cos(turn) - rest * (s > 0 ? .86f : 1), 0);
        }
        foreach (int side in (int[])[-1, 1]) m.Sheet(Snow.Ice, (u, v) => At(u, v, side * .006f), 24, 44, out_ * side, (u, v) => new(u * wide, v * all), (u, v) => new(.72f + .28f * Maker.Wave(u * 5, v * 9, 976), 0, 0, 1), (u, v, n) => { float s = v * all - back; var o = (s >= 0 ? out_ : -out_) * side; return Abs(s) < .05f ? n : Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int k = 0; k < 9; k++) { float u = (k + .5f) / 9; var p = At(u, 1, 0) + new Vector3(0, .008f, 0); float l = .05f + .17f * Pow(Dice(k + 820), 1.5f); fine.Tube(Snow.Ice, [p, p - new Vector3(0, l * .5f, 0), p - new Vector3(0, l, 0)], t => .010f * Pow(1 - t, .8f) + .001f, new(.35f, 0, 0), 7); }
        for (int k = 0; k < 7; k++) { var p = top + along * ((k - 3) * .055f) - new Vector3(0, .026f, 0) - out_ * .02f; float l = .04f + .09f * Dice(k + 840); fine.Tube(Snow.Ice, [p, p - new Vector3(0, l * .5f, 0), p - new Vector3(0, l, 0)], t => .007f * (1 - t) + .001f, new(.4f, 0, 0), 6); }
    }

    // ---------------------------------------------------------------- fence, stove, prints

    /// <summary>A fence of old boards, with a load of snow on its top. The gate toward the village stands open and has a bar that is new.</summary>
    public static void Fence(Maker m, Snow snow)
    {
        void Run(Vector2 a, Vector2 b, int seed)
        {
            float l = Vector2.Distance(a, b); int posts = Math.Max(1, (int)Round(l / 1.9f)); Vector3 along = Vector3.Normalize(P(b) - P(a)), out_ = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitY)); for (int i = 0; i <= posts; i++) { var p = P(Vector2.Lerp(a, b, i / (float)posts)); m.Timber(Old, p - new Vector3(0, .1f, 0), p + new Vector3(0, 1.86f, 0), .13f, .13f, along, null, .005f); }
            for (float q = .08f; q < l; q += .165f) { int k = seed + (int)(q * 10); var p = P(Vector2.Lerp(a, b, q / l)) - out_ * .06f; m.Timber(Old, p + new Vector3(0, .10f, 0), p + new Vector3(0, 1.68f + .05f * Dice(k), 0) + along * (.02f * (Dice(k + 1) - .5f)), .155f, .020f, along, new Vector3(.75f + .5f * Dice(k + 2)), .003f); }
            foreach (float y in (float[])[.45f, 1.42f]) m.Timber(Old, P(a, y), P(b, y), .08f, .05f, Vector3.UnitY, null, .004f); var turn = Matrix4x4.CreateRotationY(Atan2(-along.Z, along.X)) * Matrix4x4.CreateTranslation(P(Vector2.Lerp(a, b, .5f), 1.80f)); m.At = turn; m.Timber(Old, new(-l / 2, -.03f, 0), new(l / 2, -.03f, 0), .24f, .035f, Vector3.UnitZ, null, .004f); m.At = Matrix4x4.Identity; snow.At = turn; snow.Load(-l / 2 - .05f, l / 2 + .05f, -.17f, .17f, (_, _) => 0, .20f, 980 + (uint)seed, null, .15f); snow.At = Matrix4x4.Identity;
        }
        Run(new(-20.4f, -3.4f), new(-20.4f, -18.6f), 1000); Run(new(-20.4f, -18.6f), new(-14.2f, -20.6f), 2000); Run(new(-20.4f, -3.4f), new(-11.2f, -1.9f), 3000); Run(new(-11.2f, -1.9f), new(-3.6f, -1.1f), 4000); Run(new(2.6f, -14.6f), new(2.6f, -8.2f), 5000);
        // The gate: two posts, a lintel, one leaf that leans against the fence, and the bar.
        Vector2 g0 = new(-3.1f, -1.0f), g1 = new(-.3f, -1.9f); var way = Vector3.Normalize(P(g1) - P(g0)); foreach (var g in (Vector2[])[g0, g1]) { m.Timber(Looks.Grime, P(g, -.1f), P(g, 2.75f), .20f, .20f, way, new(1.2f, 1.15f, 1.1f), .008f); m.Stone(Looks.Field, P(g, .04f), new(.46f, .3f, .46f), 2, .7f); }
        m.Timber(Looks.Grime, P(g0, 2.62f) - way * .45f, P(g1, 2.62f) + way * .45f, .20f, .17f, Vector3.UnitY, new(1.2f, 1.15f, 1.1f), .008f); var over = Matrix4x4.CreateRotationY(Atan2(-way.Z, way.X)) * Matrix4x4.CreateTranslation(P(Vector2.Lerp(g0, g1, .5f), 2.73f)); snow.At = over; snow.Load(-1.95f, 1.95f, -.17f, .17f, (_, _) => 0, .24f, 990, null, .16f); snow.At = Matrix4x4.Identity;
    }
    /// <summary>The bar of the gate, from this winter. Shino burns it when nobody has to be kept out any more.</summary>
    public static readonly House Bar = new("yunomori-bar", (m, _, _) => m.Timber(Pale, P(-3.45f, -1.30f, .06f), P(-3.15f, -1.32f, 2.25f), .115f, .10f, Vector3.Normalize(P(-.3f, -1.9f) - P(-3.1f, -1.0f)), null, .002f), 4);

    /// <summary>Where the water of the inner bath is heated: a wall of clay with a black mouth, wood for the night, and a bench.</summary>
    public static void Fireplace(Maker m, Maker fine, Snow snow)
    {
        var at = P(Stove, 0); var roof = new Vector3(0, 2.35f, 0); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Damp, at + new Vector3(s * 1.35f, -.1f, 1.45f), at + new Vector3(s * 1.35f, 2.12f, 1.45f), .13f, .13f, Vector3.UnitX, new(.7f, .64f, .58f), .005f); m.Timber(Looks.Damp, at + new Vector3(s * 1.35f, 2.55f, -.55f), at + new Vector3(s * 1.35f, 2.05f, 1.75f), .10f, .12f, Vector3.UnitX, new(.7f, .64f, .58f), .005f); }
        m.Timber(Looks.Damp, at + new Vector3(-1.6f, 2.10f, 1.45f), at + new Vector3(1.6f, 2.10f, 1.45f), .14f, .14f, Vector3.UnitZ, new(.7f, .64f, .58f), .005f); for (int i = 0; i < 13; i++) m.Timber(Old, at + new Vector3(-1.62f + i * .27f, 2.66f, -.6f), at + new Vector3(-1.62f + i * .27f, 2.13f, 1.85f), .262f, .022f, Vector3.UnitX, new Vector3(.8f + .4f * Dice(i + 860)), .003f);
        snow.At = Matrix4x4.CreateTranslation(at + new Vector3(0, 2.40f, .62f)); snow.Load(-1.80f, 1.70f, -1.22f, 1.32f, (_, z) => .02f - .216f * z, .34f, 995); snow.At = Matrix4x4.Identity; Snow.Icicles(fine, at + new Vector3(-1.6f, 2.12f, 1.86f), at + new Vector3(1.6f, 2.12f, 1.86f), .45f, 77);
        // The stove, built of clay and river stones, black over its mouth.
        m.Sheet(Looks.Sooty, (u, v) => { float x = (u - .5f) * 1.7f, y = v * 1.15f, open = Smooth(.27f, .21f, Sqrt(x * x + Pow(Max(0, y - .30f), 2))); return at + new Vector3(x, y, .52f - .10f * v + .02f * Maker.Wave(x * 4, y * 4, 977) - .45f * open); }, 60, 40, Vector3.UnitZ, (u, v) => new(u * 1.7f, v * 1.15f), (u, v) => { float x = (u - .5f) * 1.7f, y = v * 1.15f - .3f, soot = Exp(-(x * x) * 7 - Pow(Max(0, y - .2f), 2) * 1.6f); return new(new Vector3(1.05f, .95f, .88f) * (1 - .86f * soot), 1); });
        for (int i = 0; i < 11; i++) { float a = i / 10f * PI; m.Stone(Looks.Field, at + new Vector3(-.33f * Cos(a), .30f + .33f * Sin(a), .55f), new Vector3(.19f, .17f, .20f) * (.85f + .3f * Dice(i + 880)), i, .8f, new(.30f, .27f, .25f), 14); } m.Sheet(Looks.Sooty, (u, v) => at + new Vector3((u - .5f) * 1.7f, 1.15f, .42f - v * .85f), 8, 4, Vector3.UnitY, (u, v) => new(u * 1.7f, v)); foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Sooty, (u, v) => at + new Vector3(s * .85f, v * 1.15f, .50f - u * .95f - .10f * v), 6, 6, new(s, 0, 0), (u, v) => new(u, v), (_, _) => new(.6f, .55f, .5f, 1));
        for (int i = 0; i < 7; i++) fine.Log(Looks.Coal, at + new Vector3(-.20f + .065f * i, .10f + .05f * (i % 3), .18f), at + new Vector3(-.12f + .04f * i, .12f + .04f * (i % 2), .58f), .032f, .026f, default, new(.5f), .15f, 8); fine.Sheet(Looks.Ember, (u, v) => at + new Vector3((u - .5f) * .42f, .08f + .05f * Maker.Wave(u * 6, v * 6, 978), .50f - v * .40f), 14, 12, Vector3.UnitY, (u, v) => new(u, v));
        // Wood that somebody splits every day, some of it under the roof and some of it snowed in.
        Put(m, at + new Vector3(1.02f, .02f, .75f), .05f, q => Firewood(q, 1.05f, 1.45f, .42f)); Put(m, P(1.05f, -16.6f, .06f), -.12f, q => Firewood(q, 1.35f, .95f, .44f)); snow.At = Matrix4x4.CreateRotationY(-.12f) * Matrix4x4.CreateTranslation(P(1.05f, -16.6f, 1.0f)); snow.Load(-.06f, 1.42f, -.27f, .27f, (_, _) => 0, .24f, 997, null, .22f); snow.At = Matrix4x4.Identity;
        Put(m, P(-3.0f, -16.55f, .08f), 0, q => { q.Log(Looks.Cedar, new(0, -.1f, 0), new(0, .42f, 0), .24f, .22f, default, new(.8f), .06f, 20); q.Log(Looks.Hinoki, new(.02f, .41f, .02f), new(.38f, .86f, .12f), .018f, .016f, default, new(.9f, .8f, .7f), .03f, 8); q.Box(Looks.Steel, new(.045f, .17f, .12f), new Vector3(0, .44f, 0), null, .008f, .3f); });
    }
    public static Vector3 Fire => On(Stove.X, Stove.Y + .32f, .16f);

    /// <summary>Feet without shoes. They come from the gate over the untouched snow to the flat stone at the water, and none go back.</summary>
    public static void Prints(Snow snow)
    {
        Vector2 a = new(-12.6f, -2.9f), b = new(-11.35f, -7.0f); Vector2 way = Vector2.Normalize(b - a), side = new(-way.Y, way.X); int many = (int)(Vector2.Distance(a, b) / .33f);
        for (int i = 0; i <= many; i++)
        {
            int s = i % 2 * 2 - 1; var foot = Vector2.Lerp(a, b, i / (float)many) + side * (s * .075f); void Blot(Vector2 at, float wide, float l) { snow.Sheet(12, 4, (u, v) => { float t = u * Tau; var q = at + (side * (Cos(t) * wide) + way * (Sin(t) * l)) * v; return P(q, Lies(q.X, q.Y).High + .019f - .016f * (1 - v * v)); }, (_, v) => new(0, .25f, 1 - .55f * v * v, .55f + .45f * v)); }
            Blot(foot + way * .055f, .044f, .062f); Blot(foot - way * .070f, .032f, .042f); Blot(foot - way * .005f + side * (s * .014f), .021f, .06f); for (int k = 0; k < 5; k++) Blot(foot + way * (.132f - .010f * k) + side * (-s * (.030f - .0165f * k)), .0125f - .0015f * k, .015f - .0015f * k);
        }
    }

    public static void Solids(Plan plan)
    {
        for (int i = 0; i < 22; i++) { var p = Rim(i * Tau / 22, .30f); plan.Post(On(p.X, p.Y), .42f, .5f); } plan.Post(On(Lantern.X, Lantern.Y), .42f, 2.2f); Vector4 none = new(1, 1, 1, 0);
        void Wall(Vector2 a, Vector2 b, float high, float thick) { var mid = (a + b) / 2; plan.Box(On(mid.X, mid.Y), new(Vector2.Distance(a, b), high, thick), Atan2(-(b - a).Y, (b - a).X), none); }
        Wall(new(-20.4f, -3.4f), new(-20.4f, -18.6f), 2, .2f); Wall(new(-20.4f, -18.6f), new(-14.2f, -20.6f), 2, .2f); Wall(new(-20.4f, -3.4f), new(-11.2f, -1.9f), 2, .2f); Wall(new(-11.2f, -1.9f), new(-3.6f, -1.1f), 2, .2f); Wall(new(2.6f, -14.6f), new(2.6f, -8.2f), 2, .2f); Wall(RailA, RailB, 1.6f, .3f);
        plan.Box(On(Stove.X, Stove.Y), new(1.8f, 1.3f, 1.0f), 0, none); plan.Box(On(Stove.X + 1.55f, Stove.Y + .75f), new(1.1f, 1.5f, .5f), 0, none); foreach (int s in (int[])[-1, 1]) plan.Box(On(Stove.X + s * 1.35f, Stove.Y + 1.45f), new(.18f, 2.2f, .18f), 0, none); plan.Box(On(-3.1f, -1.0f), new(.25f, 2.8f, .25f), 0, none); plan.Box(On(-.3f, -1.9f), new(.25f, 2.8f, .25f), 0, none); plan.Box(On(-9.0f, -13.55f), new(1.1f, .6f, .35f), 0, none);
    }
}
