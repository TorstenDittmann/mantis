using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// A night market street lit by 888 local lights. The camera walks its length, rises on a crane and
/// ends high above it, so the frames go from a few hundred visible lamps to all of them.
/// </summary>
public sealed class ProjectGame : Game
{
    private Market? _market;
    private CameraPose _camera;
    private Crowd _crowd = null!;

    public override string Title => "Gaslight";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Street.Length;
    public override Replay<GameInput> Replay { get; } = new([new(Street.Length, GameInput.None)]);

    protected override void OnReset()
    {
        _camera = Street.Camera(0);
        _crowd = new(Seed);
    }

    protected override void OnTick(GameInput input)
    {
        _camera = Street.Camera(Tick);
        _crowd.Step(Tick);
        if (Tick == 600) Emit(new("crane", "rise"));
        if (Tick == 900) Emit(new("overview", "street"));
    }

    public override JsonObject State => new()
    {
        ["camera"] = new JsonObject
        {
            ["x"] = Round(_camera.Eye.X, 3), ["y"] = Round(_camera.Eye.Y, 3), ["z"] = Round(_camera.Eye.Z, 3)
        },
        ["darkGarland"] = DarkGarland(Tick),
        ["crowd"] = new JsonObject
        {
            ["browsing"] = _crowd.Shoppers.Count(s => Tick < s.BrowseUntil),
            ["walked"] = Round(_crowd.Shoppers.Sum(s => s.Walked), 2)
        }
    };

    /// <summary>The first dark garland, counted from the near end of the street.</summary>
    public static int DarkGarland(int tick) => (10 - tick / 30 % 10) % 10;

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_market ??= new())
        .Draw((float)TickAt(blend), Street.Camera((float)TickAt(blend)), _crowd, blend, aspect);
}

internal sealed class Market
{
    private readonly LocalLight[] _lights = new LocalLight[Street.Count];
    private readonly Scene _scene = new() { ClearColor = new(.01f, .012f, .03f, 1) };

    public Market()
    {
        var cobbles = new PbrMaterial(new(.3f, .29f, .28f, 1), 0, .8f);
        var plaster = new PbrMaterial(new(.2f, .18f, .16f, 1), 0, .9f);
        var canvas = new PbrMaterial(new(.5f, .18f, .12f, 1), 0, .85f);
        var timber = new PbrMaterial(new(.3f, .2f, .13f, 1), 0, .7f);
        var iron = new PbrMaterial(new(.08f, .08f, .09f, 1), .8f, .45f);

        // The street receives light. Only objects above it cast.
        Box(cobbles, new(0, -.25f, -59), new(40, .5f, 150), RenderPass.Color);
        for (int side = -1; side <= 1; side += 2)
        {
            // Shop fronts, then a stall every four meters with an awning above its lanterns.
            Box(plaster, new(7.5f * side, 3, -59), new(1, 6, 130));
            for (int i = 0; i < 31; i++)
            {
                float z = .5f - 4 * i;
                Box(timber, new(5.6f * side, .5f, z), new(1.4f, 1, 3));
                Box(canvas, new(5.2f * side, 2.2f, z), new(2.4f, .06f, 3.4f));
                Box(timber, new(4.1f * side, 1.1f, z - 1.6f), new(.08f, 2.2f, .08f));
            }
        }
        // A gate of two posts and a beam under each swinging lantern.
        for (int gate = 0; gate < 4; gate++)
        {
            float z = -15 - 30 * gate;
            Box(iron, new(-3, 2, z), new(.25f, 4, .25f));
            Box(iron, new(3, 2, z), new(.25f, 4, .25f));
            Box(iron, new(0, 4.05f, z), new(6.25f, .2f, .25f));
        }
        // A thin cord under each garland.
        for (int g = 0; g < Street.Garlands; g++)
            for (int i = 0; i < Street.GarlandLamps - 1; i++)
            {
                float x0 = -4 + .5f * i, x1 = x0 + .5f, z = -3 - 6 * g;
                var a = new Vector3(x0, 2.66f - .6f * (1 - x0 * x0 / 16), z);
                var b = new Vector3(x1, 2.66f - .6f * (1 - x1 * x1 / 16), z);
                var span = b - a;
                Add(iron, CreateScale(span.Length(), .015f, .015f) * CreateRotationZ(Atan2(span.Y, span.X))
                    * CreateTranslation((a + b) / 2));
            }

        // Bulbs mark every lamp. They glow in the lamp's color and never cast shadows.
        Street.Lights(0, _lights);
        var glass = new PbrMaterial(new(.12f, .11f, .1f, 1), 0, .4f);
        for (int i = 4; i < Garland(0); i++)
            Box(Glow(Vector3.Normalize(Street.Tone(Street.Hue(i)))), _lights[i].Position + new Vector3(0, .06f, 0),
                Bulb, RenderPass.Color);
        // One instanced batch per material keeps the draw count small next to the light count.
        foreach (var (material, passes) in _parts.Keys)
            _scene.Batches.Add(new(Cube(material), _parts[(material, passes)].ToArray()) { Passes = passes });
        // Moving lanterns and garlands that switch off update their instances in place.
        _scene.Batches.Add(_lanterns.Bind(Cube(Glow(new(1, .72f, .4f))), RenderPass.Color));
        _scene.Batches.Add(_lit.Bind(Cube(Glow(new(1, .8f, .55f))), RenderPass.Color));
        _scene.Batches.Add(_unlit.Bind(Cube(glass), RenderPass.Color));
        Visitors();

        void Box(PbrMaterial material, Vector3 center, Vector3 size, RenderPass passes = RenderPass.Both) =>
            Add(material, CreateScale(size) * CreateTranslation(center), passes);

        void Add(PbrMaterial material, Matrix4x4 model, RenderPass passes = RenderPass.Both)
        {
            if (!_parts.TryGetValue((material, passes), out var list)) _parts[(material, passes)] = list = [];
            list.Add(new Instance(model, Vector4.One));
        }
    }

    private static readonly Vector3 Bulb = Vector3.One * .07f;
    private readonly Dictionary<(PbrMaterial, RenderPass), List<Instance>> _parts = [];
    private readonly DynamicInstances _lanterns = new(4);
    private readonly DynamicInstances _lit = new(Street.Garlands * Street.GarlandLamps);
    private readonly DynamicInstances _unlit = new(Street.Garlands * Street.GarlandLamps);

    private static int Garland(int index) => Street.Count - Street.Garlands * Street.GarlandLamps + index;
    private static PbrMaterial Glow(Vector3 color) => new(new(.1f, .1f, .1f, 1), 0, .5f, color * 1.4f);
    private static Mesh Cube(PbrMaterial material) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material };

    // Coat, hat, head and legs of each visitor. Two meshes for the whole crowd keep it to a few draw calls.
    private static readonly Vector4[] Coats =
        [new(.2f, .1f, .09f, 1), new(.08f, .12f, .2f, 1), new(.16f, .13f, .09f, 1), new(.09f, .15f, .1f, 1), new(.21f, .19f, .16f, 1)];
    private readonly DynamicInstances _coats = new(Crowd.Count), _heads = new(Crowd.Count), _dark = new(Crowd.Count * 4);

    private static Mesh Lathe(PbrMaterial material, params (float Radius, float Height)[] profile)
    {
        const int sides = 16;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 1; i < profile.Length; i++)
        {
            var (a, b) = (profile[i - 1], profile[i]);
            for (int j = 0; j <= sides; j++)
            {
                var outward = new Vector3(Sin(j * Tau / sides), 0, Cos(j * Tau / sides));
                var normal = Vector3.Normalize(outward * (b.Height - a.Height) + Vector3.UnitY * (a.Radius - b.Radius));
                uint k = (uint)vertices.Count;
                vertices.Add(new(outward * a.Radius + Vector3.UnitY * a.Height, normal, Vector4.One, default));
                vertices.Add(new(outward * b.Radius + Vector3.UnitY * b.Height, normal, Vector4.One, default));
                if (j == 0) continue;
                if (a.Radius > 0) indices.AddRange([k - 2, k, k + 1]);
                if (b.Radius > 0) indices.AddRange([k - 2, k + 1, k - 1]);
            }
        }
        return new(vertices.ToArray(), indices.ToArray()) { Material = material };
    }

    private void Visitors()
    {
        // The coat is wider than deep. Shoulders at 1.42 m, a chin at 1.46 m.
        var coat = Lathe(new(Vector4.One, 0, .9f), (0, .34f), (.27f, .34f), (.2f, .95f), (.235f, 1.3f), (.17f, 1.42f), (.06f, 1.47f), (.055f, 1.52f));
        var head = Lathe(new(new(.42f, .27f, .19f, 1), 0, .6f), (0, 1.46f), (.07f, 1.48f), (.1f, 1.57f), (.095f, 1.66f), (0, 1.72f));
        var hat = Lathe(new(new(.05f, .045f, .045f, 1), 0, .85f), (0, 0), (1, 0), (1, .08f), (.62f, .1f), (.56f, 1), (0, 1.04f));
        _scene.Batches.Add(_coats.Bind(coat, RenderPass.Both));
        _scene.Batches.Add(_heads.Bind(head, RenderPass.Color));
        _scene.Batches.Add(_dark.Bind(hat, RenderPass.Color));
    }

    private void Place(Crowd crowd, float blend)
    {
        foreach (var s in crowd.Shoppers)
        {
            var at = Stance.Lerp(s.Before, s.Now, blend);
            float pace = Min(1, at.Speed / .5f), stride = at.Walked * 4.4f;
            float bob = .018f * pace * Abs(Sin(stride));
            float height = .94f + .13f * (s.Id * 7 % 11 / 10f);
            var body = CreateScale(height) * CreateRotationY(at.Heading) * CreateTranslation(at.Position + Vector3.UnitY * bob);
            _coats[s.Id] = new(CreateScale(1.08f, 1, .8f) * CreateRotationY(.05f * pace * Sin(stride)) * body, Coats[s.Id % Coats.Length]);
            _heads[s.Id] = new(body, Vector4.One);
            // A brimmed hat for some, a cap for the others, then two boots.
            float brim = s.Id % 3 == 0 ? .17f : .112f;
            _dark[s.Id * 4] = new(CreateScale(brim, .13f, brim) * CreateTranslation(0, 1.63f, 0) * body, Vector4.One);
            _dark[s.Id * 4 + 1] = new(CreateScale(.62f * .17f, .13f, .62f * .17f) * CreateTranslation(0, 1.63f, 0) * body, Vector4.One);
            for (int foot = 0; foot < 2; foot++)
            {
                float side = foot * 2 - 1, step = pace * Sin(stride + foot * PI);
                _dark[s.Id * 4 + 2 + foot] = new(CreateScale(.062f, .4f, .075f) * CreateRotationX(-.45f * step) *
                    CreateTranslation(.09f * side, .02f + .05f * Max(0, step), .13f * step) * body, Vector4.One);
            }
        }
    }

    public Scene Draw(float tick, CameraPose camera, Crowd crowd, float blend, float aspect)
    {
        Place(crowd, blend);
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, Street.FarPlane);
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 0, -59), Street.Moon, 130), new(camera.Eye, 0),
            new(Street.Moon, Street.Exposure), default, default);
        _scene.LocalLights = Street.Lights(tick, _lights);
        for (int gate = 0; gate < 4; gate++)
            _lanterns[gate] = new(CreateScale(.18f, .26f, .18f) * CreateTranslation(_lights[gate].Position), Vector4.One);
        // A dark garland's bulbs move to the unlit batch. The other copy waits under the street.
        for (int i = 0; i < _lit.Count; i++)
        {
            var light = _lights[Garland(i)];
            var bulb = new Instance(CreateScale(Bulb) * CreateTranslation(light.Position + new Vector3(0, .06f, 0)), Vector4.One);
            var hidden = new Instance(CreateScale(Bulb) * CreateTranslation(light.Position.X, -2, light.Position.Z), Vector4.One);
            bool on = light.Intensity != Vector3.Zero;
            _lit[i] = on ? bulb : hidden;
            _unlit[i] = on ? hidden : bulb;
        }
        return _scene;
    }
}
