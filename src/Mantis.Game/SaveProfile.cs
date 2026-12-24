using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Opt in to one host-managed local profile. Return the same instance for the game's lifetime.</summary>
public interface IProfileGame
{
    GameProfile Profile { get; }
}

/// <summary>Standalone live hosts open storage before the first reset. Replays and headless runs stay detached.</summary>
public sealed class GameProfile
{
    private readonly string _id;
    private readonly int _version;
    private readonly IReadOnlyDictionary<int, Func<JsonObject, JsonObject>>? _migrations;
    private readonly object _gate = new();
    private Action<JsonObject>? _commit;
    private SaveData? _current;
    // The bytes of the last background save. Current reads them only when a game asks.
    private byte[]? _unread;
    private byte[]? _waiting;
    private bool _writing;
    private volatile Exception? _saveError;

    public GameProfile(string id, int version, IReadOnlyDictionary<int, Func<JsonObject, JsonObject>>? migrations = null)
    {
        SaveStore.Validate(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        _id = id;
        _version = version;
        _migrations = migrations;
    }

    public bool Enabled => _commit != null;

    public SaveData? Current
    {
        get
        {
            if (_unread is { } bytes) (_current, _unread) = (new(Parse(bytes), _version, false), null);
            return _current;
        }
        private set => (_current, _unread) = (value, null);
    }

    /// <summary>
    /// True when the stored profile and its backup were both unreadable, as after a power cut during the first save.
    /// The game starts without a profile then, and should say so.
    /// </summary>
    public bool Damaged { get; private set; }

    /// <summary>
    /// What went wrong in the last <see cref="SaveInBackground"/>, or null when it was written or still waits.
    /// </summary>
    public Exception? SaveError => _saveError;

    /// <summary>Save explicitly at a game boundary. Returns false when detached. Storage failures propagate.</summary>
    public bool Save(JsonObject data)
    {
        if (_commit is null) return false;
        Settle();
        var snapshot = (JsonObject)data.DeepClone();
        _commit(snapshot);
        _saveError = null;
        Current = new(snapshot, _version, false);
        return true;
    }

    /// <summary>
    /// Save without holding up the game, for an autosave in the middle of play: <see cref="Save"/> waits until the
    /// disk has the data. This copies the data and returns, and another thread writes it. A newer call replaces one
    /// that still waits, and the process does not end before the last one is written. Read <see cref="SaveError"/> to
    /// tell the player about a failure. Returns false when detached. A browser has no other thread and writes at once.
    /// </summary>
    public bool SaveInBackground(JsonObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (_commit is not { } commit) return false;
        byte[] bytes = Encoding.UTF8.GetBytes(data.ToJsonString());
        _unread = bytes;
        if (OperatingSystem.IsBrowser())
        {
            Write(commit, bytes);
            return true;
        }
        lock (_gate)
        {
            _waiting = bytes;
            if (_writing) return true;
            _writing = true;
        }
        // Not a background thread, so that the process waits for it.
        new Thread(() =>
        {
            while (true)
            {
                byte[] next;
                lock (_gate)
                {
                    if (_waiting == null)
                    {
                        _writing = false;
                        Monitor.PulseAll(_gate);
                        return;
                    }
                    (next, _waiting) = (_waiting, null);
                }
                Write(commit, next);
            }
        }) { Name = "Mantis save" }.Start();
        return true;
    }

    private void Write(Action<JsonObject> commit, byte[] bytes)
    {
        try
        {
            commit(Parse(bytes));
            _saveError = null;
        }
        catch (Exception e) { _saveError = e; }
    }

    private static JsonObject Parse(byte[] bytes) => (JsonObject)JsonNode.Parse(bytes)!;

    // Wait for a save that is on its way.
    private void Settle()
    {
        lock (_gate)
            while (_writing)
                Monitor.Wait(_gate);
    }

    /// <summary>Hosts detach before replay, including any subsequent takeover. Waits for a save that is on its way.</summary>
    public void Close()
    {
        Settle();
        _commit = null;
        Current = null;
        Damaged = false;
    }

    public void OpenFiles(string directory)
    {
        var store = new SaveStore(_version, _migrations, directory);
        Current = store.Load(_id, out bool damaged);
        Damaged = damaged;
        _commit = data => store.Save(_id, data);
    }

    /// <summary>Use two independent keys so a malformed primary entry never hides a good backup.</summary>
    public void OpenBrowser(Func<string, string?> read, Action<string, string> write)
    {
        string key = "mantis.profile." + _id;
        string previous = key + ".bak";

        byte[]? Read(string name)
        {
            string? encoded = read(name);
            if (encoded is null) return null;
            if (encoded.Length > (SaveStore.MaxBytes + 2) / 3 * 4) return [];
            try { return encoded.StartsWith(Packed, StringComparison.Ordinal) ? Unpack(encoded) : Convert.FromBase64String(encoded); }
            catch (Exception e) when (e is FormatException or InvalidDataException) { return []; }
        }

        SaveStore Open()
        {
            var store = new SaveStore(_version, _migrations);
            store.Import(_id, new(Read(key), Read(previous)));
            return store;
        }

        Current = Open().Load(_id, out bool damaged);
        Damaged = damaged;
        _commit = data =>
        {
            // Stage against the durable pair, including on retries after a quota error.
            var store = Open();
            // Two unreadable copies stay where they are until this save replaces the first.
            if (damaged) store.Load(_id, out _);
            store.Save(_id, data);
            var image = store.Export(_id)!;
            if (image.Previous != null) write(previous, Pack(image.Previous));
            write(key, Pack(image.Current!));
        };
    }

    // A browser gives a site about five million characters for everything it stores, and a profile takes two copies in
    // base64. Large ones are compressed, which makes JSON several times smaller.
    private const string Packed = "deflate:";
    private const int PackFrom = 64 * 1024;

    private static string Pack(byte[] bytes)
    {
        if (bytes.Length < PackFrom) return Convert.ToBase64String(bytes);
        using var small = new MemoryStream();
        using (var deflate = new DeflateStream(small, CompressionLevel.Fastest, leaveOpen: true)) deflate.Write(bytes);
        return Packed + Convert.ToBase64String(small.GetBuffer(), 0, (int)small.Length);
    }

    private static byte[] Unpack(string encoded)
    {
        using var deflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(encoded[Packed.Length..])), CompressionMode.Decompress);
        using var bytes = new MemoryStream();
        var part = new byte[64 * 1024];
        for (int n; (n = deflate.Read(part)) > 0;)
        {
            if (bytes.Length + n > SaveStore.MaxBytes) return [];
            bytes.Write(part, 0, n);
        }
        return bytes.ToArray();
    }
}
