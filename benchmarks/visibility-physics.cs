// CPU visibility and rigid body searches. Run the same file against both builds.
// Usage: dotnet run -c Release benchmarks/visibility-physics.cs
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;

Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}");
Console.WriteLine($"{"Operation",-36} {"µs/call",12} {"bytes/call",12} {"result",12}");

// LOD groups and individual objects can also test just one box at a time.
{
    var view = Matrix4x4.CreateOrthographic(60, 80, .01f, 100);
    var boxes = new Vector3[1024];
    var random = new Random(4);
    for (int i = 0; i < boxes.Length; i++) boxes[i] = new(random.Next(-70, 70), random.Next(-70, 70), random.Next(-100, 0));
    Measure("Single box", boxes.Length, () =>
    {
        int visible = 0;
        foreach (var min in boxes)
            if (Geometry.Visible(min, min + Vector3.One, view)) visible++;
        return visible;
    });
}

foreach (int side in new[] { 128, 1024 })
{
    // A square of placements, stored in 8 × 8 patches. Move the camera and light independently.
    var instances = new Instance[side * side];
    for (int i = 0; i < instances.Length; i++)
    {
        int x = i / 64 % (side / 8) * 8 + i % 8, y = i / 64 / (side / 8) * 8 + i / 8 % 8;
        instances[i] = new(Matrix4x4.CreateTranslation(x, y, -5), Vector4.One);
    }
    var batch = new Batch(Geometry.Cube, instances);
    var blocks = InstanceBlocks.Of(batch);
    var runs = new (int First, int Count)[(blocks.Count + 1) / 2];
    var views = Enumerable.Range(0, 64).Select(i =>
    {
        float x = side / 2 + i * .5f, y = side / 2 - i * .25f;
        return Matrix4x4.CreateOrthographicOffCenter(x - 12, x + 12, y - 12, y + 12, 1, 10);
    }).ToArray();
    Measure($"Cull blocks, {instances.Length} instances", 64, () =>
    {
        int sum = 0;
        foreach (var view in views)
        {
            int count = blocks.Visible(view, instances.Length, runs);
            foreach (var run in runs.AsSpan(0, count)) sum = unchecked(31 * sum + run.First + run.Count);
        }
        return sum;
    });
    var wide = Matrix4x4.CreateOrthographicOffCenter(-2, side + 2, -2, side + 2, 1, 10);
    Measure($"All visible, {instances.Length} instances", 1, () => blocks.Visible(wide, instances.Length, runs));

    var geometry = new StaticGeometry([batch], clusterSize: 16);
    var scene = new Scene();
    Measure($"Camera + sun, {geometry.ClusterCount} clusters", 64, () =>
    {
        int sum = 0;
        for (int i = 0; i < views.Length; i++)
        {
            scene.ViewProjection = views[i];
            scene.Lighting = new(views[^(i + 1)], default, default, default, default);
            scene.Batches.Clear();
            geometry.AppendVisible(scene);
            foreach (var draw in scene.Batches) sum = unchecked(31 * sum + (int)draw.Passes + (int)draw.Instances[0].Model.M41);
        }
        return sum;
    });
}

foreach (int side in new[] { 16, 128 })
{
    var world = new RigidWorld();
    var shape = RigidShape.Sphere(.3f);
    Vector3 Position(int i) => new(i % side * 2, 0, i / side * 2);
    for (int i = 0; i < side * side; i++) world.Add(RigidMotion.Kinematic, [shape], Position(i));
    Measure($"Move one + ray, {world.Count} bodies", 120, () =>
    {
        int sum = 0;
        for (int i = 0; i < 120; i++)
        {
            int id = i * 73 % world.Count;
            var p = Position(id) + new Vector3(0, i < 60 ? 2 : -2, 0);
            world.SetPose(id, p, Quaternion.Identity);
            if (!world.CastRay(p + Vector3.UnitY, p - Vector3.UnitY, out var hit) || hit.Body != id)
                throw new InvalidOperationException("Missed the moved body.");
            sum += hit.Body;
            world.SetPose(id, Position(id), Quaternion.Identity);
        }
        return sum;
    });
    Measure($"Move all + ray, {world.Count} bodies", 2, () =>
    {
        int sum = 0;
        for (int step = 1; step >= 0; step--)
        {
            var delta = new Vector3(0, step, 0);
            for (int i = 0; i < world.Count; i++) world.SetPose(i, Position(i) + delta, Quaternion.Identity);
            if (world.CastRay(new(2, 3, 2), new(2, -1, 2), out var hit)) sum += hit.Body;
        }
        return sum;
    });
}

// Sweep a sphere obliquely through a field of boxes and a triangulated floor of the same size.
foreach (int side in new[] { 16, 128 })
{
    var boxes = new RigidWorld();
    var floor = new RigidWorld();
    var obstacle = RigidShape.Box(new(.4f));
    var points = new Vector3[(side + 1) * (side + 1)];
    var triangles = new List<int>();
    for (int z = 0; z <= side; z++)
    for (int x = 0; x <= side; x++)
    {
        int a = z * (side + 1) + x, b = a + side + 1;
        points[a] = new(x, 0, z);
        if (x == side || z == side) continue;
        triangles.AddRange([a, b, a + 1, a + 1, b, b + 1]);
        boxes.Add(RigidMotion.Static, [obstacle], new(x + .5f, 0, z + .5f));
    }
    floor.Add(RigidMotion.Static, [RigidShape.Triangles(new(points, [.. triangles]))], default);
    var ball = RigidShape.Sphere(.25f);
    var hits = new List<RigidRayHit>();
    int Cast(RigidWorld world)
    {
        int sum = 0;
        for (int i = 0; i < 4; i++)
        {
            if (world.CastShapeAll(ball, new(i, 5, 0), new(side, -5, side - i), hits) == 0)
                throw new InvalidOperationException("Missed the surface.");
            foreach (var hit in hits) sum = unchecked(31 * sum + hit.Body + BitConverter.SingleToInt32Bits(hit.Fraction));
        }
        return sum;
    }
    Measure($"Sweep, {boxes.Count} boxes", 4, () => Cast(boxes));
    Measure($"Sweep, {triangles.Count / 3} triangles", 4, () => Cast(floor));
}

// Restore puts parts back in body order. Check the digest after the timed step.
{
    var world = new RigidWorld();
    var random = new SeededRandom(7);
    var shape = RigidShape.Sphere(.4f);
    for (int i = 0; i < 32768; i++)
        world.Add(RigidMotion.Static, [shape], new(random.Range(-500, 500), 0, random.Range(-500, 500)));
    world.Add(RigidMotion.Dynamic, [shape], new(0, 5, 0));
    var save = world.Save();
    Measure("First step after restore", 1, () => { world.Step(); return world.Stats.Pairs; }, () => world.Restore(save));
    Console.WriteLine($"State after step {world.Digest()}");
}

static void Measure(string name, int calls, Func<int> batch, Action? prepare = null)
{
    var times = new double[5];
    var bytes = new double[5];
    prepare?.Invoke();
    int expected = batch();
    for (int trial = -1; trial < times.Length; trial++)
    {
        prepare?.Invoke();
        long before = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
        int count = 0;
        TimeSpan elapsed;
        do
        {
            if (batch() != expected) throw new InvalidOperationException($"{name} changed its result.");
            count += calls;
            elapsed = Stopwatch.GetElapsedTime(start);
        } while (prepare == null && elapsed.TotalMilliseconds < 100);
        if (trial < 0) continue;
        times[trial] = elapsed.TotalMicroseconds / count;
        bytes[trial] = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)count;
    }
    Array.Sort(times);
    Array.Sort(bytes);
    Console.WriteLine($"{name,-36} {times[2],12:F3} {bytes[2],12:F0} {expected,12}");
}
