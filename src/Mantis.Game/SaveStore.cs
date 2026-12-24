using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>The caller owns Data. StoredVersion is the version before any in-memory migrations.</summary>
public sealed record SaveData(JsonObject Data, int StoredVersion, bool Recovered);

/// <summary>Opaque copies for a browser host to persist together, for example in one IndexedDB transaction.</summary>
public sealed record SaveImage(byte[]? Current, byte[]? Previous);

/// <summary>Versioned JSON slots with a verified fallback. Omit directory for an in-memory store.</summary>
public sealed class SaveStore
{
    public const int MaxBytes = 4 * 1024 * 1024;
    private const string Format = "mantis.save/1";
    private const int Digest = SHA256.HashSizeInBytes;
    private readonly string? _directory;
    private readonly Dictionary<string, SaveImage> _memory = [];
    private readonly Dictionary<int, Func<JsonObject, JsonObject>> _steps;
    private readonly object _gate = new();

    public int Version { get; }

    /// <param name="version">The positive game schema version written by this store.</param>
    /// <param name="migrations">Each key v supplies a pure transform from schema v to v+1.</param>
    /// <param name="directory">A trusted per-game directory owned by the host, or null for memory.</param>
    public SaveStore(int version, IReadOnlyDictionary<int, Func<JsonObject, JsonObject>>? migrations = null,
        string? directory = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Version = version;
        _steps = migrations is null ? [] : new(migrations);
        if (_steps.Any(step => step.Key < 1 || step.Key >= version || step.Value is null))
            throw new ArgumentException("Each migration must advance a positive version below the current version.", nameof(migrations));
        if (directory != null) _directory = Directory.CreateDirectory(directory).FullName;
    }

    /// <summary>Absent slots return null. Loading a migrated or recovered profile never mutates storage.</summary>
    public SaveData? Load(string slot)
    {
        Validate(slot);
        lock (_gate) return Read(slot).Result;
    }

    /// <summary>
    /// Like <see cref="Load(string)"/>, but a slot whose copies are both unreadable starts empty instead of throwing.
    /// Its files move aside, to the same names with <c>.damaged</c> at the end, and replace older ones there. An
    /// in-memory slot drops them. A save from a newer version or a failed migration still throws.
    /// </summary>
    public SaveData? Load(string slot, out bool damaged)
    {
        Validate(slot);
        lock (_gate)
        {
            damaged = false;
            if (Find(slot, out var current, out var previous) is { } found) return found.Result;
            if (current is null && previous is null) return null;
            // Look again with the slot to ourselves, because another process may be in the middle of a save.
            using var lease = Lease(slot);
            if (Find(slot, out _, out _) is { } saved) return saved.Result;
            damaged = true;
            if (_directory is null) _memory.Remove(slot);
            else
                foreach (string path in new[] { PathFor(slot), PathFor(slot) + ".bak" })
                    if (File.Exists(path)) File.Move(path, path + ".damaged", overwrite: true);
            return null;
        }
    }

    /// <summary>Commit a complete current-schema profile. Never rotate a corrupt copy over a good backup.</summary>
    public void Save(string slot, JsonObject data)
    {
        Validate(slot);
        ArgumentNullException.ThrowIfNull(data);
        byte[] bytes = Encode(slot, data);
        lock (_gate)
        {
            // Serialize writers sharing a directory, including other processes. Contention raises IOException.
            using var lease = Lease(slot);
            var (existing, intact) = Read(slot);
            if (_directory is null)
                _memory[slot] = new(bytes, intact);
            else
                Commit(PathFor(slot), bytes, existing is { Recovered: false });
        }
    }

    private FileStream? Lease(string slot) => _directory is null ? null : new FileStream(PathFor(slot) + ".lock",
        FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    /// <summary>Seed an unused in-memory slot from host storage. Validate the bytes on Load or Save.</summary>
    public void Import(string slot, SaveImage image)
    {
        Validate(slot);
        ArgumentNullException.ThrowIfNull(image);
        if (_directory != null) throw new InvalidOperationException("Import requires an in-memory store.");
        lock (_gate)
        {
            if (!_memory.TryAdd(slot, Copy(image)))
                throw new InvalidOperationException($"Slot '{slot}' is already initialized.");
        }
    }

    /// <summary>Return a detached snapshot of an in-memory slot, or null if it has never been saved.</summary>
    public SaveImage? Export(string slot)
    {
        Validate(slot);
        if (_directory != null) throw new InvalidOperationException("Export requires an in-memory store.");
        lock (_gate) return _memory.TryGetValue(slot, out var image) ? Copy(image) : null;
    }

    internal static void Validate(string slot)
    {
        if (string.IsNullOrEmpty(slot) || slot.Length > 64 || slot.Any(c =>
            !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c != '-' && c != '_'))
            throw new ArgumentException("Use 1–64 lowercase ASCII letters, digits, dashes or underscores.", nameof(slot));
    }

    private static SaveImage Copy(SaveImage image)
    {
        // Preserve the distinction between a missing copy and an oversized, unreadable one.
        static byte[]? Clone(byte[]? bytes) => bytes is { Length: > MaxBytes } ? [] : bytes?.ToArray();
        return new(Clone(image.Current), Clone(image.Previous));
    }

    private byte[] Encode(string slot, JsonObject data)
    {
        using var stream = new MemoryStream();
        stream.Position = Digest;
        // Use the reader's depth limit so a successful save can always be read back.
        using (var writer = new Utf8JsonWriter(stream, new() { MaxDepth = 64 }))
        {
            writer.WriteStartObject();
            writer.WriteString("format", Format);
            writer.WriteString("slot", slot);
            writer.WriteNumber("version", Version);
            writer.WritePropertyName("data");
            data.WriteTo(writer);
            writer.WriteEndObject();
        }
        if (stream.Length > MaxBytes) throw new InvalidDataException($"Slot '{slot}' exceeds {MaxBytes} bytes.");
        byte[] bytes = stream.ToArray();
        SHA256.HashData(bytes.AsSpan(Digest), bytes.AsSpan(0, Digest));
        return bytes;
    }

    // The first readable copy, or null when there is none.
    private (SaveData Result, byte[] Intact)? Find(string slot, out byte[]? current, out byte[]? previous)
    {
        _memory.TryGetValue(slot, out var image);
        previous = null;
        current = _directory is null ? image?.Current : ReadFile(PathFor(slot));
        if (Decode(current, slot) is { } primary) return (primary, current!);
        previous = _directory is null ? image?.Previous : ReadFile(PathFor(slot) + ".bak");
        return Decode(previous, slot) is { } backup ? (backup with { Recovered = true }, previous!) : null;
    }

    private (SaveData? Result, byte[]? Intact) Read(string slot)
    {
        if (Find(slot, out var current, out var previous) is { } found) return found;
        if (current is null && previous is null) return (null, null);
        throw new InvalidDataException($"Slot '{slot}' has no intact save or backup.");
    }

    private SaveData? Decode(byte[]? bytes, string slot)
    {
        if (bytes is null || bytes.Length <= Digest) return null;
        var body = bytes.AsSpan(Digest);
        Span<byte> hash = stackalloc byte[Digest];
        SHA256.HashData(body, hash);
        if (!bytes.AsSpan(0, Digest).SequenceEqual(hash)) return null;
        JsonObject? root;
        try { root = JsonNode.Parse(body, documentOptions: new() { AllowDuplicateProperties = false }) as JsonObject; }
        catch (JsonException) { return null; }
        if (root?["format"] is not JsonValue format || !format.TryGetValue<string>(out var name)) return null;
        if (name != Format) throw new NotSupportedException($"Slot '{slot}' uses unsupported save format '{name}'.");
        if (root["slot"] is not JsonValue key || !key.TryGetValue<string>(out var id) || id != slot
            || root["version"] is not JsonValue schema || !schema.TryGetValue<int>(out int version) || version < 1
            || root["data"] is not JsonObject data) return null;

        // An incompatible but intact save must never cause a silent downgrade to the backup.
        if (version > Version)
            throw new NotSupportedException($"Slot '{slot}' needs schema {version}, this game supports {Version}.");
        root.Remove("data");
        for (int v = version; v < Version; v++)
        {
            if (!_steps.TryGetValue(v, out var transform))
                throw new NotSupportedException($"Slot '{slot}' needs a migration from {v} to {v + 1}.");
            data = transform(data) ?? throw new InvalidDataException($"Slot '{slot}' migration from {v} returned null.");
        }
        return new(data, version, false);
    }

    private string PathFor(string slot) => Path.Combine(_directory!, $"mantis-{slot}.sav");

    private static byte[]? ReadFile(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            long length = stream.Length;
            if (length > MaxBytes) return [];
            byte[] bytes = new byte[length];
            stream.ReadExactly(bytes);
            return bytes;
        }
        catch (FileNotFoundException) { return null; }
        catch (EndOfStreamException) { return []; }
    }

    private static void Commit(string path, byte[] bytes, bool rotate)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            if (rotate) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
    }
}
