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

// A street of small towers. Alternating offscreen and visible cells, a partly visible 131-instance
// cell, a range change and a page replacement stress all three compute dispatches.
public static partial class Program
{
    private static readonly ResidentScene World = new();
    private static readonly Scene Scene = new();
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(Vector4.One, 0, .8f) };
    private static int _sign;

    private static Instance Tower(float x, float z, float height, Vector4 color) =>
        new(Matrix4x4.CreateScale(.16f, height, .18f) * Matrix4x4.CreateTranslation(x, .5f * height, z), color);

    private static Batch Sign(float x) => new(Cube, [Tower(x, 1, 2, new(.9f, .15f, .08f, 1))]) { Id = "sign" };

    private static Scene Frame(int i, string mode)
    {
        if (i == 0)
        {
            for (int k = 0; k < 300; k++)
            {
                float x = k % 2 == 0 ? 90 : ((k / 2) % 15 - 7) * .48f;
                float z = -k / 30 * .45f;
                World.Add(new Batch(Cube, [Tower(x, z, .3f + k % 7 * .14f, new(.2f, .65f, .45f, 1))]));
            }
            World.Add(new Batch(Cube, Enumerable.Range(0, 131).Select(k =>
                Tower(k % 3 == 0 ? -100 : (k - 65) * .22f, .55f, .52f, new(.28f, .36f, .9f, 1))).ToArray()));
            _sign = World.Add(Sign(-.6f));
            World.Add(Sign(.6f) with { Id = "near" }, until: 7, distanceBox: new(Vector3.Zero, Vector3.Zero));
            World.Add(Sign(2) with { Id = "far" }, from: 7, distanceBox: new(Vector3.Zero, Vector3.Zero));
        }
        if (i == 4) World.Replace(_sign, Sign(-1.4f));
        if (i == 6) World.Remove(_sign);
        var eye = new Vector3(i is 2 or 3 ? 3 : 0, 2.4f, i >= 2 ? 8 : 5);
        Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .5f, -1), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28);
        Scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default);
        Scene.SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512 };
        Scene.AmbientOcclusion = new AmbientOcclusion(.5f, 1);
        Scene.Temporal = i is 1 or 2 ? new TemporalAntialiasing() : null;
        Scene.Batches.Clear();
        if (i != 7) World.AppendTo(Scene);
        if (mode == "ordinary")
        {
            // Use regular batches in the same draw slots for an independent ID and shadow reference.
            // The camera crosses the threshold at frame 2. Keep inactive slots for debug ID encoding.
            for (int k = 0; k < Scene.Batches.Count; k++)
            {
                var cell = Scene.Batches[k];
                bool hidden = cell.Id == (i < 2 ? "far" : "near");
                Scene.Batches[k] = new Batch(cell.Mesh, cell.Instances)
                {
                    Passes = hidden ? RenderPass.None : cell.Passes, Id = cell.Id, Data = cell.Data
                };
            }
        }
        return Scene;
    }

    private static DebugView Debug(int i) => i switch
    {
        3 or 4 => DebugView.ObjectIds,
        5 => DebugView.Shadows,
        _ => DebugView.None
    };
#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string mode, int frame)
    {
        Renderer.Host.GpuDriven = mode == "gpu";
        Renderer.Debug = Debug(frame);
        Renderer.Render(Frame(frame, mode));
        return Renderer.Host.ProfileJson();
    }
#else
    public static void Main(string[] args)
    {
        using var host = new NativeHost(384, 256, true, "Resident", "review")
            { GpuDriven = args[0] == "gpu", CaptureResidentCounts = true };
        for (int i = 0; i < 9; i++)
        {
            host.Debug = Debug(i);
            host.Draw(Frame(i, args[0]), $"{args[0]}-{i}.png");
            Console.WriteLine(host.ProfileJson());
        }
        OutOfReach(args[0] == "gpu");
        ReplacedPage(args[0] == "gpu");
        OutOfView(args[0] == "gpu");
        if (args[0] == "gpu") Growth();
        if (args[0] == "gpu") Returning();
        if (args[0] == "gpu") Leaves();
    }

    // Pages that come later get buffers of their own, so the ones in use are not made anew in the middle of play.
    private static void Growth()
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = true, GpuDrivenShadows = true, KeepPixels = true };
        using var plain = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = false, KeepPixels = true };
        var world = new ResidentScene();
        // Most of them stand behind the camera, where they cost memory but no time.
        Batch Crowd(int seed, int count) => new(Cube, [.. Enumerable.Range(0, count).Select(k => k < 40
            ? Tower((k * 7 + seed * 3) % 40 * .15f - 3, -(k + seed * 5) % 20 * .3f, .3f + (k + seed) % 5 * .2f, new(.2f + seed % 4 * .2f, .6f, .4f, 1))
            : Tower(k % 200 * .1f - 10, 20 + k / 200 * .1f, .4f, Vector4.One))]);
        for (int page = 0; page < 4; page++) world.Add(Crowd(page, 60000));
        var sizes = new List<long>();
        for (int i = 0; i < 12; i++)
        {
            if (i is >= 2 and < 8) world.Add(Crowd(i + 2, i == 2 ? 60000 : 9000));
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(new(i * .02f, 2, 5), new(i * .02f, .5f, 0), Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28),
                Lighting = new(Matrix4x4.Identity, new(0, 2, 5, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default),
                SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512 }
            };
            world.AppendTo(scene);
            host.Draw(scene);
            sizes.Add(host.ResidentAllocatedBytes / 1000000);
            plain.Draw(scene);
            if (!plain.Pixels.AsSpan().SequenceEqual(host.Pixels)) throw new InvalidOperationException($"Pages in several lists differ in frame {i}.");
        }
        Console.Error.WriteLine($"MB of new buffers per frame: {string.Join(' ', sizes)}");
        if (sizes[0] is < 20 or > 40 || sizes.Skip(1).Max() > 25 || sizes.Skip(1).Count(s => s > 0) > 2)
            throw new InvalidOperationException($"New pages made large buffers again: {string.Join(' ', sizes)} MB per frame.");
        // The graphics card holds each instance once, whoever draws it, and lists name it by its place.
        long instances = 5 * 60000 + 5 * 9000, bytes = host.GeometryBytes + host.ResidentScratchBytes;
        Console.Error.WriteLine($"{bytes / (double)instances:0.0} bytes on the graphics card for each of {instances} instances");
        if (bytes > instances * 100) throw new InvalidOperationException("Resident instances have more than one copy on the graphics card.");
    }

    // Pages on the shared buffers alone: in direct shadow draws, after planning another scene, and back from a cache.
    private static void Returning()
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { UploadCacheLimit = 1 << 20, KeepPixels = true };
        using var plain = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = false, KeepPixels = true };
        ResidentScene World(float shade)
        {
            var world = new ResidentScene();
            for (int page = 0; page < 3; page++)
                world.Add(new Batch(Cube, [.. Enumerable.Range(0, 700).Select(k => Tower(k % 40 * .2f - 4, -(k / 40) * .3f - page, .3f + k % 5 * .2f, new(shade, .6f, .4f, 1)))]));
            return world;
        }
        var (street, field) = (World(.9f), World(.2f));
        Scene View(ResidentScene world, float x)
        {
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(new(x, 2, 5), new(x, .5f, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28),
                Lighting = new(Matrix4x4.Identity, new(0, 2, 5, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default),
                SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512 }
            };
            world.AppendTo(scene);
            return scene;
        }
        void Draw(ResidentScene world, float x, bool uploads, string when)
        {
            host.Draw(View(world, x));
            plain.Draw(View(world, x));
            if (!plain.Pixels.AsSpan().SequenceEqual(host.Pixels)) throw new InvalidOperationException($"The picture differs {when}.");
            if (host.InstanceUploadBytes > 0 != uploads) throw new InvalidOperationException($"Uploaded {host.InstanceUploadBytes} instance bytes {when}.");
        }
        Draw(street, 0, true, "at first");
        Draw(street, .1f, false, "in the second frame");
        if (host.GeometryBytes > 100_000) throw new InvalidOperationException($"{host.GeometryBytes} bytes of geometry beside the shared buffers.");
        host.Prepare(View(field, 0));
        Draw(street, .2f, false, "after planning another scene");
        Draw(field, .2f, false, "in the planned scene");
        Draw(street, .3f, false, "back from the cache");
        Draw(street, .4f, false, "a frame later");
        Draw(field, .4f, false, "back in the planned scene");
        host.UploadCacheLimit = 0;
        Draw(field, .5f, false, "without a cache");
        Draw(street, .5f, true, "without a cache to come from");
    }

    // Cut out leaves, whose second coordinates follow the previous transforms among the buffers of the pass that writes
    // depth and motion at once. Their mask has to find them there.
    private static void Leaves()
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = true, FuseMotion = true, KeepPixels = true };
        using var plain = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = false, FuseMotion = true, KeepPixels = true };
        var pixels = new byte[16 * 16 * 4];
        for (int i = 0; i < 256; i++) (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 3]) = (40, 220, (byte)(i / 16 < 8 ? 255 : 0));
        // The first coordinates lie where the mask is empty, the second ones where it is not.
        var leaf = new Mesh([.. Geometry.Cube.Vertices.Select(v => v with { UV = new(.5f, .9f) })], Geometry.Cube.Indices)
        {
            Material = new PbrMaterial(Vector4.One, 0, .8f), Uv1 = [.. Geometry.Cube.Vertices.Select(v => new Vector2(.5f, .1f))],
            Maps = new SurfaceMaps(new TextureMap(new Atlas(16, 16, pixels), TexCoord: 1), Alpha: AlphaMode.Mask, DoubleSided: true)
        };
        var world = new ResidentScene();
        world.Add(new Batch(Cube, [new(Matrix4x4.CreateScale(40, .1f, 40), Vector4.One)]));
        world.Add(new Batch(leaf, [.. Enumerable.Range(0, 12).Select(k => Tower(k * .3f - 1.8f, k % 2 * -1.5f, 1, Vector4.One))]));
        for (int i = 0; i < 3; i++)
        {
            Scene View()
            {
                var scene = new Scene
                {
                    ViewProjection = Matrix4x4.CreateLookAt(new(i * .02f, 2, 5), new(i * .02f, .5f, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28),
                    Lighting = new(Matrix4x4.Identity, new(0, 2, 5, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default),
                    AmbientOcclusion = new AmbientOcclusion(.5f, 1), Temporal = new TemporalAntialiasing()
                };
                world.AppendTo(scene);
                return scene;
            }
            host.Draw(View());
            plain.Draw(View());
            if (!host.MotionInDepthPass || host.IndirectDrawCalls == 0) throw new InvalidOperationException("The leaves did not take the path to test.");
            if (!plain.Pixels.AsSpan().SequenceEqual(host.Pixels)) throw new InvalidOperationException($"Cut out leaves on a resident page differ in frame {i}.");
            // Something green stands in the middle.
            var middle = host.Pixels.AsSpan((60 * 192 + 96) * 4, 4);
            if (middle[1] < middle[0] + 40) throw new InvalidOperationException("The leaves did not draw.");
        }
    }

    // A page that takes the place of another, as when a pane breaks, redraws the sun's maps once. A page that changes in
    // every frame soon draws over them instead. Each picture matches one without the cache.
    private static void ReplacedPage(bool gpu)
    {
        foreach (bool reuse in new[] { true, false })
        {
            using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = gpu, GpuDrivenShadows = gpu, KeepPixels = true };
            using var plain = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = gpu, GpuDrivenShadows = gpu, KeepPixels = true };
            var world = new ResidentScene();
            var ground = new Batch(Cube, [new(Matrix4x4.CreateScale(40, .1f, 40), Vector4.One)]) { Passes = RenderPass.Color };
            world.Add(ground);
            world.Add(new Batch(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(1, .5f, .2f, 1), 0, .8f) }, [Tower(.8f, 0, 1.2f, Vector4.One)]));
            Batch Panes(int broken) => new(Cube, [.. Enumerable.Range(0, 12).Select(k => Tower(k * .3f - 1.8f, k % 2 * -1.5f, k == broken ? .1f : 1, Vector4.One))]);
            int panes = world.Add(Panes(-1));
            var redraws = new List<string>();
            Scene kept = new(), fresh = new();
            for (int i = 0; i < 26; i++)
            {
                // One change alone, one while the eye walks, then one in every frame.
                if (i is 5 or 11 or >= 16 and < 22) world.Replace(panes, Panes(i % 12));
                var eye = new Vector3(i is >= 9 and < 13 ? (i - 8) * .002f : i >= 13 ? .008f : 0, 2, 5);
                Scene View(bool cache)
                {
                    // The maps hold still from frame to frame only within one scene.
                    var scene = cache ? kept : fresh;
                    scene.Batches.Clear();
                    scene.ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, -.35f, -1), Vector3.UnitY)
                        * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28);
                    scene.Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default);
                    scene.SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512, CacheMargin = .5f, CacheStatic = cache, ReuseTiles = cache && reuse };
                    world.AppendTo(scene);
                    return scene;
                }
                host.Draw(View(true));
                redraws.Add(host.StaticCascadeBypassed ? "b" : host.StaticCascadeRedraws.ToString());
                plain.Draw(View(false));
                if (!plain.Pixels.AsSpan().SequenceEqual(host.Pixels)) throw new InvalidOperationException($"The cached shadows of a changed page differ in frame {i}.");
            }
            int Drawn(int from, int until) => redraws[from..until].Count(r => r != "0");
            if (Drawn(5, 9) != 1 || Drawn(11, 16) != 1 || Drawn(16, 22) > 2 || Drawn(22, 26) != 1)
                throw new InvalidOperationException($"A changed page redrew the sun's maps too often: {string.Join(' ', redraws)}.");
        }
    }

    // A page beside the camera's view costs no draw, and turning to it and back uploads nothing again.
    private static void OutOfView(bool gpu)
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = gpu, KeepPixels = true, CaptureResidentCounts = true };
        ResidentScene left = new(), right = new();
        left.Add(new Batch(Cube, [Tower(-20, 0, 6, Vector4.One)]) { Passes = RenderPass.Color });
        right.Add(new Batch(Cube, [Tower(20, 0, 6, Vector4.One)]) { Passes = RenderPass.Color });
        var pictures = new byte[4][];
        long scratch = 0;
        for (int i = 0; i < 6; i++)
        {
            // Left, right, left, right, then both and neither.
            float side = i < 4 ? i % 2 * 2 - 1 : 0;
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(new(0, 2, i == 4 ? 40 : 0), new(side, 2, i == 4 ? 39 : side == 0 ? -1 : 0), Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 90),
                Lighting = new(Matrix4x4.Identity, new(0, 2, 0, 0), new(Vector3.UnitY, 1.5f), default, default)
            };
            left.AppendTo(scene);
            right.AppendTo(scene);
            host.Draw(scene);
            if (i < 4) pictures[i] = [.. host.Pixels!];
            int pages = i < 4 ? 1 : i == 4 ? 2 : 0;
            if (gpu && host.IndirectDrawCalls != pages) throw new InvalidOperationException($"{host.IndirectDrawCalls} indirect draws for {pages} pages in view in frame {i}.");
            if (gpu && host.ResidentVisible.GetValueOrDefault() != pages) throw new InvalidOperationException($"{host.ResidentVisible} instances for {pages} in view in frame {i}.");
            if (gpu && i == 1) scratch = host.ResidentScratchBytes;
            if (gpu && i > 1 && host.ResidentScratchBytes != scratch) throw new InvalidOperationException($"A page out of view lost its list in frame {i}.");
        }
        if (!pictures[0].AsSpan().SequenceEqual(pictures[2]) || !pictures[1].AsSpan().SequenceEqual(pictures[3]))
            throw new InvalidOperationException("Turning away and back changed the picture.");
        // The tower stands in the middle, in front of the background.
        if (pictures[0].AsSpan(0, 4).SequenceEqual(pictures[0].AsSpan((64 * 192 + 96) * 4, 4))) throw new InvalidOperationException("The page in view did not draw.");
    }

    // Casters outside every cascade that follow the eye: the same picture, no draw, and no pass for moving casters.
    private static void OutOfReach(bool gpu)
    {
        using var host = new NativeHost(192, 128, true, "Resident", "review") { GpuDriven = gpu, GpuDrivenShadows = gpu, KeepPixels = true };
        ResidentScene near = new(), away = new();
        near.Add(new Batch(Cube, [Tower(0, 0, 1, Vector4.One)]));
        near.Add(new Batch(Cube, [new(Matrix4x4.CreateScale(40, .1f, 40), Vector4.One)]) { Passes = RenderPass.Color });
        away.Add(new Batch(Cube, [Tower(900, 0, 1, Vector4.One)]) { Passes = RenderPass.Shadow }, until: 5000);
        byte[]? last = null;
        for (int i = 0; i < 16; i++)
        {
            // Hold still, then walk. Each step draws without the far casters first.
            var eye = new Vector3(Math.Max(0, i / 2 - 3) * .01f, 2, 5);
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, -.35f, -1), Vector3.UnitY)
                    * Matrix4x4.CreatePerspectiveFieldOfView(.85f, 1.5f, .1f, 28),
                Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(-.6f, .8f, .25f)), 1.5f), default, default),
                SunShadows = new() { Cascades = 2, Distance = 16, Resolution = 512, CacheStatic = true, ReuseTiles = true }
            };
            near.AppendTo(scene);
            if (i % 2 == 1) away.AppendTo(scene);
            host.Draw(scene);
            if (i % 2 == 1)
            {
                if (!last!.AsSpan().SequenceEqual(host.Pixels)) throw new InvalidOperationException($"A caster out of reach changed frame {i}.");
                if (host.MovingSunDepth) throw new InvalidOperationException($"A caster out of reach counted as a moving one in frame {i}.");
            }
            last = [.. host.Pixels!];
        }
    }
#endif
}
