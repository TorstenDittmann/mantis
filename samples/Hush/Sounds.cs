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
        _acoustics.Update(Eye);
        Pulse();
        for (int i = 0; i < _heard.Count; i++) Emit(new("sound", i.ToString()));
    }

    public override AudioListener Listener => new(Eye, Sideways);
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "sound" && int.TryParse(item.ObjectId, out int i) && i < _heard.Count ? _heard[i] : null;
    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "caught" => new(1, 1, 600), "wound" => new(1, .9f, 320), "crash" or "burst" => new(1, .8f, 350), "batter" => new(.7f, .4f, 160), "beat" => new(.25f, 0, 70), "thunder" => new(.3f, .1f, 900), "smash" or "shatter" => new(.2f, .5f, 90), _ => null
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
        _heard.Add(_acoustics.Place(new(clip, at, Math.Clamp(volume, 0, 1), near, range, Pitch: Math.Clamp(pitch, .2f, 4)) { Priority = priority, DistanceLowPass = 5000 }, Eye));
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
            // ---- The player
            case "step" or "run" or "creep":
                float loud = kind == "run" ? .85f : kind == "step" ? .42f : .1f;
                switch (why)
                {
                    case "stone": Play("step_stone", feet, loud, pitch: kind == "run" ? 1 : .94f, priority: 3); break;
                    case "carpet": Play("step_dirt", feet, loud * .5f, pitch: .8f, priority: 3); break;
                    case "glass": Play("step_stone", feet, loud, priority: 3); Play("glass", feet, .16f + loud * .4f, pitch: 1.35f, vary: .2f, priority: 3); break;
                    default: Play("step_wood", feet, loud, pitch: kind == "run" ? 1 : .93f, priority: 3); break;
                }
                if (kind == "run") Own("cloak", .1f, 1.2f);
                break;
            case "creak": Play("creak", at, .32f, 2, 25, .9f, .12f); break;
            case "cloth": Own("cloak", .16f, .9f); break;
            case "bump": Own("thud", .12f, 1.3f); break;
            case "taken": Own("cloak", .12f, 1.3f); break;
            case "throw": Own("swing_light", .22f, .85f); break;
            case "key": Play(Synth.Metal, at, .55f, pitch: 1.5f); Play("chain", at, .8f, pitch: 1.4f); break;
            case "caught": Own("hurt", .8f); Own("flesh", .8f, .85f); Own("tear", .5f); break;
            case "wound": Own("hurt", .85f, 1.05f); Own("tear", .7f, .9f); Own("flesh", .4f, 1.1f); break;
            case "beat": Own("heart", .2f + .75f * _fear, .9f + .12f * _fear, 0); break;
            // ---- Doors
            case "open": Play("creak", at, .3f, 2, 30, 1.1f, .1f); Play(Synth.Latch, at, .4f, pitch: 1.1f); break;
            case "close": Play("creak", at, .22f, 2, 30, 1.25f, .1f); break;
            case "ease": Play("creak", at, .07f, 1, 12, .85f, .1f); break;
            case "latch": Play(Synth.Latch, at, why == "hard" ? .6f : .13f); if (why == "hard") Play("thud", at, .3f, 2, 30, 1.25f); break;
            case "bolt": Play(Synth.Bolt, at, .55f, 1.5f, 20); break;
            case "locked": Play(Synth.Latch, at, .5f, pitch: .85f); Play("chain", at, .25f, pitch: .8f); break;
            case "unlocked": Play(Synth.Bolt, at, .8f, 2, 35, .8f); Play("thud", at, .22f, 2, 30, 1.5f); break;
            case "turn": Play(Synth.Ratchet, at, .4f, 1.5f, 20); break;
            case "shut": Play("door", at, .75f, 3, 40, .9f); Play("boom", at, .3f, 4, 50, .8f); break;
            case "freed": Play("door", at, 1, 4, 60, .8f); Play("chain", at, .8f, 3, 40); break;
            case "closet": Play("creak", at, .2f, 1.5f, 14, why == "in" ? 1.3f : 1.15f, .1f); Own("cloak", .2f); break;
            case "batter": Play("thud", at, 1, 4, 60, .8f, priority: 4); Play("timber", at, .75f, 4, 60, 1.1f, priority: 4); break;
            case "burst": Play("break", at, 1, 5, 70, .9f, priority: 5); Play("timber", at, 1, 5, 70, .8f, priority: 5); Play("boom", at, .7f, 5, 70, priority: 4); break;
            case "scratch": Play("tear", at, .3f, 2, 25, .7f, .1f); break;
            // ---- Light
            case "lit": Play("ignite", at, .28f, 1, 12, 1.5f); break;
            case "snuffed": Play("exhale", at, .5f, 1, 8, 1.2f); break;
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
            case "thunder": Play(Synth.Thunder[_dice.Next(Synth.Thunder.Length)], Eye + Scale(Storm.Light, 9), .95f, 9, 60, .92f + .12f * _dice.NextSingle(), 7); break;
            // ---- The hunter
            case "breath": Play("sleeper", at, .62f, 2, 22, .85f, .08f, 3); break;
            case "click": Play("click", at, .8f, 3, 30, .92f, .08f, 4); break;
            case "hiss": Play("hiss", at, .7f, 3, 30, .85f, .08f, 4); break;
            case "snarl": Play("sleeper", at, .9f, 3, 30, 1.25f, .08f, 4); Play("hiss", at, .45f, 3, 30, .7f); break;
            case "shriek": Play("shriek", at, why == "far" ? .75f : 1, why == "far" ? 6 : 4, 90, why == "burn" ? .82f : .92f, .06f, 6); if (why != "far") Play("howl", at, .3f, 4, 90, 1.7f, 0, 3); break;
            case "claw": Play("bones", at, .16f, 2, 20, 1.35f, .12f, 2); Play(OnCarpet(at) ? "step_dirt" : "step_wood", at, .16f, 2, 20, .8f, .08f, 2); break;
            case "gallop": Play("bones", at, .3f, 3, 35, 1.2f, .12f, 3); Play(OnCarpet(at) ? "step_dirt" : "step_wood", at, .55f, 3, 35, .72f, .1f, 3); break;
            case "climb": Play("bones", at, .5f, 3, 30, 1); Play("tear", at, .3f, 2, 25, .8f); break;
            case "land": Play("thud", at, why == "hard" ? .8f : .35f, 3, 40, .85f, .05f, 4); Play("bones", at, .4f, 3, 30); break;
            case "lunge": Play("lunge", at, .9f, 4, 40, .85f, .05f, 5); Play("shriek", at, .7f, 4, 60, 1.15f, .05f, 5); break;
            case "struck": Play("yelp", at, .95f, 4, 50, .85f, .05f, 5); Play("thud", at, .5f, 3, 40); break;
            case "crushed": Play("yelp", at, 1, 6, 80, .7f, .03f, 6); break;
        }
    }

    private static bool OnCarpet(Vector3 at) => Carpets.On(at);

    private float _fear;

    /// <summary>The heart hears it before the ears do.</summary>
    private void Pulse()
    {
        float near = _phase == Phase.Play && Hunter.Awake ? Math.Clamp(1 - (Length(Hunter.Feet - _motor.Feet) - 1.5f) / 8, 0, 1) : 0;
        float fear = _phase == Phase.Play ? MathF.Max(near * (Hunter.Knows ? 1 : .7f), Hunter.Mood is Mood.Chase or Mood.Alert or Mood.Seize ? .8f : 0) : 0;
        // Whoever bleeds hears their own heart, and their breath now and then.
        fear = MathF.Max(fear, .55f * MathF.Min(1, Hurt * 2));
        if (Hurt > .2f && _phase == Phase.Play && Tick % 170 == 0) Own("inhale", .16f, .9f);
        if (Hurt > .2f && _phase == Phase.Play && Tick % 170 == 62) Own("exhale", .18f, .85f);
        _fear += (fear - _fear) * (fear > _fear ? .04f : .008f);
        _tense += ((_phase == Phase.Play ? MathF.Max(Hunter.Doubt, near * .6f) : 0) - _tense) * .012f;
        _hunt += ((_phase == Phase.Play && Hunter.Mood is Mood.Chase or Mood.Alert or Mood.Seize ? 1 : 0) - _hunt) * (Hunter.Mood is Mood.Chase or Mood.Alert ? .06f : .012f);
        _roam += ((_phase == Phase.Play && _runTicks > 520 ? 1 : 0) - _roam) * .006f;
        if (_fear < .12f) { _beat = 0; return; }
        float last = _beat;
        _beat += Dt * (1 + 1.35f * _fear);
        if ((int)_beat != (int)last) { Emit(new("beat", "player")); Voice("beat", "player", Eye, null); }
    }

    private static readonly Vector3 Clock = new(-4.4f, 1.7f, 1.4f);
    private static readonly Vector3[] Panes = [.. House.Walls.SelectMany(w => w.Holes.Where(h => h.Window).Select(h => w.Point(h.At, (h.Bottom + h.Top) / 2)))];

    public override void Loops(AudioLoops loops)
    {
        void Music(string name, float volume) { if (Takes.Get(name) is { } clip) loops.Add(name, new(clip, null, Math.Clamp(volume, 0, 1), Group: AudioGroup.Music)); }
        void Around(string key, SoundClip clip, Vector3 at, float volume, float near, float range) =>
            loops.Add(key, _acoustics.Place(new(clip, at, volume, near, range, AudioGroup.Ambience), Eye));

        bool day = _phase is Phase.Escaping or Phase.Escaped;
        float share = Math.Clamp(PhaseTicks / 90f, 0, 1);
        if (_phase == Phase.Title) Music("music_title", .5f * share);
        if (day) Music("music_dawn", .7f * share);
        if (_phase is Phase.Play or Phase.Caught)
        {
            Music("music_crypt_a", .16f * _roam * (1 - _hunt));
            Music("music_house_b", .42f * _tense * (1 - .5f * _hunt));
            Music("music_house_c", .75f * _hunt);
        }
        // Rain at the two windows that are closest, and all over the roof.
        float rain = (day ? 1 - share : 1) * (_phase == Phase.Dead ? .4f : 1);
        if (rain > 0)
        {
            var eye = Eye;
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

