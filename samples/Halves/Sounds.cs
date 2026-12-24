using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound is synthesized once at startup and played where it happens.</summary>
public sealed partial class ProjectGame
{
    public override AudioListener Listener => new(Here.Eye, Vector3.UnitX);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        // The cut or the break of this tick, or the middle of the picture.
        var place = Here.Target;
        float size = .1f;
        for (int i = _slashes.Count - 1; i >= 0 && _slashes[i].Tick == Tick; i--) (place, size) = (_slashes[i].Point, _slashes[i].Size);
        SpatialSound At(SoundClip clip, float volume, float pitch = 1, int priority = 1) => new(clip, place, volume, ReferenceDistance: 9, MaxDistance: 80, Pitch: pitch) { Priority = priority };
        return item.Kind switch
        {
            "swing" => new(Clips.Swish, Volume: .35f, Pitch: .95f + .1f * (Tick % 3)),
            "tossed" => new(Clips.Toss, Volume: .22f, Pitch: item.ObjectId == "melon" ? .8f : 1.1f),
            // Small fruit sounds higher than a melon.
            "cut" when item.ObjectId == "fruit" => At(Clips.Juice, .75f, Math.Clamp(1.35f - 1.6f * size, .8f, 1.3f), 3),
            "cut" => At(Clips.Stone, .8f, item.Reason == "jar" ? 1.35f : 1, 4),
            "broke" => At(Clips.Crash, .9f, 1, 4),
            "halved" when item.Reason == "perfect" => new(Clips.Chime, Volume: .5f, Group: AudioGroup.UI) { KeepSpeed = true },
            "missed" => new(Clips.Thud, Volume: .3f, Group: AudioGroup.UI),
            "arrived" => new(Clips.Chime, Volume: .25f, Group: AudioGroup.UI, Pitch: .5f),
            "finished" => new(Clips.Done, Volume: .5f, Group: AudioGroup.UI, Pitch: item.Reason == "record" ? 1.12f : 1),
            _ => null
        };
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "cut" => item.ObjectId == "fruit" ? new(.2f, .4f, 70) : new(.6f, .6f, 140),
        "broke" => new(.8f, .4f, 220),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        loops.Add("garden", new(Clips.Garden, Volume: .3f, Group: AudioGroup.Ambience));
        if (_rumble > .02f) loops.Add("rubble", new(Clips.Rubble, Here.Target with { Y = 0 }, Min(.8f, _rumble), ReferenceDistance: 9, MaxDistance: 80));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        public static readonly SoundClip
            Swish = Make(.28f, 1, (t, noise) => 1.6f * noise.Low(900 + 5200 * Exp(-Pow((t - .08f) * 22, 2))) * Exp(-Pow((t - .09f) * 15, 2))),
            Toss = Make(.3f, 2, (t, noise) => .6f * Sin(Tau * (150 * t + 420 * t * t)) * Exp(-t * 14) + .5f * noise.Low(700) * Exp(-t * 16)),
            Juice = Make(.55f, 3, (t, noise) => .9f * noise.High() * Exp(-t * 60) + 1.2f * noise.Low(2400 * Exp(-t * 9) + 300) * Exp(-t * 11) * (1 + .7f * Sin(Tau * 31 * t)) + .5f * Sin(Tau * (95 * t + 6 * Exp(-t * 30))) * Exp(-t * 20)),
            Stone = Make(1.3f, 4, (t, noise) => .8f * noise.High() * Exp(-t * 45) + Modes(t, 6, 1870, 2930, 4270) * .16f + .9f * noise.Low(1500 * Exp(-t * 7) + 180) * Exp(-t * 6) + .4f * Sin(Tau * 62 * t) * Exp(-t * 9)),
            Crash = Make(1.4f, 5, (t, noise) => 1.1f * noise.Low(1900 * Exp(-t * 8) + 150) * Exp(-t * 4) + Modes(t, 18, 310, 520, 890) * .25f + .5f * noise.High() * Exp(-t * 60) + (t > .16f ? .6f * noise.Low(1200) * Exp(-(t - .16f) * 12) : 0)),
            Thud = Make(.4f, 6, (t, noise) => .8f * Sin(Tau * (70 * t + 4 * Exp(-t * 25))) * Exp(-t * 13) + .4f * noise.Low(400) * Exp(-t * 16)),
            Chime = Make(1.8f, 7, (t, _) => .22f * (Partial(t, 1318.5f, 3) + .5f * Partial(t, 2637, 5) + .25f * Partial(t, 3955, 8) + (t > .07f ? Partial(t - .07f, 1975.5f, 3.2f) : 0))),
            Done = Make(2.8f, 8, (t, _) => Chord(t, .13f, 1.6f, 392, 493.9f, 587.3f, 784)),
            Garden = Loop(8, 9, (t, noise) => .3f * noise.Low(420 + 160 * Sin(Tau * t / 8)) * (1 + .4f * Sin(Tau * t / 4)) + Bird(t, 1.1f, 3100) + Bird(t, 1.32f, 3400) + Bird(t, 4.6f, 2600) + Bird(t, 4.78f, 2900) + Bird(t, 4.96f, 2600) + Bird(t, 6.4f, 3700)),
            Rubble = Loop(3, 10, (t, noise) => 1.2f * noise.Low(150 + 50 * Sin(Tau * t / 1.5f)) + .25f * noise.High() * Max(0, Sin(Tau * t * 7) * Sin(Tau * t * 11 / 3)));

        private static float Bird(float t, float at, float hz)
        {
            t -= at;
            return t is < 0 or > .16f ? 0 : .05f * Sin(Tau * (hz * t + 14 * Sin(Tau * 9 * t))) * Sin(PI * t / .16f);
        }

        private static float Partial(float t, float hz, float decay) => Sin(Tau * hz * t) * Exp(-t * decay);
        private static float Modes(float t, float decay, params ReadOnlySpan<float> hz)
        {
            float sum = 0;
            for (int i = 0; i < hz.Length; i++) sum += Partial(t, hz[i], decay * (1 + .4f * i));
            return sum;
        }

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
