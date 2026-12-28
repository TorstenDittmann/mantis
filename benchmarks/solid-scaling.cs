// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/solid-scaling.cs
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var helix = Curve.Helix(5, 9, 3);
var circle = Curve.Circle(3);
var outline = Outline.Circle(.3f, 32);
var plane = Solid.Plane(16, 16, 128).Mesh;
var ball = Solid.Sphere(1, 128, 64).Mesh;
Console.WriteLine("case,vertices,indices,median_us,thread_bytes,digest");
Measure("box", () => Solid.Box(Vector3.One), 500);
Measure("plane", () => Solid.Plane(16, 16, 128));
Measure("sphere", () => Solid.Sphere(1, 128, 64));
Measure("capsule", () => Solid.Capsule(.5f, 2, 64, 16));
Measure("torus", () => Solid.Torus(2, .25f, 128, 32));
Measure("tube", () => Solid.Tube(helix, .3f, .05f, 32));
Measure("twist", () => Solid.Sweep(outline, circle, u => 1 + u * .25f, 2));
Measure("faceted-plane", () => null, flat: plane);
Measure("faceted-ball", () => null, flat: ball);

static void Measure(string name, Func<Solid?> build, int loops = 8, Mesh? flat = null)
{
    double[] times = new double[11];
    long bytes = 0;
    Solid? solid = null;
    Mesh mesh = null!;
    for (int round = -2; round < times.Length; round++)
    {
        long before = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
        for (int i = 0; i < loops; i++)
        {
            solid = build();
            mesh = solid?.Mesh ?? Geometry.FlatShaded(flat!);
        }
        if (round < 0) continue;
        times[round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / loops;
        bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / loops;
    }
    Array.Sort(times);
    using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    digest.AppendData(MemoryMarshal.AsBytes(mesh.Vertices.AsSpan()));
    digest.AppendData(MemoryMarshal.AsBytes(mesh.Indices.AsSpan()));
    if (solid != null) digest.AppendData(MemoryMarshal.AsBytes(solid.Tangents.Span));
    Console.WriteLine($"{name},{mesh.VertexCount},{mesh.IndexCount},{times[5]:F2},{bytes},{Convert.ToHexString(digest.GetHashAndReset())}");
}
