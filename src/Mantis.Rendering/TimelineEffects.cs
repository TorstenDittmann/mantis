using System.Numerics;

namespace Mantis.Rendering;

/// <summary>A <see cref="VisualEffect"/> at a place. The seed chooses its particles.</summary>
public sealed record TimelineEffect(VisualEffect Effect, Vector3 Position, uint Seed = 1);

/// <summary>
/// Draws the fire, smoke and other lasting effects of a cinematic timeline. An effect spawns for the length of its clip,
/// and what is left then drifts away while the timeline plays on. Emitters are rebuilt from the timeline's time, so a
/// seek shows the particles that uninterrupted playback would. Keep one per game instance and use it in Draw only.
/// </summary>
public sealed class TimelineEffects
{
    private readonly TimelineTrack<TimelineEffect> _track;
    private readonly VisualEmitter?[] _emitters;

    /// <summary>Effects run in real time from their first particle, so clips take no fades, offset, speed or loop.</summary>
    public TimelineEffects(params TimelineClip<TimelineEffect>[] clips)
    {
        _track = new(clips);
        foreach (var clip in _track.Clips)
        {
            if (clip.FadeIn != 0 || clip.FadeOut != 0 || clip.Offset != 0 || clip.Speed != 1 || clip.Loop)
                throw new ArgumentException("An effect clip takes only a start and a length.", nameof(clips));
            clip.Item.Effect.Validate();
        }
        _emitters = new VisualEmitter?[_track.Clips.Count];
    }

    /// <summary>
    /// Add every live effect to the scene at the moment that is drawn. Lights go to <paramref name="lights"/>, which the
    /// caller hands to <see cref="Scene.LocalLights"/> with its own.
    /// </summary>
    public void Draw(Scene scene, TimelinePlayer player, float blend, ICollection<LocalLight>? lights = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(player);
        if (!player.Playing) return;
        float time = (float)(player.At(blend) / Timeline.TicksPerSecond);
        for (int i = 0; i < _emitters.Length; i++)
        {
            var clip = _track.Clips[i];
            float start = (float)clip.Start / Timeline.TicksPerSecond;
            if (time < start) continue;
            if (_emitters[i] is not { } emitter)
            {
                emitter = _emitters[i] = new(clip.Item.Effect, clip.Item.Seed, clip.Item.Position, start);
                emitter.Stop((float)clip.End / Timeline.TicksPerSecond);
            }
            emitter.Advance(time);
            if (emitter.Finished(time)) continue;
            emitter.Draw(scene);
            if (emitter.Light() is { } light) lights?.Add(light);
        }
    }
}
