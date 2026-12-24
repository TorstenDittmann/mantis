using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The scanned materials, stones and people in Assets/Scans. ASSETS.md names their sources, and Art/scans.py makes them.
/// They are read when something is first drawn, so a headless run never decodes a picture.
/// </summary>
internal static class Scans
{
    private static readonly ConcurrentDictionary<string, Atlas> Pictures = new();
    private static readonly ConcurrentDictionary<string, ModelScene> Scenes = new();

    public static ModelScene Scene(string name) => Scenes.GetOrAdd(name, static name => Files("scenes", name).Scene(name));
    public static SkinnedModel Rig(string name) => Files("rigs", name).Rig(name);
    public static Mesh Prop(string name) => Scene("props").Primitives.Single(p => p.MeshName == name).Mesh;

    // `mantis prepare` owns the manifest, so these files have one of their own.
    private static Assets Files(string kind, string name)
    {
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"" + kind + "\":{\"" + name + "\":\"Scans/" + name + ".glb\"}}"));
        return Assets.Load(manifest, Open);
    }

    private static Stream? Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path);

    private static Atlas Picture(string name) => Pictures.GetOrAdd(name, static name =>
    {
        using var file = Open($"Scans/{name}.jpg") ?? throw new FileNotFoundException(name);
        return Assets.ReadJpeg(file);
    });

    /// <summary>A photographed ground with the height of its detail in alpha.</summary>
    public static TextureMap Ground(string name) => new(WithAlpha(name, "-height"), Anisotropy: 8);

    /// <summary>
    /// Sprays and single leaves in four rows of four: maple, birch, cherry, then needles and blossom. The leaves are
    /// nearly grey, because the plant and the season give them their color.
    /// </summary>
    public static SurfaceMaps Foliage { get; } = new(BaseColor: new(WithAlpha("foliage", "-alpha"), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .4f, DoubleSided: true);

    /// <summary>A material with color, relief, and occlusion and roughness.</summary>
    public static SurfaceMaps Solid(string name, bool worn = true)
    {
        var orm = worn ? new TextureMap(Picture(name + "-orm")) : null;
        return new(new(Picture(name), Anisotropy: 8), new(Picture(name + "-normal"), Anisotropy: 4), orm, orm);
    }

    private static Atlas WithAlpha(string name, string kind)
    {
        Atlas color = Picture(name), detail = Picture(name + kind);
        int step = color.Width / detail.Width;
        var pixels = (byte[])color.Pixels.Clone();
        for (int y = 0, i = 3; y < color.Height; y++)
            for (int x = 0; x < color.Width; x++, i += 4) pixels[i] = detail.Pixels[(y / step * detail.Width + x / step) * 4];
        return new(color.Width, color.Height, pixels);
    }
}
