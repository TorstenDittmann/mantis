using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Globalization;
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    private static readonly Scene Studio = Gallery();
    private static EnvironmentMap? _map;

    // One warm studio light against a cool, dim sky. Its center is the unit
    // direction (0, .28, .96). Only the light turns, all geometry stays put.
    private static EnvironmentMap Bake()
    {
        const int width = 128, height = 64;
        var radiance = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                double latitude = (.5 - (y + .5) / height) * Math.PI;
                double longitude = ((x + .5) / width - .5) * Math.Tau;
                double alignment = .28 * Math.Sin(latitude) + .96 * Math.Cos(latitude) * Math.Sin(longitude);
                double dot = Math.Max(0, alignment);
                float light = (float)(12 * Math.Pow(dot, 64) + .4 * Math.Pow(dot, 8));
                radiance[y * width + x] = new Vector3(.018f, .024f, .04f) + new Vector3(1, .75f, .5f) * light;
            }
        return EnvironmentMap.Bake(width, height, radiance, size: 24, samples: 64);
    }

    // A unit sphere or a fluted clay vessel. Derive the outward normal from
    // the radius profile and its azimuthal and vertical derivatives.
    private static Mesh Sculpture(bool clay, float roughness)
    {
        const int sides = 96, rows = 48;
        var vertices = new Vertex[(sides + 1) * (rows + 1)];
        List<uint> indices = [];
        for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= sides; i++)
            {
                float y = 2f * j / rows - 1, angle = MathF.Tau * i / sides;
                var (s, c) = MathF.SinCos(angle);
                Vector3 p, n;
                if (clay)
                {
                    float a = MathF.PI * (y + .28f);
                    float r = .61f + .22f * MathF.Cos(a) + .018f * MathF.Cos(12 * angle);
                    float dy = -.22f * MathF.PI * MathF.Sin(a), da = -.216f * MathF.Sin(12 * angle);
                    p = new(r * s, y, r * c);
                    n = Vector3.Normalize(new(r * s - da * c, -r * dy, r * c + da * s));
                }
                else
                {
                    var (height, radius) = MathF.SinCos(y * MathF.PI / 2);
                    p = n = new(radius * s, height, radius * c);
                }
                int at = j * (sides + 1) + i;
                vertices[at] = new(p, n, Vector4.One, default);
                if (j == rows || i == sides) continue;
                uint start = (uint)at, next = start + sides + 1;
                indices.AddRange([start, start + 1, next, next, start + 1, next + 1]);
            }
        var color = clay ? new Vector4(.66f, .72f, .8f, 1) : new Vector4(.92f, .92f, .92f, 1);
        return new(vertices, indices.ToArray()) { Material = new PbrMaterial(color, clay ? 0 : 1, roughness) };
    }

    private static Scene Gallery()
    {
        Vector3 eye = new(0, 0, 80);
        var scene = new Scene
        {
            ClearColor = new(.02f, .032f, .062f, 1),
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreateOrthographic(9, 3.25f, 1, 100),
            // Face the sun away from visible normals to isolate the environment term.
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 0, -1, 1), default, default),
            HdrExposure = -1
        };
        var plinth = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Material = new PbrMaterial(new(.16f, .21f, .26f, 1), .1f, .8f)
        };
        foreach (int x in new[] { -3, 0, 3 })
        {
            var piece = Sculpture(x == 3, x == -3 ? .045f : x == 0 ? .56f : .95f);
            scene.Add(piece, Matrix4x4.CreateTranslation(x, .125f, 0), Vector4.One);
            scene.Add(plinth, Matrix4x4.CreateScale(2.35f, .2f, 1.8f)
                * Matrix4x4.CreateTranslation(x, -.975f, 0), Vector4.One);
        }
        return scene;
    }

    private static Scene SetLight(float rotation, float intensity)
    {
        Studio.Environment = intensity < 0 ? null : new EnvironmentLighting(_map ??= Bake(), rotation, intensity % 10) { Reflections = intensity < 10 ? 1 : 0 };
        return Studio;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(float rotation, float intensity) => Renderer.Render(SetLight(rotation, intensity));
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(int.Parse(args[0]), int.Parse(args[1]), true, "Studio", "review");
        for (int i = 0; i < args.Length - 2; i++)
        {
            var values = args[i + 2].Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            host.Draw(SetLight(values[0], values[1]), $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                bytes = host.EnvironmentBytes, upload = host.UploadedBytes, hdr = host.HdrStatus
            }));
        }
    }
#endif
}
