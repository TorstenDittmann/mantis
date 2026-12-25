using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Lightning over the castle. It strikes when somebody says <c>lightning</c> at the place it hits, throws the shadows of towers and people over the
/// snow, and is gone in less than half a second. The Sound piece lets the thunder follow.
/// </summary>
internal sealed class Storm
{
    /// <summary>Metres that thunder travels in a tick.</summary>
    public const float Thunder = 343f / 60;

    // Seen from far below, the bolt has to be wide to stand against the moon.
    private readonly LightningBolts _bolts = new() { Width = 2.5f };
    private readonly List<LightningStrike> _strikes = [];

    /// <summary>Where it strikes in a scene or at a place of the story, chosen so that a tower or a window stands before the bolt.</summary>
    public static Vector3 Over(string scene) => scene switch
    {
        "walls" => new(-115, -40, -208), "throne" => new(-14, -20, -330), _ => new(150, -20, -190),
    };

    public void Reset() => _strikes.Clear();

    /// <summary>Called after every tick with what happened in it.</summary>
    public void Tick(World world)
    {
        _strikes.RemoveAll(s => world.Time - s.Tick >= WeatherTimeline.FlashTicks || world.Time < s.Tick);
        foreach (var cue in world.Cues)
            if (cue.Name == "lightning") _strikes.Add(new(world.Time, cue.At, (uint)(world.Time * 2654435761L) | 1) { Top = 300, Strength = 1.6f * cue.Strength });
    }

    /// <summary>How bright the sky flashes at a moment, which may lie between two ticks. A strong strike begins above one.</summary>
    public float Flash(float tick) { float sum = 0; foreach (var strike in _strikes) sum += strike.Strength * WeatherTimeline.Glow(tick - strike.Tick); return sum; }

    /// <summary>Called when all lamps are known, before what one can see through is put in order.</summary>
    public void Draw(Scene scene, in Sight sight) { if (_strikes.Count > 0) _bolts.Draw(scene, sight.Tick, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_strikes)); }
}
