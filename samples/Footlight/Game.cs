using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// An old seafarer tells a short story in close-up. His expressions, spoken lines and blinks run in the fixed tick over a
/// body clip, so a seek lands in the middle of a word with the same face.
/// </summary>
public sealed class ProjectGame : Game, ICheckpointableGame
{
    private const float Dt = 1 / 60f;
    public const int Length = 1080;

    /// <summary>When a line starts, how long it lasts, its words and the pitch at its end against its start.</summary>
    public static readonly (int Tick, float Seconds, string Name, string Text, float Rise)[] Lines =
    [
        (60, 2.9f, "welcome", "Good evening. Come closer, the lamp is lit.", .9f),
        (276, 3.1f, "storm", "A storm took my boat, the winter before last.", .82f),
        (504, 2.7f, "back", "And this morning... it was back at the pier!", 1.25f),
        (708, 2.1f, "who", "Who brought it home? Nobody will say.", .95f),
        (876, 1.9f, "smile", "But the seals looked very pleased.", .9f)
    ];

    private static readonly (int Tick, string? Expression, float Weight, float Seconds)[] Moods =
    [
        (36, "smile", .8f, .5f), (262, "sad", 1, .6f), (486, "surprised", .55f, .5f), (560, "surprised", 1, .2f), (640, "smile", 1, .4f),
        (694, "think", 1, .4f), (800, "angry", .45f, .4f), (862, "smile", .6f, .4f), (965, "smile", 1, .3f)
    ];

    // Where the camera cuts, with its place around the storyteller, its height and distance, and the height it looks at.
    private static readonly (int Tick, float Side, float Height, float Distance, float Aim, float Drift)[] Shots =
    [
        (0, .32f, 1.70f, .86f, 1.645f, -.1f), (262, -.42f, 1.69f, .64f, 1.66f, .05f), (486, .12f, 1.68f, .62f, 1.66f, -.06f), (694, .55f, 1.69f, .62f, 1.66f, -.05f),
        (862, 0, 1.69f, .68f, 1.655f, .04f)
    ];

    private static readonly SkinnedModel Rig = Storyteller.Load(Telling);
    private static readonly MotionClip Body = Rig.Clips[0];
    private static readonly FaceRig Shapes = new(Rig);
    private static readonly MouthCue[][] Cues = [.. Lines.Select(l => MouthCues.FromText(l.Text, l.Seconds))];
    private static readonly MotionClip[] Speech = [.. Lines.Select((l, i) => Shapes.Speak(l.Name, Cues[i]))];
    private static SoundClip[]? _voices;

    private readonly Face _face = Shapes.CreateFace(new("blink", 3.4f, Seed: 2), Speech);
    private Bone[] _before = new Bone[Rig.Bones.Count], _bones = new Bone[Rig.Bones.Count];
    private float[] _shapesBefore = new float[Rig.Morphs.Count], _shapes = new float[Rig.Morphs.Count];
    private Stage? _stage;

    public override string Title => "Footlight";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    // Head, neck and eyes over the whole story: seconds, then nod, turn and tilt in degrees and where the eyes look.
    private static MotionClip Telling(Bone[] bones)
    {
        (float At, float Nod, float Turn, float Tilt, float Look, float Rise)[] keys =
        [
            (0, 12, -14, 0, -8, -10), (.6f, 9, -12, 0, -4, -4), (1, -2, 4, 3, 4, 0), (1.9f, 3, 6, 4, 4, 0), (2.6f, -3, 10, 7, 6, 0), (3.6f, 4, 4, 2, 4, 0), (4.3f, 0, 2, 0, 3, 0),
            (4.9f, 9, -10, -4, -8, -8), (6.2f, 11, -14, -6, -10, -9), (7.2f, 6, -16, -7, -10, -3), (7.9f, 8, -14, -5, -9, -2),
            (8.6f, 0, 0, 0, 2, 0), (9.3f, -4, 4, 2, 2, 2), (9.9f, -7, 2, 0, 1, 3), (10.8f, -4, 5, 5, 3, 0), (11.4f, 1, 4, 3, 3, 0),
            (11.9f, 3, 14, 6, 14, 4), (12.7f, 1, 18, 8, 15, 3), (13.4f, 6, 8, -4, 6, -2), (14.2f, 3, 6, -3, 5, 0),
            (14.8f, -1, 2, 4, 1, 0), (15.6f, 4, -2, 6, 0, 0), (16.4f, -2, 0, 8, 0, 0), (18, 1, 0, 6, 0, 0)
        ];
        const int Rate = 30;
        int count = Length / 60 * Rate;
        float[] times = [.. Enumerable.Range(0, count + 1).Select(i => i / (float)Rate)];
        Vector4[] Turns(Func<float, Vector3> degrees) => [.. times.Select(t =>
        {
            var d = degrees(t) * PI / 180;
            return Quaternion.CreateFromYawPitchRoll(d.Y, d.X, -d.Z).AsVector4();
        })];
        Vector3 Head(float t, float eyes)
        {
            int k = 0;
            while (k + 2 < keys.Length && keys[k + 1].At <= t) k++;
            var (a, b) = (keys[k], keys[k + 1]);
            // The eyes arrive first and wait for the head.
            float s = Math.Clamp((t - a.At) / (b.At - a.At) * (eyes > 0 ? 3 : 1), 0, 1);
            s = s * s * (3 - 2 * s);
            return eyes > 0 ? new(-float.Lerp(a.Rise, b.Rise, s), float.Lerp(a.Look, b.Look, s), 0)
                : new Vector3(float.Lerp(a.Nod, b.Nod, s), float.Lerp(a.Turn, b.Turn, s), float.Lerp(a.Tilt, b.Tilt, s))
                    + new Vector3(.8f * Sin(t * 1.9f), .9f * Sin(t * 1.3f), .5f * Sin(t * 1.1f));
        }
        BoneTrack Turn(int bone, Func<float, Vector3> degrees) => new(bone, TrackPath.Rotation, Interpolation.Linear, times, Turns(degrees));
        return new("telling",
        [
            Turn(Storyteller.Neck, t => Head(t, 0) * .35f), Turn(Storyteller.Head, t => Head(t, 0) * .65f),
            // Both eyes turn in a little toward the listener.
            Turn(Storyteller.EyeL, t => Head(t, 1) - new Vector3(0, 3.5f, 0)), Turn(Storyteller.EyeR, t => Head(t, 1) + new Vector3(0, 3.5f, 0)),
            Turn(Storyteller.Chest, t => new(1.2f * Sin(t * 1.6f), Head(t, 0).Y * .15f, 1.2f * Sin(t * .7f))),
            new(Storyteller.Chest, TrackPath.Translation, Interpolation.Linear, times,
                [.. times.Select(t => new Vector4(bones[Storyteller.Chest].Translation + new Vector3(0, .0035f * Sin(t * 1.6f), 0), 0))])
        ]);
    }

    protected override void OnReset()
    {
        _face.Restore(Shapes.CreateFace(new("blink", 3.4f, Seed: 2), Speech).Capture());
        Pose();
        Hold();
    }

    protected override void OnTick(GameInput input)
    {
        (_before, _bones) = (_bones, _before);
        (_shapesBefore, _shapes) = (_shapes, _shapesBefore);
        foreach (var mood in Moods)
        {
            if (mood.Tick != Tick) continue;
            _face.Express(mood.Expression, mood.Weight, mood.Seconds);
            Emit(new("feel", "storyteller", mood.Expression ?? "rest"));
        }
        foreach (var line in Lines)
        {
            if (line.Tick != Tick) continue;
            _face.Say(line.Name);
            Emit(new("say", line.Name, line.Text));
        }
        _face.Update(Dt);
        Pose();
    }

    // The body clip first, then the face over the weights it leaves.
    private void Pose()
    {
        for (int i = 0; i < _bones.Length; i++) _bones[i] = Rig.Bones[i];
        for (int i = 0; i < _shapes.Length; i++) _shapes[i] = Rig.MorphDefaults[i];
        Body.Sample(_bones, _shapes, Tick * Dt, loop: false);
        _face.Evaluate(_shapes);
    }

    private void Hold()
    {
        _bones.CopyTo(_before, 0);
        _shapes.CopyTo(_shapesBefore, 0);
    }

    public override SoundClip? SoundFor(GameEvent item)
    {
        if (item.Kind != "say") return null;
        _voices ??= [.. Lines.Select((l, i) => Voice.Say(Cues[i], 128, l.Rise))];
        return _voices[Array.FindIndex(Lines, l => l.Name == item.ObjectId)];
    }

    public override JsonObject State
    {
        get
        {
            var weights = new JsonObject();
            for (int i = 0; i < _shapes.Length; i++)
                if (Abs(_shapes[i]) > .005f) weights[Rig.Morphs[i]] = Math.Round(_shapes[i], 3);
            return new() { ["storyteller"] = new JsonObject
            {
                ["expression"] = _face.Expression, ["line"] = _face.Line, ["lineTime"] = Math.Round(_face.LineTime, 3), ["shapes"] = weights
            } };
        }
    }

    public byte[] CaptureCheckpoint() => _face.Capture();

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        _face.Restore(data);
        Pose();
        Hold();
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _stage ??= new(Rig);
        _stage.Pose.Blend(_before, _bones, _shapesBefore, _shapes, blend);
        // A cut happens on its tick, so the frames before it still belong to the old shot.
        float tick = MathF.Max(0, Tick - 1 + blend);
        int shot = Shots.Length - 1;
        while (shot > 0 && tick < Shots[shot].Tick) shot--;
        float seconds = tick * Dt;
        var (start, side, height, distance, aim, drift) = Shots[shot];
        float angle = side + drift * (seconds - start * Dt) / 4;
        var eye = new Vector3(distance * Sin(angle), height, .07f + distance * Cos(angle));
        // Keep the top of the knitted cap and both shoulders in the close shots. On a phone,
        // preserve enough horizontal space for the turns towards the audience.
        float frame = Max(.184f, .145f / aspect);
        float lens = 2 * Atan(Max(Tan(.25f), frame / distance));
        string? words = null;
        float opacity = 0;
        foreach (var line in Lines)
        {
            float age = tick - line.Tick, left = line.Seconds * 60 + 24 - age;
            if (age < 0 || left < 0) continue;
            words = line.Text;
            opacity = Storyteller.Ease(0, 1, Min(age / 5, left / 10));
        }
        return _stage.Draw(new(eye, new(0, aim + .006f, .07f), lens), aspect, seconds, shot, words, opacity);
    }
}
