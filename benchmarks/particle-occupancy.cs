// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/particle-occupancy.cs [-- --desktop artifacts/particles]
// Time only the first and second Batch reads after one spawn. The GPU trial starts from a fresh pool.
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Native;
using Mantis.Rendering;

if (args is not ([] or ["--desktop", _]))
    throw new ArgumentException("Expected no arguments or --desktop <capture-directory>.");
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
using var host = args.Length == 0 ? null : new NativeHost(320, 180, true, "Particle occupancy", "standard");
if (host != null) Directory.CreateDirectory(args[1]);
Console.WriteLine(host?.Driver ?? "CPU only");
Console.WriteLine("percent,alive,case,bounds_us,slots_visited,changed_bytes" +
    (host == null ? "" : ",draw_calls,instance_copies,instance_bytes,frame_buffer_bytes,frame_staging_bytes"));
const int capacity = 65536;
const float step = .0167f;
int stride = Unsafe.SizeOf<Instance>();
foreach (int percent in new[] { 1, 10, 100 })
{
    int count = (int)Math.Round(capacity * percent / 100.0);
    // At full occupancy the new particle wraps to slot zero. Elsewhere it extends the written prefix.
    var effect = new ParticleEffect
    {
        Capacity = capacity, Bursts = [new(0, count == capacity ? count : count - 1)], Rate = 60, Lifetime = 1,
        Shape = ParticleShape.Box, ShapeSize = new(1, .25f, .1f), Size = .05f
    };
    var emitter = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
    double[] dirty = new double[31], cached = new double[31];
    for (int i = -5; i < dirty.Length; i++)
    {
        emitter.Position = Vector3.Zero;
        emitter.Advance(0);
        _ = emitter.Batch;
        Spawn(emitter);
        long start = Stopwatch.GetTimestamp();
        _ = emitter.Batch;
        long middle = Stopwatch.GetTimestamp();
        int slots = emitter.BoundsSlotsVisited;
        _ = emitter.Batch;
        long end = Stopwatch.GetTimestamp();
        if (slots < 1 || slots > count || emitter.BoundsSlotsVisited != 0) throw new Exception("Wrong bounds scan size.");
        if (i < 0) continue;
        dirty[i] = (middle - start) * 1e6 / Stopwatch.Frequency;
        cached[i] = (end - middle) * 1e6 / Stopwatch.Frequency;
    }
    Array.Sort(dirty);
    Array.Sort(cached);

    var fresh = new ParticleEmitter(effect, 1, Vector3.Zero, 0);
    fresh.Advance(0);
    var batch = fresh.Batch;
    ulong revision = batch.InstanceRevision;
    var initial = batch.Instances.ToArray();
    var eye = new Vector3(0, 0, 4);
    var scene = new Scene
    {
        ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(.9f, 320f / 180, .1f, 40),
        Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default)
    };
    scene.Batches.Add(batch);
    host?.Draw(scene);
    Spawn(fresh);
    batch = fresh.Batch;
    if (batch.InstanceRevision != revision + 1 || fresh.Alive(step) != count ||
        !batch.Instances.AsSpan().SequenceEqual(emitter.Batch.Instances))
        throw new Exception("Particle state differs after rewind.");
    int changed = 0;
    for (int i = 0; i < capacity; i++)
        if (batch.Instances[i] != initial[i]) changed += stride;
    if (changed != stride) throw new Exception("Expected exactly one changed slot.");
    scene.Lighting = new Lighting(Matrix4x4.Identity, new(eye, step), new(0, 1, 0, 1), default, default);
    scene.Batches[0] = batch;
    Report("spawn", dirty[dirty.Length / 2], changed);
    scene.Batches[0] = fresh.Batch;
    if (scene.Batches[0].InstanceRevision != revision + 1) throw new Exception("Re-reading the batch changed a slot.");
    Report("unchanged", cached[cached.Length / 2], 0);
    if (host == null) continue;

    // Read back separately so the capture cannot contribute to the transfer counters above.
    string path = Path.Combine(args[1], $"particles-{percent}");
    host.Draw(scene, path + "-sparse.png");
    scene.Batches[0] = batch with { Instances = batch.Instances.ToArray() };
    host.Draw(scene, path + "-full.png");
    if (host.InstanceUploadBytes != capacity * stride ||
        !File.ReadAllBytes(path + "-sparse.png").AsSpan().SequenceEqual(File.ReadAllBytes(path + "-full.png")))
        throw new Exception("Sparse particle render differs from a full upload.");

    void Report(string name, double us, int bytes)
    {
        Console.Write($"{percent},{count},{name},{us:F3},{fresh.BoundsSlotsVisited},{bytes}");
        if (host != null)
        {
            host.Draw(scene);
            Console.Write($",{host.DrawCalls},{host.InstanceUploadCopies},{host.InstanceUploadBytes}," +
                $"{host.Transfers.BufferBytes},{host.Transfers.StagingBytes}");
            if (host.DrawCalls == 0 || host.InstanceUploadBytes != bytes || host.InstanceUploadCopies != bytes / stride ||
                host.Transfers.BufferBytes < bytes || host.Transfers.StagingBytes < bytes)
                throw new Exception("Unexpected particle transfer.");
        }
        Console.WriteLine();
    }
}

static void Spawn(ParticleEmitter emitter)
{
    // Separate the new spark from the initial cloud so a missed upload is visible.
    emitter.Position = new(0, 2, 0);
    emitter.Advance(step);
}
