using System.Numerics;

namespace Mantis.Core;

/// <summary>Splits shapes into the spheres and convex hulls that a <see cref="RigidWorld"/> collides with.</summary>
internal static class ShapeParts
{
    private const int MostRound = 32;

    /// <summary>A hull with its own origin in its middle, which keeps small parts of a long shape exact. Null for a sliver.</summary>
    public static RigidShape? Hull(ReadOnlySpan<Double3> points)
    {
        Double3 low = points[0], high = points[0];
        foreach (var p in points)
        {
            low = new(Math.Min(low.X, p.X), Math.Min(low.Y, p.Y), Math.Min(low.Z, p.Z));
            high = new(Math.Max(high.X, p.X), Math.Max(high.Y, p.Y), Math.Max(high.Z, p.Z));
        }
        var center = ((low + high) * .5).Single;
        var middle = new Double3(center);
        var local = new List<Vector3>();
        var seen = new HashSet<Vector3>();
        foreach (var p in points)
            if ((p - middle).Single is var v && seen.Add(v)) local.Add(v);
        if (local.Count < 4 || Thin(local, (float)(high - low).Length)) return null;
        return RigidShape.Convex(ConvexHull.FromPoints(local.ToArray()), center);
    }

    // FromPoints rejects points in one plane. Leave a margin, because a sliver supports nothing.
    private static bool Thin(List<Vector3> points, float size)
    {
        Double3 a = new(points[0]), b = a, normal = default;
        foreach (var p in points)
            if ((new Double3(p) - a).Length > (b - a).Length) b = new(p);
        double wide = 0, deep = 0;
        var line = (b - a).Unit();
        foreach (var p in points)
            if (Double3.Cross(new Double3(p) - a, line) is var cross && cross.Length > wide) (wide, normal) = (cross.Length, cross.Unit());
        foreach (var p in points) deep = Math.Max(deep, Math.Abs(Double3.Dot(new Double3(p) - a, normal)));
        return Math.Min(wide, deep) < Math.Max(size, 1e-3) * 1e-4;
    }

    public static RigidShape[] Solid(IEnumerable<RigidShape?> parts)
    {
        RigidShape[] solid = [.. parts.Where(p => p != null).Select(p => p!.Value)];
        return solid.Length > 0 ? solid : throw new ArgumentException("The shape is too thin or too small for a collider.");
    }

    /// <summary>
    /// A closed cross section turned about the Y axis, X being the radius. Returns how far the parts may lie from a mesh with
    /// that many sides.
    /// </summary>
    public static (RigidShape[] Parts, double Error) Turned(Vector2D[] section, int sides)
    {
        int round = Math.Min(sides, MostRound);
        double reach = section.Max(p => p.X), error = round == sides ? 0 : reach * ShapeMath.Sagitta(1.0 / round);
        var rings = Stack(section);
        if (rings != null)
        {
            // One hull for each run of rings that bulges outward and stays within the limit.
            var parts = new List<RigidShape?>();
            for (int i = 0; i + 1 < rings.Count;)
            {
                int end = i + 1, count = Size(i) + Size(end);
                while (end + 1 < rings.Count && count + Size(end + 1) <= ConvexHull.MaxVertices &&
                    Vector2D.Area(rings[end - 1], rings[end], rings[end + 1]) >= 0) count += Size(++end);
                if (rings[end].Y > rings[i].Y)
                    parts.Add(Hull([.. rings[i..(end + 1)].SelectMany(r => r.X > 0 ? Enumerable.Range(0, round).Select(k => Round(r, k, round)) : [new(0, r.Y, 0)])]));
                i = end;
            }
            return (Solid(parts), error);
        }

        double inner = section.Min(p => p.X);
        var pieces = Triangulation.Merge(section, Triangulation.Fill([section]), ConvexHull.MaxVertices / 2);
        var wedges = new List<RigidShape?>();
        for (int k = 0; k < round; k++)
            foreach (var piece in pieces) wedges.Add(Hull([.. piece.Select(p => Round(p, k, round)), .. piece.Select(p => Round(p, k + 1, round))]));
        return (Solid(wedges), error);

        int Size(int i) => rings[i].X > 0 ? round : 1;
    }

    // The outer corners from bottom to top if the section is solid to the axis and has no undercuts.
    private static List<Vector2D>? Stack(Vector2D[] section)
    {
        int start = -1, n = section.Length;
        for (int i = 0; i < n; i++)
            if (section[i].X == 0 && section[(i + n - 1) % n].X == 0) start = start < 0 ? i : -2;
        // Counterclockwise, the only edge on the axis runs down to the start.
        if (start < 0) return null;
        List<Vector2D> rings = [.. section[start..], .. section[..start]];
        for (int i = 1; i < n; i++)
            if (rings[i].Y < rings[i - 1].Y || i < n - 1 && rings[i].X == 0) return null;
        // Flat rings at one height inside a larger one add nothing.
        for (int i = rings.Count - 2; i > 0; i--)
            if (rings[i].Y == rings[i - 1].Y && rings[i].Y == rings[i + 1].Y) rings.RemoveAt(i);
        if (rings.Count > 2 && rings[1].Y == rings[0].Y) rings.RemoveAt(0);
        if (rings.Count > 2 && rings[^2].Y == rings[^1].Y) rings.RemoveAt(rings.Count - 1);
        return rings;
    }

    private static Double3 Round(Vector2D p, int k, int of)
    {
        double at = k % of / (double)of - .5;
        return new(p.X * ShapeMath.Sin(at), p.Y, p.X * ShapeMath.Cos(at));
    }

    /// <summary>Convex cross sections joined from each place on a path to the next.</summary>
    public static RigidShape[] Swept(List<Vector2D[]> sections, int places, Func<Vector2D, int, Double3> at)
    {
        var parts = new List<RigidShape?>();
        for (int k = 0; k + 1 < places; k++)
            foreach (var section in sections)
                parts.Add(Hull([.. section.Select(p => at(p, k)), .. section.Select(p => at(p, k + 1))]));
        return Solid(parts);
    }
}
