using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The scanned models that only the picture needs. Each is a file of its own and is loaded when it is first drawn, so a
/// headless run never decodes a texture and every model has the loader's whole image budget.
/// </summary>
internal static class Scenes
{
    private static readonly ConcurrentDictionary<string, Mesh[]> Loaded = new();

    /// <summary>Read many models at once, on as many cores as there are.</summary>
    public static void Prepare(IEnumerable<string> names) => Parallel.ForEach(names.Distinct().ToArray(), name => Load(name));

    /// <summary>The parts of a model, one for each of its materials.</summary>
    public static Mesh[] Load(string name) => Loaded.GetOrAdd(name, static name =>
    {
        var assembly = typeof(ProjectGame).Assembly;
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"scenes\":{\"" + name + "\":\"props/" + name + ".glb\"}}"));
        static TextureMap? Fine(TextureMap? map) => map == null ? null : map with { Anisotropy = 8 };
        return [.. Assets.Load(manifest, path => Assets.Open(assembly, path)).Scene(name).Primitives.Select(p => p.Mesh.Maps is not { } maps ? p.Mesh
            : new Mesh(p.Mesh.Vertices, p.Mesh.Indices)
            {
                Material = p.Mesh.Material, Uv1 = p.Mesh.Uv1,
                Maps = maps with { BaseColor = Fine(maps.BaseColor), Normal = Fine(maps.Normal), MetallicRoughness = Fine(maps.MetallicRoughness), Occlusion = Fine(maps.Occlusion) }
            })];
    });
}
