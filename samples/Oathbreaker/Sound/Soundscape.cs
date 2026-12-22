using Mantis.Game;

namespace MantisProject;

/// <summary>Turns cues into sounds and keeps the beds and the music going. A stand-in: silence.</summary>
internal sealed class Soundscape
{
    public SpatialSound? For(World world, in Cue cue) => null;
    public void Loops(World world, AudioLoops loops) { }
}
