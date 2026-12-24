using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace Mantis.Cli;

/// <summary>
/// Watch mode for `play`. Poll Art/ and Assets/ for edits, prepare them while the caller holds
/// the project lease, copy each new generation of Assets/ to an immutable snapshot and name it
/// in a signal file that the running desktop host polls. A failed preparation is signalled with
/// its message, so the host can report it and keep drawing the last good version.
/// </summary>
internal sealed class AssetWatch
{
    internal const string Folder = "obj/mantis/reload", Signal = "signal.json";
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);
    private readonly string _project, _folder, _signal;
    private string _scan = "", _published = "";
    private long _revision;

    internal AssetWatch(string project)
    {
        _project = project;
        _folder = Path.Combine(project, Folder);
        _signal = Path.Combine(_folder, Signal);
        // Snapshots belong to one session. Start without stale signals for the new host.
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        Directory.CreateDirectory(_folder);
        _scan = Scan();
        _published = Digest();
    }

    internal string SignalPath => _signal;

    /// <summary>Process edits until the host exits or the token is cancelled.</summary>
    internal void Run(Process host, CancellationToken token)
    {
        string? settling = null;
        while (!host.HasExited && !token.IsCancellationRequested)
        {
            if (host.WaitForExit(Interval)) break;
            string scan;
            try { scan = Scan(); }
            catch (IOException) { continue; } // A file moved during the listing. Look again.
            if (scan == _scan) { settling = null; continue; }
            // Wait for one quiet interval so editors that write in steps produce one generation.
            if (scan != settling) { settling = scan; continue; }
            _scan = scan;
            settling = null;
            Rebuild(token);
            // Preparation writes into Assets/. Treat its own output as already seen.
            try { _scan = Scan(); }
            catch (IOException) { }
        }
    }

    internal void Rebuild(CancellationToken token)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            if (File.Exists(Path.Combine(_project, "Art", "prepare.json")))
                AssetPrep.Refresh(_project, token);
            string digest = Digest();
            if (digest == _published) return;
            long revision = ++_revision;
            string snapshot = Path.Combine(_folder, revision.ToString("D6"));
            Copy(Path.Combine(_project, "Assets"), snapshot);
            Write(new { revision, status = "ready", assets = snapshot, elapsedMs = timer.ElapsedMilliseconds });
            _published = digest;
            // The host may still be loading the previous snapshot. Keep it and remove older ones.
            foreach (var old in Directory.GetDirectories(_folder))
                if (long.TryParse(Path.GetFileName(old), out long n) && n < revision - 1)
                    Directory.Delete(old, recursive: true);
        }
        catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException or UnauthorizedAccessException
            or JsonException)
        {
            // A repaired source can produce the same outputs as the last good version. Publish it again then.
            _published = "";
            // The host reports the failure once it keeps the last good version on screen.
            Write(new { revision = ++_revision, status = "failed", error = e.GetBaseException().Message,
                elapsedMs = timer.ElapsedMilliseconds });
        }
    }

    private void Write(object signal)
    {
        string temp = _signal + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(signal) + Environment.NewLine);
        File.Move(temp, _signal, overwrite: true);
    }

    private IEnumerable<FileInfo> Files(string name)
    {
        var dir = new DirectoryInfo(Path.Combine(_project, name));
        return dir.Exists
            ? dir.EnumerateFiles("*", SearchOption.AllDirectories).OrderBy(f => f.FullName, StringComparer.Ordinal)
            : [];
    }

    // Names, sizes and times are cheap to poll. Content digests decide what the host receives.
    private string Scan() => string.Join('\n', Files("Art").Concat(Files("Assets"))
        .Select(f => $"{Path.GetRelativePath(_project, f.FullName)}|{f.Length}|{f.LastWriteTimeUtc.Ticks}"));

    // Unchanged files keep the digest of the last pass.
    private Dictionary<(string Path, long Length, long Time), string> _digests = [];

    private string Digest()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        string root = Path.Combine(_project, "Assets");
        var digests = new Dictionary<(string, long, long), string>();
        foreach (var file in Files("Assets"))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file.FullName) + "\0"));
            var key = (file.FullName, file.Length, file.LastWriteTimeUtc.Ticks);
            string content = digests[key] = _digests.TryGetValue(key, out var known) ? known : AssetPrep.DigestFile(file.FullName);
            hash.AppendData(System.Text.Encoding.ASCII.GetBytes(content));
        }
        _digests = digests;
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void Copy(string source, string destination)
    {
        string stage = destination + ".tmp";
        if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        foreach (var file in new DirectoryInfo(source).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(stage, Path.GetRelativePath(source, file.FullName));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            // Other files in Assets may be edited in place, which would reach a snapshot that is only a link.
            if (Path.GetRelativePath(source, file.FullName).StartsWith("Prepared" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                AssetPrep.LinkOrCopy(file.FullName, target);
            else file.CopyTo(target);
        }
        Directory.Move(stage, destination);
    }
}
