using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;
namespace MantisProject;
public sealed partial class ProjectGame
{
    private AudioEnvironment MakeAcoustics()
    {
        var a = new AudioEnvironment(Audio) { Blend = 1.1f, WallOcclusion = .93f };
        var rooms = House.Rooms.Select(r => a.AddRoom(r.Title, r.Min, r.Max, r.Zone switch
        {
            Zone.Hall => new(.86f, .3f, .36f), Zone.Kitchen => new(.55f, .35f, .26f), Zone.Library => new(.4f, .8f, .12f), Zone.Cabinet or Zone.Dining => new(.5f, .5f, .2f), _ => new(.42f, .7f, .14f)
        })).ToArray();
        foreach (var wall in House.Walls)
            foreach (var hole in wall.Holes)
                if (!hole.Window && wall.Low != wall.High)
                {
                    var (low, high) = (wall.Low == Zone.Outside ? wall.High : wall.Low, wall.Low == Zone.Outside || wall.High == Zone.Outside ? Zone.Outside : wall.High);
                    a.AddPortal(hole.Name, wall.Point(hole.At, hole.Bottom + 1.1f), rooms[(int)low], high == Zone.Outside ? null : rooms[(int)high], open: 0);
                }
        return a;
    }
    /// <summary>What becomes audible in this tick.</summary>
    private readonly List<SpatialSound> _heard = [];
    private readonly Takes _takes = new();
    private float _beat, _tense, _hunt, _roam;

    private void Listen()
    {
        if (Tick == 0) foreach (var door in Doors) _acoustics.Portals.First(p => p.Name == door.Name).Open = Math.Clamp(.08f + door.Open * 1.3f, 0, 1);
        _acoustics.Update(Ear);
        Pulse();
        for (int i = 0; i < _heard.Count; i++) Emit(new("sound", i.ToString()));
    }

    public override AudioListener Listener => new(Ear, Sideways);
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "sound" && int.TryParse(item.ObjectId, out int i) && i < _heard.Count ? _heard[i] : null;
    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "perish" => new(1, 1, 600), "struck" or "shot" or "repel" => new(1, .9f, 260), "crash" => new(1, .8f, 350), "seize" => new(.8f, .5f, 140), "kill" => new(.6f, .2f, 220), "bite" => new(.4f, .5f, 90), "land" => new(.15f, .1f, 50), "beat" => new(.25f, 0, 70), "thunder" => new(.3f, .1f, 900), "smash" or "shatter" => new(.2f, .5f, 90), _ => null
    };

    /// <summary>Play the next take of a family, through the rooms and doors between it and the ear.</summary>
    private void Play(string family, Vector3 at, float volume, float near = 1.5f, float range = 30, float pitch = 1, float vary = .05f, int priority = 0)
    {
        if (_takes.Next(family) is not var (clip, chance)) return;
        Play(clip, at, volume, near, range, pitch * (1 + vary * (chance * 2 - 1)), priority);
    }

    private void Play(SoundClip clip, Vector3 at, float volume, float near = 1.5f, float range = 30, float pitch = 1, int priority = 0)
    {
        // A mixer holds 32 events a tick. The last ones of a crowd stay silent.
        if (_heard.Count >= 14) return;
        _heard.Add(_acoustics.Place(new(clip, at, Math.Clamp(volume, 0, 1), near, range, Pitch: Math.Clamp(pitch, .2f, 4)) { Priority = priority, DistanceLowPass = 5000 }, Ear));
    }

    /// <summary>The own body, right at the ear.</summary>
    private void Own(string family, float volume, float pitch = 1, float vary = .05f)
    {
        if (_heard.Count < 14 && _takes.Next(family) is var (clip, chance)) _heard.Add(new(clip, null, Math.Clamp(volume, 0, 1), Pitch: pitch * (1 + vary * (chance * 2 - 1))) { Priority = 4 });
    }

    private void Voice(string kind, string id, Vector3 at, string? why)
    {
        var feet = at + new Vector3(0, .05f, 0);
        switch (kind)
        {
            // ---- The creature, close to the ear
            case "claw": Claws(why, feet, .2f, .85f); break;
            case "gallop": Claws(why, feet, .52f, 1); break;
            case "leap": Own("cloak", .3f, .8f); Play("bones", at, .35f, pitch: 1.1f, priority: 3); break;
            case "land": Play("thud", at, why == "hard" ? .6f : .26f, 3, 40, .85f, priority: 3); Claws("wood", at, .5f, .9f); break;
            case "lunge": Play("lunge", at, .85f, 4, 40, .85f, .05f, 5); Play("shriek", at, .5f, 4, 60, 1.15f, .05f, 5); break;
            case "reach": Own("cloak", .4f, .7f); Play("hiss", at, .5f, 3, 30, .75f, .06f, 5); break;
            case "swipe": Own("swing_light", .5f, .8f); Play("hiss", at, .25f, 2, 20, 1.1f, .08f, 3); break;
            case "seize": Play("flesh", at, .9f, 4, 40, .9f, .05f, 6); Play("tear", at, .5f, 3, 30, .9f, .08f, 5); break;
            case "bite": Play("flesh", at, 1, 3, 30, .8f, .1f, 6); Play("bones", at, .7f, 3, 30, .7f, .1f, 5); break;
            case "kill": Play("bones", at, 1, 3, 30, .55f, .04f, 6); Own("inhale", .5f, .6f); Own("heart", .8f, .7f); break;
            case "lift": Own("cloak", .35f, .75f); Play("bones", at, .2f, pitch: .8f); break;
            case "drop": Play("thud", at, .5f, 3, 30, .75f, priority: 3); break;
            case "hang": Play("strain", at, .5f, 2, 25, .8f, priority: 3); Play("tear", at, .3f, 2, 25, .7f); break;
            case "fling": Own("swing_light", .7f, .6f); Play("sleeper", at, .6f, 3, 40, .9f, priority: 4); break;
            case "sear": Play("ignite", at, .38f, 2, 25, 1.9f, .15f, 4); Play("hiss", at, .3f, 2, 25, 1.35f, .1f, 4); break;
            case "shriek": Play("yelp", at, .55f, 4, 60, 1.05f, .08f, 5); break;
            case "repel": Play("yelp", at, .95f, 5, 60, .85f, .05f, 6); Play("ignite", at, .7f, 3, 40, 1.3f, .05f, 6); break;
            case "struck": Play("thud", at, .9f, 4, 40, .9f, priority: 6); Play("yelp", at, .8f, 4, 50, .8f, .05f, 6); break;
            case "shot": Play("flesh", at, .9f, 4, 40, 1.1f, priority: 6); Play("yelp", at, .95f, 4, 60, .95f, .05f, 6); break;
            case "perish": Play("shriek", at, 1, 6, 90, .6f, .03f, 7); Play("ignite", at, 1, 5, 60, .7f, 0, 7); Own("exhale", .6f, .6f); break;
            case "scratch": Play("tear", at, .4f, 2, 25, .6f, .1f); Play("click", at, .5f, 3, 30, .9f); break;
            case "taken": Own("cloak", .16f, 1.2f); break;
            case "throw": Own("swing_light", .5f, .85f); break;
            case "swallow": Play("flesh", at, .8f, pitch: .7f, priority: 6); Own("heart", 1, .6f); break;
            case "beat": Own("heart", .2f + .75f * _fear, .9f + .12f * _fear, 0); break;
            // ---- The men
            case "mstep": Boots(why, feet, .34f, .92f); break;
            case "mrun": Boots(why, feet, .8f, 1.02f); break;
            case "rummage": Play(_dice.Next(2) == 0 ? "timber" : "dishes", at + new Vector3(0, .8f, 0), .2f, 2, 20, 1.35f, .2f); break;
            case "swing": Play("swing_light", at, .8f, 2, 25, .75f, priority: 4); break;
            case "hit": Play("thud", at, .8f, 3, 40, 1.1f, priority: 4); break;
            case "aims": Play(Synth.Ratchet, at, .7f, 3, 30, 1.6f, 6); break;
            case "cocked": Play(Synth.Latch, at, .6f, 3, 30, 1.4f, 4); break;
            case "bang": Play("boom", at, 1, 8, 90, 1.5f, .03f, 7); Play(Synth.Shot, at, 1, 9, 90, 1, 7); break;
            case "ricochet": Play(Synth.Metal, at, .5f, 4, 40, 2.1f, 4); Play("break", at, .4f, 4, 40, 1.4f, priority: 4); break;
            case "rattle": Play(Synth.Latch, at, .7f, 3, 40, .8f, 4); Play("thud", at, .5f, 3, 40, 1.2f, priority: 4); break;
            case "heart": Own("heart", .9f, .8f, 0); break;
            // ---- Doors
            case "open": Play("creak", at, .3f, 2, 30, 1.1f, .1f); Play(Synth.Latch, at, .4f, pitch: 1.1f); break;
            case "close": Play("creak", at, .22f, 2, 30, 1.25f, .1f); break;
            case "slam": Play("door", at, .75f, 3, 40, .95f, priority: 4); break;
            case "ease": Play("creak", at, .07f, 1, 12, .85f, .1f); break;
            case "latch": Play(Synth.Latch, at, why == "hard" ? .6f : .13f); if (why == "hard") Play("thud", at, .4f, 2, 30, 1.1f); break;
            // ---- Light
            case "lit": Play("ignite", at, .28f, 1, 12, 1.5f); break;
            case "snuffed": Play("exhale", at, .6f, 1, 10, 1.1f); break;
            case "shatter": Play("glass", at, .95f, 3, 45, 1, .1f, 3); Play("dishes", at, .35f, 3, 45, 1.3f); break;
            // ---- Things
            case "smash": Play("dishes", at, .9f, 3, 45, id.StartsWith("bottle", StringComparison.Ordinal) ? 1.35f : 1, .1f, 3); Play("glass", at, .5f, 3, 45, .8f); break;
            case "clang": Play(Synth.Metal, at, why == "soft" ? .28f : .75f, 2.5f, 40, .55f + .13f * (id.Length % 5)); Play("thud", at, why == "soft" ? .1f : .3f, 2, 30, 1.6f); break;
            case "thud": Play("thud", at, why == "hard" ? .45f : .2f, 2, 30, 1.3f); break;
            case "cut": Play("strain", at, .7f, 2, 30); Play("chain", at, 1, 4, 50, .8f); break;
            case "crash":
                Play("boom", at, 1, 8, 90, .75f, priority: 6); Play("dishes", at, 1, 8, 90, .8f, priority: 6); Play("glass", at, 1, 8, 90, .7f, priority: 6);
                Play("break", at, .8f, 8, 90, .8f, priority: 6); Play("chain", at, 1, 8, 90, .7f, priority: 5);
                break;
            case "thunder": Play(Synth.Thunder[_dice.Next(Synth.Thunder.Length)], Ear + Scale(Storm.Light, 9), .95f, 9, 60, .92f + .12f * _dice.NextSingle(), 7); break;
        }
    }

    private void Claws(string? on, Vector3 at, float loud, float pitch)
    {
        Play("bones", at, loud * .8f, 1.5f, 25, 1.35f * pitch, .14f, 2);
        Play(on switch { "carpet" => "step_dirt", "stone" => "step_stone", "wall" or "ceiling" => "tear", _ => "step_wood" }, at, loud * (on is "wall" or "ceiling" ? .3f : .6f), 1.5f, 25, on is "wall" or "ceiling" ? 1.5f * pitch : .8f * pitch, .1f, 2);
    }

    private void Boots(string? on, Vector3 at, float loud, float pitch) => Play(on switch { "carpet" => "step_dirt", "stone" => "step_stone", _ => "step_wood" }, at, loud * (on == "carpet" ? .6f : 1), 2.5f, 32, pitch, .08f, 2);

    /// <summary>One of the men speaks, or the creature with his voice.</summary>
    private void Speech(string id, Vector3 at, int weight)
    {
        // Two parts name a line of the story and three one of a kind, counted from 1 and from 0.
        var parts = id.Split('.');
        int take = int.Parse(parts[^1], System.Globalization.CultureInfo.InvariantCulture) - (parts.Length == 2 ? 1 : 0);
        if (Takes.Get("v_" + string.Join('_', parts[..^1]), take) is { } clip) Play(clip, at, 1, 4, 45, 1, 3 + weight);
    }

    private float _fear;
    /// <summary>A beat of the heart, from 1 and falling, for what glows with it.</summary>
    internal float PulseAt(float blend) { float t = ((Tick - 1 + blend) / 60f * 1.05f) % 1; return MathF.Exp(-t * 7) + .6f * MathF.Exp(-MathF.Abs(t - .28f) * 14); }

    /// <summary>What the music and the own heart know.</summary>
    private void Pulse()
    {
        bool plays = _phase == Phase.Play;
        float near = 0, hunted = 0;
        if (plays)
            foreach (var man in Men)
            {
                if (!man.Free) continue;
                near = MathF.Max(near, Clamp(1 - (Length(man.Feet - You.At) - 2) / 9));
                if (man.Mode == Mode.Hunt) hunted = 1;
            }
        float fear = plays ? MathF.Max(MathF.Max(_beam, 1 - _health), _deed != Deed.None ? .9f : 0) : 0;
        _fear += (fear - _fear) * (fear > _fear ? .06f : .01f);
        _tense += (near - _tense) * .012f;
        _hunt += ((plays && (hunted > 0 || _deed != Deed.None) ? 1 : 0) - _hunt) * (hunted > 0 ? .06f : .010f);
        _roam += ((plays && _runTicks > 300 ? 1 : 0) - _roam) * .006f;
        if (_fear < .12f) { _beat = 0; return; }
        float last = _beat;
        _beat += Dt * (1 + 1.35f * _fear);
        if ((int)_beat != (int)last) { Emit(new("beat", "player")); Voice("beat", "player", Ear, null); }
    }

    private static readonly Vector3 Clock = new(-4.4f, 1.7f, 1.4f);
    private static readonly Vector3[] Panes = [.. House.Walls.SelectMany(w => w.Holes.Where(h => h.Window).Select(h => w.Point(h.At, (h.Bottom + h.Top) / 2)))];

    public override void Loops(AudioLoops loops)
    {
        void Music(string name, float volume) { if (Takes.Get(name) is { } clip) loops.Add(name, new(clip, null, Math.Clamp(volume, 0, 1), Group: AudioGroup.Music)); }
        void Around(string key, SoundClip clip, Vector3 at, float volume, float near, float range) =>
            loops.Add(key, _acoustics.Place(new(clip, at, volume, near, range, AudioGroup.Ambience), Ear));

        bool day = Morning >= 0;
        float share = Math.Clamp((day ? Morning : PhaseTicks) / 90f, 0, 1);
        if (_phase == Phase.Title) Music("music_title", .5f * share);
        if (day) Music("music_dawn", .7f * share);
        if (_phase is Phase.Play or Phase.Dead || _phase == Phase.Dawn && !day)
        {
            Music("music_crypt_a", .16f * _roam * (1 - _hunt));
            Music("music_house_b", .42f * _tense * (1 - .5f * _hunt));
            Music("music_house_c", .75f * _hunt);
        }
        // Rain at the two windows that are closest, and all over the roof.
        float rain = (day ? 1 - share : 1) * (_phase == Phase.Dead ? .4f : 1);
        if (rain > 0)
        {
            var eye = Ear;
            loops.Add("roof", new(Synth.Rain, null, .10f * rain, Group: AudioGroup.Ambience, Pitch: .6f) { LowPass = 900 });
            int first = -1, second = -1;
            for (int i = 0; i < Panes.Length; i++)
            {
                float far = Vector3.DistanceSquared(Panes[i], eye);
                if (first < 0 || far < Vector3.DistanceSquared(Panes[first], eye)) (second, first) = (first, i);
                else if (second < 0 || far < Vector3.DistanceSquared(Panes[second], eye)) second = i;
            }
            foreach (int i in (int[])[first, second]) Around($"rain-{i}", Synth.Rain, Vector3.Lerp(Panes[i], eye, .04f), .42f * rain, 1.6f, 16);
        }
        Around("clock", Synth.Clock, Clock, .34f, 1.5f, 22);
        if (Takes.Get("bed_hall") is { } bed) loops.Add("bed", new(bed, null, .3f * rain, Group: AudioGroup.Ambience));
        if (Lamps.FirstOrDefault(l => l.Plan.Name == "fire") is { Glow: > .05f } fire && Takes.Get("fire") is { } crackle) Around("fire", crackle, fire.Flame, .6f * fire.Glow, 1.5f, 15);
    }
}

/// <summary>What no recording gives: weather, locks and the clock, computed from noise and a few ringing modes.</summary>
internal static class Synth
{
    private const int Rate = SoundClip.SampleRate;
    public static readonly SoundClip Latch = Hit(47, 1800, .03f, (190, .4f, .05f), (870, .25f, .025f), (2350, .12f, .015f)), Metal = Hit(45, 5000, .006f, (1720, .22f, .42f), (2870, .16f, .3f), (4310, .1f, .16f), (6120, .06f, .08f), (690, .2f, .5f));
    public static readonly SoundClip Bolt = Join(.34f, (0, Slide(.2f, 61), .5f), (.19f, Hit(62, 1500, .03f, (150, .6f, .06f), (640, .3f, .04f), (1900, .15f, .03f)), 1));
    public static readonly SoundClip Ratchet = Join(.9f, [.. Enumerable.Range(0, 7).Select(i => (i * .115f + .01f * (i % 3), Hit(70 + i, 3500, .006f, (1500 + 130 * i, .3f, .012f), (420, .3f, .02f)), .5f + .07f * i))]);
    public static readonly SoundClip Shot = Hit(55, 7000, .028f, (95, .9f, .09f), (240, .5f, .05f), (1300, .3f, .012f));
    public static readonly SoundClip Clock = Join(2, (0, Hit(81, 2400, .008f, (1150, .3f, .02f), (320, .4f, .035f)), .8f), (1, Hit(82, 2000, .008f, (930, .3f, .022f), (270, .4f, .04f)), .7f));
    public static readonly SoundClip Rain = Pour(9);
    public static readonly SoundClip[] Thunder = [Roll(8, 91, true), Roll(9, 92, false), Roll(9.5f, 93, false)];

    private static float Low(ref float state, float value, float hz) => state += (value - state) * (1 - MathF.Exp(-MathF.Tau * hz / Rate));

    private static SoundClip Hit(int seed, float hz, float length, params (float Hz, float Loud, float Ring)[] modes)
    {
        var dice = new Random(seed);
        float low = 0, longest = length * 6;
        foreach (var mode in modes) longest = MathF.Max(longest, mode.Ring * 6);
        var samples = new float[(int)(MathF.Min(longest, 3) * Rate)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, sum = .7f * Low(ref low, dice.NextSingle() * 2 - 1, hz) * MathF.Exp(-t / length);
            foreach (var (pitch, loud, ring) in modes) sum += loud * MathF.Sin(MathF.Tau * pitch * t) * MathF.Exp(-t / ring);
            samples[i] = Math.Clamp(sum * MathF.Min(1, t * 1200), -1, 1);
        }
        return new(samples);
    }

    private static SoundClip Slide(float seconds, int seed)
    {
        var dice = new Random(seed);
        var samples = new float[(int)(seconds * Rate)];
        float a = 0, b = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)samples.Length, noise = dice.NextSingle() * 2 - 1;
            Low(ref a, noise, 3400);
            Low(ref b, a, 700);
            samples[i] = (a - b) * 1.3f * MathF.Sin(MathF.PI * t) * (.7f + .3f * MathF.Sin(t * 70));
        }
        return new(samples);
    }

    private static SoundClip Join(float seconds, params (float At, SoundClip Clip, float Volume)[] parts)
    {
        var samples = new float[(int)(seconds * Rate)];
        foreach (var (at, clip, volume) in parts)
        {
            var from = clip.Samples;
            int first = (int)(at * Rate);
            for (int i = 0; i < from.Length && first + i < samples.Length; i++) samples[first + i] = Math.Clamp(samples[first + i] + from[i] * volume, -1, 1);
        }
        return new(samples);
    }

    /// <summary>A hiss of far drops, and near ones that tap on the glass. The end runs into the start.</summary>
    private static SoundClip Pour(int seconds)
    {
        int length = seconds * Rate, fade = Rate;
        var dice = new Random(17);
        var raw = new float[length + fade];
        float a = 0, b = 0, c = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            float t = i / (float)Rate, noise = dice.NextSingle() * 2 - 1;
            Low(ref a, noise, 6000);
            Low(ref b, a, 900);
            Low(ref c, noise, 260);
            raw[i] = (a - b) * (.13f + .03f * MathF.Sin(t * 1.9f) + .02f * MathF.Sin(t * 4.3f)) + c * .35f;
        }
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            raw[i] = raw[i] * MathF.Sin(t * MathF.PI / 2) + raw[length + i] * MathF.Cos(t * MathF.PI / 2);
        }
        for (int drop = 0; drop < seconds * 34; drop++)
        {
            int at = dice.Next(length);
            float hz = 1100 + 3800 * dice.NextSingle() * dice.NextSingle(), loud = .03f + .22f * MathF.Pow(dice.NextSingle(), 5), ring = .003f + .006f * dice.NextSingle();
            for (int i = 0; i < ring * 7 * Rate; i++)
            {
                float t = i / (float)Rate;
                raw[(at + i) % length] += loud * MathF.Sin(MathF.Tau * hz * t) * MathF.Exp(-t / ring);
            }
        }
        for (int i = 0; i < length; i++) raw[i] = Math.Clamp(raw[i], -1, 1);
        return new(raw.AsSpan(0, length));
    }

    /// <summary>Thunder is one long spark heard from every distance at once: many dull claps that arrive late and later.</summary>
    private static SoundClip Roll(float seconds, int seed, bool close)
    {
        var dice = new Random(seed);
        var samples = new float[(int)(seconds * Rate)];
        var claps = Enumerable.Range(0, close ? 26 : 20).Select(i => (At: (close ? 0 : .25f) + seconds * .62f * MathF.Pow(dice.NextSingle(), 1.7f), Loud: .25f + .75f * dice.NextSingle(), Long: .16f + .6f * dice.NextSingle())).ToArray();
        float a = 0, b = 0, c = 0, crack = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate, noise = dice.NextSingle() * 2 - 1, wave = 0;
            foreach (var (at, loud, length) in claps)
                if (t > at) wave += loud * MathF.Min(1, (t - at) * 45) * MathF.Exp(-(t - at) / length);
            wave *= MathF.Exp(-t / (seconds * .36f));
            // The air takes the edge off with distance.
            float edge = 90 + (close ? 900 : 260) * MathF.Exp(-t / .5f);
            Low(ref a, noise, edge);
            Low(ref b, a, edge);
            Low(ref c, b, 24);
            float sum = (b - c) * wave * 3.6f;
            if (close) sum += Low(ref crack, noise, 5200) * .75f * MathF.Exp(-t / .07f) * MathF.Min(1, t * 900);
            samples[i] = MathF.Tanh(sum * 1.5f) * .9f * MathF.Min(1, (seconds - t) * 1.5f);
        }
        return new(samples);
    }
}

