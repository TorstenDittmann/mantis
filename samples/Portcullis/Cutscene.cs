using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Mannequin;

namespace MantisProject;

/// <summary>
/// Eleven seconds of cinematic as data: the traveller walks to a mark, two braziers light, a horn sounds and the
/// portcullis rises. Nothing here changes during play. <see cref="ProjectGame"/> plays it with a TimelinePlayer.
/// </summary>
internal static class Cutscene
{
    public const int Length = 660, GateStarts = 330, GateOpens = 560;
    public const float GateHeight = 3;
    public static readonly Vector3 Mark = new(0, 0, 2);

    // Cues without the cosmetic flag change the game, so a skip still delivers them.
    public static readonly Timeline Timeline = new(Length,
    [
        new(150, "light", "west"), new(176, "light", "east"),
        new(GateStarts, "unlatch", "gate"),
        .. Enumerable.Range(1, 7).Select(i => new TimelineCue(GateStarts + i * 30, "clank", "gate") { Cosmetic = true }),
        new(GateOpens, "open", "gate"),
    ],
    // A first skip goes to the gate and a second one to the end.
    skipPoints: [GateStarts]);

    /// <summary>How far the traveller has come from where the player left them to the mark.</summary>
    public static readonly TimelineCurve<float> Walk = TimelineCurve.Of(new TimelineKey<float>(10, 0), new(140, 1));

    /// <summary>Height of the portcullis' lower edge.</summary>
    public static readonly TimelineCurve<float> Gate = TimelineCurve.Of(
        new TimelineKey<float>(GateStarts, 0, CameraEase.In), new(GateStarts + 40, .25f, CameraEase.Smooth), new(GateOpens, GateHeight));

    public static readonly TimelineShots Shots = new(
        // From above the wall, sinking while the traveller walks up.
        TimelineShot.Move(0,
            new(0, new(new(6.5f, 4.6f, 9.5f), new(0, 1, 3.4f), .8f)),
            new(150, new(new(4.2f, 2.6f, 7.6f), new(0, 1.2f, 1.2f), .74f))),
        // Close on the face as the fires light it.
        TimelineShot.Move(150,
            new(150, new(new(-1, 1.25f, .25f), new(0, 1.52f, 2), .66f), CameraEase.Linear),
            new(GateStarts, new(new(-.75f, 1.3f, .45f), new(0, 1.55f, 2), .62f))),
        // Low behind the traveller while the gate rises.
        TimelineShot.Move(GateStarts,
            new(GateStarts, new(new(1.3f, .5f, 5.2f), new(-.1f, 1.5f, -4), .86f)),
            new(GateOpens, new(new(.9f, .8f, 4.8f), new(0, 1.8f, -4), .8f))),
        // Back to the player's own camera, which has followed the traveller all along.
        TimelineShot.Live(600, blend: 60));

    /// <summary>Laid over the walk or the idle that the game itself plays.</summary>
    public static readonly TimelineTrack<MotionClip> Acting = new(
        new TimelineClip<MotionClip>(LookUp(), 160, 260) { FadeIn = 24, FadeOut = 40 });

    public static readonly TimelineSounds Sounds = new("cutscene",
        new TimelineClip<SpatialSound>(new(SoundClip.Notes(700, 147, 220, 196), new(0, 5, -4), Volume: .9f,
            ReferenceDistance: 6, MaxDistance: 60, Group: AudioGroup.Music), 200, 126),
        new TimelineClip<SpatialSound>(new(SoundClip.Hum(1500, 46, noise: .7f, volume: .3f), new(0, 1.5f, -4),
            ReferenceDistance: 5, MaxDistance: 50), GateStarts, GateOpens - GateStarts) { Loop = true, FadeIn = 20, FadeOut = 30 });

    public static readonly TimelineClip<TimelineEffect>[] Effects =
    [
        new(new(EffectLibrary.Smoke(.35f, .3f), new(-1, 0, -4), 11), GateStarts, 60),
        new(new(EffectLibrary.Smoke(.35f, .3f), new(1, 0, -4), 12), GateStarts + 8, 60),
    ];

    // The head tips back and follows the horn to the top of the wall. Every other bone keeps its own motion.
    private static MotionClip LookUp()
    {
        static Vector4 Turn(float yaw, float pitch) => Quaternion.CreateFromYawPitchRoll(yaw, pitch, 0).AsVector4();
        float[] times = [0, .8f, 1.8f, 2.8f, 4];
        return new("look up",
        [
            new BoneTrack(Head, TrackPath.Rotation, Interpolation.Linear, times,
                [Turn(0, 0), Turn(.45f, -.12f), Turn(-.45f, -.16f), Turn(0, -.42f), Turn(0, -.3f)]),
            new BoneTrack(Chest, TrackPath.Rotation, Interpolation.Linear, times,
                [Turn(0, 0), Turn(.12f, 0), Turn(-.12f, 0), Turn(0, -.1f), Turn(0, -.06f)]),
        ]);
    }
}
