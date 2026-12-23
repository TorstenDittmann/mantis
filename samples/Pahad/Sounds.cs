using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>A flute, a drum, bells and the hill itself, all synthesized once when the game starts.</summary>
public sealed partial class ProjectGame
{
    public override AudioListener Listener
    {
        get
        {
            if (_raid?.Pose(1) is { } eyes) return new(eyes.Eye, Vector3.Normalize(Vector3.Cross(eyes.Target - eyes.Eye, Vector3.UnitY)));
            var pose = Pose(_look, Tick);
            var ahead = pose.Target - pose.Eye;
            // The ear is between the camera and the village, so near things sound near.
            return new(Vector3.Lerp(pose.Eye, pose.Target, .55f), Vector3.Normalize(new(-ahead.Z, 0, ahead.X)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        SpatialSound Quiet(SoundClip clip, float volume, float pitch = 1) => new(clip, Volume: volume, Group: AudioGroup.UI, Pitch: pitch);
        if (_raid is { } raid && raid.Heard.TryGetValue(item.ObjectId, out var there))
        {
            float vary = .92f + .16f * (Tick * 7919 % 97 / 97f);
            SpatialSound From(SoundClip clip, float volume, float near = 9, float pitch = 1) => new(clip, there, volume, ReferenceDistance: near, MaxDistance: 140, Pitch: pitch * vary);
            switch (item.Kind)
            {
                case "launch": return Quiet(Clips.Launch, .55f, vary) with { Group = AudioGroup.Effects };
                case "crack": return Quiet(Clips.Crack, .34f, vary) with { Group = AudioGroup.Effects };
                case "blast": return From(Clips.Boom, 1, 16) with { Priority = 5 };
                case "skyburst": return From(Clips.Boom, .7f, 16, 1.5f);
                case "collapse": return From(Clips.Crumble, .95f, 13) with { Priority = 4 };
                case "thud": return From(Clips.Stone, .5f, 6, .7f);
                case "yelp": return From(Clips.Yelp, .5f, 8, .85f + .45f * (Tick * 31 % 17 / 17f));
                case "step": return Quiet(Clips.Step, .16f, vary) with { Group = AudioGroup.Effects };
                case "wade": return Quiet(Clips.Splash, .12f, 1.5f * vary) with { Group = AudioGroup.Effects };
            }
        }
        switch (item.Kind)
        {
            case "dream": return Quiet(Clips.Bowl, .7f, .5f);
            case "woke": return Quiet(Clips.Bowl, .6f, 1.5f);
            case "picked": return Quiet(Clips.Tock, .35f, 1.15f);
            case "dropped" or "hour": return Quiet(Clips.Tock, .3f, .85f);
            case "turned": return Quiet(Clips.Tock, .3f, 1.4f);
            case "undone": return Quiet(Clips.Tock, .4f, .65f);
            case "rejected": return Quiet(Clips.Tock, .4f, .5f);
            case "begun" or "free": return Quiet(Clips.Bowl, .5f);
            case "gift" or "settled": return Quiet(Clips.Bowl, .55f, 1.26f);
            case "land": return Quiet(Clips.Bowl, .75f, .84f);
            case "feast": return Quiet(Clips.Bowl, .8f, .67f);
            case "built" when _pieces.Count > 0:
                var last = _pieces[^1];
                var at = Hill.On(last.At, 1);
                var clip = last.Kind switch { Kind.Pagoda or Kind.Stupa => Clips.Bells, Kind.Tree or Kind.Field => Clips.Rustle, _ => Clips.Stone };
                // Better places ring higher.
                return new(clip, at, .8f, ReferenceDistance: 14, MaxDistance: 120, Pitch: .94f + .03f * last.Marigolds) { Priority = 3 };
            case "flooded": return new(Clips.Splash, Hill.On(_pieces[^1].At), .5f, ReferenceDistance: 14, MaxDistance: 120);
            default: return null;
        }
    }

    public override void Loops(AudioLoops loops)
    {
        bool feast = _raid == null && _phase == Phase.Feast && Since > 330;
        loops.Add("wind", new(Clips.Wind, Volume: .1f + .03f * Sin(Tick * .011f), Group: AudioGroup.Ambience));
        loops.Add("stream", new(Clips.Brook, Hill.On(new(Hill.StreamX(2), 2)), .32f, ReferenceDistance: 9, MaxDistance: 90, Group: AudioGroup.Ambience));
        loops.Add("fall", new(Clips.Brook, Hill.On(new(Hill.StreamX(-47), -47)), .6f, ReferenceDistance: 14, MaxDistance: 130, Group: AudioGroup.Ambience, Pitch: .62f));
        if (_hour is > 6 and < 17.6f) loops.Add("birds", new(Clips.Birds, Hill.On(Hill.Heart, 7), .3f, ReferenceDistance: 16, MaxDistance: 100, Group: AudioGroup.Ambience));
        else loops.Add("crickets", new(Clips.Crickets, Volume: .1f, Group: AudioGroup.Ambience));
        if (_raid != null) loops.Add("dance", new(Clips.Dance, Volume: _raid.Paused ? .12f : .34f, Group: AudioGroup.Music));
        else if (feast) loops.Add("dance", new(Clips.Dance, Volume: .5f * Min(1, (Since - MarchStart) / 90f), Group: AudioGroup.Music));
        else loops.Add("flute", new(Clips.Flute, Volume: .3f * (_phase == Phase.Feast ? Max(0, 1 - Since / 250f) : 1), Group: AudioGroup.Music));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        // A pentatonic scale from D, as the hill songs like it.
        private static float Note(int step) => 293.66f * Pow(2, (Floor(step / 5f) * 12 + (((step % 5) + 5) % 5) switch { 0 => 0, 1 => 2, 2 => 4, 3 => 7, _ => 9 }) / 12);

        public static readonly SoundClip
            Tock = Make(.16f, 3, (t, noise) => Modes(t, 42, 740, 1510, 2620) * .55f + .2f * noise.High() * Exp(-t * 160)),
            Stone = Make(.7f, 4, (t, noise) => .9f * noise.Low(700 * Exp(-t * 14) + 160) * Exp(-t * 10) + Sin(Tau * 96 * t) * .6f * Exp(-t * 15) + (t > .12f ? Modes(t - .12f, 34, 520, 1130, 1870) * .3f : 0) + (t > .21f ? Modes(t - .21f, 38, 610, 1290, 2050) * .24f : 0) + .5f * Bell(t, 587.3f)),
            Rustle = Make(.9f, 5, (t, noise) => .5f * noise.High() * Exp(-t * 6) * (.5f + .5f * Sin(t * 60)) + .5f * noise.Low(500) * Exp(-t * 12) + .5f * Bell(t, 659.3f)),
            Bells = Make(3.4f, 6, (t, _) => .6f * Bell(t, 440) + (t > .22f ? .5f * Bell(t - .22f, 659.3f) : 0) + (t > .46f ? .45f * Bell(t - .46f, 880) : 0)),
            Bowl = Make(5, 7, (t, _) => Min(1, t * 30) * .34f * (Sin(Tau * 220 * t) * Exp(-t * .7f) + .6f * Sin(Tau * 221.3f * t) * Exp(-t * .7f) + .5f * Sin(Tau * 603 * t) * Exp(-t * 1.3f) + .24f * Sin(Tau * 1167 * t) * Exp(-t * 2.4f))),
            Splash = Make(1.4f, 8, (t, noise) => noise.Low(1500 + 700 * Sin(t * 21)) * Min(1, t * 8) * Exp(-t * 2.6f) * .8f),
            Wind = Loop(7, 11, (t, noise) => .5f * noise.Low(260 + 110 * Sin(Tau * t / 7)) * (1 + .4f * Sin(Tau * t / 3.5f))),
            Brook = Loop(5, 12, (t, noise) => .12f * noise.High() + .34f * noise.Low(1000 + 360 * Sin(Tau * t * .6f) + 200 * Sin(Tau * t * 2.2f))),
            Crickets = Loop(3, 13, (t, _) => .35f * Sin(Tau * 4150 * t) * Pow(Max(0, Sin(Tau * 17 * t)), 2) * (Sin(Tau * t / 1.5f) > .1f ? 1 : 0)),
            Launch = Make(.7f, 31, (t, noise) => .8f * noise.Low(900 + 5200 * t) * Exp(-t * 5) * Min(1, t * 90) + .8f * Sin(Tau * (150 * t - 90 * t * t)) * Exp(-t * 17)),
            Crack = Make(.22f, 32, (t, noise) => 1.3f * noise.High() * Exp(-t * 60) + .9f * noise.Low(1900) * Exp(-t * 32) + .5f * Sin(Tau * 210 * t) * Exp(-t * 38)),
            Boom = Make(2.6f, 33, (t, noise) => 1.5f * Sin(Tau * (34 * t + 60 * (1 - Exp(-t * 17)) / 17)) * Exp(-t * 3.1f) + 1.7f * noise.Low(2600 * Exp(-t * 7) + 90) * Exp(-t * 3.4f) + .8f * noise.High() * Exp(-t * 45) + .35f * noise.Low(160) * Exp(-t * 1.4f)),
            Crumble = Make(2.8f, 34, (t, noise) => noise.Low(420 + 900 * Exp(-t * 2)) * Min(1, t * 6) * Exp(-t * 1.5f) * (.55f + .75f * Pow(Abs(Sin(t * 23 + 3 * Sin(t * 7))), 5)) + .5f * Sin(Tau * 47 * t) * Exp(-t * 2.4f)),
            Yelp = Make(.42f, 35, (t, noise) =>
            {
                // A voice: a buzz that rises and falls, through an open mouth.
                float phase = Tau * (430 * t + 520 * t * t - 900 * t * t * t), buzz = 0;
                for (int k = 1; k < 12; k++) buzz += Sin(phase * k) / k * (Exp(-Pow((430 * k - 950) / 420, 2)) + .5f * Exp(-Pow((430 * k - 2500) / 600, 2)) + .12f);
                return (buzz * 1.1f + .05f * noise.High()) * Min(1, t * 40) * Min(1, (.42f - t) * 9);
            }),
            Step = Make(.16f, 36, (t, noise) => noise.Low(900) * Exp(-t * 42) + .3f * noise.High() * Exp(-t * 90)),
            Birds = Chirps(),
            Flute = Song(),
            Dance = Drums();

        private static float Bell(float t, float hz) => t < 0 ? 0 : Min(1, t * 200) * .34f * (Sin(Tau * hz * t) * Exp(-t * 3) + .5f * Sin(Tau * hz * 2.76f * t) * Exp(-t * 6) + .25f * Sin(Tau * hz * 5.4f * t) * Exp(-t * 11));
        private static float Modes(float t, float decay, params ReadOnlySpan<float> hz)
        {
            float sum = 0;
            for (int i = 0; i < hz.Length; i++) sum += Sin(Tau * hz[i] * t) * Exp(-t * decay * (1 + .4f * i));
            return sum;
        }

        // One breath: a soft start, a slow vibrato and air around the tone.
        private static void Blow(float[] into, float start, float length, float hz, float loud, Hiss noise, float from = 0)
        {
            int first = (int)(start * Rate), count = (int)((length + .25f) * Rate);
            float phase = 0;
            if (from == 0) from = hz;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate, shape = Min(1, t / .09f) * (t > length ? Exp(-(t - length) * 16) : 1) * (1 - .25f * t / length);
                float bend = hz + (from - hz) * Exp(-t * 14), wobble = 1 + .006f * Sin(Tau * 5.1f * t) * Min(1, t * 1.6f);
                phase += Tau * bend * wobble / Rate;
                noise.Next();
                into[(first + i) % into.Length] += loud * shape * (Sin(phase) + .28f * Sin(2 * phase) + .12f * Sin(3 * phase) + .16f * noise.Low(hz * 2.2f) * (1 + 2 * Exp(-t * 20)));
            }
        }

        private static void Pluck(float[] into, float start, float hz, float loud)
        {
            // A string that a hammer or finger sets off, by feedback through a short delay.
            int first = (int)(start * Rate), period = (int)(Rate / hz), count = (int)(2.4f * Rate);
            var random = new Random((int)(start * 100) + (int)hz);
            var line = new float[period];
            for (int i = 0; i < period; i++) line[i] = random.NextSingle() * 2 - 1;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < period; i++) line[i] = (line[i] + line[(i + 1) % period]) / 2;
            for (int i = 0; i < count; i++)
            {
                float v = line[i % period];
                line[i % period] = .4975f * (v + line[(i + 1) % period]);
                into[(first + i) % into.Length] += loud * v;
            }
        }

        private static void Madal(float[] into, float start, bool low, float loud, Hiss noise)
        {
            int first = (int)(start * Rate), count = (int)(.5f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                noise.Next();
                into[(first + i) % into.Length] += loud * (low ? Sin(Tau * (82 * t + 38 * (1 - Exp(-t * 26)) / 26)) * Exp(-t * 9) + .2f * noise.Low(500) * Exp(-t * 50)
                    : .7f * Sin(Tau * 238 * t) * Exp(-t * 22) + .3f * Sin(Tau * 517 * t) * Exp(-t * 30) + .28f * noise.High() * Exp(-t * 90));
            }
        }

        private static SoundClip Finish(float[] mix, float gain)
        {
            // Two echoes across the valley.
            var wet = new float[mix.Length];
            for (int i = 0; i < mix.Length; i++)
                wet[i] = Tanh(gain * (mix[i] + .24f * mix[(i + mix.Length - (int)(.31f * Rate)) % mix.Length] + .13f * mix[(i + mix.Length - (int)(.67f * Rate)) % mix.Length]));
            return new(wet);
        }

        // The slow song of the day. Steps in the scale and beats, with room to breathe.
        private static SoundClip Song()
        {
            const float beat = .62f;
            var mix = new float[(int)(64 * beat * Rate)];
            var noise = new Hiss(21);
            (float Beat, int Step, float Length)[] tune =
            [
                (0, 3, 1.6f), (2, 4, .8f), (3, 5, 2.4f), (6, 4, .7f), (7, 3, .8f), (8, 2, 1.7f), (10, 1, .8f), (11, 2, 3.2f),
                (16, 3, 1.6f), (18, 5, .8f), (19, 6, 2.3f), (22, 5, .7f), (23, 4, .8f), (24, 3, 1.4f), (26, 2, .7f), (27, 0, 3.4f),
                (36, 5, 1.5f), (38, 6, .8f), (39, 7, 2.2f), (42, 6, .7f), (43, 5, .8f), (44, 4, 1.6f), (46, 5, .8f), (47, 3, 2.8f),
                (52, 2, 1.4f), (54, 3, .7f), (55, 4, 1.6f), (57, 2, .8f), (58, 1, .8f), (59, 0, 3.4f)
            ];
            for (int i = 0; i < tune.Length; i++) Blow(mix, tune[i].Beat * beat, tune[i].Length * beat, Note(tune[i].Step), .2f, noise, i > 0 ? Note(tune[i - 1].Step) : 0);
            int[] roots = [0, 0, 3, 2, 0, 4, 3, 0, 0, 2, 4, 3, 2, 3, 1, 0];
            for (int bar = 0; bar < 16; bar++)
                foreach (var (at, up, loud) in (ReadOnlySpan<(float, int, float)>)[(0, -5, .32f), (1.5f, 0, .17f), (2, 2, .15f), (3, 3, .13f)])
                    Pluck(mix, (bar * 4 + at) * beat, Note(roots[bar] + up), loud);
            return Finish(mix, .8f);
        }

        // The dance in six, for the evening of lights.
        private static SoundClip Drums()
        {
            const float beat = .205f;
            var mix = new float[(int)(96 * beat * Rate)];
            var noise = new Hiss(22);
            for (int bar = 0; bar < 16; bar++)
            {
                float at = bar * 6 * beat;
                foreach (var (hit, low, loud) in (ReadOnlySpan<(float, bool, float)>)[(0, true, .7f), (2, false, .4f), (3, true, .5f), (4, false, .36f), (5, false, .5f)]) Madal(mix, at + hit * beat, low, loud, noise);
                if (bar % 4 == 3) Madal(mix, at + 5.5f * beat, false, .4f, noise);
                int root = (bar / 2 % 4) switch { 0 => 0, 1 => 3, 2 => 4, _ => 2 };
                foreach (var (hit, up) in (ReadOnlySpan<(float, int)>)[(0, -5), (2, 0), (3, 2), (5, 3)]) Pluck(mix, at + hit * beat, Note(root + up), .27f);
                for (int k = 0; k < 2; k++)
                {
                    int first = (int)((at + k * 3 * beat) * Rate);
                    for (int i = 0; i < Rate; i++) mix[(first + i) % mix.Length] += .1f * Bell(i / (float)Rate, 2349);
                }
            }
            (float Beat, int Step, float Length)[] tune =
            [
                (0, 5, 1.8f), (2, 6, .9f), (3, 7, 1.8f), (5, 6, .9f), (6, 5, 1.8f), (8, 4, .9f), (9, 5, 2.7f), (12, 3, 1.8f), (14, 4, .9f), (15, 5, 1.8f), (17, 4, .9f), (18, 3, 1.8f), (20, 2, .9f), (21, 3, 2.7f),
                (24, 5, 1.8f), (26, 6, .9f), (27, 7, 1.8f), (29, 8, .9f), (30, 7, 1.8f), (32, 6, .9f), (33, 5, 2.7f), (36, 4, 1.8f), (38, 3, .9f), (39, 2, 1.8f), (41, 1, .9f), (42, 0, 4.6f)
            ];
            for (int round = 0; round < 2; round++)
                foreach (var (at, step, length) in tune) Blow(mix, (at + round * 48) * beat, length * beat, Note(step), .19f, noise);
            return Finish(mix, .85f);
        }

        private static SoundClip Chirps()
        {
            var mix = new float[9 * Rate];
            var random = new Random(23);
            for (int call = 0; call < 9; call++)
            {
                float start = call + random.NextSingle() * .6f, hz = 2300 + 1500 * random.NextSingle();
                int notes = 2 + random.Next(4);
                for (int n = 0; n < notes; n++)
                {
                    int first = (int)((start + n * .13f) * Rate);
                    float phase = 0, up = random.NextSingle() * 900 - 300;
                    for (int i = 0; i < (int)(.09f * Rate); i++)
                    {
                        float t = i / (.09f * Rate);
                        phase += Tau * (hz + up * t + 160 * Sin(t * 20)) / Rate;
                        mix[(first + i) % mix.Length] += .3f * Sin(phase) * Sin(PI * t);
                    }
                }
            }
            return Finish(mix, .8f);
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
                samples[i] = Tanh(wave(i / (float)Rate, noise)) * Min(1, Min(i / 40f, (samples.Length - i) / 1200f)) * .9f;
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
