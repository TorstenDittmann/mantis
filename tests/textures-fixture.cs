using System.Numerics;
using Mantis.Game;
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

/// <summary>
/// Loads prepared GLB scenes through the public asset reader and draws two views: frontal cards
/// with a normal-mapped wall and alpha-tested leaves, and a checkered floor at a grazing angle.
/// A variant names the encoding family to keep: bc, astc, etc2 or rgba8. "runtime" replaces
/// prepared color images with raw base-level pixels, so the host generates mips at upload.
/// "iso" turns off anisotropy and "aliased" samples the floor without mips.
/// </summary>
internal static partial class Program
{
    private const int Width = 320, Height = 200;
    private static readonly Dictionary<string, byte[]> Files = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ModelScene> Scenes = new(StringComparer.Ordinal);
    private static readonly Dictionary<(Atlas, string), Atlas> Remapped = [];

    private static ModelScene Load(string glb)
    {
        if (!Scenes.TryGetValue(glb, out var scene))
        {
            using var stream = new MemoryStream(Files[glb], false);
            scene = Assets.ReadScene(stream, name => Files.TryGetValue(name, out var data) ? new MemoryStream(data, false) : null);
            Scenes.Add(glb, scene);
        }
        return scene;
    }

    private static string Family(TextureFormat format) => format switch
    {
        TextureFormat.Bc7 or TextureFormat.Bc5 => "bc",
        TextureFormat.Astc4x4 => "astc",
        TextureFormat.Etc2Rgba or TextureFormat.EacRg => "etc2",
        _ => "rgba8"
    };

    private static Atlas Pick(Atlas image, string family)
    {
        if (image.Prepared is not { } prepared) return image;
        if (Remapped.TryGetValue((image, family), out var result)) return result;
        if (family == "runtime")
        {
            // Normal maps stay prepared. Two-channel data needs the shader's Z reconstruction.
            result = prepared.Role == TextureRole.Normal ? Pick(image, "rgba8") : new Atlas(prepared.Width, prepared.Height,
                prepared.Chains.Single(c => c.Format == TextureFormat.Rgba8).Level(0).ToArray());
        }
        else
        {
            var chain = prepared.Chains.Single(c => Family(c.Format) == family);
            result = new Atlas(new PreparedTexture(prepared.Width, prepared.Height, prepared.Role, prepared.Anisotropy, [chain]));
        }
        Remapped.Add((image, family), result);
        return result;
    }

    private static Mesh Variant(ModelScene scene, string name, string family, bool iso, bool aliased)
    {
        var source = scene.Primitives.Single(p => p.MeshName == name).Mesh;
        var maps = source.Maps!;
        TextureMap? Map(TextureMap? map) => map == null ? null : map with
        {
            Image = Pick(map.Image, family),
            Anisotropy = iso ? 1 : map.Anisotropy,
            MinFilter = aliased ? 9729 : map.MinFilter
        };
        return new Mesh(source.Vertices, source.Indices)
        {
            Material = source.Material, Uv1 = source.Uv1,
            Maps = maps with { BaseColor = Map(maps.BaseColor), Normal = Map(maps.Normal) }
        };
    }

    private static Scene Build(string glb, string family, bool iso, bool aliased, bool floor)
    {
        var model = Load(glb);
        Vector3 eye = floor ? new(0, 1, 0) : new(0, 0, 8);
        Vector3 sun = Vector3.Normalize(floor ? new(.3f, 1, .4f) : new(1, .4f, .6f));
        var camera = floor
            ? Matrix4x4.CreateLookAt(eye, new(0, 1, -10), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, Width / (float)Height, .1f, 100)
            : Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(8, 5, .1f, 20);
        var scene = new Scene
        {
            ClearColor = new(0, 0, 1, 1), ViewProjection = camera,
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8, 1024), new(eye, 0), new(sun, 1), default, default)
        };
        void Add(string name, float x, float y, float size) => scene.Add(Variant(model, name, family, iso, aliased),
            Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(x, y, 0), Vector4.One);
        if (floor) scene.Add(Variant(model, "floor", family, iso, aliased), Matrix4x4.Identity, Vector4.One);
        else
        {
            // 40 pixels per unit. Boxes match WALL_NEAR, WALL_FAR, FENCE_NEAR and FENCE_FAR in the test.
            Add("wall_near", -3, 1.5f, 2);
            Add("wall_far", -1.25f, 1.5f, .5f);
            Add("fence_near", 1, 1.5f, 2);
            Add("fence_far", 3, 1.5f, 2);
        }
        return scene;
    }

    // Frame strings are "glb,variant,view". The view is cards or floor. Variants may add +iso or +aliased.
    private static Scene Frame(string frame)
    {
        var parts = frame.Split(',');
        var flags = parts[1].Split('+');
        return Build(parts[0], flags[0], flags.Contains("iso"), flags.Contains("aliased"), parts[2] == "floor");
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Add(string name, byte[] data) => Files[name] = data;

    [JSExport]
    public static void Forget()
    {
        Files.Clear();
        Scenes.Clear();
        Remapped.Clear();
    }

    [JSExport]
    public static void Render(string frame) => Renderer.Render(Frame(frame));

    /// <summary>The encoding the host chose for prepared images, as the desktop probe prints it.</summary>
    [JSExport]
    public static string Encoding() => Renderer.Host.PreparedEncoding ?? "";
#else
    public static void Main(string[] args)
    {
        foreach (string file in Directory.EnumerateFiles(args[0]))
            if (file.EndsWith(".glb", StringComparison.Ordinal) || file.EndsWith(".mtex", StringComparison.Ordinal))
                Files[Path.GetFileName(file)] = File.ReadAllBytes(file);
        using var host = new NativeHost(Width, Height, true, "Textures", "review");
        for (int i = 1; i < args.Length; i++)
        {
            host.Draw(Frame(args[i]), $"{i - 1}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                bytes = host.MaterialBytes, upload = host.UploadedBytes, encoding = host.PreparedEncoding
            }));
        }
    }
#endif
}
