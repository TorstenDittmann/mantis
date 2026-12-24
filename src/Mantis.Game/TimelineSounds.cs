using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// Dialogue, music and long effects on a cinematic timeline. Call <see cref="AddTo"/> from <see cref="Game.Loops"/>. A
/// sound starts at the point of its recording that belongs to the current tick, so it lines up with the picture after a
/// seek, a skip, a pause or a mute. For a short sound such as a footstep, use a cosmetic <see cref="TimelineCue"/> and
/// an ordinary event instead. When the timeline runs on a <see cref="Mantis.Core.GameClock"/>, its sounds slow down
/// with it, whatever <see cref="AudioMixer.Speed"/> says. Below an eighth of the normal speed they pause.
/// </summary>
public sealed class TimelineSounds
{
    private readonly TimelineTrack<SpatialSound> _track;
    // Two keys per clip. A voice ignores a new start offset, so a jump changes to the other key to start it again.
    private readonly string[] _keys;

    /// <param name="name">Prefix of the keys used in <see cref="AudioLoops"/>. Give each set of sounds its own.</param>
    /// <param name="clips">
    /// A clip that does not loop falls silent at the end of its recording. Fades change the volume.
    /// </param>
    public TimelineSounds(string name, params TimelineClip<SpatialSound>[] clips)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(clips);
        _track = new([.. clips.Select(Prepare)]);
        _keys = [.. clips.Select((_, i) => $"{name}/{i}/a"), .. clips.Select((_, i) => $"{name}/{i}/b")];
    }

    private static TimelineClip<SpatialSound> Prepare(TimelineClip<SpatialSound> clip)
    {
        var sound = clip.Item;
        ArgumentNullException.ThrowIfNull(sound.Clip);
        AudioMixer.Pitch(sound with { Pitch = sound.Pitch * clip.Speed });
        if (clip.Loop) return clip;
        // The voice may run a moment past the last tick. Holding the final frames keeps the start from sounding again.
        float hold = Math.Min(4, sound.Clip.Frames - 1) / (float)sound.Clip.Rate;
        return hold > 0 ? clip with { Item = sound with { Clip = sound.Clip.WithLoop(sound.Clip.Duration - hold) } } : clip;
    }

    /// <summary>
    /// Add the sounds of the current tick. <paramref name="place"/> may change each one, for example to follow a
    /// character or to pass it through <see cref="AudioEnvironment.Place"/>.
    /// </summary>
    public void AddTo(AudioLoops loops, TimelinePlayer player, Func<SpatialSound, SpatialSound>? place = null)
    {
        ArgumentNullException.ThrowIfNull(loops);
        ArgumentNullException.ThrowIfNull(player);
        if (player.Paused) return;
        int keys = player.Jumps % 2 == 0 ? 0 : _track.Clips.Count;
        foreach (var clip in player.Sample(_track))
        {
            var sound = clip.Item;
            var (offset, speed) = (_track.Clips[clip.Index].Offset, _track.Clips[clip.Index].Speed);
            // Seconds already count the clip's speed. The sound's own pitch also changes how fast the recording passes.
            float at = sound.StartOffset + offset + (clip.Seconds - offset) * sound.Pitch;
            if (!clip.Loop && at >= sound.Clip.Duration) continue;
            float pitch = sound.Pitch * speed * player.Rate;
            if (player.Rate != 1 && pitch < SpatialSound.MinPitch) continue;
            pitch = MathF.Min(pitch, SpatialSound.MaxPitch);
            sound = sound with { StartOffset = at, Pitch = pitch, KeepSpeed = true, Volume = sound.Volume * clip.Weight };
            loops.Add(_keys[keys + clip.Index], place is null ? sound : place(sound));
        }
    }
}
