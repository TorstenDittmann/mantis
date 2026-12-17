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

    public override Scene Draw(bool is3D, float aspect, float yaw) => (_library ??= new()).Draw(_shot, aspect);

    internal readonly record struct Shot(float Phase, Vector3 Eye, Vector3 Target, float Stops)
    {
        public static Shot At(int tick)
        {
            double a = tick * (Math.Tau / Period);
            float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
            return new((float)a, new(1.14f * s + .32f * c, 1.98f - .28f * c + .28f * s, 4.55f + 3.15f * c),
                new(.42f * s, 4.13f - .32f * c, -7.9f), c - .65f);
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
    private readonly Scene _scene = new();
    private readonly Random _rng = new(1469);
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(new(0, 4, 0), Sun, 24);
    private float Range(float a, float b) => float.Lerp(a, b, _rng.NextSingle());

    public Library()
    {
        var atlas = PbrAtlas.Pack(GlassColors(), FloorMaps(), HazeMaps(), Manuscript());
        _scene.Texture = atlas.Texture;
        Floor(atlas.Regions[1]);
        Nave();
        Rose();
        ReadingRoom();
        Lectern(atlas.Regions[3]);
        foreach (var group in new[] { _stone, _wood, _brass, _iron, _round, _gilt })
            _scene.Add(group.Mesh, group.Items.ToArray());
        var glass = new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(12), Region: atlas.Regions[0]);
        _scene.Batches.Add(new(new(_panes.ToArray(), _indices.ToArray()) { Material = glass }, Unit)
            { Passes = RenderPass.Color });
        _panes.Clear();
        _indices.Clear();
        PrepareHaze(atlas.Regions[2]);
    }

    public Scene Draw(ProjectGame.Shot shot, float aspect)
    {
        float fov = Min(1.72f, Max(1.035f, 2 * Atan(.7f / aspect)));
        var camera = new CameraPose(shot.Eye, shot.Target, fov, .014f * Sin(shot.Phase));
        _scene.ViewProjection = camera.ViewProjection(aspect, .08f, 60);
        _scene.Lighting = new(_shadow, new(shot.Eye, 0), new(Sun, 1.17f), default, default);
        _scene.HdrExposure = shot.Stops;
        AnimateHaze(shot);
        return _scene;
    }
}
