using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>Every sound is made in code at startup. Thunder and blasts arrive as late as their distance asks.</summary>
public sealed partial class ProjectGame
{
    // Where the latest sound came from, for the events of this tick.
    private Vector3 _heardAt;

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
        switch (item.Kind)
        {
            case "thunder": return new(Clips.Crash, _heardAt, 1, ReferenceDistance: 60, MaxDistance: 900) { Priority = 10 };
            case "blast": return new(Clips.Blast, _heardAt, 1, ReferenceDistance: 40, MaxDistance: 600, Pitch: item.ObjectId == "store-1" ? .9f : 1) { Priority = 9 };
            case "far-thunder":
                foreach (var e in _weather)
                    if (e.Kind == Mantis.Rendering.WeatherEventKind.Thunder && item.ObjectId == $"strike-{e.Strike}")
                        return new(Clips.Roll, _camera.Eye + e.Direction * 40, .35f + .6f * e.Strength, ReferenceDistance: 40, MaxDistance: 400, Pitch: .8f + .3f * e.Strength) { Priority = 5 };
                return null;
            case "slammed": return new(Clips.Wash, _world[_boat].Position + new Vector3(4, 0, 0), .55f, ReferenceDistance: 12, MaxDistance: 120, Pitch: .9f + .2f * Harbour.Chance(_clock, 3)) { Priority = 3 };
            case "splashed":
                for (int i = _marks.Count - 1; i >= 0 && _marks[i].Clock == _clock; i--)
                    if (_marks[i].Kind == MarkKind.Splash)
                        return new(Clips.Wash, _marks[i].Position, .4f + .3f * Min(_marks[i].Size, 1), ReferenceDistance: 14, MaxDistance: 160, Pitch: 1.25f - .3f * Min(_marks[i].Size, 1)) { Priority = 1 };
                return null;
            case "knocked": return new(Clips.Knock, _world[_boat].Position, .9f, ReferenceDistance: 12, MaxDistance: 100) { Priority = 6 };
            case "cracked": return new(Clips.Knock, _heardAt, 1, ReferenceDistance: 25, MaxDistance: 250, Pitch: .6f) { Priority = 7 };
            case "quenched": return new(Clips.Hiss, Harbour.Stores[1], .4f, ReferenceDistance: 25, MaxDistance: 160);
            case "home": return new(Clips.Horn, _world[_boat].Position, .8f, ReferenceDistance: 14, MaxDistance: 200) { Priority = 8 };
            default: return null;
        }
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "thunder" => new(.6f, .8f, 260),
        "blast" => new(1, .7f, 420),
        "knocked" => new(.7f, .3f, 120),
        "slammed" => new(.2f, .1f, 90),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        var air = Sky.Conditions(_clock, _camera.Eye);
        float gale = Math.Clamp(air.Wind.Length() / 16, 0, 1.2f);
        loops.Add("wind", new(Clips.Wind, Volume: .22f + .3f * gale, Group: AudioGroup.Ambience, Pitch: .75f + .35f * gale));
        loops.Add("sea", new(Clips.Sea, Volume: .42f, Group: AudioGroup.Ambience));
        loops.Add("rain", new(Clips.Rain, Volume: .3f * air.Rain, Group: AudioGroup.Ambience));
        // The engine works harder up a wave.
        float load = Math.Clamp(Frame(_world[_boat].Orientation).Bow.Y, -.3f, .3f);
        loops.Add("engine", new(Clips.Engine, _world[_boat].Position, .5f, ReferenceDistance: 9, MaxDistance: 90, Pitch: .7f + .4f * Abs(_throttle) - .35f * load));
        if (_blasts > 0) loops.Add("fire", new(Clips.Fire, Harbour.Stores[_blasts - 1], .8f, ReferenceDistance: 14, MaxDistance: 130, Group: AudioGroup.Ambience));
        float groan = 0;
        for (int i = 0; i < _marks.Count; i++)
            if (_marks[i].Kind == MarkKind.Blast) groan = Max(groan, 1 - (_clock - _marks[i].Clock) / 260f);
        if (groan > .02f) loops.Add("collapse", new(Clips.Groan, Harbour.Stores[Math.Max(_blasts - 1, 0)], Min(.9f, groan * 1.4f), ReferenceDistance: 20, MaxDistance: 180));
        for (int i = 0; i < 2; i++) loops.Add(i == 0 ? "bell west" : "bell east", new(Clips.Bell, _world[_buoys[i == 0 ? 1 : 3]].Position, .5f, ReferenceDistance: 7, MaxDistance: 70, Pitch: 1 - .06f * i));
    }

    private static class Clips
    {
        private const int Rate = SoundClip.SampleRate;
        public static readonly SoundClip
            Crash = Make(4.5f, 3, (t, n) => 1.5f * n.High() * Exp(-t * 9) + 1.2f * n.Low(2400 * Exp(-t * 5) + 90) * Exp(-t * 1.5f) + .8f * n.High() * Exp(-Abs(t - .16f) * 40) + .7f * Sin(Tau * 41 * t) * Exp(-t * 2.2f)),
            Roll = Make(6, 4, (t, n) => 1.5f * n.Low(120 + 160 * Exp(-t * 1.2f)) * Min(1, t * 3) * Exp(-t * .7f) * (1 + .55f * Sin(Tau * 1.7f * t + 3 * Sin(t * 2.3f)))),
            Blast = Make(3.4f, 5, (t, n) => 1.1f * Sin(Tau * (30 * t + 3.4f * (1 - Exp(-t * 11)))) * Exp(-t * 2.6f) + 1.3f * n.Low(1500 * Exp(-t * 4) + 100) * Exp(-t * 1.8f) + .6f * n.High() * Exp(-t * 30)),
            Wash = Make(1.6f, 6, (t, n) => (1.1f * n.Low(420 + 1500 * Exp(-t * 3)) + .22f * n.High()) * Min(1, t * 22) * Exp(-t * 3)),
            Knock = Make(.8f, 7, (t, n) => 1.1f * n.Low(700 * Exp(-t * 12) + 120) * Exp(-t * 9) + .6f * Sin(Tau * 72 * t) * Exp(-t * 11) + .2f * Sin(Tau * 231 * t) * Exp(-t * 16)),
            Hiss = Make(2.2f, 8, (t, n) => .5f * n.High() * Min(1, t * 8) * Exp(-t * 2)),
            Horn = Make(3.2f, 9, (t, _) => .2f * Min(1, t * 6) * Min(1, (3.2f - t) * 3) * (Saw(110 * t) + .8f * Saw(138.6f * t) + .5f * Saw(165 * t))),
            Wind = Loop(7, 11, (t, n) => .55f * n.Low(330 + 170 * Sin(Tau * t / 7)) * (1 + .4f * Sin(Tau * 2 * t / 7)) + .07f * Sin(Tau * (420 * t + 12 * Sin(Tau * t / 3.5f))) * (.5f + .5f * Sin(Tau * t / 7))),
            Sea = Loop(8, 12, (t, n) => .9f * n.Low(260 + 160 * Sin(Tau * t / 4)) * (.6f + .4f * Sin(Tau * t / 4)) + .06f * n.High() * (.5f + .5f * Sin(Tau * t / 4))),
            Rain = Loop(3, 13, (_, n) => .3f * n.High() + .1f * n.Low(3000)),
            Engine = Loop(2, 14, (t, n) =>
            {
                float beat = t * 11 % 1;
                return .8f * Sin(Tau * 55 * t) * Exp(-beat * 5) + .3f * Sin(Tau * 110 * t) * Exp(-beat * 9) + .35f * n.Low(500) * Exp(-beat * 12);
            }),
            Fire = Loop(4, 15, (_, n) => .7f * n.Low(420) + (n.Pop() ? .8f : 0) * n.High()),
            Groan = Loop(3, 16, (t, n) => 1.2f * n.Low(150) + .22f * Saw(61 * t + .6f * Sin(Tau * t / 1.5f)) * (.5f + .5f * Sin(Tau * t))),
            Bell = Loop(4, 17, (t, _) => Ring(t) + .6f * Ring(t - 1.7f));

        private static float Saw(float turns) => 2 * (turns - Floor(turns)) - 1;
        private static float Ring(float t) => t < 0 ? 0 : .3f * (Sin(Tau * 523 * t) + .6f * Sin(Tau * 1244 * t) * Exp(-t * 3) + .4f * Sin(Tau * 1871 * t) * Exp(-t * 6)) * Exp(-t * 2.6f) * Min(1, t * 400);

        private sealed class Noise(int seed)
        {
            private readonly Random _random = new(seed);
            private float _a, _b, _white;
            private int _pop;
            public void Next()
            {
                _white = 2 * _random.NextSingle() - 1;
                if (--_pop < -200 && _random.NextSingle() < .0006f) _pop = 60;
            }
            public bool Pop() => _pop > 0;
            public float High() => .5f * _white;
            /// <summary>Two one-pole filters, louder as they narrow so the level stays useful.</summary>
            public float Low(float hz)
            {
                float k = 1 - Exp(-Tau * hz / Rate);
                _a += k * (_white - _a);
                _b += k * (_a - _b);
                return _b * Min(9, .75f / Sqrt(k));
            }
        }

        private static SoundClip Make(float seconds, int seed, Func<float, Noise, float> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            var noise = new Noise(seed);
            for (int i = 0; i < samples.Length; i++)
            {
                noise.Next();
                samples[i] = Tanh(wave(i / (float)Rate, noise)) * .9f * Min(1, Min(i / 40f, (samples.Length - i) / 2400f));
            }
            return new(samples);
        }

        private static SoundClip Loop(float seconds, int seed, Func<float, Noise, float> wave)
        {
            int length = (int)(seconds * Rate), blend = length / 6;
            var raw = new float[length + blend];
            var noise = new Noise(seed);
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
