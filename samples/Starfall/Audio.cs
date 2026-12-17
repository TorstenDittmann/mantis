using Mantis.Game;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch
    {
        "hit" => Sounds.Zap,
        "destroyed" => Sounds.Burst,
        "damaged" => Sounds.Hull,
        "overdrive" => Sounds.Boost,
        "pulse" => Sounds.Pulse,
        "boss-arrived" => Sounds.Boss,
        "wave-cleared" => Sounds.Clear,
        "defeat" => Sounds.Defeat,
        "victory" => Sounds.Victory,
        _ => null
    };

    private static class Sounds
    {
        internal static readonly SoundClip Zap = SoundClip.Sweep(80, 1270, 170, .12f, .09f);
        internal static readonly SoundClip Burst = SoundClip.Sweep(220, 310, 42, .52f, .27f);
        internal static readonly SoundClip Hull = SoundClip.Sweep(290, 145, 45, .4f, .36f);
        internal static readonly SoundClip Boost = SoundClip.Notes(65, 659, 784, 988, 1318);
        internal static readonly SoundClip Pulse = SoundClip.Sweep(485, 1850, 42, .18f, .16f);
        internal static readonly SoundClip Boss = SoundClip.Notes(280, 165, 123, 110, 82);
        internal static readonly SoundClip Clear = SoundClip.Notes(90, 587, 880, 1175);
        internal static readonly SoundClip Defeat = SoundClip.Sweep(750, 392, 55, .1f);
        internal static readonly SoundClip Victory = SoundClip.Notes(140, 440, 659, 880, 1047, 1318, 1760);
    }
}
