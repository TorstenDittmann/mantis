using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the race, and what the player does with time.</summary>
internal sealed class View
{
    // Where the cameras of a replay stand: from which place on, beside which place, how far to the left and how high.
    private static readonly (float From, float At, float Left, float Above)[] Stands =
    [
        (0, 32, 9, 1.8f), (88, 134, 9.5f, 3), (Place("sweep") + 22, 238, -9, 3.6f), (Place("kicker") - 12, Place("gap") + 20, -9, 1.6f),
        (Place("landing") + 6, Place("barrels") + 44, -11, 3), (Place("helix") - 6, Place("helix") + 50, 9, 4.5f), (Place("helix") + 70, Place("helix") + 98, 9.5f, 3.2f),
        (Place("helix") + 124, Place("helix") + 146, 10, 2.6f), (Place("loop") - 14, 0, 0, 0), (Place("loop") + 90, Place("loop") + 104, 9, 2),
        (Place("chicane") + 4, Place("chicane") + 14, -9, 3.4f), (Place("chicane") + 66, Place("chicane") + 96, 9, 2.4f), (Place("dive") - 26, Place("dive"), 9, 6),
        (Place("launch") + 20, Place("leap") + 10, 9.5f, 2), (Place("touchdown") + 12, Place("touchdown") + 28, 10, 3), (Place("finish") + 36, Track.Finish + 16, 9.5f, 2.4f)
    ];
    private static float Place(string name) => Track.Place(name);

    private static readonly PbrMaterial Shade = new(new(.12f, .55f, .75f, .32f), 0, .25f, Emissive: new(.02f, .16f, .26f));

    private readonly Mesh _paint, _trim, _glass, _lamps, _tire, _rim, _ghostBody, _ghostTrim, _ghostWheel;
    private readonly Mesh _deck = Desert.Deck(), _towers = Desert.Towers(), _sand = Desert.Sand(), _balloon = Desert.Balloon(), _barrel = Drum(), _foam, _flame = Flame();
    private readonly Mesh[] _rocks = [.. Desert.Rocks.Select((_, i) => Desert.Rock(i))];
    private readonly Mesh _hoop = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.05f, .02f, .01f, 1), 0, .6f, Emissive: new(5, .8f, .06f)) };
    private readonly Instance[] _hoops = Hoops();
    // The sun stands low behind the first straight's left shoulder and warms the rocks from the side.
    private readonly DaySky _sky = new(new DaySkySettings { Latitude = 36, DayOfYear = 265, North = 2.6f, Ground = new(.4f, .22f, .12f), Stars = 0 });
    private readonly Instances[] _parts;
    private readonly DynamicInstances _wheels = new(4), _drums = new(ProjectGame.Barrels);
    private readonly Dashboard _dashboard = new();
    private DynamicInstances? _blocks;
    private GhostTrack? _rival;
    private float[] _rivalAlong = [];

    private sealed record Instances(Mesh Mesh, DynamicInstances Values);

    public View()
    {
        (_paint, _trim, _glass, _lamps) = Bodywork.Build();
        (_tire, _rim) = Bodywork.Wheel();
        _ghostBody = new(_paint.Vertices, _paint.Indices) { Material = Shade };
        _ghostTrim = new(_glass.Vertices, _glass.Indices) { Material = Shade };
        _ghostWheel = new(_tire.Vertices, _tire.Indices) { Material = Shade };
        var foam = new Shape();
        foam.Box(default, new(1.17f), Shape.Rgb(1, 1, 1));
        _foam = foam.Mesh(new(Vector4.One, 0, .8f));
        _parts = [.. new[] { _paint, _trim, _glass, _lamps }.Select(m => new Instances(m, new(1)))];
    }

    private static Mesh Drum()
    {
        var shape = new Shape();
        Vector4 red = Shape.Rgb(.75f, .1f, .03f), cream = Shape.Rgb(.8f, .72f, .56f);
        shape.Lathe(default, Vector3.UnitY, 28, (p, _) => p is 4 or 5 or 6 ? cream : red,
            (0, -.43f), (.3f, -.43f), (.32f, -.45f), (.32f, -.17f), (.335f, -.15f), (.32f, -.13f), (.32f, .13f), (.335f, .15f), (.32f, .17f), (.32f, .45f), (.3f, .43f), (0, .43f));
        return shape.Mesh(new(Vector4.One, .1f, .4f));
    }

    private static Mesh Flame()
    {
        var shape = new Shape();
        shape.Lathe(default, -Vector3.UnitZ, 14, (p, _) => p == 0 ? Shape.Rgb(.35f, .6f, 1) : p == 1 ? Shape.Rgb(1, .55f, .2f) : Shape.Rgb(1, .22f, .04f), (.05f, 0), (.1f, .25f), (.07f, .6f), (0, 1.3f));
        return new(shape.Mesh(default).Vertices, shape.Mesh(default).Indices) { Material = new PbrMaterial(new(1, 1, 1, .6f), 0, 1, Emissive: new(5, 3.2f, 2.4f)) };
    }

    // Two rings of fire in the way of the last jump.
    private static Instance[] Hoops()
    {
        var items = new List<Instance>();
        foreach (float along in (ReadOnlySpan<float>)[Place("leap") + 16, Place("leap") + 40])
        {
            var s = Track.At(along);
            for (int i = 0; i < 40; i++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * i / 40);
                var frame = CreateScale(.28f, 1.08f, .28f) * CreateRotationZ(MathF.Tau * i / 40) * CreateFromQuaternion(s.Rotation) * CreateTranslation(s.At(cos * 6.8f, 1.6f + sin * 6.8f));
                items.Add(new(frame, Vector4.One));
            }
        }
        return [.. items];
    }

    /// <summary>What the camera of the race or of a replay sees.</summary>
    public static Shot Frame(ProjectGame game, TimeMode mode, float blend) => mode == TimeMode.Replay ? Watch(game, blend).Shot : game.Behind(blend);

    private static (Shot Shot, int Stand) Watch(ProjectGame game, float blend)
    {
        int stand = Stands.Length - 1;
        while (Stands[stand].From > game.Along) stand--;
        var (_, at, left, above) = Stands[stand];
        var car = game.Pose(0, blend).Position;
        // The loop is seen from the side.
        var eye = left == 0 ? Track.At(Place("loop")).Position + new Vector3(-10, 3, 28) : Track.At(at).At(left, above);
        eye.Y = MathF.Max(eye.Y, 1);
        float distance = Vector3.Distance(eye, car);
        // Zoom in on a car that is far away, but not all the way.
        return (new(eye, car + new Vector3(0, .3f, 0), Vector3.UnitY, Math.Clamp(2 * MathF.Atan(5.2f / distance), left == 0 ? .5f : .2f, .95f)), stand + 1);
    }

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        var time = game.TimeControl;
        float seconds = (float)(game.Moment(blend) / 60);
        var (watch, stand) = time.Mode == TimeMode.Replay ? Watch(game, blend) : (default, 0);
        var shot = stand > 0 ? watch : game.Behind(blend);
        CameraPose? photo = game.Photo?.Pose(time.Blend);
        var eye = photo?.Eye ?? shot.Eye;
        var car = game.Pose(0, blend);
        var scene = new Scene
        {
            ViewProjection = photo?.ViewProjection(aspect, .1f, 2400)
                ?? CreateLookAt(shot.Eye, shot.Target, shot.Up) * CreatePerspectiveFieldOfView(shot.Field, aspect, .15f, 2400),
            CameraShot = time.Cuts * 64 + game.Cuts * 4096 + stand,
            SunShadows = new SunShadows { Distance = 190, CasterReach = 130, Softness = .03f },
            Atmosphere = new Atmosphere { Density = .00115f, Falloff = .006f, Distance = 1100, Anisotropy = .6f, HalfResolution = true },
            Bloom = new Bloom(Threshold: 1.2f, Intensity: .3f),
            AmbientOcclusion = new AmbientOcclusion(.7f),
            Temporal = new TemporalAntialiasing(),
            // The picture fades while time runs back.
            Grading = time.Mode == TimeMode.Rewind ? new ColorGrading(Temperature: -.25f, Contrast: 1.1f, Saturation: .35f) : new ColorGrading(Contrast: 1.06f, Saturation: 1.12f),
        };
        var sky = _sky.At(16.75, new SkyWeather(.08f, .25f));
        scene.Lighting = new(Lighting.DirectionalShadow(car.Position, sky.LightDirection, 60), new(eye, seconds), new(Vector3.UnitY, 1), default, default);
        sky.Apply(scene, -.1f);

        foreach (var mesh in (ReadOnlySpan<Mesh>)[_deck, _towers, _sand]) Still(scene, mesh);
        foreach (var rock in _rocks) Still(scene, rock);
        scene.Batches.Add(new(_hoop, _hoops) { StaticTransforms = true });
        for (int i = 0; i < 4; i++)
        {
            var at = new Vector3(-60 + i * 95, 84 + 13 * (i % 3) + 1.5f * MathF.Sin(seconds * .3f + i), 95 + 150 * (i % 2) + seconds * .4f);
            scene.Add(_balloon, CreateScale(8.5f + i % 2 * 2) * CreateRotationY(i + seconds * .03f) * CreateTranslation(at), Vector4.One);
        }

        Car(scene, game, blend, car, seconds);
        for (int i = 0; i < ProjectGame.Barrels; i++) _drums[i] = new(Frame(game.Pose(1 + game.Vehicle.WheelCount + i, blend)), Vector4.One);
        scene.Batches.Add(_drums.Bind(_barrel));
        _blocks ??= new(game.Props - ProjectGame.Barrels);
        for (int i = 0; i < _blocks.Count; i++)
            _blocks[i] = new(Frame(game.Pose(1 + game.Vehicle.WheelCount + ProjectGame.Barrels + i, blend)), (i / 9 + i % 9) % 2 == 0 ? new(.8f, .12f, .03f, 1) : new(.82f, .74f, .58f, 1));
        scene.Batches.Add(_blocks.Bind(_foam));

        Ghost(scene, game, blend, car.Position, eye);
        game.Effects.Draw(scene);
        scene.SortTransparent(eye);
        _dashboard.Draw(scene, game, blend, aspect, Gap(game));
        return scene;
    }

    private static Matrix4x4 Frame(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    private static void Still(Scene scene, Mesh mesh) => scene.Batches.Add(new(mesh, [new(Identity, Vector4.One)]) { StaticTransforms = true });

    private void Car(Scene scene, ProjectGame game, float blend, JointPose car, float seconds)
    {
        var frame = Frame(car);
        foreach (var part in _parts)
        {
            part.Values[0] = new(frame, Vector4.One);
            scene.Batches.Add(part.Values.Bind(part.Mesh));
        }
        for (int i = 0; i < 4; i++)
        {
            var wheel = Frame(game.Pose(1 + i, blend));
            _wheels[i] = new((MantisProject.Car.Design.Wheels[i].Position.X < 0 ? CreateRotationY(MathF.PI) : Identity) * wheel, Vector4.One);
        }
        scene.Batches.Add(_wheels.Bind(_tire));
        scene.Batches.Add(_wheels.Bind(_rim));
        // Lamps glow, brighter at the back while the car brakes.
        var tail = Vector3.Transform(new(0, .3f, -2.5f), frame);
        var lights = new List<LocalLight> { LocalLight.Point(tail, new Vector3(1, .05f, .02f) * (game.Home ? 1.6f : .35f), 3) with { Specular = 0 } };
        if (game.Boosting)
        {
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                float flicker = .8f + .5f * SeededNoise.Value(seconds * 38, (uint)(side + 5));
                scene.Batches.Add(new(_flame, [new(CreateScale(1, 1, flicker) * CreateTranslation(side * .3f, .02f, -2.15f) * frame, Vector4.One)]) { Passes = RenderPass.Transparent });
            }
            lights.Add(LocalLight.Point(tail, new Vector3(14, 6, 2) * (.8f + .4f * SeededNoise.Value(seconds * 30, 3)), 9));
        }
        scene.LocalLights = [.. lights];
    }

    // The best run so far, as a car of light. It fades where it would cover the player's own.
    private void Ghost(Scene scene, ProjectGame game, float blend, Vector3 car, Vector3 eye)
    {
        var rival = game.Rival;
        var pose = rival.At(game.Moment(blend));
        float strength = Easing.Smooth((Vector3.Distance(pose.Position, car) - 1.5f) / 5) * Easing.Smooth((Vector3.Distance(pose.Position, eye) - 4) / 6);
        if (strength < .02f) return;
        var frame = CreateFromQuaternion(pose.Orientation) * CreateTranslation(pose.Position);
        var tint = new Vector4(1, 1, 1, strength);
        Add(_ghostBody, frame);
        Add(_ghostTrim, frame);
        for (int i = 0; i < 4; i++) Add(_ghostWheel, CreateTranslation(MantisProject.Car.Design.Wheels[i].Position) * frame);

        void Add(Mesh mesh, Matrix4x4 model) => scene.Batches.Add(new(mesh, [new(model, tint)]) { Passes = RenderPass.Transparent });
    }

    /// <summary>Seconds behind the ghost at the same place of the track, negative ahead of it.</summary>
    private (float Seconds, float Along) Gap(ProjectGame game)
    {
        if (!ReferenceEquals(_rival, game.Rival))
        {
            _rival = game.Rival;
            _rivalAlong = new float[_rival.LastTick + 1];
            float along = Track.Start;
            for (int i = 0; i < _rivalAlong.Length; i++) _rivalAlong[i] = along = MathF.Max(along, Track.Nearest(_rival.At(i).Position, along));
        }
        int now = Array.BinarySearch(_rivalAlong, MathF.Min(game.Along, _rivalAlong[^1]));
        if (now < 0) now = ~now;
        return ((game.Clock - (now - ProjectGame.Countdown)) / 60f, _rivalAlong[Math.Min(game.Tick, _rivalAlong.Length - 1)]);
    }
}
