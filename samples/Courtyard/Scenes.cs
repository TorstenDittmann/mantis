using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The large scenes that only the picture needs. Each is loaded on its own when it is first drawn, so a headless
/// run never decodes a texture and every scene has the loader's whole image budget.
/// </summary>
internal static class Scenes
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();

    public static ModelScene Load(string name) => Loaded.GetOrAdd(name, static name =>
    {
        var assembly = typeof(ProjectGame).Assembly;
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"scenes\":{\"" + name + "\":\"" + name + ".glb\"}}"));
        return Assets.Load(manifest, path =>
        {
            var file = assembly.GetManifestResourceNames().FirstOrDefault(n => n.Replace('\\', '/') == "Assets/" + path);
            return file == null ? null : assembly.GetManifestResourceStream(file);
        }).Scene(name);
    });
}
