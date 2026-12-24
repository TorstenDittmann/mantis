using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>Everything that is heard: it listens to <see cref="World.Cues"/>, the air, the room, the talk and the score. Silent until Sound fills it.</summary>
internal sealed class Soundscape
{
    /// <summary>The sounds that begin in this tick.</summary>
    public List<SpatialSound> Now { get; } = [];
    public void Reset() => Now.Clear();
    public void Tick(World world, Journey journey, Vector3 ear) => Now.Clear();
    public void Loops(World world, AudioLoops loops) { }
}
