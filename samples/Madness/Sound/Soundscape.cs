using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// Everything that is heard. It listens to <see cref="World.Cues"/>, the air, the room, the talk and the score, and changes nothing in the world.
/// <see cref="Sounds"/> says which recordings a cue plays. MAD_SOUND=log writes what plays, and which cues have no sound yet.
/// </summary>
internal sealed class Soundscape
{
    private const int Fastest = 343;
    private readonly AudioMixer _mixer; private readonly Rooms _rooms; private readonly Takes _takes = new(); private readonly Weather _weather; private readonly Voices _voices; private readonly Lives _lives; private readonly Carved _carved = new(); private readonly Music _music = new();
    private readonly List<(int Due, SpatialSound Sound)> _later = []; private readonly Dictionary<string, int> _last = []; private static readonly string? Log = Environment.GetEnvironmentVariable("MAD_SOUND"); private readonly HashSet<string> _missing = [];
    private Vector3 _ear; private Level? _level; private int _tick, _listens; private float _under; private string _said = "";

    public Soundscape(AudioMixer mixer)
    {
        _mixer = mixer; _rooms = new(mixer); _weather = new(_takes); _voices = new(mixer, _rooms); _lives = new();
        // A shot may be ten times as loud as a word. The compressor lets the first instant of it through and then holds the rest back a little.
        mixer.Bus(AudioGroup.Effects).Effects.Add(new Compressor { Threshold = -13, Ratio = 2.2f, Attack = .012f, Release = .22f, Knee = 8 }); mixer.VoiceLimit = 96;
    }

    /// <summary>The sounds that begin in this tick.</summary>
    public List<SpatialSound> Now { get; } = [];
    public Rooms Rooms => _rooms;

    public void Reset() { Now.Clear(); _later.Clear(); _last.Clear(); _takes.Reset(); _rooms.Reset(); _weather.Reset(); _lives.Reset(); _carved.Reset(); _music.Reset(); (_level, _tick, _listens) = (null, 0, 0); }

    public void Tick(World world, Journey journey, Vector3 ear)
    {
        Now.Clear(); _tick++; _ear = ear; bool other = _level != world.Level; if (other) { _later.Clear(); _level = world.Level; }
        bool said = world.Talk.Now is { } line && Takes.Get("say_" + line.Id) is { } words && world.Talk.Since / 60f < words.Duration - 1; _under += ((said ? 1 : 0) - _under) * (said ? .12f : .025f);
        _mixer[AudioGroup.Music] = world.Settings.Music * (1 - .45f * _under); _mixer[AudioGroup.Dialogue] = world.Settings.Voices; _mixer[AudioGroup.Effects] = _mixer[AudioGroup.UI] = world.Settings.Effects; _mixer[AudioGroup.Ambience] = .5f * world.Settings.Effects * (1 - .4f * _under);
        _rooms.Update(world, ear, other); _weather.Carved = _carved.Open; _weather.Tick(world, _rooms, journey.Phase, other); _music.Tick(world, journey.Phase, _weather.Life); if (journey.Phase != Phase.Play) { _later.Clear(); foreach (var cue in world.Cues) if (cue.Who == "page") Hear(world, cue); return; }
        for (int i = _later.Count - 1; i >= 0; i--) if (_later[i].Due <= _tick) { Now.Add(_later[i].Sound); _later.RemoveAt(i); }
        string saying = world.Talk.Now?.Id ?? ""; if (saying != _said && (_said = saying).Length > 0) Hear(world, new("says", ear, What: saying));
        foreach (var cue in world.Cues) Hear(world, cue); _lives.Tick(world, ear, other, _weather.Life, _weather.Holds, _weather.Speed * _weather.Breath); foreach (var cue in _lives.Now) Hear(world, cue); foreach (var (sound, at, strength) in _lives.Sounds) if (_takes.Next(sound.Family) is { } own) Start(world, sound, own.Clip, own.Chance, at, strength, false);
        _carved.Tick(world, ear); foreach (var (sound, at) in _carved.Now) if (_takes.Next(sound.Family) is { } far) Start(world, sound, far.Clip, far.Chance, at, 1, false);
        foreach (var (family, at, volume, pitch) in _weather.Now) if (_takes.Next(family) is { } take) Start(world, new Sound(family, volume, 5, 90) { Pitch = pitch }, take.Clip, take.Chance, at, 1, false);
    }

    private void Hear(World world, in Cue cue)
    {
        // While it answers for the first time, nothing else calls.
        if (cue.Name == "piping" && world.Chapter.Number == 13 && world.Beat.Name == "four") return;
        // Something answers the ship from inland, and no penguin says a word to it.
        if (cue.Name == "squawk" && world.Chapter.Number == 1 && _weather.Hushed) return;
        // The hole in the ice whistles like Gedney, and for as long as it does the ice that falls behind them holds its breath.
        if (cue is { Name: "whistle", Who: "hole" }) _listens = _tick + 260; else if (_tick < _listens && cue.Name is ("rumble" or "crack")) return;
        if (world.Role is Shut && cue.Name.StartsWith("engine", StringComparison.Ordinal)) return; // The engines end with the picture, and not with a last cough.
        var sounds = world.Role is Remember ? Sounds.Carved(cue, Sounds.Kind(world, cue.Who)) : Sounds.For(cue, Sounds.Kind(world, cue.Who)); if (sounds.Length == 0) { if (Sounds.Known(cue.Name) || Sounds.Known("~" + cue.Name)) return; if (Log != null && _missing.Add($"{cue.Name}:{cue.What}")) Console.Error.WriteLine($"[sound] nothing for {cue.Name} who={cue.Who} what={cue.What}"); return; }
        if (cue.Name == "says") _lives.Still(); if (cue is { Name: "claw", Who: "cut", What: null }) _voices.End("lake"); foreach (var sound in sounds)
        {
            float far = Vector3.Distance(cue.At, _ear); if (far < sound.From || far > sound.Until) continue; string family = sound.Family == "tail" ? _rooms.Now.Tail : sound.Family == "man_hurt" && cue.Who == "hero" && Voices.Self(world) == "gedney" && Takes.Has("gedney_hurt") ? "gedney_hurt" : sound.Family; if (sound.Rest > 0) { string key = sound.Alone ? family : family + cue.Who; if (_last.TryGetValue(key, out int was) && _tick - was < sound.Rest * 60) continue; _last[key] = _tick; }
            if (_takes.Next(family) is not { } take) { if (Log != null && _missing.Add(family)) Console.Error.WriteLine($"[sound] no recording of {family}"); continue; }
            // A storm eats what comes back from the hills.
            var kept = family.StartsWith("tail") && world.Air.Deep < .5f ? sound with { Volume = sound.Volume * Math.Clamp(1.25f - world.Air.Wind.Length() / 24, .12f, 1) } : sound; Start(world, kept, take.Clip, take.Chance, cue.At, cue.Strength, cue.Who == "hero");
            if (Log == "log" && cue.Name != "step") Console.Error.WriteLine($"[sound] {_tick / 60f:F2} {cue.Name}:{cue.What} -> {family}");
        }
    }

    private void Start(World world, Sound sound, SoundClip clip, float chance, Vector3 at, float strength, bool own)
    {
        if (sound.Ahead > 0) { var way = world.Hero.Forward; at = _ear + Vector3.Normalize(new(way.X, .02f, way.Z)) * sound.Ahead; } float far = Vector3.Distance(at, _ear), volume = Math.Clamp(sound.Volume * (sound.Flat ? 1 : MathF.Pow(Math.Clamp(strength, .05f, 2), .7f)), 0, 1); if (!sound.Close && far > sound.Far) return;
        float pitch = Math.Clamp(sound.Pitch * MathF.Pow(1 + sound.Vary, 2 * chance - 1), .25f, 4);
        if (sound.Close) { Now.Add(new(clip, null, volume, Group: AudioGroup.Effects, Pitch: pitch) { Priority = sound.Priority, Bus = sound.Dry ? null : _rooms.Bus }); return; }
        float wall = own || sound.Through ? 0 : Rooms.Between(world, _ear, at);
        var heard = new SpatialSound(clip, at, volume, sound.Near, sound.Far, AudioGroup.Effects, pitch) { Priority = sound.Priority, Bus = sound.Dry ? null : _rooms.Bus, DistanceLowPass = sound.Dull, Occlusion = wall };
        // Something loud and far away is seen before it is heard.
        int late = (int)((far > 30 ? far / Fastest : 0) * 60 + sound.After * 60); if (late > 0) _later.Add((_tick + late, heard)); else Now.Add(heard);
    }

    public void Loops(World world, AudioLoops loops) { _voices.Loops(world, loops, _ear); _lives.Loops(world, loops, _ear); _carved.Loops(loops); _music.Loops(loops); _weather.Loops(loops); }
}
