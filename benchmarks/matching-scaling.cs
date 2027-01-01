// dotnet run -c Release benchmarks/matching-scaling.cs
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("case,bones,median_ms,allocated_bytes,changes,snapshot_sha256");
foreach (int count in new[] { 4, 64, 128 })
{
    Bone[] bones = [.. Enumerable.Range(0, count).Select(i =>
        new Bone($"b{i}", i == 0 ? -1 : (i - 1) / 2, Vector3.UnitY, Quaternion.Identity, Vector3.One))];
    var rest = new SkinnedModel(bones);
    MotionClip Clip(string name, float speed)
    {
        float[] keys = [0, .25f, .75f, 1];
        var clip = new MotionClip(name, [
            new(0, TrackPath.Translation, Interpolation.Linear, keys, [.. keys.Select(t => t * speed * Vector4.UnitZ)]),
            new(2, TrackPath.Translation, Interpolation.Linear, keys,
                [Vector4.UnitY, new(0, 1, .2f * speed, 0), new(0, 1, -.2f * speed, 0), Vector4.UnitY])
        ]);
        return RootMotion.Extract(rest, clip, "b0");
    }
    var rig = new SkinnedModel(bones, [Clip("idle", 0), Clip("walk", 1), Clip("run", 3)]);
    var features = new MotionFeatures("b1", "b2", "b3") { PathPosition = 6 };
    MotionDatabase Build() => new(rig, features, new("idle", true), new("walk", true), new("run"));
    var database = Build();
    var player = new MotionMatcher(database, "idle");
    var path = new MotionTarget[features.Horizons.Length];
    const int ticks = 1200;
    void Play(IncrementalHash? audit = null)
    {
        player.Reset();
        for (int i = 0; i < ticks; i++)
        {
            int speed = (i / 120 % 3) switch { 0 => 1, 1 => 3, _ => 0 };
            for (int j = 0; j < path.Length; j++)
                path[j] = new(Vector2.UnitY * (speed * features.Horizons[j]), 0);
            player.Update(1f / 60, path);
            if (audit != null && i % 10 == 0) audit.AppendData(player.Capture());
        }
    }
    using var audit = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    Play(audit);
    if (player.Changes < 5) throw new Exception("Too few transitions");
    byte[] state = player.Capture();
    audit.AppendData(state);
    string hash = Convert.ToHexString(audit.GetHashAndReset());
    foreach (bool build in new[] { true, false })
    {
        var ms = new double[11];
        var bytes = new long[11];
        for (int b = -4; b < ms.Length; b++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            if (build) database = Build();
            else Play();
            long end = Stopwatch.GetTimestamp();
            long delta = GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (b < 0) continue;
            ms[b] = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
            bytes[b] = delta;
        }
        if (!player.Capture().AsSpan().SequenceEqual(state)) throw new Exception("State changed");
        Array.Sort(ms);
        Array.Sort(bytes);
        string name = build ? "build" : "1200-ticks";
        Console.WriteLine($"{name},{count},{ms[5]:F6},{bytes[5]},{player.Changes},{hash}");
        GC.KeepAlive(database);
    }
}
