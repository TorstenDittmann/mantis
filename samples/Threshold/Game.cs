using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    private Shot _shot;
    private Garden? _garden;

    public override string Title => "Threshold";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Shot.Length;
    public override Replay<GameInput> Replay { get; } = new([new(Shot.Length, GameInput.None)]);

    protected override void OnReset() => _shot = Shot.At(0);
    protected override void OnTick(GameInput input)
    {
        _shot = Shot.At(Tick);
        if (Tick == Shot.FullOpen) Emit(new("opened", "door"));
        if (Tick == Shot.Length - Shot.Start) Emit(new("closed", "door"));
        if (IsComplete) Emit(new("returned", "camera"));
    }

    public override JsonObject State => new()
    {
        ["door"] = new JsonObject { ["angle"] = Round(_shot.Angle, 4) },
        ["camera"] = new JsonObject
        {
            ["x"] = Round(_shot.Eye.X, 3), ["y"] = Round(_shot.Eye.Y, 3), ["z"] = Round(_shot.Eye.Z, 3)
        }
    };

    // Bounced light for the still parts of the set. Run `mantis bake` after moving them or the sun.
    public override IEnumerable<LightBake> LightBakes() => [(_garden ??= new(Assets.Load(typeof(ProjectGame).Assembly))).Bake()];

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_garden ??= new(Assets.Load(typeof(ProjectGame).Assembly))).Draw(Shot.At(TickAt(blend)), aspect);
}

internal readonly record struct Shot(Vector3 Eye, Vector3 Aim, float Phase, float Angle)
{
    public const int Length = 960, Start = 72, FullOpen = 219;

    public static Shot At(double tick)
    {
        double t = tick % Length;
        double phase = t * (Math.Tau / Length);
        double u = .5 - .5 * Math.Cos(phase);
        double z = 4.44 - 6.68 * u;
        // Narrow the horizontal orbit at the jamb, traversing the actual opening.
        double x = .05 + (.26 + .78 * Math.Sin(phase)) * z * z / (1.58 + z * z);
        double y = 1.59 - .284 * u + .114 * Math.Sin(2 * phase);
        var eye = new Vector3((float)x, (float)y, (float)z);
        var aim = new Vector3(0, (float)(1.645 - .501 * u), (float)(-.21 - 5.64 * u));
        double a = Math.Clamp((Math.Min(t, Length - t) - Start) / (FullOpen - Start), 0, 1);
        return new(eye, aim, (float)phase, (float)(-.5 * Math.PI * a * a * (3 - 2 * a)));
    }
}

internal sealed partial class Garden
{
    private static readonly Vector3 Well = new(0, 0, -5.85f);
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.63f, 1, .715f));
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(new(0, 1.39f, -3.9f), Sun, 14);
    private readonly Scene _scene = new()
    {
        ClearColor = new(.29f, .636f, 1, 1), HdrExposure = -.21f,
        LocalLights =
        [
            LocalLight.Point(new(1.28f, 1.89f, 1.37f), new(3.56f, 2.21f, 1.17f), 3.95f),
            LocalLight.Point(new(-1.24f, 2.69f, -4.42f), new(6.91f, 5.49f, 3.54f), 5.14f)
        ]
    };
    private readonly ModelPose _entrance;
    private readonly Mesh _inlay;
    private readonly DynamicInstances _leaf = new(1);
    private readonly Matrix4x4 _worldToHinge;
    private readonly Batch[] _still;
    private readonly int _hinge, _fixed;
    private readonly Matrix4x4 _closed;
    private readonly Random _rng = new(1286);
    private float Range(float low, float high) => float.Lerp(low, high, _rng.NextSingle());

    public Garden(Assets assets)
    {
        var entrance = assets.Scene("courtyard");
        _entrance = entrance.CreatePose();
        _hinge = entrance.FindNode("LeafPivot");
        _closed = _entrance.GetLocal(_hinge);
        // Report the leaf, its hardware and the inlay as the door in State when picked.
        _entrance.Label(_hinge, "door");
        _scene.Environment = new(Daylight.Sky());
        Matrix4x4.Invert(_entrance.GetWorld(_hinge), out _worldToHinge);
        _inlay = Glaze(assets.Mesh("filigree"), .58f, .29f, "brass", .3f);
        Surfaces(assets.Mesh("amphora"));
        Paving();
        Place(Prop(assets.Mesh("archivolt"), .24f, .392f, "stone", 1f), Vector3.Zero, Vector3.One, 0xffffff);
        Facade(assets.Mesh("lantern"), assets.Mesh("flowerbox"));
        Arcade(assets.Mesh("colonnette"));
        Fountain(assets.Mesh("basin"), assets.Mesh("kingfisher"));
        Planting();
        foreach (var part in _parts)
            _scene.Batches.Add(new(part.Mesh, part.Items.ToArray()) { Passes = part.Passes });
        _parts.Clear();
        _still = [.. _scene.Batches];
        _scene.BakedLight = assets.BakedLight("threshold");
        if (_scene.BakedLight is { } baked)
        {
            _scene.Batches.Clear();
            _scene.Batches.AddRange(baked.Apply(_still));
        }
        _fixed = _scene.Batches.Count;
    }

    /// <summary>
    /// Flat masonry takes lightmaps. Turned pots, carvings and leaves read the probes, and so does the door, which
    /// moves and is left out. The paving is drawn without a shadow but still reflects the sun.
    /// </summary>
    public LightBake Bake()
    {
        var bake = new LightBake("threshold")
        {
            Sun = Sun, Environment = _scene.Environment, Texture = _scene.Texture!, LocalLights = _scene.LocalLights!,
            ProbeVolume = new(new(-3.5f, .15f, -8.5f), new(3.5f, 3.6f, 4.8f)), ProbeSpacing = 1
        };
        foreach (var batch in _still)
            if ((batch.Passes & RenderPass.Color) != 0)
                bake.Add(batch with { Passes = RenderPass.Both }, lightmap: batch.Mesh.Vertices.Length <= 24);
        return bake;
    }

    // The fanlight bends the garden behind it. An exporter's KHR_materials_transmission,
    // KHR_materials_ior and KHR_materials_volume would carry the same values. Wrap the
    // imported buffers once, so the pose keeps reusing them.
    private Mesh? _glass, _glassSource;
    private Mesh Refractive(Mesh source)
    {
        if (!ReferenceEquals(source, _glassSource))
        {
            _glassSource = source;
            _glass = new Mesh(source.Vertices, source.Indices)
            {
                Material = source.Material, Uv1 = source.Uv1,
                Maps = source.Maps! with { Transmission = .85f, Ior = 1.52f, Thickness = .03f }
            };
        }
        return _glass!;
    }

    public Scene Draw(Shot shot, float aspect)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var camera = new CameraPose(shot.Eye, shot.Aim, Min(1.63f, Max(.866f, 2 * Atan(.63f / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .04f, 54);
        _scene.Lighting = new(_shadow, new(shot.Eye, 0), new(Sun, 1), default, default);
        // Rotate about the imported hinge in local space. Straps and lock follow the leaf.
        _entrance.SetLocal(_hinge, CreateRotationY(shot.Angle) * _closed);
        int first = _scene.Batches.Count;
        _entrance.AppendTo(_scene);
        for (int i = first; i < _scene.Batches.Count; i++)
            if (_scene.Batches[i].Mesh.Maps is { Alpha: AlphaMode.Blend })
                _scene.Batches[i] = _scene.Batches[i] with { Mesh = Refractive(_scene.Batches[i].Mesh) };
        // The Sculta inlay uses closed doorway coordinates. Bind it to the imported joint.
        _leaf[0] = new(_worldToHinge * _entrance.GetWorld(_hinge), Vector4.One);
        _scene.Batches.Add(_leaf.Bind(_inlay, RenderPass.Both) with { Id = "door" });
        Spray(shot.Phase);
        return _scene;
    }
}
