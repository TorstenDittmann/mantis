using System.Runtime.CompilerServices;

namespace Mantis.TestSupport;

/// <summary>Paths in the engine checkout that the smoke scripts share.</summary>
public static class Repo
{
    public static string Root { get; } = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", ".."));
    public static string Tests => Path.Combine(Root, "tests");
    /// <summary>The target framework every project builds for, read from Directory.Build.props.</summary>
    public static string TargetFramework { get; } =
        System.Xml.Linq.XDocument.Load(Path.Combine(Root, "Directory.Build.props")).Descendants("TargetFramework").First().Value;

    public static string Cli => Path.Combine(Root, "src", "Mantis.Cli", "bin", "Release", TargetFramework, "mantis.dll");

    private static string Here([CallerFilePath] string path = "") => path;
}
