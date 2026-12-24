using System.Numerics;
using Mantis.Game;
using DummyOutput = Mantis.Platform.DummyOutput;
using Xunit;

namespace Mantis.Tests;

/// <summary>
/// Rooms, portals and the listener-driven reverb of <see cref="AudioEnvironment"/>: a courtyard, a hall entered
/// through an arch and a vestry behind a door off the hall, as in the Cloister sample.
/// </summary>
public sealed class AudioEnvironmentTests
{
    private static readonly Vector3 Arch = new(0, 1.8f, 6), Door = new(6, 1.1f, -7);

    private static (AudioMixer Mixer, AudioEnvironment Acoustics, AcousticRoom Hall, AcousticRoom Vestry, AcousticPortal Door) Cloister()
    {
        var mixer = new AudioMixer();
        var acoustics = new AudioEnvironment(mixer) { Blend = 2 };
        var hall = acoustics.AddRoom("hall", new(-6, 0, -14), new(6, 8, 6), RoomAcoustics.Hall);
        var vestry = acoustics.AddRoom("vestry", new(6, 0, -10), new(11, 3.5f, -4), RoomAcoustics.Room);
        acoustics.AddPortal("arch", Arch, hall);
        var door = acoustics.AddPortal("door", Door, vestry, hall, open: 0);
        return (mixer, acoustics, hall, vestry, door);
    }

    private static float Gain(VoiceMix mix) => MathF.Sqrt(mix.Left * mix.Left + mix.Right * mix.Right);

    [Fact]
    public void ReverbGrowsAcrossTheArchInsteadOfSwitchingAtTheWall()
    {
        var (_, acoustics, hall, _, _) = Cloister();
        Assert.Equal(RoomAcoustics.Outdoors, acoustics.Update(new(0, 1.65f, 16)));
        Assert.Null(acoustics.RoomAt(new(0, 1.65f, 16)));
        Assert.Same(hall, acoustics.RoomAt(new(0, 1.65f, 0)));

        // Walk in through the arch a few centimetres at a time. The wet level rises monotonically and never jumps.
        float previous = acoustics.Update(new(0, 1.65f, 9)).Wet, largest = 0;
        for (float z = 9; z >= 2; z -= .05f)
        {
            float wet = acoustics.Update(new(0, 1.65f, z)).Wet;
            Assert.True(wet >= previous - 1e-6f, $"wet fell at z = {z}");
            largest = MathF.Max(largest, wet - previous);
            previous = wet;
        }
        Assert.True(largest < .03f, $"largest step {largest}");
        Assert.Equal(RoomAcoustics.Hall.Wet, previous, 4);
        // Half way at the wall, and the hall's reverb object follows.
        var wall = acoustics.Update(new(0, 1.65f, 6));
        Assert.Equal((RoomAcoustics.Hall.Wet + RoomAcoustics.Outdoors.Wet) / 2, wall.Wet, 3);
        Assert.Equal(wall.RoomSize, acoustics.Reverb.RoomSize);
        // Standing on the floor still counts as deep inside: only the walls blend.
        Assert.Equal(RoomAcoustics.Hall, acoustics.Update(new(0, .1f, -4)));
        // Between two rooms the outdoors plays no part.
        var shared = acoustics.Update(new(6, 1.65f, -7));
        Assert.Equal((RoomAcoustics.Hall.RoomSize + RoomAcoustics.Room.RoomSize) / 2, shared.RoomSize, 3);
    }

    [Fact]
    public void ClosedDoorsOccludeAndOpenPortalsRedirectTheSound()
    {
        var (mixer, acoustics, hall, vestry, door) = Cloister();
        var speaker = new Vector3(9.4f, 1.6f, -7);
        var listener = new Vector3(3.6f, 1.65f, -7);

        // A shut door: no path, the full wall occlusion, and the sound stays where it is.
        var shut = acoustics.Trace(speaker, listener);
        Assert.Equal((vestry, hall, 0, 0f, 1f), (shut.SourceRoom, shut.ListenerRoom, shut.Portals, shut.Transmission, shut.Occlusion));
        var placed = acoustics.Place(new(SoundClip.Hum(100, 200), speaker), listener);
        Assert.Equal(speaker, placed.Position);
        Assert.Equal(1, placed.Occlusion);
        Assert.Equal("acoustics", placed.Bus);

        // Opening it lowers the occlusion smoothly to the portal's own loss.
        float last = 1;
        for (int i = 1; i <= 10; i++)
        {
            door.Open = i / 10f;
            float occlusion = acoustics.Trace(speaker, listener).Occlusion;
            Assert.True(occlusion < last, $"open {door.Open}");
            last = occlusion;
        }
        Assert.Equal(acoustics.PortalLoss, last, 5);

        // From the courtyard the organ is heard through the arch: from the arch's direction, at the length of the path.
        var organ = new Vector3(0, 4, -12.5f);
        var outside = new Vector3(5, 1.65f, 14);
        var path = acoustics.Trace(organ, outside);
        Assert.Equal(1, path.Portals);
        float around = Vector3.Distance(outside, Arch) + Vector3.Distance(Arch, organ);
        Assert.Equal(around, path.Distance, 3);
        var heard = acoustics.Place(new(SoundClip.Hum(100, 200), organ, MaxDistance: 80), outside).Position!.Value;
        Assert.Equal(around, Vector3.Distance(heard, outside), 3);
        Assert.True(Vector3.Dot(Vector3.Normalize(heard - outside), Vector3.Normalize(Arch - outside)) > .999f);

        // From the vestry, wind in the courtyard crosses both portals and loses more than through one.
        var wind = new Vector3(0, 4, 17);
        Assert.Equal(2, acoustics.Trace(wind, new(9, 1.65f, -7)).Portals);
        Assert.True(acoustics.Trace(wind, new(9, 1.65f, -7)).Occlusion > acoustics.Trace(wind, new(0, 1.65f, 0)).Occlusion);

        // The mixer turns occlusion into a quieter, darker voice.
        door.Open = 0;
        var muffled = mixer.Mix(acoustics.Place(new(SoundClip.Hum(100, 200), speaker), listener), new(listener, Vector3.UnitZ));
        door.Open = 1;
        var clear = mixer.Mix(acoustics.Place(new(SoundClip.Hum(100, 200), speaker), listener), new(listener, Vector3.UnitZ));
        Assert.True(Gain(muffled) < .6f * Gain(clear), $"{Gain(muffled)} vs {Gain(clear)}");
        Assert.True(muffled.Cutoff is > 0 and < 700, muffled.Cutoff.ToString());
        Assert.True(clear.Cutoff == 0 || clear.Cutoff > 10_000, clear.Cutoff.ToString());
        Assert.Equal(mixer.Bus("acoustics").Index, clear.Bus);
    }

    [Fact]
    public void UnpositionedAndRoutedSoundsKeepTheirOwnSettings()
    {
        var (_, acoustics, _, _, _) = Cloister();
        var music = new SpatialSound(SoundClip.Hum(100, 200), Group: AudioGroup.Music);
        Assert.Equal(music, acoustics.Place(music, new(0, 1.65f, 16)));
        var radio = new SpatialSound(SoundClip.Hum(100, 200), new Vector3(0, 1, 0)) { Bus = "music", Occlusion = 1 };
        var placed = acoustics.Place(radio, new(0, 1, 2));
        Assert.Equal("music", placed.Bus);
        Assert.Equal(1, placed.Occlusion);
    }

    [Fact]
    public void InvalidRoomsAndPortalsThrow()
    {
        var (mixer, acoustics, hall, _, door) = Cloister();
        Assert.Throws<ArgumentException>(() => acoustics.AddRoom("hall", Vector3.Zero, Vector3.One, RoomAcoustics.Room));
        Assert.Throws<ArgumentException>(() => acoustics.AddRoom("flat", Vector3.Zero, new(1, 0, 1), RoomAcoustics.Room));
        Assert.Throws<ArgumentOutOfRangeException>(() => acoustics.AddRoom("loud", Vector3.Zero, Vector3.One, new(2, 0, 0)));
        Assert.Throws<ArgumentException>(() => acoustics.AddPortal("loop", Vector3.Zero, hall, hall));
        Assert.Throws<ArgumentOutOfRangeException>(() => door.Open = 1.5f);
        Assert.Throws<ArgumentOutOfRangeException>(() => acoustics.Blend = 0);
        Assert.Throws<ArgumentException>(() => acoustics.Update(new(float.NaN, 0, 0)));
        // A second environment needs a bus of its own.
        Assert.Throws<ArgumentException>(() => new AudioEnvironment(mixer));
        Assert.NotNull(new AudioEnvironment(mixer, "crypt"));
    }

    [Fact]
    public void ARouteMixesTheSameSamplesEveryTime()
    {
        // The environment is game state: two runs of the same walk produce identical mixes.
        float[] Run()
        {
            var (mixer, acoustics, _, _, door) = Cloister();
            var sound = new SoundMixer(24_000);
            var player = new AudioPlayer(sound);
            var loops = new AudioLoops();
            var hum = SoundClip.Hum(500, 220, noise: .4f);
            var output = new List<float>();
            var block = new float[2 * 400];
            for (int tick = 0; tick < 240; tick++)
            {
                var eye = new Vector3(0, 1.65f, 12 - tick * .06f);
                door.Open = Math.Clamp((tick - 120) / 60f, 0, 1);
                acoustics.Update(eye);
                loops.Clear();
                loops.Add("voice", acoustics.Place(new(hum, new Vector3(9, 1.6f, -7)), eye));
                player.Advance(mixer, new(eye, Vector3.UnitX), [], loops);
                sound.Mix(block);
                output.AddRange(block);
            }
            return [.. output];
        }
        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void TheDeviceCountsBlocksThatMixLate()
    {
        // At 8 kHz a block lasts 64 ms. The time passes only when the mixer or the device spends it, so a
        // pause of the computer that runs this test cannot make a block late.
        static int Underruns(int milliseconds)
        {
            var clock = new ManualClock();
            using var mixed = new ManualResetEventSlim();
            using var rest = new ManualResetEventSlim();
            int blocks = 0;
            using var output = new DummyOutput(8000, 2, _ =>
            {
                // The eleventh block waits, so that exactly ten have played when the test reads the count.
                if (++blocks == 11)
                {
                    mixed.Set();
                    rest.Wait();
                }
                clock.Sleep(TimeSpan.FromMilliseconds(milliseconds));
            }, clock);
            Assert.True(mixed.Wait(TimeSpan.FromSeconds(60)));
            int underruns = output.Underruns;
            rest.Set();
            return underruns;
        }

        Assert.Equal(0, Underruns(0));
        Assert.Equal(0, Underruns(60));
        // A mixer slower than real time starves the device on every block.
        Assert.True(Underruns(120) >= 9);
    }

    [Fact]
    public void TheDummyDeviceKeepsRealTime()
    {
        int blocks = 0;
        var time = System.Diagnostics.Stopwatch.StartNew();
        using (new DummyOutput(8000, 2, _ => Interlocked.Increment(ref blocks)))
            Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref blocks) >= 5, TimeSpan.FromSeconds(60)));
        // Four blocks of 64 ms have played before the fifth is mixed, however slow the computer is.
        Assert.True(time.Elapsed.TotalSeconds >= .25, time.Elapsed.ToString());
    }

    /// <summary>A clock that moves only when something sleeps on it.</summary>
    private sealed class ManualClock : Mantis.Platform.AudioClock
    {
        private long _ticks;
        public override TimeSpan Now => new(Interlocked.Read(ref _ticks));
        public override void Sleep(TimeSpan time) => Interlocked.Add(ref _ticks, time.Ticks);
    }
}
