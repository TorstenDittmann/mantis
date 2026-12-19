using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Mapped rows add nearest-filtered RGBA8 base and emissive maps: two rows of base texels and one emissive texel.
internal sealed record Swatch(float[] Base, float Metal, float Rough, float[] Glow, Dictionary<string, float[]> Parameters,
    float[][] Instances, int[]? BaseMap = null, int[]? EmissiveMap = null);
internal sealed record Grid(int Columns, float[] Eye, float[][] Suns, float[] VertexTint, string Surface, Swatch[] Rows);

[JsonSerializable(typeof(Grid))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // One quad shared by every row. Each row is one material instance drawn once with
    // a column per instance color. The shadow projection stays outside the grid.
    private static SurfaceShader? _shader;

    private static Scene Build(string input, int index)
    {
        var grid = JsonSerializer.Deserialize(input, FixtureJson.Default.Grid)!;
        var sun = grid.Suns[index];
        // Load once, as a game would through Assets. Every row instantiates the same program.
        var shader = _shader ??= SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(grid.Surface)));
        var color = new Vector4(grid.VertexTint[0], grid.VertexTint[1], grid.VertexTint[2], grid.VertexTint[3]);
        Vertex[] quad =
        [
            new(new(0, 0, 0), Vector3.UnitZ, color, new(0, 0)), new(new(0, -1, 0), Vector3.UnitZ, color, new(0, 1)),
            new(new(1, -1, 0), Vector3.UnitZ, color, new(1, 1)), new(new(1, 0, 0), Vector3.UnitZ, color, new(1, 0))
        ];
        uint[] indices = [0, 1, 2, 0, 2, 3];
        Vector2[] uv1 = [.. quad.Select(v => v.UV)];
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.CreateTranslation(4, 0, 0), new(new Vector3(grid.Eye), 0),
                new(Vector3.Normalize(new Vector3(sun)), sun[3]), default, default)
        };
        int rows = grid.Rows.Length;
        for (int row = 0; row < rows; row++)
        {
            var tile = grid.Rows[row];
            var material = shader.CreateMaterial(new PbrMaterial(new(new Vector3(tile.Base), 1), tile.Metal, tile.Rough,
                new(tile.Glow)));
            foreach (var (name, value) in tile.Parameters)
                material = material.With(name, new Vector4(value[0], value[1], value[2], value[3]));
            var instances = tile.Instances.Select((c, column) => new Instance(
                Matrix4x4.CreateScale(2f / grid.Columns, 2f / rows, 1) *
                Matrix4x4.CreateTranslation(2f * column / grid.Columns - 1, 1 - 2f * row / rows, .4f),
                new(c[0], c[1], c[2], c[3]))).ToArray();
            var mesh = new Mesh(quad, indices) { Shading = material };
            if (tile.BaseMap is { } basePixels)
            {
                // The function starts from these samples. Map 0 uses UV1 and the emissive map UV0.
                mesh = new Mesh(quad, indices)
                {
                    Shading = material, Uv1 = uv1,
                    Maps = new SurfaceMaps(
                        BaseColor: new TextureMap(new Atlas(1, 2, [.. basePixels.Select(b => (byte)b)]), 1,
                            33071, 33071, 9728, 9728),
                        Emissive: new TextureMap(new Atlas(1, 1, [.. tile.EmissiveMap!.Select(b => (byte)b)]), 0,
                            33071, 33071, 9728, 9728),
                        DoubleSided: true)
                };
            }
            scene.Batches.Add(new(mesh, instances) { Passes = RenderPass.Color });
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string json, int index) => Renderer.Render(Build(json, index));
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Surface grid", "review");
        string input = Console.In.ReadToEnd();
        for (int i = 0; i < int.Parse(args[2]); i++)
            host.Draw(Build(input, i), $"{i}.png");
        Console.WriteLine($"{{\"surfacePipelines\":{host.SurfacePipelines}}}");
    }
#endif
}
