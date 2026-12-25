using System.Numerics;
using Mantis.Game;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// Turns what happens into sound. Every tick it reads the world and the cues, and lists the sounds that start now. It
/// changes nothing in the world, so a run is the same with and without it.
/// <para>Cues it knows, with strength from 0 to 1 and beyond, and who for the one who does it or takes it:</para>
/// <list type="bullet">
/// <item>swing (its air is led by the move itself, see Coil), clash (a guard holds), block, clang, thud and scrape (steel on stone), parry, break, hit, bash, evade, raise, salute, reel, hurt, seize, bite, drain</item>
/// <item>step, jump, grab, heave, letgo, plunge, leap, land, slide, kneel, death, fall, drop, breath, groan, hiss, shriek, roar, wake, drink, heal, whoosh, veil, wings</item>
/// <item>bell, gate (it lets go below strength 1), door or hall-open, rubble, collapse or a break without a fighter, bones, timber, dishes, tear, glass, flame, burn, ash, howl, lightning (its thunder follows), bat, wind, draw, chisel</item>
/// <item>voice (who is the line), rest, page, died, menu-open, menu-close, menu-move, menu-turn, menu-choose</item>
/// </list>
/// Set OATH_SOUND=audition to hear every cue one after another, OATH_SOUND=log to read what the music does, or OATH_SOUND=dry to leave the music out.
/// </summary>
internal sealed class Soundscape
{
    private readonly Takes _takes = new();
    private readonly Rooms _rooms;
    private readonly Music _music = new();
    private readonly Ambience _ambience;
    private readonly List<SpatialSound> _now = [];
    private readonly List<(int Tick, SpatialSound Sound)> _later = [];
    private Vector3 _ear; private Fighter? _hero; private Showing _show;
    // The sound has a clock of its own, because the world stands still behind menus and begins again after death.
    private int _clock, _parries, _parryTick, _stepTick, _blowTick, _spokenUntil, _breathTick, _heartTick, _burnTick, _alarmTick; private bool _breathesIn, _smashed;
    private readonly List<(string Id, int At, float Volume, Vector3 From)> _says = [];
    private Vector3 _burnAt; private float _stride, _fight; private string? _duel;

    public Soundscape(AudioMixer mixer)
    {
        _rooms = new(mixer); _ambience = new(_rooms);
        // A fire is unpacked whole, which takes longer than a tick has. So that happens before the first one.
        foreach (string fire in (string[])["torch", "fire", "flame"]) for (int i = 0; i < Takes.Count(fire); i++) if (Takes.Get(fire, i) is { Streamed: false } clip) clip.Preload();
        _mixer = mixer; mixer.VoiceLimit = 96; foreach (var last in mixer.Master.Effects.OfType<Limiter>()) last.Release = .05f;
        // Blows that land together share the room instead of clipping.
        mixer.Bus(AudioGroup.Effects).Effects.Add(new Compressor { Threshold = -11, Ratio = 3, Attack = .004f, Release = .12f, Knee = 8 });
        (_blows, _winds) = (mixer.Bus(AudioGroup.Effects), mixer.Bus(AudioGroup.Ambience));
        mixer.Bus(AudioGroup.Effects).Effects.Add(_ears); mixer.Bus(AudioGroup.Ambience).Effects.Add(_air); mixer.Bus(AudioGroup.Music).Effects.Add(_score);
        // Words come first. Their soft ends are lifted over the wind and the strings.
        mixer.Bus(AudioGroup.Dialogue).Effects.Add(_clear);
        // The heart of a hard blow goes past the compressor above. That one makes room for many blows, and would make each of them soft.
        _slams = mixer.AddBus("slams"); _slams.Effects.Add(_dull);
        // Radu has no mouth in a wall. What he says there comes out of the stone itself.
        _strokes = mixer.AddBus("strokes", mixer.Bus(AudioGroup.Music));
        _walls = mixer.AddBus("whisper", mixer.Bus(AudioGroup.Dialogue)); _walls.Effects.Add(_stone);
    }
    private readonly AudioMixer _mixer; private readonly AudioBus _walls, _blows, _winds, _strokes, _slams; private float _talk, _punch; private int _hangs;
    // How the knight hears: dull when he is nearly gone, and from under the earth when he is. A menu lies over everything.
    private readonly LowPassFilter _ears = new() { Cutoff = Clear }, _air = new() { Cutoff = Clear }, _score = new() { Cutoff = Clear }, _dull = new() { Cutoff = Clear };
    private readonly Compressor _clear = new() { Threshold = -30, Ratio = 2.6f, Attack = .006f, Release = .16f, Knee = 10, Makeup = 7 }; private readonly Reverb _stone = new() { RoomSize = .88f, Damping = .45f, Wet = .34f };
    private const float Clear = 20000; private float _deaf, _away, _veil, _stones; private int _stoneTick, _birds, _birdTick;

    /// <summary>The sounds that start in this tick.</summary>
    public IReadOnlyList<SpatialSound> Now => _now;
    public Rooms Rooms => _rooms;
    public Music Music => _music;

    public void Reset(World world)
    {
        _takes.Reset(); _rooms.Reset(); _music.Reset(); _ambience.Reset(); _now.Clear(); _later.Clear(); _says.Clear(); _hero = null; _clock = 0; _talk = 0; Forget();
    }
    // The knight stands somewhere else, with nothing behind him.
    private void Forget() { (_parries, _parryTick, _stepTick, _blowTick, _spokenUntil, _breathTick, _heartTick, _burnTick, _alarmTick, _birdTick) = (0, -9999, -9999, -9999, -9999, -9999, -9999, -9999, -9999, -9999); (_stride, _fight, _duel, _smashed, _deaf, _stones, _stoneTick, _punch, _hangs) = (0, 0, null, false, 0, 0, 0, 0, 0); _later.Clear(); _coils.Clear(); _airs.Clear(); }

    /// <summary>Call once a tick, after the world and the camera moved. The ear is where the camera stands.</summary>
    public void Tick(World world, Vector3 ear, in Showing show = default)
    {
        _clock++; _ear = ear; _show = show; _now.Clear(); if (_hero != world.Hero) { _hero = world.Hero; Forget(); _smashed = world.Facts.Contains("radu-smashes"); }
        _rooms.RoofOpen = world.Facts.Contains("roof-open") ? 1 : 0; _rooms.Update(world, ear);
        for (int i = _later.Count - 1; i >= 0; i--) if (_later[i].Tick <= _clock) { _now.Add(_rooms.Place(_later[i].Sound, ear)); _later.RemoveAt(i); }
        foreach (var cue in world.Cues) Hear(world, cue);
        Talk();
        if (!show.Paused && show.Phase == Phase.Play) { Walk(world); Live(world); }
        Unveil(world); Follow(world); Coil(world); Score(world); Muffle(world.Hero);
        _ambience.Tick(_clock, world, ear, _fight, show, (family, at, volume, reach, far, pitch, dull) => { if (at is { } there) Play(family, there, volume, reach, far, pitch, 0, dull: dull, group: AudioGroup.Ambience); });
        if (Audition) Demonstrate(world); if (Logs) Tell(world);
    }

    private void Muffle(Fighter hero)
    {
        bool plays = _show.Phase == Phase.Play && _show.Scene == null; float aim = !plays ? 0 : !hero.Alive ? 1 : .45f * Math.Clamp((.28f - hero.Health / hero.HealthMost) / .28f, 0, 1), menu = _show.Paused ? .85f : 0;
        _deaf += (aim - _deaf) * .06f; _away += (menu - _away) * .15f; float Low(float shut) => shut < .01f ? Clear : Clear * Pow(.03f, Min(1, shut)); _ears.Cutoff = _air.Cutoff = _dull.Cutoff = Low(Max(_deaf, _away)); _score.Cutoff = Low(_away);
        // What nobody can hear at the moment costs nothing. In a browser all of this runs beside the game.
        _ears.Enabled = _dull.Enabled = _ears.Cutoff < Clear; _air.Enabled = _air.Cutoff < Clear; _score.Enabled = _score.Cutoff < Clear; _clear.Enabled = _stone.Enabled = _clock < _spokenUntil + 6 * 60;
        // In a fight the mix stays well below its ceiling, or a hard blow would have nowhere to go: the limiter would push it back into the rest.
        _mixer.MasterVolume = .80f - .20f * _fight;
        // While somebody speaks, steel and wind step back a little too. In a fight steel does so only half as far, because blows have to be felt.
        bool talks = _clock < _spokenUntil; _talk += ((talks ? 1 : 0) - _talk) * (talks ? .14f : .04f); _blows.Volume = 1 - (.5f - .2f * _fight) * _talk; _slams.Volume = 1 - .2f * _talk; _winds.Volume = (1 - .65f * _talk) * (1 - .7f * _punch); _strokes.Volume = (1 - .6f * _talk) * (1 - .5f * _punch); if (_clock > _hangs) _punch *= .88f;
    }

    public void Loops(World world, AudioLoops loops)
    {
        Voices(loops); if (!Dry) _music.Loops(_clock, loops); _ambience.Loops(_clock, loops);
        if (_clock - _burnTick < 24 && Takes.Get("sear") is { } sear && loops.Count < AudioLoops.Limit) loops.Add("sear", _rooms.Place(new(sear, _burnAt, .8f, 3, 40), _ear));
    }

    // ---------------------------------------------------------------- the score

    private void Follow(World world)
    {
        if (_show.Scene is not { } scene) return;
        foreach (var touch in Foley.All)
            if (touch.At == _show.At && touch.Scene == scene && (touch.Who == "hero" ? world.Hero : world.Foes.Find(f => f.Id == touch.Who)) is { } who)
                Play(touch.Family == "step" ? "step_" + Rooms.Under(who.Feet) : touch.Family, touch.Family.StartsWith("step", StringComparison.Ordinal) ? who.Feet : who.Middle, touch.Volume, touch.Family == "cloak" ? 12 : 5, touch.Family == "cloak" ? 160 : 60, touch.Pitch, .04f, 4);
    }

    // A blade is loudest where it is fastest, and that is where it lands. So its rush of air begins before the cut does,
    // the slower the blow the longer. A man in plate is heard even before that: his straps tighten while he swings back.
    private void Coil(World world)
    {
        foreach (var who in world.Fighters)
        {
            var (move, was) = _coils.GetValueOrDefault(who.Id); if (who.Motion is not { Cuts.Length: > 0 } now) { if (move != null) _coils.Remove(who.Id); continue; }
            if (!ReferenceEquals(move, now) || who.At < was) was = 0; _coils[who.Id] = (now, who.At); var kind = Kind(who.Id); int free = 1;
            foreach (var cut in now.Cuts)
            {
                float force = cut.Damage / (who == world.Hero ? 28 : 20); int first = free, lands = cut.From + 2; free = cut.To + 1; if (cut.With != null) continue;
                int pull = Math.Max(1, cut.From - 27); if (kind != Body.Flesh && first == 1 && cut.From >= 13 && was < pull && who.At >= pull) Play("strain", who.Middle, (who.Id == "hero" ? .5f : .38f) + .25f * Min(1.6f, force), 3.5f, 24, 1.12f - .1f * Min(2, force), .05f, 1, dull: 4000);
                // While he holds a blow back, or falls toward it, its air has to wait too.
                int waits = now.Charge.Most > 0 ? now.Charge.At : now.Falls; if (waits > 0 && waits < cut.From) first = waits + 1; int room = lands - first;
                var (air, takes) = room < 7 || force < .8f ? ("swing_light", 7) : kind == Body.Radu || force > (who.Id == "hero" ? 1.7f : 1.3f) ? ("swing_great", 17) : force > .95f ? ("swing_long", 16) : ("swing_heavy", 12);
                // Where there is too little time, it begins in the middle of its rise.
                float from = lands - Min(takes, Math.Max(room, 1)); bool wood = kind == Body.Flesh; if (was >= from || who.At < from) continue;
                Play(air, who.Joint(Rig.Sword).Position, (wood ? .4f : .5f) + .4f * Min(1, force), 4, 40, wood ? .82f : 1, .05f, who.Id == "hero" ? 2 : 1, skip: (takes - (lands - from)) / 60); _airs[who.Id] = _clock;
            }
        }
    }
    private readonly Dictionary<string, (Move? Move, float At)> _coils = []; private readonly Dictionary<string, int> _airs = [];

    // He opens his cloak when he stops being polite.
    private void Unveil(World world)
    {
        float was = _veil; _veil = world.Foes.Find(f => f.Id == "radu") is { Motion.Name: "unveil" } radu ? radu.At : 0; if (was < 42 && _veil >= 42) { Play("cloak", world.Foes.Find(f => f.Id == "radu")!.Middle, 1, 10, 140, .9f, priority: 6); _music.Hush(.5f); }
    }

    private void Score(World world)
    {
        var hero = world.Hero; bool eyes = false; Fighter? brother = null, radu = null; float weakest = 1;
        for (int i = 0; i < world.Foes.Count; i++)
        {
            var foe = world.Foes[i]; if (foe.Id == "radu") radu = foe;
            if (!foe.Alive || foe.Target != hero || Vector3.Distance(foe.Feet, hero.Feet) > 24) continue;
            eyes = true; weakest = Min(weakest, foe.Health / foe.HealthMost); if (foe.Id is "ilie" or "matei" or "toma") brother = foe;
        }
        // A duel begins with the first blow and lasts until one of the two lies there.
        bool blows = _clock - _blowTick < 7 * 60; if (brother != null && blows) _duel = brother.Id;
        if (_duel != null && world.Foes.Find(f => f.Id == _duel) is var rival)
        {
            if (rival is { Alive: false }) { _duel = null; Stroke("victory"); _music.Rest(_clock, 10 * 60); }
            else if (rival == null || Vector3.Distance(rival.Feet, hero.Feet) > 34) _duel = null;
        }
        if (!_smashed && world.Facts.Contains("radu-smashes")) { _smashed = true; Stroke("turn", 1); }
        bool boss = radu is { Alive: true } && world.Facts.Contains("radu-risen");
        float want = _show.Scene != null ? 0 : boss || _duel != null ? 1 : blows && eyes ? 1 : eyes ? .55f : 0; _fight += (want - _fight) * (want > _fight ? .06f : .008f);
        if (eyes && blows && _duel == null && !boss && _clock - _alarmTick > 90 * 60) { _alarmTick = _clock; Stroke("alarm", .8f); } else if (eyes && blows) _alarmTick = Math.Max(_alarmTick, _clock - 60 * 60);
        // Radu's fight has three parts, and each of them comes to its own edge.
        float left = boss ? radu!.Health / radu.HealthMost : weakest; var (top, end) = !boss ? (1, 0) : world.Facts.Contains("radu-burns") ? (.34f, 0) : world.Facts.Contains("radu-smashes") ? (.66f, .30f) : (1, .66f);
        float need = _duel != null || boss ? Max(1 - hero.Health / hero.HealthMost, Math.Clamp((top - left) / (top - end), 0, 1) * (boss ? .75f : 1)) : 0;
        _music.Tick(_clock, Piece(world, boss), _fight, need, _clock < _spokenUntil, _show);
    }

    private string? Piece(World world, bool boss)
    {
        var facts = world.Facts; string? room = _rooms.At(world.Hero.Middle);
        if (_show.Phase != Phase.Play) return _show.Phase switch { Phase.Title => "title", Phase.Credits => "dawn", _ => null };
        if (facts.Contains("radu-kneels")) return null;
        if (facts.Contains("radu-burns")) return "burning"; if (facts.Contains("radu-smashes")) return "house"; if (boss) return "courteous";
        if (_duel != null) return "duel";
        return room switch
        {
            null when world.Hero.Feet.Z > GateSouth => "pass", "gate" => facts.Contains("ilie-fell") ? "elegy" : "pass", "tower" => "walls",
            null or "ward" => world.Hero.Feet.Y > 4.5f ? "walls" : facts.Contains("ilie-fell") ? "elegy" : "pass",
            "crypt" or "vault" or "stair" => "crypt", "chapel" => "chapel", _ => null,
        };
    }
    private void Stroke(string name, float level = .9f) { if (!Dry && Takes.Get("stroke_" + name) is { } clip) _now.Add(new(clip, null, level * Music.Level, Group: AudioGroup.Music) { Priority = 20, Bus = _strokes.Name }); }

    // ---------------------------------------------------------------- playing

    /// <summary>Play the next take of a family at a place. Reach is the distance up to which it keeps its full strength.</summary>
    private void Play(string family, Vector3 at, float volume = 1, float reach = 4, float far = 60, float pitch = 1, float vary = .05f, int priority = 0, int delay = 0, float dull = 5000, AudioGroup group = AudioGroup.Effects, float skip = 0, AudioBus? bus = null)
    {
        // Beyond its reach a sound is silent, but it would still cost a voice.
        if (volume <= .001f || Vector3.Distance(at, _ear) > far + 2 || _takes.Next(family) is not var (clip, chance)) return;
        var sound = new SpatialSound(clip, at, Min(1, volume), reach, far, group, pitch * Pow(1 + vary, 2 * chance - 1)) { Priority = priority, DistanceLowPass = dull, StartOffset = skip, Bus = bus?.Name };
        if (delay > 0) _later.Add((_clock + delay, sound)); else _now.Add(_rooms.Place(sound, _ear));
    }
    private void Touch(string family, float volume, float pitch = 1) { if (_takes.Next(family) is var (clip, chance)) _now.Add(new(clip, null, volume, Group: AudioGroup.UI, Pitch: pitch * (.98f + .04f * chance)) { Priority = 15 }); }
    /// <summary>The same question at the same moment always gets the same answer.</summary>
    private bool Chance(float share, int kind = 0) { uint h = unchecked((uint)_clock * 0x9E3779B9u ^ (uint)kind * 0x85EBCA6Bu); unchecked { h ^= h >> 15; h *= 0x2C1B3C6D; h ^= h >> 13; } return (h & 0xffff) < share * 65536; }

    private enum Body { Knight, Flesh, Radu }
    private static bool Of(string? who, string kind) => who?.StartsWith(kind, StringComparison.Ordinal) is true;
    private static Body Kind(string? who) => who is null or "hero" or "ilie" or "matei" or "toma" || Of(who, "brother") ? Body.Knight : Of(who, "radu") ? Body.Radu : Body.Flesh;
    private static Kind? Build(World world, string? who) { foreach (var f in world.Fighters) if (f.Id == who) return f.Kind; return null; }

    /// <summary>What a throat does: effort, hurt or dying, by whose throat it is.</summary>
    private void Throat(string? who, string what, Vector3 at, float volume, int delay = 0)
    {
        string family = who is null or "hero" ? what : Kind(who) switch { Body.Knight => "brother_" + what, Body.Radu => "radu_" + (what == "dying" ? "roar" : what), _ when Of(who, "strigoi") => what == "dying" ? "shriek" : "yelp", _ => what switch { "effort" => "lunge", "hurt" => "yelp", _ => "gone" } };
        float pitch = who switch { "matei" => .93f, "toma" => 1.08f, _ when Of(who, "thrall") => what == "hurt" ? .62f : .95f, _ => 1 };
        Play(family, at, volume, 3.5f, 45, pitch, .06f, who is null or "hero" ? 3 : 2, delay, 4000);
    }

    private void Hear(World world, in Cue cue)
    {
        float s = cue.Strength; var at = cue.At; var kind = Kind(cue.Who); bool hero = cue.Who is null or "hero"; int rank = hero ? 2 : 1;
        if (cue.Who != null && cue.Name is "clash" or "hit" or "parry" or "block" or "break") _blowTick = _clock;
        switch (cue.Name)
        {
            case "swing":
                bool claw = Of(cue.Who, "strigoi"), wood = Of(cue.Who, "thrall");
                if (cue.Who == null || _clock - _airs.GetValueOrDefault(cue.Who, -99) > 24) Play(claw ? "swing_claw" : s > 1.3f || kind == Body.Radu ? "swing_great" : s > .95f ? "swing_heavy" : "swing_light", at, (wood ? .4f : .5f) + .4f * Min(1, s), 4, 40, wood ? .82f : 1, .07f, rank);
                if (!claw && kind != Body.Flesh) Play("harness", at, .30f, 4, 25);
                if (s > 1.1f || Chance(hero ? .3f : .5f)) Throat(cue.Who, "effort", at, .30f + .35f * Min(1.2f, s));
                break;
            case "bash": Play("swing_shield", at, .8f, 4, 40, priority: rank); Play("harness", at, .45f, 4, 25); Throat(cue.Who, "effort", at, .5f); break;
            case "clash":
                // Whoever has two hands on one weapon holds it against the blow. Everybody else has a shield.
                bool shield = Build(world, cue.Who) is { Paired: false } && kind != Body.Flesh, steel = Build(world, cue.By)?.Weapon.Stuff is null or Stuff.Steel;
                if (shield) Play("shield", at, .6f + .4f * Min(1, s), 5, 70, steel ? 1 : 1.12f, priority: 3);
                if (steel && (!shield || s > .8f)) Play(s > .95f ? "clash_heavy" : "clash", at, shield ? .35f : .55f + .4f * Min(1, s), 5, 90, priority: 3);
                if (s > .9f) Throat(cue.Who, "effort", at, .5f, 3);
                Slam(world, at, .7f * s, false, cue.By, false); break;
            case "block": Play("shield", at, .6f + .4f * Min(1, s), 5, 70, priority: 3); if (s > .7f) Play("clash", at, .3f, 5, 60, priority: 1); break;
            case "clang": Play("clash", at, .8f, 5, 80, .86f, priority: 2); Play("rubble", at, .25f, 4, 30, 1.5f); break;
            case "thud": Play("thud", at, Math.Clamp(.45f + .4f * s, 0, 1), 6, 60, .9f, priority: 3, bus: _slams); Play("boom", at, .6f, 8, 90, .94f, priority: 3); Play("clash", at, .30f, 4, 60, .70f); Play("rubble", at, .22f, 4, 30, 1.35f); break;
            case "scrape": Play("draw", at, .30f + .3f * s, 4, 40, .8f, .12f); break;
            case "parry": Parry(at); Play("crack", at, .55f, 6, 70, 1.12f, priority: 5, bus: _slams); (_punch, _hangs) = (Max(_punch, .8f), _clock + 9); _music.Hush(.4f); Throat(cue.By, "hurt", at, .5f, 5); break;
            // Without a fighter it is a pillar that breaks.
            case "break" when cue.Who == null: goto case "collapse";
            case "break": Play("break", at, 1, 6, 100, priority: 5); Slam(world, at, 1.7f, false, cue.By, false); _music.Hush(.4f); Throat(cue.Who, "hurt", at, .8f, 6); break;
            case "hit":
                Play(kind == Body.Flesh ? "flesh" : "mail", at, .65f + .35f * Min(1, s) - .3f * Math.Clamp(s - 1, 0, 1), 5, 45, 1.05f - .12f * Min(1, s) - .07f * Math.Clamp(s - 1, 0, 1), priority: 4); if (kind != Body.Flesh) Play("flesh", at, .4f * Min(1.5f, s), 4, 25, priority: 2);
                // A blow with a whole body behind it is felt in the stomach.
                Slam(world, at, s, kind != Body.Flesh, cue.By); if (s > .7f || Chance(.6f, 1)) Throat(cue.Who, "hurt", at, .45f + .3f * Min(1.2f, s), 2);
                break;
            case "evade": Play("swing_shield", at, .35f, 4, 25, 1.15f); break;
            case "raise": Play("harness", at, .4f, 4, 22, 1.05f); break;
            case "charge": Play("harness", at, .45f, 4, 22, .9f); Play("inhale", at, .5f, 3, 18); break;
            case "seize": Play("mail", at, .7f, 5, 45, .9f, priority: 3); Throat(cue.Who, "hurt", at, .7f, 4); break;
            case "bite": Play("flesh", at, .9f, 4, 30, 1.15f, priority: 4); Throat(cue.Who, "hurt", at, .8f, 3); break;
            case "drain": Play("drink", at, .7f, 3, 25, .8f); break;
            case "step": Step(at, s, cue.Who); break;
            case "jump": Play("step_" + Rooms.Under(at), at, .6f, 4, 30, 1.1f); if (kind != Body.Flesh) Play("harness", at, .55f, 4, 30); if (Chance(.6f)) Throat(cue.Who, "effort", at, .4f); break;
            case "grab": Play("grab", at, Math.Clamp(.25f + .75f * s, 0, 1), 4, 30, priority: rank); if (s > .8f) Throat(cue.Who, "effort", at, .6f, 2); break;
            case "heave": Throat(cue.Who, "effort", at, .4f + .3f * s, 2); Play("harness", at, .7f, 4, 30, .92f); Play("mail", at, .25f, 4, 25, .85f); break;
            case "letgo": Play("grab", at, .4f, 4, 25, .8f); Play("harness", at, .4f, 4, 25); break;
            case "plunge": Play("plunge", at, kind == Body.Flesh ? .7f : 1, 8, 120, kind == Body.Flesh ? 1.15f : 1, priority: 6); break;
            // What the flask does.
            case "hurt": Throat(cue.Who, "hurt", at, Math.Clamp(.4f + .4f * s, 0, 1), 5); break;
            case "heal": Play("exhale", at + Vector3.UnitY * .5f, .55f, 4, 20, .9f); break;
            case "leap": Play("swing_shield", at, .7f, 4, 40, .85f); if (kind != Body.Flesh) Play("harness", at, .6f, 4, 30); break;
            case "land":
                Play("step_" + Rooms.Under(at), at, Math.Clamp(.5f + .6f * s, 0, 1), 4, 40, .82f);
                if (kind != Body.Flesh) { Play("harness", at, Math.Clamp(.4f + .5f * s, 0, 1), 4, 30, .9f); if (s > .6f) Play("mail", at, Math.Clamp(.35f * s, 0, 1), 4, 30, .8f); }
                if (s > .8f) Throat(cue.Who, "effort", at, .5f, 2);
                break;
            case "kneel": Play("step_" + Rooms.Under(at), at, 1, 4, 40, .75f); if (kind != Body.Flesh) Play("mail", at, .6f, 5, 50, .75f); Throat(cue.Who, "dying", at, .7f); break;
            case "death": Throat(cue.Who, "dying", at, .9f, 3); break;
            case "fall": Play(kind == Body.Flesh ? "step_dirt" : "fall", at, Math.Clamp(.5f + .5f * s, 0, 1), 5, 50, kind == Body.Flesh ? .7f : 1, priority: 2); if (kind == Body.Flesh) Play("flesh", at, .4f, 4, 30, .7f); break;
            case "drop": Play("clash", at, .45f, 4, 50, .92f); break;
            case "breath": Play("inhale", at, .8f, 3, 24, kind == Body.Knight && !hero ? .85f : 1); break;
            case "hiss": Play("hiss", at, Math.Clamp(.7f * s, 0, 1), 4, 40, priority: 2); break;
            case "shriek": case "wake": Play("shriek", at, Math.Clamp(.8f * s, 0, 1), 6, 90, priority: 4); break;
            case "groan": Play("moan", at, Math.Clamp(.8f * s, 0, 1), 4, 36); break;
            case "veil": Play("veil", at, .9f, 5, 45, priority: 4); break;
            case "wings": Play("cloak", at, .9f, 8, 120, priority: 5); Play("wings", at, .7f, 8, 120, priority: 4, delay: 8); break;
            case "whoosh": Play("swing_great", at, .6f, 5, 45, .78f, priority: 2); Play("gust", at, .25f, 5, 40, 1.3f); break;
            // The blade before the face: a little plate, and steel that is only touched.
            case "salute": Play("harness", at, .5f, 4, 30, .95f); Play("draw", at, .22f, 4, 35, 1.12f); break;
            case "reel": if (kind != Body.Flesh) Play("harness", at, Math.Clamp(.3f + .3f * s, 0, 1), 4, 28, .92f); break;
            case "roar": Play(kind == Body.Radu ? "radu_roar" : "lunge", at, 1, 10, 160, priority: 6); break;
            case "drink": Play("drink", at, .8f, 3, 25); break;

            case "rubble":
                // A pillar comes down in dozens of stones. The first ones are heard one by one, the rest is one rumble that lets the fight through.
                float busy = _stones * Pow(.978f, _clock - _stoneTick); (_stones, _stoneTick) = (busy + Min(1, s), _clock);
                Play("rubble", at, (.5f + .5f * Min(1, s)) / (1 + .45f * busy), 5 + 5 * s, 60 + 60 * s, 1.15f - .3f * Min(1.5f, s), priority: busy > 3 ? -1 : 2); break;
            case "bones": Play("bones", at, Math.Clamp(.22f + .6f * s, 0, 1), 3 + 3 * s, 20 + 25 * s, 1.08f - .16f * Min(1, s), .08f); break;
            // The furniture of the hall: a table or a board, what stood on it, a banner.
            case "timber": Play("timber", at, Math.Clamp(.35f + .6f * s, 0, 1), 5 + 3 * s, 45 + 40 * s, 1.18f - .22f * Min(1.4f, s), priority: 3); break;
            case "dishes": Play("dishes", at, Math.Clamp(.3f + .6f * s, 0, 1), 4 + 2 * s, 40 + 25 * s, 1.04f - .08f * Min(1, s), priority: 2); break;
            case "tear": Play("tear", at, Math.Clamp(.35f + .5f * s, 0, 1), 4, 40, 1.12f - .2f * Min(1.2f, s), priority: 2); if (s > .5f) Play("banner", at, .4f * s, 4, 40, .9f, delay: 24); break;
            case "ash": Play("ash", at, .85f, 5, 50, _show.Scene != null ? .84f : 1, priority: 4); break;
            case "collapse": Play("collapse", at, 1, 14, 200, 1.05f - .15f * Min(1.5f, s), priority: 7); Play("rubble", at, .8f, 10, 120, .85f, delay: 20); _music.Hush(.5f); break;
            case "glass": Play("glass", at, .9f, 8, 120, priority: 5); break;
            case "bell":
                // It swings on by itself for a while after somebody has pulled the rope.
                for (int i = 0; i < 6; i++) Play("bell", at, 1 - .14f * i, 30, 400, 1, .002f, 6, 1 + 156 * i, 2500);
                break;
            case "gate": if (s < 1) Play("portcullis", new(0, 3, Portcullis), 1, 14, 200, 1, 0, 7); break;
            case "door": case "hall-open": Play("door", cue.Name == "door" ? at : new(0, 3, ChapelNorth), 1, 9, 120, cue.Name == "door" ? 1 : .82f, .03f, 5); break;
            case "flame": Play("ignite", at, .8f, 5, 60, priority: 2); break;
            case "burn": (_burnTick, _burnAt) = (_clock, at); if (Chance(.04f, 2)) Play("radu_burning", at, .8f, 8, 90, priority: 4); break;
            case "howl": Play("howl", at + new Vector3(60, 40, -70), .9f, 50, 420, dull: 1400); break;
            // The flash is there at once, and the thunder needs its time. It is heard from as far as the ear can follow it.
            case "lightning":
                var toward = at - _ear; float away = toward.Length(); Play("thunder", _ear + toward * (Min(away, 60) / Max(away, 1)), 1, 80, 400, 1, .05f, 7, 1 + (int)(away / Storm.Thunder), 20000); break;
            case "bat": Play("bat", at, .8f, 4, 40); break;
            // Birds fly up, often several at once. They do not all start on the same beat, and only one has something to say about it.
            case "flutter":
                int bird = _clock - _birdTick > 90 ? 0 : _birds + 1; (_birds, _birdTick) = (bird, _clock); var up = (cue.Direction.LengthSquared() > .01f ? Vector3.Normalize(cue.Direction) * 2 : default) + Vector3.UnitY;
                Play("flutter", at + up, Math.Clamp(1.1f * s, 0, 1) / (1 + .2f * bird), 5, 55, 1, .09f, 1, bird == 0 ? 0 : 1 + 5 * bird % 23);
                if (bird == 0 && Chance(.55f, 4)) Play("raven", at + 6 * up, .7f, 10, 130, 1, .08f, 1, 34); break;
            case "wind": Play("gust", _ear + new Vector3(3, 2, -5), 1, 8, 60, .85f); break;
            case "draw": Play("draw", at, .8f, 4, 50); break;
            case "chisel": Play("chisel", at, .9f, 5, 60, priority: 5); break;

            case "voice": Speak(cue); break;
            case "rest": Stroke("rest"); Play("ignite", at, .5f, 4, 40, .8f); break;
            case "page": Touch("page", .7f); Stroke("page", .8f); break;
            case "died": Stroke("died", 1); _music.Rest(_clock, 4 * 60); break;
            case "menu-open": Touch("ui_open", .7f); break;
            case "menu-close": Touch("ui_close", .7f); break;
            case "menu-move": Touch("ui_move", .5f); break;
            case "menu-turn": Touch("ui_turn", .5f); break;
            case "menu-choose": Touch("ui_choose", .7f); break;
        }
    }

    // The body behind a blow. What makes it hard is the first instant, a dry crack over a deep thud, and that everything else
    // falls away while both bodies hang on the blade. When it comes free the armour gives way once more, and a great blow comes back from the walls.
    private void Slam(World world, Vector3 at, float force, bool plate, string? by, bool lands = true)
    {
        if (force < .6f) return; float weight = Min(1, (force - .6f) / 1.3f); int hangs = Hang(world, by);
        Play("thud", at, .6f + .4f * weight, 6, 75, 1.1f - .16f * weight, .05f, 6, bus: _slams); Play("crack", at, .42f + .5f * weight, 6, 70, 1.12f - .22f * weight, .06f, 6, bus: _slams);
        if (plate) Play("dent", at, .35f + .45f * weight, 5, 55, 1.1f - .16f * weight, .06f, 3);
        if (lands) { Play(plate ? "mail" : "flesh", at, .3f + .3f * weight, 5, 45, .84f - .08f * weight, .06f, 2, hangs); if (plate) Play("harness", at, .4f + .3f * weight, 5, 35, .85f, delay: hangs + 2); }
        if (weight > .7f) Play("boom", at, .55f + .45f * Min(1, (force - 1.5f) / .8f), 8, 110, 1.04f - .06f * Min(2.5f, force), .04f, 5, 1, bus: _slams);
        (_punch, _hangs) = (Max(_punch, .35f + .65f * weight), _clock + hangs); _music.Hush(1 - .6f * weight);
    }
    // For how many ticks both bodies hang on the blow of this fighter.
    private static int Hang(World world, string? by)
    {
        int hangs = 6; foreach (var who in world.Fighters) if (who.Id == by && who.Motion is { } move) foreach (var cut in move.Cuts) if (cut.From <= who.At + 1) hangs = cut.Stop; return hangs;
    }

    // Parries in a row play the first notes of the oath. Wait too long and the oath begins again.
    private void Parry(Vector3 at)
    {
        _parries = _clock - _parryTick > 9 * 60 ? 0 : _parries + 1; _parryTick = _clock;
        if (Takes.Get("parry", _parries % Math.Max(1, Takes.Count("parry"))) is { } clip) _now.Add(_rooms.Place(new(clip, at, 1, 7, 140) { Priority = 8 }, _ear));
    }

    // A line of the tale. It plays as a loop that is never allowed to come round, because then a pause holds it and a skipped scene ends it.
    private void Speak(in Cue cue)
    {
        if (cue.Who is not { } id || Said(id) is not { } clip) return;
        _says.RemoveAll(s => s.Id == id); _says.Add((id, 0, 1, cue.At + Vector3.UnitY * 1.7f)); if (Logs) Console.Error.WriteLine(FormattableString.Invariant($"cue {_clock} voice {Script.Lines[id].Spoken / 60f:F2} {id}"));
    }
    private static SoundClip? Said(string id, string how = "say_") => Takes.Get(how + id.Replace("-", ""));
    private void Talk()
    {
        if (_show.Paused) { if (_says.Count > 0) _spokenUntil++; return; }
        for (int i = _says.Count - 1; i >= 0; i--)
        {
            var now = _says[i]; var line = Script.Lines[now.Id]; int left = line.Spoken - ++now.At; if (left > 0) _spokenUntil = _clock + left + 12;
            // The last word may ring on, but a line that was cut short is over.
            if (left > 0 ? _show.Line != now.Id : line.Told && _show.Scene == null) now.Volume -= .1f;
            if (now.Volume <= 0 || left < (line.Told ? -190 : 0)) _says.RemoveAt(i); else _says[i] = now;
        }
    }
    private void Voices(AudioLoops loops)
    {
        if (!_show.Paused) foreach (var (id, at, volume, from) in _says) if (Said(id) is { } clip) Voice(loops, clip, Script.Lines[id], at, volume, from);
    }
    private void Voice(AudioLoops loops, SoundClip clip, Line line, int at, float volume, Vector3 from)
    {
        string id = line.Id; void Add(string key, SpatialSound sound) => loops.Add($"{key}-{id}", (sound.Position == null || sound.Bus != null ? sound : _rooms.Place(sound, _ear)) with { StartOffset = at / 60f });
        string who = line.Who, word = id[..id.IndexOf('-')]; bool near = word is "hall" or "duel" or "pillars" or "dawn" or "kneel" or "sun";
        // The knight tells the beginning and the end. That is nowhere in the castle, only close to the ear.
        if (line.Told) { Add("say", new(clip, null, .95f * volume, Group: AudioGroup.Dialogue)); return; }
        // A voice across the yard is heard from where it stands, and a little closer than it is, as in a film.
        if (who != Script.Radu || near) { Add("say", new(clip, null, .80f * volume, Group: AudioGroup.Dialogue)); Add("there", new(clip, from, .50f * volume, 13, 100, AudioGroup.Dialogue)); }
        // Until the knight stands before him Radu speaks from every wall at once: close for the words, and without a voice from the stone.
        else Add("say", new(clip, null, .85f * volume, Group: AudioGroup.Dialogue));
        if (who == Script.Radu && Said(id, "wall_") is { } stone)
            for (int side = -1; side <= 1; side += 2) if (side < 0 || !near) Add(side < 0 ? "left" : "right", new(stone, near ? null : _ear + new Vector3(side * 5, 2, side), (near ? .16f : .40f) * volume, 5, 40, AudioGroup.Dialogue, side < 0 ? 1 : .985f) { Bus = _walls.Name });
    }

    private void Step(Vector3 at, float strength, string? who)
    {
        bool hero = who is null or "hero", bare = Of(who, "strigoi"); var kind = Kind(who); float volume = (hero ? .62f : bare ? .35f : .5f) * (.45f + .55f * Min(1.2f, strength));
        Play("step_" + Rooms.Under(at), at, volume, 4, 28, kind == Body.Radu ? .84f : bare ? 1.35f : kind == Body.Flesh ? 1.12f : hero ? .93f : 1, .06f, dull: 3500);
        // A slow step has two parts, first the heel and then the sole.
        if (hero && strength < .85f) Play("step_" + Rooms.Under(at), at, volume * .45f, 4, 28, 1.12f, .07f, dull: 3000, delay: 6);
        // The knight is a big man in full plate, and the ground knows it.
        if (kind != Body.Flesh && Vector3.Distance(at, _ear) < 14) Play("tread", at, volume * (hero ? 1.1f : .7f), 4, 26, kind == Body.Radu ? .9f : 1, .07f, dull: 3000);
        // Radu wears no plates but feathers of black steel, and they whisper.
        if (kind == Body.Radu) Play("feathers", at + Vector3.UnitY, .4f + .5f * volume, 4, 26, 1, .08f, dull: 4500); else if (kind != Body.Flesh) Play("harness", at, volume * .5f, 4, 24, 1, .08f, dull: 4000);
        if (hero) _stepTick = _clock;
    }

    // Until the fighter says when its feet land, count the way.
    private void Walk(World world)
    {
        var hero = world.Hero; float way = new Vector2(hero.Feet.X - hero.Before.X, hero.Feet.Z - hero.Before.Z).Length();
        if (_clock - _stepTick < 180 && _stride < 0 || way < .004f) return;
        _stride = Max(0, _stride) + way; float speed = way * 60, length = speed > 5 ? 1.7f : speed > 2.5f ? 1.25f : .74f;
        if (_stride < length) return;
        int before = _stepTick; Step(hero.Feet, Min(1, .35f + speed * .11f), "hero"); (_stepTick, _stride) = (before, 0);
    }

    // A spent knight pants behind the visor, and close to death his heart is louder than the fight.
    private void Live(World world)
    {
        var hero = world.Hero; if (!hero.Alive || _show.Scene != null) return; float tired = 1 - hero.Stamina / hero.StaminaMost, hurt = 1 - hero.Health / hero.HealthMost; var mouth = hero.Joint(Rig.Head).Position;
        float labour = Max(tired > .55f ? tired : 0, hurt > .65f ? .6f * hurt : 0);
        if (labour > 0 && _clock - _breathTick > (_breathesIn ? 30 : 38) - 10 * labour) { Play(_breathesIn ? "inhale" : "exhale", mouth, .3f + .45f * labour, 4, 20, vary: .04f); (_breathTick, _breathesIn) = (_clock, !_breathesIn); }
        if (hurt > .72f && _clock - _heartTick > 62 - 24 * hurt) { _heartTick = _clock; if (Takes.Get("heart") is { } heart) _now.Add(new(heart, null, Math.Clamp((hurt - .6f) * 2, 0, .8f)) { Priority = 6 }); }
    }

    // ---------------------------------------------------------------- listening to it all

    private static readonly bool Audition = Environment.GetEnvironmentVariable("OATH_SOUND") is "audition", Dry = Environment.GetEnvironmentVariable("OATH_SOUND") is "dry", Logs = Environment.GetEnvironmentVariable("OATH_SOUND") is "log";
    private string _told = "";
    // One line for every change: the time, what plays, how hot the fight is and where the ear is.
    private void Tell(World world)
    {
        string now = $"{_music.Name ?? "-"} {(_show.Scene != null ? "scene " + _show.Scene : "")} {_rooms.At(_ear) ?? "open"} {(_fight > .75f ? "blows" : _fight > .3f ? "eyes" : "calm")} {_duel}"; if (now == _told) return;
        _told = now; Console.Error.WriteLine($"sound {_clock / 60f,7:F1} s  {now}  health {world.Hero.Health:F0}  playing {_now.Count}");
    }
    private static readonly (string Name, float Strength, string Who, int Wait)[] Tour =
    [
        ("swing", .4f, "hero", 40), ("swing", .5f, "hero", 40), ("swing", .5f, "hero", 40), ("swing", 1, "hero", 55), ("swing", 1.5f, "brother", 60), ("swing", .5f, "strigoi", 45), ("swing", 1.5f, "radu", 70),
        ("clash", .4f, "hero", 45), ("clash", .5f, "hero", 45), ("clash", .5f, "hero", 45), ("clash", 1, "hero", 70), ("clash", 1, "hero", 80), ("block", .5f, "hero", 50), ("block", 1, "hero", 70),
        ("parry", 1, "hero", 80), ("parry", 1, "hero", 80), ("parry", 1, "hero", 80), ("parry", 1, "hero", 80), ("parry", 1, "hero", 140), ("break", 1, "brother", 110), ("hit", .5f, "thrall", 45), ("hit", 1, "thrall", 45), ("hit", .5f, "brother", 45), ("hit", 1, "hero", 70), ("bash", 1, "hero", 50),
        ("step", .5f, "hero", 30), ("step", .5f, "hero", 30), ("step", 1, "hero", 24), ("step", 1, "hero", 24), ("land", 1, "hero", 60), ("jump", 1, "hero", 40), ("grab", 1, "hero", 40), ("grab", .3f, "hero", 30), ("grab", .3f, "hero", 30), ("heave", 1, "hero", 60), ("letgo", .6f, "hero", 40), ("hurt", 1, "hero", 70), ("plunge", 1, "hero", 150), ("heal", 1, "hero", 60), ("bones", .2f, "hero", 40), ("bones", .6f, "hero", 50), ("bones", 1, "hero", 70), ("ash", 1, "strigoi1", 220), ("timber", .4f, "", 110), ("timber", 1, "", 130), ("dishes", .6f, "", 130), ("flutter", .8f, "", 120), ("flutter", .8f, "", 6), ("flutter", .8f, "", 140), ("tear", .4f, "", 80), ("tear", 1, "", 110),
        ("fall", 1, "brother", 110), ("rubble", .5f, "", 120), ("rubble", 1.4f, "", 160),
    ];
    private void Demonstrate(World world)
    {
        int at = 30; foreach (var (name, strength, who, wait) in Tour) { if (_clock == at) Hear(world, new(name, world.Hero.Feet + new Vector3(0, 1.2f, -1), default, strength, who)); at += wait; }
    }
}
