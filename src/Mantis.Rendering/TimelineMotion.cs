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
    public static void Lay(this TimelinePlayer player, TimelineTrack<MotionClip> track, Span<Bone> pose, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(player);
        Bone[]? rented = null;
        try
        {
            foreach (var clip in player.Sample(track, blend))
            {
                if (clip.Weight <= 0) continue;
                if (clip.Weight >= 1)
                {
                    clip.Item.Sample(pose, clip.Seconds, clip.Loop);
                    continue;
                }
                var over = (rented ??= ArrayPool<Bone>.Shared.Rent(pose.Length)).AsSpan(0, pose.Length);
                pose.CopyTo(over);
                clip.Item.Sample(over, clip.Seconds, clip.Loop);
                for (int i = 0; i < pose.Length; i++)
                    if (over[i] != pose[i]) pose[i] = Bone.Lerp(pose[i], over[i], clip.Weight);
            }
        }
        finally
        {
            if (rented != null) ArrayPool<Bone>.Shared.Return(rented);
        }
    }
}
