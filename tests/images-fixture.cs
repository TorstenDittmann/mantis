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

// One changing picture as an interface image, the scene atlas, a mapped material at nine sizes and a leaf
// whose cached shadow falls on a wall. Every step draws the images it kept and changed in place, then new
// images with the same pixels, which upload whole. The last two steps drop the pixels of the material images: once
// after their upload, and again after they left the scene and came back from their reload function.
internal static partial class Program
{
    private const int Width = 640, Height = 360, Wide = 301, High = 173, Small = 48;
    public const int Steps = 7;

    private sealed class Pictures
    {
        public readonly Atlas Paint, Atlas, Leaf;
        public readonly UiTexture Map;
        private readonly SurfaceMaps _paint, _leaf;
        private readonly List<Batch> _batches = [];
        private readonly Hud _hud = new(320, 180);

        public Pictures(byte[] paint, byte[] leaf)
        {
            Paint = new(Wide, High, paint);
            Atlas = new(Wide, High, [.. paint]);
            Leaf = new(Small, Small, leaf);
            Map = new(Wide, High, UiTextureFormat.Rgba, [.. paint]);
            // Each panel is about as large as one mip level, and the filter reads the nearest one.
            _paint = new(Emissive: new(Paint, WrapS: 33071, WrapT: 33071, MinFilter: 9985));
            _leaf = new(BaseColor: new(Leaf, WrapS: 33071, WrapT: 33071, MinFilter: 9985), Alpha: AlphaMode.Mask, DoubleSided: true);
            var glow = new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One);
            float x = -3.1f;
            for (int level = 0; level < 9; level++)
            {
                float w = Wide / 100f / (1 << level), h = High / 100f / (1 << level);
                _batches.Add(Place(Quad(x, x + w, 1.7f - h, 1.7f, _paint, glow), 0, RenderPass.Color));
                x += w + .04f;
            }
            // A plain mesh reads the scene atlas.
            _batches.Add(Place(Quad(-3.1f, -1.2f, -1.7f, -.6f, null, null), 0, RenderPass.Color));
            _batches.Add(Place(Quad(.4f, 3.1f, -1.7f, -.1f, new(), new(new(.8f, .8f, .8f, 1), 0, 1)), -1, RenderPass.Color));
            _batches.Add(Place(Quad(1.2f, 2.6f, -1.6f, -.2f, _leaf, new(new(.2f, .7f, .3f, 1), 0, 1)), 0, RenderPass.Shadow));
        }

        public Scene Scene()
        {
            var sun = Vector3.Normalize(new(.3f, .2f, 1));
            var eye = new Vector3(0, 0, 8);
            var scene = new Scene
            {
                ClearColor = new(.02f, .02f, .03f, 1), Texture = Atlas,
                ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(6.4f, 3.6f, .1f, 20),
                Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8, 1024), new(eye, 0), new(sun, 1), new(.3f), default),
                SunShadows = new SunShadows { Cascades = 1, Distance = 20, Resolution = 1024, ContactLength = 0 }
            };
            scene.Batches.AddRange(_batches);
            _hud.Begin((float)Width / Height);
            _hud.Image(new(104, 112, Wide / 4f, High / 4f), Map);
            _hud.AppendTo(scene);
            return scene;
        }

        private static Mesh Quad(float x0, float x1, float y0, float y1, SurfaceMaps? maps, PbrMaterial? material)
        {
            Vertex Corner(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(u, v));
            return new Mesh([Corner(x0, y0, 0, 1), Corner(x1, y0, 1, 1), Corner(x1, y1, 1, 0), Corner(x0, y1, 0, 0)], [0, 1, 2, 0, 2, 3])
            {
                Material = material, Maps = maps, Uv1 = maps == null ? null : [new(0, 1), new(1, 1), new(1, 0), new(0, 0)]
            };
        }

        private static Batch Place(Mesh mesh, float z, RenderPass pass) =>
            new(mesh, [new(Matrix4x4.CreateTranslation(0, 0, z), Vector4.One)]) { Passes = pass };
    }

    private static Pictures Kept = new(Noise(), Solid());

    private static byte[] Noise()
    {
        var pixels = new byte[Wide * High * 4];
        new Random(5).NextBytes(pixels);
        for (int i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
        return pixels;
    }

    private static byte[] Solid() => [.. Enumerable.Repeat((byte)255, Small * Small * 4)];

    private static byte[] Fill(ImageRegion region, byte r, byte g, byte b, byte a = 255)
    {
        var pixels = new byte[region.Width * region.Height * 4];
        for (int i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (r, g, b, a);
        return pixels;
    }

    private static void Paint(ImageRegion region, byte r, byte g, byte b)
    {
        var pixels = Fill(region, r, g, b);
        Kept.Paint.Update(region, pixels);
        Kept.Atlas.Update(region, pixels);
        Kept.Map.Update(region, pixels);
    }

    private static void Change(int step)
    {
        switch (step)
        {
            case 1:
                // One small rectangle, off the even texels.
                Paint(new(37, 51, 9, 7), 255, 0, 0);
                break;
            case 2:
                // Corners, a single texel, a full row and two that overlap, in one frame.
                Paint(new(0, 0, 5, 5), 0, 255, 0);
                Paint(new(Wide - 3, High - 3, 3, 3), 0, 255, 0);
                Paint(new(150, 100, 1, 1), 255, 255, 255);
                Paint(new(0, 120, Wide, 2), 255, 255, 0);
                Paint(new(200, 20, 20, 20), 0, 0, 255);
                Paint(new(210, 30, 20, 20), 0, 255, 255);
                break;
            case 3:
                // More changes than the history keeps apart.
                for (int i = 0; i < 40; i++) Paint(new(5 + i * 7, 60 + i * 2, 4, 3), (byte)(i * 6), 200, 40);
                break;
            case 4:
                // A hole in the leaf lets light through its shadow.
                var hole = new ImageRegion(14, 10, 20, 24);
                Kept.Leaf.Update(hole, Fill(hole, 255, 255, 255, 0));
                break;
            case 5:
                Drop();
                break;
        }
    }

    private static readonly List<WeakReference> Dropped = [];
    private static int Reloads;
    // What the dropped images load again. Reading their own pixels for the copy would load them too early.
    private static byte[]? _paint, _leaf;

    private static void Drop()
    {
        byte[] paint = _paint = [.. Kept.Paint.Pixels], leaf = _leaf = [.. Kept.Leaf.Pixels];
        Kept = new([.. paint], [.. leaf]);
        foreach (var (image, pixels) in new[] { (Kept.Paint, paint), (Kept.Leaf, leaf) })
        {
            Dropped.Add(new(image.Pixels));
            image.DropCpuCopy(() => { Reloads++; return new(image.Width, image.Height, [.. pixels]); });
        }
    }

    // Images that left the scene are uploaded again when they come back.
    private static Scene Empty() => new() { Lighting = new Lighting() };

    // The kept images, or new ones with the same pixels. Each frame draws three times so the shadow cache settles.
    private static Scene Frame(bool copy) =>
        (copy ? new Pictures([.. _paint ?? Kept.Paint.Pixels], [.. _leaf ?? Kept.Leaf.Pixels]) : Kept).Scene();

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int step, bool copy)
    {
        if (!copy) Change(step);
        if (!copy && step == 6)
        {
            int before = Reloads;
            for (int i = 0; i < 3; i++) Renderer.Render(Empty());
            Renderer.Render(Kept.Scene());
            if (Reloads != before + 2) throw new InvalidOperationException($"{Reloads - before} images were loaded again instead of 2.");
        }
        var scene = Frame(copy);
        for (int i = 0; i < 3; i++) Renderer.Render(scene);
    }
#else
    public static void Main()
    {
        using var kept = new NativeHost(Width, Height, true, "Images", "review");
        using var fresh = new NativeHost(Width, Height, true, "Images", "review");
        for (int step = 0; step < Steps; step++)
        {
            Change(step);
            int reloads = Reloads, alive = 0;
            if (step == 6)
            {
                GC.Collect();
                alive = Dropped.Count(static pixels => pixels.IsAlive);
                for (int i = 0; i < 3; i++) kept.Draw(Empty(), "empty.png");
            }
            var scene = Frame(false);
            kept.Draw(scene, $"kept-{step}.png");
            int uploaded = kept.UploadedBytes;
            for (int i = 0; i < 2; i++) kept.Draw(scene, $"kept-{step}.png");
            int still = kept.UploadedBytes;
            reloads = Reloads - reloads;
            var copy = Frame(true);
            fresh.Draw(copy, $"copy-{step}.png");
            int whole = fresh.UploadedBytes;
            for (int i = 0; i < 2; i++) fresh.Draw(copy, $"copy-{step}.png");
            Console.WriteLine(JsonSerializer.Serialize(new { uploaded, still, whole, reloads, alive }));
        }
    }
#endif
}
