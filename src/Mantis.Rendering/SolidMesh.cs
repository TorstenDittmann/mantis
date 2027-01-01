using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>A corner of a flattened outline as one or two vertices, with the distance along the outline.</summary>
internal readonly record struct Strip(double X, double Y, Vector2D Normal, double Along, bool Joined)
{
    // Joined corners share an edge with the entry before them. A crease repeats its corner with another normal.
    public static Strip[] Of(OutlinePoint[] line, bool closed)
    {
        var strip = new List<Strip>();
        double along = 0;
        int edges = closed ? line.Length : line.Length - 1;
        for (int i = 0; i < edges; i++)
        {
            OutlinePoint a = line[i], b = line[(i + 1) % line.Length];
            if (i == 0 || !a.Smooth) strip.Add(new(a.X, a.Y, a.Out, along, false));
            along += new Vector2D(b.X - a.X, b.Y - a.Y).Length;
            strip.Add(new(b.X, b.Y, b.In, along, true));
        }
        return [.. strip];
    }
}

/// <summary>Collects vertices in double precision and finishes them with tangents, all with the same bits on every runtime.</summary>
internal sealed class SolidMesh
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    private void Add(Double3 at, Double3 normal, Vector2D uv) =>
        _vertices.Add(new(at.Single, normal.Unit().Single, Vector4.One, new((float)uv.X, (float)uv.Y)));

    // Faces at a pole or a tight corner may have two corners in one place.
    private void Face(uint a, uint b, uint c)
    {
        Vector3 p = _vertices[(int)a].Position, q = _vertices[(int)b].Position, r = _vertices[(int)c].Position;
        if (p == q || q == r || r == p) return;
        _indices.Add(a);
        _indices.Add(b);
        _indices.Add(c);
    }

    /// <summary>Triangles with corners of their own.</summary>
    public void Triangles(IEnumerable<Vertex> vertices, IEnumerable<uint> indices)
    {
        _vertices.AddRange(vertices);
        _indices.AddRange(indices);
    }

    /// <summary>A sheet of quads. Columns run to the right and rows downward, as seen from outside.</summary>
    public void Grid(int columns, int rows, Func<int, int, (Double3 At, Double3 Normal, Vector2D Uv)> vertex)
    {
        _vertices.EnsureCapacity(checked(_vertices.Count + columns * rows));
        _indices.EnsureCapacity(checked(_indices.Count + 6 * (columns - 1) * (rows - 1)));
        uint first = (uint)_vertices.Count;
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
            {
                var (at, normal, uv) = vertex(i, j);
                Add(at, normal, uv);
                if (i == 0 || j == 0) continue;
                uint d = first + (uint)(j * columns + i), c = d - 1, b = d - (uint)columns, a = b - 1;
                Face(a, c, b);
                Face(b, c, d);
            }
    }

    /// <summary>
    /// A strip carried through several places. Seen from outside, the strip runs upward and the places to the right. When
    /// alongFirst is false, the strip runs to the right and the places away from its start, downward.
    /// </summary>
    public void Strips(int places, Strip[] strip, Func<int, Strip, (Double3 At, Double3 Normal, Vector2D Uv)> vertex, bool alongFirst = true)
    {
        int edges = 0;
        foreach (var point in strip) if (point.Joined) edges++;
        _vertices.EnsureCapacity(checked(_vertices.Count + places * strip.Length));
        _indices.EnsureCapacity(checked(_indices.Count + 6 * (places - 1) * edges));
        uint first = (uint)_vertices.Count, count = (uint)strip.Length;
        for (int k = 0; k < places; k++)
            foreach (var p in strip)
            {
                var (at, normal, uv) = vertex(k, p);
                Add(at, normal, uv);
            }
        for (uint k = 0; k + 1 < places; k++)
            for (uint i = 1; i < count; i++)
            {
                if (!strip[i].Joined) continue;
                // a and b lie at this place, c and d at the next one.
                uint a = first + k * count + i - 1, b = a + 1, c = a + count, d = c + 1;
                if (alongFirst)
                {
                    Face(b, a, d);
                    Face(d, a, c);
                }
                else
                {
                    Face(a, c, b);
                    Face(b, c, d);
                }
            }
    }

    /// <summary>A flat end. The triangles run counterclockwise from the start of a path, and are turned around at its end.</summary>
    public void Cap(Vector2D[] points, List<(int A, int B, int C)> triangles, Func<Vector2D, Double3> place, Double3 normal, bool end)
    {
        uint first = (uint)_vertices.Count;
        foreach (var p in points) Add(place(p), normal, new(end ? -p.X : p.X, -p.Y));
        foreach (var (a, b, c) in triangles) Face(first + (uint)a, first + (uint)(end ? c : b), first + (uint)(end ? b : c));
    }

    public MeshLevel Finish()
    {
        // Drop corners that no face uses, such as the extra ones at a pole.
        var place = new int[_vertices.Count];
        foreach (uint i in _indices) place[i] = 1;
        int used = 0;
        for (int i = 0; i < place.Length; i++)
            if (place[i] != 0) place[i] = ++used;
        // Most meshes have no unused corners. Copy both lists directly in that case.
        var indices = _indices.ToArray();
        Vertex[] vertices;
        if (used == place.Length) vertices = _vertices.ToArray();
        else
        {
            vertices = new Vertex[used];
            for (int i = 0; i < place.Length; i++)
                if (place[i] != 0) vertices[place[i] - 1] = _vertices[i];
            for (int i = 0; i < indices.Length; i++) indices[i] = (uint)(place[indices[i]] - 1);
        }
        var mesh = new Mesh(vertices, indices);
        return new(mesh, Tangents(mesh.Vertices, indices));
    }

    // The direction of growing U on each face, summed by area. Every patch has one orientation, so no vertex needs a split.
    internal static Vector4[] Tangents(Vertex[] vertices, uint[] indices)
    {
        var sum = new Double3[vertices.Length];
        var sign = new float[vertices.Length];
        for (int i = 0; i < indices.Length; i += 3)
        {
            ref readonly var a = ref vertices[indices[i]];
            ref readonly var b = ref vertices[indices[i + 1]];
            ref readonly var c = ref vertices[indices[i + 2]];
            Double3 at = new(a.Position), ab = new Double3(b.Position) - at, ac = new Double3(c.Position) - at;
            double u1 = (double)b.UV.X - a.UV.X, v1 = (double)b.UV.Y - a.UV.Y, u2 = (double)c.UV.X - a.UV.X, v2 = (double)c.UV.Y - a.UV.Y;
            double turn = u1 * v2 - u2 * v1;
            if (turn == 0) continue;
            var way = (ab * v2 - ac * v1).Unit() * (turn < 0 ? -Double3.Cross(ab, ac).Length : Double3.Cross(ab, ac).Length);
            for (int k = 0; k < 3; k++)
            {
                sum[indices[i + k]] += way;
                sign[indices[i + k]] = turn < 0 ? -1 : 1;
            }
        }
        var tangents = new Vector4[vertices.Length];
        for (int i = 0; i < tangents.Length; i++)
        {
            var n = new Double3(vertices[i].Normal);
            var t = (sum[i] - n * Double3.Dot(sum[i], n)).Unit();
            if (t == default)
            {
                var axis = Math.Abs(n.X) < .5 ? new Double3(1, 0, 0) : new Double3(0, 1, 0);
                t = (axis - n * Double3.Dot(axis, n)).Unit();
            }
            tangents[i] = new(t.Single, sign[i] == 0 ? 1 : sign[i]);
        }
        return tangents;
    }
}
