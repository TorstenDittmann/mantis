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
    private const int Period = 960;
    public override string Title => "Clerestory";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Period;
    public override Replay<GameInput> Replay { get; } = new([new(Period, GameInput.None)]);
    private Library? _library;
    private Shot _shot;

    protected override void OnReset() => _shot = Shot.At(0);
    protected override void OnTick(GameInput input)
    {
        _shot = Shot.At(Tick % Period);
        if (Tick == Period / 2) Emit(new("dimmed", "exposure"));
        if (Tick == Period) Emit(new("returned", "camera"));
    }

    public override JsonObject State => new()
    {
        ["camera"] = new JsonObject
        {
            ["x"] = Round(_shot.Eye.X, 3), ["y"] = Round(_shot.Eye.Y, 3), ["z"] = Round(_shot.Eye.Z, 3)
        },
        ["exposure"] = new JsonObject { ["stops"] = Round(_shot.Stops, 3) }
    };

    // Bounced light for the still parts of the set. Run `mantis bake` after moving them or the sun.
    public override IEnumerable<LightBake> LightBakes() => [(_library ??= new()).Bake()];

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_library ??= new()).Draw(Shot.At(TickAt(blend) % Period), aspect);

    internal readonly record struct Shot(float Phase, Vector3 Eye, Vector3 Target, float Stops)
    {
        public static Shot At(double tick)
        {
            double a = tick * (Math.Tau / Period);
            // Ease the sideways travel as the lectern comes to the centre.
            // The camera still glides through the turn at both ends.
            float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            s *= .68f + .32f * c;
            // Dwell on the panes as the dolly turns. Ease the iris independently of the camera.
            float t = (1 - c) * .5f;
            float stops = .35f - 2 * t * t * (3 - 2 * t);
            return new((float)a, new(.96f * s + .22f * c, 1.98f - .28f * c + .17f * s, 4.55f + 3.15f * c),
                new(.25f * s, 4.19f - .28f * c, -7.9f), stops);
        }
    }
}

internal sealed partial class Library
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.85f, 1, -.49f));
    private static readonly int[] Signs = [-1, 1];
    private static readonly Instance[] Unit = [new(Identity, Vector4.One)];
    private const float HalfWidth = 5.5f, Bay = 4.7f, Back = -Bay * 2;
    private readonly Scene _scene = new()
    {
        Grading = new ColorGrading(Temperature: -.055f, Contrast: 1.035f, Saturation: .96f) { DarkHue = .34f },
        // Warm light across the manuscript from the two standards, then
        // a cooler wash from the rose and amber bounce above the tables.
        LocalLights =
        [
            LocalLight.Point(new(-1.54f, 2.74f, -5.18f), new(4.9f, 2.64f, .92f), 4.8f),
            LocalLight.Point(new(1.54f, 2.74f, -5.18f), new(4.9f, 2.64f, .92f), 4.8f),
            LocalLight.Point(new(-1.12f, 6.84f, -5.08f), new(15.8f, 25.7f, 54.6f), 10.5f),
            LocalLight.Point(new(.34f, 3.68f, 1.72f), new(14.2f, 7.88f, 3.78f), 7.4f)
        ]
    };
    private readonly Batch[] _still;
    private readonly StaticGeometry _carvings;
    private readonly int _fixedBatches;
    private readonly Random _rng = new(1469);
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(new(0, 4, 0), Sun, 24);
    private float Range(float a, float b) => float.Lerp(a, b, _rng.NextSingle());

    public Library()
    {
        var atlas = PbrAtlas.Pack(GlassColors(), FloorMaps(), HazeMaps(), Manuscript());
        _scene.Texture = atlas.Texture;
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _lantern = new(assets.Mesh("lantern"), .52f, .308f, "brass", 0.4f);
        _vault = new(assets.Mesh("vault"), .14f, .612f, "plaster", 1.2f);
        _lancet = new(assets.Mesh("lancet"), .31f, .523f, "stone", 0.8f);
        _pier = new(assets.Mesh("pier"), .09f, .714f, "stone", 1f);
        _balcony = new(assets.Mesh("gallery"), .155f, .57f, "grain", 0.8f);
        _tracery = new(assets.Mesh("tracery"), .34f, .376f, "stone", 0.6f);
        _pilaster = new(assets.Mesh("pilaster"), .13f, .51f, "stone", 0.8f);
        _desk = new(assets.Mesh("readingTable"), .12f, .456f, "grain", 0.6f);
        _binding = new(assets.Mesh("binding"), .09f, .512f, "cast", 0.3f);
        _stand = new(assets.Mesh("standard"), .45f, .318f, "brass", 0.4f);
        _dais = new(assets.Mesh("dais"), .166f, .459f, "stone", 0.9f);
        _lectern = new(assets.Mesh("lectern"), .33f, .379f, "grain", 0.5f);
        Floor(atlas.Regions[1]);
        Nave();
        Rose();
        ReadingRoom();
        Lectern(atlas.Regions[3]);
        foreach (var group in new[] { _stone, _wood, _brass, _iron, _lantern, _pier, _balcony, _vault, _lancet,
                     _tracery, _pilaster, _desk, _binding, _stand, _dais, _lectern })
            _scene.Add(group.Mesh, group.Items.ToArray());
        _still = [.. _scene.Batches];
        _scene.BakedLight = assets.BakedLight("clerestory");
        if (_scene.BakedLight is { } baked)
        {
            _scene.Batches.Clear();
            _scene.Batches.AddRange(baked.Apply(_still));
        }
        var glass = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(12), Region: atlas.Regions[0]);
        _scene.Batches.Add(new(new(_panes.ToArray(), _indices.ToArray()) { Material = glass }, Unit)
            { Passes = RenderPass.Color });
        _panes.Clear();
        _indices.Clear();
        PrepareHaze(atlas.Regions[2]);

        // The gallery, desks and lanterns extend behind the camera as it moves up the aisle.
        // Keep their full shadow draws and let the camera pick out pairs of nearby carvings.
        var carvings = new List<Batch>();
        for (int i = 0; i < _scene.Batches.Count; i++)
        {
            var batch = _scene.Batches[i];
            if (batch.Passes != RenderPass.Both || batch.Instances.Length < 4 || batch.Mesh.IndexCount < 7500)
                continue;
            carvings.Add(batch with { Passes = RenderPass.Color });
            _scene.Batches[i] = batch with { Passes = RenderPass.Shadow };
        }
        _carvings = new(carvings, clusterSize: 2);
        _fixedBatches = _scene.Batches.Count;
    }

    /// <summary>
    /// Sun through the lancets and the light of the two reading standards. Walls, vault ribs and the floor take
    /// lightmaps. Carved and cast models read the probes. The glass panes glow by themselves and let the sun in.
    /// </summary>
    public LightBake Bake()
    {
        var bake = new LightBake("clerestory")
        {
            Sun = Sun, Texture = _scene.Texture!, LocalLights = _scene.LocalLights!.Take(2).ToArray(),
            ProbeVolume = new(new(-5, .3f, -8.8f), new(5, 9, 8.8f)), ProbeSpacing = 1.5f
        };
        foreach (var batch in _still)
            bake.Add(batch with { Passes = RenderPass.Both }, lightmap: batch.Mesh.Vertices.Length <= 24);
        return bake;
    }

    public Scene Draw(ProjectGame.Shot shot, float aspect)
    {
        float fov = Min(1.72f, Max(1.035f, 2 * Atan(.7f / aspect)));
        var camera = new CameraPose(shot.Eye, shot.Target, fov);
        _scene.ViewProjection = camera.ViewProjection(aspect, .08f, 60);
        _scene.Lighting = new(_shadow, new(shot.Eye, 0), new(Sun, 1.17f), default, default);
        _scene.HdrExposure = shot.Stops;
        _scene.Batches.RemoveRange(_fixedBatches, _scene.Batches.Count - _fixedBatches);
        _carvings.AppendVisible(_scene);
        AnimateHaze(shot);
        return _scene;
    }
}
