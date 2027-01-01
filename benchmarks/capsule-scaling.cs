// dotnet run -c Release benchmarks/capsule-scaling.cs -- [check]
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Core;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool check = args.Contains("check");
Console.WriteLine(check ? "case,count,sha256" : "case,count,median_us,max_us,allocated_bytes,checksum");
var random = new Random(3921);
var shifts = Enumerable.Range(0, 256).Select(_ => new Vector3(random.NextSingle() * 1.8f - .9f, 0, random.NextSingle() * 1.8f - .9f)).ToArray();
foreach (string name in new[] { "air", "floor", "corner", "stairs", "terrain", "pillars" })
{
    var world = new RigidWorld();
    void Box(Vector3 center, Vector3 size) => world.Add(RigidMotion.Static, [RigidShape.Box(size)], center);
    if (name == "terrain") world.AddTerrain(new((x, z) => .1f * MathF.Sin(x * 2) * MathF.Cos(z), .5f));
    else if (name != "air") Box(new(0, -1, 0), new(64, 1, 64));
    if (name == "corner")
    {
        Box(new(2, 2, 0), new(1, 2, 32));
        Box(new(0, 2, 2), new(32, 2, 1));
    }
    if (name == "stairs")
        for (int i = 0; i < 32; i++) Box(new(1 + .6f * i, .09f * (i + 1), 0), new(.3f, .09f * (i + 1), 3));
    if (name == "pillars")
        for (int x = 0; x < 32; x++)
            for (int z = -16; z < 16; z++)
                world.Add(RigidMotion.Static, [RigidShape.Cylinder(1, .4f)], new(2 * x + 1.5f, 1, 2 * z + .45f));
    var actor = new CharacterCapsule(world, new(0, .05f, 0));
    var start = actor.Save();
    using var buffer = new MemoryStream();
    using var writer = new BinaryWriter(buffer);
    float Move(int i)
    {
        var step = actor.Move(new(name == "corner" ? new(3, 3) : new(4, 0), Jump: name == "floor" && i % 90 == 55));
        if (check)
        {
            writer.Write(actor.Save());
            writer.Write(actor.Digest());
            writer.Write((int)step.Event);
            writer.Write(step.Contact.ImpactSpeed);
        }
        return actor.Feet.X + actor.Feet.Y;
    }
    if (check)
    {
        for (int i = 0; i < 240; i++) Move(i);
        Hash(name, 240, buffer);
    }
    else Measure(name, 240, 240, Move, () => actor.Restore(start));
}

foreach (string name in new[] { "sphere", "capsule", "hull" })
{
    var w = new RigidWorld();
    w.Add(RigidMotion.Static, [RigidShape.Convex(ConvexHull.Ellipsoid(new(1.2f, 1, .8f)))], default);
    var shape = name switch
    {
        "sphere" => RigidShape.Sphere(.3f),
        "capsule" => RigidShape.Capsule(.5f, .3f),
        _ => RigidShape.Box(new(.35f, .4f, .3f))
    };
    using var buffer = new MemoryStream();
    using var writer = new BinaryWriter(buffer);
    float Cast(int i)
    {
        var at = shifts[i % shifts.Length];
        bool found = w.CastShape(shape, at + Vector3.UnitY * 3, at - Vector3.UnitY * 3, out var hit);
        if (check)
        {
            writer.Write(found);
            Hit(writer, hit);
        }
        return found ? hit.Fraction : -1;
    }
    if (check)
    {
        for (int i = 0; i < shifts.Length; i++) Cast(i);
        Hash(name, shifts.Length, buffer);
    }
    else Measure(name, shifts.Length, 256, Cast);
}

if (!check)
{
    var actor = new CharacterCapsule(new(), new(1, 2, 3));
    actor.Launch(new(.4f, 2, -4));
    var data = actor.Save();
    Measure("save", data.Length, 4096, _ => actor.Save()[23]);
    Measure("restore", data.Length, 4096, _ => { actor.Restore(data); return actor.Feet.Y; });
    Measure("digest", data.Length, 4096, _ => actor.Digest() & 65535);
}

static void Hit(BinaryWriter w, RigidRayHit h)
{
    w.Write(h.Body);
    w.Write(h.Shape);
    w.Write(h.Fraction);
    Write(w, h.Point);
    Write(w, h.Normal);
}

static void Write(BinaryWriter w, Vector3 p)
{
    w.Write(p.X);
    w.Write(p.Y);
    w.Write(p.Z);
}

static void Hash(string name, int count, MemoryStream data) =>
    Console.WriteLine($"{name},{count},{Convert.ToHexString(SHA256.HashData(data.ToArray()))}");

static void Measure(string name, int count, int iterations, Func<int, float> run, Action? reset = null)
{
    var us = new double[11];
    var bytes = new long[11];
    double sum = 0;
    var warmup = Stopwatch.StartNew();
    for (int b = -3; b < us.Length;)
    {
        reset?.Invoke();
        sum = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        long t = Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; i++) sum += run(i);
        long end = Stopwatch.GetTimestamp();
        if (b >= 0)
        {
            bytes[b] = (GC.GetAllocatedBytesForCurrentThread() - before) / iterations;
            us[b] = Stopwatch.GetElapsedTime(t, end).TotalMicroseconds / iterations;
        }
        if (b != -3 || warmup.ElapsedMilliseconds >= 200) b++;
    }
    Array.Sort(us);
    Array.Sort(bytes);
    Console.WriteLine($"{name},{count},{us[5]:F6},{us[^1]:F6},{bytes[5]},{sum:R}");
}
