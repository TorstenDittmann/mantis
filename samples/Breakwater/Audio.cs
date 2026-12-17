using Mantis.Game;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch
    {
        "breached" => Sounds.Blast,
        "pulse" => Sounds.Ping,
        "spotted" => Sounds.Alarm,
        "hit" => Sounds.Hit,
        "intel-secured" => Sounds.Radio,
        "blocked" or "pulse-blocked" => Sounds.Deny,
        "extracted" => Sounds.Success,
        "captured" => Sounds.Defeat,
        _ => null
    };

    private static class Sounds
    {
        internal static readonly SoundClip Blast = SoundClip.Sweep(520, 155, 30, .68f, .44f);
        internal static readonly SoundClip Ping = SoundClip.Sweep(390, 1110, 98, .06f);
        internal static readonly SoundClip Alarm = SoundClip.Notes(95, 740, 740);
        internal static readonly SoundClip Hit = SoundClip.Sweep(220, 220, 60, .53f, .39f);
        internal static readonly SoundClip Radio = SoundClip.Notes(95, 660, 880, 1320);
        internal static readonly SoundClip Deny = SoundClip.Sweep(105, 144, 78);
        internal static readonly SoundClip Success = SoundClip.Notes(160, 392, 494, 587, 880, 988);
        internal static readonly SoundClip Defeat = SoundClip.Notes(210, 294, 220, 147);
    }
}
