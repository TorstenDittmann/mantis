using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Mantis.Cli;

/// <summary>
/// A packaged tool owns a read-only SDK. Each game builds its own copy below obj so
/// MSBuild never writes in the NuGet cache or disrupts builds in other projects.
/// </summary>
internal static class InstalledSdk
{
    public static readonly string Source = Path.Combine(AppContext.BaseDirectory, "sdk");

    public static string Prepare(string game) => Prepare(game, Source);

    // Called under the project lease or inside a private "new" staging directory.
    internal static string Prepare(string game, string source)
    {
        string parent = Path.Combine(game, "obj", "mantis");
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var files = new List<(string Name, byte[] Bytes)>();
        foreach (string path in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            string name = Path.GetRelativePath(source, path);
            byte[] bytes = File.ReadAllBytes(path);
            digest.AppendData(Encoding.UTF8.GetBytes(name.Replace('\\', '/') + "\0"));
            digest.AppendData(SHA256.HashData(bytes));
            files.Add((name, bytes));
        }
        string destination = Path.Combine(parent, "sdk-" + Convert.ToHexStringLower(digest.GetHashAndReset())[..20]);
        // The directory name identifies the packaged source, not the integrity of the
        // local copy. Ignore generated bin/obj output when checking that copy.
        bool exists = Directory.Exists(destination);
        if (exists && files.All(item =>
        {
            string file = Path.Combine(destination, item.Name);
            return File.Exists(file) && File.ReadAllBytes(file).AsSpan().SequenceEqual(item.Bytes);
        })) return destination;

        string stage = Path.Combine(parent, ".sdk-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var (name, bytes) in files)
            {
                string file = Path.Combine(stage, name);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, bytes);
            }
            // Preserve a damaged copy for inspection. Interruption before the final
            // rename leaves no partially written SDK at the content-specific path.
            if (exists) Directory.Move(destination, Path.Combine(parent, ".damaged-" + Guid.NewGuid().ToString("N")));
            Directory.Move(stage, destination);
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
        return destination;
    }

    public static XElement Hint(string root) =>
        new("Project", new XElement("PropertyGroup", new XElement("MantisRoot", root)));

    /// <summary>Advance only a generated IDE hint, and only after the new host compiles.</summary>
    public static void RefreshHint(string game, string sdk)
    {
        string path = Path.Combine(game, "Mantis.local.props");
        if (!File.Exists(path) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return;
        XDocument document;
        try { document = XDocument.Load(path); }
        catch (XmlException) { return; } // The project may manage its own props file.
        string? previous = document.Root?.Element("PropertyGroup")?.Element("MantisRoot")?.Value;
        if (previous is null || previous == sdk || Path.GetDirectoryName(previous) != Path.GetDirectoryName(sdk))
            return;
        string name = Path.GetFileName(previous);
        if (name.Length != 24 || !name.StartsWith("sdk-", StringComparison.Ordinal) ||
            name.AsSpan(4).ContainsAnyExcept("0123456789abcdef") ||
            !XNode.DeepEquals(document, new XDocument(Hint(previous))))
            return;

        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Hint(sdk).Save(temporary);
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
