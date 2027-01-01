using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Eight columns, one per material input, seen through an orthographic camera. Columns 0 to 5 stand in
// front of a background that is a wall above the middle and a nearer floor below it. Columns 6 and 7 show
// the shaded sky. inputs-smoke.cs derives every checked pixel from the same numbers. Keep them in sync.
internal static partial class Program
{
    private static readonly Vector3 Eye = new(0, 0, 8);
    private static readonly Vector4 Wall = new(.1f, .3f, .6f, 1), Floor = new(.8f, .2f, .1f, 1);
    private static Dictionary<string, SurfaceShader>? _shaders;
    private static MaterialGlobals? _globals;
    private static StaticGeometry? _split;
    private static readonly Vector4[] Data = [new(1, 0, .5f, 0), new(0, .75f, 0, 0)];
    private static bool _swapped;

    private static Mesh Rect(float x0, float y0, float x1, float y1, float z, ShaderMaterial material)
    {
        Vertex Corner(float x, float y) => new(new(x, y, z), Vector3.UnitZ, Vector4.One, new((x - x0) / (x1 - x0), (y1 - y) / (y1 - y0)));
        return new Mesh([Corner(x0, y0), Corner(x1, y0), Corner(x1, y1), Corner(x0, y1)], [0, 1, 2, 0, 2, 3]) { Shading = material };
    }

    // A cube around the origin with every face drawn, for the sky.
    private static Mesh Cube(float size, ShaderMaterial material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var n = new Vector3(axis == 0 ? sign : 0, axis == 1 ? sign : 0, axis == 2 ? sign : 0);
                var u = axis == 0 ? Vector3.UnitY : Vector3.UnitX;
                var v = Vector3.Cross(n, u);
                uint start = (uint)vertices.Count;
                foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                    vertices.Add(new((n + a * u + b * v) * size, -n, Vector4.One, default));
                indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
            }
        return new Mesh([.. vertices], [.. indices]) { Surface = Surface.Sky, Shading = material };
    }

    private static float Left(int column) => -3 + .75f * column;

    private static TextureMap Image(int width, int height, byte[] pixels) =>
        new(new Atlas(width, height, pixels), 0, 33071, 33071, 9728, 9728);

    private static Scene Build(string surfaces, int frame)
    {
        _shaders ??= JsonSerializer.Deserialize<Dictionary<string, string>>(surfaces)!
            .ToDictionary(kv => kv.Key, kv => SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(kv.Value))));
        var white = new PbrMaterial(Vector4.One, 0, 1);
        ShaderMaterial Material(string id, MaterialState state = default) => _shaders[id].CreateMaterial(white, state);
        // The globals a game sets once per frame. noise is one texel, glow scales it.
        if (_globals == null)
        {
            _globals = new MaterialGlobals(["glow"], [Vector4.One], [new("noise", MaterialTextureKind.Data)]);
            _globals["glow"] = new(.5f, .25f, 1, 0);
            _globals.SetTexture("noise", Image(1, 1, [255, 255, 128, 255]));
        }
        var scene = new Scene
        {
            ClearColor = new(0, 0, 0, 1),
            ViewProjection = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(6, 3, .1f, 20),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 8, 1024), new(Eye, 0),
                new(0, 0, 0, 1), default, default),
            Globals = _globals
        };
        var background = Material("flat");
        scene.Batches.Add(Draw(Rect(-4, 0, Left(6), 2, -1, background), Wall, RenderPass.Color));
        scene.Batches.Add(Draw(Rect(-4, -2, Left(6), 0, -.75f, background), Floor, RenderPass.Color));
        var mix = new MaterialState { Blend = MaterialBlend.Mix };
        Column(0, Material("fade", mix), RenderPass.Transparent);
        Column(1, Material("refract", mix), RenderPass.Transparent);
        // ramp: black then white. tint: one sRGB texel. volume: two slices along Z.
        var textured = Material("textured")
            .With("ramp", Image(2, 1, [0, 0, 0, 255, 255, 255, 255, 255]))
            .With("tint", Image(1, 1, [128, 128, 128, 255]))
            .With("volume", new VolumeTexture(1, 1, 2, [64, 64, 64, 255, 192, 192, 192, 255]) { Linear = false, Wrap = 33071 });
        Column(2, textured, RenderPass.Color);
        Column(3, Material("global"), RenderPass.Color);
        // Two instances, the upper and the lower half, each with its own data. Column 5 has none.
        var half = Rect(Left(4), 0, Left(5), 2, -.5f, Material("data"));
        Matrix4x4[] models = [Matrix4x4.Identity, Matrix4x4.CreateTranslation(0, -2, 0)];
        var colored = new Batch(half, [new(models[0], Vector4.One), new(models[1], Vector4.One)])
        {
            Passes = RenderPass.Color, Data = Data
        };
        if (_swapped != (frame == 2))
        {
            (Data[0], Data[1]) = (Data[1], Data[0]);
            InstanceData.MarkChanged(Data);
            _swapped = frame == 2;
        }
        if (frame == 0) scene.Batches.Add(colored);
        else (_split ??= new StaticGeometry([colored], 1)).AppendVisible(scene);
        var bare = Rect(Left(5), 0, Left(6), 2, -.5f, Material("data"));
        scene.Batches.Add(new Batch(bare, [new(models[0], Vector4.One), new(models[1], Vector4.One)]) { Passes = RenderPass.Color });
        scene.Batches.Add(Draw(Cube(10, Material("sky", new() { Fog = false })), Vector4.One, RenderPass.Color));
        return scene;

        void Column(int column, ShaderMaterial material, RenderPass pass) =>
            scene.Batches.Add(Draw(Rect(Left(column), -2, Left(column + 1), 2, -.5f, material), Vector4.One, pass));
    }

    private static Batch Draw(Mesh mesh, Vector4 color, RenderPass passes) =>
        new(mesh, [new(Matrix4x4.Identity, color)]) { Passes = passes };

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string surfaces, int frame) => Renderer.Render(Build(surfaces, frame));
#else
    public static void Main(string[] args)
    {
        string surfaces = Console.In.ReadToEnd().Trim();
        using var host = new NativeHost(192, 96, true, "Inputs", args[0]);
        for (int i = 1; i < args.Length; i++)
        {
            host.Draw(Build(surfaces, int.Parse(args[i])), $"{args[0]}-{i - 1}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { pipelines = host.SurfacePipelines, samples = host.LitSamples }));
        }
    }
#endif
}
