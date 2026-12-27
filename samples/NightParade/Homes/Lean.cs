using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>Takes away the triangles that nobody would miss: those that lie flat between others.</summary>
internal static class Lean
{
    /// <summary>Fewer triangles for a surface whose look is laid on. Hard edges and borders stay as they are, so it may keep more than was asked for.</summary>
    public static (Vertex[] Points, uint[] Corners) Fewer(Vertex[] points, uint[] corners, float keep)
    {
        int target = (int)(corners.Length / 3 * keep); if (keep >= 1 || target < 40 || corners.Length / 3 > MeshReducer.MaxTriangles) return (points, corners); var less = MeshReducer.Simplify(new(points, corners), target); return (less.Vertices, less.Indices);
    }

    /// <summary>The same where the corners carry a picture, like soot on clay or the pale place of something that hung there: light and dark count like height, so the edges of the picture stay.</summary>
    /// <param name="lift">How many metres white stands above black.</param>
    public static (Vertex[] Points, uint[] Corners) Painted(Vertex[] points, uint[] corners, float keep, float lift = .04f)
    {
        int target = (int)(corners.Length / 3 * keep); if (keep >= 1 || target < 40 || corners.Length / 3 > MeshReducer.MaxTriangles) return (points, corners);
        // Each corner carries its number in its colour, and gets everything back by that.
        var lifted = new Vertex[points.Length]; for (int i = 0; i < points.Length; i++) { var p = points[i]; lifted[i] = p with { Position = p.Position + p.Normal * (lift * (.25f * p.Color.X + .65f * p.Color.Y + .10f * p.Color.Z)), Color = new(i, 0, 0, 1) }; }
        var less = MeshReducer.Simplify(new(lifted, corners), target); return ([.. less.Vertices.Select(v => points[(int)v.Color.X])], less.Indices);
    }

    /// <summary>
    /// Fewer triangles for snow. How far it has melted and how much it is trodden count like height while it is made lighter, so that the edges of paths and of warm ground stay where they are.
    /// The UV of snow is its slope, see Pass/Snow.cs.
    /// </summary>
    public static (Vertex[] Points, uint[] Corners) Snow(Vertex[] points, uint[] corners, float keep, bool ground = false)
    {
        int target = (int)(corners.Length / 3 * keep); if (keep >= 1 || target < 40 || corners.Length / 3 > MeshReducer.MaxTriangles) return (points, corners); var was = new Dictionary<Vector3, Vertex>(points.Length); var lifted = new Vertex[points.Length];
        for (int i = 0; i < points.Length; i++) { var p = points[i]; var at = p.Position + new Vector3(0, .22f * p.Color.X + .12f * p.Color.Y, 0); was.TryAdd(at, p); lifted[i] = new(at, Vector3.UnitY, Vector4.One, default); }
        var less = MeshReducer.Simplify(new(lifted, corners), target); var kept = less.Vertices.Select(v => was[v.Position]).ToArray(); if (!ground) return (kept, less.Indices);
        // A slope that belonged to a small bump would be spread over a large triangle, so the ground gets the slopes that it has now. And all
        // of its normals look to one side: between two that look to different sides one looks up, and there the weather lays a streak of its own snow.
        var up = new Vector3[kept.Length]; for (int i = 0; i < less.Indices.Length; i += 3) { var (a, b, c) = (less.Indices[i], less.Indices[i + 1], less.Indices[i + 2]); var n = Vector3.Cross(kept[b].Position - kept[a].Position, kept[c].Position - kept[a].Position); if (n.Y < 0) n = -n; up[a] += n; up[b] += n; up[c] += n; }
        for (int i = 0; i < kept.Length; i++) { var n = up[i].LengthSquared() > 0 ? Vector3.Normalize(up[i]) : Vector3.UnitY; kept[i] = kept[i] with { UV = new(n.X, n.Z), Normal = new(.96f, .28f, 0) }; }
        return (kept, less.Indices);
    }

    /// <summary>For the far shadows: without every piece whose whole surface is smaller than <paramref name="least"/> square metres, like bars, pegs, cords and single stones.</summary>
    public static Mesh Broad(Mesh mesh, float least)
    {
        var (points, corners) = (mesh.Vertices.ToArray(), mesh.Indices.ToArray()); var first = new Dictionary<Vector3, int>(points.Length); var of = new int[points.Length]; for (int i = 0; i < points.Length; i++) of[i] = first.TryGetValue(points[i].Position, out int was) ? was : first[points[i].Position] = i;
        int Root(int i) { while (of[i] != i) i = of[i] = of[of[i]]; return i; } var area = new float[points.Length];
        for (int i = 0; i < corners.Length; i += 3) { int a = Root((int)corners[i]); of[Root((int)corners[i + 1])] = a; of[Root((int)corners[i + 2])] = a; }
        for (int i = 0; i < corners.Length; i += 3) { var p = points[corners[i]].Position; area[Root((int)corners[i])] += Vector3.Cross(points[corners[i + 1]].Position - p, points[corners[i + 2]].Position - p).Length() / 2; }
        var kept = new List<uint>(); for (int i = 0; i < corners.Length; i += 3) if (area[Root((int)corners[i])] >= least) kept.AddRange([corners[i], corners[i + 1], corners[i + 2]]); return kept.Count < 3 ? mesh : new(points, [.. kept]);
    }

    /// <summary>One plain mesh for the shadows of many, that lies nowhere further than <paramref name="off"/> from them.</summary>
    public static Mesh Shadow(IEnumerable<Mesh> all, float keep, float off)
    {
        var points = new List<Vertex>(); var corners = new List<uint>();
        foreach (var mesh in all) { var less = mesh.Indices.Length < 600 ? mesh : MeshReducer.ShadowProxy(mesh, keep, off); uint first = (uint)points.Count; foreach (var v in less.Vertices) points.Add(new(v.Position, Vector3.UnitY, Vector4.One, default)); foreach (uint i in less.Indices) corners.Add(first + i); }
        return new([.. points], [.. corners]);
    }
}
