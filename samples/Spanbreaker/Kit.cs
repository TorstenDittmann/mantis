using System.Reflection;

namespace MantisProject;

/// <summary>The race's own fonts, livery shader and sounds, next to the film's assets in the same assembly.</summary>
internal static class Kit
{
    private static readonly Assembly Home = typeof(ProjectGame).Assembly;
    private static readonly Dictionary<string, string> Names =
        Home.GetManifestResourceNames().ToDictionary(n => n.Replace('\\', '/'), StringComparer.Ordinal);

    public static Stream? Open(string path) => Names.TryGetValue(path, out string? name) ? Home.GetManifestResourceStream(name) : null;

    private static Assets? _assets;
    public static Assets Assets
    {
        get
        {
            if (_assets != null) return _assets;
            using var manifest = Open("Race/manifest.json")!;
            return _assets = Assets.Load(manifest, path => Open("Race/" + path));
        }
    }
}
