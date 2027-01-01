// dotnet run -c Release benchmarks/rigid-scaling.cs -- [check]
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
var random = new Random(27182);
Vector3 Next() => new(random.NextSingle(), random.NextSingle(), random.NextSingle());
Vector3[] sizes = [.. Enumerable.Range(0, 128).Select(_ => .1f * Vector3.One + 5 * Next())];
Vector3[] tetra = [default, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ];
Vector3[] shell = [.. Enumerable.Range(0, 48).Select(_ => Vector3.Normalize(Next() - new Vector3(.5f)))];
Vector3[] dense = [.. ConvexHull.Box(Vector3.One).Points, .. Enumerable.Range(0, 2040).Select(_ => Next() - new Vector3(.5f))];
Shape("box", 8, 2048, r => ConvexHull.Box(r));
Shape("cylinder", 48, 256, r => ConvexHull.Cylinder(r.Y, r.X));
Shape("ellipsoid", 62, 128, ConvexHull.Ellipsoid);
Shape("tetra", tetra.Length, 1024, _ => ConvexHull.FromPoints(tetra));
Shape("shell", shell.Length, 32, _ => ConvexHull.FromPoints(shell));
Shape("interior", dense.Length, 8, _ => ConvexHull.FromPoints(dense));

var world = new RigidWorld();
RigidShape[] shapes = [RigidShape.Box(new(.7f)), RigidShape.Convex(ConvexHull.Ellipsoid(new(.8f, 1, .6f))),
    RigidShape.Cylinder(.85f, .6f), RigidShape.Sphere(.78f), RigidShape.Capsule(.5f, .45f)];
for (int z = 0; z < 64; z++)
    for (int x = 0; x < 64; x++)
        world.Add(x % 7 == 0 ? RigidMotion.Kinematic : RigidMotion.Static, [shapes[(x + z) % shapes.Length]],
            new(2 * x, 0, 2 * z), Quaternion.CreateFromAxisAngle(Vector3.UnitY, x * .2f), layer: z % 32);
var hits = new List<RigidRayHit>();
foreach (string name in new[] { "vertical", "across", "diagonal", "all", "any" })
{
    var rays = new (Vector3 From, Vector3 To)[256];
    for (int i = 0; i < rays.Length; i++)
    {
        var p = Next() * 127;
        rays[i] = name switch
        {
            "vertical" => (new(p.X, 6, p.Z), new(p.X, -6, p.Z)),
            "across" => (new(-2, .25f, p.Z), new(130, .25f, p.Z)),
            _ => (new(-2, .25f, p.X), new(130, -.25f, p.Z))
        };
    }
    using var data = new MemoryStream();
    using var writer = new BinaryWriter(data);
    float Query(int i)
    {
        var (a, b) = rays[i % rays.Length];
        if (name == "any") return world.TestRay(a, b) ? 1 : 0;
        if (name == "all")
        {
            int count = world.CastRayAll(a, b, hits);
            if (check) foreach (var h in hits) Hit(writer, h);
            return count;
        }
        bool found = world.CastRay(a, b, out var hit);
        if (check) Hit(writer, hit);
        return found ? hit.Fraction : -1;
    }
    if (check)
    {
        for (int i = 0; i < rays.Length; i++) writer.Write(Query(i));
        Hash(name, rays.Length, data);
    }
    else Measure(name, world.Count, 1024, Query);
}

var pile = new RigidWorld();
pile.Add(RigidMotion.Static, [RigidShape.Box(new(30, 1, 30))], new(0, -1, 0));
for (int y = 0; y < 6; y++)
    for (int x = 0; x < 16; x++)
        pile.Add(RigidMotion.Dynamic, [shapes[x % shapes.Length]], new(x * 2 - 15, 1 + 2.02f * y, 0));
var start = pile.Save();
if (check)
{
    using var data = new MemoryStream();
    for (int i = 0; i < 240; i++)
    {
        pile.Step();
        data.Write(pile.Save());
    }
    Hash("pile", 240, data);
}
else Measure("pile", pile.Count, 60, _ => { pile.Step(); return pile.Stats.Points; }, () => pile.Restore(start));

void Shape(string name, int count, int iterations, Func<Vector3, ConvexHull> build)
{
    if (!check)
    {
        Measure(name, count, iterations, i => build(sizes[i % sizes.Length]).Volume);
        return;
    }
    using var data = new MemoryStream();
    using var writer = new BinaryWriter(data);
    foreach (var size in sizes)
    {
        var hull = build(size);
        writer.Write(hull.Volume);
        writer.Write(hull.EdgeCount);
        writer.Write(hull.Points.Length);
        foreach (var p in hull.Points) Write(writer, p);
        writer.Write(hull.FaceCount);
        for (int f = 0; f < hull.FaceCount; f++)
        {
            var indices = hull.Face(f, out var normal);
            Write(writer, normal);
            writer.Write(indices.Length);
            foreach (int index in indices) writer.Write(index);
        }
    }
    Hash(name, count, data);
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
