using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The models that Art/ builds. Each file loads when it is first drawn, so a headless run never decodes a picture.</summary>
internal static class Scenes
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();

    public static ModelScene Boat => Load("boat");
    public static ModelScene Harbour => Load("harbour");

    /// <summary>The meshes of one node of the harbour, one for each material.</summary>
    public static Mesh[] Part(string node)
    {
        var scene = Harbour;
        Mesh[] found = [.. scene.Primitives.Where(p => scene.Nodes[p.NodeIndex].Name == node).Select(p => p.Mesh)];
        return found.Length > 0 ? found : throw new InvalidOperationException($"harbour.glb has no node named {node}. Run Art/harbour.py.");
    }

    private static ModelScene Load(string name) => Loaded.GetOrAdd(name, static name =>
    {
        var assembly = typeof(ProjectGame).Assembly;
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"scenes\":{\"" + name + "\":\"" + name + ".glb\"}}"));
        return Assets.Load(manifest, path => Assets.Open(assembly, path)).Scene(name);
    });
}
