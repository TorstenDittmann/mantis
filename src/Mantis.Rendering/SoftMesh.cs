using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// The drawn side of a body in a <see cref="SoftWorld"/>: a mesh of any detail that bends with it. Create one for each body on
/// screen. <see cref="Copy"/> shares everything but the vertices. See docs/soft-bodies.md.
/// </summary>
public sealed class SoftMesh
{
    private static readonly Instance[] Placed = [new(Matrix4x4.Identity, Vector4.One)];

    private readonly record struct Tie(int A, int B, int C, int D, Vector4 Weights);

    // What all copies share: the ties of the vertices, and for each tetrahedron the inverse of its edges at rest and its volume.
    private readonly Tie[] _ties;
    private readonly (Vector3 X, Vector3 Y, Vector3 Z, float Volume)[] _rest;
    // One over the volume around each point.
    private readonly float[] _share;

    private readonly Vertex[] _vertices;
    private readonly Vector3[] _at;
    // How the body is bent around each point: where the axes at rest point now.
    private readonly (Vector3 X, Vector3 Y, Vector3 Z)[] _bend;

    /// <summary>Fill a closed mesh and draw it.</summary>
    /// <param name="spacing">The distance between the points of the simulation. See <see cref="SoftDesign.FromMesh"/>.</param>
    public SoftMesh(Mesh source, float spacing) : this(source, Fill(source, spacing)) { }

    /// <summary>Tie a mesh to a design. It can be open and have thin parts, and all of it follows the nearest points.</summary>
    /// <param name="source">In the space of the design. Its material and maps carry over.</param>
    public SoftMesh(Mesh source, SoftDesign design)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(design);
        (Design, Rest) = (design, source);
        _ties = new Tie[source.Vertices.Length];
        var known = new Dictionary<Vector3, Tie>();
        for (int i = 0; i < _ties.Length; i++)
        {
            var place = source.Vertices[i].Position;
            if (!known.TryGetValue(place, out _ties[i]))
            {
                var (a, b, c, d, weights) = design.Bind(place);
                known.Add(place, _ties[i] = new(a, b, c, d, weights));
            }
        }
        var points = design.Points;
        var tetrahedra = design.Tetrahedra;
        _rest = new (Vector3, Vector3, Vector3, float)[tetrahedra.Length / 4];
        _share = new float[points.Length];
        for (int i = 0; i < _rest.Length; i++)
        {
            var a = points[tetrahedra[4 * i]];
            Vector3 u = points[tetrahedra[4 * i + 1]] - a, v = points[tetrahedra[4 * i + 2]] - a, w = points[tetrahedra[4 * i + 3]] - a;
            float size = Vector3.Dot(u, Vector3.Cross(v, w));
            _rest[i] = (Vector3.Cross(v, w) / size, Vector3.Cross(w, u) / size, Vector3.Cross(u, v) / size, size / 6);
            foreach (int point in tetrahedra.Slice(4 * i, 4)) _share[point] += size / 6;
        }
        for (int i = 0; i < _share.Length; i++) _share[i] = 1 / _share[i];
        (_vertices, _at, _bend, Mesh) = Own();
    }

    private SoftMesh(SoftMesh other)
    {
        (Design, Rest, _ties, _rest, _share) = (other.Design, other.Rest, other._ties, other._rest, other._share);
        (_vertices, _at, _bend, Mesh) = Own();
    }

    private (Vertex[], Vector3[], (Vector3, Vector3, Vector3)[], Mesh) Own()
    {
        var vertices = (Vertex[])Rest.Vertices.Clone();
        return (vertices, new Vector3[Design.Points.Length], new (Vector3, Vector3, Vector3)[Design.Points.Length], new Mesh(vertices, Rest.Indices)
        {
            Surface = Rest.Surface, Material = Rest.Material, Shading = Rest.Shading, Maps = Rest.Maps, Uv1 = Rest.Uv1,
        }.KeepsIndices());
    }

    private static SoftDesign Fill(Mesh source, float spacing)
    {
        ArgumentNullException.ThrowIfNull(source);
        var vertices = new Vector3[source.Vertices.Length];
        for (int i = 0; i < vertices.Length; i++) vertices[i] = source.Vertices[i].Position;
        return SoftDesign.FromMesh(vertices, MemoryMarshal.Cast<uint, int>(source.Indices), spacing);
    }

    /// <summary>The design for <see cref="SoftWorld.Add"/>.</summary>
    public SoftDesign Design { get; }
    /// <summary>The mesh in world space, as <see cref="Draw"/> last left it.</summary>
    public Mesh Mesh { get; }
    /// <summary>The mesh this was made from, never changed.</summary>
    public Mesh Rest { get; }

    /// <summary>The same look for another body.</summary>
    public SoftMesh Copy() => new(this);

    /// <summary>Move the mesh to a body between the previous tick (blend 0) and the current one (1), and return its draw.</summary>
    public Batch Draw(SoftWorld world, int body, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (world.Design(body) != Design) throw new ArgumentException("Expected a body of this mesh's design.", nameof(body));
        world.Points(body, _at, blend);
        Bend();
        var points = Design.Points;
        var rest = Rest.Vertices;
        for (int i = 0; i < _ties.Length; i++)
        {
            ref readonly var tie = ref _ties[i];
            var (place, w) = (rest[i].Position, tie.Weights);
            // Each point says where the vertex would be if the whole body were bent like it is there. The mix is smooth across the
            // borders of the tetrahedra, so a detailed mesh shows no facets.
            var at = w.X * Follow(tie.A, place, points) + w.Y * Follow(tie.B, place, points) + w.Z * Follow(tie.C, place, points) + w.W * Follow(tie.D, place, points);
            Vector3 x = w.X * _bend[tie.A].X + w.Y * _bend[tie.B].X + w.Z * _bend[tie.C].X + w.W * _bend[tie.D].X;
            Vector3 y = w.X * _bend[tie.A].Y + w.Y * _bend[tie.B].Y + w.Z * _bend[tie.C].Y + w.W * _bend[tie.D].Y;
            Vector3 z = w.X * _bend[tie.A].Z + w.Y * _bend[tie.B].Z + w.Z * _bend[tie.C].Z + w.W * _bend[tie.D].Z;
            // Normals turn with the areas, so hard edges stay hard.
            var n = rest[i].Normal;
            var normal = n.X * Vector3.Cross(y, z) + n.Y * Vector3.Cross(z, x) + n.Z * Vector3.Cross(x, y);
            float length = normal.Length();
            _vertices[i] = rest[i] with { Position = at, Normal = length > 1e-9f ? normal / length : _vertices[i].Normal };
        }
        Mesh.MarkVerticesChanged();
        return new(Mesh, Placed);
    }

    private Vector3 Follow(int point, Vector3 place, ReadOnlySpan<Vector3> points)
    {
        var off = place - points[point];
        ref readonly var bend = ref _bend[point];
        return _at[point] + off.X * bend.X + off.Y * bend.Y + off.Z * bend.Z;
    }

    // The mean over the tetrahedra around each point, by volume.
    private void Bend()
    {
        Array.Clear(_bend);
        var tetrahedra = Design.Tetrahedra;
        for (int i = 0; i < _rest.Length; i++)
        {
            ref readonly var r = ref _rest[i];
            int a = tetrahedra[4 * i], b = tetrahedra[4 * i + 1], c = tetrahedra[4 * i + 2], d = tetrahedra[4 * i + 3];
            Vector3 u = r.Volume * (_at[b] - _at[a]), v = r.Volume * (_at[c] - _at[a]), w = r.Volume * (_at[d] - _at[a]);
            Vector3 x = u * r.X.X + v * r.Y.X + w * r.Z.X, y = u * r.X.Y + v * r.Y.Y + w * r.Z.Y, z = u * r.X.Z + v * r.Y.Z + w * r.Z.Z;
            Gather(a);
            Gather(b);
            Gather(c);
            Gather(d);
            void Gather(int point)
            {
                ref var at = ref _bend[point];
                at = (at.X + x, at.Y + y, at.Z + z);
            }
        }
        for (int i = 0; i < _bend.Length; i++) _bend[i] = (_bend[i].X * _share[i], _bend[i].Y * _share[i], _bend[i].Z * _share[i]);
    }
}
