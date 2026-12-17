using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Checksummed, indexed frame segments. The reader retains one decoded segment at a time.</summary>
public sealed class TraceArchive
{
    public const int MaxTick = Game.TicksPerSecond * 60 * 60;
    public const int SegmentTicks = 600;
    public const int MaxFileBytes = 16 * 1024 * 1024;
    public const string FileName = "manifest.json";
    public const string Layout = "mantis.segments/1";

    private readonly string _directory;
    private readonly string[] _hashes;
    private readonly int _last;
    private readonly Dictionary<string, byte[]>? _activity;
    private int _current = -1;
    private JsonArray? _cache;

    public JsonObject Summary { get; }
    public static string PartName(int index) => $"{index:D6}.json";

    public TraceArchive(string directory)
    {
        _directory = Path.GetFullPath(directory);
        var root = ReadJson(Read(FileName)) as JsonObject ?? throw new InvalidDataException("Missing archive manifest.");
        string layout = TraceData.Required<string>(root["layout"], "layout");
        if (layout != Layout)
            throw new InvalidDataException($"Unsupported archive layout '{layout}'. Expected {Layout}.");
        if (root["summary"] is not JsonObject summary || root["sha256"] is not JsonArray hashes)
            throw new InvalidDataException("Invalid archive manifest.");
        TraceData.ValidateHeader(summary);
        _last = TraceData.Required<int>(summary["tick"], "tick");
        if (_last is < 0 or > MaxTick || hashes.Count != _last / SegmentTicks + 1)
            throw new InvalidDataException("Invalid archive length.");
        _hashes = new string[hashes.Count];
        for (int i = 0; i < hashes.Count; i++)
        {
            string hash = TraceData.Required<string>(hashes[i], "sha256");
            if (hash.Length != 64 || !hash.All(char.IsAsciiHexDigit))
                throw new InvalidDataException($"Invalid digest for segment {i}.");
            _hashes[i] = hash;
        }
        if (root["activity"] is JsonObject index)
        {
            _activity = new(StringComparer.Ordinal);
            if (index.Count > 4096) throw new InvalidDataException("Too many indexed objects.");
            foreach (var (id, value) in index)
            {
                var flags = new byte[_hashes.Length];
                if (!Convert.TryFromBase64String(TraceData.Required<string>(value, "activity"), flags, out int n)
                    || n != flags.Length || flags.Any(bits => bits > 3))
                    throw new InvalidDataException("Invalid segment activity index.");
                _activity.Add(id, flags);
            }
        }
        Summary = summary;
        Frame(_last); // Verify the end state before exposing a summary.
    }

    /// <summary>Whether a segment may contain a state change or rejected event for this object.</summary>
    public bool MayContain(int tick, string objectId, bool change, bool rejection)
    {
        if (tick < 0 || tick > _last) throw new ArgumentOutOfRangeException(nameof(tick));
        if (_activity == null) return true;
        int mask = (change ? 1 : 0) | (rejection ? 2 : 0);
        return _activity.TryGetValue(objectId, out var flags) && (flags[tick / SegmentTicks] & mask) != 0;
    }

    public JsonObject Frame(int tick)
    {
        if (tick < 0 || tick > _last) throw new ArgumentOutOfRangeException(nameof(tick));
        int part = tick / SegmentTicks;
        if (part != _current)
        {
            var bytes = Read(PartName(part));
            if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(_hashes[part], StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Checksum mismatch for segment {part}.");
            int first = part * SegmentTicks;
            if (ReadJson(bytes) is not JsonArray frames || frames.Count != Math.Min(SegmentTicks, _last - first + 1))
                throw new InvalidDataException($"Invalid frame count for segment {part}.");
            for (int i = 0; i < frames.Count; i++) TraceData.ValidateFrame(Summary, frames[i], first + i);
            _cache = frames;
            _current = part;
        }
        return _cache![tick % SegmentTicks]!.AsObject();
    }

    private static JsonNode? ReadJson(byte[] bytes) =>
        JsonNode.Parse(bytes, documentOptions: new() { AllowDuplicateProperties = false });

    private byte[] Read(string name)
    {
        string path = Path.Combine(_directory, name);
        if (new FileInfo(path).LinkTarget != null) throw new InvalidDataException($"Linked archive file '{name}'.");
        using var stream = File.OpenRead(path);
        if (stream.Length > MaxFileBytes) throw new InvalidDataException($"Archive file '{name}' is too large.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
