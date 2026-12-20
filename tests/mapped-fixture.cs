using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    private const int Nearest = 9728, Linear = 9729, NearestMip = 9984, Mirror = 33648, Clamp = 33071;
    private const float Alpha = .77f;
    private static readonly TextureMap Paint = Texels(2, 2,
        [198, 31, 22, 255, 23, 205, 80, 255, 34, 79, 218, 255, 235, 175, 41, 255]);
    private static readonly TextureMap Coverage = Texels(2, 2,
        [180, 96, 61, 255, 142, 110, 219, 64, 40, 178, 203, 191, 224, 157, 99, 128]);
    private static readonly SurfaceMaps Painted = new(Emissive: Paint);
    private static readonly SurfaceMaps Mask = new(BaseColor: Coverage with { TexCoord = 1 },
        Alpha: AlphaMode.Mask, Cutoff: .42f);
    private static readonly Scene Empty = Studio(Vector3.UnitX), Grid = Board();
    private static readonly Scene Shadow = ShadowTest(false), Local = ShadowTest(true);
    private static readonly Batch Plain = Grid.Batches[^1];
    // Keep all geometry identities unchanged when requesting a mip filter.
    private static readonly Batch Mipped = Plain with
    {
        Mesh = new Mesh(Plain.Mesh.Vertices, Plain.Mesh.Indices)
        {
            Uv1 = Plain.Mesh.Uv1, Material = Plain.Mesh.Material,
            Maps = new SurfaceMaps(Emissive: Paint with { MinFilter = NearestMip })
        }
    };

    private static TextureMap Texels(int width, int height, byte[] data) =>
        new(new Atlas(width, height, data), MinFilter: Nearest, MagFilter: Nearest);

    private static Scene Studio(Vector3 sun)
    {
        Vector3 eye = new(0, 0, 8);
        var camera = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreateOrthographic(6, 3, .1f, 20);
        return new Scene
        {
            ClearColor = new(0, 0, 1, 1), ViewProjection = camera,
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8, 1024),
                new(eye, 0), new(sun, 1), default, default)
        };
    }

    private static PbrMaterial Ink(Vector3 emission, float alpha = 1) =>
        new(new(0, 0, 0, alpha), 0, 1, emission);

    private static Batch Tile(int column, int row, SurfaceMaps? maps, PbrMaterial? material = null,
        Vector2 offset = default, float scale = 1, bool reverse = false, bool mirror = false,
        float opacity = 1, float depth = 0, RenderPass pass = RenderPass.Color)
    {
        Vertex Corner(float u, float v) =>
            new(new(u - .5f, .5f - v, 0), Vector3.UnitZ, new(1, 1, 1, opacity), offset + scale * new Vector2(u, v));
        var mesh = new Mesh([Corner(0, 1), Corner(1, 1), Corner(1, 0), Corner(0, 0)],
            reverse ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3])
        {
            Material = material ?? Ink(Vector3.One), Maps = maps,
            Uv1 = maps == null ? null : [new(0, 0), new(1, 0), new(1, 1), new(0, 1)]
        };
        var model = Matrix4x4.CreateScale(mirror ? -1 : 1, 1, 1)
            * Matrix4x4.CreateTranslation(column - 2.5f, 1 - row, depth);
        return new Batch(mesh, [new(model, new(1, 1, 1, opacity))]) { Passes = pass };
    }

    private static Scene Board()
    {
        // Grazing sunlight leaves flat cards lit only by emission and ambient.
        var board = Studio(Vector3.UnitX);
        var list = board.Batches;
        list.Add(Tile(0, 0, Painted));
        list.Add(Tile(1, 0, new(Emissive: Paint with { TexCoord = 1 })));
        Vector2 shifted = new(1, -1);
        list.Add(Tile(2, 0, Painted, offset: shifted));
        list.Add(Tile(3, 0, new(Emissive: Paint with { WrapS = Mirror, WrapT = Mirror }), offset: shifted));
        list.Add(Tile(4, 0, new(Emissive: Paint with { WrapS = Clamp, WrapT = Clamp }), offset: shifted));
        list.Add(Tile(5, 0, new(Emissive: Paint with { WrapS = Mirror }), offset: shifted));

        list.Add(Tile(0, 1, Painted, reverse: true));
        list.Add(Tile(1, 1, Painted with { DoubleSided = true }, reverse: true));
        list.Add(Tile(2, 1, Painted, mirror: true));
        list.Add(Tile(3, 1, Painted, reverse: true, mirror: true));
        var red = Ink(Vector3.UnitX, Alpha);
        list.Add(Tile(4, 1, Mask, red, opacity: Alpha));
        list.Add(Tile(5, 1, Mask with { Alpha = AlphaMode.Opaque }, red, opacity: Alpha));

        // Two identical transparent cards, one in front of green and one behind.
        for (int column = 0; column < 2; column++)
        {
            list.Add(Tile(column, 2, new(), Ink(Vector3.UnitY)));
            list.Add(Tile(column, 2, new(BaseColor: Coverage, Alpha: AlphaMode.Blend), red,
                opacity: Alpha, depth: column == 0 ? .5f : -.5f, pass: RenderPass.Transparent));
        }
        // Paint supplies sRGB emission and linear occlusion through separate slots.
        var all = new SurfaceMaps(Coverage, Texels(1, 1, [204, 128, 230, 255]),
            Texels(1, 1, [0, 153, 192, 255]), Paint with { TexCoord = 1 }, Paint);
        list.Add(Tile(2, 2, all, new PbrMaterial(Vector4.One, .7f, .8f, new(.15f), .65f, .75f)));
        list.Add(Tile(3, 2, new(BaseColor: Coverage), new PbrMaterial(Vector4.One, 0, 1)));
        list.Add(Tile(4, 2, new(Emissive: Paint with { MagFilter = Linear }), offset: new(.5f), scale: 0));
        list.Add(Tile(5, 2, Painted, offset: new(.25f), scale: 64));
        return board;
    }

    private static Scene ShadowTest(bool local)
    {
        var scene = Studio(local ? Vector3.UnitX : Vector3.UnitZ);
        var floor = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
            { Material = new PbrMaterial(new(.4f, .4f, .4f, 1), 0, 1) };
        var model = Matrix4x4.CreateScale(6, 3, .1f) * Matrix4x4.CreateTranslation(0, 0, -.05f);
        scene.Batches.Add(new(floor, [new(model, Vector4.One)]) { Passes = RenderPass.Color });
        if (local)
        {
            // The light looks at the receiver on its final (-Z) face. Every face ends
            // with a cutout. Leaving that pipeline bound culls the next face's first
            // caster, a reverse-wound standard card that should cast on both sides.
            scene.LocalLights = [LocalLight.Point(new(0, 0, 4), new(80, 0, 0), 8, shadows: true)];
            scene.Batches.Add(Tile(2, 1, null, reverse: true, depth: 2, pass: RenderPass.Shadow));
            scene.Batches.Add(Tile(3, 1, Mask, Ink(Vector3.Zero, Alpha),
                opacity: Alpha, depth: 2, pass: RenderPass.Shadow));
            return scene;
        }
        for (int column = 0; column < 5; column++)
        {
            var maps = column switch
            {
                1 => Mask with { DoubleSided = true },
                4 => Mask with { Alpha = AlphaMode.Opaque },
                _ => Mask
            };
            scene.Batches.Add(Tile(column, 0, maps, Ink(Vector3.Zero, Alpha),
                reverse: column is 1 or 2, mirror: column == 3, opacity: Alpha, depth: 1, pass: RenderPass.Shadow));
        }
        return scene;
    }

    private static Scene Frame(int mode, Mantis.Graphics.GpuHost host)
    {
        if (mode == 5)
        {
            host.UploadCacheLimit = 1024 * 1024;
            return Empty;
        }
        if (mode == 0)
        {
            host.UploadCacheLimit = 0;
            return Empty;
        }
        if (mode == 3) return Shadow;
        if (mode == 4) return Local;
        Grid.Batches[^1] = mode == 2 ? Mipped : Plain;
        return Grid;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode, Renderer.Host));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(192, 96, true, "Mapped materials", "review");
        for (int i = 0; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i]), host), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                bytes = host.MaterialBytes, upload = host.UploadedBytes, faces = host.LocalShadowFaces
            }));
        }
    }
#endif
}
