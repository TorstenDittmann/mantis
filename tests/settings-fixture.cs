using System.Numerics;
using Mantis.Native;
using Mantis.Rendering;

namespace Mantis.Probe;

// A checkered floor that runs to the horizon and a few posts, drawn by a renderer whose settings change between frames
// and by fresh ones that start with them.
internal static class Program
{
    private static Scene Yard()
    {
        var pixels = new byte[64 * 64 * 4];
        for (int i = 0; i < 64 * 64; i++)
            pixels.AsSpan(4 * i, 4).Fill((i / 8 + i / 512) % 2 == 0 ? (byte)255 : (byte)40);
        for (int i = 0; i < 64 * 64; i++) pixels[4 * i + 3] = 255;
        Vertex Corner(float x, float z) => new(new(x, 0, z), Vector3.UnitY, Vector4.One, new(x, z));
        var white = new PbrMaterial(Vector4.One, 0, 1);
        var floor = new Mesh([Corner(-40, 2), Corner(40, 2), Corner(40, -80), Corner(-40, -80)], [0, 1, 2, 0, 2, 3])
        {
            Material = white, Maps = new SurfaceMaps(new TextureMap(new Atlas(64, 64, pixels))), Uv1 = new Vector2[4]
        };
        var eye = new Vector3(0, .6f, 1);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(.3f, .45f, -4), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 100),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(.4f, 1, .3f)), 1), default, default), HdrExposure = 0
        };
        scene.Batches.Add(new(floor, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = white },
            [.. Enumerable.Range(0, 6).Select(i => new Instance(Matrix4x4.CreateScale(.05f, 2, .05f) * Matrix4x4.CreateRotationZ(.1f * i)
                * Matrix4x4.CreateTranslation(i - 2.5f, .5f, -3), Vector4.One))]) { Passes = RenderPass.Color });
        return scene;
    }

    public static void Main()
    {
        using var changing = new NativeHost(320, 200, true, "Settings", "review") { KeepPixels = true };
        foreach (var (smooth, anisotropy) in ((bool, int?)[])[(false, null), (true, null), (true, 16), (false, 16), (false, 1), (false, null)])
        {
            (changing.AntialiasLitScenes, changing.Anisotropy) = (smooth, anisotropy);
            using var fresh = new NativeHost(320, 200, true, "Settings", "review") { KeepPixels = true, AntialiasLitScenes = smooth, Anisotropy = anisotropy };
            var scene = Yard();
            changing.Draw(scene);
            fresh.Draw(scene);
            Console.WriteLine($"{(smooth ? "smooth" : "plain")} {anisotropy?.ToString() ?? "own"} {changing.LitSamples} {changing.Pixels!.AsSpan().SequenceEqual(fresh.Pixels)} {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(changing.Pixels!))[..16]}");
        }
    }
}
