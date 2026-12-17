using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Sdl;
#endif

namespace Mantis.Probe;

internal static partial class Program
{
    public static void Main()
    {
#if !WEB
        Run();
#endif
    }

#if WEB
    [JSImport("check", "probe")]
    private static partial void Check(int frame, int buffers, int bytes, int uploaded, int vaos);

    [JSExport]
#endif
    public static void Run()
    {
#if WEB
        var renderer = new WebRenderer();
#else
        using var host = new SdlHost(128, 80, true);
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
        HashSet<Array> previous = [];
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
        Draw(); // Retained instance slot must let go of its old VAO and evicted mesh.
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

        void Draw()
        {
            int bytes = 0, uploaded = frame == 0 ? 4 : 0;
            HashSet<Array> current = [];
            HashSet<Instance[]> active = [];
            foreach (var batch in scene.Batches)
            {
                Add(batch.Mesh.Vertices, 48);
                Add(batch.Mesh.Indices, 4);
                Add(batch.Instances, 80);
                if (batch.Passes != RenderPass.None) active.Add(batch.Instances);
            }
            if (frame == 0 && bytes <= 4 * 1024 * 1024) throw new Exception("Expected large upload.");
#if WEB
            renderer.Render(scene);
            Check(frame, current.Count, bytes, uploaded, active.Count);
#else
            host.Draw(scene);
            if (host.GeometryBuffers != current.Count || host.GeometryBytes != bytes || host.UploadedBytes != uploaded ||
                host.StagingBytes > Math.Max(4 * 1024 * 1024, uploaded * 2))
                throw new Exception($"Frame {frame}, {host.GeometryBuffers} buffers, {host.GeometryBytes} bytes, " +
                    $"{host.UploadedBytes} uploaded, {host.StagingBytes} staging.");
#endif
            previous = current;
            frame++;

            void Add(Array data, int stride)
            {
                if (!current.Add(data)) return;
                bytes += data.Length * stride;
                if (!previous.Contains(data)) uploaded += data.Length * stride;
            }
        }
    }
}
