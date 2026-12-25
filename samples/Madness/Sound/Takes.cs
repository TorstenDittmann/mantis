using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recordings, by family. "step_snow" stands for step_snow_0, step_snow_1 and so on. A family hands out its takes in a shuffled order and never
/// the same one twice in a row. The order depends on nothing but how often it was asked.
/// </summary>
internal sealed class Takes
{
    private static Dictionary<string, SoundClip[]> Families = Sorted([Stock.Core]); private static string _there = ""; private static readonly HashSet<string> Fetched = [], Nowhere = [];
    private static Dictionary<string, SoundClip[]> Sorted(IEnumerable<Assets> from) => from.SelectMany(a => a.Sounds).DistinctBy(s => s.Key)
        .Where(s => s.Key.StartsWith("sound_", StringComparison.Ordinal)).Select(s => (Name: s.Key["sound_".Length..], s.Value))
        .GroupBy(s => s.Name.LastIndexOf('_') is > 0 and var i && int.TryParse(s.Name[(i + 1)..], out _) ? s.Name[..i] : s.Name)
        .ToDictionary(g => g.Key, g => g.OrderBy(s => s.Name.Length).ThenBy(s => s.Name, StringComparer.Ordinal).Select(s => s.Value).ToArray());

    /// <summary>Look again at what is in memory, after groups have come or gone.</summary>
    public static void Gather()
    {
        var there = Stock.Core.LoadedGroups.Where(g => g.StartsWith("heard-", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray(); string all = string.Join(' ', there); if (all == _there) return;
        _there = all; Fetched.Clear(); Nowhere.Clear(); Families = Sorted([Stock.Core, .. there.Select(g => Stock.Core.LoadGroup(g).Assets)]);
    }

    /// <summary>For <c>Art/play.cs</c>: while this is set, nothing sounds or loads, and it names every family that somebody asks for in this thread.</summary>
    [ThreadStatic] public static HashSet<string>? Asked;

    // A recording of another chapter comes a moment late, once, and stays until the chapter ends.
    private static bool Find(string family, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out SoundClip[]? clips)
    {
        if (Asked is { } asked) { asked.Add(family); clips = null; return false; }
        if (Families.TryGetValue(family, out clips)) return true; if (Nowhere.Contains(family)) return false; if (Shelves.Of(family) is not { } group || !Stock.Core.Groups.Contains(group)) { Nowhere.Add(family); return false; }
        var load = Stock.Core.LoadGroup(group); if (!load.IsCompleted && Fetched.Add(group) && Environment.GetEnvironmentVariable("MAD_SOUND") == "log") Console.Error.WriteLine($"[sound] {family} is not in a group of this chapter"); if (!load.IsCompleted) return false; Gather(); if (Families.TryGetValue(family, out clips)) return true; Nowhere.Add(family); return false;
    }
    private readonly Dictionary<string, (uint Asked, int Last)> _state = [];

    public void Reset() => _state.Clear();
    public static bool Has(string family) => Find(family, out _);
    /// <summary>One certain take, or null when the sounds have not been prepared.</summary>
    public static SoundClip? Get(string family, int take = 0) => Find(family, out var clips) ? clips[Math.Clamp(take, 0, clips.Length - 1)] : null;

    /// <summary>The next take, and a number from 0 to 1 to vary its pitch with.</summary>
    public (SoundClip Clip, float Chance)? Next(string family)
    {
        if (!Find(family, out var clips)) return null; var (asked, last) = _state.GetValueOrDefault(family, (0u, -1));
        uint h = 2166136261; foreach (char c in family) h = (h ^ c) * 16777619; h = (h ^ asked) * 2654435761; h ^= h >> 15; h *= 2246822519; h ^= h >> 13;
        int take = clips.Length < 2 ? 0 : (int)(h % (uint)(clips.Length - (last >= 0 ? 1 : 0))); if (clips.Length > 1 && last >= 0 && take >= last) take++;
        _state[family] = (asked + 1, take); return (clips[take], (h >> 8 & 1023) / 1023f);
    }
}
