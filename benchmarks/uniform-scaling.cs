// CPU time to record a small material block, with and without a larger block in the same slot.
// dotnet run -c Release benchmarks/uniform-scaling.cs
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
    Console.WriteLine("prior_bytes,changed,ns_per_push");
    foreach (int prior in new[] { 80, 4096 })
    foreach (bool changed in new[] { false, true })
    {
        byte[] material = new byte[80], lighting = new byte[prior];
        Array.Fill(lighting, (byte)37);
        const int count = 50000;
        double[] samples = new double[31];
        for (int trial = -120; trial < samples.Length; trial++)
        {
            nint commands = AcquireGPUCommandBuffer(device);
            if (commands == 0) throw new InvalidOperationException("No encoder");
            PushGPUFragmentUniformData(commands, 1, lighting, (uint)lighting.Length);
            long begin = Stopwatch.GetTimestamp();
            for (int i = 0; i < count; i++)
            {
                material[0] = changed ? (byte)i : (byte)0;
                PushGPUFragmentUniformData(commands, 1, material, (uint)material.Length);
            }
            double ns = Stopwatch.GetElapsedTime(begin).TotalNanoseconds / count;
            CancelGPUCommandBuffer(commands);
            if (trial >= 0) samples[trial] = ns;
        }
        Array.Sort(samples);
        Console.WriteLine($"{prior},{changed},{samples[samples.Length / 2]:F3}");
    }
}
finally { DestroyGPUDevice(device); }
