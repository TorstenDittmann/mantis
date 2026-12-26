using System.Reflection;
using System.Text.Json;

namespace Mantis.Game;

/// <summary>
/// Assets/packs.json splits a game's files into named groups that load and unload together, such as one
/// group per level. Each entry is a folder ending in a slash or an exact file path relative to Assets/.
/// Files that match no group belong to the core group, which <see cref="Assets.Load(Assembly)"/> loads.
/// </summary>
/// <example><code>{ "groups": { "town": ["town/"], "forest": ["forest/", "shared/pine.glb"] } }</code></example>
public sealed class AssetGroups
{
    public const string Core = "core";
    public const string FileName = "packs.json";
    public const int MaxGroups = 1024;
    private readonly (string Group, string Pattern)[] _rules;

    public static AssetGroups None { get; } = new([], []);
    /// <summary>Declared groups in file order, not counting the core group.</summary>
    public IReadOnlyList<string> Names { get; }

    private AssetGroups(string[] names, (string, string)[] rules)
    {
        Names = names;
        _rules = rules;
    }

    /// <summary>The group a file belongs to. The longest matching pattern wins.</summary>
    public string GroupOf(string path)
    {
        string group = Core;
        int best = -1;
        foreach (var (name, pattern) in _rules)
            if (pattern.Length > best && (pattern.EndsWith('/') ? path.StartsWith(pattern, StringComparison.Ordinal) : path == pattern))
                (group, best) = (name, pattern.Length);
        return group;
    }

    public static AssetGroups Read(Stream? stream)
    {
        if (stream == null) return None;
        try
        {
            using var doc = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("groups", out var groups) ||
                root.EnumerateObject().Count() != 1 || groups.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("Expected a single 'groups' object.");
            var names = new List<string>();
            var rules = new List<(string, string)>();
            var patterns = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in groups.EnumerateObject())
            {
                string name = group.Name;
                if (name == Core || name.Length is 0 or > 64 || !char.IsAsciiLetterOrDigit(name[0]) ||
                    !name.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '-' or '_'))
                    throw new InvalidDataException($"Invalid group name '{name}'. Use lowercase letters, digits, '-' and '_', and not 'core'.");
                if (names.Count == MaxGroups) throw new InvalidDataException($"More than {MaxGroups} groups.");
                if (group.Value.ValueKind != JsonValueKind.Array || group.Value.GetArrayLength() == 0)
                    throw new InvalidDataException($"Group '{name}' needs an array of folders and files.");
                names.Add(name);
                foreach (var item in group.Value.EnumerateArray())
                {
                    string? pattern = item.ValueKind == JsonValueKind.String ? item.GetString() : null;
                    if (pattern == null || !AssetPack.ValidPath(pattern.TrimEnd('/')) || pattern.EndsWith("//", StringComparison.Ordinal))
                        throw new InvalidDataException($"Group '{name}' has an invalid path '{pattern}'. Use a folder ending in '/' or a file.");
                    if (pattern is "manifest.json" or FileName)
                        throw new InvalidDataException($"'{pattern}' always belongs to the core group.");
                    if (!patterns.Add(pattern)) throw new InvalidDataException($"'{pattern}' is listed twice.");
                    rules.Add((name, pattern));
                }
            }
            return new([.. names], [.. rules]);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Invalid Assets/{FileName}. {e.Message}");
        }
        catch (InvalidDataException e) when (!e.Message.StartsWith("Invalid Assets/", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Invalid Assets/{FileName}. {e.Message}");
        }
    }
}

/// <summary>
/// A group that is loading in the background. Poll it from Draw to show a loading screen. Keep gameplay
/// independent of when a load completes, so replays stay deterministic: decide in a tick to load a level,
/// and enter it once the load reports completion through an explicit input or a presentation-only check.
/// </summary>
public sealed class AssetLoad
{
    private readonly CancellationTokenSource _cancel;
    private double _progress;

    internal AssetLoad(string group, CancellationToken token)
    {
        Group = group;
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(token);
        Task = null!;
    }

    public string Group { get; }
    /// <summary>Completes with the group's assets, or faults with an <see cref="InvalidDataException"/> naming the asset.</summary>
    public Task<Assets> Task { get; private set; }
    /// <summary>From 0 to 1, by the bytes of files fetched and decoded.</summary>
    public double Progress => Volatile.Read(ref _progress);
    public bool IsCompleted => Task.IsCompletedSuccessfully;
    /// <summary>The loaded group. Throws until <see cref="IsCompleted"/>.</summary>
    public Assets Assets => IsCompleted ? Task.Result
        : Task.IsCompleted ? Task.GetAwaiter().GetResult()
        : throw new InvalidOperationException($"Asset group '{Group}' is still loading.");
    internal CancellationToken Token => _cancel.Token;
    internal int Leases;
    internal bool Pinned;

    /// <summary>Stop loading. The task ends as canceled and a later LoadGroup starts again.</summary>
    public void Cancel() => _cancel.Cancel();

    /// <summary>Block until the group is loaded. For tools, tests and hot reload. Games should poll instead.</summary>
    public Assets Wait() => Task.GetAwaiter().GetResult();

    internal void Report(double progress) => Volatile.Write(ref _progress, Math.Clamp(progress, 0, 1));

    internal AssetLoad Start(Func<AssetLoad, Task<Assets>> run)
    {
        Task = run(this);
        return this;
    }
}

/// <summary>A share in a group load. Disposing it withdraws only this caller's interest.</summary>
public sealed class AssetLease : IDisposable
{
    private Assets? _owner;
    private readonly AssetLoad _load;
    private readonly CancellationTokenRegistration _registration;
    internal AssetLease(Assets owner, AssetLoad load, CancellationToken token)
    {
        (_owner, _load) = (owner, load);
        Task = load.Task.WaitAsync(token);
        _registration = token.Register(static state => ((AssetLease)state!).Dispose(), this);
        // Cancellation can run Dispose before Register returns.
        if (Volatile.Read(ref _owner) == null) _registration.Unregister();
    }

    public Task<Assets> Task { get; }
    public double Progress => _load.Progress;

    public void Dispose()
    {
        var owner = Interlocked.Exchange(ref _owner, null);
        if (owner == null) return;
        _registration.Unregister();
        owner.Return(_load);
    }
}

public sealed partial class Assets
{
    private readonly AssetSource _source;
    private readonly byte[] _manifest;
    private readonly AssetGroups _groups;
    // Some of the files of this set did not load.
    private bool _broken;
    private readonly Dictionary<string, AssetLoad> _loads = new(StringComparer.Ordinal);

    private Assets(AssetSource source, byte[] manifest, AssetGroups groups, Assets? parent, string group)
    {
        _source = source;
        _manifest = manifest;
        _groups = groups;
        Parent = parent;
        Group = group;
    }

    /// <summary>The core assets this group was loaded from, or null for the core assets.</summary>
    public Assets? Parent { get; }
    /// <summary>"core", or the name of a group from Assets/packs.json.</summary>
    public string Group { get; }
    /// <summary>Groups declared in Assets/packs.json, not counting the core group.</summary>
    public IReadOnlyList<string> Groups => _groups.Names;
    /// <summary>Groups that finished loading and were not unloaded.</summary>
    public IReadOnlyList<string> LoadedGroups
    {
        get { lock (_loads) return _loads.Values.Where(l => l.IsCompleted).Select(l => l.Group).ToArray(); }
    }
    /// <summary>Where the files come from: embedded, directory, packs, files or callback.</summary>
    public string Source => _source.Kind;

    /// <summary>
    /// Start loading a group in the background, or return the load already started for it. The group's
    /// assets use the same IDs as in an embedded build and fall back to these core assets for other IDs.
    /// </summary>
    public AssetLoad LoadGroup(string group, CancellationToken token = default) =>
        (Parent ?? this).StartGroup(group, token, pin: true);

    /// <summary>
    /// Share a load until the last lease is disposed or cancelled. A manual LoadGroup also pins
    /// the group until Unload. Use leases for all independent owners of a pending request.
    /// </summary>
    public AssetLease AcquireGroup(string group, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var owner = Parent ?? this;
        var load = owner.StartGroup(group, default, pin: false);
        return new(owner, load, token);
    }

    internal void Return(AssetLoad load)
    {
        lock (_loads)
        {
            if (--load.Leases != 0 || load.Pinned || _loads.GetValueOrDefault(load.Group) != load) return;
            Unload(load.Group);
        }
    }

    private AssetLoad StartGroup(string group, CancellationToken token, bool pin)
    {
        if (!_groups.Names.Contains(group))
            throw new ArgumentException(_groups.Names.Count == 0
                ? $"Unknown asset group '{group}'. Declare groups in Assets/{AssetGroups.FileName}."
                : $"Unknown asset group '{group}'. Expected {string.Join(", ", _groups.Names)}.");
        lock (_loads)
        {
            if (!_loads.TryGetValue(group, out var load) || load.Task.IsFaulted || load.Task.IsCanceled)
                _loads[group] = load = new AssetLoad(group, token).Start(Run);
            if (pin) load.Pinned = true;
            else load.Leases++;
            return load;
        }

        async Task<Assets> Run(AssetLoad load)
        {
            await System.Threading.Tasks.Task.Yield();
            var token = load.Token;
            double fetched = _source.Remote ? .5 : 0;
            await _source.FetchAsync(group, p => load.Report(p * fetched), token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            // Browsers run this on the page's thread. Desktop hosts decode on the thread pool.
            return await System.Threading.Tasks.Task.Run(() =>
            {
                var assets = new Assets(_source, _manifest, _groups, this, group);
                double total = 0, done = 0;
                using (var doc = JsonDocument.Parse(_manifest))
                    foreach (var path in assets.Paths(doc.RootElement))
                        total += _source.Weight(path);
                assets.Read(path =>
                {
                    done += path == null ? 0 : _source.Weight(path);
                    load.Report(fetched + (1 - fetched) * (total == 0 ? 1 : done / total));
                }, token);
                load.Report(1);
                return assets;
            }, token).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Say that a group is needed soon, such as the next level. A browser then downloads its files and the sharper
    /// levels of its textures into its own cache while the game runs, so that <see cref="LoadGroup"/> hardly waits for
    /// the network. Nothing is decoded or kept in memory. Hosts that have the files already do nothing.
    /// </summary>
    public void FetchAhead(string group)
    {
        if (Parent != null) { Parent.FetchAhead(group); return; }
        if (!_groups.Names.Contains(group))
            throw new ArgumentException($"Unknown asset group '{group}'. Expected {string.Join(", ", _groups.Names)}.");
        lock (_loads) if (_loads.ContainsKey(group)) return;
        _source.Ahead(group);
    }

    /// <summary>
    /// Forget a group, cancelling it if it is still loading. Its meshes, textures and GPU buffers are freed
    /// once nothing draws or holds them. Live leases defer eviction until the last one returns.
    /// Returns false if no load was removed.
    /// </summary>
    public bool Unload(string group)
    {
        if (Parent != null) return Parent.Unload(group);
        lock (_loads)
        {
            if (_loads.TryGetValue(group, out var current) && current.Leases > 0)
            {
                current.Pinned = false;
                return false;
            }
            if (_loads.Remove(group, out var load)) load.Cancel();
            _source.Release(group);
            return load != null;
        }
    }

    /// <summary>
    /// For hot reload: load and wait for every group that an earlier version of these assets had loaded, so a
    /// rebuilt game's LoadGroup calls complete at once. Groups no longer declared are skipped.
    /// </summary>
    public void RestoreGroups(Assets previous)
    {
        foreach (string group in (previous.Parent ?? previous).LoadedGroups)
            if (Groups.Contains(group)) LoadGroup(group).Wait();
    }

    /// <summary>Load every group and wait. Tools use this to validate a whole game. The exception names every asset that fails.</summary>
    public IReadOnlyList<Assets> LoadAllGroups()
    {
        var loaded = new List<Assets>();
        var failures = new List<string>();
        foreach (var load in Groups.Select(g => LoadGroup(g)).ToArray())
            try { loaded.Add(load.Wait()); }
            catch (InvalidDataException e) { failures.Add(e.Message); }
        return failures.Count == 0 ? loaded : throw Failed(failures);
    }

    // Paths of this group's manifest entries, for progress weights.
    private IEnumerable<string> Paths(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) yield break;
        foreach (var section in root.EnumerateObject())
        {
            if (section.Name == "atlas")
            {
                if (EntryPath("atlas", section.Value) is { } atlas && Mine(section.Value)) yield return atlas;
                continue;
            }
            if (section.Name is "materials" or "sprites" || section.Value.ValueKind != JsonValueKind.Object) continue;
            foreach (var entry in section.Value.EnumerateObject())
                if (Mine(entry.Value) && EntryPath(section.Name, entry.Value) is { } path)
                    yield return path;
        }
    }

    private static string? EntryPath(string section, JsonElement value) =>
        section is "materials" or "sprites" ? null : FilePath(value);

    // A file path, or the "path" of an entry with options such as a streamed sound.
    private static string? FilePath(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Object when value.TryGetProperty("path", out var path) && path.ValueKind == JsonValueKind.String => path.GetString(),
        _ => null
    };

    private bool Mine(JsonElement value)
    {
        string? path = FilePath(value);
        string group = path == null || !AssetPack.ValidPath(path) ? AssetGroups.Core : _groups.GroupOf(path);
        return group == Group;
    }
}

/// <summary>Where an Assets object reads its files.</summary>
internal abstract class AssetSource
{
    public abstract string Kind { get; }
    public virtual string MissingManifest => "Missing Assets/manifest.json.";
    public abstract Stream? Open(string path);
    /// <summary>Fill the buffer from a part of a file. Runs on any thread.</summary>
    public virtual void ReadPart(string path, long offset, Span<byte> buffer)
    {
        using var stream = Open(path) ?? throw new InvalidDataException($"'{path}' is not there any more. Was its group unloaded?");
        if (stream.CanSeek) stream.Position = offset;
        else
        {
            var skipped = new byte[1 << 16];
            for (long left = offset; left > 0;)
            {
                int read = stream.Read(skipped, 0, (int)Math.Min(left, skipped.Length));
                if (read == 0) throw new EndOfStreamException();
                left -= read;
            }
        }
        stream.ReadExactly(buffer);
    }
    /// <summary>Progress weight of a file, normally its size in bytes.</summary>
    public virtual double Weight(string path) => 1;
    /// <summary>True when groups must be downloaded before they can be opened.</summary>
    public virtual bool Remote => false;
    public virtual Task FetchAsync(string group, Action<double> progress, CancellationToken token) => Task.CompletedTask;
    public virtual void Release(string group) { }
    public virtual void Ahead(string group) { }
}

internal sealed class CallbackSource(byte[] manifest, Func<string, Stream?> open) : AssetSource
{
    public override string Kind => "callback";
    public override Stream? Open(string path) => path == "manifest.json" ? new MemoryStream(manifest, false) : open(path);
}

internal sealed class DirectorySource(string root) : AssetSource
{
    public override string Kind => "directory";
    public override string MissingManifest => $"Missing manifest.json in '{root}'.";
    public override Stream? Open(string path)
    {
        string file = Path.Combine(root, path);
        return File.Exists(file) ? File.OpenRead(file) : null;
    }
    public override double Weight(string path)
    {
        var file = new FileInfo(Path.Combine(root, path));
        return file.Exists ? file.Length : 0;
    }
}

internal sealed class ResourceSource(Assembly assembly, Dictionary<string, string> resources) : AssetSource
{
    public override string Kind => "embedded";
    public override Stream? Open(string path) =>
        resources.TryGetValue(path, out string? name) ? assembly.GetManifestResourceStream(name) : null;
    public override double Weight(string path)
    {
        using var stream = Open(path);
        return stream?.Length ?? 0;
    }
}
