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
    public static Mesh[] Load(string name) => name == "mirror" ? Loaded.GetOrAdd("glass", static _ => Glass(Read("mirror"))) : Read(name);

    /// <summary>Polished glass shows every step of a compressed picture, so the pane of the mirror gets a plain material.</summary>
    private static Mesh[] Glass(Mesh[] parts)
    {
        var mesh = parts[0];
        var pane = new List<uint>();
        var frame = new List<uint>();
        foreach (var t in mesh.Indices.Chunk(3)) (t.All(i => mesh.Vertices[i].UV is { X: > .512f and < .985f, Y: > .24f and < .985f }) ? pane : frame).AddRange(t);
        return [new(mesh.Vertices, [.. frame]) { Material = mesh.Material, Uv1 = mesh.Uv1, Maps = mesh.Maps },
            new(mesh.Vertices, [.. pane]) { Material = new(new(.62f, .6f, .55f, 1), 1, .16f), Uv1 = mesh.Uv1 }];
    }

    private static Mesh[] Read(string name) => Loaded.GetOrAdd(name, static name =>
    {
        static TextureMap? Fine(TextureMap? map) => map == null ? null : map with { Anisotropy = 8 };
        return [.. Assets.Load(typeof(ProjectGame).Assembly).Scene(name).Primitives.Select(p => p.Mesh.Maps is not { } maps ? p.Mesh
            : new Mesh(p.Mesh.Vertices, p.Mesh.Indices)
            {
                Material = p.Mesh.Material, Uv1 = p.Mesh.Uv1,
                Maps = maps with { BaseColor = Fine(maps.BaseColor), Normal = Fine(maps.Normal), MetallicRoughness = Fine(maps.MetallicRoughness), Occlusion = Fine(maps.Occlusion) }
            })];
    });
}
