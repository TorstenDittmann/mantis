using System.Numerics;
using Mantis.Game;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Turns what happens into sound. Every tick it reads the world and the cues, and lists the sounds that start now. It
/// changes nothing in the world, so a run is the same with and without it.
/// <para>Cues it knows, with strength from 0 to 1 and beyond, and who for the one who does it or, in hit, block and fall, takes it:</para>
/// <list type="bullet">
/// <item>swing, clash (blade on blade), block (blade on a shield), parry, break (a guard gives way), hit, bash</item>
/// <item>step, land, slide, fall, roar, breath, drink</item>
/// <item>bell, gate, door, rubble, flame, howl, bat</item>
/// </list>
/// Set OATH_SOUND=audition to hear every cue one after another.
/// </summary>
internal sealed class Soundscape
{
    private readonly Takes _takes = new();
    private readonly Rooms _rooms;
    private readonly AudioMixer _mixer;
    private readonly List<SpatialSound> _now = [];
    private readonly List<(int Tick, SpatialSound Sound)> _later = [];
    private Vector3 _ear;
    private int _parries, _parryTick, _stepTick;
    private float _stride;

    public Soundscape(AudioMixer mixer)
    {
        _mixer = mixer; _rooms = new(mixer);
        mixer.MasterVolume = .9f; mixer.VoiceLimit = 96;
        // Blows that land together share the room instead of clipping.
        mixer.Bus(AudioGroup.Effects).Effects.Add(new Compressor { Threshold = -11, Ratio = 3, Attack = .004f, Release = .12f, Knee = 8 });
    }

    /// <summary>The sounds that start in this tick.</summary>
    public IReadOnlyList<SpatialSound> Now => _now;
    public Rooms Rooms => _rooms;

    public void Reset(World world)
    {
        _takes.Reset(); _rooms.Reset(); _now.Clear(); _later.Clear(); (_parries, _parryTick, _stepTick, _stride) = (0, -9999, -9999, 0);
    }

    /// <summary>Call once a tick, after the world and the camera moved. The ear is where the camera stands.</summary>
    public void Tick(World world, Vector3 ear)
    {
        _ear = ear; _now.Clear(); _rooms.Update(world, ear);
        for (int i = _later.Count - 1; i >= 0; i--) if (_later[i].Tick <= world.Tick) { _now.Add(_rooms.Place(_later[i].Sound, ear)); _later.RemoveAt(i); }
        foreach (var cue in world.Cues) Hear(world, cue);
        Walk(world);
        if (Audition) Demonstrate(world);
    }

    public void Loops(World world, AudioLoops loops) { }

    // ---------------------------------------------------------------- playing

    /// <summary>Play the next take of a family at a place. Reach is the distance up to which it keeps its full strength.</summary>
    private void Play(World world, string family, Vector3 at, float volume = 1, float reach = 4, float far = 60, float pitch = 1, float vary = .05f, int priority = 0, int delay = 0, float dull = 5000)
    {
        if (volume <= .001f || _takes.Next(family) is not var (clip, chance)) return;
        var sound = new SpatialSound(clip, at, Min(1, volume), reach, far, Pitch: pitch * Pow(1 + vary, 2 * chance - 1)) { Priority = priority, DistanceLowPass = dull };
        if (delay > 0) _later.Add((world.Tick + delay, sound)); else _now.Add(_rooms.Place(sound, _ear));
    }

    private enum Body { Knight, Flesh, Radu }
    private static Body Kind(string? who) => who is null || who.StartsWith("hero", StringComparison.Ordinal) || who.StartsWith("brother", StringComparison.Ordinal) ? Body.Knight : who.StartsWith("radu", StringComparison.Ordinal) ? Body.Radu : Body.Flesh;

    private void Hear(World world, in Cue cue)
    {
        float s = cue.Strength; var at = cue.At; var kind = Kind(cue.Who); bool hero = cue.Who is null or "hero"; int rank = hero ? 2 : 1;
        switch (cue.Name)
        {
            case "swing":
                bool claw = cue.Who?.StartsWith("strigoi", StringComparison.Ordinal) is true;
                string blade = claw ? "swing_claw" : s > 1.3f || kind == Body.Radu ? "swing_great" : s > .7f ? "swing_heavy" : "swing_light";
                Play(world, blade, at, .5f + .4f * Min(1, s), 4, 40, priority: rank, vary: .07f); if (!claw && kind != Body.Flesh) Play(world, "harness", at, .30f, 4, 25);
                break;
            case "bash": Play(world, "swing_shield", at, .8f, 4, 40, priority: rank); Play(world, "harness", at, .45f, 4, 25); break;
            case "clash": Play(world, s > .75f ? "clash_heavy" : "clash", at, .55f + .4f * Min(1, s), 5, 90, priority: 3); break;
            case "block": Play(world, "shield", at, .6f + .4f * Min(1, s), 5, 70, priority: 3); if (s > .7f) Play(world, "clash", at, .3f, 5, 60, priority: 1); break;
            case "parry": Parry(world, at); break;
            case "break": Play(world, "break", at, 1, 6, 100, priority: 5); break;
            case "hit":
                Play(world, kind == Body.Flesh ? "flesh" : "mail", at, .65f + .35f * Min(1, s), 5, 45, priority: 4, pitch: 1.05f - .12f * Min(1, s)); if (kind != Body.Flesh) Play(world, "flesh", at, .4f * s, 4, 25, priority: 2);
                break;
            case "step": Step(world, at, s, cue.Who); break;
            case "land": Play(world, "step_" + Rooms.Under(at), at, 1, 4, 40, pitch: .82f); Play(world, "harness", at, .8f, 4, 30, pitch: .9f); if (s > .6f) Play(world, "mail", at, .35f * s, 4, 30, pitch: .8f); break;
            case "fall": Play(world, kind == Body.Flesh ? "step_dirt" : "fall", at, 1, 5, 50, pitch: kind == Body.Flesh ? .7f : 1, priority: 2); break;
            case "bones": Play(world, "rubble", at, .10f + .30f * Min(1, s), 3 + 4 * s, 20 + 25 * s, pitch: 1.9f, priority: 1); break;
            case "rubble": Play(world, "rubble", at, .5f + .5f * Min(1, s), 5 + 5 * s, 60 + 60 * s, pitch: 1.15f - .3f * Min(1.5f, s), priority: 2); break;
        }
    }

    // Parries in a row play the first notes of the oath. Wait too long and the oath begins again.
    private void Parry(World world, Vector3 at)
    {
        _parries = world.Tick - _parryTick > 9 * 60 ? 0 : _parries + 1; _parryTick = world.Tick;
        if (Takes.Get("parry", _parries % Math.Max(1, Takes.Count("parry"))) is { } clip) _now.Add(_rooms.Place(new(clip, at, 1, 7, 140) { Priority = 8 }, _ear));
    }

    private void Step(World world, Vector3 at, float strength, string? who)
    {
        bool hero = who is null or "hero"; var kind = Kind(who); float volume = (hero ? .62f : .5f) * (.45f + .55f * Min(1.2f, strength));
        Play(world, "step_" + Rooms.Under(at), at, volume, 4, 28, pitch: kind == Body.Radu ? .84f : kind == Body.Flesh ? 1.12f : 1, vary: .06f, dull: 3500);
        if (kind != Body.Flesh) Play(world, "harness", at, volume * .75f, 4, 24, pitch: kind == Body.Radu ? .88f : 1, vary: .08f, dull: 4000);
        if (hero) _stepTick = world.Tick;
    }

    // Until the fighter says when its feet land, count the way.
    private void Walk(World world)
    {
        var hero = world.Hero; float way = new Vector2(hero.Feet.X - hero.Before.X, hero.Feet.Z - hero.Before.Z).Length();
        if (world.Tick - _stepTick < 180 && _stride < 0 || way < .004f) return;
        _stride = Max(0, _stride) + way; float speed = way * 60, length = speed > 5 ? 1.7f : speed > 2.5f ? 1.25f : .74f;
        if (_stride < length) return;
        int before = _stepTick; Step(world, hero.Feet, Min(1, .35f + speed * .11f), "hero"); (_stepTick, _stride) = (before, 0);
    }

    // ---------------------------------------------------------------- listening to it all

    private static readonly bool Audition = Environment.GetEnvironmentVariable("OATH_SOUND") is "audition";
    private static readonly (string Name, float Strength, string Who, int Wait)[] Tour =
    [
        ("swing", .4f, "hero", 40), ("swing", .5f, "hero", 40), ("swing", .5f, "hero", 40), ("swing", 1, "hero", 55), ("swing", 1.5f, "brother", 60), ("swing", .5f, "strigoi", 45), ("swing", 1.5f, "radu", 70),
        ("clash", .4f, "hero", 45), ("clash", .5f, "hero", 45), ("clash", .5f, "hero", 45), ("clash", 1, "hero", 70), ("clash", 1, "hero", 80), ("block", .5f, "hero", 50), ("block", 1, "hero", 70),
        ("parry", 1, "hero", 80), ("parry", 1, "hero", 80), ("parry", 1, "hero", 80), ("parry", 1, "hero", 80), ("parry", 1, "hero", 140), ("break", 1, "brother", 110), ("hit", .5f, "thrall", 45), ("hit", 1, "thrall", 45), ("hit", .5f, "brother", 45), ("hit", 1, "hero", 70), ("bash", 1, "hero", 50),
        ("step", .5f, "hero", 30), ("step", .5f, "hero", 30), ("step", 1, "hero", 24), ("step", 1, "hero", 24), ("land", 1, "hero", 60), ("fall", 1, "brother", 110), ("rubble", .5f, "", 120), ("rubble", 1.4f, "", 160),
    ];
    private void Demonstrate(World world)
    {
        int at = 30; foreach (var (name, strength, who, wait) in Tour) { if (world.Tick == at) Hear(world, new(name, world.Hero.Feet + new Vector3(0, 1.2f, -1), default, strength, who)); at += wait; }
    }
}
