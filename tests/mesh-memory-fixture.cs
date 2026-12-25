using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Mantis.Graphics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A yard of static meshes that between them need every vertex layout and index width, drawn by the passes that read
// vertices: sun cascades, a local shadow, depth, motion, color and glass. "full" keeps today's vertices, "compact" packs
// them, "compressed" also compresses the CPU copies, "dropped" and "reload" give them up, and "stream" sends everything ahead in pieces.
public static partial class Program
{
    private const int Frames = 8, Budget = 64 * 1024;
    private static readonly List<WeakReference> Arrays = [];

    private sealed class Yard
    {
        public readonly List<Batch> West = [], East = [];
        public readonly ResidentScene Bricks = new();
        public readonly Scene Scene = new();
        public readonly List<Batch> Resident = [];
        private readonly List<Batch> _drawn = [];
        public SkinPose[] Reeds = [];

        public IEnumerable<Batch> All
        {
            get
            {
                Scene.Batches.Clear();
                Bricks.AppendTo(Scene);
                return [.. West, .. East, .. Scene.Batches];
            }
        }

        public Scene Frame(int frame, bool empty)
        {
            float turn = frame * .02f;
            var eye = new Vector3(5 * MathF.Sin(turn), 4.5f, 11);
            Scene.ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, .8f, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.5f, .1f, 60);
            Scene.Lighting = new(Matrix4x4.Identity, new(eye, frame / 60f),
                new(Vector3.Normalize(new(-.5f, .7f, .4f)), 1.4f), default, default);
            Scene.SunShadows = new() { Cascades = 2, Distance = 30, Resolution = 1024 };
            Scene.LocalLights = [new() { Position = new(0, 3, 2), Intensity = new(9, 6, 3), Range = 9, Shadows = true }];
            // The first half compares plain frames. Temporal anti-aliasing then adds motion vectors and a history.
            Scene.Temporal = empty || frame < Frames / 2 ? null : new TemporalAntialiasing(.85f);
            Scene.Batches.Clear();
            if (empty) return Scene;
            Scene.Batches.AddRange(West);
            // The east side leaves for a frame and comes back.
            if (frame is not (2 or 5)) Scene.Batches.AddRange(East);
            // A renderer never streams a skin, so the reeds come after the frame that shows a streamed yard.
            if (frame is not (0 or 2 or 5)) for (int i = 0; i < Reeds.Length; i++)
            {
                var bones = Bones();
                for (int b = 1; b < bones.Length; b++) bones[b] = bones[b] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .3f * MathF.Sin(frame + i + b)) };
                Reeds[i].SetLocal(bones, [.5f + .5f * MathF.Cos(frame + i)]);
                Reeds[i].AddTo(Scene, Matrix4x4.CreateTranslation(.8f + i * 1.7f, 0, 3.4f), Vector4.One);
            }
            Bricks.AppendTo(Scene);
            return Scene;
        }
    }

    // A rounded, colored and textured block of cells x cells quads on each of its six sides.
    private static (Vertex[], uint[]) Block(int cells, float tiling, float glow, float round)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int side = 0; side < 6; side++)
        {
            var normal = new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ }[side];
            var u = MathF.Abs(normal.Y) > .5f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, normal);
            var v = Vector3.Cross(normal, u);
            uint first = (uint)vertices.Count;
            for (int y = 0; y <= cells; y++)
            for (int x = 0; x <= cells; x++)
            {
                float s = x / (float)cells, t = y / (float)cells;
                var p = normal * .5f + u * (s - .5f) + v * (t - .5f);
                var ball = Vector3.Normalize(p);
                var tint = new Vector4(.35f + .6f * s, .4f + .5f * t, .9f - .6f * s * t, 1);
                vertices.Add(new(Vector3.Lerp(p, ball * .6f, round), Vector3.Normalize(Vector3.Lerp(normal, ball, round)),
                    new(tint.X * glow, tint.Y * glow, tint.Z * glow, 1), new Vector2(s, t) * tiling));
            }
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++)
            {
                uint a = first + (uint)(y * (cells + 1) + x), b = a + 1, c = a + (uint)cells + 1, d = c + 1;
                indices.AddRange([a, b, d, a, d, c]);
            }
        }
        return ([.. vertices], [.. indices]);
    }

    private static Bone[] Bones() => [.. Enumerable.Range(0, 4).Select(i => new Bone("b" + i, i - 1, i == 0 ? default : new(0, .5f, 0), Quaternion.Identity, Vector3.One))];

    // A blade on four bones that a shape makes wider. Two models share it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static SkinPose[] Reeds(string mode)
    {
        const int Rows = 9;
        var vertices = new Vertex[Rows * 2];
        var weights = new SkinWeights[vertices.Length];
        var wide = new Vector3[vertices.Length];
        var indices = new List<uint>();
        for (int i = 0; i < vertices.Length; i++)
        {
            float up = i / 2 * .25f, side = i % 2 * 2 - 1, at = up / .5f;
            int bone = Math.Min((int)at, 3);
            vertices[i] = new(new(side * .16f, up, 0), Vector3.UnitZ, new(.3f + .1f * i % .5f, .8f, .3f, 1), new(i % 2, up));
            weights[i] = new(bone, Math.Min(bone + 1, 3), 0, 0, new(1 - at % 1, at % 1, 0, 0));
            wide[i] = new(side * .2f * MathF.Sin(up * 1.5f), 0, 0);
            if (i < 2 || i % 2 == 0) continue;
            uint a = (uint)i - 3, b = a + 1, c = a + 2, d = a + 3;
            indices.AddRange([a, b, d, a, d, c]);
        }
        var bones = Bones();
        var inverse = Enumerable.Range(0, 4).Select(i => Matrix4x4.CreateTranslation(0, -.5f * i, 0)).ToArray();
        uint[] order = [.. indices];
        var plain = new SkinPart("reed", new Mesh(vertices, order) { Material = new(new(.9f, .9f, .9f, 1), 0, .7f) }, [0, 1, 2, 3], inverse, weights, new MorphTarget("wide", wide));
        SkinnedModel first = new([plain], bones, []), second = new([plain], bones, []);
        SkinPose[] poses = [first.CreatePose(SkinningMode.Gpu), second.CreatePose(SkinningMode.Gpu)];
        var skin = poses[0].Mesh.Skin!;
        if (mode is "full" or "dropped" or "stream") Arrays.AddRange([new(vertices), new(order), new(skin.Weights), new(skin.MorphTable)]);
        if (mode is "dropped" or "stream") first.DropCpuCopy();
        // A pose can still start without the copy.
        return mode is "dropped" ? [poses[0], second.CreatePose(SkinningMode.Gpu)] : poses;
    }

    private static TextureMap Checks(int size, int cell)
    {
        var pixels = new byte[size * size * 4];
        for (int i = 0; i < size * size; i++)
        {
            bool on = (i % size / cell + i / size / cell) % 2 == 0;
            (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], pixels[i * 4 + 3]) =
                on ? ((byte)230, (byte)215, (byte)180, (byte)255) : ((byte)110, (byte)60, (byte)50, (byte)255);
        }
        return new(new Atlas(size, size, pixels));
    }

    private static Yard Build(string mode)
    {
        Arrays.Clear();
        var yard = new Yard();
        var checks = Checks(256, 32);
        // West is one of each kind. East is more of them, one with too many vertices for 16-bit indices.
        void Add(List<Batch> to, int column, int row, int cells, float tiling = 1, float glow = 1, float round = .4f,
            bool mapped = false, bool mirror = false, float alpha = 1, float bend = 0, bool scalar = false)
        {
            Func<(Vertex[], uint[])> make = () =>
            {
                var made = Block(cells, tiling, glow, round);
                // A normal of another length cannot be packed and keeps the full vertex.
                if (bend != 0) for (int i = 0; i < made.Item1.Length; i++) made.Item1[i] = made.Item1[i] with { Normal = made.Item1[i].Normal * bend };
                if (scalar) for (int i = 0; i < made.Item1.Length; i++) made.Item1[i] = made.Item1[i] with { UV = new(made.Item1[i].UV.X, 0) };
                return made;
            };
            var (vertices, indices) = make();
            Arrays.Add(new(vertices));
            Arrays.Add(new(indices));
            var mesh = new Mesh(vertices, indices)
            {
                Material = new PbrMaterial(new(1, 1, 1, alpha), 0, .6f),
                Maps = mapped ? new SurfaceMaps(checks, Alpha: alpha < 1 ? AlphaMode.Blend : AlphaMode.Opaque) : null,
                Uv1 = mapped ? new Vector2[vertices.Length] : null
            };
            if (mode is "dropped" or "stream") mesh.DropCpuCopy();
            else if (mode == "reload") mesh.DropCpuCopy(make);
            else if (mode == "compressed") mesh.CompressCpuCopy();
            var model = Matrix4x4.CreateScale(mirror ? -1 : 1, 1, 1) * Matrix4x4.CreateRotationY(column * .4f + row)
                * Matrix4x4.CreateTranslation(column * 1.7f, .7f, row * -1.9f + 2);
            to.Add(new Batch(mesh, [new(model, new(1, 1, 1, alpha))])
                { Passes = alpha < 1 ? RenderPass.Transparent : RenderPass.Both });
        }

        var ground = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(new(.5f, .5f, .46f, 1), 0, .9f) };
        yard.West.Add(new(ground, [new(Matrix4x4.CreateScale(24, .2f, 24) * Matrix4x4.CreateTranslation(0, -.1f, 0), Vector4.One)]));
        Add(yard.West, -3, 0, 8);
        Add(yard.West, -2, 0, 20, round: 1);
        Add(yard.West, -1, 0, 8, glow: 1.6f);                 // wide colors
        Add(yard.West, -3, 1, 8, tiling: 6, mapped: true);
        Add(yard.West, -2, 1, 8, tiling: 41.37f, mapped: true); // wide UVs
        Add(yard.West, -1, 1, 8, tiling: 41.37f, glow: 1.3f, mapped: true);
        Add(yard.West, -4, 0, 8, tiling: 41.37f, mapped: true, scalar: true); // U alone, as a float
        Add(yard.West, -4, 1, 8, tiling: 41.37f, glow: 1.3f, mapped: true, scalar: true);
        Add(yard.East, 0, 0, 8, mirror: true, mapped: true, tiling: -2);
        Add(yard.East, 1, 0, 6, bend: .5f);                   // the full vertex
        Add(yard.East, 2, 0, 110, round: .8f);                // 73,926 vertices
        Add(yard.East, 0, 1, 40, round: .2f, mapped: true, tiling: 3);
        Add(yard.East, 1, 1, 8, alpha: .5f, mapped: true, tiling: 2);
        Add(yard.East, 2, 1, 30, round: 1);
        yard.Reeds = Reeds(mode);
        var brick = new Mesh([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]) { Material = new(new(.8f, .4f, .3f, 1), 0, .8f) };
        if (mode is "dropped" or "stream") brick.DropCpuCopy();
        yard.Bricks.Add(new(brick, [.. Enumerable.Range(0, 400).Select(i => new Instance(Matrix4x4.CreateScale(.2f, .1f, .12f)
            * Matrix4x4.CreateTranslation(i % 40 * .3f - 6, .05f + i / 40 * .11f, -4), new(.7f + i % 3 * .1f, .8f, .8f, 1)))])
            { Passes = RenderPass.Color });
        return yard;
    }

    private static void Setup(GpuHost host, string mode)
    {
        host.ReuseDepthVertices = true;
        host.GpuDriven = true;
        host.CompactGeometry = mode != "full";
        host.StreamBytesPerFrame = Budget;
    }

    // Stream the yard into a renderer that draws an empty scene. False until everything has arrived.
    private static UploadArea? _area;
    private static int _streamFrames, _largest;
    private static long _sent;
    private static bool Warm(GpuHost host, Yard yard, Action<Scene> draw)
    {
        _area ??= host.Stream(yard.All);
        if (_area.Ready) return true;
        draw(yard.Frame(0, empty: true));
        _streamFrames++;
        _largest = Math.Max(_largest, host.StreamedBytes);
        _sent += host.StreamedBytes;
        if (_streamFrames > 100_000) throw new InvalidOperationException("The area never became ready.");
        return false;
    }

    private static string Report(GpuHost host, int frame)
    {
        // The arrays of a mesh that dropped them must be collectable once they were drawn.
        int alive = -1;
        if (frame == Frames - 1)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            alive = Arrays.Count(static a => a.IsAlive);
        }
        return $$"""{"uploadedBytes":{{host.UploadedBytes}},"geometryBytes":{{host.GeometryBytes}},"pinnedBytes":{{host.PinnedBytes}},"arrays":{{Arrays.Count}},"alive":{{alive}},"streamFrames":{{_streamFrames}},"largest":{{_largest}},"sent":{{_sent}},"areaBytes":{{_area?.UploadedBytes ?? 0}},"budget":{{Budget}}}""";
    }

    private static Yard _yard = null!;

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static bool Prepare(string mode)
    {
        if (_yard == null)
        {
            Setup(Renderer.Host, mode);
            _yard = Build(mode);
        }
        return mode != "stream" || Warm(Renderer.Host, _yard, Renderer.Render);
    }

    [JSExport]
    public static string Render(int frame)
    {
        Renderer.Render(_yard.Frame(frame, empty: false));
        if (frame == 0) _area?.Dispose();
        return Report(Renderer.Host, frame);
    }
#else
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args[0] == "measure")
        {
            Measure(args[1], int.Parse(args[2]));
            return;
        }
        string mode = args[0];
        using var host = new NativeHost(384, 256, true, "Mesh memory", "review") { CaptureMotion = true };
        Setup(host, mode);
        _yard = Build(mode);
        // The background thread waits two seconds before it compresses. The renderer then uploads from its result.
        if (mode == "compressed") Thread.Sleep(3000);
        while (mode == "stream" && !Warm(host, _yard, scene => host.Draw(scene))) { }
        for (int i = 0; i < Frames; i++)
        {
            host.Draw(_yard.Frame(i, empty: false), $"{mode}-{i}.png");
            // What the uploads expanded goes after another two seconds.
            if (mode == "compressed" && i == Frames - 1) Thread.Sleep(3000);
            if (host.MotionVectors is { } motion)
                File.WriteAllBytes($"{mode}-{i}.motion", System.Runtime.InteropServices.MemoryMarshal.AsBytes(motion.AsSpan()).ToArray());
            if (i == 0) _area?.Dispose();
            Console.WriteLine(Report(host, i));
        }
    }

    // Walk into an area of generated houses: what it holds in memory, and what the frames cost that upload it.
    // The modes are those above, and "stream" packs the vertices, drops the arrays and sends 4 MiB with each frame.
    private static void Measure(string mode, int houses)
    {
        using var host = new NativeHost(320, 192, true, "Mesh memory", "review")
            { ReuseDepthVertices = true, ProfileFrames = true, CompactGeometry = mode != "full" };
        var scene = new Scene();
        void View() => scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 30, 60), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.6f, .1f, 300);
        View();
        scene.Lighting = new(Matrix4x4.Identity, new(0, 30, 60, 0), new(Vector3.Normalize(new(-.5f, .7f, .4f)), 1.4f), default, default);
        scene.SunShadows = new() { Cascades = 2, Distance = 120, Resolution = 1024 };
        // Compile the pipelines with one house first.
        scene.Batches.AddRange(Town(mode, 1, -1));
        for (int i = 0; i < 5; i++) host.Draw(scene);
        var empty = scene.Batches.ToArray();
        long before = Heap();
        var town = Town(mode, houses, 0);
        long loaded = Heap() - before;

        double worst = 0, upload = 0;
        long most = 0;
        int frames = 0;
        void Draw()
        {
            long start = Stopwatch.GetTimestamp();
            host.Draw(scene);
            worst = Math.Max(worst, host.LastTimings.SubmissionMs);
            upload = Math.Max(upload, host.LastTimings.UploadMs);
            most = Math.Max(most, host.UploadedBytes);
            frames++;
        }
        UploadArea? area = null;
        if (mode == "stream")
        {
            area = host.Stream(town);
            while (!area.Ready)
            {
                Draw();
                Thread.Sleep(5);
            }
        }
        else host.Preload(town);
        // The frame that shows the area. A preload shows it at once, which costs the same upload.
        scene.Batches.AddRange(town);
        Draw();
        area?.Dispose();
        for (int i = 0; i < 3; i++) host.Draw(scene);
        long held = Heap() - before;
        Console.WriteLine($"{mode,-8} {houses} houses, {town.Sum(b => (long)b.Mesh.VertexCount):N0} vertices: heap {loaded / 1e6:0.0} MB loaded, "
            + $"{held / 1e6:0.0} MB once drawn. GPU geometry {host.GeometryBytes / 1e6:0.0} MB. Shown after {frames} frames. "
            + $"Largest upload {most / 1e6:0.00} MB, worst upload {upload:0.0} ms, worst frame {worst:0.0} ms");
        GC.KeepAlive(empty);

        static long Heap() => GC.GetTotalMemory(forceFullCollection: true);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<Batch> Town(string mode, int houses, int row)
    {
        var town = new List<Batch>();
        for (int i = 0; i < houses; i++)
        {
            var (vertices, indices) = Block(40 + i % 20, 4, 1, .3f + i * .001f);
            var mesh = new Mesh(vertices, indices) { Material = new(Vector4.One, 0, .7f) };
            if (mode is "dropped" or "stream") mesh.DropCpuCopy();
            town.Add(new(mesh, [new(Matrix4x4.CreateTranslation(i % 20 * 2 - 19, 1, row * 4 - i / 20 * 2), Vector4.One)]));
        }
        return town;
    }
#endif
}
