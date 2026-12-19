using System.Runtime.CompilerServices;

namespace Mantis.TestSupport;

/// <summary>Paths in the engine checkout that the smoke scripts share.</summary>
public static class Repo
{
    public static string Root { get; } = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", ".."));
    public static string Tests => Path.Combine(Root, "tests");
    public static string Cli => Path.Combine(Root, "src", "Mantis.Cli", "bin", "Release", "net11.0", "mantis.dll");

    private static string Here([CallerFilePath] string path = "") => path;
}
