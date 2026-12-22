using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// An 18-second walk from a windy courtyard through an archway into a stone hall where an organ plays, then
/// to a side door. A voice murmurs behind the door, muffled by the wall until the door swings open. The
/// organ and the voice stream from Ogg Vorbis recordings. <see cref="AudioEnvironment"/> blends the hall's
/// reverb in as the listener crosses the arch and occludes every source by the walls and portals between it
/// and the listener.
/// </summary>
public sealed class ProjectGame : Game
{
    public const int Length = 1080, DoorStart = 600, DoorOpen = 660, StepEvery = 30;

    // Metres, Y up. The hall runs from the arch at z = 6 to its back wall at z = -14. The vestry opens off its east wall.
    public static readonly Vector3 Arch = new(0, 1.8f, 6), Door = new(6, 1.1f, -7);
    public static readonly Vector3 Organ = new(0, 4, -12.5f), Speaker = new(9.4f, 1.6f, -7), Wind = new(0, 4, 17),
        Fountain = new(3.2f, .6f, 12);

    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly SoundClip Music = Files.Sound("organ"), Voice = Files.Sound("voice");
    private static readonly SoundClip Gust = SoundClip.Hum(2000, 30, noise: .85f, volume: .14f);
    private static readonly SoundClip Water = SoundClip.Hum(1200, 52, noise: .95f, volume: .1f);
    private static readonly SoundClip Footstep = SoundClip.Sweep(70, 150, 110, .8f, .16f);
    private static readonly SoundClip Latch = SoundClip.Sweep(140, 380, 160, .35f, .2f);
    private static readonly SoundClip Creak = SoundClip.Sweep(520, 210, 330, .25f, .12f);

    private readonly AudioEnvironment _acoustics;
    private readonly AcousticRoom _hall, _vestry;
    private readonly AcousticPortal _arch, _door;
    private Walk.Pose _pose;
    private Cloister? _view;

    public ProjectGame()
    {
        // Music and dialogue pass through the acoustics bus with the effects. The master limiter still guards the mix.
        Audio[AudioGroup.Music] = .8f;
        Audio[AudioGroup.Ambience] = .7f;
        // The reverb changes over the 2.5 metres around each wall, about a second of walking.
        _acoustics = new AudioEnvironment(Audio) { Blend = 2.5f };
        _hall = _acoustics.AddRoom("hall", new(-6, 0, -14), new(6, 8, 6), RoomAcoustics.Hall);
        _vestry = _acoustics.AddRoom("vestry", new(6, 0, -10), new(11, 3.5f, -4), RoomAcoustics.Room);
        _arch = _acoustics.AddPortal("arch", Arch, _hall);
        _door = _acoustics.AddPortal("door", Door, _vestry, _hall, open: 0);
    }

    public override string Title => "Cloister";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    /// <summary>How far the vestry door has swung, from 0 to 1.</summary>
    public static float Swing(float tick)
    {
        float t = Math.Clamp((tick - DoorStart) / (float)(DoorOpen - DoorStart), 0, 1);
        return t * t * (3 - 2 * t);
    }

    protected override void OnReset() => Settle();

    protected override void OnTick(GameInput input)
    {
        var before = _pose.Feet;
        Settle();
        if (Tick == DoorStart) Emit(new("latch", "door"));
        if (Tick == DoorStart + 4) Emit(new("creak", "door"));
        if (Tick % StepEvery == 0 && Vector3.Distance(before, _pose.Feet) > .01f) Emit(new("step", "listener"));
    }

    // The door, the listener and the reverb are all functions of the tick.
    private void Settle()
    {
        _pose = Walk.At(Tick);
        _door.Open = Swing(Tick);
        _acoustics.Update(_pose.Eye);
    }

    public override AudioListener Listener => new(_pose.Eye, _pose.Right);

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "step" => Place(new(Footstep, _pose.Feet, Volume: .7f, ReferenceDistance: 1, MaxDistance: 30, Pitch: Tick / StepEvery % 2 == 0 ? 1 : .92f)),
        "latch" => Place(new(Latch, Door, Volume: .9f, ReferenceDistance: 1.5f, MaxDistance: 40)),
        "creak" => Place(new(Creak, Door, Volume: .6f, ReferenceDistance: 1.5f, MaxDistance: 40)),
        _ => base.SpatialSoundFor(item)
    };

    public override void Loops(AudioLoops loops)
    {
        loops.Add("organ", Place(new(Music, Organ, Volume: .8f, ReferenceDistance: 6, MaxDistance: 70, Group: AudioGroup.Music)
        {
            Priority = 5, DistanceLowPass = 5000
        }));
        loops.Add("voice", Place(new(Voice, Speaker, Volume: 1, ReferenceDistance: 1.5f, MaxDistance: 30, Group: AudioGroup.Dialogue)
        {
            Priority = 10
        }));
        loops.Add("wind", Place(new(Gust, Wind, Volume: .9f, ReferenceDistance: 9, MaxDistance: 70, Group: AudioGroup.Ambience)
        {
            DistanceLowPass = 3000
        }));
        loops.Add("fountain", Place(new(Water, Fountain, Volume: .7f, ReferenceDistance: 1.5f, MaxDistance: 25, Group: AudioGroup.Ambience)));
    }

    private SpatialSound Place(SpatialSound sound) => _acoustics.Place(sound, _pose.Eye);

    private static float Q(float n) => Round(n, 3);

    private JsonObject Heard(Vector3 source)
    {
        var path = _acoustics.Trace(source, _pose.Eye);
        return new()
        {
            ["portals"] = path.Portals, ["transmission"] = Q(path.Transmission), ["distance"] = Q(path.Distance),
            ["occlusion"] = Q(path.Occlusion)
        };
    }

    public override JsonObject State => new()
    {
        ["listener"] = new JsonObject
        {
            ["x"] = Q(_pose.Eye.X), ["z"] = Q(_pose.Eye.Z), ["room"] = _acoustics.RoomAt(_pose.Eye)?.Name ?? "outdoors"
        },
        ["reverb"] = new JsonObject
        {
            ["roomSize"] = Q(_acoustics.Current.RoomSize), ["damping"] = Q(_acoustics.Current.Damping), ["wet"] = Q(_acoustics.Current.Wet)
        },
        ["door"] = new JsonObject { ["open"] = Q(_door.Open) },
        ["streamed"] = new JsonObject { ["organ"] = Music.Streamed, ["voice"] = Voice.Streamed },
        ["organ"] = Heard(Organ), ["voice"] = Heard(Speaker), ["wind"] = Heard(Wind)
    };

    // Sunlight through the arch and the lamps' bounces. Run `mantis bake` after moving a wall, a lamp or the sun.
    public override IEnumerable<LightBake> LightBakes() => [(_view ??= new()).Bake()];

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(Walk.At((float)TickAt(blend)), Swing((float)TickAt(blend)), aspect);
}

/// <summary>The listener's route: keyframes eased one into the next.</summary>
public static class Walk
{
    public readonly record struct Pose(Vector3 Feet, float Yaw)
    {
        public Vector3 Eye => Feet + new Vector3(0, 1.65f, 0);
        /// <summary>Yaw 0 looks down negative Z. Positive yaw turns right, toward positive X.</summary>
        public Vector3 Forward => new(Sin(Yaw), 0, -Cos(Yaw));
        public Vector3 Right => new(Cos(Yaw), 0, Sin(Yaw));
    }

    private static readonly (int Tick, Vector3 Feet, float Yaw)[] Keys =
    [
        (0, new(0, 0, 16), 0),
        (150, new(0, 0, 16), 0),
        (420, new(0, 0, -1), 0),
        (520, new(3.6f, 0, -7), PI / 2),
        (690, new(3.6f, 0, -7), PI / 2),
        (840, new(8.2f, 0, -7), PI / 2),
        (ProjectGame.Length, new(8.2f, 0, -7), PI / 2)
    ];

    public static Pose At(float tick)
    {
        tick = Math.Clamp(tick, 0, ProjectGame.Length);
        int i = 0;
        while (i < Keys.Length - 2 && tick > Keys[i + 1].Tick) i++;
        var (a, b) = (Keys[i], Keys[i + 1]);
        float t = (tick - a.Tick) / (float)(b.Tick - a.Tick);
        t = t * t * (3 - 2 * t);
        return new(Vector3.Lerp(a.Feet, b.Feet, t), float.Lerp(a.Yaw, b.Yaw, t));
    }
}

/// <summary>Boxes for the courtyard, the hall with its arch and the vestry with its door.</summary>
internal sealed class Cloister
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(.45f, .8f, .4f));
    private readonly Scene _scene = new();
    private static readonly LocalLight[] Lamps =
    [
        LocalLight.Point(new(0, 6, -4), new Vector3(9, 7, 5), 14),
        LocalLight.Point(new(0, 5, -11), new Vector3(7, 5.5f, 4), 10),
        LocalLight.Point(new(8.6f, 3, -7), new Vector3(4, 3, 2), 6)
    ];
    private readonly List<Batch> _fixed = [];
    private readonly Batch[] _lit;
    private readonly Mesh _leaf;

    public Cloister()
    {
        var stone = new PbrMaterial(new(.55f, .52f, .47f, 1), 0, .85f);
        var dark = new PbrMaterial(new(.36f, .34f, .31f, 1), 0, .9f);
        var gravel = new PbrMaterial(new(.42f, .4f, .35f, 1), 0, 1);
        var oak = new PbrMaterial(new(.33f, .21f, .12f, 1), 0, .65f);
        var tin = new PbrMaterial(new(.72f, .7f, .66f, 1), .9f, .3f);
        var water = new PbrMaterial(new(.12f, .2f, .24f, 1), 0, .1f);
        var cloth = new PbrMaterial(new(.25f, .12f, .14f, 1), 0, .8f);

        Box(gravel, new(0, -.25f, 4), new(60, .5f, 60));
        // Hall: two side walls, a back wall, a roof and a front wall pierced by the arch.
        Box(stone, new(-6.2f, 4, -4), new(.4f, 8, 20.4f));
        Box(stone, new(6.2f, 4, -10.9f), new(.4f, 8, 6.6f));
        Box(stone, new(6.2f, 4, -.1f), new(.4f, 8, 12.6f));
        Box(stone, new(6.2f, 5.85f, -7), new(.4f, 4.3f, 1.2f));
        Box(stone, new(0, 4, -14.2f), new(12.8f, 8, .4f));
        Box(dark, new(0, 8.2f, -4), new(12.8f, .4f, 20.8f));
        Box(stone, new(-3.8f, 4, 6.2f), new(4.4f, 8, .4f));
        Box(stone, new(3.8f, 4, 6.2f), new(4.4f, 8, .4f));
        Box(stone, new(0, 5.8f, 6.2f), new(3.2f, 4.4f, .4f));
        // Vestry: a low room off the east wall.
        Box(stone, new(8.6f, 1.75f, -10.2f), new(5.2f, 3.5f, .4f));
        Box(stone, new(8.6f, 1.75f, -3.8f), new(5.2f, 3.5f, .4f));
        Box(stone, new(11.2f, 1.75f, -7), new(.4f, 3.5f, 6.8f));
        Box(dark, new(8.9f, 3.7f, -7), new(5f, .4f, 6.8f));
        Box(stone, new(6.2f, 2.95f, -7), new(.4f, 1.5f, 1.2f));
        Box(cloth, ProjectGame.Speaker - new Vector3(0, .8f, 0), new(.5f, 1.6f, .4f));
        // Organ pipes in the loft at the back of the hall.
        for (int i = 0; i < 15; i++)
        {
            float height = 2.4f + 1.4f * Sin(i * PI / 14);
            Box(tin, new(-3.5f + i * .5f, 2.6f + height / 2, -13.6f), new(.26f, height, .26f));
        }
        Box(oak, new(0, 2.2f, -13.3f), new(8.4f, .4f, 1.4f));
        // A fountain in the courtyard.
        Box(stone, ProjectGame.Fountain with { Y = .3f }, new(2.4f, .6f, 2.4f));
        Box(water, ProjectGame.Fountain with { Y = .58f }, new(2, .06f, 2));
        Box(stone, ProjectGame.Fountain with { Y = 1 }, new(.3f, 1.4f, .3f));

        _leaf = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = oak };
        _scene.LocalLights = Lamps;
        _scene.BakedLight = Assets.Load(typeof(ProjectGame).Assembly).BakedLight("cloister");
        _lit = _scene.BakedLight?.Apply(_fixed) ?? [.. _fixed];

        void Box(PbrMaterial material, Vector3 center, Vector3 size) =>
            _fixed.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material },
                [new Instance(CreateScale(size) * CreateTranslation(center), Vector4.One)]));
    }

    /// <summary>The walls take lightmaps. The door leaf moves, so it reads the probes and is left out.</summary>
    public LightBake Bake() => new LightBake("cloister")
    {
        Sun = Sun, LocalLights = Lamps, ProbeVolume = new(new(-5.5f, .3f, -13), new(10.5f, 3.2f, 14)), ProbeSpacing = 2
    }.Add(_fixed);

    public Scene Draw(Walk.Pose pose, float swing, float aspect)
    {
        var eye = pose.Eye;
        var camera = new CameraPose(eye, eye + pose.Forward + new Vector3(0, -.05f, 0), 62 * PI / 180);
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 120);
        _scene.ClearColor = new(.5f, .66f, .84f, 1);
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 0, 0), Sun, 50), new(eye, 0), new(Sun, 1), default, new(0, 0, 0, 0));
        _scene.Batches.Clear();
        _scene.Batches.AddRange(_lit);
        // The leaf hangs on its north jamb and swings into the vestry.
        var leaf = CreateScale(.08f, 2.2f, 1.2f) * CreateTranslation(0, 1.1f, .6f) * CreateRotationY(swing * PI / 2)
            * CreateTranslation(6.04f, 0, -7.6f);
        _scene.Batches.Add(new(_leaf, [new Instance(leaf, Vector4.One)]));
        return _scene;
    }
}
