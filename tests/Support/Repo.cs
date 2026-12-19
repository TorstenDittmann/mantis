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

    public static string Desktop => Path.Combine(Root, "src", "Mantis.Desktop", "bin", "Release", TargetFramework, "Mantis.Desktop.dll");

    /// <summary>The command that runs this script again, for steps that rerun it in another environment, such as under xvfb-run.</summary>
    public static string[] Self
    {
        get
        {
            var process = Environment.ProcessPath!;
            return Path.GetFileNameWithoutExtension(process) == "dotnet" ? [process, Environment.GetCommandLineArgs()[0]] : [process];
        }
    }

    private static string Here([CallerFilePath] string path = "") => path;
}
