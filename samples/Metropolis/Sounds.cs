using Mantis.Game;

namespace MantisProject;

/// <summary>Recordings of real streets, water, wind and a scooter. ASSETS.md lists where each one comes from.</summary>
internal static class Sounds
{
    /// <summary>Beds in stereo that surround the listener. Their lengths differ, so together they repeat late.</summary>
    public static readonly SoundClip Street = Files.Sound("street"), Voices = Files.Sound("voices"), Crossing = Files.Sound("crossing"), Avenue = Files.Sound("avenue"),
        Pier = Files.Sound("pier"), Wind = Files.Sound("wind");
    public static readonly SoundClip Scooter = Files.Sound("scooter"), Start = Files.Sound("start"), Horn = Files.Sound("horn");
    public static readonly SoundClip[] Steps = [.. Enumerable.Range(0, 6).Select(i => Files.Sound($"step{i}"))];
    /// <summary>The two calls of a crossing in Japan that tell people who cannot see the lights which way is free.</summary>
    public static readonly SoundClip Cuckoo = Files.Sound("cuckoo"), Chirp = Files.Sound("chirp");
}
