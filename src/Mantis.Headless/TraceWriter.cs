using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Headless;

/// <summary>Write at most one segment of frames into memory, then publish the directory atomically.</summary>
internal sealed class TraceWriter : IDisposable
{
    private readonly string _destination, _stage;
    private readonly JsonArray _hashes = [];
    // Each byte describes one segment. Avoid scanning an hour for an event that never occurred.
    // Fall back to a plain archive for very high cardinality or unusually long object IDs.
    private Dictionary<string, byte[]>? _activity = new(StringComparer.Ordinal);
    private JsonObject? _previous;
    private readonly MemoryStream _buffer = new();
    private Utf8JsonWriter? _json;
    private int _frames;
    private bool _published;

    public TraceWriter(string path)
    {
        _destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (Path.Exists(_destination)) throw new IOException("Choose a new directory for --segments.");
        _stage = Path.Combine(Path.GetDirectoryName(_destination)!, $".trace-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_stage);
    }

    public void Append(JsonObject frame)
    {
        if (_json == null)
        {
            _json = new Utf8JsonWriter(_buffer);
            _json.WriteStartArray();
        }
        if (_activity != null)
        {
            int part = _frames / TraceArchive.SegmentTicks;
            foreach (var (id, fields) in frame["state"]!.AsObject())
            {
                if (!TryIndex(id, out var flags)) break;
                if (_previous != null && (flags[part] & 1) == 0 && !JsonNode.DeepEquals(_previous[id], fields)) flags[part] |= 1;
            }
            foreach (var item in frame["events"]!.AsArray())
                if (item!["reason"] != null && TryIndex(item["objectId"]!.GetValue<string>(), out var flags))
                    flags[part] |= 2;
        }
        _previous = _activity != null ? frame["state"]!.AsObject() : null;
        frame.WriteTo(_json);
        if (_json.BytesCommitted + _json.BytesPending + 1 > TraceArchive.MaxFileBytes)
            throw new InvalidDataException("Trace segment exceeds 16 MiB. Use a smaller debug snapshot.");
        if (++_frames % TraceArchive.SegmentTicks == 0) Flush();
    }

    private bool TryIndex(string id, out byte[] flags)
    {
        if (_activity != null && _activity.TryGetValue(id, out flags!)) return true;
        if (_activity == null || _activity.Count == 4096 || id.Length > 128)
        {
            _activity = null;
            flags = [];
            return false;
        }
        flags = new byte[TraceArchive.MaxTick / TraceArchive.SegmentTicks + 1];
        _activity.Add(id, flags);
        return true;
    }

    private void Flush()
    {
        if (_json == null) return;
        _json.WriteEndArray();
        _json.Dispose();
        _json = null;
        var payload = _buffer.GetBuffer().AsSpan(0, (int)_buffer.Length);
        File.WriteAllBytes(Path.Combine(_stage, TraceArchive.PartName(_hashes.Count)), payload);
        _hashes.Add(Convert.ToHexStringLower(SHA256.HashData(payload)));
        _buffer.SetLength(0);
    }

    public void Publish(JsonObject summary)
    {
        Flush();
        var manifest = new JsonObject
        {
            ["layout"] = TraceArchive.Layout, ["summary"] = summary.DeepClone(), ["sha256"] = _hashes
        };
        if (_activity != null)
        {
            var index = new JsonObject();
            foreach (var (id, flags) in _activity) index[id] = Convert.ToBase64String(flags, 0, _hashes.Count);
            manifest["activity"] = index;
        }
        var bytes = JsonSerializer.SerializeToUtf8Bytes(manifest);
        if (bytes.Length > TraceArchive.MaxFileBytes && manifest.Remove("activity"))
            bytes = JsonSerializer.SerializeToUtf8Bytes(manifest);
        if (bytes.Length > TraceArchive.MaxFileBytes) throw new InvalidDataException("Archive manifest exceeds 16 MiB.");
        File.WriteAllBytes(Path.Combine(_stage, TraceArchive.FileName), bytes);
        Directory.Move(_stage, _destination);
        _published = true;
    }

    public void Dispose()
    {
        _json?.Dispose();
        _buffer.Dispose();
        if (!_published && Directory.Exists(_stage)) Directory.Delete(_stage, true);
    }
}
