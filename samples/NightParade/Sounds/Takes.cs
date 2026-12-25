using Mantis.Game;

namespace MantisProject.Sounds;

/// <summary>
/// The recordings, by family. "clash" stands for clash_0, clash_1 and so on. A family hands out its takes in a shuffled
/// order and never the same one twice in a row. The order depends on nothing but how often it was asked.
/// </summary>
internal sealed class Takes
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dictionary<string, SoundClip[]> Families = Files.Sounds
        .Select(s => (Name: s.Key, s.Value))
        .GroupBy(s => s.Name.LastIndexOf('_') is > 0 and var i && int.TryParse(s.Name[(i + 1)..], out _) ? s.Name[..i] : s.Name)
        .ToDictionary(g => g.Key, g => g.OrderBy(s => s.Name.Length).ThenBy(s => s.Name, StringComparer.Ordinal).Select(s => s.Value).ToArray());

    private readonly Dictionary<string, (int Asked, int Last)> _state = [];

    public void Reset() => _state.Clear();
    public static bool Has(string family) => Families.ContainsKey(family);
    public static int Count(string family) => Families.TryGetValue(family, out var clips) ? clips.Length : 0;
    /// <summary>One certain take, or null when the sounds have not been prepared.</summary>
    public static SoundClip? Get(string family, int take = 0) => Families.TryGetValue(family, out var clips) ? clips[Math.Clamp(take, 0, clips.Length - 1)] : null;

    /// <summary>One take by its whole name, such as bed_drops_2, or the first of a family.</summary>
    public static SoundClip? Named(string name) => Get(name) ?? (name.LastIndexOf('_') is > 0 and var i && int.TryParse(name.AsSpan(i + 1), out int take) ? Get(name[..i], take) : null);

    /// <summary>How long a take plays, in ticks.</summary>
    public static int Ticks(string family, int take = 0) => Get(family, take) is { } clip ? (int)(clip.Frames * 60L / clip.Rate) : 0;

    /// <summary>The next take, and a number from 0 to 1 to vary its pitch with.</summary>
    public (SoundClip Clip, float Chance)? Next(string family)
    {
        if (!Families.TryGetValue(family, out var clips)) return null;
        var (asked, last) = _state.GetValueOrDefault(family, (0, -1));
        uint h = Hash(family, asked); int pick = (int)(h % (uint)clips.Length);
        if (pick == last && clips.Length > 1) pick = (pick + 1 + (int)(h >> 8) % (clips.Length - 1)) % clips.Length;
        _state[family] = (asked + 1, pick);
        return (clips[pick], (h >> 12 & 1023) / 1023f);
    }

    private static uint Hash(string family, int n)
    {
        uint h = 2166136261; foreach (char c in family) h = (h ^ c) * 16777619;
        h ^= (uint)n * 0x9E3779B9; h ^= h >> 15; h *= 0x85EBCA6B; h ^= h >> 13; h *= 0xC2B2AE35; return h ^ h >> 16;
    }
}
