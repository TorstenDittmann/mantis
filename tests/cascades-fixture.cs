using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Graphics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Runtime.InteropServices;
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Cascaded sun shadows over a flat yard. Frame fields: scene, sun, cascades, stable texels,
// contact shadows (the static cache for the cache scene), then a scene parameter (camera step,
// local shadow budget, or for the masked scene 0 to split the casters between the near cascade and the
// rest and 1 to keep them in the near cascade only).
internal static partial class Program
{
    internal const int Yard = 0, Pan = 1, Contact = 2, Budget = 3, Cache = 4, Masked = 5, Retained = 6, Horizon = 7;

    // Inspect the final depth texture in the fixture only. A color comparison misses hidden casters.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_shadowMap")]
    private static extern ref nint ShadowMap(GpuHost host);
    private static readonly Mesh Stone = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(.25f, .25f, .25f, 1), 0, 1)
    };

    internal static Vector3 Sun(int sun) => Vector3.Normalize(sun == 0 ? new(.25f, 1, .15f) : new(-.8f, .2f, .3f));

    // Thin casters. Poles are 0.06 wide and the plate is 0.03 thick.
    internal static readonly (Vector3 Center, Vector3 Size)[] Casters =
    [
        (new(-1.2f, 1.5f, 7), new(.06f, 3, .06f)),
        (new(1, 1.5f, 3), new(.06f, 3, .06f)),
        (new(-2, 1.5f, -8), new(.06f, 3, .06f)),
        (new(2, 1.5f, -16), new(.06f, 3, .06f)),
        (new(-.5f, 1.2f, 5.5f), new(1.6f, .8f, .03f)),
        (new(-4, 2, -28), new(.4f, 4, .4f)),
    ];

    internal static (Vector3 Eye, Vector3 Target, float Fov) Camera(int scene, int step, int width, int height)
    {
        if (scene == Horizon)
        {
            // Render each pose twice, changing only the distance to the far clip plane.
            float yaw = (step / 2 - 2.5f) * .08f;
            var eye = new Vector3(0, 3, 10);
            return (eye, eye + new Vector3(MathF.Sin(yaw), -.6f, -MathF.Cos(yaw)), 1.2f);
        }
        if (scene == Pan)
        {
            // Looking straight down, each step moves the camera by exactly one floor pixel.
            float pixel = 2 * 8 * MathF.Tan(MathF.PI / 6) / height;
            var eye = new Vector3(step * pixel, 8, 0);
            return (eye, eye - Vector3.UnitY, MathF.PI / 3);
        }
        return (new(0, 3, 10), new(0, 0, 5), MathF.PI / 3);
    }

    // The cache scene keeps its arrays and one Scene per cache setting across frames, as a game would.
    // Separate blocks so the closest cascade can cull the far poles on a cache hit.
    private static readonly Instance[][] StaticPoles = Casters.Take(4).Select(c => new Instance(
        Matrix4x4.CreateScale(c.Size) * Matrix4x4.CreateTranslation(c.Center), Vector4.One)).Chunk(2).ToArray();
    private static readonly Instance[] LatePlate = [new(Matrix4x4.CreateScale(Casters[4].Size)
        * Matrix4x4.CreateTranslation(Casters[4].Center), Vector4.One)];
    private static readonly DynamicInstances Mover = new(1);
    private static readonly Scene[] CacheScenes = [new(), new()];
    // Move, hold, turn toward the yard and return before the sun starts moving.
    internal static (Vector3 Eye, Vector3 Target) CacheView(int step)
    {
        float x = step switch { < 2 => 0, < 5 => 1, 7 => 9, _ => 2 };
        return (new(x, 3, 10), new(step == 7 ? 0 : x, 0, 5));
    }

    private static Scene BuildCache(int width, int height, bool cached, int step)
    {
        var (eye, target) = CacheView(step);
        var toSun = Sun(1);
        if (step >= 10) toSun = Vector3.Normalize(toSun + new Vector3(.05f * Math.Min(step - 9, 3), 0, 0));
        var result = CacheScenes[cached ? 1 : 0];
        result.Batches.Clear();
        result.ViewProjection = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, 1, 80);
        result.Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, toSun, 40, 1024),
            new(eye, 0), new(toSun, .65f), default, default);
        result.SunShadows = new SunShadows
        {
            Distance = 40, ContactLength = 0, Resolution = 1024, CasterReach = 20, CacheStatic = cached
        };
        var floor = Matrix4x4.CreateScale(60, 1, 90) * Matrix4x4.CreateTranslation(0, -.5f, -20);
        result.Batches.Add(new(Stone, [new(floor, Vector4.One)]) { Passes = RenderPass.Color });
        foreach (var poles in StaticPoles) result.Batches.Add(new(Stone, poles) { Passes = RenderPass.Shadow });
        // A moving pole draws every frame. The plate joins the static casters on its second frame.
        Mover[0] = new(Matrix4x4.CreateScale(.06f, 3, .06f) * Matrix4x4.CreateTranslation(-2 + .4f * step, 1.5f, 4), Vector4.One);
        result.Batches.Add(Mover.Bind(Stone, RenderPass.Shadow));
        if (step >= 5) result.Batches.Add(new(Stone, LatePlate) { Passes = RenderPass.Shadow });
        return result;
    }

    // Two passes through the same edits. Direct, uncached draws are the depth reference.
    private static ResidentScene _pages = new();
    private static int _plate, _ranged;
    private static readonly Scene[] Districts = [new(), new()];

    private static Scene District(int width, int height, bool gpu, int step)
    {
        static Batch Plate(float x) => new(Stone,
            [new(Matrix4x4.CreateScale(1, 2, .3f) * Matrix4x4.CreateTranslation(x, 1, 7), Vector4.One)])
            { Passes = RenderPass.Shadow, ShadowCascades = 1 };
        if (step == 0)
        {
            _pages = new();
            // More than one block. The last 128 offscreen poles share blocks with visible ones.
            var poles = Enumerable.Range(0, 193).Select(j => new Instance(Matrix4x4.CreateScale(.08f, 3, .08f)
                * Matrix4x4.CreateTranslation(j % 3 == 0 ? j / 24f - 4 : 120, 1.5f, 5 - j % 17), Vector4.One)).ToArray();
            _pages.Add(new(Stone, poles) { Passes = RenderPass.Shadow });
            _plate = _pages.Add(Plate(-1));
            _ranged = _pages.Add(Plate(2) with { ShadowCascades = Batch.AllCascades },
                [new(new(Vector3.Zero, Vector3.Zero), 0, 15), new(new(new(-2), new(2)), 1, 20)]);
        }
        if (step == 7) _pages.Replace(_plate, Plate(1));
        if (step == 9) _pages.Remove(_plate);
        if (step == 17) _pages.Remove(_ranged);
        if (step == 19) _pages.Add(Plate(-1));
        // A cut reveals a new immutable page and changes the range of a second one.
        if (step == 31)
        {
            _pages.Add(Plate(2) with { ShadowCascades = Batch.AllCascades }, 0, 15);
            _pages.Add(Plate(1));
        }
        var scene = Districts[gpu ? 1 : 0];
        scene.CameraShot = step switch { 31 or 32 => 1, >= 33 => 2, _ => 0 };
        // A streaming arrival stays in the overlay during a sub-margin camera shift.
        var eye = new Vector3(step >= 20 ? .005f : 0, 3, step is >= 10 and <= 13 or 31 or 32 ? 19 : 10);
        var sun = Sun(step == 14 ? 1 : 0);
        scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 0, 5), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3, (float)width / height, 1, 80);
        scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 40), new(eye, step), new(sun, .65f), default, default);
        scene.SunShadows = step == 16 ? null : new()
        {
            Distance = 40, Resolution = 256, ContactLength = 0, CacheStatic = gpu && step != 15, ReuseTiles = gpu,
            LayeredDepth = step is not (>= 23 and <= 25)
        };
        // Change only the texture layout, keeping the same projection and tile dimensions.
        scene.Atmosphere = step >= 23 ? new Atmosphere { Density = .025f, Distance = 35 } : null;
        scene.LocalLights = step is 12 or 13 ?
            [LocalLight.Point(new(-1, 2, 2), new(20, 12, 6), 6, true),
             LocalLight.Spot(new(0, 4, 0), new(30, 30, 30), 8, -Vector3.UnitY, .3f, .6f, true)] : [];
        scene.Batches.Clear();
        scene.Batches.Add(new(Stone, [new(Matrix4x4.CreateScale(60, 1, 90) *
            Matrix4x4.CreateTranslation(0, -.5f, -20), Vector4.One)]) { Passes = RenderPass.Color });
        _pages.AppendTo(scene);
        if (step is 3 or 4 or >= 23 and <= 28 or 33 or 34)
        {
            float x = step >= 33 ? step - 33 : step >= 23 ? (step - 25) * .4f : step - 3;
            Mover[0] = new(Matrix4x4.CreateScale(1, 2, .5f) * Matrix4x4.CreateTranslation(x, 1, 3), Vector4.One);
            scene.Batches.Add(Mover.Bind(Stone, RenderPass.Shadow));
        }
        return scene;
    }

    private static Scene Prepare(GpuHost host, int width, int height, int[] frame)
    {
        host.GpuDrivenShadows = frame[0] == Retained && frame[4] != 0;
        host.UploadCacheLimit = frame[0] == Retained && frame[5] >= 31 ? 1L << 20 : 0;
        host.ShadowScratchLimit = frame[0] == Retained && frame[5] is 13 or 34 ? 0 : 64L * 1024 * 1024;
        return Build(width, height, frame);
    }

    internal static Scene Build(int width, int height, int[] f)
    {
        int scene = f[0], sun = f[1], cascades = f[2], stable = f[3], contact = f[4], parameter = f[5];
        if (scene == Cache) return BuildCache(width, height, contact != 0, parameter);
        if (scene == Retained) return District(width, height, contact != 0, parameter);
        var (eye, target, fov) = Camera(scene, parameter, width, height);
        var up = scene == Pan ? -Vector3.UnitZ : Vector3.UnitY;
        var toSun = Sun(sun);
        bool plain = scene == Contact && parameter != 0;
        if (plain)
        {
            // Fly toward the sun above a bare plane. Its depth increases along
            // the light ray, but sampling the same texel cannot produce a contact.
            eye = new(0, Math.Abs(parameter), 0);
            target = eye + new Vector3(0, -.65f, -1);
            toSun = Vector3.Normalize(new(.12f, .35f, -1));
        }
        var (near, far) = scene == Horizon ? (.01f, parameter % 2 == 1 ? 2000 : 80) : (1f, plain ? 1000 : 80);
        var result = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, target, up)
                * Matrix4x4.CreatePerspectiveFieldOfView(fov, (float)width / height, near, far),
            // The single map is unused with cascades. Keep a valid matrix for culling helpers.
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, toSun, 40, 1024),
                new(eye, 0), new(toSun, .65f), default, default),
            SunShadows = new SunShadows
            {
                Cascades = cascades, Distance = 40, StableTexels = stable != 0,
                ContactLength = contact != 0 ? .35f : 0, Resolution = 1024, CasterReach = 20
            }
        };
        if (plain)
        {
            if (parameter < 0)
            {
                // The same surface as one large primitive clipped to the frustum.
                var slab = Matrix4x4.CreateScale(1200, 1, 1200) * Matrix4x4.CreateTranslation(0, -.5f, 0);
                result.Batches.Add(new(Stone, [new(slab, Vector4.One)]));
                return result;
            }
            // A grid of contiguous ground tiles leaves the near view and distant
            // flight in the same geometry, without any objects standing on it.
            var tiles = new List<Instance>();
            for (int z = 0; z < 8; z++)
            for (int x = -5; x <= 5; x++)
                tiles.Add(new(Matrix4x4.CreateScale(64, 1, 64) * Matrix4x4.CreateTranslation(64 * x, -.5f, -32 - 64 * z), Vector4.One));
            result.Batches.Add(new(Stone, [.. tiles]));
            return result;
        }
        var floor = Matrix4x4.CreateScale(60, 1, 90) * Matrix4x4.CreateTranslation(0, -.5f, -20);
        result.Batches.Add(new(Stone, [new(floor, Vector4.One)]) { Passes = RenderPass.Color });
        if (scene == Contact)
        {
            // Visible casters resting on the floor feed the camera depth prepass.
            result.Add(Stone, Matrix4x4.CreateScale(.5f) * Matrix4x4.CreateTranslation(-.6f, .25f, 6), Vector4.One);
            result.Add(Stone, Matrix4x4.CreateScale(.08f, 1, .08f) * Matrix4x4.CreateTranslation(.8f, .5f, 7), Vector4.One);
            return result;
        }
        var instances = Casters.Select(c => new Instance(
            Matrix4x4.CreateScale(c.Size) * Matrix4x4.CreateTranslation(c.Center), Vector4.One)).ToArray();
        // Shadow-only casters leave the camera image as floor and shadow, so probes need no masks.
        if (scene == Masked)
        {
            result.Batches.Add(new(Stone, instances) { Passes = RenderPass.Shadow, ShadowCascades = 0b0001 });
            if (parameter == 0) result.Batches.Add(new(Stone, instances) { Passes = RenderPass.Shadow, ShadowCascades = 0b1110 });
            return result;
        }
        result.Batches.Add(new(Stone, instances) { Passes = RenderPass.Shadow });
        if (scene == Budget)
        {
            result.LocalShadowBudget = parameter;
            result.LocalLights =
            [
                LocalLight.Point(new(-1, 2, 2), new(20, 12, 6), 6, true),
                LocalLight.Point(new(3, 2, -10), new(6, 12, 20), 6, true),
                LocalLight.Spot(new(0, 4, 0), new(30, 30, 30), 8, -Vector3.UnitY, .3f, .6f, true)
            ];
        }
        return result;
    }

    private static object Splits(Scene scene)
    {
        if (scene.SunShadows == null) return Array.Empty<object>();
        Span<ShadowCascade> fitted = stackalloc ShadowCascade[SunShadows.MaxCascades];
        var sun = scene.Lighting!.Value;
        int count = SunCascades.Fit(scene.ViewProjection, new(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z),
            new(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z), scene.SunShadows!, fitted);
        return fitted[..count].ToArray().Select(c => new { far = c.Far, texel = c.Texel }).ToArray();
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(int width, int height, int[] frame) => Renderer.Render(Prepare(Renderer.Host, width, height, frame));

    [JSExport]
    public static nint ShadowTexture() => GetGPUTextureNative(ShadowMap(Renderer.Host));

    [JSExport]
    public static string Describe(int width, int height, int[] frame)
    {
        if (frame[0] == Retained) return "[]"; // Do not apply edits twice.
        // Reflection-based serialization is disabled in the trimmed browser build.
        var scene = Build(width, height, frame);
        Span<ShadowCascade> fitted = stackalloc ShadowCascade[SunShadows.MaxCascades];
        var sun = scene.Lighting!.Value;
        int count = SunCascades.Fit(scene.ViewProjection, new(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z),
            new(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z), scene.SunShadows!, fitted);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        return "[" + string.Join(",", fitted[..count].ToArray().Select(c =>
            string.Format(culture, "{{\"far\":{0:R},\"texel\":{1:R}}}", c.Far, c.Texel))) + "]";
    }
#else
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_device")]
    private static extern ref nint Device(GpuHost host);

    private static unsafe string DepthHash(GpuHost host)
    {
        var (w, h) = host.SunShadowSize;
        int bytes = checked(w * h * sizeof(float));
        int physical = host.MovingSunDepth ? bytes * 2 : bytes;
        nint device = Device(host);
        var download = CreateGPUTransferBuffer(device, new() { Size = (uint)physical, Usage = GPUTransferBufferUsage.Download });
        try
        {
            var commands = AcquireGPUCommandBuffer(device);
            var pass = BeginGPUCopyPass(commands);
            DownloadFromGPUTexture(pass, new() { Texture = ShadowMap(host), W = (uint)w, H = (uint)h, D = 1 },
                new() { TransferBuffer = download });
            if (host.MovingSunDepth)
                DownloadFromGPUTexture(pass, new() { Texture = ShadowMap(host), W = (uint)w, H = (uint)h, D = 1, Layer = 1 },
                    new() { TransferBuffer = download, Offset = (uint)bytes });
            EndGPUCopyPass(pass);
            if (!SubmitGPUCommandBuffer(commands)) throw new InvalidOperationException("Depth capture failed.");
            nint mapped = MapGPUTransferBuffer(device, download, false);
            if (mapped == 0) throw new InvalidOperationException("Depth readback failed.");
            try
            {
                // Compare the effective sun depth at every texel, including occluded casters.
                var depth = new Span<float>((void*)mapped, physical / sizeof(float));
                int pixels = bytes / sizeof(float);
                if (host.MovingSunDepth)
                    for (int i = 0; i < pixels; i++) depth[i] = MathF.Min(depth[i], depth[i + pixels]);
                return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    MemoryMarshal.AsBytes(depth[..pixels])));
            }
            finally { UnmapGPUTransferBuffer(device, download); }
        }
        finally { ReleaseGPUTransferBuffer(device, download); }
    }

    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Cascades", "review") { ProfileFrames = true };
        for (int i = 0; i < args.Length - 2; i++)
        {
            var frame = args[i + 2].Split(',').Select(int.Parse).ToArray();
            host.CaptureResidentCounts = frame[0] == Retained;
            var scene = Prepare(host, width, height, frame);
            host.Draw(scene, $"{i}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                cascades = Enumerable.Range(0, host.ShadowCascades).Select(c => new
                {
                    drawCalls = host.CascadeStats(c).DrawCalls, triangles = host.CascadeStats(c).Triangles,
                    redrawn = (host.StaticCascadeRedraws & (1 << c)) != 0, cachedTriangles = host.CachedCascadeStats(c).Triangles
                }).ToArray(),
                faces = host.LocalShadowFaces, dropped = host.LocalShadowsDropped,
                bypassed = host.StaticCascadeBypassed, copyBytes = host.StaticCascadeCopyBytes,
                layered = host.LayeredSunDepth, moving = host.MovingSunDepth,
                depthHash = frame[0] is Cache or Retained ? DepthHash(host) : null,
                reused = host.ReusedSunDepth, indirect = host.ShadowIndirectDrawCalls, scratch = host.ShadowScratchBytes,
                candidates = host.ShadowCandidates, visible = host.ShadowVisible, shadowTriangles = host.PassStats(FrameStage.Shadow).Triangles,
                targets = host.TargetCount, bytes = host.TargetBytes, releases = host.TargetReleases,
                depth = host.LastTimings.DepthMs.HasValue, splits = Splits(scene)
            }));
        }
    }
#endif
}
