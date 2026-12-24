using Mantis.Game;

namespace MantisProject;

/// <summary>The recordings of the mountain. ASSETS.md names each one, and Art/sound.py cuts them.</summary>
internal static class Sounds
{
    /// <summary>Two takes of a storm in the Alps, and gusts that whistle around an edge.</summary>
    public static readonly SoundClip[] Wind = Takes("wind", 2);
    public static readonly SoundClip Whistle = Clip("whistle"), Coat = Clip("coat"), Flag = Clip("flag");
    /// <summary>A boot in snow and on loose stones, a glove on rock and a rope through the hands.</summary>
    public static readonly SoundClip[] Snow = Takes("snow", 8), Gravel = Takes("gravel", 8), Grip = Takes("grip", 3), Rope = Takes("rope", 4);
    public static readonly SoundClip[] In = Takes("in", 3), Out = Takes("out", 3);

    private static SoundClip[] Takes(string name, int count) => [.. Enumerable.Range(0, count).Select(i => Clip($"{name}{i}"))];

    private static SoundClip Clip(string name)
    {
        using var stream = Scenes.Open($"Sound/{name}.ogg")!;
        return SoundClip.Load(stream);
    }
}
