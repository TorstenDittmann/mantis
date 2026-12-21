using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// A sundial yard walked twice along the same camera path, first at noon and then at sunset.
/// Fence pickets, pergola slats, a gnomon blade and a hanging wire test cascaded sun shadows.
/// </summary>
public sealed class ProjectGame : Game
{
    public const int Walk = 480, Length = 2 * Walk;
    private Yard? _yard;
    private CameraPose _camera;

    public override string Title => "Meridian";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    protected override void OnReset() => _camera = Path(0);
    protected override void OnTick(GameInput input)
    {
        _camera = Path(Tick);
        if (Tick % Walk == 0) Emit(new("sun", Tick % Length < Walk ? "noon" : "sunset"));
    }

    public static bool Sunset(double tick) => tick % Length >= Walk;

    /// <summary>The same eased dolly in both halves, from the fence corner past the dial to the pergola.</summary>
    public static CameraPose Path(double tick)
    {
        float t = (float)(tick % Walk / Walk);
        float eased = t * t * (3 - 2 * t);
        var from = new CameraPose(new(-7.5f, 1.75f, 8.5f), new(0, .9f, 0), 52 * PI / 180);
        var to = new CameraPose(new(6.8f, 2.3f, 3.2f), new(2.2f, .7f, -3.2f), 46 * PI / 180);
        return CameraPose.Lerp(from, to, eased);
    }

    public override JsonObject State => new()
    {
        ["sun"] = Sunset(Tick) ? "sunset" : "noon",
        ["camera"] = new JsonObject
        {
            ["x"] = Round(_camera.Eye.X, 3), ["y"] = Round(_camera.Eye.Y, 3), ["z"] = Round(_camera.Eye.Z, 3)
        }
    };

    // One bake for each sun. The yard is the same, so both use the same batches. Run `mantis bake` after an edit.
    public override IEnumerable<LightBake> LightBakes() => (_yard ??= new()).Bakes();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_yard ??= new()).Draw(Path(TickAt(blend)), Sunset(TickAt(blend)), aspect);
}

internal sealed class Yard
{
    private static readonly Vector3 Noon = Vector3.Normalize(new(.3f, 1, -.35f));
    private static readonly Vector3 Dusk = Vector3.Normalize(new(-.8f, .17f, -.45f));
    private readonly Scene _scene = new();
    private readonly List<Batch> _still = [];
    private readonly (BakedLight? Light, Batch[] Batches) _noon, _dusk;

    public Yard()
    {
        var stone = new PbrMaterial(new(.42f, .4f, .37f, 1), 0, .85f);
        var timber = new PbrMaterial(new(.36f, .24f, .15f, 1), 0, .7f);
        var iron = new PbrMaterial(new(.09f, .09f, .1f, 1), .8f, .45f);
        var brass = new PbrMaterial(new(.78f, .6f, .3f, 1), 1, .35f);
        var gravel = new PbrMaterial(new(.4f, .38f, .34f, 1), 0, 1);

        // The ground receives shadows. Only objects above it cast.
        Box(gravel, new(0, -.25f, 0), new(48, .5f, 48), RenderPass.Color);

        // Sundial: a pedestal, a dial plate and a two-centimeter gnomon blade.
        Box(stone, new(0, .45f, 0), new(.6f, .9f, .6f));
        Box(brass, new(0, .92f, 0), new(.9f, .04f, .9f));
        Add(brass, CreateScale(.015f, .32f, .5f) * CreateRotationX(-.62f) * CreateTranslation(0, 1.08f, .02f));
        for (int hour = 0; hour < 12; hour++)
        {
            float angle = hour * PI / 6;
            Add(iron, CreateScale(.012f, .006f, .12f) * CreateTranslation(0, 0, .33f) * CreateRotationY(angle)
                * CreateTranslation(0, .943f, 0));
        }

        // Pergola: four posts and fourteen five-centimeter slats.
        foreach (var (x, z) in new[] { (2.6f, -2.2f), (5.4f, -2.2f), (2.6f, -4.8f), (5.4f, -4.8f) })
            Box(timber, new(x, 1.3f, z), new(.12f, 2.6f, .12f));
        Box(timber, new(4, 2.66f, -2.2f), new(3.2f, .12f, .1f));
        Box(timber, new(4, 2.66f, -4.8f), new(3.2f, .12f, .1f));
        for (int i = 0; i < 14; i++)
            Box(timber, new(2.7f + i * .2f, 2.78f, -3.5f), new(.05f, .12f, 3.1f));

        // Picket fence: four-centimeter pickets and two rails.
        for (int i = 0; i < 41; i++)
            Box(timber, new(-6 + i * .25f, .55f, -7), new(.04f, 1.1f, .04f));
        Box(timber, new(-1, .3f, -7.03f), new(10.2f, .06f, .02f));
        Box(timber, new(-1, .9f, -7.03f), new(10.2f, .06f, .02f));

        // A one-centimeter wire between two lamp posts, and a bench for contact shadows.
        Box(iron, new(-4, 1.6f, -1), new(.08f, 3.2f, .08f));
        Box(iron, new(4, 1.6f, 3), new(.08f, 3.2f, .08f));
        var span = new Vector3(8, 0, 4);
        Add(iron, CreateScale(.01f, .01f, span.Length()) * CreateRotationY(Atan2(span.X, span.Z))
            * CreateTranslation(0, 3.05f, 1));
        Box(stone, new(-2.6f, .22f, 2.4f), new(1.6f, .44f, .45f));
        Box(stone, new(-1.2f, .2f, -4), new(.4f, .4f, .4f));

        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _noon = Lit("noon");
        _dusk = Lit("sunset");

        (BakedLight?, Batch[]) Lit(string id)
        {
            var light = assets.BakedLight(id);
            return (light, light?.Apply(_still) ?? [.. _still]);
        }

        void Box(PbrMaterial material, Vector3 center, Vector3 size, RenderPass passes = RenderPass.Both) =>
            Add(material, CreateScale(size) * CreateTranslation(center), passes);

        void Add(PbrMaterial material, Matrix4x4 model, RenderPass passes = RenderPass.Both) =>
            _still.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material },
                [new Instance(model, Vector4.One)]) { Passes = passes });
    }

    /// <summary>The gravel receives light without casting a shadow, but it still bounces the sun under the pergola.</summary>
    public IEnumerable<LightBake> Bakes()
    {
        foreach (var (id, sun) in new[] { ("noon", Noon), ("sunset", Dusk) })
        {
            var bake = new LightBake(id) { Sun = sun };
            foreach (var batch in _still) bake.Add(batch with { Passes = RenderPass.Both });
            yield return bake;
        }
    }

    public Scene Draw(CameraPose camera, bool sunset, float aspect)
    {
        (_scene.BakedLight, var batches) = sunset ? _dusk : _noon;
        _scene.Batches.Clear();
        _scene.Batches.AddRange(batches);
        var sun = sunset ? Dusk : Noon;
        _scene.ViewProjection = camera.ViewProjection(aspect, .1f, 90);
        _scene.ClearColor = sunset ? new(.62f, .38f, .26f, 1) : new(.46f, .66f, .86f, 1);
        // Four cascades cover 45 meters. The single map matrix only seeds culling helpers.
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 40), new(camera.Eye, 0),
            new(sun, sunset ? 1.35f : .8f), default, new(0, 0, 0, 0));
        _scene.SunShadows = new SunShadows { Distance = 45, Softness = .03f, ContactLength = .35f };
        return _scene;
    }
}
