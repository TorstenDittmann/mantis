// A boat on waves: it floats by its shape and weight, is driven by a motor and steered, leaves a wake and knocks buoys about.
// One Water serves physics, gameplay and picture, so the hull sits on the wave that you see. Rivers and swimming: see the water guide.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private static readonly Vector3 Hull = new(1.5f, .7f, 3.6f), Start = new(0, .2f, 0);

    private RigidWorld _world = null!;
    private Water _water = null!;
    private Buoyancy _floats = null!;
    private CameraDirector _camera = null!;
    private int _boat;
    private readonly List<int> _buoys = [];
    private JointPose[] _before = [], _now = [];
    private float _throttle, _splash;
    private WaterGeometry? _drawn;

    public override string Title => "Sea";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 600;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 600).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, tick < 60 ? default : new(MoveY: 1, MoveX: tick is > 200 and < 380 ? .7 : 0)))]);

    protected override void OnReset()
    {
        _world = new();
        // A sea floor that rises to a beach in front. The waves grow lower over it and foam at its edge.
        var bed = new WaterBed(new(-80, -80), 160, static (x, z) => Floor(z), resolution: 129);
        _water = new(level: 0, new WaterWaves(direction: new(.4f, -1), wavelength: 14, height: .5f), bed) { Ripples = new(cells: 128, cellSize: .25f) };
        _drawn = null; // It belongs to the water that it draws.
        _floats = new(_world, _water);
        // Water has the density 1. The heavy keel keeps the boat upright, the light deck carries it.
        _boat = _world.Add(RigidMotion.Dynamic,
        [
            RigidShape.Box(new(Hull.X / 2, .22f, Hull.Z / 2), density: .22f),
            RigidShape.Box(new(.12f, .1f, Hull.Z / 2.6f), new(0, -.3f, 0), density: 2f)
        ], Start);
        _buoys.Clear();
        for (int i = 0; i < 6; i++) _buoys.Add(_world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.35f, density: .3f)], new(i % 2 * 5 - 2.5f + i, .2f, -9 - 5 * i)));
        (_throttle, _splash) = (0, 0);
        _before = _now = Poses();
        _camera = new(CameraRig.Orbit(8, 1.2f) with { FollowHalfLife = .15f }, new(Start), yaw: 0, pitch: .28f);
    }

    private static float Floor(float z) => -7 + 9 * Easing.Smooth(Math.Clamp((-z - 30) / 35, 0, 1));
    private JointPose[] Poses() => [.. _buoys.Prepend(_boat).Select(id => new JointPose(_world[id].Position, _world[id].Orientation))];

    protected override void OnCommand(PlayerCommand input)
    {
        _before = _now;
        var boat = _world[_boat];
        Vector3 bow = Vector3.Transform(-Vector3.UnitZ, boat.Orientation), up = Vector3.Transform(Vector3.UnitY, boat.Orientation);
        _throttle += ((float)input.MoveY - _throttle) * .05f;

        // In this order, once per tick: the water, then its push, then the motor, then the bodies.
        _water.Ripples!.Focus = new(boat.Position.X, boat.Position.Z);
        _water.Step();
        _floats.Step();
        var propeller = boat.Position - bow * (Hull.Z / 2) - up * .3f;
        if (_water.Sample(propeller.X, propeller.Z, out var here) && propeller.Y < here.Height)
        {
            _world.ApplyForce(_boat, bow * _throttle * 4, propeller);
            _world.ApplyTorque(_boat, new(0, -(float)input.MoveX * _throttle * 1.6f, 0));
        }
        _world.Step();
        _now = Poses();

        foreach (var splash in _floats.Splashes)
            if (splash.Speed > 1.6f) { _splash = splash.Speed; Emit(new("splash", splash.Body == _boat ? "boat" : "buoy")); }
        // Turn slowly toward the way ahead.
        float behind = MathF.IEEERemainder(MathF.Atan2(-bow.X, -bow.Z) - _camera.Yaw, MathF.Tau);
        _camera.Turn(behind * .02f, 0);
        _camera.Tick(new(boat.Position));
    }

    public override void Loops(AudioLoops loops)
    {
        loops.Add("waves", new(Waves, Volume: .7f, Group: AudioGroup.Ambience));
        loops.Add("motor", new(Motor, _now[0].Position, Volume: .25f + .5f * MathF.Abs(_throttle), ReferenceDistance: 3, Pitch: .7f + .7f * MathF.Abs(_throttle)));
    }
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "splash" ? new(Splash, _now[0].Position, Volume: Math.Clamp(_splash / 5, .2f, 1), ReferenceDistance: 4) : null;
    private static readonly SoundClip Waves = SoundClip.Hum(4000, 40, noise: .95f, volume: .12f), Motor = SoundClip.Hum(500, 62, noise: .25f, volume: .2f), Splash = SoundClip.Sweep(420, 900, 200, .95f, .3f);
    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));

    public override JsonObject State => new()
    {
        ["boat"] = new JsonObject { ["x"] = _world[_boat].Position.X, ["y"] = _world[_boat].Position.Y, ["z"] = _world[_boat].Position.Z, ["submerged"] = _floats.Submerged(_boat) },
        ["world"] = new JsonObject { ["digest"] = _world.Digest().ToString("x16") }
    };

    // The hull is swept from stern to bow and narrows on the way.
    private readonly Mesh _hull = Solid.Sweep(Outline.Polygon([new(-.75f, .28f), new(-.5f, -.32f), new(.5f, -.32f), new(.75f, .28f), new(.66f, .28f), new(.44f, -.22f), new(-.44f, -.22f), new(-.66f, .28f)]),
        Curve.Line(new(0, 0, 1.8f), new(0, .12f, -2.1f)), t => MathF.Sqrt(MathF.Max(.015f, 1 - MathF.Pow(MathF.Max(0, t - .25f) / .75f, 2.2f)))).With(new(new(.5f, .07f, .04f, 1), 0, .35f));
    private readonly Mesh _wood = Solid.RoundedBox(new(1.1f, .06f, .35f), .02f).With(new(new(.3f, .16f, .07f, 1), 0, .6f));
    private readonly Mesh _motor = Solid.RoundedBox(new(.28f, .5f, .32f), .06f).With(new(new(.03f, .03f, .035f, 1), 0, .3f));
    private readonly Mesh _buoy = Solid.Sphere(.35f).With(new(new(.8f, .3f, .03f, 1), 0, .4f));
    private readonly Mesh _sand = Beach();
    private readonly DaySky _sky = new();

    private static Mesh Beach()
    {
        const int Cells = 80;
        const float Size = 2;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= Cells; j++)
            for (int i = 0; i <= Cells; i++)
            {
                float x = (i - Cells / 2) * Size, z = (j - Cells / 2) * Size;
                vertices.Add(new(new(x, Floor(z), z), Vector3.Normalize(new(0, 1, (Floor(z - .1f) - Floor(z + .1f)) / .2f)), Vector4.One, default));
                if (i == Cells || j == Cells) continue;
                uint a = (uint)(j * (Cells + 1) + i), b = a + 1, c = a + Cells + 1;
                indices.AddRange([a, c, b, b, c, c + 1]);
            }
        return new([.. vertices], [.. indices]) { Material = new(new(.42f, .32f, .19f, 1), 0, .95f) };
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = new Scene { SunShadows = new() { Distance = 60 }, Atmosphere = new() { Density = .004f }, Bloom = new(Threshold: 1.4f, Intensity: .15f) };
        var eye = _camera.PoseAt(blend).Eye;
        var sky = _sky.At(18.6, new(Clouds: .1f));
        scene.Lighting = new(Lighting.DirectionalShadow(_now[0].Position, sky.LightDirection, 40), new(eye, (float)TickAt(blend) / 60), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        _camera.Apply(scene, aspect, blend);

        Matrix4x4 At(int i)
        {
            var pose = JointPose.Lerp(_before[i], _now[i], blend);
            return Matrix4x4.CreateFromQuaternion(pose.Rotation) * Matrix4x4.CreateTranslation(pose.Position);
        }
        scene.Batches.Add(new(_sand, [new(Matrix4x4.Identity, Vector4.One)]));
        scene.Batches.Add(new(_hull, [new(At(0), Vector4.One)]));
        scene.Batches.Add(new(_wood, [new(Matrix4x4.CreateScale(.85f, 1, 8.6f) * Matrix4x4.CreateTranslation(0, .02f, .2f) * At(0), Vector4.One), new(Matrix4x4.CreateTranslation(0, .12f, .5f) * At(0), Vector4.One), new(Matrix4x4.CreateTranslation(0, .12f, -.6f) * At(0), Vector4.One)]));
        scene.Batches.Add(new(_motor, [new(Matrix4x4.CreateTranslation(0, .25f, 1.85f) * At(0), Vector4.One)]));
        scene.Batches.Add(new(_buoy, [.. _buoys.Select((_, i) => new Instance(At(i + 1), Vector4.One))]));
        // The water comes last, because it refracts what is behind it.
        _drawn ??= new(_water);
        _drawn.Append(scene, blend);
        scene.SortTransparent(eye);
        return scene;
    }
}
