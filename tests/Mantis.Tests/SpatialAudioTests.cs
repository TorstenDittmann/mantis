using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SpatialAudioTests
{
    private static readonly SoundClip Tone = new([0, .75f, 0]);
    private static readonly AudioListener FacingNorth = new(Vector3.Zero, Vector3.UnitX);

    [Fact]
    public void EqualPowerPanTracksOrientationAndDistanceIncludingHeight()
    {
        var mix = new AudioMixer();
        var sound = new SpatialSound(Tone, Vector3.UnitX, MaxDistance: 3);
        Assert.Equal((0f, 1f), mix.Gains(sound, FacingNorth));
        Assert.Equal((1f, 0f), mix.Gains(sound, new(Vector3.Zero, -2 * Vector3.UnitX)));
        Assert.Equal((0f, .25f), mix.Gains(sound with { Position = 2 * Vector3.UnitX }, FacingNorth));
        Assert.Equal((0f, 0f), mix.Gains(sound with { Position = 3 * Vector3.UnitY }, FacingNorth));

        var (left, right) = mix.Gains(sound with { Position = new Vector3(.5f, 0, 0) }, FacingNorth);
        Assert.True(right > left && left > 0);
        Assert.Equal(1f, left * left + right * right, 5);
        (left, right) = mix.Gains(sound with { Position = Vector3.Zero }, FacingNorth);
        Assert.Equal(left, right);
        Assert.Equal(1f, left * left + right * right, 5);
    }

    [Fact]
    public void GroupVolumeAndMasterMultiplyAndLegacyClipsStayCentered()
    {
        var game = new Probe();
        var legacy = game.SpatialSoundFor(new("legacy", "menu"));
        Assert.True(legacy.HasValue);
        Assert.Same(Tone, legacy.Value.Clip);
        var mix = game.Audio;
        mix.MasterVolume = .5f;
        mix[AudioGroup.UI] = .25f;
        Assert.Equal((.5f, .5f), mix.Gains(legacy.Value, game.Listener));
        var ui = new SpatialSound(Tone, Volume: .5f, Group: AudioGroup.UI);
        Assert.Equal((.0625f, .0625f), mix.Gains(ui, game.Listener));
        mix[AudioGroup.UI] = 0;
        Assert.Equal((0f, 0f), mix.Gains(ui, game.Listener));
    }

    [Fact]
    public void InvalidInputsCannotReachTheAudioDevice()
    {
        var mix = new AudioMixer();
        var source = new SpatialSound(Tone, Vector3.UnitX);
        Assert.Throws<ArgumentOutOfRangeException>(() => mix.MasterVolume = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => mix[AudioGroup.Music] = 1.01f);
        Assert.Throws<ArgumentOutOfRangeException>(() => mix[(AudioGroup)900] = .9f);
        Assert.Throws<ArgumentOutOfRangeException>(() => mix.Gains(source with { Volume = -1 }, FacingNorth));
        Assert.Throws<ArgumentOutOfRangeException>(() => mix.Gains(source with { MaxDistance = 1 }, FacingNorth));
        Assert.Throws<ArgumentException>(() => mix.Gains(source, default));
        Assert.Throws<ArgumentException>(() => mix.Gains(source with { Position = new Vector3(float.NaN) }, FacingNorth));
        Assert.Throws<ArgumentNullException>(() => mix.Gains(default, FacingNorth));
    }

    [Fact]
    public void ActiveVoiceRespondsToMotionAndVolumeWithoutRestarting()
    {
        var game = new Probe();
        var levels = new List<(float, float)>();
        int starts = 0;
        var player = new AudioPlayer((slot, samples, left, right) =>
        {
            Assert.Same(Tone.Samples, samples);
            starts++;
            levels.Add((left, right));
            return true;
        }, (slot, left, right) =>
        {
            levels.Add((left, right));
            return levels.Count < 3;
        });

        game.Play(player, "right", "distant");
        game.Direction = -Vector3.UnitX;
        game.Audio[AudioGroup.Effects] = .5f;
        game.Play(player);
        game.Audio.MasterVolume = 0;
        game.Play(player);
        game.Play(player, "right");
        Assert.Equal(1, starts);
        Assert.Equal([(0f, 1f), (.5f, 0f), (0f, 0f)], levels);
    }

    [Fact]
    public void BurstsUseFreeVoicesThenStealTheQuietestAndOldest()
    {
        var game = new Probe();
        List<int> slots = [];
        var player = new AudioPlayer((slot, samples, left, right) =>
        {
            slots.Add(slot);
            return true;
        }, (slot, left, right) => true);
        // Games can lower the default of 64 voices. Events per tick are capped at 32.
        game.Audio.VoiceLimit = 16;
        var events = Enumerable.Repeat("legacy", 16).ToArray();
        events[3] = "quiet";
        game.Play(player, events);
        game.Play(player, "legacy", "quiet", "legacy");
        // Slot 3 is replaced first, the quiet cue is suppressed, then slot 0 is oldest.
        Assert.Equal(Enumerable.Range(0, 16).Concat([3, 0]), slots);
    }

    private sealed class Probe : Game.Game
    {
        public override string Title => "Audio probe";
        public override bool IsComplete => false;
        public override JsonObject State => new();
        public override Replay<GameInput> Replay { get; } = new([]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
        public Vector3 Direction = Vector3.UnitX;
        public override AudioListener Listener => new(Vector3.Zero, Direction);

        public override SoundClip? SoundFor(GameEvent item) => item.Kind == "legacy" ? Tone : null;

        public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
        {
            "right" => new(Tone, Vector3.UnitX),
            "distant" => new(Tone, 60 * Vector3.UnitX),
            "quiet" => new(Tone, Volume: .1f),
            _ => base.SpatialSoundFor(item)
        };

        public void Play(AudioPlayer player, params string[] events)
        {
            Step();
            foreach (var kind in events) Emit(new(kind, "source"));
            player.Advance(this);
        }
    }
}
