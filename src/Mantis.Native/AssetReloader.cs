using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Native;

/// <summary>
/// Finds new assets for a <see cref="LoopHost"/>: either the signal file of <c>mantis play --watch</c>, or a
/// directory it watches itself. Loading failures are reported without touching the running assets.
/// </summary>
internal sealed class AssetReloader(LoopOptions options, Assembly assembly)
{
    internal sealed record Loaded(long Revision, Assembly Assembly, Assets Assets, Assets Previous);

    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);
    private readonly List<JsonObject> _outcomes = [];
    private TimeSpan _next;
    private DateTime _stamp;
    private long _revision;
    // Directory watching: the newest write time seen, and whether it held still for one check.
    private DateTime _seen = Newest(options.WatchAssets);
    private DateTime _pending;

    public IReadOnlyList<JsonObject> Outcomes => _outcomes;

    public Loaded? Poll(TimeSpan now)
    {
        if (now < _next) return null;
        _next = now + Interval;
        string? directory = options.ReloadSignal != null ? Signal() : Changed();
        if (directory == null) return null;
        var previous = Assets.Load(assembly);
        Assets next;
        try { next = Assets.LoadDirectory(directory); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            Reject(_revision, e.GetBaseException().Message);
            return null;
        }
        Assets.Replace(assembly, next);
        return new(_revision, assembly, next, previous);
    }

    public void Accept(Loaded loaded) => Report(new JsonObject { ["event"] = "reloaded", ["revision"] = loaded.Revision });

    public void Reject(long revision, string error)
    {
        Report(new JsonObject { ["event"] = "rejected", ["revision"] = revision, ["error"] = error });
        Console.Error.WriteLine($"Mantis hot reload: {error}");
    }

    private void Report(JsonObject outcome) => _outcomes.Add(outcome);

    private string? Signal()
    {
        try
        {
            if (!File.Exists(options.ReloadSignal)) return null;
            var stamp = File.GetLastWriteTimeUtc(options.ReloadSignal);
            if (stamp == _stamp) return null;
            var data = JsonNode.Parse(File.ReadAllText(options.ReloadSignal)) as JsonObject;
            _stamp = stamp;
            if (data?["revision"]?.GetValue<long>() is not long revision || revision <= _revision) return null;
            _revision = revision;
            if (data["status"]?.GetValue<string>() != "ready")
            {
                Reject(revision, data["error"]?.GetValue<string>() ?? "Preparation failed.");
                return null;
            }
            return data["assets"]?.GetValue<string>();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return null; // The CLI replaces the file atomically. Try again at the next poll.
        }
    }

    // Reload once the newest write time changed and then held for one check, so a file saved in several writes loads once.
    private string? Changed()
    {
        DateTime newest;
        try { newest = Newest(options.WatchAssets); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        if (newest == _seen)
        {
            _pending = default;
            return null;
        }
        if (newest != _pending)
        {
            _pending = newest;
            return null;
        }
        _seen = newest;
        _pending = default;
        _revision++;
        return options.WatchAssets;
    }

    private static DateTime Newest(string? directory)
    {
        if (directory == null || !Directory.Exists(directory)) return default;
        var newest = Directory.GetLastWriteTimeUtc(directory);
        foreach (var file in Directory.EnumerateFileSystemEntries(directory, "*", SearchOption.AllDirectories))
        {
            var stamp = File.GetLastWriteTimeUtc(file);
            if (stamp > newest) newest = stamp;
        }
        return newest;
    }
}
