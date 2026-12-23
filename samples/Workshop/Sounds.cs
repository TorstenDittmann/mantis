using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    private static readonly Vector3 Birds = new(-1.5f, 3.2f, -8);

    /// <summary>
    /// Boards that are gone reflect nothing. An open wall takes most of the echo out of the room, and it comes back
    /// when the wall does.
    /// </summary>
    private void Listen()
    {
        var here = _acoustics.Update(Eye);
        float open = Openness, share = Math.Clamp((here.Wet - _acoustics.Outdoors.Wet) / .23f, 0, 1);
        _acoustics.Reverb.Wet = here.Wet * (1 - .62f * open * share);
        _acoustics.Reverb.RoomSize = here.RoomSize * (1 - .35f * open * share);
    }

    public override AudioListener Listener
    {
        get
        {
            var pose = _camera.Pose;
            return new(pose.Eye, Vector3.Normalize(Vector3.Cross(Vector3.Normalize(pose.Target - pose.Eye), Vector3.UnitY)));
        }
    }

    private SpatialSound At(SoundClip clip, Vector3 at, float volume, float reference = 1.2f, float range = 25, float pitch = 1, AudioGroup group = AudioGroup.Effects) =>
        _acoustics.Place(new(clip, at, volume, ReferenceDistance: reference, MaxDistance: range, Pitch: pitch, Group: group), _camera.Pose.Eye);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        Thing? thing = null;
        foreach (var one in _things)
            if (one.Name == item.ObjectId) thing = one;
        var at = thing?.Now.At ?? Eye;
        // Each tool rings at a pitch of its own.
        float own = thing == null ? 1 : .85f + .06f * (Array.IndexOf(_things, thing) * 7 % 6);
        bool wood = thing == null || thing.Board >= 0 || thing.Name is "stool" or "ukulele" or "plane" or "bucket";
        float odd = (int)(_step / .68f) % 2 == 0 ? 1 : .93f;
        return item.Kind switch
        {
            "step" => item.Reason == "floor" ? At(Sounds.Plank, _motor.Feet, .5f, pitch: odd) : At(Sounds.Grass, _motor.Feet, .4f, pitch: odd),
            "knock" => At(thing is { Name: "ukulele" } ? Sounds.Strings : wood ? Sounds.Wood : Sounds.Metal, at, item.Reason == "hard" ? .75f : .35f, pitch: thing?.Board >= 0 ? .62f : own),
            "loosened" or "struck" or "fell" => At(wood ? Sounds.Blow : Sounds.Metal, at, .9f, 1.6f, pitch: own),
            "nailed" => At(Sounds.Blow, at, .7f, 1.6f, pitch: 1.2f),
            "home" => At(Sounds.Metal, at, .22f, pitch: own * 1.2f),
            "taken" => At(Sounds.Metal, at, .16f, pitch: own),
            "rejected" or "shoved" => At(Sounds.Wood, at, .4f, pitch: .7f),
            "swung" => At(Sounds.Metal, _lampNow.At, .3f, pitch: .7f),
            "switched" => At(Sounds.Click, _lampNow.At, .5f),
            "creak" => At(Sounds.Creak, Room.Hook, .22f + .3f * Wide),
            "wound" => At(Sounds.Ratchet, Room.MusicBox, .4f),
            "left" => At(Sounds.Latch, Room.Door, .8f),
            _ => null
        };
    }

    public override void Loops(AudioLoops loops)
    {
        // The yard is heard through the boards as a murmur and comes in through the gap.
        loops.Add("birds", At(Sounds.Birds, Birds, .5f, 4, 45, group: AudioGroup.Ambience));
        loops.Add("leaves", At(Sounds.Leaves, new(2.5f, 2.5f, -6.5f), .35f, 4, 45, group: AudioGroup.Ambience));
        if (_glow > .5f) loops.Add("lamp", At(Sounds.Hum, _lampNow.At, .05f, .5f, 6, group: AudioGroup.Ambience));
        if (_music > 0)
            loops.Add("music", At(Sounds.Melody, Room.MusicBox + new Vector3(0, .1f, 0), .55f, 1.4f, 30) with { StartOffset = (Tick - _music) / 60f });
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "loosened" or "fell" or "struck" => new(.5f, .5f, 90), "taken" => new(.1f, .2f, 40), _ => null
    };
}

/// <summary>Every sound of the workshop, synthesized from seeded noise and sine waves, so nothing needs a recording.</summary>
internal static class Sounds
{
    public const int MelodySeconds = 16;
    private const int Rate = SoundClip.SampleRate;

    public static readonly SoundClip Plank = Hit(41, 380, .07f, (88, .3f, .05f), (146, .12f, .04f)), Grass = Hit(42, 2600, .09f);
    public static readonly SoundClip Wood = Hit(43, 1500, .02f, (310, .4f, .035f), (742, .22f, .02f), (1180, .1f, .012f));
    public static readonly SoundClip Blow = Hit(44, 2400, .03f, (118, .6f, .09f), (236, .35f, .05f), (590, .2f, .03f), (2900, .12f, .04f));
    public static readonly SoundClip Metal = Hit(45, 5000, .006f, (1720, .22f, .16f), (2870, .16f, .11f), (4310, .1f, .07f), (6120, .06f, .04f));
    public static readonly SoundClip Click = Hit(46, 4000, .008f, (1400, .2f, .01f)), Latch = Hit(47, 1800, .05f, (210, .4f, .08f), (900, .2f, .03f));
    public static readonly SoundClip Strings = Hit(48, 700, .02f, (392, .22f, .7f), (262, .22f, .8f), (330, .2f, .75f), (440, .18f, .65f));
    public static readonly SoundClip Creak = Rub(.42f, 49), Ratchet = Wind();
    public static readonly SoundClip Hum = Fill(1, t => .12f * Sin(Tau * 100 * t) + .06f * Sin(Tau * 200 * t) + .03f * Sin(Tau * 300 * t));
    public static readonly SoundClip Leaves = Noise(8, 50), Birds = Song(), Melody = MusicBox();

    private static SoundClip Fill(float seconds, Func<float, float> voice)
    {
        var samples = new float[(int)(seconds * Rate)];
        for (int i = 0; i < samples.Length; i++) samples[i] = Math.Clamp(voice(i / (float)Rate), -1, 1);
        return new(samples);
    }

    /// <summary>A short burst of noise and the modes of what was hit: pitch, loudness and how long each rings.</summary>
    private static SoundClip Hit(int seed, float hz, float length, params (float Hz, float Loud, float Ring)[] modes)
    {
        var random = new Random(seed);
        float low = 0, longest = length * 6;
        foreach (var mode in modes) longest = MathF.Max(longest, mode.Ring * 6);
        return Fill(MathF.Min(longest, 3), t =>
        {
            low += (random.NextSingle() * 2 - 1 - low) * (1 - Exp(-Tau * hz / Rate));
            float sum = .7f * low * Exp(-t / length);
            foreach (var (pitch, loud, ring) in modes) sum += loud * Sin(Tau * pitch * t) * Exp(-t / ring);
            return sum * MathF.Min(1, t * 1200);
        });
    }

    private static SoundClip Rub(float seconds, int seed)
    {
        var random = new Random(seed);
        float phase = 0, next = 0, ring = 0;
        // Stick and slip: a train of small jumps, each ringing the hook.
        return Fill(seconds, t =>
        {
            phase += 1f / Rate;
            if (phase >= next)
            {
                (phase, next, ring) = (0, 1 / (70 + 60 * Sin(PI * t / seconds)) * (.8f + .4f * random.NextSingle()), 1);
            }
            ring *= Exp(-1f / Rate / .004f);
            return .5f * ring * Sin(Tau * 830 * phase) * Sin(PI * t / seconds);
        });
    }

    private static SoundClip Wind() => Fill(.8f, t =>
    {
        float tooth = t % .062f;
        return (.35f * Sin(Tau * 2300 * tooth) + .2f * Sin(Tau * 3700 * tooth)) * Exp(-tooth / .004f) * MathF.Min(1, (.8f - t) * 8);
    });

    private static SoundClip Noise(int seconds, int seed)
    {
        int length = seconds * Rate, fade = Rate / 2;
        var random = new Random(seed);
        var raw = new float[length + fade];
        float a = 0, b = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            float t = i / (float)Rate, noise = random.NextSingle() * 2 - 1;
            a += (noise - a) * (1 - Exp(-Tau * 2800 / Rate));
            b += (a - b) * (1 - Exp(-Tau * 500 / Rate));
            raw[i] = (a - b) * (.3f + .2f * Sin(Tau * t / seconds) + .08f * Sin(Tau * 3 * t / seconds));
        }
        // The end overlaps the start, so the loop has no seam.
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            raw[i] = raw[i] * Sin(t * PI / 2) + raw[length + i] * Cos(t * PI / 2);
        }
        return new(raw.AsSpan(0, length));
    }

    private static SoundClip Song()
    {
        const int seconds = 14;
        var random = new Random(51);
        var samples = new float[seconds * Rate];
        for (int call = 0; call < 13; call++)
        {
            float at = random.NextSingle() * (seconds - 2), pitch = 2600 + 2200 * random.NextSingle(), loud = .06f + .2f * random.NextSingle();
            int notes = 2 + random.Next(6), kind = random.Next(3);
            for (int n = 0; n < notes; n++)
            {
                float length = .05f + .07f * random.NextSingle(), bend = (random.NextSingle() - .4f) * 1600, phase = 0;
                int first = (int)((at + n * (.11f + .05f * kind)) * Rate), count = (int)(length * Rate);
                for (int i = 0; i < count && first + i < samples.Length; i++)
                {
                    float t = i / (float)count;
                    phase += (pitch + bend * t + (kind == 2 ? 500 * Sin(Tau * t * 3) : 0)) / Rate;
                    samples[first + i] += loud * Sin(Tau * phase) * Sin(PI * t) * Sin(PI * t);
                }
                pitch *= kind == 0 ? .94f : 1.02f;
            }
        }
        return new(samples);
    }

    /// <summary>A little waltz of our own on steel teeth. It ends on the note it starts from, so it can go round.</summary>
    private static SoundClip MusicBox()
    {
        // Semitones above C5 on a grid of eighths, 48 beats in 16 seconds. A dash rests.
        const string tune = "7-4-0-4-7-12-11-9-7---9-5-2-5-9-14-12-11-9---11-7-4-7-11-16-14-12-11---12-9-5-7-4-2-0-----";
        const string bass = "-12,-5,-5,-8,-5,-5,-7,0,0,-10,-3,-3,-5,2,2,-1,2,2,-7,0,0,-12,-5,-12";
        var samples = new float[MelodySeconds * Rate];
        void Pluck(float at, int semitone, float loud)
        {
            float hz = 523.25f * Pow(2, semitone / 12f);
            int first = (int)(at * Rate), count = (int)(2.2f * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                // A clamped tooth: the second mode lies more than six times above the first.
                samples[(first + i) % samples.Length] += loud * (Sin(Tau * hz * t) * Exp(-t / .6f) + .22f * Sin(Tau * hz * 6.27f * t) * Exp(-t / .06f) + .12f * Sin(Tau * hz * 2 * t) * Exp(-t / .25f)) * MathF.Min(1, t * 2500);
            }
        }
        var notes = tune.Split('-');
        float step = MelodySeconds / 48f;
        for (int i = 0; i < notes.Length && i < 48; i++)
            if (notes[i] != "") Pluck(i * step, int.Parse(notes[i]), .26f);
        var low = bass.Split(',');
        for (int i = 0; i < low.Length; i++) Pluck(i * step * 2, int.Parse(low[i]), .15f);
        return new(samples);
    }
}
