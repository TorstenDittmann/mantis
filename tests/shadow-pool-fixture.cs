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

// A street at night with 30 lamps that all ask for a shadow, seen from above. Its walls and crates are resident, a cart
// moves through and walls come down. See shadow-pool-smoke.cs for the steps.
internal sealed class Street
{
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.5f, .5f, .5f, 1), 0, 1)
    };

    private readonly ResidentScene _walls = new();
    private readonly int[] _handles = new int[2];
    private readonly bool[] _standing = [true, true];
    // The small parts inside the cart stay in the overlap of its two poses. Only its shell moves.
    // This exercises a nonzero partial buffer offset in color and cached shadow passes.
    private readonly DynamicInstances _cart = new(256);
    private float _cartAt = float.NaN;

    private static Instance Box(float x, float y, float z, float w, float h, float d) =>
        new(Matrix4x4.CreateScale(w, h, d) * Matrix4x4.CreateTranslation(x, y, z), Vector4.One);

    // A wall by the third lamp, and one at the far end that no light with a shadow reaches.
    private static Batch Wall(int index) => new(Stone, [index == 0 ? Box(5, 1.5f, -6, .3f, 3, 5) : Box(-5, 1.5f, -118, .3f, 3, 5)]);

    public Street()
    {
        for (int i = 0; i < 255; i++)
            _cart[i] = Box((i % 16 - 8) * .03f, .6f, -8.25f + (i / 16 - 8) * .03f, .02f, .02f, .02f);
        for (int i = 0; i < 2; i++) _handles[i] = _walls.Add(Wall(i));
        for (int house = 0; house < 15; house++)
            foreach (int side in new[] { -1, 1 })
            {
                if (house != 1 || side != 1) _walls.Add(new Batch(Stone, [Box(side * 5, 1.5f, -6 * house, .3f, 3, 5)]));
                _walls.Add(new Batch(Stone, [Box(side * 7.5f, 1.5f, -6 * house + 2.6f, 5, 3, .2f)]));
                _walls.Add(new Batch(Stone, [Box(side * (1.2f + house % 3), .4f, -6 * house + 1.5f, .8f, .8f, .8f)]));
            }
    }

    public Scene Build(int width, int height, int step)
    {
        var eye = new Vector3(0, 14, step switch { 13 => 11, 14 => -4, _ => 14 });
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, -14, -20), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, width / (float)height, .5f, 150),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 18, 1024),
                new(eye, 0), new(Vector3.UnitY, 1), default, default),
            SunLight = Vector3.Zero, HdrExposure = .5f,
            LocalShadowBudget = step is >= 12 and <= 15 ? 24 : LocalLight.ShadowFaceLimit,
            LocalShadowSize = step == 17 ? 512 : 0
        };
        scene.Batches.Add(new(Stone, [Box(0, -.5f, -60, 40, 1, 160)]) { Passes = RenderPass.Color });
        Stand(0, step is < 3 or >= 15);
        Stand(1, step is < 2);
        _walls.AppendTo(scene);
        if (step is >= 5 and <= 7)
        {
            float at = step == 5 ? -8 : -8.5f;
            if (_cartAt != at) _cart[255] = Box(0, .6f, _cartAt = at, 1.4f, 1.2f, 2);
            scene.Batches.Add(_cart.Bind(Stone));
        }
        scene.LocalLights = [.. Enumerable.Range(0, 30).Select(i =>
        {
            float side = i % 2 == 0 ? 2.5f : -2.5f, z = -3 * i + (step == 10 && i == 0 ? .3f : 0);
            var color = (i % 4) switch { 0 => new Vector3(12, 7, 3), 1 => new(6, 8, 12), 2 => new(14, 6, 2), _ => new(9, 9, 6) };
            bool asks = step != 16;
            return i % 3 == 1
                ? LocalLight.Spot(new(side, 4, z), color * 3, 9, new(-side * .2f, -1, 0), .5f, .9f, asks)
                : LocalLight.Point(new(side, 2.2f, z), color, 7, asks);
        })];
        return scene;

        void Stand(int wall, bool standing)
        {
            if (_standing[wall] == standing) return;
            _standing[wall] = standing;
            if (standing) _handles[wall] = _walls.Add(Wall(wall));
            else _walls.Remove(_handles[wall]);
        }
    }
}

internal static partial class Program
{
#if WEB
    private static readonly WebRenderer Renderer = new();
    private static readonly Street World = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int step)
    {
        Renderer.Host.GpuDrivenShadows = step >= 13;
        Renderer.Render(World.Build(width, height, step));
    }
#else
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        int steps = args.Length - 2;
        var world = new Street();
        using (var host = new NativeHost(width, height, true, "Street", "standard") { ProfileFrames = true })
            for (int i = 0; i < steps; i++)
            {
                int step = int.Parse(args[i + 2]);
                host.GpuDrivenShadows = step >= 13;
                host.Draw(world.Build(width, height, step), $"{i}.png");
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    faces = host.LocalShadowFaces, redraws = host.LocalShadowRedraws, dropped = host.LocalShadowsDropped
                }));
            }
        // The same steps backwards with every projection drawn each frame, as a seek would reach them.
        world = new Street();
        using var seek = new NativeHost(width, height, true, "Seek", "standard") { ProfileFrames = true, CacheLocalShadows = false };
        for (int i = steps - 1; i >= 0; i--)
            seek.Draw(world.Build(width, height, int.Parse(args[i + 2])), $"seek-{i}.png");
    }
#endif
}
