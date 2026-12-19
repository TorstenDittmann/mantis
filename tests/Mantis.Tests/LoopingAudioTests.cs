using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.Native;
using Xunit;

namespace Mantis.Tests;

public sealed class LoopingAudioTests
{
    private static readonly SoundClip Rain = new([.5f, -.5f]), Wind = new([.25f, -.25f]), Fan = new([.1f, .2f, .3f, .4f]);

    [Fact]
    public void BedsCrossFadeAndTheFanSagsWithoutRestarting()
    {
        var game = new Ward();
        var host = new Host();
        var player = host.Player();
        for (int i = 0; i < 6; i++)
        {
            game.Step();
            player.Advance(game);
        }

        // Rain starts at tick 1. Wind is silent until the fade reaches it on tick 2.
        Assert.Equal(["start 16 loop 1.000 1.000 1.000", "start 18 loop 1.000 1.000 1.000",
            "update 16 0.866 0.866 1.000", "start 17 loop 0.500 0.500 1.000", "update 18 1.000 1.000 0.900"],
            host.Log.Take(5));
        // When the fade ends, rain stops and its slot is released. The fan keeps its slot and sags.
        Assert.Contains("stop 16", host.Log);
        Assert.Equal(1, host.Log.Count(line => line.StartsWith("start 18")));
        Assert.Equal("update 18 1.000 1.000 0.500", host.Log.Last(line => line.StartsWith("update 18")));
        Assert.Equal("update 17 1.000 1.000 1.000", host.Log.Last(line => line.StartsWith("update 17")));
    }

    [Fact]
    public void TheSameTicksSendTheSameCommandsAndASeekResumesFromState()
    {
        List<string> Run(int skip)
        {
            var game = new Ward();
            var host = new Host();
            var player = host.Player();
            for (int i = 0; i < skip; i++) game.Step();
            for (int i = 0; i < 8; i++)
            {
                game.Step();
                player.Advance(game);
            }
            return host.Log;
        }

        Assert.Equal(Run(0), Run(0));
        // Starting at tick 5 plays only what tick 5 wants, at tick 5's volume and pitch.
        Assert.Equal(["start 16 loop 1.000 1.000 1.000", "start 17 loop 1.000 1.000 0.600"], Run(4).Take(2));
    }

    [Fact]
    public void ADroppedLoopRestartsAndSilentLoopsWaitForSound()
    {
        var game = new Ward();
        var host = new Host();
        var player = host.Player();
        game.Step();
        player.Advance(game);
        host.Dropped = true; // E.g. mute, a seek or a suspended browser audio clock.
        game.Step();
        player.Advance(game);
        host.Dropped = false;
        game.Step();
        player.Advance(game);
        Assert.Equal(2, host.Log.Count(line => line.StartsWith("start 18")));
        Assert.DoesNotContain(host.Log, line => line.StartsWith("start 17 loop 0.000"));
    }

    [Fact]
    public void LoopsStartAtTheirOffsetAndKeepItAcrossRestarts()
    {
        // Two cycles of 1.5 seconds wrap to 0.5 seconds of a one-second clip.
        var music = new SoundClip(new float[SoundClip.SampleRate]);
        var game = new Layers(music, 2.5f);
        var starts = new List<(int Slot, bool Loop, int Offset)>();
        bool dropped = false;
        var player = new AudioPlayer((slot, samples, loop, mix, offset) =>
        {
            if (dropped) return false;
            starts.Add((slot, loop, offset));
            return true;
        }, (slot, mix) => !dropped, slot => { });

        game.Step();
        player.Advance(game);
        game.Step();
        player.Advance(game);
        dropped = true;
        game.Step();
        player.Advance(game);
        dropped = false;
        game.Step();
        player.Advance(game);

        int half = SoundClip.SampleRate / 2;
        Assert.Equal([(16, true, half), (0, false, half), (16, true, half), (0, false, half)],
            starts.Where(start => start.Slot == 16 || start.Slot == 0).Take(4));
        Assert.Equal(1f, music.Duration);
    }

    [Fact]
    public void OneShotsPastTheirEndStaySilentAndOffsetsAreValidated()
    {
        var clip = new SoundClip(new float[240]);
        Assert.Equal(120, AudioMixer.StartSample(new(clip) { StartOffset = .005f }, false));
        Assert.Null(AudioMixer.StartSample(new(clip) { StartOffset = .01f }, false));
        Assert.Equal(0, AudioMixer.StartSample(new(clip) { StartOffset = .01f }, true));
        Assert.Equal(0, AudioMixer.StartSample(new(clip), false));
        Assert.Throws<ArgumentOutOfRangeException>(() => AudioMixer.StartSample(new(clip) { StartOffset = -1 }, true));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AudioMixer.StartSample(new(clip) { StartOffset = float.NaN }, false));
    }

    [Fact]
    public void HostsWithoutOffsetsStartAtTheTop()
    {
        var game = new Layers(new SoundClip(new float[SoundClip.SampleRate]), .5f);
        int starts = 0;
        var player = new AudioPlayer((slot, samples, loop, mix) => { starts++; return true; }, (_, _) => true, _ => { });
        game.Step();
        player.Advance(game);
        Assert.Equal(2, starts);
    }

    [Fact]
    public void TheNativeMixerReadsFromTheStartOffset()
    {
        var voices = new NativeAudio.Voice[1];
        voices[0] = new NativeAudio.Voice
        {
            Samples = [.1f, .2f, .3f, .4f], Position = 3, Loop = true, Left = 1, Right = 1,
            TargetLeft = 1, TargetRight = 1, Pitch = 1, TargetPitch = 1
        };
        var output = new float[6];
        NativeAudio.MixInto(voices, output);
        Assert.Equal([.4f, .4f, .1f, .1f, .2f, .2f], output);
    }

    [Fact]
    public void OlderHostsKeepOneShotsAndIgnoreLoops()
    {
        var game = new Ward();
        int starts = 0;
        var player = new AudioPlayer((slot, samples, left, right) => { starts++; return true; }, (_, _, _) => true);
        game.Ping = true;
        game.Step();
        player.Advance(game);
        Assert.Equal(1, starts);
    }

    [Fact]
    public void LoopsRejectDuplicatesOverflowAndUnsafePitch()
    {
        var loops = new AudioLoops();
        loops.Add("a", new(Rain));
        Assert.Throws<ArgumentException>(() => loops.Add("a", new(Wind)));
        Assert.Throws<ArgumentException>(() => loops.Add("", new(Wind)));
        for (int i = 1; i < AudioLoops.Limit; i++) loops.Add($"bed{i}", new(Wind));
        Assert.Throws<InvalidOperationException>(() => loops.Add("extra", new(Wind)));

        var mix = new AudioMixer();
        var listener = new AudioListener(Vector3.Zero, Vector3.UnitX);
        Assert.Equal(new VoiceMix(1, 1, 2), mix.Mix(new(Rain, Pitch: 2), listener));
        Assert.Throws<ArgumentOutOfRangeException>(() => mix.Mix(new(Rain, Pitch: 0), listener));
        Assert.Throws<ArgumentOutOfRangeException>(() => mix.Mix(new(Rain, Pitch: float.NaN), listener));
        Assert.Throws<ArgumentOutOfRangeException>(() => mix.Mix(new(Rain, Pitch: 9), listener));
    }

    [Fact]
    public void CrossFadeKeepsEqualPower()
    {
        Assert.Equal((1f, 0f), AudioMixer.CrossFade(-1));
        Assert.Equal((0f, 1f), AudioMixer.CrossFade(2));
        for (float t = 0; t <= 1; t += .125f)
        {
            var (from, to) = AudioMixer.CrossFade(t);
            Assert.Equal(1f, from * from + to * to, 5);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => AudioMixer.CrossFade(float.NaN));
    }

    [Fact]
    public void HumLoopsWithoutAJump()
    {
        var hum = SoundClip.Hum(500, 97, noise: .4f, volume: 1).Samples;
        Assert.Equal(12_000, hum.Length);
        float wrap = MathF.Abs(hum[0] - hum[^1]), largest = 0;
        for (int i = 1; i < hum.Length; i++) largest = MathF.Max(largest, MathF.Abs(hum[i] - hum[i - 1]));
        Assert.True(wrap <= largest, $"wrap {wrap} > largest step {largest}");
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundClip.Hum(10, 97));
    }

    [Fact]
    public void DesktopMixerResamplesWrapsAndReleases()
    {
        float[] ramp = [0, .1f, .2f, .3f];
        var voices = new NativeAudio.Voice[3];
        voices[0] = Voice(ramp, loop: false, pitch: 1);
        var output = new float[16];
        // Pitch 1 plays the clip unchanged, then frees the slot.
        Assert.True(NativeAudio.MixInto(voices, output));
        Assert.Equal([0, 0, .1f, .1f, .2f, .2f, .3f, .3f, 0, 0, 0, 0, 0, 0, 0, 0], output);
        Assert.Null(voices[0].Samples);

        // A loop at pitch 2 skips every other sample and wraps.
        voices[1] = Voice(ramp, loop: true, pitch: 2);
        NativeAudio.MixInto(voices, output);
        Assert.Equal([0, 0, .2f, .2f, 0, 0, .2f, .2f, 0, 0, .2f, .2f, 0, 0, .2f, .2f], output);

        // Pitch 0.5 interpolates, including across the wrap.
        voices[1] = Voice(ramp, loop: true, pitch: .5f);
        voices[1].Position = 3;
        NativeAudio.MixInto(voices, output);
        Assert.Equal(new[] { .3f, .15f, 0, .05f, .1f, .15f, .2f, .25f },
            Enumerable.Range(0, 8).Select(i => output[2 * i]), new Close());

        // A stop ramps to silence over one block, then frees the slot.
        voices[2] = Voice([1, 1, 1, 1], loop: true, pitch: 1);
        voices[2].TargetLeft = voices[2].TargetRight = 0;
        voices[2].Ending = true;
        voices[1] = default;
        NativeAudio.MixInto(voices, output);
        Assert.Equal(1f, output[0]);
        Assert.True(output[14] is > 0 and < .2f);
        Assert.Null(voices[2].Samples);
        Assert.False(NativeAudio.MixInto(voices, output));
    }

    private static NativeAudio.Voice Voice(float[] samples, bool loop, float pitch) => new()
    {
        Samples = samples, Loop = loop, Left = 1, Right = 1, TargetLeft = 1, TargetRight = 1,
        Pitch = pitch, TargetPitch = pitch
    };

    private sealed class Close : IEqualityComparer<float>
    {
        public bool Equals(float a, float b) => MathF.Abs(a - b) < 1e-5f;
        public int GetHashCode(float value) => 0;
    }

    private sealed class Host
    {
        public readonly List<string> Log = [];
        public bool Dropped;
        private readonly HashSet<int> _playing = [];

        public AudioPlayer Player() => new((slot, samples, loop, mix) =>
        {
            if (Dropped) return false;
            Log.Add(FormattableString.Invariant($"start {slot} {(loop ? "loop" : "once")} {mix.Left:F3} {mix.Right:F3} {mix.Pitch:F3}"));
            _playing.Add(slot);
            return true;
        }, (slot, mix) =>
        {
            if (Dropped || !_playing.Contains(slot)) return false;
            Log.Add(FormattableString.Invariant($"update {slot} {mix.Left:F3} {mix.Right:F3} {mix.Pitch:F3}"));
            return true;
        }, slot =>
        {
            Log.Add($"stop {slot}");
            _playing.Remove(slot);
        });
    }

    /// <summary>A music layer that joins at an offset and a sting that plays from the same point.</summary>
    private sealed class Layers(SoundClip music, float offset) : Game.Game
    {
        public override string Title => "Layers";
        public override bool IsComplete => false;
        public override JsonObject State => new() { ["tick"] = Tick };
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw) => new();
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) => Emit(new("sting", "music"));
        public override SpatialSound? SpatialSoundFor(GameEvent item) =>
            new SpatialSound(music) { StartOffset = offset % music.Duration };
        public override void Loops(AudioLoops loops) =>
            loops.Add("music", new(music, Group: AudioGroup.Music) { StartOffset = offset });
    }

    /// <summary>Rain cross-fades to wind over ticks 1 to 4 while a fan winds down.</summary>
    private sealed class Ward : Game.Game
    {
        public override string Title => "Ward";
        public override bool IsComplete => false;
        public override JsonObject State => new() { ["tick"] = Tick };
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw) => new();
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { if (Ping) Emit(new("ping", "bell")); }
        public bool Ping;

        public override SoundClip? SoundFor(GameEvent item) => Rain;

        public override void Loops(AudioLoops loops)
        {
            var (rain, wind) = AudioMixer.CrossFade((Tick - 1) / 3f);
            if (rain > 0) loops.Add("rain", new(Rain, Volume: rain, Group: AudioGroup.Ambience));
            loops.Add("wind", new(Wind, Volume: wind, Group: AudioGroup.Ambience));
            loops.Add("fan", new(Fan, Pitch: MathF.Max(.5f, 1 - .1f * (Tick - 1))));
        }
    }
}
