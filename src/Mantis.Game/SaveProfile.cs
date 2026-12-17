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
    private Action<JsonObject>? _commit;

    public GameProfile(string id, int version, IReadOnlyDictionary<int, Func<JsonObject, JsonObject>>? migrations = null)
    {
        SaveStore.Validate(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        _id = id;
        _version = version;
        _migrations = migrations;
    }

    public bool Enabled => _commit != null;
    public SaveData? Current { get; private set; }

    /// <summary>Save explicitly at a game boundary. Returns false when detached. Storage failures propagate.</summary>
    public bool Save(JsonObject data)
    {
        if (_commit is null) return false;
        var snapshot = (JsonObject)data.DeepClone();
        _commit(snapshot);
        Current = new(snapshot, _version, false);
        return true;
    }

    /// <summary>Hosts detach before replay, including any subsequent takeover.</summary>
    public void Close()
    {
        _commit = null;
        Current = null;
    }

    public void OpenFiles(string directory)
    {
        var store = new SaveStore(_version, _migrations, directory);
        Current = store.Load(_id);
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
            try { return Convert.FromBase64String(encoded); }
            catch (FormatException) { return []; }
        }

        SaveStore Open()
        {
            var store = new SaveStore(_version, _migrations);
            store.Import(_id, new(Read(key), Read(previous)));
            return store;
        }

        Current = Open().Load(_id);
        _commit = data =>
        {
            // Stage against the durable pair, including on retries after a quota error.
            var store = Open();
            store.Save(_id, data);
            var image = store.Export(_id)!;
            if (image.Previous != null) write(previous, Convert.ToBase64String(image.Previous));
            write(key, Convert.ToBase64String(image.Current!));
        };
    }
}
