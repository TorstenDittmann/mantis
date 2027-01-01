// CPU cost of making and returning parts of one live GPU vertex buffer.
// dotnet run -c Release benchmarks/shared-buffer-scaling.cs
#:project ../src/Mantis.Gpu/Mantis.Gpu.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using static Mantis.Gpu.Api;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
nint device = CreateGPUDevice(GPUShaderFormat.WGSL, false, null);
if (device == 0) throw new InvalidOperationException("No GPU device");
try
{
    Console.WriteLine(GetGPUDeviceDriver(device));
    Console.WriteLine("layout,pairs,take_ms,give_ms,managed_bytes,offset_sum");
    foreach (int count in new[] { 64, 512, 3000 })
    foreach (bool mixed in new[] { false, true })
    {
        // One cube and one instance per pair. Equal strides are the control with no gaps.
        uint second = mixed ? 80u : 48u;
        nint[] parts = new nint[count * 2];
        const int trials = 21;
        double[] take = new double[trials], give = new double[trials];
        long[] allocated = new long[trials];
        ulong sum = 0;
        for (int trial = -5; trial < trials; trial++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            for (int i = 0; i < parts.Length; i += 2)
            {
                parts[i] = CreateGPUBuffer(device, new() { Usage = GPUBufferUsageFlags.Vertex, Stride = 48, Size = 24 * 48 });
                parts[i + 1] = CreateGPUBuffer(device, new() { Usage = GPUBufferUsageFlags.Vertex, Stride = second, Size = second });
            }
            double ms = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            if (GPUSharedBuffers(device) != (parts.Length, 1, 4 * 1024 * 1024)) throw new InvalidOperationException("Unexpected chunk layout");
            sum = 0;
            for (int i = 0; i < parts.Length; i++)
                sum += (ulong)(i + 1) * GPUBufferElement(parts[i], i % 2 == 0 ? 48u : second);
            before = GC.GetAllocatedBytesForCurrentThread();
            begin = Stopwatch.GetTimestamp();
            for (int i = parts.Length - 1; i >= 0; i--) ReleaseGPUBuffer(device, parts[i]);
            double release = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            if (GPUSharedBuffers(device).Parts != 0) throw new InvalidOperationException("Leaked parts");
            if (trial < 0) continue;
            take[trial] = ms;
            give[trial] = release;
            allocated[trial] = bytes;
        }
        Array.Sort(take);
        Array.Sort(give);
        Array.Sort(allocated);
        Console.WriteLine($"{(mixed ? "mixed" : "uniform")},{count},{take[trials / 2]:F6},{give[trials / 2]:F6},{allocated[trials / 2]},{sum}");
    }
}
finally { DestroyGPUDevice(device); }
