using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound is synthesized once at startup. A blow's recorded force sets its volume and pitch.</summary>
public sealed partial class ProjectGame
{
    public override AudioListener Listener
    {
        get
        {
            var ahead = _camera.Target - _camera.Eye;
            return new(_camera.Eye, Vector3.Normalize(new(-ahead.Z, 0, ahead.X)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        Blow? Heard(Struck kind)
        {
            for (int i = _history.Count - 1; i >= 0 && _history[i].Tick == Tick; i--)
                if (_history[i].Kind == kind && (kind != Struck.Stone || item.ObjectId == $"stone-{_history[i].Body}")) return _history[i];
            return null;
        }
        // Distances are long, so the reference distance keeps the far side of the gorge audible.
        SpatialSound? At(Struck kind, SoundClip clip, float volume, float pitch = 1, int priority = 1) => Heard(kind) is { } blow
            ? new(clip, blow.Point, volume, ReferenceDistance: 16, MaxDistance: 160, Pitch: pitch) { Priority = priority, DistanceLowPass = 5000 } : null;

        switch (item.Kind)
        {
            case "fired": return At(Struck.Muzzle, Clips.Cannon, .95f, item.Reason == "powder" ? .92f : 1, 5);
            case "struck": return At(Struck.Ball, Clips.Crack, .9f, .8f, 4);
            case "exploded": return At(Struck.Powder, Clips.Blast, 1, item.ObjectId == "keg" ? .86f : 1, 6);
            case "knock":
                if (Heard(Struck.Stone) is not { } knock) return null;
                // Heavier blows are lower and louder.
                float force = Math.Clamp((knock.Force - 4) / 34, 0, 1);
                return At(Struck.Stone, knock.Body % 2 == 0 ? Clips.Crack : Clips.Thud, .16f + .55f * force, 1.3f - .5f * force + .12f * (knock.Body % 5 - 2) / 2);
            case "loaded": return new(Clips.Load, Volume: .4f, Group: AudioGroup.UI, Pitch: item.Reason == "powder" ? .85f : 1);
            case "rejected": return new(Clips.Load, Volume: .3f, Group: AudioGroup.UI, Pitch: .6f);
            case "won": return new(Clips.Won, Volume: .5f, Group: AudioGroup.UI, Pitch: item.Reason == "gold" ? 1.12f : 1);
            case "cleared": return new(Clips.Blast, Volume: .45f, Group: AudioGroup.UI, Pitch: .6f);
            case "lost": return new(item.Reason == "blue-fell" && _level.Bridge ? Clips.Bell : Clips.Lost, Volume: .5f, Group: AudioGroup.UI);
            case "retried" or "entered": return new(Clips.Load, Volume: .3f, Group: AudioGroup.UI, Pitch: 1.2f);
            default: return null;
        }
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "fired" => new(.8f, .5f, 180),
        "exploded" => new(1, .7f, 320),
        "struck" => new(.3f, .5f, 90),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        loops.Add("wind", new(Clips.Wind, Volume: .2f + .05f * Sin(Tick * .011f), Group: AudioGroup.Ambience, Pitch: 1 + .06f * Sin(Tick * .007f)));
        loops.Add("stream", new(Clips.Stream, new(-4, 0, 6), .3f, ReferenceDistance: 12, MaxDistance: 90, Group: AudioGroup.Ambience));
        if (_rumble > .02f) loops.Add("collapse", new(Clips.Rumble, new(0, 3, 0), Min(.8f, _rumble), ReferenceDistance: 18, MaxDistance: 160));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        public static readonly SoundClip
            Cannon = Make(1.9f, 3, (t, noise) => 1.1f * Sin(Tau * (46 * t + 26 * (1 - Exp(-t * 16)) / 16)) * Exp(-t * 5) + .9f * noise.Low(900 * Exp(-t * 7) + 140) * Exp(-t * 3.6f) + .5f * noise.High() * Exp(-t * 60)),
            Blast = Make(2.6f, 4, (t, noise) => .95f * Sin(Tau * (34 * t + 40 * (1 - Exp(-t * 12)) / 12)) * Exp(-t * 3.4f) + 1.25f * noise.Low(1500 * Exp(-t * 4.5f) + 110) * Exp(-t * 2.3f) + .6f * noise.High() * Exp(-t * 34)),
            Crack = Make(.5f, 5, (t, noise) => .8f * noise.Low(2600 * Exp(-t * 22) + 260) * Exp(-t * 15) + Modes(t, 24, 410, 655, 1130, 1710) * .34f + .4f * noise.High() * Exp(-t * 130)),
            Thud = Make(.55f, 6, (t, noise) => 1.1f * noise.Low(620 * Exp(-t * 14) + 150) * Exp(-t * 11) + .5f * Sin(Tau * 88 * t) * Exp(-t * 17) + Modes(t, 30, 260, 540, 905) * .16f),
            Load = Make(.3f, 7, (t, noise) => Modes(t, 38, 620, 1490, 2350) * .3f + (t > .11f ? Modes(t - .11f, 30, 410, 1010, 1790) * .5f : 0) + .3f * noise.High() * Exp(-t * 90)),
            Bell = Make(4.5f, 8, (t, noise) => .3f * (Partial(t, 172, 1) + .75f * Partial(t, 344, 1.4f) + .6f * Partial(t, 411, 1.8f) + .4f * Partial(t, 516, 2.4f) + .45f * Partial(t, 688, 2.8f) + .25f * Partial(t, 1032, 4.2f)) + .15f * noise.High() * Exp(-t * 70)),
            Won = Make(2.6f, 9, (t, _) => Chord(t, .15f, 1.7f, 293.7f, 370, 440, 587.3f)),
            Lost = Make(2.2f, 10, (t, _) => Chord(t, .24f, 1.9f, 220, 207.7f, 174.6f)),
            Wind = Loop(6, 11, (t, noise) => .5f * noise.Low(300 + 130 * Sin(Tau * t / 6)) * (1 + .35f * Sin(Tau * t / 3))),
            Stream = Loop(4, 12, (t, noise) => .16f * noise.High() + .3f * noise.Low(900 + 300 * Sin(Tau * t * .5f))),
            Rumble = Loop(3, 13, (t, noise) => 1.3f * noise.Low(130 + 40 * Sin(Tau * t / 1.5f)));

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
