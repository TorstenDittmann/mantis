using Microsoft.Win32.SafeHandles;

namespace Mantis.Game;

/// <summary>
/// Asset packs written by <c>mantis export --assets packs</c>: core.mpak plus one .mpak per group from
/// Assets/packs.json. Desktop exports keep them in an assets folder beside the executable, or in
/// Contents/Resources/assets of a macOS app. Web exports serve them from the site's assets folder.
/// </summary>
public static class AssetPacks
{
    public const string Folder = "assets";
    public const string CorePack = AssetGroups.Core + AssetPack.Extension;
    private static AssetSource? _mounted;
    private static bool _searched;
    private static readonly Lock Gate = new();

    /// <summary>Where the mounted packs come from, or null when the game uses embedded assets.</summary>
    public static string? Location { get; private set; }

    /// <summary>Use the packs in a directory. Call before the first <see cref="Assets.Load(System.Reflection.Assembly)"/>.</summary>
    public static void MountDirectory(string directory)
    {
        var source = DiskPacks.Mount(Path.GetFullPath(directory));
        lock (Gate) (_mounted, _searched, Location) = (source, true, Path.GetFullPath(directory));
    }

    /// <summary>
    /// Fetch core.mpak from a site and fetch group packs from the same folder when they load. Returns false,
    /// leaving embedded assets in use, when the site has no core pack. Browser hosts call this before
    /// creating the game. <paramref name="progress"/> receives the bytes read so far and the response's
    /// length, when the server sent one, so a loading screen can show the download.
    /// </summary>
    public static async Task<bool> MountAsync(Uri folder, HttpClient? client = null, CancellationToken token = default,
        Action<long, long?>? progress = null)
    {
        client ??= new HttpClient();
        if (!folder.AbsoluteUri.EndsWith('/')) folder = new Uri(folder.AbsoluteUri + "/");
        using var response = await client.GetAsync(new Uri(folder, CorePack), HttpCompletionOption.ResponseHeadersRead, token)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) return false;
        long? total = response.Content.Headers.ContentLength;
        await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var data = total is long known and > 0 and <= int.MaxValue ? new MemoryStream((int)known) : new MemoryStream();
        var buffer = new byte[1 << 16];
        for (int read; (read = await stream.ReadAsync(buffer, token).ConfigureAwait(false)) > 0;)
        {
            data.Write(buffer, 0, read);
            progress?.Invoke(data.Length, total);
        }
        byte[] core = data.ToArray();
        // A site that answers unknown paths with its page has no packs.
        if (!core.AsSpan().StartsWith("MPAK"u8)) return false;
        var source = new WebPacks(client, folder, core);
        lock (Gate) (_mounted, _searched, Location) = (source, true, folder.AbsoluteUri);
        return true;
    }

    /// <summary>
    /// Mount the packs of a desktop export: MANTIS_ASSETS when set, else the assets folder beside the executable or
    /// in Contents/Resources of a macOS app. Returns the mounted folder, or null when the game uses embedded assets.
    /// <see cref="Assets.Load(System.Reflection.Assembly)"/> then reads from the packs whenever the assembly embeds
    /// no manifest. Game-owned hosts get this from LoopHost.
    /// </summary>
    public static string? Discover()
    {
        Find();
        return Location;
    }

    /// <summary>Use another source for games that embed no assets.</summary>
    internal static void Mount(AssetSource source)
    {
        lock (Gate) (_mounted, _searched, Location) = (source, true, null);
    }

    /// <summary>Forget mounted packs, for tests.</summary>
    public static void Reset()
    {
        lock (Gate) (_mounted, _searched, Location) = (null, false, null);
    }

    internal static AssetSource? Find()
    {
        lock (Gate)
        {
            if (_searched) return _mounted;
            _searched = true;
            if (OperatingSystem.IsBrowser()) return null;
            string? overridden = Environment.GetEnvironmentVariable("MANTIS_ASSETS");
            string base_ = AppContext.BaseDirectory;
            // Beside the executable, then Contents/Resources of a macOS app with one or two architectures.
            string[] candidates = overridden is { Length: > 0 } ? [overridden] :
                [Path.Combine(base_, Folder), Path.Combine(base_, "..", "Resources", Folder),
                 Path.Combine(base_, "..", "..", "Resources", Folder)];
            foreach (string candidate in candidates)
                if (File.Exists(Path.Combine(candidate, CorePack)))
                {
                    Location = Path.GetFullPath(candidate);
                    return _mounted = DiskPacks.Mount(Location);
                }
            return null;
        }
    }

    /// <summary>Write core.mpak and one pack per group from a prepared Assets directory. Returns each pack's table.</summary>
    public static IReadOnlyDictionary<string, AssetPack> Write(string assets, string output)
    {
        string root = Path.GetFullPath(assets);
        AssetGroups groups;
        string rules = Path.Combine(root, AssetGroups.FileName);
        using (var stream = File.Exists(rules) ? File.OpenRead(rules) : null) groups = AssetGroups.Read(stream);
        var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal).ToArray();
        if (!files.Contains("manifest.json")) throw new InvalidDataException($"Missing manifest.json in '{root}'.");
        Directory.CreateDirectory(output);
        var packs = new Dictionary<string, AssetPack>(StringComparer.Ordinal);
        foreach (string group in groups.Names.Prepend(AssetGroups.Core))
        {
            var members = files.Where(f => groups.GroupOf(f) == group).Select(f => (f, Path.Combine(root, f))).ToArray();
            string path = Path.Combine(output, group + AssetPack.Extension);
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite))
                AssetPack.Write(stream, members);
            using var check = File.OpenRead(path);
            packs[group] = AssetPack.ReadTable(check, check.Length);
        }
        return packs;
    }
}

/// <summary>
/// Packs on disk. Only the tables stay in memory. Each open reads one entry and checks its hash. No file stays
/// open between reads, so an export or a patch can replace the packs while the game runs, on Windows too.
/// </summary>
internal sealed class DiskPacks : AssetSource
{
    private readonly Dictionary<string, (AssetPackEntry Entry, string File)> _entries = new(StringComparer.Ordinal);

    public override string Kind => "packs";

    public static DiskPacks Mount(string directory)
    {
        var packs = new DiskPacks();
        if (!File.Exists(Path.Combine(directory, AssetPacks.CorePack)))
            throw new InvalidDataException($"Missing {AssetPacks.CorePack} in '{directory}'.");
        foreach (string file in Directory.GetFiles(directory, "*" + AssetPack.Extension).Order(StringComparer.Ordinal))
        {
            using var handle = File.OpenHandle(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            long length = RandomAccess.GetLength(handle);
            AssetPack table;
            try
            {
                var head = new byte[Math.Min(length, 16)];
                RandomAccess.Read(handle, head, 0);
                int size = head.Length < 16 ? 0 : System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(head.AsSpan(12));
                var bytes = new byte[16 + Math.Clamp(size, 0, (int)Math.Min(int.MaxValue - 16, Math.Max(0, length - 16)))];
                RandomAccess.Read(handle, bytes, 0);
                table = AssetPack.ReadTable(new MemoryStream(bytes, false), length);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
            {
                throw new InvalidDataException($"Asset pack '{Path.GetFileName(file)}' is invalid. {e.Message}");
            }
            foreach (var entry in table.Entries)
                if (!packs._entries.TryAdd(entry.Path, (entry, file)))
                    throw new InvalidDataException($"'{entry.Path}' appears in more than one asset pack.");
        }
        return packs;
    }

    public override Stream? Open(string path)
    {
        if (!_entries.TryGetValue(path, out var found)) return null;
        var (entry, pack) = found;
        using var file = File.OpenHandle(pack, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (entry.Length > Array.MaxLength) throw new InvalidDataException($"Packed asset '{path}' is too large.");
        var bytes = GC.AllocateUninitializedArray<byte>((int)entry.Length);
        for (int read = 0; read < bytes.Length;)
        {
            int n = RandomAccess.Read(file, bytes.AsSpan(read), entry.Offset + read);
            if (n == 0) throw new InvalidDataException($"Packed asset '{path}' is truncated.");
            read += n;
        }
        AssetPack.Verify(entry, bytes);
        return new MemoryStream(bytes, false);
    }

    // The hash covers a whole entry, so opening one checked it. A part relies on the reader's own checks.
    public override void ReadPart(string path, long offset, Span<byte> buffer)
    {
        if (!_entries.TryGetValue(path, out var found) || offset < 0 || offset > found.Entry.Length - buffer.Length)
            throw new InvalidDataException($"Packed asset '{path}' has no such part.");
        using var file = File.OpenHandle(found.File, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        for (int read = 0; read < buffer.Length;)
        {
            int n = RandomAccess.Read(file, buffer[read..], found.Entry.Offset + offset + read);
            if (n == 0) throw new InvalidDataException($"Packed asset '{path}' is truncated.");
            read += n;
        }
    }

    public override double Weight(string path) => _entries.TryGetValue(path, out var found) ? found.Entry.Length : 0;
}

/// <summary>Packs on a web server. Core is fetched up front; each group is downloaded when it loads.</summary>
internal sealed class WebPacks : AssetSource
{
    private readonly HttpClient _client;
    private readonly Uri _folder;
    private readonly Dictionary<string, (byte[] Data, AssetPack Table)> _packs = new(StringComparer.Ordinal);

    public WebPacks(HttpClient client, Uri folder, byte[] core)
    {
        _client = client;
        _folder = folder;
        _packs[AssetGroups.Core] = (core, AssetPack.ReadTable(core));
    }

    public override string Kind => "packs";
    public override bool Remote => true;

    public override async Task FetchAsync(string group, Action<double> progress, CancellationToken token)
    {
        lock (_packs) if (_packs.ContainsKey(group)) return;
        using var response = await _client.GetAsync(new Uri(_folder, group + AssetPack.Extension),
            HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        long? total = response.Content.Headers.ContentLength;
        await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var data = total is long known and <= int.MaxValue ? new MemoryStream((int)known) : new MemoryStream();
        var buffer = new byte[1 << 16];
        for (int read; (read = await stream.ReadAsync(buffer, token).ConfigureAwait(false)) > 0;)
        {
            data.Write(buffer, 0, read);
            if (total is > 0) progress((double)data.Length / total.Value);
        }
        byte[] pack = data.ToArray();
        var table = AssetPack.ReadTable(pack);
        lock (_packs) _packs[group] = (pack, table);
        progress(1);
    }

    public override void Release(string group)
    {
        if (group != AssetGroups.Core) lock (_packs) _packs.Remove(group);
    }

    public override Stream? Open(string path)
    {
        lock (_packs)
            foreach (var (data, table) in _packs.Values)
                if (table.Find(path) is { } entry)
                    return new MemoryStream(AssetPack.Verify(entry, data.AsSpan((int)entry.Offset, (int)entry.Length)), false);
        return null;
    }

    // The pack is in memory. Only the part needs a copy.
    public override void ReadPart(string path, long offset, Span<byte> buffer)
    {
        lock (_packs)
            foreach (var (data, table) in _packs.Values)
                if (table.Find(path) is { } entry && offset >= 0 && offset <= entry.Length - buffer.Length)
                {
                    data.AsSpan((int)(entry.Offset + offset), buffer.Length).CopyTo(buffer);
                    return;
                }
        throw new InvalidDataException($"Packed asset '{path}' is not there any more. Was its group unloaded?");
    }

    public override double Weight(string path)
    {
        lock (_packs)
            foreach (var (_, table) in _packs.Values)
                if (table.Find(path) is { } entry) return entry.Length;
        return 0;
    }
}
