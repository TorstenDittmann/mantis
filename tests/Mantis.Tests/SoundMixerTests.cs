using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SoundMixerTests
{
    private static readonly AudioListener Listener = new(Vector3.Zero, Vector3.UnitX);

    private static string Fixture(string name, [CallerFilePath] string source = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", "fixtures", "audio", name));

    private static SoundClip Sine(float hz, int rate, float seconds, float volume = .5f)
    {
        var samples = new float[(int)(rate * seconds)];
        for (int i = 0; i < samples.Length; i++) samples[i] = volume * MathF.Sin(MathF.Tau * hz * i / rate);
        return new SoundClip(samples, rate, 1);
    }

    private static float[] Render(SoundMixer mixer, int frames)
    {
        var output = new float[2 * frames];
        mixer.Mix(output);
        return output;
    }

    private static float Peak(ReadOnlySpan<float> samples, int channel = -1)
    {
        float peak = 0;
        for (int i = 0; i < samples.Length; i++)
            if (channel < 0 || i % 2 == channel) peak = MathF.Max(peak, MathF.Abs(samples[i]));
        return peak;
    }

    [Fact]
    public void RecordingsPlayAtTheDeviceRateInStereo()
    {
        var mixer = LoopingAudioTests.Mixer(48_000);
        // Left and right differ, so a stereo clip must not be folded to mono.
        var stereo = new SoundClip([.5f, -.25f, .5f, -.25f, .5f, -.25f, .5f, -.25f], 44_100, 2);
        mixer.Start(0, stereo, true, new(1, 1), 0);
        var output = Render(mixer, 64);
        Assert.Equal(.5f, output[20], 4);
        Assert.Equal(-.25f, output[21], 4);

        // A 44.1 kHz one-shot of one second lasts one second at 48 kHz.
        mixer.Stop();
        var tone = Sine(1000, 44_100, 1);
        mixer.Start(0, tone, false, new(1, 1), 0);
        int frames = 0;
        var block = new float[2 * 480];
        while (mixer.ActiveVoices > 0)
        {
            mixer.Mix(block);
            frames += 480;
        }
        Assert.InRange(frames, 47_520, 48_480);
    }

    [Fact]
    public void StreamedAndDecodedClipsMixTheSameSamples()
    {
        byte[] data = File.ReadAllBytes(Fixture("chirp-stereo.ogg"));
        var whole = SoundClip.Load(data, stream: false);
        var streamed = SoundClip.Load(data, stream: true);
        foreach (bool loop in new[] { false, true })
            foreach (float pitch in new[] { 1f, .73f, 2.5f })
            {
                var a = LoopingAudioTests.Mixer(48_000);
                var b = LoopingAudioTests.Mixer(48_000);
                a.Start(3, whole, loop, new(1, 1, pitch), 5000);
                b.Start(3, streamed, loop, new(1, 1, pitch), 5000);
                // Two seconds cross the loop region several times.
                for (int i = 0; i < 200; i++)
                {
                    var left = Render(a, 480);
                    var right = Render(b, 480);
                    for (int s = 0; s < left.Length; s++)
                        Assert.True(MathF.Abs(left[s] - right[s]) < 1e-5f, $"pitch {pitch}, loop {loop}, sample {s}: {left[s]} vs {right[s]}");
                }
                Assert.Equal(a.ActiveVoices, b.ActiveVoices);
            }
    }

    [Fact]
    public void BusesRouteThroughTheirEffectsToTheMaster()
    {
        var layout = new AudioMixer();
        layout.Master.Effects.Clear();
        var cave = layout.AddBus("cave", layout.Bus(AudioGroup.Effects));
        var echo = new Delay { Time = .01f, Feedback = 0, Wet = 1, Dry = 0 };
        cave.Effects.Add(echo);
        Assert.Equal(6, cave.Index);
        Assert.Same(cave, layout.Bus("cave"));
        Assert.Throws<ArgumentException>(() => layout.AddBus("cave"));
        Assert.Throws<ArgumentException>(() => layout.Bus("nowhere"));

        var mixer = new SoundMixer(24_000);
        mixer.Configure(layout);
        var click = new SoundClip([1, 0, 0, 0]);
        var routed = layout.Mix(new SpatialSound(click) { Bus = "cave" }, Listener);
        Assert.Equal(6, routed.Bus);
        mixer.Start(0, click, false, routed, 0);
        var output = Render(mixer, 512);
        // The click arrives only through the 10 ms echo: 240 frames later.
        Assert.Equal(0, Peak(output.AsSpan(0, 2 * 240)));
        Assert.Equal(1f, output[2 * 240], 4);

        // A bus at zero volume silences everything routed through it, including its children.
        layout.Bus(AudioGroup.Effects).Volume = 0;
        mixer.Configure(layout);
        Render(mixer, 512);
        mixer.Start(0, click, false, routed, 0);
        Assert.Equal(0, Peak(Render(mixer, 1024)));
        // Music still reaches the master.
        var music = layout.Mix(new SpatialSound(click, Group: AudioGroup.Music), Listener);
        Assert.Equal(3, music.Bus);
        mixer.Start(1, click, false, music, 0);
        Assert.Equal(1f, Render(mixer, 64)[0]);

        // Removing the echo sends the click straight through once the bus has ramped back up.
        cave.Effects.Clear();
        layout.Bus(AudioGroup.Effects).Volume = 1;
        mixer.Configure(layout);
        Render(mixer, 512);
        mixer.Start(0, click, false, routed, 0);
        Assert.Equal(1f, Render(mixer, 8)[0]);
    }

    [Fact]
    public void EmptyBusesSettleTheirVolumeAndStillPassEffectTails()
    {
        var layout = new AudioMixer();
        layout.Master.Effects.Clear();
        var parent = layout.Bus(AudioGroup.Effects);
        var child = layout.AddBus("hall", parent);
        var mixer = new SoundMixer(24_000);
        var click = new SoundClip([1]);
        var mix = new VoiceMix(1, 1) { Bus = child.Index };
        parent.Volume = .5f;
        child.Volume = .5f;
        mixer.Configure(layout);
        Render(mixer, 5);
        mixer.Start(0, click, false, mix, 0);
        Assert.Equal(.25f, Render(mixer, 128)[0]);
        Assert.Equal(0, Peak(Render(mixer, 16)));

        child.Effects.Add(new Delay { Time = .01f, Feedback = 0, Wet = 1, Dry = 0 });
        mixer.Configure(layout);
        mixer.Start(0, click, false, mix, 0);
        Assert.Equal(0, Peak(Render(mixer, 64)));
        Assert.Equal(0, mixer.ActiveVoices);
        var tail = new float[512];
        Assert.False(mixer.Mix(tail));
        Assert.Equal(.25f, tail[2 * (240 - 64)], 4);
        child.Effects.Clear();
        mixer.Configure(layout);
        Assert.Equal(0, Peak(Render(mixer, 512)));
    }

    [Fact]
    public void TheMasterLimiterHoldsTheCeiling()
    {
        var layout = new AudioMixer();
        Assert.IsType<Limiter>(Assert.Single(layout.Master.Effects));
        var mixer = new SoundMixer(48_000);
        mixer.Configure(layout);
        var loud = Sine(220, 48_000, .5f, 1);
        for (int slot = 0; slot < 6; slot++) mixer.Start(slot, loud, false, new(1, 1), 0);
        var output = Render(mixer, 12_000);
        float ceiling = MathF.Pow(10, -1 / 20f);
        Assert.True(Peak(output) <= ceiling + 1e-6f, $"{Peak(output)}");
        Assert.True(Peak(output) > .85f);
    }

    [Fact]
    public void CompressorFiltersReverbAndDelayShapeTheBus()
    {
        float Level(Action<AudioBus> setup, SoundClip clip, int skip = 4800, int frames = 9600)
        {
            var layout = new AudioMixer();
            layout.Master.Effects.Clear();
            setup(layout.Bus(AudioGroup.Effects));
            var mixer = new SoundMixer(48_000);
            mixer.Configure(layout);
            mixer.Start(0, clip, true, layout.Mix(new SpatialSound(clip), Listener), 0);
            Render(mixer, skip);
            return Peak(Render(mixer, frames));
        }

        var low = Sine(100, 48_000, 1);
        var high = Sine(8000, 48_000, 1);
        // A 1 kHz low-pass keeps 100 Hz and removes most of 8 kHz. A high-pass does the opposite.
        Assert.InRange(Level(bus => bus.Effects.Add(new LowPassFilter { Cutoff = 1000 }), low), .48f, .52f);
        Assert.True(Level(bus => bus.Effects.Add(new LowPassFilter { Cutoff = 1000 }), high) < .01f);
        Assert.True(Level(bus => bus.Effects.Add(new HighPassFilter { Cutoff = 2000 }), low) < .01f);
        // 4:1 above -18 dBFS with a hard knee: a -6 dBFS sine comes out near -15 dBFS.
        float squeezed = Level(bus => bus.Effects.Add(new Compressor { Threshold = -18, Ratio = 4, Knee = 0, Release = .05f }), low);
        Assert.InRange(20 * MathF.Log10(squeezed), -16.5f, -13.5f);
        Assert.InRange(Level(bus => bus.Effects.Add(new Compressor { Threshold = -18, Ratio = 4, Makeup = 6 }), low), .2f, .45f);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Compressor { Ratio = .5f });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Reverb { RoomSize = float.NaN });
        Assert.Throws<ArgumentOutOfRangeException>(() => new Delay { Time = 3 });
    }

    [Theory]
    [InlineData(24_000)]
    [InlineData(44_100)]
    [InlineData(48_000)]
    public void DelayTimesNextToAWholeSampleEchoOnEveryTripRoundTheBuffer(int rate)
    {
        const int spacing = 1000, block = 480;
        foreach (int whole in new[] { 50, 192, 1023, 4096, 9600, rate + 1, 2 * rate - 1 })
        foreach (float samples in new[] { MathF.BitDecrement(whole), whole, MathF.BitIncrement(whole), whole + .5f })
        {
            var delay = new Delay { Time = samples / rate, Feedback = 0, Wet = 1, Dry = 0 };
            var processor = delay.Create(rate);
            processor.Configure(delay);
            // Seven seconds of clicks, more than three trips round the two-second buffer.
            var sound = new float[2 * (7 * rate / block * block)];
            for (int i = 0; i < sound.Length / 2; i += spacing) sound[2 * i] = sound[2 * i + 1] = 1;
            for (int at = 0; at < sound.Length; at += 2 * block) processor.Process(sound.AsSpan(at, 2 * block), block);

            float late = delay.Time * rate;
            int before = (int)MathF.Floor(late);
            float part = late - before;
            for (int i = before; i + 1 < sound.Length / 2; i += spacing)
            {
                Assert.Equal(1 - part, sound[2 * i], 5);
                Assert.Equal(part, sound[2 * i + 3], 5);
            }
        }
    }

    [Fact]
    public void DelayMixesAtATimeJustPastAWholeSampleAndWhileItGlides()
    {
        var layout = new AudioMixer();
        var echo = new Delay { Time = MathF.BitIncrement(192f) / 48_000, Dry = 0, Wet = 1, Feedback = 0 };
        layout.Master.Effects.Add(echo);
        var mixer = new SoundMixer(48_000);
        mixer.Configure(layout);
        // This time used to read one past the end of the buffer on the second trip round it.
        Assert.Equal(0, Peak(Render(mixer, 30 * 4800)));

        for (int i = 0; i < 1000; i++)
        {
            echo.Time = .001f + 1.999f * (.5f + .5f * MathF.Sin(i * .037f));
            mixer.Configure(layout);
            Assert.Equal(0, Peak(Render(mixer, 480)));
        }
    }

    [Fact]
    public void ReverbTailsOutliveTheVoiceAndRoomSizeChangesAtRuntime()
    {
        float Tail(float room)
        {
            var layout = new AudioMixer();
            layout.Master.Effects.Clear();
            var reverb = new Reverb { RoomSize = .2f, Damping = .3f, Wet = 1, Dry = 0 };
            layout.Bus(AudioGroup.Effects).Effects.Add(reverb);
            var mixer = new SoundMixer(48_000);
            mixer.Configure(layout);
            var burst = Sine(440, 48_000, .05f);
            mixer.Start(0, burst, false, new(1, 1) { Bus = 1 }, 0);
            Render(mixer, 4800);
            Assert.Equal(0, mixer.ActiveVoices);
            reverb.RoomSize = room;
            mixer.Configure(layout);
            Render(mixer, 24_000);
            return Peak(Render(mixer, 4800));
        }

        float small = Tail(.2f), large = Tail(.95f);
        Assert.True(small > 0, "The tail ended with the voice");
        Assert.True(large > 4 * small, $"{large} vs {small}");
    }

    [Fact]
    public void OcclusionDistanceAndDopplerShapeEachVoice()
    {
        var audio = new AudioMixer();
        var clip = new SoundClip([0, 1]);
        var near = new SpatialSound(clip, new Vector3(0, 0, -2), MaxDistance: 40) { DistanceLowPass = 1000 };
        Assert.Equal(0, audio.Mix(near with { Position = new Vector3(0, 0, -.5f) }, Listener).Cutoff);
        float mid = audio.Mix(near with { Position = new Vector3(0, 0, -20) }, Listener).Cutoff;
        Assert.InRange(mid, 1000, 20_000);
        Assert.InRange(audio.Mix(near with { Position = new Vector3(0, 0, -39.9f) }, Listener).Cutoff, 1000, 1020);

        var behind = new SpatialSound(clip) { Occlusion = 1 };
        var occluded = audio.Mix(behind, Listener);
        Assert.Equal((.5f, .5f, 600f), (occluded.Left, occluded.Right, occluded.Cutoff));
        Assert.Equal(300, audio.Mix(behind with { LowPass = 300 }, Listener).Cutoff);

        // A source approaching at a tenth of the speed of sound rises, and falls as it leaves.
        var car = new SpatialSound(clip, new Vector3(0, 0, -10)) { Velocity = new Vector3(0, 0, 34.3f), Doppler = 1 };
        Assert.Equal(1 / .9f, audio.Mix(car, Listener).Pitch, 4);
        Assert.Equal(1 / 1.1f, audio.Mix(car with { Velocity = new Vector3(0, 0, -34.3f) }, Listener).Pitch, 4);
        Assert.Equal(1.1f, audio.Mix(car with { Velocity = default }, Listener with { Velocity = new Vector3(0, 0, -34.3f) }).Pitch, 4);
        Assert.Equal(1, audio.Mix(car with { Doppler = 0 }, Listener).Pitch);
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.Mix(behind with { Occlusion = 2 }, Listener));

        // In the mixer an occluded 8 kHz tone loses nearly everything. A clear one passes.
        float Through(float cutoff)
        {
            var mixer = LoopingAudioTests.Mixer(48_000);
            var tone = Sine(8000, 48_000, .5f);
            mixer.Start(0, tone, true, new(1, 1) { Cutoff = cutoff }, 0);
            Render(mixer, 2400);
            return Peak(Render(mixer, 4800));
        }
        // Six samples per cycle peak at sin(60°) of the 0.5 amplitude.
        Assert.InRange(Through(0), .42f, .45f);
        Assert.True(Through(600) < .01f);
    }

    [Fact]
    public void PrioritiesDecideWhichVoicesAreStolen()
    {
        var game = new Firefight();
        game.Audio.VoiceLimit = 4;
        var starts = new List<(int Slot, int Frames)>();
        var host = new Recorder(starts);
        var player = new AudioPlayer(host);
        // Four quiet impacts fill the voices.
        game.Play(player, "impact", "impact", "impact", "impact");
        Assert.Equal([0, 1, 2, 3], starts.Select(s => s.Slot));
        // A louder impact replaces the oldest quiet one. A quieter one is dropped.
        game.Play(player, "loud", "faint");
        Assert.Equal((0, Firefight.Loud.Frames), starts[^1]);
        Assert.Equal((1, 1), (player.Stolen, player.Dropped));
        // Dialogue outranks every impact, even quiet ones, and impacts cannot take its slot.
        game.Play(player, "line");
        Assert.Equal(Firefight.Line.Frames, starts[^1].Frames);
        int dialogue = starts[^1].Slot;
        game.Play(player, "loud", "loud", "loud", "loud");
        Assert.DoesNotContain(starts.Skip(6), s => s.Slot == dialogue);
        Assert.Equal(1, player.Dropped);
        // A lower limit leaves slots past it alone. A higher one uses the free slots first.
        game.Audio.VoiceLimit = 6;
        game.Play(player, "impact");
        Assert.Equal(4, starts[^1].Slot);
        Assert.Throws<ArgumentOutOfRangeException>(() => game.Audio.VoiceLimit = AudioPlayer.MaxVoices + 1);
        Assert.Equal(64, new AudioMixer().VoiceLimit);
    }

    [Fact]
    public void TheSameReplayMixesTheSameSamplesAndCapturesThem()
    {
        float[] Run(Stream? capture)
        {
            var game = new Firefight();
            game.Audio.Bus(AudioGroup.Effects).Effects.Add(new Reverb { RoomSize = .7f });
            var mixer = new SoundMixer(48_000);
            using var recorder = capture == null ? null : new WaveRecorder(capture, 48_000, leaveOpen: true);
            mixer.Capture = recorder;
            var player = new AudioPlayer(mixer);
            var output = new float[2 * 800 * 30];
            for (int tick = 0; tick < 30; tick++)
            {
                game.Play(player, tick % 3 == 0 ? ["impact", "loud"] : tick == 7 ? ["line"] : []);
                mixer.Mix(output.AsSpan(2 * 800 * tick, 2 * 800));
            }
            return output;
        }

        var file = new MemoryStream();
        var first = Run(file);
        Assert.Equal(first, Run(null));
        Assert.True(Peak(first) > .05f);
        var wav = SoundClip.Load(file.ToArray(), stream: false);
        Assert.Equal((48_000, 2, 24_000), (wav.Rate, wav.Channels, wav.Frames));
        Assert.Equal(first, wav.Samples);
    }

    private sealed class Recorder(List<(int Slot, int Frames)> starts) : IAudioHost
    {
        private readonly HashSet<int> _playing = [];
        public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
        {
            starts.Add((slot, clip.Frames));
            _playing.Add(slot);
            return true;
        }
        public bool Update(int slot, VoiceMix mix) => _playing.Contains(slot);
        public void Stop(int slot) => _playing.Remove(slot);
        public void Configure(AudioMixer settings) { }
    }

    private sealed class Firefight : Game.Game
    {
        public static readonly SoundClip Impact = SoundClip.Sweep(400, 300, 90, .6f);
        public static readonly SoundClip Loud = SoundClip.Sweep(300, 500, 100, .5f, .4f);
        public static readonly SoundClip Line = SoundClip.Notes(150, 330, 440, 550);
        public override string Title => "Firefight";
        public override bool IsComplete => false;
        public override JsonObject State => new() { ["tick"] = Tick };
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }

        public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
        {
            "impact" => new(Impact, new Vector3(4, 0, -6), Volume: .5f),
            "faint" => new(Impact, new Vector3(4, 0, -30), Volume: .2f),
            "loud" => new(Loud, new Vector3(-2, 0, -2)),
            "line" => new(Line, Volume: .3f, Group: AudioGroup.Dialogue) { Priority = 10 },
            _ => null
        };

        public void Play(AudioPlayer player, params string[] events)
        {
            Step();
            foreach (var kind in events) Emit(new(kind, "source"));
            player.Advance(this);
        }
    }
}
