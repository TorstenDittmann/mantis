using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound is made from tones and noise when the game starts. The force of a blow sets its volume and pitch.</summary>
public sealed partial class ProjectGame
{
    public override AudioListener Listener
    {
        get
        {
            var ahead = _camera.Pose.Target - _camera.Pose.Eye;
            return new(_camera.Pose.Eye, Vector3.Normalize(new(-ahead.Z, 0, ahead.X)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        var feet = _climber.Feet;
        SpatialSound At(SoundClip clip, Vector3 place, float volume, float pitch = 1, int priority = 1) =>
            new(clip, place, volume, ReferenceDistance: 7, MaxDistance: 90, Pitch: pitch) { Priority = priority, DistanceLowPass = 6000 };
        float vary = .92f + .16f * SeededNoise.At(Tick, 1);
        switch (item.Kind)
        {
            case "step": return At(item.Reason == "wood" ? Clips.Board : Clips.Grit, feet, .3f, vary);
            case "jumped": return At(Clips.Grit, feet, .4f, .8f, 2);
            case "landed": return At(Clips.Thud, feet, item.Reason == "hard" ? .8f : .45f, vary, 3);
            case "grabbed": return At(Clips.Grit, feet + new Vector3(0, 2, 0), .6f, 1.3f, 3);
            case "pulled": return At(Clips.Cloth, feet + Vector3.UnitY, .35f, vary, 2);
            case "knock":
                for (int i = _blows.Count - 1; i >= 0 && _blows[i].Tick == Tick; i--)
                    if (item.ObjectId == $"body-{_blows[i].Body}")
                    {
                        // Heavier blows are lower and louder.
                        float force = Math.Clamp(Sqrt(_blows[i].Force) / 7, 0, 1);
                        return At(_blows[i].Body % 2 == 0 ? Clips.Crack : Clips.Thud, _blows[i].Point, .14f + .66f * force, 1.35f - .6f * force, 1);
                    }
                return null;
            case "broke": return At(item.ObjectId is "floor" or "stair" ? Clips.Snap : Clips.Crash, BrokenAt(item.ObjectId), item.ObjectId is "wall" or "wheel" ? 1 : .8f, 1, 5);
            case "rang": return new(Clips.Bell, Tower.BellAt, 1, ReferenceDistance: 14, MaxDistance: 300) { Priority = 9 };
            case "tremor": return new(Clips.Crash, new(0, 2, 0), .5f, ReferenceDistance: 14, MaxDistance: 200, Pitch: .6f) { Priority = 4 };
            case "reached": return new(Clips.Rest, Volume: .22f, Group: AudioGroup.UI);
            case "fell": return new(Clips.Cloth, Volume: .5f, Group: AudioGroup.UI, Pitch: .6f);
            default: return null;
        }
    }

    private Vector3 BrokenAt(string id) => _tower.World[id switch
    {
        "slab" => _tower.Tipper, "floor" => _tower.Hanging, "stair" => _tower.Stair, "wheel" => _tower.Wheel, _ => _tower.Leaning
    }].CenterOfMass;

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "landed" => new(.25f, .4f, 80),
        "grabbed" => new(.1f, .4f, 60),
        "tremor" => new(.6f, .3f, 900),
        "broke" => new(.7f, .5f, 250),
        "rang" => new(.3f, .6f, 400),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        float high = Math.Clamp(_climber.Feet.Y / 13, 0, 1);
        loops.Add("wind", new(Clips.Wind, Volume: .1f + .22f * high + .04f * Sin(Tick * .011f), Group: AudioGroup.Ambience, Pitch: .9f + .25f * high));
        // The clock still beats as long as its wheel turns.
        if (_tower.World[_tower.Wheel].Motion == RigidMotion.Kinematic) loops.Add("clock", new(Clips.Clock, Tower.WheelCenter, .4f, ReferenceDistance: 5, MaxDistance: 40));
        if (_tower.Tremor > .02f) loops.Add("tremor", new(Clips.Rumble, new(0, 2, 0), .85f * _tower.Tremor, ReferenceDistance: 14, MaxDistance: 200));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        public static readonly SoundClip
            Grit = Make(.16f, 1, (t, noise) => .8f * noise.Low(2400 * Exp(-t * 20) + 500) * Exp(-t * 34) + .22f * noise.High() * Exp(-t * 50)),
            Board = Make(.2f, 2, (t, noise) => .5f * noise.Low(900) * Exp(-t * 40) + .5f * Modes(t, 34, 168, 291, 507)),
            Cloth = Make(.4f, 3, (t, noise) => .5f * noise.Low(1800) * Sin(PI * Min(1, t / .4f)) * (.6f + .4f * Sin(t * 60))),
            Crack = Make(.5f, 5, (t, noise) => .8f * noise.Low(2600 * Exp(-t * 22) + 260) * Exp(-t * 15) + .34f * Modes(t, 24, 410, 655, 1130, 1710) + .4f * noise.High() * Exp(-t * 130)),
            Thud = Make(.5f, 6, (t, noise) => 1.1f * noise.Low(620 * Exp(-t * 14) + 150) * Exp(-t * 11) + .5f * Sin(Tau * 82 * t) * Exp(-t * 17)),
            Snap = Make(1.1f, 7, (t, noise) => .9f * noise.High() * Exp(-t * 60) + .5f * Modes(t, 18, 130, 233, 377) + (t > .14f ? .6f * noise.Low(1400) * Exp(-(t - .14f) * 6) : 0)),
            Crash = Make(2.6f, 8, (t, noise) => 1.2f * noise.Low(1300 * Exp(-t * 3) + 120) * Exp(-t * 1.9f) + .8f * Sin(Tau * (30 * t + 3 * (1 - Exp(-t * 9)))) * Exp(-t * 3)),
            Bell = Make(8, 9, (t, noise) => .24f * (Partial(t, 146.8f, .42f) + .8f * Partial(t, 293.7f, .6f) + .7f * Partial(t, 349.2f, .85f) + .45f * Partial(t, 440, 1.1f) + .55f * Partial(t, 587.3f, 1.2f)
                + .3f * Partial(t, 881, 2) + .22f * Partial(t, 1180, 2.8f) + .16f * Partial(t, 1571, 4)) + .3f * noise.High() * Exp(-t * 80)),
            Rest = Make(1.4f, 10, (t, _) => .16f * (Partial(t, 440, 3.4f) + (t > .12f ? Partial(t - .12f, 659.3f, 3.4f) : 0))),
            Clock = Loop(2, (t, noise) => Beat(t % 1, 720, noise) + .8f * Beat((t + .5f) % 1, 560, noise)),
            Wind = Loop(6, (t, noise) => .5f * noise.Low(320 + 140 * Sin(Tau * t / 6)) * (1 + .35f * Sin(Tau * t / 3))),
            Rumble = Loop(3, (t, noise) => 1.5f * noise.Low(95) + .5f * noise.Low(300) * (1 + .5f * Sin(Tau * t * 4 / 3)));

        private static float Beat(float t, float pitch, Noise noise) => (.3f * Sin(Tau * pitch * t) + .2f * Sin(Tau * pitch * 2.7f * t) + .3f * noise.High()) * Exp(-t * 55);
        private static float Partial(float t, float pitch, float decay) => Sin(Tau * pitch * t) * Exp(-t * decay);

        private static float Modes(float t, float decay, params ReadOnlySpan<float> pitches)
        {
            float sum = 0;
            for (int i = 0; i < pitches.Length; i++) sum += Partial(t, pitches[i], decay * (1 + .4f * i)) / (1 + .5f * i);
            return sum;
        }

        private static SoundClip Make(float seconds, uint seed, Func<float, Noise, float> sound)
        {
            var noise = new Noise(seed);
            var samples = new float[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                // The end fades out, so nothing stops with a click.
                samples[i] = Tanh(sound(t, noise)) * .8f * Min(1, t * 900) * Min(1, (samples.Length - i) / (.04f * Rate));
            }
            return new(samples);
        }

        // Its last quarter second blends into what comes before the start.
        private static SoundClip Loop(float seconds, Func<float, Noise, float> sound)
        {
            var noise = new Noise(77);
            int length = (int)(seconds * Rate), blend = Rate / 4;
            var raw = new float[length + blend];
            for (int i = 0; i < raw.Length; i++) raw[i] = Tanh(sound(i / (float)Rate, noise)) * .6f;
            var samples = new float[length];
            for (int i = 0; i < length; i++) samples[i] = i < blend ? raw[i] * i / blend + raw[length + i] * (1 - i / (float)blend) : raw[i];
            return new(samples);
        }

        private sealed class Noise(uint seed)
        {
            private readonly SeededRandom _random = new((int)seed);
            private float _low, _lower;

            public float High() => _random.Value() * 2 - 1;

            /// <summary>Noise below a pitch in hertz, through two poles.</summary>
            public float Low(float pitch)
            {
                float k = 1 - Exp(-Tau * pitch / Rate);
                _low += (High() - _low) * k;
                _lower += (_low - _lower) * k;
                return _lower * Min(6, .55f / Sqrt(k));
            }
        }
    }
}
