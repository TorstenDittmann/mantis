using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class TimelineTests
{
    private static readonly CameraPose A = new(new(0, 1, 5), new(0, 1, 0), 1), B = new(new(4, 2, 0), new(0, 1, 0), .8f);

    private static readonly Timeline Story = new(100,
    [
        new(0, "start"), new(10, "step") { Cosmetic = true }, new(20, "door", "east"), new(20, "door", "west"),
        new(50, "step") { Cosmetic = true }, new(60, "light"), new(100, "done")
    ], skipPoints: [40]);

    private static string Read(TimelinePlayer player) => string.Join(" ", player.Cues.ToArray().Select(c => c.Target is { } t ? $"{c.Name}:{t}" : c.Name));

    private static List<string> Run(TimelinePlayer player, Action<TimelinePlayer, int>? act = null, int ticks = 200)
    {
        var log = new List<string>();
        for (int i = 0; i < ticks; i++)
        {
            act?.Invoke(player, i);
            player.Advance();
            foreach (var cue in player.Cues) log.Add($"{cue.Name}:{cue.Target}");
        }
        return log;
    }

    [Fact]
    public void PlaysEveryCueInOrderOnItsTickAndEndsOnce()
    {
        var player = new TimelinePlayer();
        player.Advance();
        Assert.False(player.Playing);
        player.Play(Story);
        Assert.True(player.Playing);
        var log = new List<string>();
        int ends = 0;
        for (int i = 0; i <= 120; i++)
        {
            player.Advance();
            if (player.Cues.Length > 0) log.Add($"{i}={Read(player)}");
            if (player.Ended) ends++;
            Assert.Equal(i < 100, player.Playing);
            Assert.Equal(Math.Min(i, 100), player.Tick);
        }
        Assert.Equal(["0=start", "10=step", "20=door:east door:west", "50=step", "60=light", "100=done"], log);
        Assert.Equal(1, ends);
        Assert.False(player.Skip());
        Assert.Throws<InvalidOperationException>(() => player.Seek(3));
    }

    [Fact]
    public void SkippingAtAnyTickDeliversTheSameLastingCuesInTheSameOrder()
    {
        static IEnumerable<string> Lasting(List<string> log) => log.Where(c => c != "step:");
        var watched = new TimelinePlayer();
        watched.Play(Story);
        var expected = Lasting(Run(watched)).ToArray();
        for (int skip = 0; skip <= 100; skip++)
        {
            var player = new TimelinePlayer();
            player.Play(Story);
            // One skip from here, and a second one ten ticks later.
            var log = Run(player, (p, i) => { if (i == skip || i == skip + 10) p.Skip(); });
            Assert.Equal(expected, Lasting(log));
            Assert.Equal(100, player.Tick);
        }
    }

    [Fact]
    public void ASkipStopsAtTheNextSkipPointAndDropsCosmeticCues()
    {
        var player = new TimelinePlayer();
        player.Play(Story);
        for (int i = 0; i < 5; i++) player.Advance();
        Assert.True(player.Skip());
        // A request waits for the next tick.
        Assert.Equal(4, player.Tick);
        player.Advance();
        Assert.Equal(40, player.Tick);
        Assert.True(player.Jumped);
        Assert.True(player.Playing);
        Assert.Equal("door:east door:west", Read(player));
        player.Advance();
        Assert.Equal(41, player.Tick);
        Assert.False(player.Jumped);
        player.Skip();
        player.Advance();
        Assert.True(player.Ended);
        Assert.False(player.Playing);
        Assert.Equal("light done", Read(player));
    }

    [Fact]
    public void GoingBackRepeatsCosmeticCuesOnly()
    {
        var player = new TimelinePlayer();
        player.Play(Story);
        for (int i = 0; i <= 30; i++) player.Advance();
        player.Seek(5);
        Assert.Equal(["step:", "step:", "light:", "done:"], Run(player));
    }

    [Fact]
    public void PausingHoldsTheMomentAndStillAllowsASkip()
    {
        var player = new TimelinePlayer();
        player.Play(Story);
        for (int i = 0; i <= 20; i++) player.Advance();
        Assert.Equal(19.25, player.At(.25f));
        player.Paused = true;
        player.Advance();
        Assert.Equal(20, player.Tick);
        Assert.Equal(20, player.At(.25f));
        Assert.Equal(0, player.Cues.Length);
        player.Skip();
        player.Advance();
        Assert.Equal(40, player.Tick);
        Assert.Equal(40, player.At(.25f));
        Assert.True(player.Paused);
        player.Paused = false;
        player.Advance();
        Assert.Equal(41, player.Tick);
    }

    [Fact]
    public void ARestoredPlayerContinuesLikeTheOriginal()
    {
        for (int save = 0; save <= 110; save += 7)
        {
            var original = new TimelinePlayer();
            original.Play(Story);
            for (int i = 0; i < save; i++) original.Advance();
            if (save == 14) original.Skip();
            if (save == 28) original.Paused = true;
            var copy = new TimelinePlayer();
            copy.Restore(original.Timeline, original.Capture());
            for (int i = 0; i < 100; i++)
            {
                if (i == 5) original.Paused = copy.Paused = false;
                original.Advance();
                copy.Advance();
                Assert.Equal(Read(original), Read(copy));
                Assert.Equal((original.Tick, original.Playing, original.Ended), (copy.Tick, copy.Playing, copy.Ended));
            }
        }
        var bad = new TimelinePlayer();
        Assert.Throws<ArgumentOutOfRangeException>(() => bad.Restore(Story, new(101, 101, -1, false)));
        Assert.Throws<ArgumentOutOfRangeException>(() => bad.Restore(Story, new(50, 10, -1, false)));
    }

    [Fact]
    public void SeekingAndRestoringKeepEveryCueOnTheLandingTickInOrder()
    {
        var story = new Timeline(100, [
            new(0, "start"), new(20, "step") { Cosmetic = true }, new(20, "door"),
            new(20, "spark") { Cosmetic = true }, new(21, "bell") { Cosmetic = true }, new(22, "key")
        ]);
        var player = new TimelinePlayer();
        player.Play(story);
        player.Seek(20);
        player.Advance();
        Assert.Equal("start step door spark", Read(player));
        player.Seek(20);
        player.Advance();
        Assert.Equal("step spark", Read(player));
        player.Seek(22);
        player.Advance();
        Assert.Equal("key", Read(player));
        player.Seek(19);
        player.Advance();
        var copy = new TimelinePlayer();
        copy.Restore(story, player.Capture());
        copy.Advance();
        Assert.Equal("step spark", Read(copy));
        copy.Advance();
        Assert.Equal("bell", Read(copy));
        copy.Advance();
        Assert.Empty(copy.Cues.ToArray());
        copy.Play(story);
        copy.Advance();
        Assert.Equal("start", Read(copy));
    }

    [Fact]
    public void SamplingLongTracksPreservesNestedClipsAndOriginalIndices()
    {
        var clips = Enumerable.Range(0, 200).Select(i => new TimelineClip<int>(i, i / 2, i % 23 == 0 ? 21 : i % 5 + 1)).ToArray();
        var track = new TimelineTrack<int>(clips);
        for (double tick = track.End; tick >= -1; tick -= .5)
        {
            var actual = new List<int>();
            foreach (var sample in track.At(tick)) actual.Add(sample.Index);
            Assert.Equal(clips.Where(c => c.Start <= tick && tick < c.End).Select(c => c.Item), actual);
        }
    }

    [Fact]
    public void TracksGiveSecondsAndFades()
    {
        var track = new TimelineTrack<string>(
            new TimelineClip<string>("a", 10, 60) { FadeOut = 20 },
            new TimelineClip<string>("b", 50, 60) { FadeIn = 20, Offset = 2, Speed = .5f, Loop = true });
        Assert.Equal(110, track.End);
        TimelineSample<string>[] At(double tick)
        {
            var found = new List<TimelineSample<string>>();
            foreach (var clip in track.At(tick)) found.Add(clip);
            return [.. found];
        }
        Assert.Empty(At(9.9));
        Assert.Equal(new("a", 0, 1, false, 0), Assert.Single(At(10)));
        var both = At(60);
        Assert.Equal(["a", "b"], both.Select(c => c.Item));
        Assert.Equal(.5f, both[0].Weight, 5);
        Assert.Equal(.5f, both[1].Weight, 5);
        Assert.Equal(50f / 60, both[0].Seconds, 5);
        Assert.Equal(2 + 5f / 60, both[1].Seconds, 5);
        Assert.Equal("b", Assert.Single(At(70)).Item);
        Assert.Empty(At(110));
    }

    [Fact]
    public void CurvesEaseHoldAndClamp()
    {
        var curve = TimelineCurve.Of(new TimelineKey<float>(10, 1, CameraEase.Linear), new(20, 3) { Hold = true }, new(30, 7, CameraEase.In), new(40, 8));
        Assert.Equal([1, 1, 2, 3, 3, 7, 7.25f, 8, 8], new double[] { 0, 10, 15, 20, 29.9, 30, 35, 40, 99 }.Select(curve.At));
    }

    [Fact]
    public void RejectsDataThatCannotPlay()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Timeline(0));
        Assert.Throws<ArgumentException>(() => new Timeline(10, [new(11, "late")]));
        Assert.Throws<ArgumentException>(() => new Timeline(10, [new(5, "b"), new(4, "a")]));
        Assert.Throws<ArgumentException>(() => new Timeline(10, skipPoints: [10]));
        Assert.Throws<ArgumentException>(() => new TimelineTrack<string>(new TimelineClip<string>("a", 0, 10) { FadeIn = 6, FadeOut = 5 }));
        Assert.Throws<ArgumentException>(() => new TimelineTrack<string>(new("a", 5, 10), new("b", 4, 10)));
        Assert.Throws<ArgumentException>(() => new TimelineTrack<string>(new TimelineClip<string>("a", 0, 10) { Speed = 0 }));
        Assert.Throws<ArgumentException>(() => TimelineCurve.Of(new TimelineKey<float>(5, 0), new(5, 1)));
        Assert.Throws<ArgumentException>(() => new TimelineShots(TimelineShot.Live(0, 20), TimelineShot.Still(10, A)));
    }

    private static readonly TimelineShots Shots = new(
        TimelineShot.Still(0, A), TimelineShot.Still(30, B) with { Blend = 10 }, TimelineShot.Live(80, blend: 20));

    private static CameraDirector Direct(TimelinePlayer player, int ticks, Action<int, CameraDirector>? check = null, TimelineShots? shots = null, int skip = -1)
    {
        var camera = new CameraDirector(CameraRig.Orbit(4), new(Vector3.Zero));
        player.Play(Story);
        for (int i = 0; i < ticks; i++)
        {
            if (i == skip) player.Skip();
            player.Advance();
            camera.Tick(new(new(i * .01f, 0, 0)));
            player.Direct(camera, shots ?? Shots);
            check?.Invoke(i, camera);
        }
        return camera;
    }

    [Fact]
    public void ShotsCutBlendAndHandTheCameraBackWithoutAJump()
    {
        var live = new CameraDirector(CameraRig.Orbit(4), new(Vector3.Zero));
        var last = live.Pose;
        Direct(new(), 130, (i, camera) =>
        {
            live.Tick(new(new(i * .01f, 0, 0)));
            if (i < 30) Assert.Equal(A, camera.Pose);
            if (i is >= 40 and < 80) Assert.Equal(B.Eye, camera.Pose.Eye);
            if (i >= 100) Assert.Equal(live.Pose, camera.Pose);
            // One cut into the first shot. The blends keep the shot and never move more than a small step.
            Assert.Equal(1, camera.Shot);
            Assert.Equal(i == 0 ? camera.Pose : last, camera.PreviousPose);
            if (i > 0) Assert.True(Vector3.Distance(last.Eye, camera.Pose.Eye) < 1, $"tick {i}");
            last = camera.Pose;
        });
    }

    [Fact]
    public void ASkipCutsStraightToTheLiveCamera()
    {
        // The first skip lands inside the second shot and the end comes by playing on.
        Assert.Equal(2, Direct(new(), 120, skip: 10).Shot);
        // This one goes from the second shot to the end.
        Direct(new(), 60, (i, camera) =>
        {
            Assert.Equal(i < 50 ? 1 : 2, camera.Shot);
            if (i < 50) return;
            Assert.Equal(camera.Rig.Distance, Vector3.Distance(camera.Pose.Eye, camera.Pose.Target), 3);
            if (i == 50) Assert.Equal(camera.Pose, camera.PreviousPose);
        }, skip: 50);
    }

    [Fact]
    public void LeavingTheCameraAbruptlyIsACut()
    {
        var shots = new TimelineShots(TimelineShot.Still(10, A));
        Direct(new(), 120, (i, camera) => Assert.Equal(i < 10 ? 0 : i < 100 ? 1 : 2, camera.Shot), shots);

        var player = new TimelinePlayer();
        var camera = Direct(player, 50, shots: shots);
        player.Stop();
        for (int i = 0; i < 3; i++)
        {
            camera.Tick(new(Vector3.Zero));
            player.Direct(camera, shots);
            player.Advance();
            Assert.Equal(2, camera.Shot);
        }
    }

    [Fact]
    public void ANewTimelineOrARestoreCutsButANewCameraStartsClean()
    {
        var shots = new TimelineShots(TimelineShot.Still(0, A) with { Blend = 20 }, TimelineShot.Still(50, B));
        var player = new TimelinePlayer();
        int Next(CameraDirector on)
        {
            player.Advance();
            on.Tick(new(Vector3.Zero));
            player.Direct(on, shots);
            return on.Shot;
        }
        // The first shot blends in from the live camera.
        var camera = Direct(player, 40, shots: shots);
        Assert.Equal(0, camera.Shot);
        // Starting over leaves a scripted shot, so its blend would begin somewhere else.
        player.Play(Story);
        Assert.Equal(1, Next(camera));
        Assert.Equal(1, Next(camera));
        player.Restore(Story, new(45, 45, -1, false));
        Assert.Equal(2, Next(camera));
        // After a reset with a new camera nothing is left of the old shot.
        player.Stop();
        player.Play(Story);
        Assert.Equal(0, Next(new CameraDirector(CameraRig.Orbit(4), new(Vector3.Zero))));
    }

    private static readonly Bone[] Rest =
    [
        new("root", -1, Vector3.Zero, Quaternion.Identity, Vector3.One), new("head", 0, Vector3.UnitY, Quaternion.Identity, Vector3.One)
    ];

    [Fact]
    public void ClipsLieOverTheAnimatedPoseAndLeaveItAgain()
    {
        var nod = new MotionClip("nod", [new BoneTrack(1, TrackPath.Translation, Interpolation.Linear, [0, 1], [new(0, 2, 0, 0), new(0, 4, 0, 0)])]);
        var track = new TimelineTrack<MotionClip>(new TimelineClip<MotionClip>(nod, 10, 80) { FadeIn = 20, FadeOut = 20 });
        var player = new TimelinePlayer();
        player.Play(Story);
        float last = 1;
        for (int i = 0; i <= 110; i++)
        {
            player.Advance();
            Bone[] pose = [Rest[0] with { Translation = new(i, 0, 0) }, Rest[1]];
            player.Lay(track, pose);
            Assert.Equal(new(i, 0, 0), pose[0].Translation);
            float expected = i switch
            {
                <= 10 or >= 90 => 1,
                20 => float.Lerp(1, 2 + 2 * 10f / 60, .5f),
                40 => 3,
                // The clip has held its last key since tick 70.
                80 => 2.5f,
                _ => float.NaN
            };
            if (!float.IsNaN(expected)) Assert.Equal(expected, pose[1].Translation.Y, 4);
            Assert.True(MathF.Abs(pose[1].Translation.Y - last) < .3f, $"tick {i}");
            last = pose[1].Translation.Y;
        }
    }

    [Fact]
    public void ASeekIntoASpokenLineShowsTheMouthOfUninterruptedPlayback()
    {
        var rig = new SkinnedModel([SkinPart.Rigid("face", new Mesh([new(default, Vector3.UnitZ, Vector4.One, default)], []), 0,
            new("jaw", [-Vector3.UnitY]), new("press", [Vector3.UnitX]), new("brow", [Vector3.UnitY]))], [Rest[0]], []);
        var line = new FaceRig(rig, mouth: new Dictionary<Viseme, FaceShape> { [Viseme.AA] = new(("jaw", .8f)), [Viseme.PP] = new(("press", 1)) })
            .Speak("line", [new(0, Viseme.PP), new(.3f, Viseme.AA), new(.6f, Viseme.PP), new(.9f, Viseme.AA), new(1.2f, Viseme.Rest)]);
        var track = new TimelineTrack<MotionClip>(new TimelineClip<MotionClip>(line, 10, 80) { FadeIn = 6, FadeOut = 6 });
        // The game holds a raised brow and a slightly open mouth underneath.
        float[] Face(TimelinePlayer player)
        {
            Bone[] pose = [Rest[0]];
            float[] weights = [.1f, 0, .6f];
            player.Lay(track, pose, weights);
            Assert.Equal(Rest[0], pose[0]);
            return weights;
        }

        var watched = new TimelinePlayer();
        watched.Play(Story);
        var frames = new List<float[]>();
        for (int i = 0; i < 100; i++)
        {
            watched.Advance();
            frames.Add(Face(watched));
        }
        Assert.Equal([.1f, 0, .6f], frames[5]);
        Assert.Equal([.1f, 0, .6f], frames[95]);
        Assert.All(frames, f => Assert.Equal(.6f, f[2]));
        Assert.InRange(frames[13][0], .049f, .051f); // Half faded in, with the lips closed.
        Assert.Equal(.8f, frames[10 + 27][0], 4);
        Assert.Equal(1, frames[10 + 45][1], 4);
        foreach (int tick in new[] { 13, 37, 55, 28, 70, 88 })
        {
            var player = new TimelinePlayer();
            player.Play(Story);
            player.Advance();
            player.Seek(tick);
            player.Advance();
            Assert.Equal(tick, player.Tick);
            Assert.Equal(frames[tick], Face(player));
            for (int i = tick + 1; i < 100; i++)
            {
                player.Advance();
                Assert.Equal(frames[i], Face(player));
            }
        }
        Assert.Throws<ArgumentException>(() => { var player = new TimelinePlayer(); player.Play(Story); player.Advance(); player.Seek(50); player.Advance(); player.Lay(track, [Rest[0]], new float[1]); });
    }

    [Fact]
    public void ASeekShowsTheParticlesOfUninterruptedPlayback()
    {
        TimelineClip<TimelineEffect>[] clips = [new(new(EffectLibrary.Fire(), new(1, 0, 0), 7), 5, 50)];
        static (int, Vector3)[] Draw(TimelineEffects effects, TimelinePlayer player)
        {
            var scene = new Scene();
            var lights = new List<LocalLight>();
            effects.Draw(scene, player, 1, lights);
            return [.. scene.Batches.Select(b => (b.Instances.Length, b.Bounds?.Max ?? default)), .. lights.Select(l => (0, l.Position))];
        }
        var watched = new Dictionary<int, (int, Vector3)[]>();
        var effects = new TimelineEffects(clips);
        var player = new TimelinePlayer();
        player.Play(Story);
        for (int i = 0; i < 100; i++)
        {
            player.Advance();
            watched[i] = Draw(effects, player);
        }
        Assert.Empty(watched[4]);
        Assert.NotEmpty(watched[30]);
        // Smoke outlives the clip.
        Assert.NotEmpty(watched[60]);
        var jumping = new TimelinePlayer();
        jumping.Play(Story);
        foreach (int tick in new[] { 70, 30, 4, 54, 99, 20 })
        {
            jumping.Seek(tick);
            jumping.Advance();
            Assert.Equal(watched[tick], Draw(effects, jumping));
        }
    }

    // Sound ---------------------------------------------------------------------------------------

    private static SoundClip Ramp(float seconds)
    {
        // The sample value tells where in the recording a voice is.
        var samples = new float[(int)(seconds * SoundClip.SampleRate)];
        for (int i = 0; i < samples.Length; i++) samples[i] = (float)i / samples.Length;
        return new(samples);
    }

    private static (float First, int Playing)[] Listen(TimelineSounds sounds, TimelinePlayer player, int ticks, Action<int>? act = null, GameClock? clock = null)
    {
        var mixer = new SoundMixer(SoundClip.SampleRate);
        var audio = new AudioPlayer(mixer);
        var settings = new AudioMixer();
        settings.Master.Effects.Clear();
        var loops = new AudioLoops();
        var heard = new (float, int)[ticks];
        // One tick is 400 frames at 24 kHz.
        var block = new float[800];
        for (int i = 0; i < ticks; i++)
        {
            act?.Invoke(i);
            clock?.Advance();
            if (clock is null) player.Advance();
            else player.Advance(clock);
            loops.Clear();
            sounds.AddTo(loops, player);
            audio.Advance(settings, new(Vector3.Zero, Vector3.UnitX), [], loops);
            mixer.Mix(block);
            heard[i] = (block[780], loops.Count);
        }
        return heard;
    }

    [Fact]
    public void DialogueIsHeardAtTheRightPointAfterAPauseASeekAndASkip()
    {
        // One second of speech from tick 10. The voice reads (tick - 10) / 60 at any tick.
        var sounds = new TimelineSounds("line", new TimelineClip<SpatialSound>(new(Ramp(1)), 10, 80));
        float Expected(int tick) => (tick - 10 + 390f / 400) / 60;

        var player = new TimelinePlayer();
        player.Play(Story);
        var heard = Listen(sounds, player, 100);
        Assert.Equal(0, heard[9].First);
        for (int i = 12; i < 69; i++) Assert.Equal(Expected(i), heard[i].First, 2);
        // The recording is over long before the clip, and its start is not heard again.
        for (int i = 71; i < 100; i++) Assert.Equal((0f, 0), heard[i]);

        // Pause from tick 20 to 40 of the game, then jump back and forth.
        player.Play(Story);
        heard = Listen(sounds, player, 60, i =>
        {
            if (i == 20) player.Paused = true;
            if (i == 40) player.Paused = false;
            if (i == 50) player.Skip();
        });
        Assert.Equal(0, heard[30].Playing);
        Assert.Equal(0, heard[30].First, 3);
        Assert.Equal(Expected(24), heard[44].First, 2);
        // The skip at timeline tick 30 lands on 40.
        Assert.Equal(Expected(44), heard[54].First, 2);
    }

    [Fact]
    public void ASlowedTimelineDeliversEveryCueOnceAndItsPictureNeverJumps()
    {
        foreach (float speed in new[] { .15f, .3f, .7f, 1, 2.5f })
        {
            var clock = new GameClock { Speed = speed };
            var player = new TimelinePlayer();
            // The shared clock is somewhere between two ticks when the cutscene starts.
            for (int i = 0; i < 5; i++) clock.Advance();
            player.Play(Story);
            var log = new List<string>();
            double last = 0;
            int ticks = 0, ends = 0;
            while (player.Playing)
            {
                clock.Advance();
                if (ticks == 40) clock.HitStop(4);
                player.Advance(clock);
                foreach (var cue in player.Cues) log.Add($"{cue.Name}:{cue.Target}");
                if (player.Ended) ends++;
                foreach (float blend in new[] { 0, .5f, 1 })
                {
                    double now = player.At(blend);
                    Assert.InRange(now - last, -1e-9, Math.Max(1, speed) + 1e-6);
                    Assert.InRange(player.Tick - now, 0, Math.Max(2, speed + 1));
                    last = now;
                }
                ticks++;
            }
            Assert.Equal(["start:", "step:", "door:east", "door:west", "step:", "light:", "done:"], log);
            Assert.Equal(1, ends);
            Assert.InRange(ticks, 100 / speed - 2, 100 / speed + 8);
        }
    }

    [Fact]
    public void ASlowedCameraMovesBetweenTicksAndCutsClean()
    {
        var shots = new TimelineShots(TimelineShot.Move(0, new(0, A), new(50, B)), TimelineShot.Move(50, new(50, A with { Eye = new(50, 0, 0) }), new(100, A with { Eye = new(60, 0, 0) })));
        var clock = new GameClock { Speed = .3f };
        var player = new TimelinePlayer();
        var camera = new CameraDirector(CameraRig.Orbit(4), new(Vector3.Zero));
        player.Play(Story);
        int moved = 0, cuts = 0;
        for (int i = 0; i < 320; i++)
        {
            clock.Advance();
            player.Advance(clock);
            int shot = camera.Shot;
            camera.Tick(new(Vector3.Zero));
            var before = camera.PreviousPose.Eye;
            player.Direct(camera, shots);
            if (camera.Shot != shot) { cuts++; continue; }
            if (i is > 5 and < 300)
            {
                float step = Vector3.Distance(before, camera.Pose.Eye);
                Assert.InRange(step, 0, 1);
                if (step > 0) moved++;
            }
        }
        // It moves in nearly every tick, not once per whole tick of the timeline.
        Assert.True(moved > 270, $"{moved}");
        // The start and the second shot.
        Assert.Equal(2, cuts);
    }

    [Fact]
    public void DialogueStaysInStepInSlowMotionAndAfterAStop()
    {
        var sounds = new TimelineSounds("line", new TimelineClip<SpatialSound>(new(Ramp(1)), 10, 80));
        var clock = new GameClock();
        var player = new TimelinePlayer();
        player.Play(Story);
        var moments = new double[150];
        var heard = Listen(sounds, player, 150, i =>
        {
            if (i > 0) moments[i - 1] = player.At(1) + clock.Rate * 390 / 400;
            if (i == 30) clock.SlowMotion(.4f, 60);
            if (i == 60) clock.HitStop(10);
        }, clock);
        // A new pitch ramps in over the mixer's next block, so the voice may be off by about one tick.
        int checkedTicks = 0;
        for (int i = 13; i < 148; i++)
        {
            if (moments[i] > 66 || i is >= 59 and < 73) continue;
            Assert.Equal((moments[i] - 10) / 60, heard[i].First, .02);
            checkedTicks++;
        }
        Assert.True(checkedTicks > 70);
        Assert.Equal(0, heard[66].Playing);
    }

    [Fact]
    public void SoundClipsFadeLoopAndChangeSpeed()
    {
        var sounds = new TimelineSounds("bed",
            new TimelineClip<SpatialSound>(new(Ramp(.5f), Volume: .8f, Pitch: 2) { StartOffset = .1f }, 0, 60) { FadeIn = 20, Speed = .5f, Offset = .2f },
            new TimelineClip<SpatialSound>(new(Ramp(.5f)), 0, 90) { Loop = true });
        var player = new TimelinePlayer();
        player.Play(Story);
        var loops = new AudioLoops();
        for (int i = 0; i <= 80; i++)
        {
            player.Advance();
            loops.Clear();
            sounds.AddTo(loops, player, s => s with { Position = Vector3.UnitZ });
            if (i == 10)
            {
                var sound = loops[0].Sound;
                Assert.Equal(("bed/0/b", 1f, .4f), (loops[0].Key, sound.Pitch, MathF.Round(sound.Volume, 4)));
                Assert.Equal(.3f + 10f / 60, sound.StartOffset, 4);
                Assert.Equal(Vector3.UnitZ, sound.Position);
            }
            // .2 seconds of the first recording are left after its offsets. The second repeats.
            Assert.Equal(i < 12 ? 2 : 1, loops.Count);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimelineSounds("x", new TimelineClip<SpatialSound>(new(Ramp(.1f), Pitch: 8), 0, 9) { Speed = 2 }));
    }
}
