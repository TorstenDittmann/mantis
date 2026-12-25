using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The bare rock of the walls around the pass as a picture: buttresses of broken slate in beds, with ledges that hold snow. They stand in the steep slopes of
/// <see cref="Mountains"/>, where a net of heights alone is a smooth slab. They have no solids and keep out of the way of the plane.
/// </summary>
/// <param name="origin">The point of the range that is the origin of the chapter.</param>
internal sealed class Crags(Vector3 origin = default) : Place
{
    private const int Shapes = 14; private static readonly float[] Error = [0, .0011f, .007f, .016f];
    // Smaller than this share of a pixel for its size nobody finds a piece in the slope any more. It is twenty-four pixels high then.
    private const float Lost = .042f;
    private ResidentScene? _rocks;

    /// <summary>One buttress, one metre high and about as wide, with its foot at -.5. The front looks along +Z. Level 0 has every bed, 2 only the outline and 3 the least of it.</summary>
    internal static (Vertex[] Vertices, uint[] Order) Rock(int shape, int level)
    {
        float H(int a, int b) => Masonry.Hash(shape * 131 + a, b, 2600); var vertices = new List<Vertex>(); var order = new List<uint>(); int sides = 7 + (int)(H(0, 1) * 4), beds = 13 + (int)(H(0, 2) * 7);
        // The outline has sharp corners, and each bed breaks back from it by its own amount.
        var corner = new float[sides]; for (int s = 0; s < sides; s++) corner[s] = (s + .75f * (H(s, 3) - .5f)) / sides * MathF.Tau; float lean = .10f + .22f * H(0, 4), back = 0; var tops = new List<float> { -.5f }; for (int k = 0; k < beds; k++) tops.Add(tops[^1] + .35f + H(k, 5) * H(k, 5) * 2); float full = tops[^1] + .5f; for (int k = 0; k <= beds; k++) tops[k] = (tops[k] + .5f) / full - .5f;
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float open) { var n = Vector3.Cross(b - a, d - a); if (n.LengthSquared() < 1e-12f) n = Vector3.Cross(c - b, a - b); if (n.LengthSquared() < 1e-12f) return; n = Vector3.Normalize(n); uint at = (uint)vertices.Count; foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c, d]) vertices.Add(new(p, n, new(0, 0, 0, open), new(open, n.Y > .5f ? .6f : 0))); order.AddRange([at, at + 1, at + 2, at, at + 2, at + 3]); }
        Vector3[] Ring(int k, float y, float extra) { var ring = new Vector3[sides]; for (int s = 0; s < sides; s++) { float r = .50f + .16f * (H(s, 7) - .5f) - lean * (y + .5f) - back - extra + .10f * (H(s + k * 40, 8) - .5f) * (level >= 2 ? 0 : 1); r *= y > .25f ? 1 - 1.1f * (y - .25f) * H(s, 9) : 1; ring[s] = new(MathF.Sin(corner[s]) * r, y + (H(s, 10) - .5f) * .05f, MathF.Cos(corner[s]) * r); } return ring; }
        int step = level switch { 3 => 9, 2 => 4, _ => 1 }; Vector3[]? below = null;
        for (int k = 0; k < beds; k += step)
        {
            int end = Math.Min(beds, k + step); if (k > 0 && H(k, 11) < .30f) back += .05f * H(k, 12); var foot = Ring(k, tops[k], 0); var head = Ring(k, tops[end], .012f); bool last = end == beds;
            for (int s = 0; s < sides; s++)
            {
                int t = (s + 1) % sides; if (below != null && level < 3) Quad(below[s], below[t], foot[t], foot[s], .72f);
                // Close by a bed splits along upright cracks into blocks that stand out by a hand or an arm.
                int parts = level == 0 ? 2 + (int)(H(s + k * 40, 13) * 4) : 1; var way = Vector3.Normalize(new Vector3(foot[s].X + foot[t].X, 0, foot[s].Z + foot[t].Z)); float Cut(int q) => q == 0 ? 0 : q == parts ? 1 : (q + .5f * (H(s * 9 + q, k + 700) - .5f)) / parts;
                for (int q = 0; q < parts; q++)
                {
                    float a = Cut(q), b = Cut(q + 1); var push = parts == 1 ? default : way * .022f * (H(s * 9 + q, k + 900) - .3f); Vector3 A = Vector3.Lerp(foot[s], foot[t], a) + push, B = Vector3.Lerp(foot[s], foot[t], b) + push, C = Vector3.Lerp(head[s], head[t], b) + push * .8f, D = Vector3.Lerp(head[s], head[t], a) + push * .8f; Quad(A, B, C, D, .86f);
                    if (parts > 1) { Vector3 deep = way * .03f; Quad(A - deep, A, D, D - deep, .5f); Quad(B, B - deep, C - deep, C, .5f); Quad(D, C, C - deep, D - deep, .9f); }
                }
            }
            if (last) { var mid = head.Aggregate(Vector3.Zero, (sum, p) => sum + p) / sides; for (int s = 0; s < sides; s++) Quad(head[s], head[(s + 1) % sides], mid, mid, 1); } below = head;
        }
        return ([.. vertices], [.. order]);
    }

    // Where they stand: more of them the steeper the slope is, because a steep slope has more wall for each metre of the map.
    private static IEnumerable<float> Plan(List<(int Shape, Matrix4x4 At)> into)
    {
        const float Step = 64; var rows = new List<(int, Matrix4x4)>[(int)(12500 / Step)];
        foreach (float done in Work.Steps([.. Enumerable.Range(0, rows.Length)], row =>
        {
            var list = new List<(int, Matrix4x4)>(); for (int i = 0; i < 9000 / Step; i++) for (int n = 0; n < 8; n++)
            {
                float H(int k) => Masonry.Hash(i * 9 + n, row, 2700 + k); float x = -2200 + (i + H(0)) * Step, z = -26000 + (row + H(1)) * Step, y = Range.Height(x, z), gx = (Range.Height(x + 12, z) - Range.Height(x - 12, z)) / 24, gz = (Range.Height(x, z + 12) - Range.Height(x, z - 12)) / 24, steep = MathF.Sqrt(gx * gx + gz * gz);
                if (H(2) * 8 > (steep - .75f) * 2.2f || y < Range.Plateau + 60 || Cliffs.Holds(x, y, z) || Ascent.Keeps(x - Range.Gap.X, y - Range.Gap.Y, z - Range.Gap.Z)) continue; float high = 45 + 130 * H(3) * H(3) + 40 * MathF.Min(2, steep - .7f), wide = high * (.55f + .55f * H(4)); if (MathF.Abs(x - Range.Gap.X) < 440 + wide * .3f && z > -22600 && z < -19000) continue;
                var down = Vector3.Normalize(new Vector3(-gx, 0, -gz)); var at = new Vector3(x, y, z) - down * wide * (.40f - .12f * H(5) - .30f * Range.Smooth(1.2f, 3, steep)); float turn = MathF.Atan2(down.X, down.Z) + (H(6) - .5f) * .9f;
                list.Add(((int)(H(7) * Shapes), Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateRotationZ((H(8) - .5f) * .16f) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at)));
            }
            return list;
        }, rows)) yield return done;
        into.AddRange(rows.SelectMany(r => r));
    }

    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world) { foreach (float done in Raise()) yield return done; }
    private IEnumerable<float> Raise()
    {
        var plan = new List<(int Shape, Matrix4x4 At)>(); foreach (float done in Plan(plan)) yield return .5f * done; var look = Mountains.Rock(origin); var rocks = new ResidentScene(); if (Environment.GetEnvironmentVariable("MAD_COUNT") != null) Console.Error.WriteLine($"{plan.Count} crags");
        foreach (var group in plan.GroupBy(p => p.Shape).OrderBy(g => g.Key)) { Settle(rocks, look, group.Key, [.. group]); yield return .7f; } _rocks = rocks; yield return 1;
    }
    private void Settle(ResidentScene rocks, ShaderMaterial look, int shape, (int Shape, Matrix4x4 At)[] group)
    {
        Instance[] all = [.. group.Select(p => new Instance(p.At * Matrix4x4.CreateTranslation(-origin), new(5, 0, 0, 1)))]; var box = new BatchBounds(new(-.75f, -.56f, -.75f), new(.75f, .56f, .75f));
        for (int l = 0; l < Error.Length; l++)
        {
            var (vertices, order) = Rock(shape, l); var mesh = new Mesh(vertices, order) { Shading = look }; rocks.Add(new Batch(mesh, all) { Passes = RenderPass.Color, Id = "crags" }, [ResidentRange.Detail(box, Error[l], l + 1 < Error.Length ? Error[l + 1] : Lost, perInstance: true) with { Blend = true }]);
        }
        // The sun sees them in squares of a kilometre and a half, so that each part of its map draws only what falls into it, and without a shader of their own what stands still is drawn once and kept. A range would undo that, because it asks where the eye is.
        var (points, faces) = Rock(shape, 3); var plain = new Mesh(points, faces) { Material = new PbrMaterial(Vector4.One, 0, 1) };
        foreach (var tile in all.GroupBy(a => ((int)MathF.Floor(a.Model.M41 / 1500), (int)MathF.Floor(a.Model.M43 / 1500)))) rocks.Add(new Batch(plain, [.. tile]) { Passes = RenderPass.Shadow, Id = "crag shadow" });
    }
    public override void Draw(Scene scene, World world, in Sight sight) { if (_rocks == null) foreach (float _ in Raise()) ; int first = scene.Batches.Count; _rocks!.AppendTo(scene); Thrift.Keep(scene, first); /* Most of them stand behind a ridge or behind the board of the cockpit. */ scene.HierarchicalDepth = true; }
}
