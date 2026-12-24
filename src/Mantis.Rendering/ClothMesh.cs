using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// The drawn side of a <see cref="Cloth"/>: a mesh whose vertices follow the points. Create one for each piece of cloth
/// on screen. <see cref="Copy"/> shares the cut and the indices. See docs/cloth.md.
/// </summary>
public sealed class ClothMesh
{
    private static readonly Instance[] Placed = [new(Matrix4x4.Identity, Vector4.One)];

    private readonly Vertex[] _vertices;
    private readonly int[] _point;
    private readonly float _thickness;
    private readonly Vector3[] _at, _normal;

    /// <summary>
    /// Cloth from a mesh, such as the coat of a character. Vertices that share a place share a point, so seams hold.
    /// </summary>
    /// <param name="source">Its vertices are the cloth at rest. It also gives the material and texture coordinates.</param>
    /// <param name="thickness">
    /// Above zero adds a back side at this distance, so that a single layer is lit correctly from both sides.
    /// </param>
    public ClothMesh(Mesh source, float thickness = 0) : this(source, null, thickness) { }

    private ClothMesh(Mesh source, ClothDesign? design, float thickness)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!(thickness >= 0 && float.IsFinite(thickness))) throw new ArgumentOutOfRangeException(nameof(thickness), "Expected a thickness of at least zero.");
        _thickness = thickness;
        int count = source.Vertices.Length;
        var points = new List<Vector3>();
        var places = new Dictionary<Vector3, int>();
        _point = new int[count];
        for (int i = 0; i < count; i++)
        {
            var p = source.Vertices[i].Position;
            if (!places.TryGetValue(p, out _point[i]))
            {
                places.Add(p, _point[i] = points.Count);
                points.Add(p);
            }
        }
        if (design is null)
        {
            var triangles = new List<int>(source.Indices.Length);
            for (int i = 0; i + 2 < source.Indices.Length; i += 3)
            {
                int a = _point[source.Indices[i]], b = _point[source.Indices[i + 1]], c = _point[source.Indices[i + 2]];
                if (a != b && b != c && c != a) triangles.AddRange([a, b, c]);
            }
            design = new(CollectionsMarshal.AsSpan(points), CollectionsMarshal.AsSpan(triangles));
        }
        Design = design;
        _at = new Vector3[design.Points.Length];
        _normal = new Vector3[_at.Length];

        bool both = thickness > 0;
        _vertices = new Vertex[both ? 2 * count : count];
        var indices = source.Indices;
        var uv1 = source.Uv1;
        if (both)
        {
            indices = [.. indices, .. Enumerable.Range(0, indices.Length).Select(i => source.Indices[i - i % 3 + 2 - i % 3] + (uint)count)];
            uv1 = uv1 is null ? null : [.. uv1, .. uv1];
        }
        for (int i = 0; i < count; i++)
        {
            var v = source.Vertices[i];
            _vertices[i] = v with { Position = v.Position + v.Normal * (thickness / 2) };
            if (both) _vertices[count + i] = v with { Position = v.Position - v.Normal * (thickness / 2), Normal = -v.Normal };
        }
        Rest = new((Vertex[])_vertices.Clone(), indices) { Surface = source.Surface, Material = source.Material, Shading = source.Shading, Maps = source.Maps, Uv1 = uv1 };
        Mesh = Look(_vertices, Rest);
    }

    private ClothMesh(ClothMesh other)
    {
        (Design, Rest, _point, _thickness) = (other.Design, other.Rest, other._point, other._thickness);
        (_at, _normal) = (new Vector3[other._at.Length], new Vector3[other._at.Length]);
        _vertices = (Vertex[])Rest.Vertices.Clone();
        Mesh = Look(_vertices, Rest);
    }

    private static Mesh Look(Vertex[] vertices, Mesh from) => new Mesh(vertices, from.Indices)
    {
        Surface = from.Surface, Material = from.Material, Shading = from.Shading, Maps = from.Maps, Uv1 = from.Uv1,
    }.KeepsIndices();

    /// <summary>
    /// A flat sheet, as <see cref="ClothDesign.Sheet"/> lays it out, for flags, banners and nets. Texture coordinates run
    /// from 0 to 1 to the right and down.
    /// </summary>
    /// <param name="look">Gives the material: a mesh with any geometry, or null for the default.</param>
    public static ClothMesh Sheet(float width, float height, int columns, int rows, Mesh? look = null, float thickness = .01f)
    {
        var design = ClothDesign.Sheet(width, height, columns, rows);
        var vertices = new Vertex[design.Points.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var p = design.Points[i];
            vertices[i] = new(p, Vector3.UnitZ, Vector4.One, new(p.X / width, -p.Y / height));
        }
        var indices = new uint[design.Triangles.Length];
        for (int i = 0; i < indices.Length; i++) indices[i] = (uint)design.Triangles[i];
        var mesh = new Mesh(vertices, indices) { Surface = look?.Surface ?? default, Material = look?.Material, Shading = look?.Shading, Maps = look?.Maps };
        return new(mesh, design, thickness);
    }

    /// <summary>The cut for <see cref="Cloth"/>.</summary>
    public ClothDesign Design { get; }
    /// <summary>The mesh in world space, as <see cref="Draw"/> last left it.</summary>
    public Mesh Mesh { get; }
    /// <summary>
    /// The same mesh at rest, never changed. Draw it for flags that are far away, with a vertex function that calls windFlag.
    /// </summary>
    public Mesh Rest { get; }

    /// <summary>Another piece of the same cut.</summary>
    public ClothMesh Copy() => new(this);

    /// <summary>
    /// The targets of a coat: the points on the animated mesh that this was made from, in the pose of the tick.
    /// </summary>
    /// <param name="posed">The same part in a pose, from <see cref="SkinPose.Meshes"/>. Both skinning modes work.</param>
    /// <param name="placement">The model matrix the character is drawn with.</param>
    public void Targets(Mesh posed, in Matrix4x4 placement, Span<Vector3> targets)
    {
        ArgumentNullException.ThrowIfNull(posed);
        var vertices = posed.Skin?.Deformed() ?? posed.Vertices;
        if (vertices.Length != _point.Length) throw new ArgumentException("Expected a pose of the mesh this cloth was made from.", nameof(posed));
        if (targets.Length != _at.Length) throw new ArgumentException("Expected one target per point.", nameof(targets));
        for (int i = 0; i < vertices.Length; i++) targets[_point[i]] = ClothDesign.Transform(vertices[i].Position, placement);
    }

    /// <summary>
    /// The targets of a flag that a vertex function with windFlag draws far away, so that a fading <see cref="Cloth"/>
    /// ends in the same shape. The sheet must have its pole at X = 0.
    /// </summary>
    /// <param name="root">The top of the flag at its pole.</param>
    /// <param name="rate">The rate passed to windFlag, in waves per second.</param>
    /// <param name="seconds">The time of the tick, <c>Lighting.EyeTime.W</c> when drawing.</param>
    public void FlagTargets(Vector3 root, WindField wind, float rate, float seconds, Span<Vector3> targets)
    {
        ArgumentNullException.ThrowIfNull(wind);
        if (targets.Length != _at.Length) throw new ArgumentException("Expected one target per point.", nameof(targets));
        var points = Design.Points;
        for (int i = 0; i < points.Length; i++) targets[i] = wind.Flag(root, points[i].X, points[i].Y, rate, seconds).Position;
    }

    /// <summary>Move the mesh to the cloth between the previous tick (blend 0) and the current one (1), and return its draw.</summary>
    public Batch Draw(Cloth cloth, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(cloth);
        if (cloth.Design != Design) throw new ArgumentException("Expected a cloth of this mesh's design.", nameof(cloth));
        for (int i = 0; i < _at.Length; i++) _at[i] = cloth.At(i, blend);
        Array.Clear(_normal);
        var triangles = Design.Triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            var normal = Vector3.Cross(_at[b] - _at[a], _at[c] - _at[a]);
            _normal[a] += normal;
            _normal[b] += normal;
            _normal[c] += normal;
        }
        for (int i = 0; i < _normal.Length; i++)
        {
            float length = _normal[i].Length();
            _normal[i] = length > 1e-12f ? _normal[i] / length : Vector3.UnitY;
        }
        int count = _point.Length;
        for (int i = 0; i < count; i++)
        {
            var (at, normal) = (_at[_point[i]], _normal[_point[i]]);
            _vertices[i] = _vertices[i] with { Position = at + normal * (_thickness / 2), Normal = normal };
            if (_thickness > 0) _vertices[count + i] = _vertices[count + i] with { Position = at - normal * (_thickness / 2), Normal = -normal };
        }
        Mesh.MarkVerticesChanged();
        return new(Mesh, Placed);
    }
}
