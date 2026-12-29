using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the race once for every player, each behind their own kart, and the map over all of them.</summary>
internal sealed class View
{
    private const float Hour = 9.4f;
    private static readonly DaySky Sky = new(new DaySkySettings { Latitude = 48, DayOfYear = 172, North = .5f, Ground = new(.16f, .2f, .08f), Stars = 0, SunIntensity = .72f });
    private static readonly DaySky.Frame Morning = Sky.At(Hour, new SkyWeather(0, .35f));
    /// <summary>The turn about Y from Z to the sun.</summary>
    public static float SunTurn => MathF.Atan2(Morning.LightDirection.X, Morning.LightDirection.Z);

    private readonly Garden _garden;
    private readonly Mesh _petals = Garden.Petals(), _tomato, _pea, _shell, _peas, _wing, _spark;
    private readonly (Mesh Shell, Mesh Trim, Mesh Metal, Mesh Driver, Mesh Wheel, Racers.Steering Steering)[] _karts = [.. Enumerable.Range(0, ProjectGame.Field).Select(i =>
    {
        var (shell, trim, metal, driver, steering) = Racers.Build(i);
        return (shell, trim, metal, driver, Racers.Wheel(i), steering);
    })];
    private readonly DynamicInstances[] _bodies = [.. Enumerable.Range(0, ProjectGame.Field).Select(_ => new DynamicInstances(1))],
        _drivers = [.. Enumerable.Range(0, ProjectGame.Field).Select(_ => new DynamicInstances(1))], _wheels = [.. Enumerable.Range(0, ProjectGame.Field).Select(_ => new DynamicInstances(4))];
    private readonly DynamicInstances _tomatoes = new(ProjectGame.Tomatoes), _wings = new(12);
    private readonly Dashboard _dashboard;
    // A scene keeps the history of its player's view.
    private readonly Scene[] _scenes = [.. Enumerable.Range(0, ProjectGame.Field).Select(_ => new Scene())];
    private readonly Scene _frame = new() { ClearColor = new(.045f, .12f, .03f, 1) };
    private readonly List<Batch> _moving = [];
    private readonly int[] _cuts = new int[ProjectGame.Field];
    private readonly Vector3[] _eyes = new Vector3[ProjectGame.Field];

    public View()
    {
        var assets = Assets.Load(typeof(View).Assembly);
        var font = assets.Font("race");
        _garden = new(assets, font);
        _dashboard = new(font);

        var tomato = new Shape();
        const float R = ProjectGame.TomatoRadius;
        tomato.Ball(default, new(R, R * .94f, R), Shape.Rgb(.78f, .04f, .015f), 28, d => 1 - .14f * MathF.Pow(MathF.Max(0, d.Y), 10));
        for (int i = 0; i < 5; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 5);
            tomato.Rod([new(0, R * .82f, 0), new(sin * .2f, R * .95f, cos * .2f), new(sin * .42f, R * .83f, cos * .42f)], .05f, .015f, Shape.Rgb(.12f, .3f, .05f), 6);
        }
        _tomato = tomato.Painted(0, .18f);
        var pea = new Shape();
        pea.Ball(default, new(ProjectGame.PeaRadius), Shape.Rgb(.32f, .72f, .06f), 18);
        _pea = pea.Painted(0, .22f, new(.05f, .16f, .01f));
        (_shell, _peas) = Garden.Pod();
        // Two lobes of a butterfly's wing, for both sides.
        var wing = new Shape();
        foreach (bool above in (ReadOnlySpan<bool>)[true, false])
            wing.Sheet(10, 4, (u, v) =>
            {
                float turn = (above ? u : 1 - u) * 2.6f - .9f, r = v * (.75f + .3f * MathF.Cos((turn + .4f) * 2.6f - .8f));
                return new(MathF.Cos(turn) * r, 0, MathF.Sin(turn) * r);
            }, (_, v) => v > .8f ? Shape.Rgb(.05f, .03f, .03f) : Vector4.One);
        _wing = wing.Painted(0, .7f);
        var spark = new Shape();
        spark.Lathe(default, -Vector3.UnitZ, 10, (_, _) => Vector4.One, (.03f, 0), (.09f, .12f), (.06f, .3f), (0, .8f));
        var flame = spark.Painted(0, 1);
        _spark = new(flame.Vertices, flame.Indices) { Material = new PbrMaterial(new(1, .8f, .9f, .75f), 0, 1, Emissive: new(5, 1.1f, 2.6f)) };
    }

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        // Without anyone at a controller the picture follows the kart in front.
        int[] seats = [.. Enumerable.Range(0, ProjectGame.Field).Where(i => game.Seats[i] != SeatState.Empty)];
        if (seats.Length == 0) seats = [Array.FindIndex(game.Karts.ToArray(), k => k.Rank == 0)];
        float seconds = (float)(game.Moment(blend) / 60);
        Move(game, blend, seconds);
        var areas = PaneArea.Split(seats.Length);
        _frame.Panes.Clear();
        for (int i = 0; i < seats.Length; i++) _frame.Panes.Add(new(Pane(game, seats[i], i, seats.Length, blend, areas[i].Aspect(aspect), seconds), areas[i]));
        _dashboard.Shared(_frame, game, seats.Length, aspect, blend);
        return _frame;
    }

    private static Matrix4x4 Frame(JointPose pose) => CreateFromQuaternion(pose.Rotation) * CreateTranslation(pose.Position);

    // What moves is the same in every view.
    private void Move(ProjectGame game, float blend, float seconds)
    {
        _moving.Clear();
        for (int i = 0; i < ProjectGame.Field; i++)
        {
            ref readonly var kart = ref game.Karts[i];
            var frame = Frame(game.Pose(i * 5, blend));
            if (kart.Spin > 0)
            {
                // A hit kart turns twice and comes to rest the way it went. The wheels turn with it.
                float t = Math.Clamp((ProjectGame.SpinTicks - kart.Spin - 1 + blend) / ProjectGame.SpinTicks, 0, 1);
                frame = CreateRotationY(Easing.Smooth(t) * 2 * MathF.Tau) * CreateTranslation(0, .5f * MathF.Sin(MathF.PI * Math.Min(1, t * 2.4f)), 0) * frame;
            }
            Invert(Frame(game.Pose(i * 5, blend)), out var still);
            _bodies[i][0] = new(frame, Vector4.One);
            // Steer eases in and out, even when a slide ends in a single tick.
            float lean = kart.Steer;
            float bob = MathF.Sin(seconds * 23 + i) * .007f;
            float tuck = .11f * Easing.Smooth(kart.Push / 18f);
            var upper = CreateRotationX(tuck) * CreateRotationZ(lean * .2f) * CreateRotationY(-lean * .24f) * CreateTranslation(0, bob, 0);
            _drivers[i][0] = new(upper * CreateTranslation(Racers.Hips) * frame, Vector4.One);
            for (int w = 0; w < 4; w++)
                _wheels[i][w] = new((KartDesign.Design.Wheels[w].Position.X < 0 ? CreateRotationY(MathF.PI) : Identity) * Frame(game.Pose(i * 5 + 1 + w, blend)) * still * frame, Vector4.One);
            var (shell, trim, metal, driver, wheel, steering) = _karts[i];
            _moving.Add(_bodies[i].Bind(shell));
            _moving.Add(_bodies[i].Bind(trim));
            _moving.Add(_bodies[i].Bind(metal));
            _moving.Add(_drivers[i].Bind(driver));
            steering.Append(_moving, _bodies[i], frame, upper, lean);
            _moving.Add(_wheels[i].Bind(wheel));
            if (kart.Push > 0)
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    float flicker = Math.Min(1, kart.Push / 12f) * (.8f + .5f * SeededNoise.Value(seconds * 40, (uint)(side + 5 + i * 9)));
                    _moving.Add(new(_spark, [new(CreateScale(1, 1, flicker) * CreateRotationX(.9f) * CreateTranslation(side * .42f, .58f, -1.26f) * frame, Vector4.One)]) { Passes = RenderPass.Transparent });
                }
        }
        for (int i = 0; i < ProjectGame.Tomatoes; i++) _tomatoes[i] = new(Frame(game.Pose(ProjectGame.Field * 5 + i, blend)), Vector4.One);
        _moving.Add(_tomatoes.Bind(_tomato));

        var peas = new List<Instance>();
        foreach (var pea in game.Peas)
            if (pea.Owner > 0)
            {
                float way = pea.Way - (1 - blend) * ProjectGame.PeaSpeed / 60;
                var s = Track.At(way);
                peas.Add(new(CreateRotationX(way / ProjectGame.PeaRadius) * CreateFromQuaternion(s.Rotation) * CreateTranslation(s.At(pea.Left, ProjectGame.PeaRadius + .05f)), Vector4.One));
            }
        if (peas.Count > 0) _moving.Add(new(_pea, [.. peas]));

        var pods = new List<Instance>();
        for (int row = 0; row < Track.PodRows.Length; row++)
            for (int lane = 0; lane < Track.PodLanes.Length; lane++)
                if (game.Ripe(row * Track.PodLanes.Length + lane))
                {
                    var s = Track.At(Track.PodRows[row]);
                    // It hangs across the track and opens toward whoever comes.
                    pods.Add(new(CreateRotationY(MathF.PI / 2) * CreateRotationX(-1) * CreateRotationZ(.25f * MathF.Sin(seconds * 2.6f + lane)) * CreateFromQuaternion(s.Rotation)
                        * CreateTranslation(s.At(Track.PodLanes[lane], 1 + .12f * MathF.Sin(seconds * 2.2f + lane))), Vector4.One));
                }
        if (pods.Count > 0)
        {
            Instance[] places = [.. pods];
            _moving.Add(new(_shell, places));
            _moving.Add(new(_peas, places));
        }

        // Six butterflies on their rounds.
        Vector4[] tints = [new(.95f, .75f, .12f, 1), new(.9f, .88f, .8f, 1), new(.85f, .3f, .05f, 1)];
        for (int i = 0; i < _wings.Count / 2; i++)
        {
            float t = seconds * (.16f + .03f * i) + i * 2;
            Vector3 Round(float at) => Track.At(Track.Lap * (.03f + i * .165f)).At(i % 2 == 0 ? 8 : -8) + new Vector3(MathF.Sin(at) * 9, 5 + 1.6f * MathF.Sin(at * 3.1f), MathF.Sin(at * 2) * 6);
            var at = Round(t);
            var way = Round(t + .02f) - at;
            float flap = .25f + .95f * MathF.Abs(MathF.Sin(seconds * 9 + i * 1.7f));
            for (int side = 0; side < 2; side++)
                _wings[i * 2 + side] = new(CreateScale(side == 0 ? 1 : -1, 1, 1) * CreateRotationZ((side == 0 ? 1 : -1) * flap) * CreateRotationY(MathF.Atan2(way.X, way.Z)) * CreateTranslation(at), tints[i % 3]);
        }
        _moving.Add(_wings.Bind(_wing));
    }

    private Scene Pane(ProjectGame game, int player, int place, int players, float blend, float aspect, float seconds)
    {
        ref readonly var kart = ref game.Karts[player];
        var body = game.Pose(player * 5, blend);
        var look = Vector3.Normalize(Vector3.Lerp(kart.LookBefore, kart.Look, blend));
        float speed = Track.Size(game.Vehicle(player).Body.Velocity);
        // A wide pane needs a smaller angle from top to bottom, or its sides are stretched.
        float wide = Easing.Smooth((aspect - 1.9f) / 1.5f);
        float field = .86f - .20f * wide + .0045f * MathF.Min(speed, 42);
        var flat = Vector3.Normalize(look with { Y = look.Y * .7f });
        // Leave space below the rear tires even at the narrowest countdown field of view.
        var eye = body.Position - flat * (5.2f + wide) + new Vector3(0, 2.12f - .12f * wide, 0);
        // Not into the soil.
        eye.Y = MathF.Max(eye.Y, 1.2f);
        var target = body.Position + flat * 4.5f + new Vector3(0, .65f - .23f * wide, 0);
        if (Vector3.Distance(eye, _eyes[player]) > 8) _cuts[player]++;
        _eyes[player] = eye;

        var scene = _scenes[player];
        scene.ViewProjection = CreateLookAt(eye, target, Vector3.UnitY) * CreatePerspectiveFieldOfView(field, aspect, .15f, 900);
        scene.CameraShot = _cuts[player];
        // Four quarters have as many pixels as one view, but four times the shadow maps.
        scene.SunShadows = new SunShadows { Distance = 100, CasterReach = 60, Softness = .035f, Resolution = players > 2 ? 512 : 1024, Cascades = players > 2 ? 3 : 4 };
        scene.Atmosphere = new Atmosphere { Density = .0016f, Falloff = .02f, Distance = 420, Anisotropy = .55f, HalfResolution = true };
        scene.Bloom = new Bloom(Threshold: 1.25f, Intensity: .22f);
        scene.AmbientOcclusion = new AmbientOcclusion(.75f);
        scene.Temporal = new TemporalAntialiasing();
        scene.Grading = new ColorGrading(Contrast: 1.05f, Saturation: 1.14f);
        scene.Wind = WindField.Steady(new(3.4f, 1.6f), .6f, seconds);
        scene.Lighting = new(Lighting.DirectionalShadow(body.Position, Morning.LightDirection, 50), new(eye, seconds), new(Vector3.UnitY, 1), default, default);
        Morning.Apply(scene, .5f);
        scene.Batches.Clear();
        _garden.Append(scene, eye);
        scene.Batches.Add(new(_petals, [new(Identity, Vector4.One)]) { StaticTransforms = true });
        scene.Batches.AddRange(_moving);
        game.Effects.Draw(scene);
        scene.SortTransparent(eye);
        _dashboard.Player(scene, game, player, place, players, aspect);
        return scene;
    }
}
