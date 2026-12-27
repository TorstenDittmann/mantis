using System.Numerics;
using Mantis.Core;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Tale;

/// <summary>
/// Behind the rice fields, where nobody from the town goes, somebody tends a bed of cucumbers. The earth is raked, the canes are tied, and at its edge lies a row of
/// small round stones, one for each summer. The way there goes over a dike on which the water stands.
/// </summary>
internal static class Bed
{
    // In the middle of the lowest fields is a piece of land on which nobody has ever planted rice.
    public static readonly Lazy<Vector3> At = new(() => Spot(X, Z)); private const float X = -385.2f, Z = -400.4f;
    /// <summary>How far from the trodden ground around it. Somebody keeps that free of ferns.</summary>
    public static float Outside(float x, float z) => Sqrt((x - X - .9f) * (x - X - .9f) + (z - Z) * (z - Z)) - 2.9f;
    // Its long side, with the stones, turned to whoever comes.
    private const float Turn = -1.45f;
    private static Vector3 Spot(float x, float z) => Ground.On(new(x, 0, z));
    /// <summary>The way to it, from the road: along the tops of the dikes, wherever there are any.</summary>
    public static readonly Lazy<Vector3[]> Way = new(() =>
    {
        const int wide = 104, deep = 76; const float x0 = -404, z0 = -426; var from = Yokai.Walker.At(104); var to = Spot(-384.8f, -402.6f); int Cell(Vector3 p) => (int)(p.X - x0 + .5f) + wide * (int)(p.Z - z0 + .5f); Vector2 Of(int c) => new(x0 + c % wide, z0 + c / wide);
        var cost = new float[wide * deep]; for (int c = 0; c < cost.Length; c++) { var p = Of(c); cost[c] = Fields.In(p.X, p.Y) > .3f ? 5 : Fields.Edge(p.X, p.Y) > .55f ? 1 : 2.2f; }
        var best = new float[cost.Length]; Array.Fill(best, 1e9f); var back = new int[cost.Length]; var open = new PriorityQueue<int, float>(); int start = Cell(to), end = Cell(from); best[start] = 0; open.Enqueue(start, 0);
        while (open.TryDequeue(out int c, out float so) && c != end) { if (so > best[c]) continue; for (int k = 0; k < 9; k++) { int dx = k % 3 - 1, dz = k / 3 - 1, x = c % wide + dx, z = c / wide + dz; if (k == 4 || x < 0 || z < 0 || x >= wide || z >= deep) continue; int n = x + z * wide; float g = best[c] + cost[n] * (dx != 0 && dz != 0 ? 1.4142f : 1); if (g < best[n]) { best[n] = g; back[n] = c; open.Enqueue(n, g); } } }
        var way = new List<Vector2> { Of(end) }; for (int c = end; c != start;) way.Add(Of(c = back[c])); var all = new List<Vector3> { from }; for (int i = 3; i < way.Count - 2; i += 3) { var p = (way[i - 1] + way[i] + way[i + 1]) / 3; all.Add(Spot(p.X, p.Y)); } all.Add(to); return [.. all];
    });

    private static readonly Look Earth = new("loam", new Wear(.5f, 0) { Tint = new(.50f, .40f, .32f, 1) }, 1, true);
    private static float G(float x, float z) { var a = At.Value; return Ground.Height(a.X + x * Cos(Turn) + z * Sin(Turn), a.Z - x * Sin(Turn) + z * Cos(Turn)) - a.Y; }

    private static readonly House Plot = new("kappa-bed", (m, fine, _) =>
    {
        // Raked earth, a hand higher than the meadow, with the furrows along it.
        Vector3 Soil(float u, float v)
        {
            float x = (u - .5f) * 3.3f, z = (v - .5f) * 1.5f, edge = Min((1.65f - Abs(x)) * .8f, .75f - Abs(z)) + .05f * (Maker.Wave(x * 5, z * 5, 740) - .5f), rim = Easing.Smooth(Math.Clamp(edge / .17f, 0, 1));
            return new(x, G(x, z) - .035f + .125f * rim + rim * (.036f * Sin(z * 25 + .5f * Sin(x * 2.3f)) + .028f * (Maker.Wave(x * 5, z * 9, 741) - .4f)), z);
        }
        m.Sheet(Earth, Soil, 26, 30, Vector3.UnitY, (u, v) => new(u * 3.3f, v * 1.5f), (u, v) => new(Vector3.One * (.80f + .34f * Sin((v - .5f) * 1.5f * 25 + .5f * Sin((u - .5f) * 3.3f * 2.3f))), 1));
        for (int i = 0; i < 24; i++) { var p = Soil(.03f + .94f * Maker.Dice(i, 757), .05f + .90f * Maker.Dice(i, 758)); float size = .036f + .055f * Pow(Maker.Dice(i, 759), 3); m.Stone(Earth, p + new Vector3(0, size * .2f, 0), new(size * 1.3f, size, size), i, .8f, Vector3.One * (.6f + .4f * Maker.Dice(i, 760)), 5); }
        // Six pairs of canes lean against each other, and a seventh lies across.
        float[] at = [-1.25f, -.76f, -.26f, .24f, .75f, 1.24f]; foreach (float x in at) { int k = (int)(x * 10); foreach (int s in (int[])[-1, 1]) fine.Tube(Looks.Bamboo, [new(x + .03f * Maker.Dice(k, 743), G(x, s * .42f) - .1f, s * .42f), new(x, 1.0f + G(x, 0), -s * .055f)], t => .0190f - .005f * t, null, 6, null, 0, true); fine.Lash(Looks.Straw, new(x, .925f + G(x, 0), 0), Vector3.UnitX, .034f, .011f, 2, false); }
        fine.Tube(Looks.Bamboo, [new(-1.42f, .955f + G(-1.4f, 0), 0), new(0, .945f + G(0, 0), 0), new(1.44f, .95f + G(1.4f, 0), 0)], _ => .018f, null, 6, null, 0, true);
        // The vines are at the end of their year: yellow at the edge, and still a few fruits.
        for (int i = 0; i < 12; i++)
        {
            int s = i % 2 * 2 - 1; float x0 = at[i / 2] + .05f; var path = new Vector3[7]; for (int k = 0; k < 7; k++) { float t = k / 6f; path[k] = new(x0 + .07f * Sin(t * 9 + i) + .10f * t * (Maker.Dice(i, 744) - .5f), G(x0, s * .4f) + .06f + .90f * t, s * (.40f - .40f * t) + .035f * s + .02f * Sin(t * 14 + i)); }
            fine.Tube(Looks.Leafy, path, t => .0095f - .0050f * t, new(1.3f, 1.2f, .7f), 4);
            for (int k = 1; k < 7; k++) for (int side = 0; side < 2; side++)
            {
                int seed = i * 40 + k * 2 + side; if (Maker.Dice(seed, 745) < .22f) continue; float size = .070f + .070f * Pow(Maker.Dice(seed, 746), 2), turn = Maker.Dice(seed, 747) * Tau, old = Maker.Dice(seed, 748); var from = path[k]; var out_ = Vector3.Normalize(new(Sin(turn) * .8f, .15f, s * (.7f + .5f * Maker.Dice(seed, 749)))); var tip = from + out_ * .055f; fine.Stalk(Looks.Leafy, from, tip, .0050f, new(1.2f, 1.2f, .7f)); var right = Vector3.Normalize(Vector3.Cross(out_, Vector3.UnitY)); var down = Vector3.Normalize(out_ * .45f - Vector3.UnitY * .8f);
                fine.Sheet(Looks.Leafy, (u, v) => { float a = u * Tau, r = size * v * (.80f + .20f * Cos(a * 5)) * (1 - .35f * Pow(.5f + .5f * Cos(a), 12)); return tip + down * (-Cos(a) * r + size * .55f) + right * Sin(a) * r + Vector3.Cross(right, down) * (.16f * size * Cos(a * 5) * v * v + .22f * size * v * v); }, 10, 2, out_, (u, v) => new(v * .1f, u * .1f), (u, v) => new(Vector3.Lerp(new(1.5f, 1.9f, .8f), new(4.6f, 3.3f, .7f), Math.Clamp(old * 1.5f - .6f + .5f * v * old, 0, 1)) * (.7f + .4f * v), 1));
            }
        }
        for (int i = 0; i < 5; i++) { int k = i; float x = -1.0f + i * .47f; var was = fine.At; fine.At = Matrix4x4.CreateRotationX(PI / 2 + .08f * (i % 3 - 1)) * Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(x, .55f - .10f * (i % 2) + G(x, 0), (i % 2 * 2 - 1) * .17f) * was; Cucumber.Grow(fine, .15f + .03f * (k % 3), k + 11); fine.At = was; }
        // Nine stones from the pond. Eight have moss on them, and the ninth was laid down this autumn.
        for (int i = 0; i < 9; i++) { float x = -1.18f + i * .285f + .02f * Maker.Dice(i, 751), z = -1.02f + .05f * Sin(i * 1.1f); m.Stone(i == 8 ? Looks.Pebble : Looks.Field, new(x, G(x, z) + .028f, z), new(.115f + .02f * Maker.Dice(i, 752), .072f, .098f), i * .7f, .12f, i == 8 ? new(.95f, .95f, .92f) : new(.46f, .50f + .02f * i, .42f)); }
        // Half a gourd to water with, and small wet feet between the bed and the grass.
        fine.Turned(Looks.Rubbed, new(1.72f, G(1.72f, -.72f) + .012f, -.72f), [new(0, 0), new(.035f, .004f), new(.058f, .028f), new(.062f, .052f), new(.058f, .052f), new(.052f, .030f), new(.030f, .010f), new(0, .008f)], null, 11); fine.Tube(Looks.Bamboo, [new(1.77f, G(1.77f, -.72f) + .055f, -.74f), new(1.99f, G(1.99f, -.8f) + .10f, -.83f)], _ => .007f, null, 8, null, 0, true);
        for (int i = 0; i < 7; i++) { float t = i * .23f; var p = new Vector2(-1.3f + t * 1.5f, -.78f + .04f * (i % 2 * 2 - 1)); Print(m, p, new(1, .08f)); }
    }, 3) { Plain = 12 };
    internal static House[] Shown => [Plot];
    private static void Print(Maker m, Vector2 p, Vector2 way)
    {
        way = Vector2.Normalize(way); var side = new Vector2(-way.Y, way.X); void Blot(Vector2 at, float wide, float l) => m.Sheet(Looks.Water, (u, v) => { float a = u * Tau; var q = at + (side * (Cos(a) * wide) + way * (Sin(a) * l)) * v; return new(q.X, G(q.X, q.Y) + .012f - .004f * v, q.Y); }, 9, 1, Vector3.UnitY, (_, _) => default, (_, _) => Vector4.One);
        Blot(p, .030f, .052f); for (int k = 0; k < 4; k++) Blot(p + way * (.070f + .012f * Sin(k * 1.05f)) + side * ((k - 1.5f) * .021f), .0085f, .017f);
    }

    public static void Draw(Canvas canvas)
    {
        var at = At.Value; if (Vector3.Distance(canvas.Eye, at) > 110) return; if (canvas.Sees(at, 3, 90)) Plot.Draw(canvas, Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(at));
    }
}
