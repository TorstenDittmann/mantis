using Mantis.Rendering;

namespace Mantis.Graphics;

// Measurement only: name the main opaque pass's draws by surface shader, report their counts, and leave
// chosen groups out so their GPU cost shows as the difference. MANTIS_OPAQUE_GROUPS=1 prints the groups to
// standard error once per frame. MANTIS_OPAQUE_SKIP=a,b leaves those groups out of the main opaque pass.
public partial class GpuHost
{
    private static readonly bool PrintGroups = Environment.GetEnvironmentVariable("MANTIS_OPAQUE_GROUPS") == "1";
    private static readonly HashSet<string> SkippedGroups =
        [.. (Environment.GetEnvironmentVariable("MANTIS_OPAQUE_SKIP") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
    private static bool BreakdownOn => PrintGroups || SkippedGroups.Count > 0;
    private readonly Dictionary<string, (int Draws, long Instances, long Triangles, long Vertices)> _opaqueGroups = [];

    private static string OpaqueGroup(Mesh mesh)
    {
        string name = mesh.Shading?.Shader.Name ?? (mesh.Material.HasValue ? "pbr" : mesh.Surface.ToString().ToLowerInvariant());
        return mesh.Maps != null ? name + "+maps" : name;
    }

    private static bool SkipOpaque(string group) => SkippedGroups.Contains(group) || SkippedGroups.Contains("all");

    private void CountOpaque(string group, int draws, long instances, long triangles, long vertices)
    {
        var (d, i, t, v) = _opaqueGroups.GetValueOrDefault(group);
        _opaqueGroups[group] = (d + draws, i + instances, t + triangles, v + vertices);
    }

    private void ReportOpaque()
    {
        if (PrintGroups)
            foreach (var (name, (draws, instances, triangles, vertices)) in _opaqueGroups.OrderByDescending(g => g.Value.Triangles))
                Console.Error.WriteLine($"OPAQUE {name} draws {draws} instances {instances} triangles {triangles} vertices {vertices}");
        _opaqueGroups.Clear();
    }
}
