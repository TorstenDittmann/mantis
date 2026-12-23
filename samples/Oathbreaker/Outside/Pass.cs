using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The road up the gorge, its cliffs, and the rock that carries the castle.</summary>
internal static class Pass
{
    public const float RoadEast = RoadHalf + 1, CliffEnd = 84, CliffStart = 196;

    /// <summary>Height of the road without its ruts.</summary>
    public static float Road(float z) => z >= RoadFoot ? RoadLow : z <= RoadTop ? RoadHigh : RoadHigh + (RoadLow - RoadHigh) * (z - RoadTop) / (RoadFoot - RoadTop);

    // ---------------------------------------------------------------- the cliff on the left

    private static float Crest(float z) => 9 + 15 * Relief.Smooth(100, 168, z) + 5 * Relief.Noise(new(z * .09f, 1, 0), 4) + 2 * Relief.Noise(new(z * .31f, 5, 0), 4);
    // The wall by the road, seen from it: u runs up the road, v up the wall. It leans back above a man's height and pulls away behind two bays.
    private static Vector3 Cliff(float u, float v)
    {
        float z = CliffStart + (CliffEnd - 3 - CliffStart) * u, foot = Road(z) - 1.4f, tall = Crest(z) - foot, y = foot + tall * v, up = y - Road(z);
        // It is laid down in beds that end in ledges, and snow lies on those.
        const float thick = 2.9f; float shift = 1.2f * Relief.Noise(new(z * .05f, 9, 0), 4) + .45f * Relief.Noise(new(z * .23f, 11, 0), 4), bed = up / thick + shift, whole = Floor(bed), lean = float.Lerp(up, thick * (whole + Relief.Smooth(.60f, 1, bed - whole) - shift), .85f);
        float bay = 1.5f * Exp(-Pow((z - 139) / 5, 2)) + 1.1f * Exp(-Pow((z - 108) / 4, 2)), back = .10f * Max(0, lean) + 4.2f * Relief.Smooth(3, 15, lean) + 9 * Pow(v, 6);
        // Round the last corner toward the gorge.
        float corner = 9 * Pow(Relief.Smooth(CliffEnd + 9, CliffEnd - 3, z), 2.4f);
        return new(-RoadHalf - .75f - bay - back - corner, y, z);
    }
    /// <summary>A point high on the cliff, for what grows there.</summary>
    public static Vector3 CrestAt(float z, float v) => Crag.Break(Cliff, CliffDepth, CliffBlocks, CliffSeed, false, Math.Clamp((CliffStart - z) / (CliffStart - CliffEnd + 3), 0, 1), v).At;
    private static float CliffDepth(float u, float v) => 1.5f + 3.4f * Relief.Smooth(.18f, .55f, v);
    private const float CliffBlocks = 5.2f; private const int CliffSeed = 31;

    /// <summary>How far the cliff stands into the road at a man's height, for every metre of it from the top of the road down.</summary>
    public static float[] Face()
    {
        if (_face != null) return _face;
        var face = new float[(int)(RoadStart - CliffEnd)]; Array.Fill(face, -9f); const int across = 460;
        Parallel.For(0, across + 1, () => { var a = new float[face.Length]; Array.Fill(a, -9f); return a; }, (i, _, mine) =>
        {
            float u = i / (float)across;
            for (int j = 0; j < 12; j++)
            {
                float z = CliffStart + (CliffEnd - 3 - CliffStart) * u, foot = Road(z) - 1.4f, v = (Road(z) + .15f + .16f * j - foot) / (Crest(z) - foot); var (at, _, _) = Crag.Break(Cliff, CliffDepth, CliffBlocks, CliffSeed, false, u, v);
                int k = (int)Floor(at.Z - CliffEnd); if (k >= 0 && k < mine.Length) mine[k] = Max(mine[k], at.X);
            }
            return mine;
        }, mine => { lock (face) for (int k = 0; k < face.Length; k++) face[k] = Max(face[k], mine[k]); });
        return _face = face;
    }
    private static float[]? _face;

    /// <summary>Places on top of the pillars in the gorge, where a few firs hold on.</summary>
    public static readonly List<Vector3> Tops = [];

    public static void Rocks(ResidentScene land)
    {
        var parts = new Action<Shape>[]
        {
            s => Crag.Sheet(s, 380, 96, Cliff, CliffDepth, CliffBlocks, CliffSeed),
            // Behind the crest the mountain goes on, and it turns the corner above the gorge.
            s => Crag.Sheet(s, 90, 40, (u, v) => { float a = u * 1.0f; return Vector3.Lerp(new(-10 - 46 * a, -125, CliffEnd - 4 + 3 * Sin(a * 9)), new(-13 - 46 * a, 8 + 26 * a, CliffEnd + 9 + 12 * a), Pow(v, .92f)); }, (_, _) => 6, 11, 41),
            s => Crag.Sheet(s, 110, 40, (u, v) => { float z = CliffStart + 20 + (CliffEnd - 2 - CliffStart - 20) * u; return new(-13 - 70 * v, Crest(Math.Clamp(z, 84, 196)) - 3 + 62 * v * (.6f + .4f * Sin(z * .05f)), z); }, (_, _) => 8, 13, 43),
            // Under the road's edge the rock drops into the gorge.
            s => Crag.Sheet(s, 200, 80, (u, v) => { float z = CliffStart + (CliffEnd - 4 - CliffStart) * u, top = Road(z) - .16f, y = top - 118 * Pow(1 - v, 1.5f), down = top - y; return new(RoadEast - .8f + 1.35f * Relief.Smooth(0, .5f, down) + .30f * down + 1.3f * Relief.Smooth(.4f, 5, down) - 8 * Pow(Relief.Smooth(CliffEnd + 6, CliffEnd - 4, z), 2), y, z); }, (_, v) => .12f + 7.8f * Relief.Smooth(.985f, .82f, v), 9, 47),
            s => Crag.Sheet(s, 40, 60, (u, v) => { float x = -13 + 18 * u, top = RoadHigh - .6f, y = top - 118 * Pow(1 - v, 1.5f), down = top - y; return new(x, y, CliffEnd + .5f - .12f * down - 1.2f * Relief.Smooth(0, 4, down)); }, (_, v) => .4f + 6 * Relief.Smooth(1, .8f, v), 8, 53),
            // The way back is buried.
            s => { var dice = new Dice(71); for (int k = 0; k < 26; k++) { float size = dice.Range(1.2f, 4.6f); Crag.Boulder(s, new(dice.Range(-5, 7), RoadLow + dice.Range(-.6f, 2.6f), dice.Range(170.6f, 180)), new Vector3(size, size * dice.Range(.6f, .95f), size * dice.Range(.7f, 1.1f)), 500 + k, 0); } },
            Mount, Stakes.Rock,
        };
        var built = parts.AsParallel().AsOrdered().Select(p => { var s = new Shape(); p(s); return s; }).ToArray();
        // The cliff beside the road throws its shadow where one walks. The rock that drops into the gorge has nothing below it to darken.
        for (int k = 0; k < built.Length; k++) land.Add(new Batch(built[k].Finish(StoneLook.Rock), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = k is 0 or 1 or 2 or 5 ? RenderPass.Both : RenderPass.Color });
        // Needles that stand in the mist give the gorge its depth.
        var far = new Shape(); var chance = new Dice(19);
        (float X, float Z, float Top, float Wide)[] needles = [(46, 96, -34, 13), (70, 52, -22, 15), (58, 8, -46, 12), (104, 20, -8, 20), (132, 96, 8, 26), (-58, 34, -14, 17), (-84, -22, 6, 24), (-52, -64, -30, 14), (180, -40, 22, 34), (-120, 60, 24, 34), (30, 128, -48, 9), (150, 170, 16, 36)];
        Tops.Clear(); foreach (var (x, z, top, wide) in needles)
        {
            float away = Vector2.Distance(new(x, z), new(0, Math.Clamp(z, 0, 170))); var places = Crag.Spire(far, new(x, -125, z), new(x + chance.Swing(5), top, z + chance.Swing(5)), wide, (int)(x * 7 + z), Math.Clamp(away * .019f, 1.1f, 4)); if (away < 135) Tops.AddRange(places);
        }
        land.Add(new Batch(far.Finish(StoneLook.Rock.With("span", new Vector4(17, 4.6f, 1, 0))), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
    }

    // The rock under the castle: a table with sheer sides that follows the walls.
    private static readonly Vector2[] Outline = [new(-26.2f, 36), new(-15, 36), new(-14.4f, 43.4f), new(-8.6f, 44.4f), new(-7.4f, 51.2f), new(7.4f, 51.2f), new(8.6f, 44.4f), new(14.4f, 43.4f), new(15, 36), new(26.2f, 36), new(26.4f, 8), new(26, -18), new(25, -44), new(20, -54), new(19, -78), new(18, -104), new(0, -106), new(-18, -104), new(-19, -76), new(-18, -48), new(-17.5f, -26), new(-30.6f, -22), new(-30.6f, -10.5f), new(-26.4f, -8)];
    private static void Mount(Shape shape)
    {
        var run = new float[Outline.Length + 1]; for (int i = 0; i < Outline.Length; i++) run[i + 1] = run[i] + Vector2.Distance(Outline[i], Outline[(i + 1) % Outline.Length]); float all = run[^1], front = run[9];
        // The outline in steps of a hand's breadth, because every point of the rock asks for it many times.
        var ring = new Vector2[(int)(all / .12f)]; for (int k = 0, i = 0; k < ring.Length; k++) { float t = k * all / ring.Length; while (run[i + 1] < t) i++; ring[k] = Vector2.Lerp(Outline[i], Outline[(i + 1) % Outline.Length], (t - run[i]) / (run[i + 1] - run[i])); }
        Vector2 On(float t) { t = (t / all % 1 + 1) % 1 * ring.Length; int k = (int)t; return Vector2.Lerp(ring[k % ring.Length], ring[(k + 1) % ring.Length], t - k); }
        // Deeper down the outline grows round. Pushed outward as it is, the rock would fold over itself in the corners beside the bridge.
        Vector2 Round(float t, float reach) { if (reach < .05f) return On(t); var sum = Vector2.Zero; float weight = 0; for (int k = -4; k <= 4; k++) { float w = 1 - k * k / 25f; sum += w * On(t + k * reach / 4); weight += w; } return sum / weight; }
        (Vector2 At, Vector2 Out) Rim(float t, float down)
        {
            float reach = 9 * Relief.Smooth(.3f, 7, down); var d = Vector2.Normalize(Round(t + 2.6f, reach) - Round(t - 2.6f, reach)); return (Round(t, reach), new(-d.Y, d.X));
        }
        static float Top(Vector2 p) => p.Y > 37 && Abs(p.X) < 14 ? float.Lerp(-1.2f, -5.2f, Relief.Smooth(42, 50, p.Y)) : p.Y < -40 ? -1.5f : -2.2f;
        // Half of all cells go to the front, where the player walks past.
        Crag.Sheet(shape, 480, 92, (u, v) =>
        {
            float down = 122 * Pow(1 - v, 1.45f), t = u < .5f ? u * 2 * front : front + (u * 2 - 1) * (all - front); var (at, o) = Rim(t, down); float top = Top(On(t)), spread = .16f * down + 1.8f * Relief.Smooth(0, 3, down) + 3 * Relief.Noise(new(at.X * .07f, down * .04f, at.Y * .07f), 3) * Relief.Smooth(2, 12, down) - 1.6f * Relief.Smooth(1.2f, 0, down);
            return new(at.X + o.X * spread, top - down, at.Y + o.Y * spread);
        }, (u, v) => .5f + (u is > .06f and < .44f ? 4.5f : 7) * Relief.Smooth(1, .8f, v), 7, 61, closed: true);
    }

    // ---------------------------------------------------------------- snow on the road

    /// <summary>The middle of the way that feet have trodden, from the foot of the road to the chapel's door.</summary>
    public static float Track(float z) => float.Lerp(.8f * Sin(z * .2f) * Relief.Smooth(38, 28, z), -.5f + .7f * Sin(z * .06f) * Relief.Smooth(168, 150, z), Relief.Smooth(86, 104, z));
    /// <summary>Place beside and along that way, for the prints in the snow.</summary>
    public static Vector2 Trail(float x, float z) => new(x - Track(z), 200 - z);

    /// <summary>The snow on the road, at most four centimetres from the plain slope where anyone walks.</summary>
    public static Vector3 Snow(float x, float z)
    {
        float track = Track(z), rut = Exp(-Pow((x - track - .72f) / .17f, 2)) + Exp(-Pow((x - track + .72f) / .17f, 2)), lumps = Relief.Cloud(new(x * 1.4f, 0, z * 1.4f), 3, 2);
        float bank = 1.1f * Pow(Relief.Smooth(-2.7f, -5.4f, x), 1.5f) + .30f * Relief.Smooth(3.4f, 4.3f, x) * (1 + Relief.Noise(new(0, 3, z * .5f), 5));
        return new(x, Road(z) + .02f - .055f * rut * (.6f + .4f * lumps) + .016f * lumps + bank, z);
    }

    public static void Ground(Shape shape)
    {
        const float west = -7.2f, east = RoadEast + .35f, step = .24f; int nx = (int)((east - west) / step), nz = (int)((CliffStart - CliffEnd) / step); int first = shape.Vertices.Count, firstIndex = shape.Indices.Count; var made = new Vertex[(nx + 1) * (nz + 1)];
        Parallel.For(0, nz + 1, j =>
        {
            for (int i = 0; i <= nx; i++)
            {
                float x = west + (east - west) * i / nx, z = CliffEnd - .2f + (CliffStart - CliffEnd) * (1 - j / (float)nz); var p = Snow(x, z); if (i == nx) p.Y -= .5f; if (j == nz) p.Y -= .5f;
                float track = Track(z), trodden = Exp(-Pow((x - track) / 1.35f, 2)), deep = .92f - .50f * trodden * (.75f + .5f * Relief.Cloud(new(x * .5f, 2, z * .5f), 2, 8)) + .10f * Relief.Smooth(-2.5f, -4, x);
                made[j * (nx + 1) + i] = new(p, Vector3.UnitY, new(.55f + .45f * Relief.Smooth(-4.6f, -1.5f, x), Math.Clamp(deep, 0, 1), 0, 1), Trail(x, z));
            }
        });
        shape.Vertices.AddRange(made); for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { uint a = (uint)(first + j * (nx + 1) + i); shape.Quad(a, a + 1, a + 2 + (uint)nx, a + 1 + (uint)nx); }
        shape.Soften(first, firstIndex);
    }
}
