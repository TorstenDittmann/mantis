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
    private const int Period = 720;
    public override string Title => "Foundry";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Period;
    public override Replay<GameInput> Replay { get; } = new([new(Period, GameInput.None)]);
    private Studio? _studio;
    private Vector3 _sun;

    protected override void OnReset() => _sun = Light(0);
    protected override void OnTick(GameInput input)
    {
        _sun = Light(Tick);
        if (Tick % (Period / 2) == 0) Emit(new("reversed", "sun"));
    }

    private static Vector3 Light(double tick)
    {
        double a = tick % Period * (Math.Tau / Period);
        double x = -.89 * Math.Cos(a), y = .40 + .25 * Math.Sin(a), z = .84 + .17 * Math.Sin(a);
        double length = Math.Sqrt(x * x + y * y + z * z);
        return new((float)(x / length), (float)(y / length), (float)(z / length));
    }

    public override JsonObject State => new()
    {
        ["sun"] = new JsonObject
        {
            ["x"] = Round(_sun.X, 5), ["y"] = Round(_sun.Y, 5), ["z"] = Round(_sun.Z, 5)
        }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_studio ??= new()).Draw(Light(TickAt(blend)), aspect);
}

internal sealed partial class Studio
{
    private static readonly Vector3 Eye = new(0, 0, 30);
    private const float PitchX = 3.38f, PitchY = 2.52f;
    private static readonly float[] Roughness = [.20f, .46f, .80f];
    private readonly Scene _scene = new();

    public Studio()
    {
        var packed = Finishes.MakeAtlas();
        _scene.Texture = packed.Texture;
        var sphere = Sphere();
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 3; column++)
        {
            // Hold mesh, orientation and all maps constant across a row.
            bool copper = row == 0;
            var material = new PbrMaterial(Vector4.One, copper ? 1 : 0, Roughness[column],
                Emissive: copper ? Vector3.One : Vector3.Zero, Region: packed.Regions[row]);
            var mesh = new Mesh(sphere.Vertices, sphere.Indices) { Material = material };
            var center = new Vector3((column - 1) * PitchX, (1 - row) * PitchY, 0);
            _scene.Add(mesh, CreateTranslation(center), Vector4.One);
        }
        BuildStand();
    }

    public Scene Draw(Vector3 sun, float aspect)
    {
        float height = Max(8.12f, 13.4f / aspect);
        var camera = new CameraPose(Eye, Vector3.Zero, 2 * Atan(.5f * height / Eye.Z));
        _scene.ViewProjection = camera.ViewProjection(aspect, 1, 64);
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 15),
            new(Eye, 0), new(sun, 1), default, default);
        return _scene;
    }

    private static Mesh Sphere()
    {
        const int slices = 96, stacks = 48, stride = slices + 1;
        var vertices = new Vertex[stride * (stacks + 1)];
        List<uint> indices = [];
        for (int j = 0; j <= stacks; j++)
        for (int i = 0; i <= slices; i++)
        {
            var uv = new Vector2(i / (float)slices, j / (float)stacks);
            var n = Point(uv.X, uv.Y);
            int offset = j * stride + i;
            vertices[offset] = new(n, n, Vector4.One, uv);
            if (i == slices || j == stacks) continue;
            uint a = (uint)offset;
            if (j != 0) indices.AddRange([a, a + stride, a + 1]);
            if (j != stacks - 1) indices.AddRange([a + 1, a + stride, a + stride + 1]);
        }
        return new(vertices, indices.ToArray());
    }

    internal static Vector3 Point(float u, float v)
    {
        float lon = Tau * (u - .5f), lat = PI * (.5f - v);
        return new(Sin(lon) * Cos(lat), Sin(lat), Cos(lon) * Cos(lat));
    }
}
