using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>A twelve-second tracking shot past an all-night diner.</summary>
public sealed class ProjectGame : Game
{
    private const int Period = 720;
    public override string Title => "Midnight";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Period;
    public override Replay<GameInput> Replay { get; } = new([new(Period, GameInput.None)]);
    public override JsonObject State => new() { ["phase"] = Tick % Period, ["taxiX"] = TaxiX(Tick % Period / 60f) };
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }

    private static float TaxiX(float seconds) => (seconds - 5) * 5;
    private Street? _street;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_street ??= new Street()).Draw((float)(TickAt(blend) % Period) / 60, aspect);

    private sealed class Street
    {
        private readonly Scene _scene = new();
        private readonly float _power;
        private readonly DynamicInstances _car = new(1), _wheels = new(4);
        private readonly Matrix4x4[] _axles;

        public Street()
        {
            var assets = Assets.Load(typeof(ProjectGame).Assembly);
            var night = new DaySky(new() { Latitude = 36, DayOfYear = 91, MoonAge = 12 }).At(0);
            _scene.Lighting = new Lighting(Identity, default, new(night.LightDirection, 1), default, default);
            night.Apply(_scene, -1.35f);
            _power = Pow(2, -_scene.HdrExposure!.Value);
            _scene.Globals = assets.CreateGlobals();
            _scene.Globals["exposure"] = new(_power, 0, 0, 0);
            _scene.LiveReflections.Add(LiveReflection.Floor(new(0, 0, 7), new(32, .035f, 5), size: 512));
            _scene.Bloom = new(.82f, .32f, .78f);
            _scene.Grading = new(-.32f, .04f, 1.12f, .98f) { Lift = new(.002f, .006f, .022f), DarkHue = .62f };

            var kit = new Kit(true);
            Diner.Build(kit);
            var basis = new PbrMaterial(Vector4.One, 0, .5f);
            var front = assets.Surface("front").CreateMaterial(basis);
            var finishes = Enumerable.Range(0, 6).Select(i => front.With("finish", new Vector4(i, 0, 0, 0))).ToArray();
            foreach (var (name, vertices, indices) in kit.Meshes())
            {
                var material = name switch
                {
                    "glass" => assets.Surface("glass").CreateMaterial(basis).With("rooms", Files.Jpeg("rooms", 1)),
                    "signs" => assets.Surface("poster").CreateMaterial(basis).With("sheet", Files.Jpeg("signs")),
                    "road" => assets.Surface("road").CreateMaterial(basis).With("asphalt", Files.Jpeg("asphalt")).With("relief", Files.Jpeg("asphalt-detail")),
                    "steam" => assets.Surface("steam").CreateMaterial(basis, new MaterialState { Blend = MaterialBlend.Add }),
                    "tile-red" or "tile-white" or "tile-dark" or "brick" => finishes[1],
                    "steel" or "bronze" or "duct" => finishes[2],
                    "neon" or "lamp" or "strip" => finishes[3],
                    "bulb" => finishes[4],
                    "paving" => finishes[5],
                    _ => finishes[0]
                };
                var mesh = Geometry.RemoveDegenerateTriangles(new Mesh(vertices, indices) { Shading = material });
                _scene.Batches.Add(new(mesh, [new(Identity, Vector4.One)])
                {
                    Id = name, StaticTransforms = true, Passes = name == "steam" ? RenderPass.Transparent : RenderPass.Color
                });
            }
            // The closest practical lights come first. Leave three slots for the moving cab.
            _scene.LocalLights = [.. kit.Lamps.OrderBy(l => l.At.LengthSquared()).Take(20).Select(l =>
                LocalLight.Point(l.At, _power * l.Color, l.Reach) with { Specular = .32f }), default, default, default];
            var cab = new Vehicle("city-taxi", assets.Surface("taxi"));
            _axles = cab.Wheels;
            _scene.Batches.Add(_car.Bind(Geometry.RemoveDegenerateTriangles(cab.Body[0]), RenderPass.Color));
            _scene.Batches.Add(_wheels.Bind(Geometry.RemoveDegenerateTriangles(cab.Wheel[0]), RenderPass.Color));
            Rain(assets.Surface("rain").CreateMaterial(basis, new MaterialState { Blend = MaterialBlend.Add }));
        }

        private void Rain(ShaderMaterial material)
        {
            Vertex Tip(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x, y));
            var drop = new Mesh([Tip(-.003f, 0), Tip(.003f, 0), Tip(.003f, 1), Tip(-.003f, 1)], [0, 1, 2, 0, 2, 3]) { Shading = material };
            var random = new Random(24);
            var drops = new Instance[4200];
            for (int j = 0; j < drops.Length; j++)
            {
                float z = 1 + 9 * random.NextSingle(), height = .09f + .15f * random.NextSingle();
                var place = CreateScale(1, height, 1) * CreateRotationZ(.139f) * CreateTranslation(25 * random.NextSingle() - 12, 0, z);
                drops[j] = new(place, new(random.NextSingle(), random.Next(10, 16), random.NextSingle(), 1));
            }
            _scene.Batches.Add(new(drop, drops) { Passes = RenderPass.Transparent, StaticTransforms = true, Id = "rain" });
        }

        public Scene Draw(float seconds, float aspect)
        {
            float a = Tau * seconds / 12, dip = Pow(Max(0, -Sin(a)), 4);
            Vector3 eye = new(-1.6f - 2.45f * Cos(a), 1.32f + .35f * Sin(a) + .45f * dip, 10.2f - .95f * Sin(a));
            Vector3 look = Vector3.Lerp(new(0, 1.22f, .55f), new(-.85f, .16f, 6.55f), dip);
            var camera = new CameraPose(eye, look, .86f + .32f * Math.Clamp(1.32f - aspect, 0, 1));
            _scene.ViewProjection = camera.ViewProjection(aspect, .08f, 150);
            _scene.Lighting = _scene.Lighting!.Value with { EyeTime = new(eye, seconds) };

            float x = TaxiX(seconds);
            var place = CreateRotationY(PI / 2) * CreateTranslation(x, 0, 4);
            _car[0] = new(place, Vector4.One);
            for (int j = 0; j < _axles.Length; j++)
            {
                var axle = _axles[j];
                _wheels[j] = new(CreateRotationX((axle.M11 < 0 ? -x : x) / .32f) * axle * place, Vector4.One);
            }
            var headlights = ShaderPrimitives.BlackbodyColor(5100) * (26 * _power);
            for (int j = 0; j < 2; j++)
                _scene.LocalLights[^(j + 1)] = LocalLight.Spot(new(x + 2.36f, .65f, 3.32f + j * 1.36f), headlights,
                    12, new(1, -.16f, 0), .25f, .65f);
            _scene.LocalLights[^3] = LocalLight.Point(new(x - 2.55f, .65f, 4), new Vector3(4, .07f, .03f) * _power, 3);
            return _scene;
        }
    }
}
