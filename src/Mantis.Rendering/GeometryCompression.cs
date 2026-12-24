using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Lossless compression for geometry the game keeps that way, and for dropped geometry that no renderer has drawn yet,
/// such as nearer detail levels. A large world builds most of its meshes long before they come into view.
/// </summary>
internal static class GeometryCompression
{
    // Give a renderer the time to upload what is in view first.
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(2);
    // Below this many bytes the arrays cost less than the work.
    private const int Smallest = 4096;

    public interface IWaiting
    {
        /// <summary>Two seconds have passed.</summary>
        void Idle();
    }

    private static readonly ConcurrentQueue<(WeakReference<IWaiting> Target, long Since)> Waiting = [];
    // A map that loads queues thousands of meshes at once. Leave the other half of the cores to the game.
    private static readonly int Workers = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);
    private static int _working;

    /// <summary>
    /// Call back in two seconds, on background threads where there are any. Stores then compress what no renderer has
    /// taken and released, and let go of arrays that were expanded for a reader.
    /// </summary>
    public static void Later(IWaiting target)
    {
        Waiting.Enqueue((new(target), Stopwatch.GetTimestamp()));
        AddWorker();
    }

    private static void AddWorker()
    {
        int working = Volatile.Read(ref _working);
        while (working < Workers && !Waiting.IsEmpty)
        {
            int seen = Interlocked.CompareExchange(ref _working, working + 1, working);
            if (seen == working)
            {
                _ = Task.Run(Work);
                return;
            }
            working = seen;
        }
    }

    private static async Task Work()
    {
        try
        {
            while (Waiting.TryDequeue(out var next))
            {
                var left = Wait - Stopwatch.GetElapsedTime(next.Since);
                if (left > TimeSpan.Zero) await Task.Delay(left).ConfigureAwait(false);
                if (next.Target.TryGetTarget(out var target)) target.Idle();
            }
        }
        finally { Interlocked.Decrement(ref _working); }
        // Something can have arrived between the last look and the line above.
        AddWorker();
    }

    /// <summary>
    /// Compress whole 32-bit words. Each component becomes the difference from the element before, split into four
    /// planes of bytes, so that constant and slowly changing parts nearly vanish. Null when it would save too little.
    /// </summary>
    public static byte[]? Compress<T>(T[] data) where T : unmanaged
    {
        var words = MemoryMarshal.Cast<T, uint>(data.AsSpan());
        int bytes = checked(words.Length * 4);
        if (bytes < Smallest) return null;
        int parts = words.Length / data.Length, count = data.Length;
        var planes = ArrayPool<byte>.Shared.Rent(bytes);
        var packed = ArrayPool<byte>.Shared.Rent(BrotliEncoder.GetMaxCompressedLength(bytes));
        try
        {
            for (int part = 0; part < parts; part++)
            {
                var (a, b, c, d) = Planes(planes, part, count);
                uint last = 0;
                for (int i = 0; i < count; i++)
                {
                    uint word = words[i * parts + part], step = word - last;
                    last = word;
                    // Small steps down have small codes too.
                    step = step << 1 ^ (uint)((int)step >> 31);
                    (a[i], b[i], c[i], d[i]) = ((byte)step, (byte)(step >> 8), (byte)(step >> 16), (byte)(step >> 24));
                }
            }
            return BrotliEncoder.TryCompress(planes.AsSpan(0, bytes), packed, out int size, quality: 1, window: 22) && size < bytes * 3L / 4
                ? packed.AsSpan(0, size).ToArray() : null;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(planes);
            ArrayPool<byte>.Shared.Return(packed);
        }
    }

    public static void Expand<T>(byte[] compressed, T[] data) where T : unmanaged
    {
        var words = MemoryMarshal.Cast<T, uint>(data.AsSpan());
        int bytes = words.Length * 4, parts = words.Length / data.Length, count = data.Length;
        var planes = ArrayPool<byte>.Shared.Rent(bytes);
        try
        {
            if (!BrotliDecoder.TryDecompress(compressed, planes.AsSpan(0, bytes), out int size) || size != bytes)
                throw new InvalidOperationException("Compressed geometry is damaged.");
            for (int part = 0; part < parts; part++)
            {
                var (a, b, c, d) = Planes(planes, part, count);
                uint last = 0;
                for (int i = 0; i < count; i++)
                {
                    uint step = (uint)(a[i] | b[i] << 8 | c[i] << 16 | d[i] << 24);
                    words[i * parts + part] = last += step >> 1 ^ (uint)-(int)(step & 1);
                }
            }
        }
        finally { ArrayPool<byte>.Shared.Return(planes); }
    }

    private static PlaneSet Planes(byte[] planes, int part, int count) => new(planes, part * count * 4, count);

    private readonly ref struct PlaneSet(byte[] planes, int at, int count)
    {
        public void Deconstruct(out Span<byte> a, out Span<byte> b, out Span<byte> c, out Span<byte> d)
        {
            a = planes.AsSpan(at, count);
            b = planes.AsSpan(at + count, count);
            c = planes.AsSpan(at + 2 * count, count);
            d = planes.AsSpan(at + 3 * count, count);
        }
    }
}
