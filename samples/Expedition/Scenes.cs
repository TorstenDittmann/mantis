using System.Collections.Concurrent;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Files that no manifest names, because `mantis prepare` owns the manifest. Pictures are read when they are first drawn, so
/// a headless run never decodes one.
/// </summary>
internal static class Scenes
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();
    private static readonly ConcurrentDictionary<string, TextureMap> Pictures = new();

    public static ModelScene Load(string name) => Loaded.GetOrAdd(name, static name => Files("scenes", name).Scene(name));
    public static SkinnedModel Rig(string name) => Files("rigs", name).Rig(name);

    private static Assets Files(string kind, string name)
    {
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"" + kind + "\":{\"" + name + "\":\"" + name + ".glb\"}}"));
        return Assets.Load(manifest, Open);
    }

    public static Stream? Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path);

    /// <summary>A picture of the climber.</summary>
    public static TextureMap Look(string file) => Pictures.GetOrAdd(file, static file =>
    {
        using var stream = Open("look/" + file)!;
        var sheet = file.EndsWith(".png", StringComparison.Ordinal) ? Assets.ReadPng(stream) : Assets.ReadJpeg(stream);
        if (file == "skin.jpg" && sheet is { Width: 2048, Height: 2048 }) Portrait.Skin(sheet);
        if (file == "eyes.jpg" && sheet is { Width: 1024, Height: 1024 }) Portrait.Eyes(sheet);
        return new(sheet, Anisotropy: 8);
    });

    /// <summary>A picture in a file of its own.</summary>
    public static TextureMap Picture(string file)
    {
        using var stream = Open(file)!;
        return new(Assets.ReadJpeg(stream), Anisotropy: 8);
    }

    /// <summary>A photographed ground with the height of its detail in alpha.</summary>
    public static TextureMap Ground(string name)
    {
        using Stream color = Open(name + ".jpg")!, detail = Open(name + "-height.jpg")!;
        Atlas a = Assets.ReadJpeg(color), b = Assets.ReadJpeg(detail);
        int step = a.Width / b.Width;
        for (int y = 0, i = 3; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++, i += 4) a.Pixels[i] = b.Pixels[(y / step * b.Width + x / step) * 4];
        return new(a, Anisotropy: 8);
    }
}
