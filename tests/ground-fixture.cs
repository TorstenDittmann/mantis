using System.Numerics;
using Mantis.Core;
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

// Ground materials from straight above, around a corner of four tiles. The surface function shows the shares of the
// first three materials as red, green and blue. See ground-smoke.cs.
internal static partial class Program
{
    private const int Width = 320, Height = 240;
    private static readonly TerrainNoise Hills = new(281, 0, new TerrainLayer(70, 9, 4));
    private static readonly TerrainPath Road = new([new(-70, 0, 12), new(-14, 2, -9), new(9, 1, 6), new(80, 0, -20)], 3, 2);
    private static readonly TerrainPath Ditch = new([new(20, 0, 60), new(33, 1, 31), new(35, 3, -40)], 2, 3, depth: 2);
    private static bool _dug;
    private static readonly Terrain Ground = new((x, z) => Road.Shape(x, z, Hills.Height(x, z)));
    private static readonly TerrainMaterials Materials = new(
        new TerrainMaterial("grass"),
        new TerrainMaterial("rock", Height: TerrainBand.Above(-4, 2), Slope: TerrainBand.Above(.3f, .2f)),
        new TerrainMaterial("dirt", Mask: (x, z) => MathF.Max(Road.Coverage(x, z), _dug ? Ditch.Coverage(x, z) : 0)));
    private static TerrainGeometry? _geometry;

    private static Vector3 Center(int mode) => mode == 1 ? new(20, 0, 10) : new(32, 0, 0);
    private static float Pixel(int mode) => mode == 1 ? .5f : .05f;

    /// <summary>0 is close, 1 far away with coarse meshes, 2 close after digging, 3 the same after leaving and returning.</summary>
    private static Scene Frame(string surface, int mode)
    {
        _geometry ??= new(Ground)
        {
            Materials = Materials,
            Shading = SurfaceShader.Load(new MemoryStream(Convert.FromBase64String(surface))).CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)),
        };
        if (mode == 2)
        {
            _dug = true;
            Ground.Carve(Ditch);
        }
        if (mode == 3) Ground.Stream(new(4000, 0), 100);
        Ground.Stream(default, 230);
        var center = Center(mode);
        var scene = new Scene
        {
            LodPixelError = 1,
            ViewProjection = Matrix4x4.CreateLookAt(center with { Y = 100 }, center, -Vector3.UnitZ) *
                Matrix4x4.CreateOrthographic(Width * Pixel(mode), Height * Pixel(mode), 1, 300),
            Lighting = new(Lighting.DirectionalShadow(center, Vector3.UnitY, 1), new(0, 100, 0, 0), new(0, 1, 0, 1), default, default),
        };
        Triangles = _geometry.AppendVisible(scene, Width, Height);
        return scene;
    }

    private static int Triangles;

    // What gameplay reads at the weights around each pixel, blended as a texture is.
    private static string Expected(int mode)
    {
        var known = new Dictionary<(int, int), Vector4>();
        Vector4 Lattice(int x, int z)
        {
            if (!known.TryGetValue((x, z), out var w)) known.Add((x, z), w = Materials.At(Ground, x * .5f, z * .5f));
            return w;
        }
        var bytes = new byte[Width * Height * 3];
        for (int y = 0, at = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float u = (Center(mode).X + (x + .5f - Width / 2) * Pixel(mode)) * 2, v = (Center(mode).Z + (y + .5f - Height / 2) * Pixel(mode)) * 2;
                int ix = (int)MathF.Floor(u), iz = (int)MathF.Floor(v);
                var w = Vector4.Lerp(Vector4.Lerp(Lattice(ix, iz), Lattice(ix + 1, iz), u - ix),
                    Vector4.Lerp(Lattice(ix, iz + 1), Lattice(ix + 1, iz + 1), u - ix), v - iz) * 255 + new Vector4(.5f);
                for (int k = 0; k < 3; k++) bytes[at++] = (byte)w[k];
            }
        return Convert.ToBase64String(bytes);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string surface, int mode) => Renderer.Render(Frame(surface, mode));
    [JSExport]
    public static int Count() => Triangles;
    [JSExport]
    public static string Reference(int mode) => Expected(mode);
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(Width, Height, true, "Ground", "review");
        string surface = Console.In.ReadToEnd();
        for (int i = 0; i < args.Length; i++)
        {
            int mode = int.Parse(args[i]);
            host.Draw(Frame(surface, mode), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { triangles = Triangles, expected = Expected(mode) }));
        }
    }
#endif
}
