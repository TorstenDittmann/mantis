using System.Globalization;
using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Frames 0 to 3 are flat tiles that hair-skin-smoke.cs compares with a scalar reference: skin on the upper row and
// hair on the lower row. Frame 4 is a ball of skin, a sheet of hair strands and a ball of fur under a sun from behind.
// Keep the numbers in both files in sync.
internal static partial class Program
{
    private const int Columns = 4;
    private static readonly Vector3 Eye = new(.3f, .2f, 3);
    private static readonly Vector3[] Suns = [new(.45f, .72f, .88f), new(-.5f, .3f, -.6f), new(0, 0, 1), new(0, 0, 1)];

    private static readonly PbrMaterial[] Tiles =
    [
        Skin(new(.5f, .2f, .1f), .4f), Skin(new(1, 0, .5f), .7f), Skin(new(.2f, .2f, .2f), .3f), Skin(new(.8f, .5f, .3f), .5f),
        Hair(.2f, new()), Hair(.35f, new(Backlight: .5f, Lean: -.05f)), Hair(.5f, new(Backlight: 2, Lean: .1f)), Hair(.3f, new(Upright: true))
    ];

    private static PbrMaterial Skin(Vector3 scatter, float roughness) =>
        new(new(.7f, .45f, .35f, 1), 0, roughness) { Scatter = scatter, ScatterDepth = .1f };
    private static PbrMaterial Hair(float roughness, HairShading hair) =>
        new(new(.5f, .3f, .15f, 1), 0, roughness) { Hair = hair with { Depth = .1f } };

    private static Mesh Rect(float x0, float y0, float x1, float y1, float z, PbrMaterial material, Vector3 normal) =>
        new([new(new(x0, y1, z), normal, Vector4.One, new(0, 0)), new(new(x0, y0, z), normal, Vector4.One, new(0, 1)),
            new(new(x1, y0, z), normal, Vector4.One, new(1, 1)), new(new(x1, y1, z), normal, Vector4.One, new(1, 0))],
            [0, 1, 2, 0, 2, 3]) { Material = material };

    private static Batch Draw(Mesh mesh, RenderPass passes = RenderPass.Color) => new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = passes };

    private static Scene Build(int frame) => frame < 4 ? Flat(frame) : Round(frame == 5);

    private static Scene Flat(int frame)
    {
        var sun = Vector3.Normalize(Suns[frame]);
        // World and clip space are the same. The first two frames keep the shadow map out of the picture.
        var scene = new Scene
        {
            Lighting = new Lighting(frame < 2 ? Matrix4x4.CreateTranslation(4, 0, 0) : Lighting.DirectionalShadow(Vector3.Zero, sun, 4),
                new(Eye, 0), new(sun, 1), default, default)
        };
        // The last frame has a lamp with shadows instead of the sun's light.
        if (frame == 3)
        {
            scene.SunLight = Vector3.Zero;
            scene.LocalLights = [LocalLight.Spot(new(0, 0, 3), new(9), 8, -Vector3.UnitZ, .6f, .65f, shadows: true)];
        }
        for (int i = 0; i < Tiles.Length; i++)
        {
            float x0 = -1 + .5f * (i % Columns), y1 = 1 - i / Columns;
            scene.Batches.Add(Draw(Rect(x0, y1 - 1, x0 + .5f, y1, .4f, Tiles[i], Vector3.UnitZ)));
        }
        // Sheets at different heights shade the lower half of each tile. Only the shadow map sees them.
        if (frame >= 2)
            for (int i = 0; i < Tiles.Length; i++)
            {
                float x0 = -1 + .5f * (i % Columns), y1 = 1 - i / Columns;
                scene.Batches.Add(Draw(Rect(x0, y1 - 1, x0 + .5f, y1 - .5f, .55f + .05f * (i % Columns), new(Vector4.One, 0, 1), Vector3.UnitZ), RenderPass.Shadow));
            }
        return scene;
    }

    private static Scene Round(bool plain)
    {
        var sun = Vector3.Normalize(new Vector3(.35f, .12f, -.9f));
        var eye = new Vector3(0, 0, 9);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(6, 2, .1f, 20),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8), new(eye, 0), new(sun, 1), default, default)
        };
        var skin = new PbrMaterial(new(.7f, .45f, .35f, 1), 0, .4f) { Scatter = new(.6f, .25f, .1f), ScatterDepth = .05f };
        var hair = new PbrMaterial(new(.5f, .3f, .15f, 1), 0, .3f) { Hair = new(Depth: .2f) };
        var ball = Ball(.7f);
        Add(new Mesh(ball.Vertices, ball.Indices) { Material = skin }, -2);
        var random = new Random(3);
        var strands = new HairStrand[500];
        for (int i = 0; i < strands.Length; i++)
        {
            float x = 1.4f * random.NextSingle() - .7f, z = .3f * random.NextSingle();
            strands[i] = new([new(x, .8f, z), new(x + .05f, 0, z + .05f), new(x, -.8f, z)], .012f);
        }
        Add(HairStrands.Build(strands, hair), 0);
        Add(FurShells.Build(Ball(.55f), hair, FurShells.Map(128, 24), .2f, tiling: 4, shells: 12), 2);
        return scene;

        void Add(Mesh mesh, float x)
        {
            if (plain) mesh = new(mesh.Vertices, mesh.Indices) { Maps = mesh.Maps, Uv1 = mesh.Uv1, Material = mesh.Material!.Value with { Scatter = default, ScatterDepth = 0, Hair = null } };
            scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One)]) { Passes = RenderPass.Both });
        }
    }

    private static Mesh Ball(float radius)
    {
        const int Around = 64, Down = 32;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= Down; j++)
            for (int k = 0; k <= Around; k++)
            {
                var (sinA, cosA) = MathF.SinCos(MathF.Tau * k / Around);
                var (sinB, cosB) = MathF.SinCos(MathF.PI * j / Down);
                var n = new Vector3(sinB * sinA, cosB, sinB * cosA);
                vertices.Add(new(n * radius, n, Vector4.One, new((float)k / Around, .5f * j / Down)));
                if (j == Down || k == Around) continue;
                uint a = (uint)(j * (Around + 1) + k), b = a + Around + 1;
                indices.AddRange([a, b, b + 1, a, b + 1, a + 1]);
            }
        return new([.. vertices], [.. indices]);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int frame) => Renderer.Render(Build(frame));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(768, 256, true, "Hair and skin", "review");
        foreach (var frame in args)
            host.Draw(Build(int.Parse(frame, CultureInfo.InvariantCulture)), $"{frame}.png");
    }
#endif
}
