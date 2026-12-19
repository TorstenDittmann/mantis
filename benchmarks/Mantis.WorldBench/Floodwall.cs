using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;
using Mantis.Native;

namespace Mantis.WorldBench;

internal readonly record struct Frame(int Index, int Station, string Phase, double FrameMs,
    double LoadMs, double PrepareMs, double SubmissionMs, double WaitMs, int UploadBytes,
    long GeometryBytes, int GeometryBuffers, int StagingBytes, int DrawCalls, int CachedChunks);

/// <summary>Walk a floodwall, opening and repairing each sluice. Mark inspected sections permanently.</summary>
internal static class Floodwall
{
    private const int Radius = 2, Side = 2 * Radius + 1, Size = VoxelChunk.Size;
    public const int Capacity = Side * Side;
    private const float Cell = .5f;
    private const byte Wall = 3, Mark = 4;

    // Irregular terraces on either side of a level towpath. Always regenerate pristine cells,
    // including on the return trip, so only the world's sparse edits can restore the marks.
    private static byte[] Generate(VoxelChunk chunk)
    {
        var cells = new byte[VoxelChunk.Volume];
        for (int z = 0; z < Size; z++)
            for (int x = 0; x < Size; x++)
            {
                int gx = chunk.X * Size + x, gz = chunk.Z * Size + z;
                int terrace = ((gx >> 2) * 7 + (gz >> 2) * 3) & 3;
                int top = gz is >= 3 and <= 15 ? 1 : 1 + terrace;
                for (int y = 0; y <= top; y++)
                    cells[VoxelChunk.Index(x, y, z)] = (byte)(y == top ? 2 : 1);
                if (gz == 8)
                    for (int y = 2; y <= (x is 7 or 8 ? 10 : 8); y++)
                        cells[VoxelChunk.Index(x, y, z)] = Wall;
            }
        return cells;
    }

    public static (List<Frame> Frames, object Route) Run(NativeHost host, int reach)
    {
        int stops = 4 * reach + 1, reads = 0, reloadedMarks = 0, changes = 0;
        var frames = new List<Frame>(stops * 4);
        var world = new VoxelWorld(Cell, Capacity, editCapacity: 256);
        using var stream = new VoxelStream(world, (chunk, token) => new(Task.Run(() =>
        {
            Interlocked.Increment(ref reads);
            return Generate(chunk);
        }, token)), concurrency: 4);
        using var geometry = new VoxelGeometry(world, material => material switch
        {
            1 => new(.26f, .18f, .14f, 1),
            2 => new(.22f, .48f, .32f, 1),
            Wall => new(.53f, .56f, .58f, 1),
            Mark => new(1, .56f, .06f, 1),
            _ => throw new InvalidDataException("Unknown floodwall material.")
        });
        var scene = new Scene();
        for (int station = -reach; station <= reach; station++) Visit(station, returning: false);
        byte[] saved = world.CaptureEdits();
        for (int station = reach - 1; station >= -reach; station--) Visit(station, returning: true);

        if (reads != Capacity + (stops - 1) * Side || reloadedMarks != 2 * reach - Radius ||
            world.EditCount != 2 * reach + 1 || !saved.AsSpan().SequenceEqual(world.CaptureEdits()))
            throw new InvalidDataException("Unexpected chunk reads or persistent edits after returning.");
        return (frames, new
        {
            stops, distanceMeters = (stops - 1) * Size * Cell, chunkReads = reads,
            changedCells = changes, persistentCells = world.EditCount, reloadedMarks,
            editsSha256 = Convert.ToHexString(SHA256.HashData(saved))
        });

        void Visit(int station, bool returning)
        {
            int x = station * Size;
            long start = Stopwatch.GetTimestamp();
            int entering = station - Radius;
            bool reload = returning && entering >= -reach;
            if (reload && world.Contains(new(entering, 0, 0)))
                throw new InvalidDataException("Expected a previously evicted chunk.");
            long request = Stopwatch.GetTimestamp();
            // Keep SDL and publication on this thread. No prefetch or work hidden between frames.
            stream.RequestAsync(new(station, 0, 0), Radius).GetAwaiter().GetResult();
            if (!stream.TryApply() || world.Count != Capacity)
                throw new InvalidDataException("Incomplete floodwall window.");
            double loadMs = Stopwatch.GetElapsedTime(request).TotalMilliseconds;
            if (reload)
            {
                if (world.Get(entering * Size, 7, 8) != Mark)
                    throw new InvalidDataException("Missing inspection mark after eviction.");
                reloadedMarks++;
            }
            if (world.Get(x, 7, 8) != (returning ? Mark : Wall))
                throw new InvalidDataException("Unexpected inspection mark at the current sluice.");

            var focus = new Vector3(x * Cell, 2, 4.25f);
            var eye = focus + new Vector3(-1.4f, 2.8f, 7);
            var sun = Vector3.Normalize(new Vector3(.3f, .75f, .6f));
            scene.ViewProjection = Matrix4x4.CreateLookAt(eye, focus, Vector3.UnitY) *
                Matrix4x4.CreatePerspectiveFieldOfView(1, (float)host.Width / host.Height, .05f, 30);
            scene.Lighting = new(Lighting.DirectionalShadow(focus, sun, 24, host.ShadowSize),
                new(eye, 0), new(sun, 1), default, new(.68f, .78f, .9f, .025f));
            Draw("stream", start, loadMs);

            start = Stopwatch.GetTimestamp();
            Sluice(0);
            if (!returning) Write(x, 7, Mark);
            Draw("open", start);
            Draw("steady", Stopwatch.GetTimestamp());
            start = Stopwatch.GetTimestamp();
            Sluice(Wall);
            Draw("repair", start);

            void Sluice(byte material)
            {
                for (int y = 2; y < 6; y++)
                    for (int column = x - 2; column < x + 2; column++)
                        Write(column, y, material);
            }

            void Draw(string phase, long began, double load = 0)
            {
                bool open = phase is "open" or "steady";
                var probe = new Vector3(x + .5f, 3.5f, 9.5f) * Cell;
                if (world.Raycast(probe, -Vector3.UnitZ, 1, out _) == open)
                    throw new InvalidDataException($"Ray disagrees with {phase} at station {station}.");
                scene.Batches.Clear();
                geometry.AppendVisible(scene);
                long prepared = Stopwatch.GetTimestamp();
                host.Draw(scene);
                double elapsed = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
                if (host.DrawCalls == 0 || host.GeometryBuffers == 0 || !host.LastFrameLit ||
                    (phase is "open" or "repair" && host.UploadedBytes == 0))
                    throw new InvalidDataException($"Missing rendered geometry for {phase} at station {station}.");
                frames.Add(new(frames.Count, station, phase, elapsed, load,
                    Stopwatch.GetElapsedTime(began, prepared).TotalMilliseconds - load,
                    host.LastTimings.SubmissionMs, host.LastTimings.WaitMs, host.UploadedBytes,
                    host.GeometryBytes, host.GeometryBuffers, host.StagingBytes, host.DrawCalls, geometry.CachedChunks));
            }
        }

        void Write(int x, int y, byte material)
        {
            if (!world.Set(x, y, 8, material))
                throw new InvalidDataException($"Expected a cell change at ({x}, {y}, 8).");
            changes++;
        }
    }
}
