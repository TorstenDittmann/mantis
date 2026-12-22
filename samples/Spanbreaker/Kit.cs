using System.Reflection;

namespace MantisProject;

/// <summary>The race's own fonts, livery shader and sounds, next to the film's assets in the same assembly.</summary>
internal static class Kit
{
    private static readonly Assembly Home = typeof(ProjectGame).Assembly;

    /// <summary>Open a file of the race, or one of the film.</summary>
    public static Stream? Open(string path) => Assets.Open(Home, "Race/" + path) ?? Assets.Open(Home, path);

    private static Assets? _own;
    public static Assets Own
    {
        get
        {
            if (_own != null) return _own;
            using var manifest = Assets.Open(Home, "Race/manifest.json")!;
            return _own = Assets.Load(manifest, path => Assets.Open(Home, "Race/" + path));
        }
    }
}
