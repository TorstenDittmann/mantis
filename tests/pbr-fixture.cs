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

internal sealed record Swatch(float[] Base, float Metal, float Rough, float[] Glow, float Scale, float Occlusion,
    int Block, float[] Uv, bool ZeroNormal);
internal sealed record Light(float[] Sun, float[] Eye, float[] Haze, float[]? Away = null, float[]? Glow = null);
internal sealed record Grid(int Columns, Light[] Lights, float[] VertexTint, float[] InstanceTint,
    byte[][][] Maps, Swatch[] Swatches);

[JsonSerializable(typeof(Grid))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // Each swatch is a flat quad in clip space. Keep the shadow projection
    // outside the grid to isolate the direct BRDF and ambient contribution.
    private static Scene Build(string input, int index)
    {
        var grid = JsonSerializer.Deserialize(input, FixtureJson.Default.Grid)!;
        var light = grid.Lights[index];
        var sun = light.Sun;
        int rows = grid.Swatches.Length / grid.Columns;
        var atlas = PbrAtlas.Pack(grid.Maps.Select(maps => new PbrMaps(
            new(2, 2, maps[0]), new(2, 2, maps[1]), new(2, 2, maps[2]), new(2, 2, maps[3]))).ToArray());
        var scene = new Scene
        {
            Texture = atlas.Texture,
            Lighting = new Lighting(Matrix4x4.CreateTranslation(4, 0, 0), new(new Vector3(light.Eye), 0),
                new(Sun(new Vector3(sun)), sun[3]), default, new(light.Haze))
        };
        if (light.Away != null) scene.HazeAway = new(light.Away);
        if (light.Glow != null) scene.HazeGlow = new(light.Glow);
        for (int i = 0; i < grid.Swatches.Length; i++)
        {
            var tile = grid.Swatches[i];
            Vertex Corner(float u, float v)
            {
                float x = 2 * (i % grid.Columns + u) / grid.Columns - 1;
                float y = 1 - 2 * (i / grid.Columns + v) / rows;
                var uv = new Vector2(tile.Uv[0] + u * tile.Uv[2], tile.Uv[1] + v * tile.Uv[3]);
                return new(new(x, y, .4f), tile.ZeroNormal ? default : Vector3.UnitZ, new(grid.VertexTint), uv);
            }
            var mesh = new Mesh([Corner(0, 0), Corner(0, 1), Corner(1, 1), Corner(1, 0)], [0, 1, 2, 0, 2, 3])
            {
                Material = new PbrMaterial(new(new Vector3(tile.Base), 1), tile.Metal, tile.Rough, new(tile.Glow),
                    tile.Scale, tile.Occlusion, tile.Block < 0 ? null : atlas.Regions[tile.Block])
            };
            scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, new(grid.InstanceTint))]) { Passes = RenderPass.Color });
        }
        return scene;
    }

    // A zero direction is a scene without a sun.
    private static Vector3 Sun(Vector3 direction) =>
        direction == Vector3.Zero ? direction : Vector3.Normalize(direction);

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(string json, int index) => Renderer.Render(Build(json, index));
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "PBR grid", "review");
        string input = Console.In.ReadToEnd();
        for (int i = 0; i < int.Parse(args[2]); i++)
            host.Draw(Build(input, i), $"{i}.png");
    }
#endif
}
