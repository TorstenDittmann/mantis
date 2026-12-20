using Mantis.Rendering;
using System.Numerics;

namespace Mantis.Graphics;

// Measurement only: name the main opaque pass's draws by surface shader, report their counts, and leave
// chosen groups out so their GPU cost shows as the difference. MANTIS_OPAQUE_GROUPS=1 prints the groups to
// standard error once per frame. MANTIS_OPAQUE_SKIP=a,b leaves those groups out of the main opaque pass.
public partial class GpuHost
{
    private static readonly bool PrintGroups = Environment.GetEnvironmentVariable("MANTIS_OPAQUE_GROUPS") == "1";
    private static readonly HashSet<string> SkippedGroups =
        [.. (Environment.GetEnvironmentVariable("MANTIS_OPAQUE_SKIP") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
    private static bool BreakdownOn => PrintGroups || PrintDetail || SkippedGroups.Count > 0;
    private readonly Dictionary<string, (int Draws, long Instances, long Triangles, long Vertices)> _opaqueGroups = [];

    private static string OpaqueGroup(Mesh mesh)
    {
        string name = mesh.Shading?.Shader.Name ?? (mesh.Material.HasValue ? "pbr" : mesh.Surface.ToString().ToLowerInvariant());
        return mesh.Maps != null ? name + "+maps" : name;
    }

    private static readonly bool PrintDetail = Environment.GetEnvironmentVariable("MANTIS_OPAQUE_GROUPS") == "2";
    private readonly Dictionary<string, long[]> _opaqueDetail = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vertex[], float[]> LocalSpheres = new();

    // Measurement only: of the instances a draw covers, count those whose bounding sphere is in front of the
    // camera and inside the screen, and sort their triangles by the screen area each one would cover.
    // Buckets: [drawn, onScreen, trisDrawn, trisOnScreen, tris <0.25px, <1px, <4px, <16px, >=16px].
    private void DetailOpaque(string group, Mesh mesh, Instance[] instances, int first, int count, in Matrix4x4 viewProjection)
    {
        if (!PrintDetail) return;
        var sphere = LocalSpheres.GetValue(mesh.Vertices, static v =>
        {
            var min = new System.Numerics.Vector3(float.MaxValue); var max = -min;
            foreach (var vertex in v) { min = System.Numerics.Vector3.Min(min, vertex.Position); max = System.Numerics.Vector3.Max(max, vertex.Position); }
            var c = (min + max) / 2;
            return [c.X, c.Y, c.Z, (max - min).Length() / 2];
        });
        long tris = mesh.Indices.Length / 3;
        string key = $"{group} meshTris {tris} verts {mesh.Vertices.Length} {MeshShape(mesh)}";
        if (!_opaqueDetail.TryGetValue(key, out var d)) _opaqueDetail[key] = d = new long[9];
        for (int i = first; i < first + count; i++)
        {
            var m = instances[i].Model;
            var center = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(sphere[0], sphere[1], sphere[2]), m);
            float scale = MathF.Max(new System.Numerics.Vector3(m.M11, m.M12, m.M13).Length(),
                MathF.Max(new System.Numerics.Vector3(m.M21, m.M22, m.M23).Length(), new System.Numerics.Vector3(m.M31, m.M32, m.M33).Length()));
            float radius = sphere[3] * scale;
            d[0]++; d[2] += tris;
            var clip = System.Numerics.Vector4.Transform(new System.Numerics.Vector4(center, 1), viewProjection);
            float w = clip.W;
            if (w + radius <= 0) continue;
            // Pixels per world unit at the sphere's distance, from the projection's vertical scale.
            float near = MathF.Max(w - radius, .05f);
            float rPix = radius * Height * .5f * new System.Numerics.Vector3(viewProjection.M12, viewProjection.M22, viewProjection.M32).Length() / near;
            float sx = clip.X / MathF.Max(w, .05f) * Width * .5f, sy = clip.Y / MathF.Max(w, .05f) * Height * .5f;
            if (w > 0 && (MathF.Abs(sx) > Width * .5f + rPix || MathF.Abs(sy) > Height * .5f + rPix)) continue;
            d[1]++; d[3] += tris;
            // About half the triangles face the camera; they share the sphere's projected disc.
            float area = MathF.PI * rPix * rPix / MathF.Max(tris * .5f, 1);
            d[area < .25f ? 4 : area < 1 ? 5 : area < 4 ? 6 : area < 16 ? 7 : 8] += tris;
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<uint[], string> Shapes = new();

    // Measurement only: the share of vertices whose position, normal and UVs repeat another vertex's exactly, and the
    // vertex shader runs per triangle with a 32-entry FIFO post-transform cache (ACMR; 0.5 to 0.7 is good, 3 is no reuse).
    private static string MeshShape(Mesh mesh) => Shapes.GetValue(mesh.Indices, _ =>
    {
        var seen = new HashSet<Vertex>();
        int repeats = 0;
        foreach (var v in mesh.Vertices) if (!seen.Add(v)) repeats++;
        var used = new HashSet<uint>(IndexOrder.For(mesh));
        var positions = new HashSet<Vector3>();
        foreach (var v in mesh.Vertices) positions.Add(v.Position);
        var fifo = new Queue<uint>(); var inCache = new HashSet<uint>();
        long misses = 0;
        foreach (uint i in IndexOrder.For(mesh))
        {
            if (inCache.Contains(i)) continue;
            misses++;
            fifo.Enqueue(i); inCache.Add(i);
            if (fifo.Count > 32) inCache.Remove(fifo.Dequeue());
        }
        return $"identicalVerts {repeats} uniquePositions {positions.Count} usedVerts {used.Count} acmr {misses / (mesh.Indices.Length / 3.0):0.00}";
    });

    private static bool SkipOpaque(string group) => SkippedGroups.Contains(group) || SkippedGroups.Contains("all");

    private void CountOpaque(string group, int draws, long instances, long triangles, long vertices)
    {
        var (d, i, t, v) = _opaqueGroups.GetValueOrDefault(group);
        _opaqueGroups[group] = (d + draws, i + instances, t + triangles, v + vertices);
    }

    private void ReportOpaque()
    {
        if (PrintGroups || PrintDetail)
            foreach (var (name, (draws, instances, triangles, vertices)) in _opaqueGroups.OrderByDescending(g => g.Value.Triangles))
                Console.Error.WriteLine($"OPAQUE {name} draws {draws} instances {instances} triangles {triangles} vertices {vertices}");
        _opaqueGroups.Clear();
        if (PrintDetail)
            foreach (var (name, d) in _opaqueDetail.OrderByDescending(g => g.Value[2]))
                Console.Error.WriteLine($"DETAIL {name} drawn {d[0]} onScreen {d[1]} trisDrawn {d[2]} trisOnScreen {d[3]} " +
                    $"triAreaPx <.25 {d[4]} <1 {d[5]} <4 {d[6]} <16 {d[7]} >=16 {d[8]}");
        _opaqueDetail.Clear();
    }
}
