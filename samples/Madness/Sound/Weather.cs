using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>The wind, and what the place does when nobody touches it. Everything here follows <see cref="World.Air"/> and the room of the listener.</summary>
internal sealed class Weather(Takes takes)
{
    /// <summary>Single sounds that the place makes in this tick.</summary>
    public List<(string Family, Vector3 At, float Volume, float Pitch)> Now { get; } = [];
    private readonly Dictionary<string, float> _level = []; private readonly Dictionary<string, (float Pitch, float Cut)> _tone = []; private uint _dice = 1; private int _tick; private float _lee, _gust = .5f, _hold = 1, _breath = 1;
    private static readonly string[] Winds = ["bed_wind_calm", "bed_wind_fresh", "bed_wind_gale", "bed_wind_storm"]; private static readonly float[] Speeds = [2, 9, 17, 28];

    /// <summary>How hard it blows right now, in metres per second, with the gusts.</summary>
    public float Speed { get; private set; }
    /// <summary>1 while the place breathes. Something that is about to happen can take it away: see the cue "hush".</summary>
    public float Life => _hold;
    /// <summary>1 in a gust, less between two of them.</summary>
    public float Breath => _breath * _hold;
    /// <summary>How far the player is in a wall that moves. The hall around it is not there any more.</summary>
    public float Carved { get; set; }
    /// <summary>The seconds of the silence before it ends, in which not even the own heart is heard.</summary>
    public bool Holds => _silent > 60 * 4.5f;
    /// <summary>Something has taken the wind away.</summary>
    public bool Hushed => _hush > 0;
    private int _hush, _silent = -1, _push; private Vector3 _behind;

    public void Reset() { Now.Clear(); _level.Clear(); _tone.Clear(); (_dice, _tick, _gust, _hold, _hush, _silent) = (1, 0, .5f, 1, 0, -1); (_breath, _push, _lee) = (1, 0, 0); }
    private float Chance() { _dice ^= _dice << 13; _dice ^= _dice >> 17; _dice ^= _dice << 5; return (_dice & 0xffff) / 65535f; }

    public void Tick(World world, Rooms rooms, Phase phase, bool cut)
    {
        Now.Clear(); _tick++; var air = world.Air; float t = _tick / 60f, deep = Math.Clamp(air.Deep, 0, 1);
        // Three slow waves that never meet again, and a fourth that throws in a blow.
        float wave = MathF.Sin(t * .41f) * .5f + MathF.Sin(t * .173f + 1.7f) * .32f + MathF.Sin(t * .97f + .6f) * .18f; float blow = MathF.Pow(MathF.Max(0, MathF.Sin(t * .23f + 2.1f * MathF.Sin(t * .067f))), 6);
        _gust += (wave * .75f + blow * .9f - _gust) * .03f; Speed = air.Wind.Length() * MathF.Max(.15f, 1 + air.Gusts * _gust);
        // "silence" is longer, and it does not end by itself: something ends it.
        foreach (var cue in world.Cues) if (cue.Name == "silence") { (_hush, _silent) = (60 * 11, 0); var ahead = world.Hero.Forward; _behind = world.Hero.Feet - 9 * Vector3.Normalize(new Vector3(ahead.X, 0, ahead.Z) + new Vector3(.3f, 0, .1f)); }
        // On the last page nobody comes from behind, and the black is black from its first tick.
        bool black = phase == Phase.Play && world.Role is Shut; if (black) _hold = 0; if (black || world.Cues.Exists(c => c.Name == "first")) _silent = -1;
        if (_silent >= 0 && ++_silent == 60 * 7 && phase == Phase.Play) { _silent = -1; Now.Add(("first_step", _behind, .6f, 1)); }
        foreach (var cue in world.Cues) if (cue.Name == "hush" && cue.Who == null) _hush = (int)(60 * MathF.Max(1, cue.Strength)); // The lamps go out, and for two seconds the canvas does not move either.
        if (world.Cues.Exists(c => c.Name == "feel")) _hush = Math.Max(_hush, 60 * 6);
        foreach (var cue in world.Cues) if (cue.Name == "dark" && cue.Who == "tent") (_hush, _hold) = (Math.Max(_hush, 130), .1f);
        if (_hush > 0) _hush--; float rests = world.Role is OnTable ? .3f : 1; _hold += ((_hush > 0 ? .06f : rests) - _hold) * (_hush > 0 ? .04f : world.Role is StormRope ? .06f : .008f);
        // A storm that never lets go is only noise. Between two gusts it falls back, and one hears what else is out there.
        float mean = air.Wind.Length(), lull = Math.Clamp((mean - 8) / 12, 0, 1), swell = .5f + .5f * MathF.Sin(t * .52f + 1.9f * MathF.Sin(t * .137f)); foreach (var cue in world.Cues) if (cue.Name == "gust" && cue.Who is not ("pass" or "ridge")) _push = 60 * 5; if (_push > 0) { _push--; swell = 1; }
        float breath = world.Role is StormRope rope ? .2f + .8f * rope.Gust : 1 - lull * .86f * (1 - swell * swell * (3 - 2 * swell)); // In the lee of a wall it blows over one's head.
        if (world.Tick % 10 == 0) _lee += ((world.Level.Room(world.Hero.Eye) == null ? Gale.Lee(world, world.Hero.Feet) : 0) - _lee) * .25f; breath *= 1 - .65f * _lee;
        _breath += (breath - _breath) * (breath > _breath ? .035f : .014f);
        float master = phase switch { Phase.Play => 1, Phase.Title => .8f, Phase.Page => .25f, Phase.Over => .3f, _ => .12f } * _hold; float outside = (1 - deep) * master * _breath * (world.Role is Fly ? .3f : 1), closed = rooms.Shelter, open = 1 - closed;
        // Two of the four strengths are heard at a time.
        for (int i = 0; i < Winds.Length; i++)
        {
            float low = i == 0 ? -1 : Speeds[i - 1], high = i == Winds.Length - 1 ? 1e3f : Speeds[i + 1], share = Speed <= Speeds[i] ? i == 0 ? 1 : (Speed - low) / (Speeds[i] - low) : i == Winds.Length - 1 ? 1 : (high - Speed) / (high - Speeds[i]);
            share = share <= 0 ? 0 : MathF.Sin(Math.Clamp(share, 0, 1) * MathF.PI / 2); float strong = i == 0 ? Math.Clamp(Speed / 2, .25f, 1) : 1;
            Go(Winds[i], share * strong * outside * (.22f + .78f * open * open), .94f + .012f * MathF.Min(12, MathF.Max(0, Speed - Speeds[i])) + .02f * _gust, 450 + 19000 * open * open * open);
        }
        Go("bed_drift", outside * open * Math.Clamp(air.Drift * .6f + air.Snow * .9f, 0, 1) * Math.Clamp(Speed / 14, .15f, 1), 1 + .05f * _gust);
        Go("bed_whistle", outside * (.35f + .65f * open) * Math.Clamp((Speed - 9) / 14, 0, 1) * (world.Role is Fly ? .15f : .8f), .62f + .016f * MathF.Min(Speed, 34) + .05f * _gust, 900 + 9000 * open);
        bool tent = rooms.Kind == "tent"; Go("bed_tent", tent ? master * _breath * Math.Clamp((Speed - 7) / 17, 0, 1) : 0, .95f + .1f * Math.Clamp(Speed / 30, 0, 1)); Go("bed_tent_calm", tent ? .6f * master * Math.Clamp(1.2f - Speed / 14, .1f, 1) : 0, 1);
        Go("bed_walls", outside * closed * (tent ? .2f : 1) * Math.Clamp(Speed / 16, .1f, 1), .9f + .1f * _gust); Go("bed_chimney", rooms.Kind == "tower" ? master * _breath * (.55f + .35f * _gust) : outside * (rooms.Kind == "alley" ? 1 : 0) * Math.Clamp(Speed / 8, .3f, 1), rooms.Kind == "tower" ? .74f + .10f * _gust : .9f);
        bool wet = rooms.Kind == "cave"; Go("bed_cave", wet ? master : 0, 1); Go("bed_deep", rooms.Kind is "hall" or "vault" or "tunnel" ? master * .9f * (1 - .85f * Carved) : 0, rooms.Kind == "tunnel" ? .84f : 1);
        if (cut || black) foreach (string key in _goal.Keys) _level[key] = _goal[key]; else foreach (var (key, to) in _goal) _level[key] = _level.GetValueOrDefault(key) is var now ? now + (to - now) * .04f : to;
        if (phase != Phase.Play) return; Vector3 Around(float near, float wide) { float a = Chance() * MathF.Tau, r = near + wide * Chance(); return world.Hero.Eye + new Vector3(MathF.Sin(a) * r, Chance() * 2.5f - .6f, MathF.Cos(a) * r); }
        if (wet && Chance() < .0045f * _hold) Now.Add(("drip", Around(3, 9), .3f + .5f * Chance(), .8f + .4f * Chance())); if (tent && Chance() < .001f * Speed * _hold) Now.Add(("flap", Around(2, 2), .3f + .4f * Chance(), .8f + .3f * Chance()));
        // Far away the ice works. Nobody knows whether it means anything.
        if (deep < .5f && closed < .9f && Chance() < .00045f * _hold) Now.Add(("ice_far", Around(60, 25), .5f + .4f * Chance(), .7f + .4f * Chance()));
        // The wind goes over the open top of the tower as over the neck of a bottle, and brushes snow down from the edge.
        if (rooms.Kind == "tower" && Chance() < .0022f * _hold) Now.Add(("snow_falls", Around(9, 12), .25f + .3f * Chance(), .8f + .3f * Chance()));
        if (rooms.Kind is "hall" or "vault" or "tunnel" or "tower" && Chance() < .0007f * _hold) Now.Add(("stone_far", Around(18, 30), .3f + .4f * Chance(), .7f + .4f * Chance()));
        void Go(string key, float volume, float pitch, float cutoff = 0) { _goal[key] = Math.Clamp(volume, 0, 1); _tone[key] = (Math.Clamp(pitch, .4f, 2), cutoff); }
    }
    private readonly Dictionary<string, float> _goal = [];

    public void Loops(AudioLoops loops)
    {
        foreach (var (key, level) in _level) if (level > .004f && Takes.Get(key) is { } clip && loops.Count < AudioLoops.Limit) { var (pitch, cut) = _tone[key]; loops.Add(key, new(clip, Volume: level, Group: AudioGroup.Ambience, Pitch: pitch) { LowPass = cut is > 0 and < 19000 ? cut : 0 }); }
        _ = takes;
    }
}
