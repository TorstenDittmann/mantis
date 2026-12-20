using System.Xml.Linq;

namespace Mantis.Cli;

/// <summary>
/// A game-owned host: an executable project that runs its own loop on Mantis.Native's LoopHost, such as
/// samples/Picket. mantis export publishes it in place of the generated desktop host.
/// </summary>
internal static class OwnedHost
{
    /// <summary>The directory's one executable project that references Mantis.Native, or null when there is none.</summary>
    public static string? Find(string directory)
    {
        if (!Directory.Exists(directory)) return null;
        var projects = Directory.GetFiles(directory, "*.csproj");
        if (projects.Length == 0) return null;
        if (projects.Length > 1)
            throw new ArgumentException($"Expected one project file in '{directory}', found {projects.Length}.");
        var doc = XDocument.Load(projects[0]);
        string? output = Property(doc, "OutputType");
        if (!string.Equals(output, "Exe", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(output, "WinExe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"'{Path.GetFileName(projects[0])}' is not an executable. A game-owned host sets <OutputType>Exe</OutputType>.");
        bool native = doc.Descendants().Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference")
            .Any(e => (e.Attribute("Include")?.Value ?? "").Contains("Mantis.Native", StringComparison.Ordinal));
        if (!native)
            throw new ArgumentException($"'{Path.GetFileName(projects[0])}' does not reference Mantis.Native. Export a Game.csproj project or a LoopHost executable.");
        return projects[0];
    }

    /// <summary>The executable's name: AssemblyName, or the project file's name.</summary>
    public static string AssemblyName(string project) =>
        Property(XDocument.Load(project), "AssemblyName") ?? Path.GetFileNameWithoutExtension(project);

    private static string? Property(XDocument doc, string name) =>
        doc.Descendants().Where(e => e.Name.LocalName == name).Select(e => e.Value.Trim()).LastOrDefault(v => v.Length > 0);
}
