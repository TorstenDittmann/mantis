using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound is synthesized once at startup and played where it happens.</summary>
public sealed partial class ProjectGame
{
    private static readonly float[] Scale = [1, 1.125f, 1.25f, 1.5f, 1.6875f, 2];

    public override AudioListener Listener => new(_eye, Vector3.UnitX);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        SpatialSound At(SoundClip clip, float volume, float pitch = 1) => new(clip, _jelly.Center, volume, ReferenceDistance: 9, MaxDistance: 60, Pitch: pitch);
        return item.Kind switch
        {
            "leapt" => At(Clips.Boing, .5f, .95f + .05f * (Tick % 4)),
            "landed" => At(Clips.Plop, Math.Clamp(_fell * .1f, .2f, .8f), Math.Clamp(1.25f - _fell * .05f, .7f, 1.2f)),
            "softened" => At(Clips.Squelch, .25f, 1.1f),
            "squeezed" => At(Clips.Squelch, .5f, .8f),
            "popped" => At(Clips.Pop, .5f),
            "ate" => At(Clips.Ping, .35f, Scale[_count % 6] * (_count / 6 % 2 == 0 ? .75f : 1)),
            "served" => new(Clips.Done, Volume: .5f, Group: AudioGroup.UI),
            _ => null
        };
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "landed" => new(.3f, .2f, 80),
        "popped" => new(.1f, .4f, 60),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        loops.Add("pipes", new(Clips.Pipes, Volume: .25f, Group: AudioGroup.Ambience));
        float speed = _jelly.Bodies[_jelly.Me].Velocity.Length();
        float slide = Min(1, speed / 3) * (_jelly.Tight ? .5f : _jelly.Softness * .2f);
        if (slide > .02f) loops.Add("slide", new(Clips.Slide, _jelly.Center, slide, ReferenceDistance: 9, MaxDistance: 60, Pitch: .8f + .1f * speed));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        public static readonly SoundClip
            Boing = Make(.45f, 1, (t, noise) => .8f * Sin(Tau * (130 * t + 260 * t * t + 5 * Sin(Tau * 17 * t) * Exp(-t * 6))) * Exp(-t * 8) + .3f * noise.Low(900) * Exp(-t * 30)),
            Plop = Make(.4f, 2, (t, noise) => .9f * Sin(Tau * (78 * t + 5 * Exp(-t * 28))) * Exp(-t * 12) + .7f * noise.Low(500 + 1500 * Exp(-t * 40)) * Exp(-t * 18)),
            Squelch = Make(.5f, 3, (t, noise) => 1.3f * noise.Low(350 + 900 * Pow(Sin(Tau * 3.1f * t), 2)) * Exp(-t * 7) * (.6f + .4f * Sin(Tau * (24 * t + 30 * t * t)))),
            Pop = Make(.22f, 4, (t, noise) => .9f * Sin(Tau * (240 * t + 900 * t * t)) * Exp(-t * 26) + .4f * noise.High() * Exp(-t * 120)),
            Ping = Make(1.1f, 5, (t, _) => .3f * (Partial(t, 1046.5f, 5) + .4f * Partial(t, 2093, 8) + .2f * Partial(t, 3140, 12))),
            Done = Make(2.8f, 6, (t, _) => Chord(t, .12f, 1.6f, 392, 523.3f, 659.3f, 784)),
            Slide = Loop(2, 7, (t, noise) => 1.1f * noise.Low(420 + 260 * Sin(Tau * 2.5f * t) * Sin(Tau * 6.5f * t)) * (.55f + .45f * Sin(Tau * 11 * t))),
            Pipes = Loop(8, 8, (t, noise) => .35f * noise.Low(160 + 30 * Sin(Tau * t / 4)) + .05f * Sin(Tau * 55 * t) + Drip(t, 1.3f, 1240) + Drip(t, 3.9f, 980) + Drip(t, 5.2f, 1410));

        private static float Drip(float t, float at, float hz)
        {
            t -= at;
            return t is < 0 or > .7f ? 0 : .16f * Sin(Tau * (hz * t + 300 * t * t)) * Exp(-t * 28) + .05f * Sin(Tau * hz * .5f * t) * Exp(-t * 7) * Min(1, t * 200);
        }

        private static float Partial(float t, float hz, float decay) => Sin(Tau * hz * t) * Exp(-t * decay);
        private static float Chord(float t, float apart, float decay, params ReadOnlySpan<float> hz)
        {
            float sum = 0;
            for (int i = 0; i < hz.Length; i++)
                if (t - i * apart is > 0 and var u) sum += Min(1, u * 90) * (Partial(u, hz[i], decay) + .3f * Partial(u, 2 * hz[i], decay * 1.6f));
            return .22f * sum;
        }

        private sealed class Hiss(int seed)
        {
            private readonly Random _random = new(seed);
            private float _a, _b, _white;
            public void Next() => _white = 2 * _random.NextSingle() - 1;
            public float High() => .5f * _white;
            /// <summary>Two one-pole filters, scaled up as they narrow so the level stays useful.</summary>
            public float Low(float hz)
            {
                float k = 1 - Exp(-Tau * hz / Rate);
                _a += k * (_white - _a);
                _b += k * (_a - _b);
                return _b * Min(9, .75f / Sqrt(k));
            }
        }

        private static SoundClip Make(float seconds, int seed, Func<float, Hiss, float> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            var noise = new Hiss(seed);
            for (int i = 0; i < samples.Length; i++)
            {
                noise.Next();
                float fade = Min(1, Min(i / 40f, (samples.Length - i) / 1200f));
                samples[i] = Tanh(wave(i / (float)Rate, noise)) * fade * .9f;
            }
            return new(samples);
        }

        private static SoundClip Loop(float seconds, int seed, Func<float, Hiss, float> wave)
        {
            int length = (int)(seconds * Rate), blend = length / 6;
            var raw = new float[length + blend];
            var noise = new Hiss(seed);
            for (int i = 0; i < raw.Length; i++)
            {
                noise.Next();
                raw[i] = Tanh(wave(i / (float)Rate, noise)) * .8f;
            }
            // Fold the overrun into the start, with equal power, so the loop has no seam.
            for (int i = 0; i < blend; i++)
            {
                float t = i / (float)blend;
                raw[i] = Sqrt(t) * raw[i] + Sqrt(1 - t) * raw[length + i];
            }
            return new(raw.AsSpan(0, length));
        }
    }
}
