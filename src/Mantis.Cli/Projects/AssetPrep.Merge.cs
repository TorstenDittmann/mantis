using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Marks a receipt that Reconcile wrote. No build has this fingerprint, so the next one writes everything again.
    private const string Merged = "merged";

    [GeneratedRegex("\"((?:Prepared/[^\"/]+)|manifest\\.json)\": \"([0-9a-f]{64})\"")]
    private static partial Regex Listed();
    // Files that prepare names itself.
    [GeneratedRegex(@"^(atlas\.png|[0-9a-f]{64}\.[a-z0-9]+)$")]
    private static partial Regex Generated();

    private static bool Conflicted(string text) =>
        text.StartsWith("<<<<<<< ", StringComparison.Ordinal) || text.Contains("\n<<<<<<< ", StringComparison.Ordinal);

    /// <summary>
    /// Two branches that both prepared assets leave a receipt with conflict markers, a manifest of neither, and the files
    /// of both. Write a receipt for exactly the files that one of the branches lists with their content, so that the build
    /// can replace them and use again what it would only convert again. With <paramref name="rebuild"/>, the same without
    /// conflict markers, and generated files that nobody lists go.
    /// </summary>
    private void Reconcile(bool check, bool rebuild)
    {
        string recipe = SafePath(project, RecipePath), prepared = SafePath(_assets, "Prepared");
        if (File.Exists(recipe) && Conflicted(File.ReadAllText(recipe)))
            throw Error("Resolve the merge conflict in this file first. Then run prepare, which merges the prepared assets.");
        string report = SafePath(_assets, Report), receipt = SafePath(_assets, Receipt);
        bool merged = File.Exists(receipt) && new FileInfo(receipt).Length < 4096 && Conflicted(File.ReadAllText(receipt));
        if (!merged && !rebuild || !Directory.Exists(prepared)) return;
        if (check)
            throw new InvalidDataException("Assets/Prepared holds an unfinished merge of two branches. Run prepare without --check to merge the prepared assets.");
        if (!File.Exists(report))
            throw new InvalidDataException("Assets/Prepared has no metadata.json, so prepare cannot tell its own files apart. Move the directory away before preparing again.");

        string text = Encoding.UTF8.GetString(ReadSmall(report, 32 * MiB)).Replace("\r\n", "\n", StringComparison.Ordinal);
        var listed = Listed().Matches(text).Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToHashSet();
        var files = new Dictionary<string, string>();
        var unknown = new List<string>();
        foreach (string file in Directory.EnumerateFileSystemEntries(prepared).Order(StringComparer.Ordinal))
        {
            string name = "Prepared/" + Path.GetFileName(file);
            if (name is Report or Receipt) continue;
            if (!File.Exists(file) || new FileInfo(file).LinkTarget != null) throw new InvalidDataException($"Unexpected '{name}'. Move it away before preparing again.");
            string hash = DigestFile(file);
            if (listed.Contains((name, hash))) files.Add(name, hash);
            else if (rebuild && Generated().IsMatch(Path.GetFileName(file))) unknown.Add(file);
            else throw new InvalidDataException(Generated().IsMatch(Path.GetFileName(file))
                ? $"Neither branch lists 'Assets/{name}' with this content. Refusing to replace assets. Run prepare --rebuild to drop generated files that changed."
                : $"Unexpected '{name}'. Refusing to replace assets. Move it out of Assets/Prepared before preparing again.");
        }
        foreach (string file in unknown) File.Delete(file);
        string manifest = SafePath(_assets, Manifest);
        if (!File.Exists(manifest)) File.WriteAllText(manifest, "{}\n");
        files.Add(Manifest, DigestFile(manifest));

        // What the build looks up by the name of a file stays usable. Scenes and the atlas are packed again, because
        // their entries can mix lines of both branches.
        var sides = new[] { BranchReceipt(text, ours: true), BranchReceipt(text, ours: false) }.OfType<Metadata>().ToArray();
        var versions = sides.Select(s => s.ToolVersion).Distinct().ToArray();
        var costs = new Dictionary<string, TextureCost>();
        foreach (var (name, cost) in sides.SelectMany(s => s.Textures ?? []))
            if (files.ContainsKey(name)) costs[name] = cost;
        byte[] bytes = Encode(new Metadata(Format, Merged, "", null, null, [], files)
        {
            Textures = costs.Count > 0 ? costs : null, ToolVersion = versions.Length == 1 ? versions[0] : null,
            Target = sides.FirstOrDefault()?.Target
        });
        // The receipt goes last. An interruption before it leaves a tree that the next run reconciles again.
        File.WriteAllBytes(report, bytes);
        File.WriteAllText(receipt, Digest(bytes) + "\n");
    }

    // One side of every conflict in a text, or the whole text without any. Null when that is no receipt.
    private static Metadata? BranchReceipt(string text, bool ours)
    {
        var lines = new StringBuilder();
        // Outside a conflict, on our side, on the common ancestor's, which some settings of Git add, or on theirs.
        int at = 0;
        foreach (string line in text.Split('\n'))
        {
            if (line.StartsWith("<<<<<<< ", StringComparison.Ordinal)) at = 1;
            else if (at == 1 && line.StartsWith("||||||| ", StringComparison.Ordinal)) at = 2;
            else if (at is 1 or 2 && line == "=======") at = 3;
            else if (at == 3 && line.StartsWith(">>>>>>> ", StringComparison.Ordinal)) at = 0;
            else if (at == 0 || at == (ours ? 1 : 3)) lines.Append(line).Append('\n');
        }
        try
        {
            return JsonSerializer.Deserialize<Metadata>(lines.ToString(), Json) is { Format: Format } side ? side : null;
        }
        catch (JsonException) { return null; }
    }
}
