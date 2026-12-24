// A camp at night made of sound: wind, a crackling fire with a place in the world, footsteps that differ each time and quiet music.
// Every clip is computed from noise and tones, so there are no files. Walk closer to the fire and listen.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private static readonly Vector3 Fire = new(0, .3f, 0);

    private Vector3 _me, _before;
    private float _walked;
    private int _steps;
    private SeededRandom _dice = null!;
    private float _pitch, _side;

    public ProjectGame()
    {
        // Every group is a bus. A little shared reverb puts the sounds into one place.
        Audio.Bus(AudioGroup.Effects).Effects.Add(new Reverb { RoomSize = .5f, Damping = .7f, Wet = .12f });
        Audio[AudioGroup.Music] = .5f;
        Audio[AudioGroup.Ambience] = .8f;
    }

    public override string Title => "Sound";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 600;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 600).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, tick < 330 ? new(MoveY: 1, MoveX: -.15) : default))]);

    protected override void OnReset()
    {
        _me = _before = new(1.5f, 0, 11);
        (_walked, _steps, _pitch, _side) = (0, 0, 1, 1);
        _dice = new(Seed);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _before = _me;
        var way = new Vector3((float)input.MoveX, 0, -(float)input.MoveY) * (1.7f / 60);
        _me += way;
        _walked += MathF.Sqrt(way.X * way.X + way.Z * way.Z);
        // A step belongs to the distance walked, not to a timer. No two may sound the same.
        if (_walked < .72f) return;
        _walked -= .72f;
        _steps++;
        _side = -_side;
        _pitch = _dice.Range(.86f, 1.16f);
        Emit(new("step", "player"));
    }

    public override AudioListener Listener => new(_me + new Vector3(0, 1.6f, 0), Vector3.UnitX);

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "step"
        ? new(Clips.Steps[_steps % Clips.Steps.Length], _me + new Vector3(_side * .15f, 0, 0), Volume: .5f, ReferenceDistance: 2, Pitch: _pitch) : null;

    // Loops play as long as they are named here. The volume may change from tick to tick.
    public override void Loops(AudioLoops loops)
    {
        float gust = .55f + .45f * SeededNoise.Value(new Vector2(Tick / 150f, 0), 5);
        loops.Add("wind", new(Clips.Wind, Volume: gust, Group: AudioGroup.Ambience, Pitch: .9f + .2f * gust));
        loops.Add("fire", new(Clips.Fire, Fire, ReferenceDistance: 1.6f, MaxDistance: 25));
        loops.Add("music", new(Clips.Music, Volume: Math.Min(1, Tick / 240f), Group: AudioGroup.Music));
    }

    // Only the audio hosts touch this class, so a headless run computes no samples.
    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;

        internal static readonly SoundClip Wind = Looped(7, new Random(1), static (noise, t) =>
        {
            // Two bands of noise that swell against each other.
            float low = noise.Low(260 + 120 * MathF.Sin(MathF.Tau * t / 7)), high = noise.High(900);
            return low * .5f + high * .035f * (1 + MathF.Sin(MathF.Tau * 2 * t / 7));
        });

        internal static readonly SoundClip Fire = Looped(5, new Random(2), static (noise, t) =>
        {
            // A soft roar, and crackles: rare clicks that ring out quickly.
            if (noise.Dice.NextSingle() < 9f / Rate) noise.Spark = .35f + .65f * noise.Dice.NextSingle();
            noise.Spark *= .9965f;
            return noise.Low(170) * .35f + noise.High(1800) * noise.Spark * noise.Spark * .5f;
        });

        // Leaves under a boot: the heel, then the sole. Four takes, so that the ear finds no pattern.
        internal static readonly SoundClip[] Steps = [.. Enumerable.Range(0, 4).Select(take =>
        {
            var noise = new Noise(new Random(10 + take));
            return Safe((float[])[.. Enumerable.Range(0, Rate / 4).Select(i =>
            {
                float t = (float)i / Rate, sole = MathF.Max(0, t - .06f - .008f * take);
                float heel = MathF.Exp(-t * 60) * MathF.Min(1, t * 900), rest = sole > 0 ? MathF.Exp(-sole * 32) * MathF.Min(1, sole * 200) : 0;
                return noise.Low(240) * heel * 1.5f + noise.High(1400) * (.18f * heel + .22f * rest);
            })]);
        })];

        // Four long chords. Each note is a few detuned partials with a slow start.
        internal static readonly SoundClip Music = Chords(4, [[110, 164.8f, 220, 261.6f], [87.3f, 130.8f, 174.6f, 220], [130.8f, 164.8f, 196, 246.9f], [98, 146.8f, 196, 233.1f]]);

        private static SoundClip Chords(int seconds, float[][] chords)
        {
            var samples = new float[seconds * chords.Length * Rate];
            foreach (var (index, chord) in chords.Index())
                foreach (float hz in chord)
                    for (int i = 0; i < 2 * seconds * Rate; i++)
                    {
                        // Each chord fades in and out over its neighbours, and the last one over the first.
                        float t = (float)i / Rate, swell = MathF.Sin(MathF.PI * i / (2 * seconds * Rate));
                        float tone = MathF.Sin(MathF.Tau * hz * t) + .5f * MathF.Sin(MathF.Tau * hz * 1.003f * t) + .22f * MathF.Sin(MathF.Tau * hz * 2.001f * t);
                        samples[(index * seconds * Rate + i) % samples.Length] += tone * swell * swell * .035f;
                    }
            return Safe(samples);
        }

        // A clip refuses samples above 1. Bend loud ones over softly instead of cutting them off.
        private static SoundClip Safe(ReadOnlySpan<float> samples)
        {
            var safe = samples.ToArray();
            for (int i = 0; i < safe.Length; i++)
                if (MathF.Abs(safe[i]) is > .7f and var loud) safe[i] = MathF.Sign(safe[i]) * (.7f + .3f * MathF.Tanh((loud - .7f) / .3f));
            return new(safe);
        }

        // Compute a little more than the loop needs and fade its end into its start.
        private static SoundClip Looped(int seconds, Random dice, Func<Noise, float, float> at)
        {
            int length = seconds * Rate, fade = Rate / 2;
            var noise = new Noise(dice);
            float[] raw = [.. Enumerable.Range(0, length + fade).Select(i => at(noise, (float)i / Rate))];
            for (int i = 0; i < fade; i++)
            {
                float t = (float)i / fade;
                raw[i] = raw[i] * MathF.Sqrt(t) + raw[length + i] * MathF.Sqrt(1 - t);
            }
            return Safe(raw.AsSpan(0, length));
        }

        /// <summary>White noise through simple filters. It keeps their memory between samples.</summary>
        private sealed class Noise(Random dice)
        {
            private float _low, _lower, _high;
            internal Random Dice => dice;
            internal float Spark;
            private float White() => dice.NextSingle() * 2 - 1;
            internal float Low(float hz)
            {
                float k = 1 - MathF.Exp(-MathF.Tau * hz / Rate);
                _low += (White() - _low) * k;
                _lower += (_low - _lower) * k;
                return _lower * 6;
            }
            internal float High(float hz)
            {
                float white = White();
                _high += (white - _high) * (1 - MathF.Exp(-MathF.Tau * hz / Rate));
                return white - _high;
            }
        }
    }

    public override JsonObject State => new() { ["player"] = new JsonObject { ["x"] = _me.X, ["z"] = _me.Z, ["steps"] = _steps } };

    private readonly Mesh _ground = Solid.Box(new(60, 1, 60)).With(new(new(.07f, .08f, .05f, 1), 0, .95f));
    private readonly Mesh _log = Solid.Cylinder(.12f, 1.1f).With(new(new(.1f, .06f, .035f, 1), 0, .9f));
    private readonly Mesh _tree = Solid.Cone(.9f, 5).With(new(new(.02f, .045f, .025f, 1), 0, .95f));
    private VisualEmitter? _flames;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        float seconds = (float)TickAt(blend) / 60;
        var eye = Vector3.Lerp(_before, _me, blend) + new Vector3(0, 1.6f + .025f * MathF.Sin(_walked / .72f * MathF.PI), 0);
        var moon = Vector3.Normalize(new(-.5f, .8f, -.4f));
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, new(0, .8f, 0), 1).ViewProjection(aspect),
            ClearColor = new(.004f, .006f, .013f, 1), HdrExposure = .8f, Bloom = new(Threshold: 1.1f, Intensity: .3f),
            Lighting = new(Lighting.DirectionalShadow(Fire, moon, 30), new(eye, seconds), new(moon, 1), default, default),
            SunLight = new(.05f, .07f, .12f), Atmosphere = new() { Density = .012f, Ambient = new(.004f, .006f, .012f) }
        };
        if (_flames == null || seconds < _flames.Time) _flames = new(EffectLibrary.Fire(.9f, shadows: true), 3, Fire, start: -5);
        _flames.Advance(seconds);
        scene.Batches.Add(new(_ground, [new(Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]));
        scene.Batches.Add(new(_log, [.. Enumerable.Range(0, 5).Select(i => new Instance(Matrix4x4.CreateRotationZ(1.1f) * Matrix4x4.CreateTranslation(.25f, .2f, 0) * Matrix4x4.CreateRotationY(i * 1.257f), Vector4.One))]));
        scene.Batches.Add(new(_tree, [.. Enumerable.Range(0, 40).Select(i => new Instance(Matrix4x4.CreateTranslation(0, 2.5f, 7 + 9 * SeededNoise.At(i, 1)) * Matrix4x4.CreateRotationY(i * 2.4f), Vector4.One))
            .Where(t => MathF.Abs(t.Model.M41 - 1) > 1.6f || t.Model.M43 < 0)]));
        _flames.Draw(scene);
        if (_flames.Light() is { } light) scene.LocalLights = [light];
        return scene;
    }
}
