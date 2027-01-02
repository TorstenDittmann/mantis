using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>Draw is the zero-based batch index (-1 for the scene). Index locates the first bad element.</summary>
public sealed record GeometryIssue(string Code, string Severity, int Draw, int? Index, string Message, string Fix);

/// <summary>One camera or overlay submission. Bytes include the full buffers referenced by this draw.</summary>
public sealed record GeometryDraw(int Draw, int Instances, long Triangles, long Bytes,
    long FullyVisibleTriangles, long SubpixelTriangles, double ProjectedPixels, string? Fix, bool Overlay = false);

/// <summary>
/// Triangle counts include instances, without counting shadow passes. Bytes count each resident geometry
/// array once. Incomplete means the scan hit a work limit. Truncated means some output rows were omitted.
/// </summary>
public sealed record GeometryReport(int Width, int Height, int BatchCount, int InspectedDraws,
    long Triangles, long Bytes, long FullyVisibleTriangles, long SubpixelTriangles, double ProjectedPixels,
    int Errors, int Warnings, bool Incomplete, bool Truncated,
    GeometryIssue[] Issues, GeometryDraw[] Draws, GeometryDraw[] Candidates)
{
    /// <summary>Faces that lie in the same plane and flicker, the most visible first. Each is also a warning in Issues.</summary>
    public SurfaceOverlap[] Overlaps { get; init; } = [];
}

/// <summary>On-demand CPU preflight. Never mutates geometry or submits work to a renderer.</summary>
public static class GeometryAudit
{
    /// <summary>
    /// Projected pixels sum clipped triangle areas, including overlaps and back faces. This measures
    /// projected detail before visibility, material coverage and vertex animation, not shaded fragments.
    /// Only positive-area triangles wholly in the clip volume qualify for the subpixel count.
    /// </summary>
    public static GeometryReport Inspect(Scene scene, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return new Scan(scene, width, height).Run(SurfaceOverlaps.Find(scene, width, height));
    }

    /// <summary>Everything but the overlaps, which a playtest looks for by itself.</summary>
    internal static GeometryReport InspectDraws(Scene scene, int width, int height) =>
        new Scan(scene, width, height).Run(new(0, false, []));

    private sealed class Scan(Scene scene, int width, int height)
    {
        private const int MaxIssues = 32, MaxDraws = 64, MaxCandidates = 16, MaxBatches = 16_384;
        private readonly HashSet<Array> _buffers = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<string> _reported = new(StringComparer.Ordinal);
        private readonly List<GeometryIssue> _issues = [];
        private readonly List<GeometryDraw> _draws = [], _candidates = [];
        private int _errors, _warnings, _index = -1, _inspected;
        private long _bytes, _triangles, _visible, _tiny;
        private double _pixels;
        private bool _incomplete;
        // Charge before iterating, including the index × instance product. A fixed limit makes
        // a partial result repeatable across machines and prevents unbounded input walks.
        private long _remaining = 12_000_000;

        public GeometryReport Run(SurfaceOverlapReport overlaps)
        {
            bool cameraValid = Finite(scene.ViewProjection) && scene.ViewProjection != default;
            if (!cameraValid)
                Issue("invalidCamera", null, "The view-projection matrix is zero or non-finite.",
                    "Set a finite camera matrix for this aspect ratio.");
            if (!ValidTexture(scene.Texture))
                Issue("invalidAtlas", null, "The scene atlas is missing or has invalid RGBA8 storage.",
                    "Load a complete atlas or use Atlas.White for an untextured scene.");
            for (_index = 0; _index < scene.Batches.Count; _index++)
            {
                _reported.Clear();
                if (_index >= MaxBatches || !InspectBatch(scene.Batches[_index], cameraValid))
                {
                    _incomplete = true;
                    Issue("scanLimit", null, "The scan stopped before this batch at the work limit.",
                        "Split large draws or inspect a smaller group of batches.", warning: true);
                    break;
                }
            }

            foreach (var overlap in overlaps.Overlaps)
            {
                _index = overlap.Second.Draw;
                _reported.Clear();
                Issue("overlappingFaces", overlap.Places[0].SecondInstance, overlap.Message, overlap.Fix, warning: true);
            }

            var ranked = _candidates.OrderByDescending(d => d.SubpixelTriangles)
                .ThenByDescending(d => d.Triangles).ThenByDescending(d => d.Bytes).ThenBy(d => d.Draw)
                .Take(MaxCandidates).ToArray();
            bool truncated = _inspected > MaxDraws || _errors + _warnings > MaxIssues || _candidates.Count > MaxCandidates
                || overlaps.Total > overlaps.Overlaps.Length || overlaps.Incomplete && !_incomplete;
            return new(width, height, scene.Batches.Count, _inspected, _triangles, _bytes, _visible, _tiny,
                Math.Round(_pixels, 4), _errors, _warnings, _incomplete, truncated, [.. _issues], [.. _draws], ranked)
                { Overlaps = overlaps.Overlaps };
        }

        private void Issue(string code, int? index, string message, string fix, bool warning = false)
        {
            // Summarize a repeated error once per draw, without allocating a message per element.
            if (!_reported.Add(code)) return;
            if (warning) _warnings++;
            else _errors++;
            if (_issues.Count == MaxIssues)
            {
                if (warning) return;
                // Keep actionable errors visible even if early batches filled the list with warnings.
                int lastWarning = _issues.FindLastIndex(issue => issue.Severity == "warning");
                if (lastWarning < 0) return;
                _issues.RemoveAt(lastWarning);
            }
            _issues.Add(new(code, warning ? "warning" : "error", _index, index, message, fix));
        }

        private long Buffer<T>(T[] array) where T : unmanaged
        {
            long bytes = array.LongLength * Unsafe.SizeOf<T>();
            if (_buffers.Add(array)) _bytes += bytes;
            return bytes;
        }

        private bool InspectBatch(Batch batch, bool cameraValid)
        {
            var (mesh, instances) = batch;
            if (mesh is { CpuCopyReadable: false })
            {
                Issue("droppedCpuCopy", null, "The mesh gave up its CPU copy, so its geometry was not inspected.",
                    "Audit before calling Mesh.DropCpuCopy, or pass it a reload function.", warning: true);
                return true;
            }
            if (mesh?.Vertices == null || mesh.Indices == null || instances == null)
            {
                Issue("missingBuffer", null, "Missing mesh, vertices, indices or instances.",
                    "Supply all three buffers or omit the batch.");
                return true;
            }
            var vertices = mesh.Vertices;
            var indices = mesh.Indices;
            if (indices.Length == 0 || instances.Length == 0) return true;
            bool overlay = batch.Passes.HasFlag(RenderPass.Overlay);
            bool world = (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0;
            bool sky = mesh.Surface == Surface.Sky && scene.Lighting.HasValue;
            long triangles = (indices.LongLength / 3) * instances.LongLength;
            int passes = (world ? 1 : 0) + (overlay ? 1 : 0);
            _remaining -= vertices.LongLength + indices.LongLength + instances.LongLength + triangles * passes;
            if (_remaining < 0) return false;

            int before = _errors;
            try { RenderGraph.ValidateMask(batch.Passes); }
            catch (ArgumentException ex)
            {
                Issue("invalidPasses", null, ex.Message, "Check the render pass mask on this batch.");
            }
            long bytes = Buffer(vertices) + Buffer(indices) + Buffer(instances);
            if (mesh.Maps is { } maps)
            {
                if (mesh.Uv1 != null) bytes += Buffer(mesh.Uv1);
                if (mesh.Uv1 is not { } secondary || secondary.Length < vertices.Length)
                    Issue("invalidUv1", null, "There are fewer secondary UVs than vertices.",
                        "Supply one UV1 pair per vertex, using zeroes for unused coordinates.");
                for (int i = 0; i < 5; i++)
                    if (maps[i] is { } map && !ValidTexture(map.Image))
                        Issue("invalidTexture", i, "A material texture slot has missing or invalid RGBA8 storage.",
                            "Restore its source image and rebuild the material texture.");
            }
            // ParticleEmitter stores origin, velocity, lifetime and bounce data in the instance
            // matrix. Even an all-zero slot is valid. Its vertex program constructs the quad.
            bool particles = mesh.Shading is { } material && ParticleEmitter.UsesParticleData(material.Shader);
            bool lit = world && !sky && (mesh.Material.HasValue || scene.Lighting.HasValue);
            CheckVertices(mesh, lit);
            CheckTriangles(vertices, indices, mesh.VertexStore.Morphs);

            // A batch may be submitted to both the world and HUD. Validate and count
            // shared storage once, then measure the two different projections separately.
            for (int i = 0; i < instances.Length; i++)
            {
                ref readonly var instance = ref instances[i];
                var model = instance.Model;
                // Plants keep a number of the game's in the last place.
                if (batch.Resident != null) model.M44 = 1;
                if (!Finite(instance.Color))
                    Issue("invalidTint", i, "Instance tint contains a non-finite component.",
                        "Replace non-finite color values before submission.");
                if (particles)
                {
                    if (!Finite(model))
                        Issue("invalidParticle", i, "Non-finite particle parameters.",
                            "Check the spawn point, velocity, lifetime and collision response.");
                }
                // Styled HUD items keep corners, radii and borders in the matrix.
                else if (mesh.Ui != null ? !Finite(model) : !ValidTransform(model, lit))
                {
                    Issue("invalidTransform", i, "Instance transform is non-finite, zero or invalid for lighting.",
                        "Rebuild the model matrix with finite values and nonzero scales for lit surfaces.");
                }
            }

            if (world) Measure(batch, bytes, triangles, before, cameraValid && !particles, sky, overlay: false);
            if (overlay) Measure(batch, bytes, triangles, before, true, false, overlay: true);
            return true;
        }

        private void Measure(Batch batch, long bytes, long triangles, int before,
            bool cameraValid, bool sky, bool overlay)
        {
            var (mesh, instances) = batch;
            var vertices = mesh.Skin?.Deformed() ?? mesh.Vertices;
            var indices = mesh.Indices;
            var view = overlay ? Matrix4x4.Identity : scene.ViewProjection;
            double pixels = 0;
            long visible = 0, tiny = 0;
            for (int i = 0; cameraValid && i < instances.Length; i++)
            {
                var model = instances[i].Model;
                if (batch.Resident != null) model.M44 = 1;
                var transform = model * view;
                for (int j = 0; j + 2 < indices.Length; j += 3)
                {
                    uint a = indices[j], b = indices[j + 1], c = indices[j + 2];
                    if (a >= vertices.Length || b >= vertices.Length || c >= vertices.Length) continue;
                    var p = Project(vertices[a].Position, transform, sky);
                    var q = Project(vertices[b].Position, transform, sky);
                    var r = Project(vertices[c].Position, transform, sky);
                    if (!Finite(p) || !Finite(q) || !Finite(r))
                    {
                        Issue("invalidProjection", i, "Instance produced non-finite clip coordinates.",
                            "Check vertex positions, model scale and camera range.");
                        continue;
                    }
                    int x = Outside(p), y = Outside(q), z = Outside(r);
                    if ((x & y & z) != 0) continue;
                    bool inside = (x | y | z) == 0;
                    double area = (inside ? Area(p, q, r) : ClipArea(p, q, r)) * width * height / 8;
                    pixels += area;
                    if (!inside || area <= 0) continue;
                    visible++;
                    if (area < 1) tiny++;
                }
            }
            bool candidate = !sky && !overlay && _errors == before && tiny >= 32 && tiny * 4 >= visible;
            var draw = new GeometryDraw(_index, instances.Length, triangles, bytes, visible, tiny,
                Math.Round(pixels, 4), candidate
                    ? "Simplify interior triangles or switch to a lower-detail mesh at this distance. Compare the silhouette at the same camera and resolution."
                    : null, overlay);
            if (candidate) _candidates.Add(draw);
            if (_draws.Count < MaxDraws) _draws.Add(draw);
            _inspected++;
            _triangles += triangles;
            _pixels += pixels;
            _visible += visible;
            _tiny += tiny;
        }

        private void CheckVertices(Mesh mesh, bool lit)
        {
            for (int i = 0; i < mesh.Vertices.Length; i++)
            {
                ref readonly var v = ref mesh.Vertices[i];
                if (!Finite(new Vector4(v.Position, 1)))
                    Issue("invalidPosition", i, "Vertex position contains a non-finite coordinate.",
                        "Repair the vertex position or its deformation inputs.");
                if (!Finite(v.Color))
                    Issue("invalidColor", i, "Vertex color contains a non-finite component.",
                        "Replace non-finite vertex colors with finite linear values.");
                if (!Finite(v.UV) || mesh.Maps != null && mesh.Uv1 is { } uv && i < uv.Length && !Finite(uv[i]))
                    Issue("invalidUv", i, "Vertex texture coordinates are non-finite.",
                        "Rebuild UV coordinates for the affected vertex.");
                float length = v.Normal.LengthSquared();
                if (!float.IsFinite(length) || length == 0 && lit)
                    Issue("invalidNormal", i, "Vertex normal is non-finite or missing on a lit surface.",
                        "Generate finite unit normals after removing zero-area faces.");
                else if (length != 0 && length is < .9025f or > 1.1025f)
                    Issue("normalLength", i, "Vertex normal length differs from one by over five percent.",
                        "Normalize nonzero vertex normals.", warning: true);
            }
        }

        // A mesh that keeps its triangles while its vertices move folds some of them flat at the seam to a coarser neighbor. They open again.
        private void CheckTriangles(Vertex[] vertices, uint[] indices, bool morphs)
        {
            if (indices.Length % 3 != 0)
                Issue("incompleteTriangle", indices.Length / 3 * 3, "Index buffer ends with a partial triangle.",
                    "Provide three indices per triangle.");
            for (int i = 0; i < indices.Length; i++)
            {
                if (indices[i] >= vertices.Length)
                    Issue("invalidIndex", i, "Index buffer refers outside the vertex buffer.",
                        "Remap indices after removing or merging vertices.");
                if (i % 3 != 2) continue;
                uint a = indices[i - 2], b = indices[i - 1], c = indices[i];
                if (a >= vertices.Length || b >= vertices.Length || c >= vertices.Length) continue;
                var p = vertices[a].Position;
                if (!morphs && Geometry.Degenerate(p, vertices[b].Position, vertices[c].Position))
                    Issue("degenerateTriangle", i / 3, "Triangle has zero object-space area.",
                        "Remove collinear corners. For static meshes, use Geometry.RemoveDegenerateTriangles.", warning: true);
            }
        }
    }

    private static bool ValidTexture(Atlas? image) => image is { Width: > 0 and <= 8192, Height: > 0 and <= 8192 }
        && image.Complete;
    private static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);
    private static bool Finite(Vector4 v) => Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v));
    private static bool Finite(in Matrix4x4 m) => m.IsIdentity ||
        Finite(new Vector4(m.M11, m.M12, m.M13, m.M14)) && Finite(new Vector4(m.M21, m.M22, m.M23, m.M24)) &&
        Finite(new Vector4(m.M31, m.M32, m.M33, m.M34)) && Finite(new Vector4(m.M41, m.M42, m.M43, m.M44));

    private static bool ValidTransform(in Matrix4x4 m, bool lit)
    {
        // An object held in camera space carries the rounding of the inverted camera in its last element.
        if (!Finite(m) || lit && (m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || Math.Abs(m.M44 - 1) > 1e-5f)) return false;
        float determinant = m.GetDeterminant();
        if (!float.IsFinite(determinant)) return false;
        if (determinant != 0) return true;
        // A flat XY sprite can intentionally zero its unused Z scale.
        return !lit && m.M44 == 1 && m.M31 == 0 && m.M32 == 0 && m.M33 == 0 &&
            Vector3.Cross(new(m.M11, m.M12, m.M13), new(m.M21, m.M22, m.M23)) != Vector3.Zero;
    }

    private static Vector4 Project(Vector3 p, in Matrix4x4 transform, bool sky)
    {
        var clip = Vector4.Transform(p, transform);
        if (sky) clip.Z = clip.W;
        return clip;
    }

    private static int Outside(Vector4 p) => (p.X < -p.W ? 1 : 0) | (p.X > p.W ? 2 : 0)
        | (p.Y < -p.W ? 4 : 0) | (p.Y > p.W ? 8 : 0) | (p.Z < 0 ? 16 : 0) | (p.Z > p.W ? 32 : 0);

    // Twice the NDC area. The caller converts to pixels with width * height / 8.
    private static double Area(Vector4 p, Vector4 q, Vector4 r)
    {
        if (p.W <= 0 || q.W <= 0 || r.W <= 0) return 0;
        double x = (double)p.X / p.W, y = (double)p.Y / p.W;
        return Math.Abs(((double)q.X / q.W - x) * ((double)r.Y / r.W - y)
                      - ((double)q.Y / q.W - y) * ((double)r.X / r.W - x));
    }

    // Sutherland-Hodgman clipping in homogeneous space keeps triangles crossing the eye plane
    // from generating huge screen areas. Each plane can add at most one vertex to a convex polygon.
    private static double ClipArea(Vector4 p, Vector4 q, Vector4 r)
    {
        Span<Vector4> polygon = stackalloc Vector4[11], next = stackalloc Vector4[11];
        polygon[0] = p;
        polygon[1] = q;
        polygon[2] = r;
        int count = 3;
        for (int plane = 0; plane < 6; plane++)
        {
            int written = 0;
            var last = polygon[count - 1];
            double a = Distance(last, plane);
            for (int i = 0; i < count; i++)
            {
                var current = polygon[i];
                double b = Distance(current, plane);
                if (a * b < 0)
                {
                    // Compute both weights directly. Subtracting a rounded weight from 1
                    // loses the intersection when one endpoint lies very far outside.
                    double u = b / (b - a), v = a / (a - b);
                    next[written++] = new((float)(u * last.X + v * current.X), (float)(u * last.Y + v * current.Y),
                        (float)(u * last.Z + v * current.Z), (float)(u * last.W + v * current.W));
                }
                if (b >= 0) next[written++] = current;
                if (written > 9) return 0; // Degenerate polygon after rounding at extreme scales.
                last = current;
                a = b;
            }
            if (written < 3) return 0;
            count = written;
            var swap = polygon;
            polygon = next;
            next = swap;
        }
        double area = 0;
        for (int i = 2; i < count; i++) area += Area(polygon[0], polygon[i - 1], polygon[i]);
        return Math.Min(8, area);

        static double Distance(Vector4 v, int plane) => plane switch
        {
            0 => (double)v.W + v.X, 1 => (double)v.W - v.X,
            2 => (double)v.W + v.Y, 3 => (double)v.W - v.Y,
            4 => v.Z, _ => (double)v.W - v.Z
        };
    }
}
