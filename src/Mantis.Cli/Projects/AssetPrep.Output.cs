using System.Security.Cryptography;
using System.Text.Json;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Content this run already hashed, by name, size, time and digest. Publishing checks the same files several times
    // while it moves them, and an edit in between changes their time. A new process, such as a recovery, reads them all.
    private readonly HashSet<(string Name, long Length, long Time, string Hash)> _verified = [];

    private bool Matches(string file, string name, string hash)
    {
        var info = new FileInfo(file);
        var key = (name, info.Length, info.LastWriteTimeUtc.Ticks, hash);
        if (_verified.Contains(key)) return true;
        if (DigestFile(file) != hash) return false;
        _verified.Add(key);
        return true;
    }

    internal static string DigestFile(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 17, FileOptions.SequentialScan);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    /// <summary>
    /// Give a prepared file a second name, without a copy where the disk can. Prepared files are replaced, never written in place.
    /// Returns whether it was a link.
    /// </summary>
    internal static bool LinkOrCopy(string source, string target)
    {
        try
        {
            File.CreateHardLink(target, source);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            File.Copy(source, target);
            return false;
        }
    }

    // Never infer ownership from filenames alone. Verify the receipt and all managed content
    // before replacing anything. Unrelated files beside the manifest remain untouched.
    private Metadata? Previous(string assets, string? manifestRoot = null)
    {
        string prepared = SafePath(assets, "Prepared");
        string manifest = SafePath(manifestRoot ?? assets, Manifest);
        if (Directory.Exists(manifest)) throw Conflict("Unexpected directory Assets/manifest.json");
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
            string file = relative == Manifest ? manifest : SafePath(assets, relative);
            if (!File.Exists(file)) throw Conflict($"Missing '{relative}'");
            if (!Matches(file, relative, prior.Files[relative]))
                throw Conflict($"Edited 'Assets/{relative}'");
        }
        return prior;

        InvalidDataException Conflict(string reason) => manifestRoot != null ? Interrupted(reason) :
            new($"{reason}. Refusing to replace assets. Run prepare --rebuild if a merge or another tool left this and only prepare writes there. Otherwise back up and move Assets/manifest.json and Assets/Prepared before preparing again.");
    }

    // Only this exact name identifies a transaction. A GUID scratch directory never
    // authorizes modifying the live tree or deleting files left by a previous process.
    private const string Pending = ".mantis-prepare", Journal = "publication.json";
    private const string PublicationFormat = "mantis.publication/1";
    private sealed record Pair(string? Metadata, string? Manifest);
    private sealed record Publication(string Format, Pair Before, Pair After);

    private static Pair Identity(string directory, string manifests, Metadata? metadata)
    {
        if (metadata != null)
            return new(Digest(ReadSmall(SafePath(directory, Report), 16 * MiB)), metadata.Files[Manifest]);
        string path = SafePath(manifests, Manifest);
        return new(null, File.Exists(path) ? Digest(ReadSmall(path, 64)) : null);
    }

    private Metadata? Verify(Pair expected, string directory, string manifests)
    {
        var found = Previous(directory, manifests);
        if (Identity(directory, manifests, found) != expected)
            throw Interrupted("The recorded generation no longer matches its files");
        return found;
    }

    private static InvalidDataException Interrupted(string reason) => new(
        $"{reason}. Refusing to modify interrupted publication in {Pending}. Preserve both {Pending} and Assets for inspection.");

    private string Scratch() => SafePath(project, ".mantis-prepare-" + Guid.NewGuid().ToString("N"));

    private void Publish(Metadata? prior, Dictionary<string, string> hashes)
    {
        string stage = Scratch(), pending = SafePath(project, Pending);
        string fresh = Path.Combine(stage, "after");
        var before = Identity(_assets, _assets, prior);
        var after = new Pair(Digest(_outputs[Report]), Digest(_outputs[Manifest]));
        var state = new Publication(PublicationFormat, before, after);
        // Never open a live transaction until both the new files and journal are closed.
        // An incomplete private scratch tree cannot be mistaken for a recoverable publish.
        Directory.CreateDirectory(Path.Combine(fresh, "Prepared"));
        Directory.CreateDirectory(Path.Combine(stage, "before"));
        foreach (var (name, data) in _outputs)
        {
            string file = SafePath(fresh, name);
            if (prior != null && prior.Files.TryGetValue(name, out var hash) && hash == hashes.GetValueOrDefault(name))
            {
                // A copy keeps the time of its source, so the check below would trust it without reading it.
                if (!LinkOrCopy(SafePath(_assets, name), file) && DigestFile(file) != hash)
                    throw new IOException($"Copying 'Assets/{name}' failed. Retry prepare.");
            }
            else
            {
                using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write);
                stream.Write(data);
            }
        }
        using (var stream = new FileStream(SafePath(stage, Journal), FileMode.CreateNew, FileAccess.Write))
            stream.Write(Encode(state));
        Verify(after, fresh, fresh);
        Directory.CreateDirectory(_assets);
        Directory.Move(stage, pending);
        string backup = Path.Combine(pending, "before");
        fresh = Path.Combine(pending, "after");
        try
        {
            if (before.Metadata != null)
                Directory.Move(SafePath(_assets, "Prepared"), SafePath(backup, "Prepared"));
            if (before.Manifest != null)
                File.Move(SafePath(_assets, Manifest), SafePath(backup, Manifest));
            // Recheck the exact originals after moving, in case an editor raced the build.
            if (Verify(before, backup, backup)?.Fingerprint != prior?.Fingerprint)
                throw new IOException("Prepared assets changed during the build. Retry prepare.");
            Directory.Move(SafePath(fresh, "Prepared"), SafePath(_assets, "Prepared"));
            File.Move(SafePath(fresh, Manifest), SafePath(_assets, Manifest)); // Commit.
        }
        catch
        {
            Recover(check: false);
            throw;
        }
        Retire(pending, state, committed: true);
    }

    // The lease is held for every mutating call, including recovery. The journal has
    // only hashes, never paths. Resolve all paths locally and reject unexpected layouts
    // before doing any moves. Reverse renames are themselves valid interruption points.
    private void Recover(bool check)
    {
        string pending = SafePath(project, Pending);
        if (!Path.Exists(pending)) return;
        if (check) throw new InvalidDataException(
            $"Interrupted asset publication in {Pending}. Run prepare without --check to verify and recover it.");
        CheckLayout(pending);
        byte[] bytes = ReadSmall(SafePath(pending, Journal), 4096);
        Publication? state;
        try { state = JsonSerializer.Deserialize<Publication>(bytes, Json); }
        catch (JsonException) { throw Interrupted("Unreadable publication journal"); }
        if (state is not { Format: PublicationFormat, After: { Metadata: not null, Manifest: not null } }
            || state.Before is { Metadata: not null, Manifest: null } || !bytes.AsSpan().SequenceEqual(Encode(state)))
            throw Interrupted("Invalid publication journal");

        string prior = SafePath(pending, "before"), next = SafePath(pending, "after");
        bool hadDirectory = state.Before.Metadata != null, hadManifest = state.Before.Manifest != null;
        bool savedDirectory = Directory.Exists(SafePath(prior, "Prepared"));
        bool savedManifest = File.Exists(SafePath(prior, Manifest));
        bool installed = !Directory.Exists(SafePath(next, "Prepared"));
        bool committed = !File.Exists(SafePath(next, Manifest));
        bool originalDirectory = hadDirectory && !savedDirectory, originalManifest = hadManifest && !savedManifest;

        if (savedDirectory && !hadDirectory || savedManifest && !hadManifest ||
            savedManifest && originalDirectory || installed && (originalDirectory || originalManifest) ||
            committed && !installed || Path.Exists(SafePath(_assets, "Prepared")) != (originalDirectory || installed) ||
            Path.Exists(SafePath(_assets, Manifest)) != (originalManifest || committed))
            throw Interrupted("Inconsistent publication state");

        Verify(state.Before, originalDirectory ? _assets : prior, originalManifest ? _assets : prior);
        Verify(state.After, installed ? _assets : next, committed ? _assets : next);
        if (!committed)
        {
            if (installed)
                Directory.Move(SafePath(_assets, "Prepared"), SafePath(next, "Prepared"));
            if (savedManifest)
                File.Move(SafePath(prior, Manifest), SafePath(_assets, Manifest));
            if (savedDirectory)
                Directory.Move(SafePath(prior, "Prepared"), SafePath(_assets, "Prepared"));
        }
        Retire(pending, state, committed);
    }

    private static void CheckLayout(string pending)
    {
        if (!Directory.Exists(pending) || !File.Exists(SafePath(pending, Journal)))
            throw Interrupted("Missing publication journal");
        foreach (string file in Directory.EnumerateFileSystemEntries(pending))
            if (Path.GetFileName(file) is not (Journal or "before" or "after"))
                throw Interrupted("Unexpected entry in transaction directory");
        foreach (string name in new[] { "before", "after" })
        {
            string side = SafePath(pending, name);
            if (!Directory.Exists(side)) throw Interrupted($"Missing '{name}' directory");
            foreach (string file in Directory.EnumerateFileSystemEntries(side))
            {
                string part = Path.GetFileName(file);
                bool valid = part switch
                {
                    Manifest => File.Exists(SafePath(side, Manifest)),
                    "Prepared" => Directory.Exists(SafePath(side, "Prepared")),
                    _ => false
                };
                if (!valid) throw Interrupted($"Unexpected entry in '{name}' directory");
            }
        }
    }

    private void Retire(string pending, Publication state, bool committed)
    {
        // An interruption while deleting individual files must never leave an active,
        // half-deleted transaction. Do not scan or recursively delete abandoned work.
        CheckLayout(pending);
        if (!ReadSmall(SafePath(pending, Journal), 4096).AsSpan().SequenceEqual(Encode(state)))
            throw Interrupted("The publication journal changed during the build");
        string discarded = committed ? "before" : "after";
        var expected = committed ? state.Before : state.After;
        Verify(committed ? state.After : state.Before, _assets, _assets);
        string side = SafePath(pending, discarded);
        var metadata = Verify(expected, side, side);
        string scratch = Scratch();
        Directory.Move(pending, scratch);
        side = SafePath(scratch, discarded);
        if (metadata != null)
        {
            foreach (string path in metadata.Files.Keys)
                File.Delete(SafePath(side, path));
            File.Delete(SafePath(side, Receipt));
            File.Delete(SafePath(side, Report));
            Directory.Delete(SafePath(side, "Prepared"));
        }
        else if (expected.Manifest != null) File.Delete(SafePath(side, Manifest));
        Directory.Delete(SafePath(scratch, "before"));
        Directory.Delete(SafePath(scratch, "after"));
        File.Delete(SafePath(scratch, Journal));
        Directory.Delete(scratch);
    }
}
