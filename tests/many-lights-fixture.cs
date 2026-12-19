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
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.25f, .25f, .25f, 1), 0, 1)
    };

    // A 13 by 9 grid of low lamps one unit apart. Each lamp lights one channel,
    // chosen by (column + row) % 3, so neighbors never share a channel.
    // Mode 0 looks straight down through an orthographic camera at 16 pixels per unit.
    // Mode 1 dims every third lamp. Mode 2 views the floor in perspective, and
    // mode 3 adds a shadowed spotlight, three shadowed points and a block among the lamps.
    private static Scene Hall(int width, int height, int mode)
    {
        Vector3 eye = mode < 2 ? new(0, 10, 0) : new(0, 5, 9);
        var scene = new Scene
        {
            ViewProjection = mode < 2
                ? Matrix4x4.CreateLookAt(eye, Vector3.Zero, -Vector3.UnitZ)
                    * Matrix4x4.CreateOrthographic(width / 16f, height / 16f, .1f, 30)
                : Matrix4x4.CreateLookAt(eye, new(0, 0, -1), Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.9f, width / (float)height, .1f, 60),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 18, 1024),
                new(eye, 0), new(Vector3.UnitY, .65f), default, default)
        };
        var floor = Matrix4x4.CreateScale(16, 1, 12) * Matrix4x4.CreateTranslation(0, -.5f, 0);
        scene.Batches.Add(new(Stone, [new(floor, Vector4.One)]) { Passes = RenderPass.Color });

        List<LocalLight> lights = [];
        for (int row = 0; row < 9; row++)
        for (int column = 0; column < 13; column++)
        {
            int index = lights.Count, channel = (column + row) % 3;
            var color = channel switch { 0 => new Vector3(2, 0, 0), 1 => new(0, 2, 0), _ => new(0, 0, 2) };
            if (mode == 1 && index % 3 == 0) color = Vector3.Zero;
            lights.Add(LocalLight.Point(new(column - 6, .6f, row - 4), color, 1.25f, mode == 3 && index % 40 == 0));
        }
        if (mode == 3)
        {
            lights.Add(LocalLight.Spot(new(0, 3, 3), new(0, 0, 165), 7, Vector3.Normalize(new(0, -1, -1)),
                10 * MathF.PI / 180, 26 * MathF.PI / 180, shadows: true));
            scene.Add(Stone, Matrix4x4.CreateScale(11f / 16, .32f, 9f / 16) * Matrix4x4.CreateTranslation(0, 1.5f, 1.5f),
                Vector4.One);
        }
        scene.LocalLights = lights.ToArray();
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int mode) => Renderer.Render(Hall(width, height, mode));
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Hall", "review") { ProfileFrames = true };
        for (int i = 0; i < args.Length - 2; i++)
        {
            host.Draw(Hall(width, height, int.Parse(args[i + 2])), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                lights = host.VisibleLocalLights, assignments = host.LocalLightAssignments, faces = host.LocalShadowFaces
            }));
        }
    }
#endif
}
