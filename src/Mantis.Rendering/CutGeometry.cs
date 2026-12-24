using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>The look of the faces that a cut opens.</summary>
public sealed record CutSurface(PbrMaterial Material)
{
    /// <summary>World units that one repeat of the texture covers.</summary>
    public float TextureSize { get; init; } = 1;

    /// <summary>
    /// The vertex color for a point in the frame of the whole solid, such as red in the middle of a melon and green at its
    /// rim. White by default. Colors blend across the triangles of a cut, which meet in its middle.
    /// </summary>
    public Func<Vector3, Vector4>? Color { get; init; }

    /// <summary>
    /// Rings of triangles between the middle of a cut and its rim, 1 to 32. More rings show more of <see cref="Color"/>,
    /// such as the thin rind of a melon.
    /// </summary>
    public int Rings
    {
        get;
        init => field = value is >= 1 and <= 32 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected 1 to 32 rings.");
    } = 1;

    /// <summary>Optional images for the inside. They repeat every <see cref="TextureSize"/> and begin at the origin of the solid.</summary>
    public SurfaceMaps? Maps { get; init; }

    /// <summary>A project surface shader instead of the material.</summary>
    public ShaderMaterial? Shading { get; init; }
}

/// <summary>A piece of a solid: what is left of its surface and the faces that cuts opened. Either can be missing. Draw both at the same place.</summary>
public readonly record struct CutMesh(Mesh? Outside, Mesh? Inside);

/// <summary>
/// Meshes for the pieces that <see cref="Fracture"/> and <see cref="Breakables"/> make. Texture coordinates of the
/// inside are measured in the frame of the whole solid, so they continue across neighboring pieces and match on the two
/// sides of a cut. <see cref="BreakableMeshes"/> keeps them for every piece of a world.
/// </summary>
public static class CutGeometry
{
    /// <summary>The flat faces of a hull, sorted into the old surface and the inside.</summary>
    public static CutMesh Hull(ConvexHull hull, PbrMaterial? outside, CutSurface inside)
    {
        ArgumentNullException.ThrowIfNull(hull);
        ArgumentNullException.ThrowIfNull(inside);
        Builder outer = new(), inner = new();
        var corners = new List<Vector3>();
        for (int f = 0; f < hull.FaceCount; f++)
        {
            var face = hull.Face(f, out var normal);
            corners.Clear();
            foreach (int v in face) corners.Add(hull.Points[v] + hull.Offset);
            if (hull.IsInside(f)) inner.Cap(corners, normal, hull.Offset, inside);
            else outer.Fan(corners, normal, hull.Offset, 1);
        }
        return new(outer.Mesh(outside), inner.Inside(inside));
    }

    /// <summary>
    /// What the cuts of a hull leave of the mesh that the whole solid is drawn with, such as a smooth ball around a hull with 72 faces.
    /// The surface keeps its normals, colors, texture coordinates and material. The mesh must be closed, in the frame the
    /// hull had before it was cut, and bulge outward enough that every cut face can be seen whole from its middle.
    /// </summary>
    public static CutMesh Mesh(Mesh whole, ConvexHull hull, CutSurface inside)
    {
        ArgumentNullException.ThrowIfNull(whole);
        ArgumentNullException.ThrowIfNull(hull);
        ArgumentNullException.ThrowIfNull(inside);
        if (hull.Cuts.IsEmpty && hull.Offset == Vector3.Zero) return new(whole, null);
        Builder outer = new(), inner = new();
        var (vertices, indices, second) = (whole.Vertices, whole.Indices, whole.Uv1);
        for (int i = 0; i + 2 < indices.Length; i += 3)
            outer.Add(Read(indices[i]), Read(indices[i + 1]), Read(indices[i + 2]));
        Corner Read(uint i) => new(vertices[i], second?[i] ?? default);

        foreach (var cut in hull.Cuts)
        {
            var rim = new List<Vector3>();
            outer = outer.Behind(cut, rim);
            inner = inner.Behind(cut, rim);
            inner.Cap(Around(rim, cut.Normal), cut.Normal, Vector3.Zero, inside);
        }
        outer.Move(-hull.Offset);
        inner.Move(-hull.Offset);
        return new(outer.Like(whole), inner.Inside(inside));
    }

    // Put the points where edges cross a plane in order around their middle, and drop the doubles.
    private static List<Vector3> Around(List<Vector3> rim, Vector3 normal)
    {
        if (rim.Count < 3) return [];
        var (across, up) = Axes(normal);
        Vector3 min = rim[0], max = rim[0];
        foreach (var p in rim) (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
        var middle = (min + max) / 2;
        float same = 1e-10f + 1e-10f * Vector3.DistanceSquared(min, max);
        var sorted = rim.Select(p => (Angle: MathF.Atan2(Vector3.Dot(p - middle, up), Vector3.Dot(p - middle, across)), Point: p))
            .OrderBy(p => p.Angle).Select(p => p.Point);
        var ring = new List<Vector3>();
        foreach (var p in sorted)
            if (ring.Count == 0 || Vector3.DistanceSquared(ring[^1], p) > same) ring.Add(p);
        while (ring.Count > 1 && Vector3.DistanceSquared(ring[0], ring[^1]) <= same) ring.RemoveAt(ring.Count - 1);
        return ring;
    }

    // Counterclockwise seen from the tip of the normal, as in Geometry.Hull.
    private static (Vector3 Across, Vector3 Up) Axes(Vector3 normal)
    {
        var across = Vector3.Normalize(Vector3.Cross(MathF.Abs(normal.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY, normal));
        return (across, Vector3.Cross(normal, across));
    }

    private readonly record struct Corner(Vertex Vertex, Vector2 Second);

    private sealed class Builder
    {
        private readonly List<Corner> _corners = [];
        private readonly Dictionary<Corner, uint> _known = [];
        private readonly List<uint> _indices = [];

        private uint Put(in Corner corner)
        {
            if (_known.TryGetValue(corner, out uint index)) return index;
            _corners.Add(corner);
            return _known[corner] = (uint)_corners.Count - 1;
        }

        public void Add(in Corner a, in Corner b, in Corner c)
        {
            uint i = Put(a), j = Put(b), k = Put(c);
            if (i != j && j != k && k != i) _indices.AddRange([i, j, k]);
        }

        public void Fan(List<Vector3> corners, Vector3 normal, Vector3 offset, float size)
        {
            var (across, up) = Axes(normal);
            Corner At(Vector3 p) => new(new(p - offset, normal, Vector4.One, new Vector2(Vector3.Dot(p, across), -Vector3.Dot(p, up)) / size), default);
            for (int i = 1; i + 1 < corners.Count; i++) Add(At(corners[0]), At(corners[i]), At(corners[i + 1]));
        }

        public void Cap(List<Vector3> ring, Vector3 normal, Vector3 offset, CutSurface look)
        {
            if (ring.Count < 3) return;
            // The two sides of a cut face opposite ways. Both take their coordinates from the same one of the two.
            bool flip = normal.Y < -1e-4f || MathF.Abs(normal.Y) <= 1e-4f && (normal.X < -1e-4f || MathF.Abs(normal.X) <= 1e-4f && normal.Z < 0);
            var (across, up) = Axes(flip ? -normal : normal);
            int rings = look.Color is null ? 1 : look.Rings;
            var middle = Vector3.Zero;
            foreach (var p in ring) middle += p / ring.Count;
            Corner At(Vector3 p) => new(new(p - offset, normal, look.Color?.Invoke(p) ?? Vector4.One,
                new Vector2(Vector3.Dot(p, across), -Vector3.Dot(p, up)) / look.TextureSize), default);
            // A triangle needs no middle unless its color varies.
            if (ring.Count == 3 && look.Color is null) Add(At(ring[0]), At(ring[1]), At(ring[2]));
            else
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector3 a = ring[i], b = ring[(i + 1) % ring.Count];
                    Corner nearA = At(middle), nearB = nearA;
                    for (int r = 1; r <= rings; r++)
                    {
                        bool rim = r == rings;
                        float t = (float)r / rings;
                        Corner farA = At(rim ? a : Vector3.Lerp(middle, a, t)), farB = At(rim ? b : Vector3.Lerp(middle, b, t));
                        Add(nearA, farA, farB);
                        Add(nearA, farB, nearB);
                        (nearA, nearB) = (farA, farB);
                    }
                }
        }

        // Clip every triangle at a plane, and collect the points where the surface is open afterwards.
        public Builder Behind(Plane cut, List<Vector3> rim)
        {
            // Close corners move onto the plane, which avoids slivers.
            const float slack = 1e-5f;
            var kept = new Builder();
            var height = new float[_corners.Count];
            for (int i = 0; i < height.Length; i++)
            {
                height[i] = Vector3.Dot(cut.Normal, _corners[i].Vertex.Position) + cut.D;
                if (MathF.Abs(height[i]) < slack) height[i] = 0;
            }
            Span<Corner> loop = stackalloc Corner[4];
            for (int t = 0; t < _indices.Count; t += 3)
            {
                int count = 0, on = 0;
                bool below = false;
                for (int e = 0; e < 3; e++)
                {
                    int a = (int)_indices[t + e], b = (int)_indices[t + (e + 1) % 3];
                    below |= height[a] < 0;
                    if (height[a] <= 0) loop[count++] = _corners[a];
                    if (height[a] == 0) on++;
                    if (height[a] < 0 != height[b] < 0 && height[a] != 0 && height[b] != 0)
                    {
                        // Start at the same end for both triangles of an edge, so they meet in the same point.
                        bool turn = Later(_corners[a].Vertex.Position, _corners[b].Vertex.Position);
                        int from = turn ? b : a, to = turn ? a : b;
                        loop[count++] = Between(_corners[from], _corners[to], height[from] / (height[from] - height[to]));
                        rim.Add(loop[count - 1].Vertex.Position);
                    }
                }
                if (!below) continue;
                if (on > 0)
                    for (int e = 0; e < 3; e++)
                        if (height[(int)_indices[t + e]] == 0) rim.Add(_corners[(int)_indices[t + e]].Vertex.Position);
                for (int i = 1; i + 1 < count; i++) kept.Add(loop[0], loop[i], loop[i + 1]);
            }
            return kept;
        }

        private static bool Later(Vector3 a, Vector3 b) => a.X != b.X ? a.X > b.X : a.Y != b.Y ? a.Y > b.Y : a.Z > b.Z;

        private static Corner Between(in Corner a, in Corner b, float t)
        {
            Vertex p = a.Vertex, q = b.Vertex;
            var normal = Vector3.Lerp(p.Normal, q.Normal, t);
            float length = normal.Length();
            return new(new(Vector3.Lerp(p.Position, q.Position, t), length > 1e-6f ? normal / length : p.Normal,
                Vector4.Lerp(p.Color, q.Color, t), Vector2.Lerp(p.UV, q.UV, t)), Vector2.Lerp(a.Second, b.Second, t));
        }

        public void Move(Vector3 by)
        {
            if (by == Vector3.Zero) return;
            for (int i = 0; i < _corners.Count; i++)
                _corners[i] = _corners[i] with { Vertex = _corners[i].Vertex with { Position = _corners[i].Vertex.Position + by } };
        }

        private Vertex[] Vertices => [.. _corners.Select(c => c.Vertex)];

        public Mesh? Mesh(PbrMaterial? material) => _indices.Count == 0 ? null : new(Vertices, [.. _indices]) { Material = material };

        public Mesh? Inside(CutSurface look) => _indices.Count == 0 ? null
            : new(Vertices, [.. _indices])
            {
                Surface = Surface.Standard, Shading = look.Shading, Material = look.Shading is null ? look.Material : null, Maps = look.Maps,
                Uv1 = look.Maps is null ? null : [.. _corners.Select(c => c.Second)]
            };

        public Mesh? Like(Mesh whole) => _indices.Count == 0 ? null : new(Vertices, [.. _indices])
        {
            Surface = whole.Surface, Material = whole.Shading is null ? whole.Material : null, Shading = whole.Shading, Maps = whole.Maps,
            Uv1 = whole.Uv1 is null ? null : [.. _corners.Select(c => c.Second)]
        };
    }
}

/// <summary>
/// The meshes of every piece in a <see cref="Breakables"/>. They are made when a piece is first drawn and dropped when it
/// is gone. They change nothing in the simulation.
/// </summary>
public sealed class BreakableMeshes
{
    private readonly Dictionary<int, Look> _looks = [];
    private readonly Dictionary<int, CutMesh[]> _made = [];
    private Breakables? _of;

    private sealed record Look(Mesh?[] Whole, PbrMaterial? Outside, CutSurface Inside);

    /// <summary>
    /// Set the look of a solid by the id that <see cref="Breakables.Add"/> returned. Give one mesh for each of its shapes, in the
    /// frame of that shape, or none to draw the flat faces of the hulls in a material.
    /// </summary>
    public void Set(int source, CutSurface inside, PbrMaterial? outside = null, params ReadOnlySpan<Mesh?> whole)
    {
        ArgumentNullException.ThrowIfNull(inside);
        _looks[source] = new(whole.ToArray(), outside, inside);
    }

    /// <summary>The meshes of a piece, one entry for each of its parts. Empty for a solid without a look.</summary>
    public IReadOnlyList<CutMesh> Of(BreakablePiece piece)
    {
        if (_made.TryGetValue(piece.Id, out var meshes)) return meshes;
        if (!_looks.TryGetValue(piece.Source, out var look)) return [];
        return _made[piece.Id] = [.. piece.Parts.Select(part =>
        {
            var hull = part.Shape.Hull;
            if (part.Index < look.Whole.Length && look.Whole[part.Index] is { } whole) return hull is null ? new(whole, null) : CutGeometry.Mesh(whole, hull, look.Inside);
            return CutGeometry.Hull(hull ?? throw new InvalidOperationException("A ball or a capsule needs a mesh of its own."), look.Outside, look.Inside);
        })];
    }

    /// <summary>
    /// Add every piece to a scene. The pose gives a body's position and orientation between ticks, and by default
    /// is the one of the latest tick.
    /// </summary>
    public void Draw(Scene scene, Breakables breakables, Func<BreakablePiece, (Vector3 Position, Quaternion Orientation)>? pose = null)
    {
        // Another world counts its pieces from zero again.
        if (!ReferenceEquals(_of, breakables)) _made.Clear();
        _of = breakables;
        foreach (int gone in _made.Keys.Where(id => !breakables.Contains(id)).ToArray()) _made.Remove(gone);
        foreach (var piece in breakables.Pieces)
        {
            var meshes = Of(piece);
            if (meshes.Count == 0) continue;
            var body = breakables.World[piece.Body];
            var (position, orientation) = pose?.Invoke(piece) ?? (body.Position, body.Orientation);
            var place = Matrix4x4.CreateFromQuaternion(orientation) * Matrix4x4.CreateTranslation(position);
            for (int i = 0; i < meshes.Count; i++)
            {
                var shape = piece.Parts[i].Shape;
                Instance[] at = [new(Matrix4x4.CreateFromQuaternion(shape.Rotation) * Matrix4x4.CreateTranslation(shape.Position) * place, Vector4.One)];
                if (meshes[i].Outside is { } outside) scene.Batches.Add(new(outside, at));
                if (meshes[i].Inside is { } inside) scene.Batches.Add(new(inside, at));
            }
        }
    }
}
