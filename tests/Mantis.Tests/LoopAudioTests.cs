using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Native;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LoopAudioTests : IDisposable
{
    private readonly string _work = Directory.CreateTempSubdirectory("mantis-loop-audio-").FullName;

    public void Dispose() => Directory.Delete(_work, true);

    // A short recording, loaded from bytes as an asset would be, so the tests can tell whether it was decoded.
    private static SoundClip Recording(float seconds)
    {
        using var stream = new MemoryStream();
        using (var recorder = new WaveRecorder(stream, 24_000, leaveOpen: true))
        {
            var samples = new float[(int)(seconds * 24_000) * 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = MathF.Sin(i * .05f) * .3f;
            recorder.Write(samples);
        }
        return SoundClip.Load(stream.ToArray());
    }

    private sealed class Log : IAudioHost
    {
        public readonly List<string> Lines = [];
        public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
        {
            Lines.Add($"start {slot} {loop} {mix.Left:F3} {mix.Right:F3} {mix.Pitch:F3} {mix.Bus} {mix.Cutoff:F0} {offset}");
            return true;
        }
        public bool Update(int slot, VoiceMix mix)
        {
            Lines.Add($"update {slot} {mix.Left:F3} {mix.Right:F3} {mix.Pitch:F3}");
            return true;
        }
        public void Stop(int slot) => Lines.Add($"stop {slot}");
        public void Configure(AudioMixer settings) { }
    }

    private static readonly SoundClip Boom = new([.5f, -.5f, .25f]), Hum = new([.1f, .2f, .1f, -.1f]);

    private sealed class Yard : Game.Game
    {
        public override string Title => "Yard";
        public override bool IsComplete => false;
        public override JsonObject State => new() { ["tick"] = Tick };
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { if (Tick % 2 == 0) Emit(new("bang", "gun")); }
        public override AudioListener Listener => YardSound.Listener(Tick);
        public override SpatialSound? SpatialSoundFor(GameEvent item) => YardSound.Bang(Tick);
        public override void Loops(AudioLoops loops) => YardSound.Loops(Tick, loops);
    }

    private static class YardSound
    {
        public static AudioListener Listener(int tick) => new(new(tick * .5f, 0, 0), Vector3.UnitX) { Velocity = new(30, 0, 0) };
        public static SpatialSound Bang(int tick) =>
            new(Boom, new(4, 0, tick), ReferenceDistance: 2, MaxDistance: 40) { Priority = tick % 3, Doppler = 1, DistanceLowPass = 2000 };
        public static void Loops(int tick, AudioLoops loops)
        {
            if (tick < 5) loops.Add("hum", new(Hum, new(-3, 0, 0), Volume: .5f + tick * .1f));
        }
    }

    [Fact]
    public void TheGameFreeAdvanceIssuesTheSameCommandsAsAGame()
    {
        var game = new Yard();
        game.Audio.VoiceLimit = 2;
        var viaGame = new Log();
        var gamePlayer = new AudioPlayer(viaGame);
        var direct = new Log();
        var player = new AudioPlayer(direct);
        var settings = new AudioMixer { VoiceLimit = 2 };
        var loops = new AudioLoops();
        for (int tick = 1; tick <= 8; tick++)
        {
            game.Step(GameInput.None);
            gamePlayer.Advance(game);
            loops.Clear();
            YardSound.Loops(tick, loops);
            SpatialSound[] sounds = tick % 2 == 0 ? [YardSound.Bang(tick)] : [];
            player.Advance(settings, YardSound.Listener(tick), sounds, loops);
        }
        Assert.Equal(viaGame.Lines, direct.Lines);
        Assert.Contains(direct.Lines, line => line.StartsWith("stop 256"));
        Assert.Equal(gamePlayer.Stolen + gamePlayer.Dropped, player.Stolen + player.Dropped);
        Assert.True(player.Stolen + player.Dropped > 0);
    }

    private LoopAudio Headless(string name = "trace.json") =>
        new(new LoopOptions { AudioTrace = Path.Combine(_work, name) }, headless: true);

    [Fact]
    public void HeadlessAudioFollowsVoicesWithoutDecodingAndClearsEachTick()
    {
        var shot = Recording(.1f);
        var wind = Recording(.5f);
        using var audio = Headless();
        audio.Mixer.AddBus("yard");
        audio.Listener = new(Vector3.Zero, Vector3.UnitX);
        audio.Play(new(shot) { Bus = "yard" });
        audio.Loops.Add("wind", new(wind, Volume: .5f));
        audio.EndTick();
        Assert.Equal(0, audio.Loops.Count);
        // The loop is still wanted: it keeps its voice. The one-shot ends after its 0.1 seconds.
        for (int i = 0; i < 10; i++)
        {
            audio.Loops.Add("wind", new(wind, Volume: .5f));
            audio.EndTick();
        }
        var report = audio.Report();
        Assert.True((bool)report["headless"]!);
        Assert.Null((string?)report["driver"]);
        Assert.Equal(2, (int)report["starts"]!);
        Assert.Equal(1, (int)report["loopStarts"]!);
        Assert.Equal(0, (int)report["decoded"]!);
        Assert.False(shot.IsDecoded);
        Assert.False(wind.IsDecoded);
    }

    private static (int Rate, float[] Samples) ReadWave(string path)
    {
        var clip = SoundClip.Load(File.ReadAllBytes(path));
        return (clip.Rate, clip.Samples);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(7)]
    public void AHeadlessRecordingLastsAsLongAsItsTicks(int rate)
    {
        string path = Path.Combine(_work, "run.wav");
        var shot = Recording(.1f);
        using (var audio = new LoopAudio(new LoopOptions { TicksPerSecond = rate, RecordAudio = path }, headless: true))
        {
            Assert.Equal(48_000, audio.SampleRate);
            for (int tick = 0; tick < rate; tick++)
            {
                if (tick == rate / 2) audio.Play(new(shot));
                audio.EndTick();
            }
            Assert.Equal(0, audio.Faults);
        }
        var (sampleRate, samples) = ReadWave(path);
        Assert.Equal(48_000, sampleRate);
        Assert.Equal(2 * 48_000, samples.Length);
        // The shot starts on its own tick, not a buffer later.
        int start = 2 * (int)((long)(rate / 2) * 48_000 / rate);
        Assert.All(samples[..start], sample => Assert.Equal(0, sample));
        Assert.Contains(samples[start..(start + 400)], sample => MathF.Abs(sample) > .05f);
    }

    [Fact]
    public void ARecordingStartedLaterJoinsTheVoicesThatPlay()
    {
        // One recording of the whole run and one of its second half hold the same sound over that half.
        float[] Run(string name, int from)
        {
            string path = Path.Combine(_work, name + ".wav");
            var wind = Recording(.31f);
            var shot = Recording(.8f);
            using (var audio = Headless(name + ".json"))
            {
                for (int tick = 0; tick < 60; tick++)
                {
                    if (tick == from) audio.Record(path);
                    if (tick == 10) audio.Play(new(shot));
                    audio.Loops.Add("wind", new(wind));
                    audio.EndTick();
                }
                Assert.Equal(1, (int)audio.Report()["loopStarts"]!);
                audio.StopRecording();
                audio.EndTick();
            }
            return ReadWave(path).Samples;
        }
        var whole = Run("whole", 0);
        var half = Run("half", 30);
        Assert.Equal(2 * 48_000, whole.Length);
        Assert.Equal(48_000, half.Length);
        for (int i = 0; i < half.Length; i++) Assert.Equal(whole[48_000 + i], half[i], .02f);
        Assert.Contains(half, sample => MathF.Abs(sample) > .1f);
    }

    [Fact]
    public void AHeadlessRecordingFollowsMuteStopAndKeepsTheCommands()
    {
        string Run(string name, bool record)
        {
            var wind = Recording(.5f);
            using var audio = Headless(name + ".json");
            if (record) audio.Record(Path.Combine(_work, name + ".wav"));
            for (int tick = 0; tick < 40; tick++)
            {
                if (tick == 10) audio.Muted = true;
                if (tick == 20) audio.Muted = false;
                if (tick == 30) audio.Stop();
                if (tick < 30) audio.Loops.Add("wind", new(wind));
                audio.EndTick();
            }
            return (string)audio.Report()["commandHash"]!;
        }
        Assert.Equal(Run("plain", false), Run("recorded", true));
        var samples = ReadWave(Path.Combine(_work, "recorded.wav")).Samples;
        float Peak(int fromTick, int toTick) => samples[(fromTick * 1600)..(toTick * 1600)].Max(MathF.Abs);
        Assert.True(Peak(0, 10) > .1f);
        Assert.Equal(0, Peak(10, 20));
        Assert.True(Peak(20, 30) > .1f);
        Assert.Equal(0, Peak(30, 40));
    }

    [Fact]
    public void HoldMuteAndStopSilenceLoopsUntilTheNextTickWantsThem()
    {
        var wind = Recording(.5f);
        using var audio = Headless();
        void Tick()
        {
            audio.Loops.Add("wind", new(wind));
            audio.EndTick();
        }
        Tick();
        audio.Hold();
        audio.Hold();
        Tick();
        audio.Muted = true;
        Tick();
        audio.Play(new(wind));
        audio.EndTick();
        audio.Muted = false;
        Tick();
        audio.Stop();
        Tick();
        // Started once, after the hold, after unmuting and after the stop. Nothing plays while muted.
        Assert.Equal(4, (int)audio.Report()["loopStarts"]!);
        Assert.Equal(4, (int)audio.Report()["starts"]!);
        audio.Dispose();
        var log = JsonNode.Parse(File.ReadAllText(Path.Combine(_work, "trace.json")))!["log"]!.AsArray()
            .Select(c => (string)c![0]!).ToArray();
        Assert.Equal(["start", "hold", "start", "mute", "unmute", "start", "stop all", "start"], log);
    }

    [Fact]
    public void TheSameCallsHashTheSameAndRumbleIsRecorded()
    {
        string Run(string name, float pitch)
        {
            var clip = Recording(.2f);
            using var audio = Headless(name);
            for (int tick = 0; tick < 20; tick++)
            {
                audio.Listener = new(new(tick, 0, 0), Vector3.UnitX);
                if (tick % 4 == 0) audio.Play(new(clip, new(0, 0, 3), Pitch: pitch));
                if (tick == 3) Assert.False(audio.Rumble(new(.5f, .2f, 80)));
                audio.EndTick();
            }
            Assert.Equal(1, (int)audio.Report()["rumbles"]!);
            return (string)audio.Report()["commandHash"]!;
        }
        Assert.Equal(Run("a.json", 1), Run("b.json", 1));
        Assert.NotEqual(Run("c.json", 1), Run("d.json", 1.5f));
        using var audio = Headless("e.json");
        Assert.Throws<ArgumentOutOfRangeException>(() => audio.Rumble(new(2, 0, 10)));
    }

    [Fact]
    public void LoopOptionsReadTheAudioFlags()
    {
        var options = LoopOptions.Parse(["--mute", "--record-audio", "run.wav", "--audio-trace", "audio.json", "--seed", "4"], out var rest);
        Assert.True(options.Mute);
        Assert.Equal("run.wav", options.RecordAudio);
        Assert.Equal("audio.json", options.AudioTrace);
        Assert.Equal(["--seed", "4"], rest);
        Assert.Throws<ArgumentException>(() => LoopOptions.Parse(["--record-audio", "run.mp3"], out _));
        using var muted = new LoopAudio(new LoopOptions { Mute = true }, headless: true);
        Assert.True(muted.Muted);
    }
}
