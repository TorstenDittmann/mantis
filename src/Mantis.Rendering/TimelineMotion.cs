using System.Buffers;

namespace Mantis.Rendering;

/// <summary>Plays skeletal clips from a cinematic timeline.</summary>
public static class TimelineMotion
{
    /// <summary>
    /// Lay the active clips over a character's local pose, in <see cref="SkinnedModel.Bones"/> order. Fill the pose from
    /// the character's animator first, so a clip fades in from gameplay and out to it. Outside the timeline the pose
    /// stays as it is. Clips change only the bones and paths they have channels for.
    /// </summary>
    public static void Lay(this TimelinePlayer player, TimelineTrack<MotionClip> track, Span<Bone> pose, float blend = 1) =>
        Lay(player, track, pose, [], false, blend);

    /// <summary>
    /// Lay the active clips over a character's local pose and its shape weights, in <see cref="SkinnedModel.Morphs"/>
    /// order. This plays expressions and spoken lines from a <see cref="FaceRig"/>. Clips change only the shapes they
    /// animate.
    /// </summary>
    public static void Lay(this TimelinePlayer player, TimelineTrack<MotionClip> track, Span<Bone> pose, Span<float> morphs, float blend = 1) =>
        Lay(player, track, pose, morphs, true, blend);

    private static void Lay(TimelinePlayer player, TimelineTrack<MotionClip> track, Span<Bone> pose, Span<float> morphs, bool shapes, float blend)
    {
        ArgumentNullException.ThrowIfNull(player);
        Bone[]? bones = null;
        float[]? weights = null;
        try
        {
            foreach (var clip in player.Sample(track, blend))
            {
                if (clip.Weight <= 0) continue;
                if (clip.Weight >= 1)
                {
                    clip.Item.Sample(pose, clip.Seconds, clip.Loop);
                    if (shapes) clip.Item.SampleMorphs(morphs, clip.Seconds, clip.Loop);
                    continue;
                }
                var over = (bones ??= ArrayPool<Bone>.Shared.Rent(pose.Length)).AsSpan(0, pose.Length);
                pose.CopyTo(over);
                clip.Item.Sample(over, clip.Seconds, clip.Loop);
                for (int i = 0; i < pose.Length; i++)
                    if (over[i] != pose[i]) pose[i] = Bone.Lerp(pose[i], over[i], clip.Weight);
                if (!shapes) continue;
                var face = (weights ??= ArrayPool<float>.Shared.Rent(morphs.Length)).AsSpan(0, morphs.Length);
                morphs.CopyTo(face);
                clip.Item.SampleMorphs(face, clip.Seconds, clip.Loop);
                for (int i = 0; i < morphs.Length; i++) morphs[i] = float.Lerp(morphs[i], face[i], clip.Weight);
            }
        }
        finally
        {
            if (bones != null) ArrayPool<Bone>.Shared.Return(bones);
            if (weights != null) ArrayPool<float>.Shared.Return(weights);
        }
    }
}
