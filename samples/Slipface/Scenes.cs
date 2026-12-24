using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Files that no manifest names, because `mantis prepare` owns the manifest. They are read when the first picture needs them.</summary>
internal static class Scenes
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();

    public static Stream? Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path);

    /// <summary>One material of one part of a model.</summary>
    public static Mesh Part(string file, string name) => Load(file).Primitives.Single(p => p.MeshName == name).Mesh;

    public static bool Has(string file, string name) => Load(file).Primitives.Any(p => p.MeshName == name);

    private static ModelScene Load(string file) => Loaded.GetOrAdd(file, static name =>
    {
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"scenes\":{\"" + name + "\":\"" + name + ".glb\"}}"));
        return Assets.Load(manifest, Open).Scene(name);
    });

    /// <summary>A scan with the height of its detail in alpha.</summary>
    public static TextureMap Ground(string name)
    {
        using Stream color = Open(name + ".jpg")!, detail = Open(name + "-height.jpg")!;
        Atlas a = Assets.ReadJpeg(color), b = Assets.ReadJpeg(detail);
        for (int i = 0; i < a.Pixels.Length; i += 4) a.Pixels[i + 3] = b.Pixels[i];
        return new(a, Anisotropy: 8);
    }
}
