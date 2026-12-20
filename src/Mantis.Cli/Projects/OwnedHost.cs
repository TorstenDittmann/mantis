using System.Text.Json;
using System.Xml.Linq;
using Mantis.Game;

namespace Mantis.Cli;

/// <summary>
/// A game-owned host: an executable project that runs its own loop on Mantis.Native's LoopHost, such as
/// samples/Picket. mantis prepare and finishes treat it like a Game project, mantis check validates its assets
/// without building or running it, mantis play --watch runs it with --reload, and mantis export publishes it in
/// place of the generated desktop host.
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

    /// <summary>The framework the project builds for: its TargetFramework, or the engine's.</summary>
    public static string Framework(string project) =>
        Property(XDocument.Load(project), "TargetFramework") ?? GameProject.Framework;

    private static string? Property(XDocument doc, string name) =>
        doc.Descendants().Where(e => e.Name.LocalName == name).Select(e => e.Value.Trim()).LastOrDefault(v => v.Length > 0);

    /// <summary>
    /// Validate a game-owned host's assets without building or running its loop: prepared assets must be current,
    /// the manifest and every file it names must load as the game would load them, every group in
    /// Assets/packs.json must load, and the packs an export would write must read back.
    /// </summary>
    public static int Check(string root, string project, TextWriter output, CancellationToken token)
    {
        string? prepared = AssetPrep.CheckPrepared(root, null, token);
        string folder = Path.Combine(root, "Assets");
        if (!File.Exists(Path.Combine(folder, "manifest.json")))
            throw new InvalidDataException("Missing Assets/manifest.json. Create one or run prepare.");
        var assets = Assets.LoadDirectory(folder);
        var groups = assets.LoadAllGroups();
        token.ThrowIfCancellationRequested();
        object[]? packs = null;
        if (File.Exists(Path.Combine(folder, AssetGroups.FileName)))
        {
            // Write the packs an export would ship into scratch space and load them back through the game's loader.
            string scratch = Path.Combine(Path.GetTempPath(), "mantis-check-" + Guid.NewGuid().ToString("N"));
            try
            {
                var tables = AssetPacks.Write(folder, scratch);
                var packed = Assets.LoadPacks(scratch);
                if (packed.LoadAllGroups().Count != groups.Count)
                    throw new InvalidDataException("The asset packs hold different groups from Assets/packs.json.");
                packs = [.. tables.Select(p => new { group = p.Key, files = p.Value.Entries.Count, bytes = p.Value.Length })];
            }
            finally
            {
                if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
            }
        }
        output.WriteLine(JsonSerializer.Serialize(new
        {
            host = AssemblyName(project), project = Path.GetFileName(project), prepared,
            groups = groups.Select(g => g.Group),
            packs,
            assets = assets.Metadata.Concat(groups.SelectMany(g => g.Metadata.Select(m => m with { Group = g.Group })))
        }, Command.Json));
        return 0;
    }
}
