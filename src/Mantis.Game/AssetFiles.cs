using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// The files of a web export with <c>--assets files</c>, the default. Each asset is one file named by its content,
/// so browsers keep what did not change between releases. A JSON index maps asset paths to files. Prepared textures
/// ship as a small preview, which loads before the game starts, and one file per GPU encoding with the sharper mip
/// levels, of which a browser loads only the one its device samples. See docs/assets.md#web-exports.
/// </summary>
public static class AssetFiles
{
    public const int Version = 1;
    /// <summary>Longest side of a texture preview in texels. Smaller textures ship whole.</summary>
    public const int PreviewSize = 256;
    private const string FileExtension = ".bin";
    /// <summary>The name in the index of the lines that shaders share. No asset can have it.</summary>
    internal const string LinesPath = ":lines";

    private static AssetSite? _site;

    /// <summary>Raised when a loaded texture has sharper levels to fetch. Read them with <see cref="TakeDetails"/>.</summary>
    public static event Action? DetailsAdded;

    /// <summary>Use the files of an export. Browser hosts call this before creating the game.</summary>
    /// <param name="index">The index that <see cref="Write"/> produced.</param>
    public static void Mount(string index, IAssetDownloads downloads)
    {
        var site = new AssetSite(ReadIndex(index), downloads, () => DetailsAdded?.Invoke());
        _site = site;
        AssetPacks.Mount(site);
    }

    /// <summary>The textures loaded since the last call whose sharper levels are not on the device yet.</summary>
    public static IReadOnlyList<TextureDetail> TakeDetails() => _site?.TakeDetails() ?? [];

    /// <summary>
    /// Write every file of a prepared Assets directory and the index. Returns the index's file name. The same
    /// assets always give the same names.
    /// </summary>
    public static string Write(string assets, string output)
    {
        string root = Path.GetFullPath(assets);
        AssetGroups groups;
        string rules = Path.Combine(root, AssetGroups.FileName);
        using (var stream = File.Exists(rules) ? File.OpenRead(rules) : null) groups = AssetGroups.Read(stream);
        var paths = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToArray();
        if (!paths.Contains("manifest.json")) throw new InvalidDataException($"Missing manifest.json in '{root}'.");
        Directory.CreateDirectory(output);
        var written = new HashSet<string>(StringComparer.Ordinal);
        var entries = new AssetFileEntry[paths.Length];
        // Shaders share a file with all their lines, which the page loads at the start.
        string[] shaders = [.. paths.Where(AssetLines.Holds)];
        Dictionary<string, byte[]> parts = [];
                if (shaders.Length > 1)
        {
            var (shared, files) = AssetLines.Split([.. shaders.AsParallel().AsOrdered().Select(path => AssetLines.Tidy(File.ReadAllBytes(Path.Combine(root, path))))]);
            for (int i = 0; i < files.Length; i++) parts.Add(shaders[i], files[i]);
            var (file, bytes, gzip) = Store(shared);
            entries = [.. entries, new(LinesPath, AssetGroups.Core, file, shared.Length, bytes, gzip, null)];
        }
        Parallel.For(0, paths.Length, i =>
        {
            string path = paths[i];
            if (!AssetPack.ValidPath(path)) throw new InvalidDataException($"Invalid asset path '{path}'.");
            if (parts.TryGetValue(path, out byte[]? part))
            {
                var (name, size, small) = Store(part);
                entries[i] = new(path, groups.GroupOf(path), name, part.Length, size, small, null, Lines: true);
                return;
            }
            byte[] data = File.ReadAllBytes(Path.Combine(root, path));
            var detail = Streams(path) ? Split(ref data) : null;
            // Models and environments pack better in another order. The game puts them back when it opens them.
            byte[] packed = Compress(data);
            bool planar = false;
            if (AssetPlanes.Split(path, data) is { } planes && Compress(planes) is var smaller && smaller.Length < packed.Length * .95)
                (data, packed, planar) = (planes, smaller, true);
            var (file, bytes, gzip) = Store(data, packed);
            entries[i] = new(path, groups.GroupOf(path), file, data.Length, bytes, gzip, detail, planar);
        });

        using var text = new MemoryStream();
        using (var json = new Utf8JsonWriter(text))
        {
            json.WriteStartObject();
            json.WriteNumber("version", Version);
            json.WriteStartArray("files");
            foreach (var entry in entries)
            {
                json.WriteStartObject();
                json.WriteString("path", entry.Path);
                if (entry.Group != AssetGroups.Core) json.WriteString("group", entry.Group);
                WriteFile(entry.File, entry.Size, entry.Bytes, entry.Gzip);
                if (entry.Planar) json.WriteBoolean("planar", true);
                if (entry.Lines) json.WriteBoolean("lines", true);
                if (entry.Detail is { } detail)
                {
                    json.WriteStartObject("detail");
                    json.WriteNumber("width", detail.Width);
                    json.WriteNumber("height", detail.Height);
                    json.WriteStartArray("encodings");
                    foreach (var encoding in detail.Encodings)
                    {
                        json.WriteStartObject();
                        json.WriteNumber("format", (int)encoding.Format);
                        WriteFile(encoding.File, encoding.Size, encoding.Bytes, encoding.Gzip);
                        if (encoding.Planar) json.WriteBoolean("planar", true);
                        if (encoding.Pressed) json.WriteBoolean("pressed", true);
                        json.WriteEndObject();
                    }
                    json.WriteEndArray();
                    json.WriteEndObject();
                }
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();

            void WriteFile(string file, int size, int bytes, bool gzip)
            {
                json.WriteString("file", file);
                json.WriteNumber("size", size);
                json.WriteNumber("bytes", bytes);
                if (gzip) json.WriteBoolean("gzip", true);
            }
        }
        byte[] index = text.ToArray();
        string name = Name(index) + ".json";
        File.WriteAllBytes(Path.Combine(output, name), index);
        return name;

        (string File, int Bytes, bool Gzip) Store(byte[] data, byte[]? packed = null)
        {
            // Hosts compress few file types on their own, so the export does. Textures and PNGs often gain too little.
            packed ??= Compress(data);
            bool gzip = packed.Length < data.Length * .95;
            byte[] wire = gzip ? packed : data;
            string file = Name(wire) + FileExtension;
            lock (written)
                if (!written.Add(file)) return (file, wire.Length, gzip);
            File.WriteAllBytes(Path.Combine(output, file), wire);
            return (file, wire.Length, gzip);
        }

        // Replace the texture by its preview and store the levels above it once per encoding.
        AssetFileDetail? Split(ref byte[] data)
        {
            PreparedTexture source;
            using (var stream = new MemoryStream(data, false)) source = PreparedTexture.Load(stream, pressed: true);
            int skip = 0;
            while (Math.Max(source.Width, source.Height) >> skip > PreviewSize) skip++;
            if (skip == 0) return null;
            int width = Math.Max(1, source.Width >> skip), height = Math.Max(1, source.Height >> skip);
            var preview = new PreparedTexture(width, height, source.Role, source.Anisotropy,
                [.. source.Chains.Select(c => new TextureChain(c.Format, width, height, c.Data[c.Offset(skip)..]))]);
            using (var small = new MemoryStream())
            {
                preview.Save(small);
                data = small.ToArray();
            }
            return new(source.Width, source.Height, [.. source.Chains.Select(chain =>
            {
                // The page makes BC blocks from the pressed levels.
                if (source.Pressed is { } pressed && chain.Format is TextureFormat.Bc7 or TextureFormat.Bc5)
                {
                    string name = Name(pressed) + FileExtension;
                    lock (written) if (written.Add(name)) File.WriteAllBytes(Path.Combine(output, name), pressed);
                    return new(chain.Format, name, pressed.Length, pressed.Length, false, false, Pressed: true);
                }
                byte[] levels = chain.Data[..chain.Offset(skip)], planes = Interleave(levels, split: true);
                byte[] straight = Compress(levels), planar = Compress(planes);
                bool better = planar.Length < straight.Length;
                var (file, bytes, gzip) = better ? Store(planes, planar) : Store(levels, straight);
                return new AssetFileEncoding(chain.Format, file, levels.Length, bytes, gzip, better);
            })]);
        }
    }

    // Only textures that the loader itself turns into images can become sharper later. Scenes name theirs by hash.
    private static bool Streams(string path) => path.EndsWith(".mtex", StringComparison.Ordinal) &&
        (path.StartsWith(Finishes.Folder, StringComparison.Ordinal) || Assets.PreparedImageName(path[(path.LastIndexOf('/') + 1)..]));

    /// <summary>
    /// Store byte 0 of every 16-byte block, then byte 1 and so on, or undo that. Block endpoints and indices then
    /// sit beside their kind, which deflate compresses better for most scanned materials.
    /// </summary>
    internal static byte[] Interleave(ReadOnlySpan<byte> data, bool split)
    {
        var result = new byte[data.Length];
        for (int lane = 0, at = 0; lane < 16; lane++)
            for (int i = lane; i < data.Length; i += 16, at++)
                if (split) result[at] = data[i];
                else result[i] = data[at];
        return result;
    }

    private static byte[] Compress(byte[] data)
    {
        using var packed = new MemoryStream();
        using (var gzip = new GZipStream(packed, CompressionLevel.SmallestSize, leaveOpen: true)) gzip.Write(data);
        return packed.ToArray();
    }

    // The first 128 bits of the SHA-256 of what the server sends. The page checks a download against its name.
    private static string Name(byte[] wire) => Convert.ToHexStringLower(SHA256.HashData(wire).AsSpan(0, 16));

    private static AssetFileEntry[] ReadIndex(string index)
    {
        try
        {
            using var doc = JsonDocument.Parse(index);
            var root = doc.RootElement;
            int version = root.GetProperty("version").GetInt32();
            if (version != Version) throw new InvalidDataException($"Unsupported asset index version {version}.");
            return [.. root.GetProperty("files").EnumerateArray().Select(f => new AssetFileEntry(
                f.GetProperty("path").GetString()!, f.TryGetProperty("group", out var group) ? group.GetString()! : AssetGroups.Core,
                f.GetProperty("file").GetString()!, f.GetProperty("size").GetInt32(), f.GetProperty("bytes").GetInt32(), Gzip(f),
                f.TryGetProperty("detail", out var d) ? new(d.GetProperty("width").GetInt32(), d.GetProperty("height").GetInt32(),
                    [.. d.GetProperty("encodings").EnumerateArray().Select(e => new AssetFileEncoding(
                        (TextureFormat)e.GetProperty("format").GetInt32(), e.GetProperty("file").GetString()!,
                        e.GetProperty("size").GetInt32(), e.GetProperty("bytes").GetInt32(), Gzip(e), Flag(e, "planar"), Flag(e, "pressed")))]) : null, Flag(f, "planar"), Flag(f, "lines")))];
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException($"Invalid asset index. {e.Message}");
        }
        static bool Gzip(JsonElement entry) => Flag(entry, "gzip");
        static bool Flag(JsonElement entry, string name) => entry.TryGetProperty(name, out var value) && value.GetBoolean();
    }
}

/// <summary>How a browser host downloads the files of an export. Group names are those of Assets/packs.json.</summary>
public interface IAssetDownloads
{
    /// <summary>Download a group's files and keep them until <see cref="Release"/>. The core group is there from the start.</summary>
    Task FetchAsync(string group, Action<double> progress, CancellationToken token);
    /// <summary>A downloaded file by its name in the index, or null when its group is not there.</summary>
    byte[]? Read(string file);
    void Release(string group);
    /// <summary>Put a group's files into the browser's cache when nothing else is downloading, without keeping them in memory.</summary>
    void Ahead(string group) { }
}

/// <summary>A texture that shows its preview until the host adds the sharper levels in one encoding.</summary>
public sealed class TextureDetail
{
    private readonly WeakReference<Atlas> _image;
    private readonly AssetFileDetail _detail;

    internal TextureDetail(string path, Atlas image, AssetFileDetail detail) => (Path, _image, _detail) = (path, new(image), detail);

    public string Path { get; }
    /// <summary>The loaded image, or null once nothing uses it.</summary>
    public Atlas? Image => _image.TryGetTarget(out var image) ? image : null;
    public int Width => _detail.Width;
    public int Height => _detail.Height;
    /// <summary>Encodings in order of preference.</summary>
    public IReadOnlyList<TextureFormat> Formats => [.. _detail.Encodings.Select(e => e.Format)];
    /// <summary>Whether the file of an encoding holds what <see cref="TexturePress"/> wrote.</summary>
    public bool Pressed(TextureFormat format) => _detail.Encodings.First(e => e.Format == format).Pressed;
    /// <summary>The file that holds the levels of an encoding.</summary>
    public string File(TextureFormat format) => _detail.Encodings.First(e => e.Format == format).File;
    /// <summary>The levels above the preview, from the content of <see cref="File"/>. A host first restores the blocks of a pressed one.</summary>
    public byte[] Levels(TextureFormat format, byte[] content) =>
        _detail.Encodings.First(e => e.Format == format).Planar ? AssetFiles.Interleave(content, split: false) : content;
}

internal sealed record AssetFileEntry(string Path, string Group, string File, int Size, int Bytes, bool Gzip, AssetFileDetail? Detail, bool Planar = false, bool Lines = false);
internal sealed record AssetFileDetail(int Width, int Height, AssetFileEncoding[] Encodings);
internal sealed record AssetFileEncoding(TextureFormat Format, string File, int Size, int Bytes, bool Gzip, bool Planar, bool Pressed = false);

/// <summary>
/// A downloaded file that knows whether it is a preview, also when a game passes it on to its own Assets.
/// </summary>
internal sealed class AssetStream(byte[] bytes, Action<Atlas>? loaded) : MemoryStream(bytes, false)
{
    private readonly Action<Atlas>? _loaded = loaded;
    public bool Preview => _loaded != null;

    /// <summary>Ask for the sharper levels of an image that was decoded from a preview.</summary>
    public static void Loaded(Stream stream, Atlas image) => (stream as AssetStream)?._loaded?.Invoke(image);
}

/// <summary>Separate files on a web server, downloaded by the page.</summary>
internal sealed class AssetSite(AssetFileEntry[] files, IAssetDownloads downloads, Action added) : AssetSource
{
    private readonly Dictionary<string, AssetFileEntry> _files = files.ToDictionary(f => f.Path, StringComparer.Ordinal);
    private readonly List<TextureDetail> _details = [];
    private AssetLines? _lines;

    public override string Kind => "files";
    public override bool Remote => true;
    public override Stream? Open(string path) =>
        _files.TryGetValue(path, out var entry) && downloads.Read(entry.File) is { } bytes
            ? new AssetStream(entry.Planar ? AssetPlanes.Join(path, bytes) : entry.Lines ? Lines().Join(bytes) : bytes, entry.Detail is { } detail ? image => Add(new(path, image, detail)) : null) : null;
    private AssetLines Lines() => _lines ??= new(downloads.Read(_files[AssetFiles.LinesPath].File) ?? throw new InvalidDataException("The export lacks the lines of its shaders."));
    public override double Weight(string path) => _files.TryGetValue(path, out var entry) ? entry.Size : 0;
    public override Task FetchAsync(string group, Action<double> progress, CancellationToken token) =>
        downloads.FetchAsync(group, progress, token);
    public override void Release(string group)
    {
        if (group != AssetGroups.Core) downloads.Release(group);
    }
    public override void Ahead(string group) => downloads.Ahead(group);

    private void Add(TextureDetail detail)
    {
        lock (_details) _details.Add(detail);
        added();
    }

    public IReadOnlyList<TextureDetail> TakeDetails()
    {
        lock (_details)
        {
            TextureDetail[] taken = [.. _details];
            _details.Clear();
            return taken;
        }
    }
}
