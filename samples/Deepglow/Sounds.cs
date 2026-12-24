using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

public sealed partial class ProjectGame
{
    // Everything that rings stays in F sharp minor, like the music.
    private static readonly int[] Scale5 = [0, 3, 5, 7, 10, 12, 15, 17, 19, 22, 24, 27, 29];
    // What turns the recorded bell and chime into F sharp.
    private const float Bell = .5994f, Chime = 1.186f;
    private readonly List<SpatialSound> _heard = [];
    private readonly Takes _takes = new();
    private AudioEnvironment? _rooms;

    private AudioEnvironment Rooms()
    {
        var a = new AudioEnvironment(Audio) { Blend = 2.5f, WallOcclusion = .8f, PortalLoss = .12f };
        var shaft = a.AddRoom("shaft", new(-3, 4.6f, -3), new(3, 60, 3), new(.7f, .35f, .3f));
        var station = a.AddRoom("station", new(-8, -2, -12), new(14, 9, 5), new(.55f, .45f, .22f));
        var tunnel = a.AddRoom("tunnel", new(-4, -5, -30), new(6, 5, -12), new(.45f, .5f, .24f));
        var hall = a.AddRoom("hall", new(-22, -12, -65), new(21, 22, -30), new(.97f, .22f, .42f));
        var garden = a.AddRoom("garden", new(-46, -6, -50), new(-22, 9, -28), new(.5f, .75f, .2f));
        var gallery = a.AddRoom("gallery", new(21, -1, -56), new(36, 13, -25), new(.7f, .3f, .32f));
        var down = a.AddRoom("descent", new(4, -12, -80), new(18, 2, -65), new(.5f, .4f, .28f));
        var deep = a.AddRoom("deep", new(-18, -20, -95), new(4, -2, -68), new(.9f, .28f, .42f));
        a.AddPortal("shaft", new(0, 5, 0), shaft, station);
        a.AddPortal("mouth", new(0, 1.7f, -12), station, tunnel);
        a.AddPortal("hall", new(0, 0, -30), tunnel, hall);
        a.AddPortal("garden", new(-22, 0, -39.5f), hall, garden);
        a.AddPortal("gallery", new(20.5f, 1.5f, -29), hall, gallery);
        a.AddPortal("descent", new(8, -1, -64.5f), hall, down);
        a.AddPortal("deep", new(4.5f, -11.5f, -80), down, deep);
        return a;
    }

    public override AudioListener Listener => new(Eye, Vector3.Normalize(Vector3.Cross(Direction(_yaw, 0), Vector3.UnitY)));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "sound" && int.TryParse(item.ObjectId, out int i) && i < _heard.Count ? _heard[i] : null;
    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "blast" => new(1, .8f, 420), "dig" or "clink" or "ring" or "vein" => new(.25f, .45f, 70), "shatter" => new(.35f, .6f, 130), "placed" => new(.5f, .3f, 260), "arrive" or "lever" => new(.6f, .2f, 380), _ => null
    };

    private void Listen()
    {
        (_rooms ??= Rooms()).Update(Eye);
        // Water falls from the roof now and then.
        if (_phase == Phase.Play && Tick % 47 == 0)
        {
            float a = SeededNoise.At(Tick, 1, 0, 9) * 2 - 1, b = SeededNoise.At(Tick, 2, 0, 9) * 2 - 1;
            var at = Cave.Lake + new Vector3(a * 10, 0, b * 9);
            Lake.Ripples!.Splash(new(at.X, at.Z), .18f, .07f);
            if (Length(at - Eye) < 34) Play("drop", at, .35f + .3f * SeededNoise.At(Tick, 3, 0, 9), 3, 45, .75f + .5f * SeededNoise.At(Tick, 4, 0, 9));
        }
        for (int i = 0; i < _heard.Count; i++) Emit(new("sound", i.ToString()));
    }

    
    private static float Tone(int step) => MathF.Pow(2, Scale5[Math.Clamp(step, 0, Scale5.Length - 1)] / 12f);

    private void Play(string family, Vector3 at, float volume, float near = 1.6f, float range = 34, float pitch = 1, float vary = .05f, int priority = 0)
    {
        if (_heard.Count >= 14 || _takes.Next(family) is not var (clip, chance)) return;
        _heard.Add(_rooms!.Place(new(clip, at, Math.Clamp(volume, 0, 1), near, range, Pitch: Math.Clamp(pitch * (1 + vary * (chance * 2 - 1)), .2f, 4)) { Priority = priority, DistanceLowPass = 7000 }, Eye));
    }

    private void Own(string family, float volume, float pitch = 1, float vary = .05f)
    {
        if (_heard.Count < 14 && _takes.Next(family) is var (clip, chance)) _heard.Add(new(clip, null, Math.Clamp(volume, 0, 1), Pitch: pitch * (1 + vary * (chance * 2 - 1))) { Priority = 4 });
    }

    /// <summary>Something happened that can be heard.</summary>
    private void Say(string kind, Vector3 at, float size = 1, int id = 0)
    {
        _rooms ??= Rooms();
        Emit(new(kind, id.ToString()));
        switch (kind)
        {
            case "swing": Own("swing", .3f, .95f, .1f); break;
            case "dig":
                Play("pick", at, .8f, pitch: .92f, vary: .08f, priority: 4);
                Play("crumble", at, .75f, pitch: .95f, vary: .1f, priority: 3);
                if (_swings % 3 == 0) Play("pebbles", at, .35f, vary: .12f);
                break;
            case "vein":
                Play("pick", at, .75f, pitch: 1.05f, vary: .06f, priority: 4);
                Play("crumble", at, .6f, pitch: 1.1f, vary: .1f, priority: 3);
                Play("glass", at, .3f, pitch: 1.1f, vary: .12f);
                break;
            case "clink": Play("pickhall", at, .75f, pitch: 1.12f, vary: .06f, priority: 4); break;
            case "ring":
                Play("pick", at, .5f, pitch: 1.25f, vary: .06f, priority: 4);
                Play("bell", at, .55f, 2.2f, 45, Bell * (size > 1.4f ? .5f : 1) * Tone(id * 2 - 2), 0, 4);
                Play("glass", at, .35f, pitch: 1.1f, vary: .1f);
                break;
            case "shatter":
                Play("shatter", at, .9f, 2.5f, 50, size > 1.4f ? .78f : 1.02f, .07f, 5);
                Play("chime", at, .5f, 3, 55, Chime * (size > 1.4f ? .5946f : 1), 0, 3);
                if (size > 1.4f) Play("boom", at, .35f, 3, 50, 1.4f);
                break;
            case "collect": Own("bell", .15f, Bell * Tone(Math.Min(id, 10)), .003f); break;
            case "knock": Play("land", at, .6f, pitch: 1.2f, vary: .1f); Play("stone", at, .25f, pitch: 1.3f); break;
            case "put": Play("stone", at, .55f, vary: .12f, priority: 3); Play("pebbles", at, .3f, pitch: .9f); break;
            case "empty": Own("latch", .16f, 1.5f); break;
            case "light": Own("cloth", .3f); break;
            case "blast":
                Play("blast", at, 1, 7, 120, .94f, .04f, 7);
                Play("boom", at, .85f, 9, 140, .8f, .04f, 6);
                Play("slide", at, .7f, 5, 60, .9f, .08f, 5);
                Play("debris", at, .8f, 5, 60, 1, .05f, 5);
                break;
            case "step": Play("step", at, .24f * size, 1.6f, 20, size > 1 ? 1.04f : .95f, .09f, 3); break;
            case "deck": Play("step", at, .22f * size, pitch: .7f, vary: .08f, priority: 3); Play("land", at, .12f * size, pitch: .8f, vary: .1f); break;
            case "splash": Play("splash", at, .32f * MathF.Min(size, 2), 1.6f, 26, .95f, .1f, 3); break;
            case "land": Own("land", MathF.Min(.7f, size * .07f), .9f, .08f); Play("step", at, .4f, pitch: .85f); break;
            case "heart": Own("chime", .55f, Chime, 0); Play("song", at, .5f, 2, 30); break;
            case "placed": Play("latch", at, .7f, 2.5f, 40, .9f, 0, 5); Play("chime", at, .75f, 4, 60, Chime * id switch { 1 => .749f, 2 => .8909f, _ => 1 }, 0, 5); if (id == 3) Play("clank", at, .5f, 3, 50, .8f); break;
            case "box": Play("latch", at, .5f, pitch: 1.1f); Own("cloth", .3f); break;
            case "lever": Play("clank", at, .8f, 3, 50, .9f, 0, 5); Play("lurch", at, .8f, 3, 50, 1, 0, 5); break;
            case "arrive": Play("lurch", at, .7f, 3, 50, .95f, 0, 5); Play("clank", at, .6f, 3, 50, .8f, 0, 5); break;
        }
    }

    public override void Loops(AudioLoops loops)
    {
        if (_rooms == null) return;
        void Flat(string name, float volume, AudioGroup group, float pitch = 1) { if (volume > .002f && Takes.Get(name) is { } clip) loops.Add(name, new(clip, null, Math.Clamp(volume, 0, 1), Group: group, Pitch: pitch)); }
        float rides = _phase switch { Phase.Ride => MathF.Min(1, Since / 40f) * Math.Clamp((RideTicks - Since) / 60f, 0, 1), Phase.Leave => Math.Clamp((Since - 40) / 60f, 0, 1), Phase.Over => Math.Clamp(1 - Since / 700f, .0f, 1), _ => 0 };
        float speed = MathF.Abs(_deckY - _deckBefore) * TicksPerSecond;
        Flat("motor", .5f * rides, AudioGroup.Ambience, .75f + .06f * speed);
        Flat("cave", .8f, AudioGroup.Ambience);
        Flat("music", _phase == Phase.Ride ? .5f * Math.Clamp(Since / 300f, 0, 1) : .5f, AudioGroup.Music);
        // The hearts sing, and louder the nearer they are.
        for (int i = 0; i < Hearts.Length; i++)
            if (Hearts[i].State == HeartState.Resting && Length(Hearts[i].At - Eye) < 24 && Takes.Get("song") is { } song)
                loops.Add($"heart-{i}", _rooms.Place(new(song, Hearts[i].At, .55f, 1.6f, 24, AudioGroup.Ambience, i switch { 0 => .5f, 1 => .749f, _ => .5946f }), Eye));
        if (Carried > 0 && Takes.Get("song") is { } hum) loops.Add("carried", new(hum, null, .035f * Carried, Group: AudioGroup.Ambience, Pitch: .5f));
        for (int i = 0; i < _sticks.Count; i++)
            if (Takes.Get("fuse") is { } fuse) loops.Add($"fuse-{_sticks[i].Born}", _rooms.Place(new(fuse, _sticks[i].Now, .8f, 1.6f, 26), Eye));
    }
}
