using System.Numerics;

namespace Mantis.Rendering;

/// <summary>One hair as a line of at least two points from the root to the tip, with its width at the root.</summary>
/// <param name="Points">Places along the hair, root first.</param>
/// <param name="Width">Diameter in world units. The tip narrows to a quarter of it.</param>
public readonly record struct HairStrand(Vector3[] Points, float Width)
{
    /// <summary>Tint at the root, times the material's base color. Darker roots make hair look dense.</summary>
    public Vector3 Root { get; init; } = Vector3.One;
    /// <summary>Tint at the tip, times the material's base color.</summary>
    public Vector3 Tip { get; init; } = Vector3.One;
}

/// <summary>A place where a hair grows, on a triangle of a mesh.</summary>
/// <param name="Random">A repeatable number from 0 up to 1 for this root.</param>
public readonly record struct HairRoot(Vector3 Position, Vector3 Normal, Vector2 UV, float Random);

/// <summary>
/// Builds hair out of thin tubes that the renderer shades as fibers. Every strand is ordinary geometry, so it casts
/// shadows, moves with a skeleton or a vertex function and needs no sorting. See docs/hair-fur-skin.md.
/// </summary>
public static class HairStrands
{
    /// <summary>
    /// Pick places for hairs on a mesh, spread evenly over its area. The same arguments return the same places.
    /// </summary>
    /// <param name="density">Share of the hairs to keep at a vertex, from 0 to 1. Null keeps all.</param>
    public static HairRoot[] Scatter(Mesh mesh, int count, int seed = 1, Func<Vertex, float>? density = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var (vertices, indices) = (mesh.Vertices, mesh.Indices);
        var area = new double[indices.Length / 3];
        double total = 0;
        for (int t = 0; t < area.Length; t++)
        {
            Vertex a = vertices[indices[3 * t]], b = vertices[indices[3 * t + 1]], c = vertices[indices[3 * t + 2]];
            float share = density == null ? 1 : (Share(density(a)) + Share(density(b)) + Share(density(c))) / 3;
            area[t] = total += share * Vector3.Cross(b.Position - a.Position, c.Position - a.Position).Length();
        }
        if (total <= 0) return [];
        var random = new Random(seed);
        var roots = new HairRoot[count];
        for (int i = 0; i < count; i++)
        {
            // One hair in each equal part of the area leaves no bald patches and no clumps.
            int t = Reached(area, (i + random.NextDouble()) / count * total);
            t = Math.Min(t, area.Length - 1);
            float u = MathF.Sqrt(random.NextSingle()), v = random.NextSingle();
            float wa = 1 - u, wb = u * (1 - v), wc = u * v;
            Vertex a = vertices[indices[3 * t]], b = vertices[indices[3 * t + 1]], c = vertices[indices[3 * t + 2]];
            roots[i] = new(wa * a.Position + wb * b.Position + wc * c.Position,
                Vector3.Normalize(wa * a.Normal + wb * b.Normal + wc * c.Normal + new Vector3(0, 1e-9f, 0)),
                wa * a.UV + wb * b.UV + wc * c.UV, random.NextSingle());
        }
        return roots;

        // Array.BinarySearch asks a comparer that a browser interprets.
        static int Reached(double[] sums, double at)
        {
            int low = 0, high = sums.Length - 1;
            while (low <= high)
            {
                int middle = low + (high - low) / 2;
                if (sums[middle] == at) return middle;
                if (sums[middle] < at) low = middle + 1;
                else high = middle - 1;
            }
            return low;
        }

        static float Share(float s) => s is >= 0 and <= 1 ? s : throw new ArgumentOutOfRangeException(nameof(density), "Expected a share from 0 to 1.");
    }

    /// <summary>
    /// Turn strands into one mesh. For a level of detail further away, keep fewer strands and segments: the rest grow
    /// wider, so that the hair covers as much of the view as before.
    /// </summary>
    /// <param name="material">Shades the hair. Its <see cref="PbrMaterial.Hair"/> defaults to <see cref="HairShading"/>.</param>
    /// <param name="keep">Share of the strands to build, above 0 and up to 1. Each share contains every smaller one.</param>
    /// <param name="segments">Pieces along a strand, or 0 for one between each two points.</param>
    /// <param name="sides">Sides of a tube, from 3.</param>
    public static Mesh Build(IReadOnlyList<HairStrand> strands, PbrMaterial material, float keep = 1, int segments = 0, int sides = 3) =>
        Build(strands, material, keep, segments, sides, null);

    // Also tells which strand each ring of vertices belongs to and how far along it lies, from 0 to 1.
    internal static Mesh Build(IReadOnlyList<HairStrand> strands, PbrMaterial material, float keep, int segments, int sides, List<(int Strand, float Along)>? rings)
    {
        ArgumentNullException.ThrowIfNull(strands);
        if (!(keep is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(keep), "Expected a share above 0 and up to 1.");
        ArgumentOutOfRangeException.ThrowIfNegative(segments);
        ArgumentOutOfRangeException.ThrowIfLessThan(sides, 3);
        var kept = new List<(HairStrand Strand, int Index)>();
        for (int i = 0; i < strands.Count; i++)
        {
            var strand = strands[i];
            if (strand.Points is not { Length: >= 2 } || !(strand.Width > 0 && float.IsFinite(strand.Width)))
                throw new ArgumentException($"Strand {i} needs at least two points and a positive width.", nameof(strands));
            // Multiples of the golden ratio spread any share of the strands evenly over the list.
            if (keep == 1 || i * .6180339887498949 % 1 < keep) kept.Add((strand, i));
        }
        long count = kept.Sum(s => (segments > 0 ? segments : s.Strand.Points.Length - 1) + 1L);
        var vertices = new Vertex[checked((int)(count * sides))];
        var indices = new uint[checked((int)((count - kept.Count) * sides * 6))];
        int at = 0, next = 0;
        foreach (var (strand, index) in kept)
        {
            var points = strand.Points;
            int pieces = segments > 0 ? segments : points.Length - 1;
            var side = Vector3.Zero;
            for (int k = 0; k <= pieces; k++)
            {
                float along = (float)k / pieces, place = along * (points.Length - 1);
                int low = Math.Min((int)place, points.Length - 2);
                var p = Vector3.Lerp(points[low], points[low + 1], place - low);
                rings?.Add((index, along));
                // The direction at a point is the mean of the pieces on both sides of it.
                float step = (points.Length - 1f) / pieces;
                var tangent = Unit(Sample(points, place + step) - Sample(points, place - step), Vector3.UnitY);
                // Carry the frame along, so a curl does not twist the tube shut.
                side -= tangent * Vector3.Dot(side, tangent);
                if (side.LengthSquared() < 1e-6f) side = Vector3.Cross(tangent, MathF.Abs(tangent.Y) < .9f ? Vector3.UnitY : Vector3.UnitX);
                side = Vector3.Normalize(side);
                var up = Vector3.Cross(tangent, side);
                float radius = .5f * strand.Width / keep * (1 - .75f * along * along);
                var color = new Vector4(Vector3.Lerp(strand.Root, strand.Tip, along), 1);
                for (int s = 0; s < sides; s++)
                {
                    var (sin, cos) = MathF.SinCos(MathF.Tau * s / sides);
                    var normal = side * cos + up * sin;
                    vertices[at + s] = new(p + normal * radius, normal, color, new((float)s / sides, along));
                    if (k == pieces) continue;
                    uint a = (uint)(at + s), b = (uint)(at + (s + 1) % sides), c = a + (uint)sides, d = b + (uint)sides;
                    indices[next++] = a; indices[next++] = b; indices[next++] = d;
                    indices[next++] = a; indices[next++] = d; indices[next++] = c;
                }
                at += sides;
            }
        }
        return new(vertices, indices) { Material = material.Hair == null ? material with { Hair = new HairShading() } : material };
    }

    /// <summary>
    /// Pick guide hairs for <see cref="HairDesign"/> out of strands, spread as evenly as possible. The same arguments
    /// return the same guides.
    /// </summary>
    /// <param name="count">Guides to pick. 60 to 200 are enough for a head.</param>
    /// <param name="points">Points along each guide, 3 to 64, at even distances. Curls and hair that bends far need more.</param>
    public static Vector3[][] Guides(IReadOnlyList<HairStrand> strands, int count, int points = 10)
    {
        ArgumentNullException.ThrowIfNull(strands);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        if (points is < 3 or > 64) throw new ArgumentOutOfRangeException(nameof(points), "Expected 3 to 64 points.");
        if (strands.Count == 0) throw new ArgumentException("Expected at least one strand.", nameof(strands));
        count = Math.Min(count, strands.Count);
        var guides = new Vector3[count][];
        // Each guide is the strand that is farthest from all guides so far.
        var off = new float[strands.Count];
        Array.Fill(off, float.PositiveInfinity);
        for (int g = 0, next = 0; g < count; g++)
        {
            var picked = strands[next].Points;
            guides[g] = Even(picked, points);
            var (root, way) = (picked[0], picked[^1] - picked[0]);
            float farthest = -1;
            for (int i = 0; i < off.Length; i++)
            {
                var strand = strands[i].Points;
                off[i] = MathF.Min(off[i], Vector3.Distance(strand[0], root) + .3f * Vector3.Distance(strand[^1] - strand[0], way));
                if (off[i] > farthest) (farthest, next) = (off[i], i);
            }
        }
        return guides;
    }

    private static Vector3[] Even(Vector3[] line, int count)
    {
        float length = 0;
        for (int k = 1; k < line.Length; k++) length += Vector3.Distance(line[k - 1], line[k]);
        var even = new Vector3[count];
        even[0] = line[0];
        float passed = 0;
        for (int i = 1, k = 1; i < count; i++)
        {
            float to = length * i / (count - 1), piece = Vector3.Distance(line[k - 1], line[k]);
            while (k < line.Length - 1 && passed + piece < to)
            {
                passed += piece;
                k++;
                piece = Vector3.Distance(line[k - 1], line[k]);
            }
            even[i] = Vector3.Lerp(line[k - 1], line[k], piece > 0 ? Math.Clamp((to - passed) / piece, 0, 1) : 1);
        }
        return even;
    }

    private static Vector3 Sample(Vector3[] points, float place)
    {
        place = Math.Clamp(place, 0, points.Length - 1);
        int low = Math.Min((int)place, points.Length - 2);
        return Vector3.Lerp(points[low], points[low + 1], place - low);
    }

    internal static Vector3 Unit(Vector3 v, Vector3 otherwise) => v.LengthSquared() > 1e-16f ? Vector3.Normalize(v) : otherwise;
}
