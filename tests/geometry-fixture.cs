using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    public static void Main()
    {
#if !WEB
        Run().GetAwaiter().GetResult();
#endif
    }

#if WEB
    // The page checks the frame's pixels, live buffers and copied bytes independently of the host's counters.
    [JSImport("check", "probe")]
    private static partial void CheckPage(int frame, int buffers, int uploaded, int left, int right, int chunks, int staging);

    [JSExport]
#endif
    public static async Task Run()
    {
#if WEB
        var renderer = new WebRenderer();
#else
        using var host = new NativeHost(128, 80, true);
#endif
        var world = new VoxelWorld(.05f, capacity: 2);
        using var geometry = new VoxelGeometry(world, _ => Vector4.One);
        var dense = new byte[VoxelChunk.Volume];
        for (int z = 0; z < 16; z++)
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    dense[VoxelChunk.Index(x, y, z)] = (byte)((x + y + z) % 2);
        var tiny = new byte[VoxelChunk.Volume];
        tiny[1] = 1;
        VoxelChunk a = default, b = new(2, 0, 0);
        world.Load(a, dense);
        world.Load(b, dense);

        int frame = 0;
        Dictionary<Array, ulong> previous = [];
        var scene = new Scene();
        geometry.Append(scene);
        Draw(); // Two checkerboards together exceed the 4 MiB staging threshold.
        Draw(); // Immutable geometry uploads nothing.
        world.Load(a, tiny);
        scene.Batches.Clear();
        geometry.Append(scene);
        Draw(); // A slot shrinks, its neighbor stays cached.
        var first = geometry.Get(a)!.Value;
        var second = geometry.Get(b)!.Value;
        world.Unload(b);
        scene.Batches.Clear();
        scene.Batches.Add(first);
        scene.Batches.Add(new(first.Mesh, second.Instances) { Passes = RenderPass.None });
        Draw(); // Retained instance slot must let go of its evicted mesh.
        scene.Batches.Clear();
        Draw();
        for (int i = 0; i < 20; i++)
        {
            var key = new VoxelChunk(i + 3, 0, 0);
            world.Load(key, tiny);
            scene.Batches.Add(geometry.Get(key)!.Value);
            scene.Batches.Add(first); // Stable chunk after a replacement in draw order.
            scene.Batches.Add(first); // Shared buffers across repeated draws.
            Draw();
            scene.Batches.Clear();
            world.Unload(key);
        }
        Draw();

        // Two poses share indices. A surface variant of the first pose also shares its vertices.
        uint[] triangle = [0, 1, 2];
        var leftPose = Pose(-.5f, new(1, 0, 0, 1));
        var rightPose = Pose(.5f, new(0, 1, 0, 1));
        var variant = new Mesh(leftPose.Vertices, triangle) { Surface = Surface.Wood };
        Instance[] leftGroup = [new(Matrix4x4.Identity, Vector4.One)];
        Instance[] rightGroup = [new(Matrix4x4.Identity, Vector4.One)];
        scene.Add(leftPose, leftGroup);
        scene.Add(variant, leftGroup);
        scene.Add(rightPose, rightGroup);
        const int red = 0xff0000, green = 0x00ff00, blue = 0x0000ff;
        if (leftPose.VertexRevision != 0) throw new Exception("New vertices must start at revision zero.");
        Draw(red, green);
        for (int i = 0; i < leftPose.Vertices.Length; i++)
            leftPose.Vertices[i] = leftPose.Vertices[i] with { Color = new(0, 0, 1, 1) };
        variant.MarkVerticesChanged();
        leftPose.MarkVerticesChanged();
        if (leftPose.VertexRevision != 2 || variant.VertexRevision != 2 || rightPose.VertexRevision != 0)
            throw new Exception("Revisions must follow the shared vertex array.");
        Draw(blue, green); // One vertex upload, despite two revisions and three draws.
        Draw(blue, green); // A stable pose costs no upload.
        scene.Batches.RemoveAt(1);
        var larger = new Vertex[64];
        leftPose.Vertices.CopyTo(larger, 0);
        scene.Batches[0] = new(new Mesh(larger, triangle), leftGroup);
        Draw(blue, green); // Grow the vertex slot and retain the shared topology.
        scene.Batches[0] = new(variant, leftGroup);
        Draw(blue, green); // Shrink the same slot.
        scene.Batches[0] = new(new Mesh(variant.Vertices, [1, 2, 0]), leftGroup);
        Draw(blue, green); // New indices only.
        scene.Batches.Clear();
        Draw();
        scene.Add(rightPose, rightGroup);
        scene.Add(leftPose, leftGroup);
        Draw(blue, green); // Reuse formerly empty slots in reverse draw order.
        scene.Batches.Clear();

        // Five millimetres between two surfaces half a kilometre away, seen past a near plane that a hand may come close
        // to. The one behind comes last, so it would win wherever both land on one depth.
        scene.ViewProjection = Matrix4x4.CreatePerspective(.01f, .01f, .005f, 4000);
        scene.Add(Far(leftPose, 500, new(0, 0, 1, 1)), leftGroup);
        scene.Add(Far(leftPose, 500.005f, new(1, 0, 0, 1)), leftGroup);
        scene.Add(Far(rightPose, 500, new(0, 1, 0, 1)), rightGroup);
        scene.Add(Far(rightPose, 500.005f, new(1, 0, 0, 1)), rightGroup);
        Draw(blue, green);
        scene.ViewProjection = Matrix4x4.Identity;
        scene.Batches.Clear();
        Draw();

#if WEB
        var device = renderer.Host;
#else
        var device = host;
#endif
        // The next camera shares topology with the first. Warm it once without drawing
        // it, leave both cameras, then edit a mesh while it is out of sight.
        scene.ClearColor = new(0, 0, 0, 1);
        Batch left = new(Pose(-.5f, new(1, 0, 0, 1)), leftGroup), right = new(rightPose, rightGroup);
        device.UploadCacheLimit = 5 * 256;
        device.Preload([right, right]);
        scene.Batches.Add(left);
        Cached(5, 0, 0, 460, red, 0);
        scene.Batches.Clear();
        Cached(0, 5, 0, 0);
        scene.Batches.Add(right);
        Cached(3, 2, 3, 0, 0, green);
        for (int i = 0; i < left.Mesh.Vertices.Length; i++)
            left.Mesh.Vertices[i] = left.Mesh.Vertices[i] with { Color = new(0, 0, 1, 1) };
        left.Mesh.MarkVerticesChanged();
        scene.Batches.Add(left);
        Cached(5, 0, 1, 144, blue, green);
        scene.Batches.Clear();
        Cached(0, 4, 0, 0); // Revised vertices are not retained.
        device.UploadCacheLimit = 256;
        Cached(0, 1, 0, 0);
        device.UploadCacheLimit = 0;
        Cached(0, 0, 0, 0);

        // An interface hands over a new array whenever it changes. Nothing can draw the old ones again, so their
        // buffers must go with them instead of filling the budget. What the game still holds stays cached.
        device.UploadCacheLimit = 1 << 20;
        Batch held = new(right.Mesh, [new(Matrix4x4.Identity, Vector4.One)]);
        scene.Batches.Add(held);
        Changing(236);
        for (int i = 0; i < 240; i++)
        {
            scene.Batches.Clear();
            scene.Batches.Add(new(right.Mesh, [new(Matrix4x4.Identity, Vector4.One)]));
            Changing(80);
            if (i % 10 == 9) await Collect();
        }
        if (device.UploadCacheBytes > 100 * 256)
            throw new Exception($"{device.UploadCacheBytes / 256} buffers kept for arrays that are gone.");
        scene.Batches.Clear();
        scene.Batches.Add(held);
        Changing(0);
        if (device.UploadCacheHits != 1) throw new Exception("An array the game still holds lost its buffer.");
        scene.Batches.Clear();
        device.UploadCacheLimit = 0;
        Cached(0, 0, 0, 0);

        // Two views share a large mutable draw. Update one scattered percent including both visible ends.
        var hidden = new Instance(Matrix4x4.CreateTranslation(10, 0, 0), Vector4.One);
        var crowd = new DynamicInstances(Enumerable.Repeat(hidden, 10_000).ToArray());
        var marker = Pose(0, Vector4.One);
        void Mark(int index, float x, Vector4 color) => crowd[index] = new(Matrix4x4.CreateTranslation(x, 0, 0), color);
        Mark(0, -.5f, new(1, 0, 0, 1));
        Mark(9900, .5f, new(0, 1, 0, 1));
        scene.Batches.Add(crowd.Bind(marker));
        Cached(3, 0, 0, 800_156, red, green);
        if (device.InstanceUploadBytes != 800_000) throw new Exception("Expected a full new instance buffer.");
        for (int i = 100; i < 9900; i += 100) Mark(i, 11, Vector4.One);
        Mark(0, .5f, new(0, 0, 1, 1));
        Mark(9900, -.5f, new(0, 1, 0, 1));
        Cached(3, 0, 0, 8000, green, blue);
        if (device.InstanceUploadBytes != 8000) throw new Exception("Expected one percent to change.");
        scene.ViewProjection = Matrix4x4.CreateScale(-1, -1, 1);
        Cached(3, 0, 0, 0, blue, green);
        for (int i = 1; i < 600; i++) Mark(i, 12, Vector4.One);
        Cached(3, 0, 0, 640 * 80, blue, green); // Ten blocks after the exact history wraps.
        for (int i = 1; i <= 129; i++) Mark(i * 70, 13, Vector4.One);
        Cached(3, 0, 0, (129 + 69) * 80, blue, green);
        if (device.InstanceUploadCopies != 128) throw new Exception("Expected one bridged gap.");
        for (int i = 1; i < 6000; i++) Mark(i, 14, Vector4.One);
        Cached(3, 0, 0, 800_000, blue, green); // Dense changes still take one full copy.

        // A quarter-detail particle pool, with two live slots on either side of a wrap.
        scene.ViewProjection = Matrix4x4.Identity;
        scene.Batches.Clear();
        crowd = new DynamicInstances(Enumerable.Repeat(hidden, 75).ToArray());
        Mark(74, -.5f, new(1, 0, 0, 1));
        Mark(0, .5f, new(0, 1, 0, 1));
        scene.Batches.Add(crowd.Bind(marker));
        Cached(3, 0, 0, 6000, red, green);
        Mark(74, .5f, new(0, 0, 1, 1));
        Mark(0, -.5f, new(0, 1, 0, 1));
        Cached(3, 0, 0, 160, green, blue);
        for (int i = 2; i <= 10; i += 2) Mark(i, 11, Vector4.One);
        Cached(3, 0, 0, 6000, green, blue);

        // A lit scene draws triangles in vertex cache order. Ordering these would hold the first picture, so it draws them as
        // they come. Their indices go once more when the order is ready, and the picture stays the same.
        scene.ViewProjection = Matrix4x4.Identity;
        scene.Lighting = new(Matrix4x4.Identity, new(0, 0, 4, 0), new(Vector3.UnitZ, 1.4f), default, default);
        scene.Batches.Clear();
        scene.Add(Scattered(-.5f, new(1, 0, 0, 1)), leftGroup);
        scene.Add(Scattered(.5f, new(0, 1, 0, 1)), rightGroup);
        const int Points = 2 * 101 * 101 * 48, Indices = 2 * 20_000 * 3 * 4;
        device.OrdersLater = true;
        Cached(6, 0, 0, Points + Indices + 160, name: "scattered");
        int again = 0, seen = 0;
        while (again < Indices)
        {
            await Collect();
            if (++seen == 1000) throw new Exception($"{again} of {Indices} bytes of ordered indices uploaded.");
#if WEB
            renderer.Render(scene);
            Check(frame, Live(6), (int)device.UploadedBytes, -1, -1);
#else
            host.Draw(scene, null);
            Thread.Sleep(1);
#endif
            again += (int)device.UploadedBytes;
            frame++;
        }
        Cached(6, 0, 0, 0, name: "ordered");

        // Motion vectors keep two physical buffers. Alternating edits must arrive in both,
        // even when unchanged frames separate the swaps. A new buffer has no history.
        scene.Batches.Clear();
        crowd = new DynamicInstances(Enumerable.Repeat(hidden, 10_000).ToArray());
        Mark(0, -.5f, Vector4.One);
        Mark(9900, .5f, Vector4.One);
        scene.Batches.Add(crowd.Bind(marker, RenderPass.Color));
        scene.Temporal = new TemporalAntialiasing();
        Temporal(800_000);
        Mark(0, -.4f, Vector4.One);
        Temporal(800_000);
        Temporal(0);
        Mark(9900, .4f, Vector4.One);
        Temporal(160);
        Mark(9900, .3f, Vector4.One);
        Temporal(80);
        for (int i = 1; i < 600; i++) Mark(i, 13, Vector4.One);
        Temporal((640 + 64) * 80); // The destination also missed slot 9900.
        Temporal(0);
        Mark(0, -.3f, Vector4.One);
        Temporal(640 * 80); // The other buffer has missed the first ten blocks too.
        Mark(9900, .2f, Vector4.One);
        Temporal(160);
        scene.Temporal = null;
        Mark(0, -.2f, Vector4.One);
        Temporal(80);

        void Temporal(int expected)
        {
#if WEB
            renderer.Render(scene);
#else
            host.Draw(scene);
#endif
            if (device.InstanceUploadBytes != expected)
                throw new Exception($"Expected {expected} instance bytes, uploaded {device.InstanceUploadBytes}.");
        }

        // The browser runtime collects only while no managed code is on the stack, so let the page have a turn.
        static async Task Collect()
        {
            GC.Collect();
#if WEB
            await Task.Delay(1);
#else
            await Task.CompletedTask;
#endif
        }

        void Changing(int uploaded)
        {
#if WEB
            renderer.Render(scene);
            Check(frame, Live(device.GeometryBuffers + (int)(device.UploadCacheBytes / 256)), uploaded, -1, -1);
#else
            host.Draw(scene, null);
#endif
            if (device.GeometryBuffers != 3 || device.UploadedBytes != uploaded)
                throw new Exception($"Frame {frame}, {device.GeometryBuffers} active, {device.UploadedBytes} uploaded.");
            frame++;
        }

        void Cached(int active, int idle, int hits, int uploaded, int a = -1, int b = -1, string? name = null)
        {
#if WEB
            renderer.Render(scene);
            Check(frame, Live(active + idle), uploaded, a, b);
#else
            host.Draw(scene, a < 0 ? name : $"{frame}-{a:x6}-{b:x6}.png");
#endif
            if (device.UploadCacheBytes != idle * 256 || device.UploadCacheHits != hits ||
                device.GeometryBuffers != active || device.UploadedBytes != uploaded)
                throw new Exception($"Frame {frame}, {device.GeometryBuffers} active, {device.UploadCacheBytes} cached, " +
                    $"{device.UploadCacheHits} hits, {device.UploadedBytes} uploaded.");
            frame++;
        }

#if WEB
        // Parts of a shared buffer are one live buffer for the page. A part that stays behind makes the counts differ.
        int Live(int buffers) => buffers - renderer.Host.SharedBuffers.Parts + renderer.Host.SharedBuffers.Chunks;
        void Check(int tick, int buffers, int uploaded, int left, int right) =>
            CheckPage(tick, buffers, uploaded, left, right, checked((int)renderer.Host.Transfers.StagingChunks),
                checked((int)renderer.Host.Transfers.StagingBytes));
#endif

        Mesh Pose(float x, Vector4 color) => new([
            new(new(x - .4f, -.75f, .5f), default, color, default),
            new(new(x + .4f, -.75f, .5f), default, color, default),
            new(new(x, .75f, .5f), default, color, default)
        ], triangle);

        // Twenty thousand triangles in no order.
        static Mesh Scattered(float x, Vector4 color)
        {
            const int n = 100;
            var vertices = new Vertex[(n + 1) * (n + 1)];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = new(new(x - .4f + .8f * (i % (n + 1)) / n, -.75f + 1.5f * (i / (n + 1)) / n, .5f), Vector3.UnitZ, color, default);
            var random = new Random(5);
            return new(vertices, [.. Enumerable.Range(0, n * n * 2).OrderBy(_ => random.Next()).SelectMany(t =>
            {
                uint a = (uint)(t / 2 + t / 2 / n), b = a + 1, c = a + n + 1;
                return (uint[])(t % 2 == 0 ? [a, b, c] : [b, c + 1, c]);
            })]);
        }

        Mesh Far(Mesh pose, float distance, Vector4 color) =>
            new([.. pose.Vertices.Select(v => v with { Position = new(v.Position.X * 500, v.Position.Y * 500, -distance), Color = color })], triangle);

        void Draw(int left = -1, int right = -1)
        {
            int bytes = 0, uploaded = frame == 0 ? 4 : 0;
            Dictionary<Array, ulong> current = [];
            foreach (var batch in scene.Batches)
            {
                Add(batch.Mesh.Vertices, 48, batch.Mesh.VertexRevision);
                Add(batch.Mesh.Indices, 4);
                Add(batch.Instances, 80);
            }
            if (frame == 0 && bytes <= 4 * 1024 * 1024) throw new Exception("Expected large upload.");
#if WEB
            renderer.Render(scene);
            var host = renderer.Host;
            Check(frame, Live(current.Count), uploaded, left, right);
#else
            host.Draw(scene, left < 0 ? null : $"{frame}-{left:x6}-{right:x6}.png");
#endif
            var copies = host.Transfers;
            if (frame == 0 && (copies.StagingChunks < 2 || copies.StagingBytes < uploaded + 252 ||
                copies.TextureBytes != 4 || copies.BufferBytes != uploaded - 4 || copies.UploadCopyBytes != uploaded))
                throw new Exception("Expected a padded white texel followed by the checkerboard buffers in several chunks.");
            if (frame == 1 && (copies.StagingBytes != 0 || copies.StagingChunks != 0 || copies.UploadCopies != 0 ||
                copies.BufferBytes != 0 || copies.TextureBytes != 0 || copies.QueueWriteBytes != copies.UniformBytes))
                throw new Exception("An unchanged scene must not resubmit the first frame's uploads.");
            if (host.GeometryBuffers != current.Count || host.GeometryBytes != bytes || host.UploadedBytes != uploaded ||
                host.StagingBytes > Math.Max(4 * 1024 * 1024, uploaded * 2))
                throw new Exception($"Frame {frame}, {host.GeometryBuffers} buffers, {host.GeometryBytes} bytes, " +
                    $"{host.UploadedBytes} uploaded, {host.StagingBytes} staging.");
            previous = current;
            frame++;

            void Add(Array data, int stride, ulong revision = 0)
            {
                if (!current.TryAdd(data, revision)) return;
                bytes += data.Length * stride;
                if (!previous.TryGetValue(data, out var old) || old != revision)
                    uploaded += data.Length * stride;
            }
        }
    }
}
