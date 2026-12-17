using System.Security.Cryptography;
using System.Text.Json;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Never infer ownership from filenames alone. Verify the receipt and all managed content
    // before replacing anything. Unrelated files beside the manifest remain untouched.
    private static Metadata? Previous(string assets)
    {
        string prepared = SafePath(assets, "Prepared");
        string manifest = SafePath(assets, Manifest);
        if (!Directory.Exists(prepared))
        {
            if (File.Exists(prepared) || File.Exists(manifest) &&
                (new FileInfo(manifest).Length > 64 || File.ReadAllText(manifest).Trim() != "{}"))
                throw Conflict("Assets/manifest.json or Assets/Prepared is hand-authored");
            return null;
        }

        string report = SafePath(assets, Report), receipt = SafePath(assets, Receipt);
        if (!File.Exists(report) || !File.Exists(receipt) || new FileInfo(receipt).Length != 65)
            throw Conflict("Missing or invalid preparation receipt");
        var bytes = ReadSmall(report, 16 * MiB);
        if (File.ReadAllText(receipt) != Digest(bytes) + "\n")
            throw Conflict("Edited Assets/Prepared/metadata.json or receipt");
        var prior = JsonSerializer.Deserialize<Metadata>(bytes, Json);
        if (prior == null || prior.Format != Format) throw Conflict("Unknown preparation format");

        var actual = new HashSet<string>(StringComparer.Ordinal) { Manifest };
        foreach (string file in Directory.EnumerateFileSystemEntries(prepared))
        {
            string relative = "Prepared/" + Path.GetFileName(file);
            if (relative is Report or Receipt) continue;
            if (!File.Exists(file) || !prior.Files.ContainsKey(relative)) throw Conflict($"Unexpected '{relative}'");
            actual.Add(relative);
        }
        // Only open files enumerated on disk. A receipt cannot direct us to arbitrary paths.
        if (!actual.SetEquals(prior.Files.Keys)) throw Conflict("A prepared resource is missing");
        foreach (string relative in actual)
        {
            string file = SafePath(assets, relative);
            if (!File.Exists(file)) throw Conflict($"Missing '{relative}'");
            using var stream = File.OpenRead(file);
            if (Convert.ToHexStringLower(SHA256.HashData(stream)) != prior.Files[relative])
                throw Conflict($"Edited 'Assets/{relative}'");
        }
        return prior;

        static InvalidDataException Conflict(string reason) => new(
            $"{reason}. Refusing to replace assets. Back up and move Assets/manifest.json and Assets/Prepared before preparing again.");
    }

    private void Publish(Metadata? prior)
    {
        // Both moves stay on the project's filesystem. Preserve the previous pair for rollback.
        string stage = Path.Combine(project, ".mantis-prepare-" + Guid.NewGuid().ToString("N"));
        string prepared = Path.Combine(_assets, "Prepared"), manifest = Path.Combine(_assets, Manifest);
        string fresh = Path.Combine(stage, "Prepared"), backup = Path.Combine(stage, "old");
        string oldDir = Path.Combine(backup, "Prepared"), oldManifest = Path.Combine(backup, Manifest);
        Directory.CreateDirectory(fresh);
        bool keepBackup = false;
        try
        {
            foreach (var (name, data) in _outputs)
            {
                string file = Path.Combine(stage, name);
                if (prior != null && prior.Files.TryGetValue(name, out var hash) && hash == Digest(data))
                    File.Copy(SafePath(_assets, name), file);
                else File.WriteAllBytes(file, data);
            }
            Directory.CreateDirectory(_assets);
            Directory.CreateDirectory(backup);
            bool movedDir = false, movedManifest = false, installed = false;
            try
            {
                if (Directory.Exists(prepared))
                {
                    Directory.Move(prepared, oldDir);
                    movedDir = true;
                }
                if (File.Exists(manifest))
                {
                    File.Move(manifest, oldManifest);
                    movedManifest = true;
                }
                // Recheck after moving the originals in case another prepare or an editor raced us.
                if (Previous(backup)?.Fingerprint != prior?.Fingerprint)
                    throw new IOException("Prepared assets changed during the build. Retry prepare.");
                Directory.Move(fresh, prepared);
                installed = true;
                File.Move(Path.Combine(stage, Manifest), manifest);
            }
            catch
            {
                keepBackup = true;
                if (installed) Directory.Move(prepared, fresh);
                if (movedDir) Directory.Move(oldDir, prepared);
                if (movedManifest) File.Move(oldManifest, manifest);
                keepBackup = false;
                throw;
            }
        }
        finally
        {
            if (!keepBackup) Directory.Delete(stage, recursive: true);
        }
    }
}
