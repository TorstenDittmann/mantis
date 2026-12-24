using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Files that no manifest names, because `mantis prepare` owns the manifest. The large scenes are loaded when they are
/// first drawn, so a headless run never decodes a texture.
/// </summary>
internal static class Scenes
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();

    public static ModelScene Load(string name) => Loaded.GetOrAdd(name, static name => Files("scenes", name).Scene(name));
    public static SkinnedModel Rig(string name) => Files("rigs", name).Rig(name);

    private static Assets Files(string kind, string name)
    {
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"" + kind + "\":{\"" + name + "\":\"" + name + ".glb\"}}"));
        return Assets.Load(manifest, Open);
    }

    private static Stream? Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path);

    private static readonly ConcurrentDictionary<string, TextureMap> Grounds = new();

    /// <summary>A photographed ground with the height of its detail in alpha.</summary>
    public static TextureMap Ground(string name) => Grounds.GetOrAdd(name, Read);

    private static TextureMap Read(string name)
    {
        using Stream color = Open(name + ".jpg")!, detail = Open(name + "-height.jpg")!;
        Atlas a = Assets.ReadJpeg(color), b = Assets.ReadJpeg(detail);
        int step = a.Width / b.Width;
        for (int y = 0, i = 3; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++, i += 4) a.Pixels[i] = b.Pixels[(y / step * b.Width + x / step) * 4];
        return new(a, Anisotropy: 8);
    }
}
