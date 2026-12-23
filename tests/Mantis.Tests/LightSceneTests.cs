using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LightSceneTests
{
    private static readonly Vector3 Low = new(-50), High = new(50);

    private static Mesh Paint(Mesh shape, Vector3 color, Vector3 emissive = default) =>
        new(shape.Vertices, shape.Indices) { Material = new PbrMaterial(new(color, 1), 0, .8f, emissive) };

    private static Mesh Ball(int sides, Vector3 color)
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int y = 0; y <= sides; y++)
            for (int x = 0; x <= sides; x++)
            {
                var (s, c) = MathF.SinCos(MathF.Tau * x / sides);
                var (r, h) = MathF.SinCos(MathF.PI * y / sides);
                var n = new Vector3(r * c, h, r * s);
                vertices.Add(new(n, n, Vector4.One, default));
                uint i = (uint)(y * (sides + 1) + x), below = i + (uint)sides + 1;
                if (x < sides && y < sides) indices.AddRange([i, below, i + 1, i + 1, below, below + 1]);
            }
        return Paint(new([.. vertices], [.. indices]), color);
    }

    private static Batch Place(Mesh mesh, params Matrix4x4[] models) => new(mesh, [.. models.Select(m => new Instance(m, Vector4.One))]);

    private static LightScene.Entry[] Entries(params Batch[] batches) => [.. batches.Select(b => new LightScene.Entry(b))];

    private static bool Update(LightScene scene, params Batch[] batches) => scene.Update(Entries(batches), Atlas.White, Low, High);

    private readonly record struct Hit(float Distance, Vector3 Normal, bool Back, Vector3 Color, Vector3 Emissive);

    // Walks the packed arrays as the compute program does.
    private static Hit? Trace(LightScene scene, Vector3 origin, Vector3 direction)
    {
        Hit? best = null;
        float limit = float.MaxValue;
        if (scene.ObjectCount == 0) return null;
        Walk(scene.ObjectNodes, 0, origin, direction, o =>
        {
            var place = scene.Objects[o];
            Vector3 from = new(Row(place.X, origin, 1), Row(place.Y, origin, 1), Row(place.Z, origin, 1));
            Vector3 along = new(Row(place.X, direction, 0), Row(place.Y, direction, 0), Row(place.Z, direction, 0));
            Walk(scene.MeshNodes, place.Root, from, along, t =>
            {
                var triangle = scene.Triangles[t];
                var p = Vector3.Cross(along, triangle.E2);
                float det = Vector3.Dot(triangle.E1, p);
                if (det == 0) return;
                var s = from - triangle.A;
                var q = Vector3.Cross(s, triangle.E1);
                float u = Vector3.Dot(s, p) / det, v = Vector3.Dot(along, q) / det, distance = Vector3.Dot(triangle.E2, q) / det;
                if (u < 0 || v < 0 || u + v > 1 || distance <= 1e-5f || distance >= limit) return;
                limit = distance;
                var n = Vector3.Cross(triangle.E1, triangle.E2);
                bool back = Vector3.Dot(n, along) > 0;
                var normal = Vector3.Normalize(new Vector3(place.X.X, place.X.Y, place.X.Z) * n.X
                    + new Vector3(place.Y.X, place.Y.Y, place.Y.Z) * n.Y + new Vector3(place.Z.X, place.Z.Y, place.Z.Z) * n.Z);
                best = new(distance, back ? -normal : normal, back, Color(triangle.Base) * place.Tint, Light(triangle.Emissive));
            });
        });
        return best;

        static float Row(Vector4 row, Vector3 v, float w) => Vector4.Dot(row, new(v, w));

        void Walk(ReadOnlySpan<BoxTree.Node> nodes, int root, Vector3 from, Vector3 along, Action<int> visit)
        {
            var stack = new Stack<int>([root]);
            while (stack.TryPop(out int i))
            {
                var node = nodes[i];
                Vector3 a = (node.Min - from) / along, b = (node.Max - from) / along, near = Vector3.Min(a, b), far = Vector3.Max(a, b);
                float enter = MathF.Max(0, MathF.Max(near.X, MathF.Max(near.Y, near.Z)));
                if (enter > MathF.Min(far.X, MathF.Min(far.Y, far.Z)) * 1.00001f || enter > limit) continue;
                if (node.Count == 0)
                {
                    stack.Push(node.First);
                    stack.Push(node.First + 1);
                }
                else for (int k = 0; k < node.Count; k++) visit(node.First + k);
            }
        }
    }

    private static Vector3 Color(uint c)
    {
        var v = new Vector3((c & 2047) / 2047f, (c >> 11 & 2047) / 2047f, (c >> 22) / 1023f);
        return v * v;
    }

    private static Vector3 Light(uint c) => new Vector3(c & 511, c >> 9 & 511, c >> 18 & 511) * MathF.ScaleB(1, (int)(c >> 27) - 24);

    private static Vector3 Direction(Random random)
    {
        while (true)
        {
            var d = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 2 - Vector3.One;
            if (d.LengthSquared() is > .01f and < 1) return Vector3.Normalize(d);
        }
    }

    [Fact]
    public void RaysHitTheSameSurfacesAsTheBaker()
    {
        var random = new Random(4);
        Mesh ball = Ball(12, new(.2f, .6f, .1f)), box = Paint(Geometry.Cube, new(.7f, .1f, .3f), new(3, .5f, 0));
        Matrix4x4[] Scatter(int count) => [.. Enumerable.Range(0, count).Select(_ =>
            // Some of them are mirrored.
            Matrix4x4.CreateScale(.3f + random.NextSingle(), .3f + random.NextSingle(), (random.Next(2) * 2 - 1) * (.3f + random.NextSingle()))
            * Matrix4x4.CreateFromYawPitchRoll(random.NextSingle() * 6, random.NextSingle() * 6, 0)
            * Matrix4x4.CreateTranslation(Direction(random) * 6))];
        Batch[] batches = [Place(ball, Scatter(20)), Place(box, Scatter(30))];
        var scene = new LightScene();
        Assert.True(Update(scene, batches));
        Assert.Equal(50, scene.ObjectCount);
        var tracer = new LightTracer(new LightBake("same").Add(batches), default);
        int hits = 0, strays = 0;
        for (int i = 0; i < 4000; i++)
        {
            Vector3 origin = Direction(random) * 9 * random.NextSingle(), direction = Direction(random);
            bool found = tracer.Trace(origin, direction, float.MaxValue, false, out var expected);
            var hit = Trace(scene, origin, direction);
            // The two round differently, so a ray along an edge may slip past in one of them.
            if (found != hit.HasValue || found && MathF.Abs(hit!.Value.Distance - expected.T) > 1e-3f)
            {
                strays++;
                continue;
            }
            if (!found) continue;
            hits++;
            var (albedo, emissive, normal) = tracer.Shade(expected);
            Assert.Equal(expected.Back, hit!.Value.Back);
            Assert.True(Vector3.Dot(normal, hit.Value.Normal) > .999f, $"{normal} and {hit.Value.Normal}");
            if (expected.Back) continue;
            Assert.True(Vector3.Distance(albedo, hit.Value.Color) < .003f, $"{albedo} and {hit.Value.Color}");
            Assert.True(Vector3.Distance(emissive, hit.Value.Emissive) < .02f, $"{emissive} and {hit.Value.Emissive}");
        }
        Assert.True(hits > 500 && strays <= 4, $"{hits} hits and {strays} strays");
    }

    [Fact]
    public void AMovedObjectKeepsItsMesh()
    {
        var scene = new LightScene();
        var wall = Place(Paint(Geometry.Cube, Vector3.One), Matrix4x4.CreateScale(1, 4, 4) * Matrix4x4.CreateTranslation(5, 0, 0));
        var door = new DynamicInstances([new(Matrix4x4.CreateTranslation(2, 0, 0), Vector4.One)]);
        var batch = door.Bind(Ball(8, Vector3.One));
        Assert.True(Update(scene, wall, batch));
        var (triangles, nodes, layout) = (scene.TriangleCount, scene.MeshNodeCount, scene.Layout);
        Assert.Equal(1, Trace(scene, Vector3.Zero, Vector3.UnitX)!.Value.Distance, 2);
        Assert.False(Update(scene, wall, batch));

        door[0] = new(Matrix4x4.CreateTranslation(3, 0, 0), Vector4.One);
        Assert.True(Update(scene, wall, batch));
        Assert.Equal(2, Trace(scene, Vector3.Zero, Vector3.UnitX)!.Value.Distance, 2);
        Assert.Equal((triangles, nodes, layout), (scene.TriangleCount, scene.MeshNodeCount, scene.Layout));

        Assert.True(Update(scene, wall));
        Assert.Equal(4.5f, Trace(scene, Vector3.Zero, Vector3.UnitX)!.Value.Distance, 2);
        Assert.True(Update(scene));
        Assert.Null(Trace(scene, Vector3.Zero, Vector3.UnitX));
        Assert.Equal(4, scene.Revision);
    }

    [Fact]
    public void AWallThatBreaksIsSuddenAndACrateThatRollsIsNot()
    {
        var scene = new LightScene();
        var wall = Place(Paint(Geometry.Cube, Vector3.One), Matrix4x4.CreateScale(1, 4, 4) * Matrix4x4.CreateTranslation(5, 0, 0));
        var pebble = Place(Paint(Geometry.Cube, Vector3.One), Matrix4x4.CreateScale(.1f));
        var crate = new DynamicInstances([new(Matrix4x4.CreateTranslation(2, 0, 0), Vector4.One)]);
        var batch = crate.Bind(Paint(Geometry.Cube, Vector3.One));
        Step(LightChange.Sudden, wall, batch);
        Step(LightChange.None, wall, batch);
        // Another order is no change.
        Step(LightChange.None, batch, wall);
        crate[0] = new(Matrix4x4.CreateTranslation(2.1f, 0, 0), Vector4.One);
        Step(LightChange.Gradual, batch, wall);
        Assert.InRange(scene.Changed.Min.X, 1.49f, 1.5f);
        Assert.InRange(scene.Changed.Max.X, 2.6f, 2.61f);
        Step(LightChange.Gradual, batch, wall, pebble);
        Step(LightChange.Sudden, batch, pebble);
        Assert.InRange(scene.Changed.Min.X, 4.49f, 4.5f);
        crate[0] = new(Matrix4x4.CreateTranslation(-7, 0, 0), Vector4.One);
        Step(LightChange.Sudden, batch, pebble);
        // Painted.
        crate[0] = new(Matrix4x4.CreateTranslation(-7, 0, 0), new(1, 0, 0, 1));
        Step(LightChange.Sudden, batch, pebble);
        Step(LightChange.Sudden);
        Step(LightChange.None);

        void Step(LightChange expected, params Batch[] batches)
        {
            Update(scene, batches);
            Assert.Equal(expected, scene.Change);
        }
    }

    [Fact]
    public void MovingObjectsAllocateNothing()
    {
        var scene = new LightScene();
        var crates = new DynamicInstances([.. Enumerable.Range(0, 200).Select(i => new Instance(Matrix4x4.CreateTranslation(i % 20, i / 20, 0), Vector4.One))]);
        var entries = Entries(crates.Bind(Paint(Geometry.Cube, Vector3.One)));
        scene.Update(entries, Atlas.White, Low, High);
        Step(1);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 2; i < 20; i++) Step(i);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

        void Step(int i)
        {
            crates[7] = new(Matrix4x4.CreateTranslation(i, 0, 3), Vector4.One);
            Assert.True(scene.Update(entries, Atlas.White, Low, High));
            Assert.False(scene.Update(entries, Atlas.White, Low, High));
        }
    }

    [Fact]
    public void MeshesThatLeftGiveTheirMemoryBack()
    {
        var scene = new LightScene();
        var stays = Place(Ball(10, new(.5f)), Matrix4x4.CreateTranslation(0, 0, 4));
        for (int i = 0; i < 30; i++) Update(scene, Place(Ball(24, Vector3.One), Matrix4x4.CreateTranslation(4, 0, 0)), stays);
        Assert.True(scene.Layout > 1);
        Assert.True(scene.TriangleCount < 3 * 24 * 24 * 2 + 4096, $"{scene.TriangleCount} triangles");
        Assert.Equal(3, Trace(scene, Vector3.Zero, Vector3.UnitX)!.Value.Distance, 1);
        Assert.Equal(3, Trace(scene, Vector3.Zero, Vector3.UnitZ)!.Value.Distance, 1);
    }

    [Fact]
    public void OnlyWhatBlocksLightNearTheBoxTakesPart()
    {
        var mesh = Paint(Geometry.Cube, Vector3.One);
        var scene = new LightScene();
        Update(scene, Place(mesh, Matrix4x4.Identity, Matrix4x4.CreateTranslation(60, 0, 0), Matrix4x4.CreateScale(0), Matrix4x4.CreateTranslation(float.NaN, 0, 0)),
            Place(mesh, Matrix4x4.Identity) with { Passes = RenderPass.Color }, Place(mesh, Matrix4x4.Identity) with { Passes = RenderPass.Transparent });
        Assert.Equal(1, scene.ObjectCount);
        var crowd = new Batch(mesh, [.. Enumerable.Repeat(new Instance(Matrix4x4.Identity, Vector4.One), LightScene.ObjectLimit + 1)]);
        Assert.Contains("objects", Assert.Throws<ArgumentException>(() => Update(scene, crowd)).Message);
        Assert.Contains("triangles", Assert.Throws<ArgumentException>(() => Update(scene, Place(Ball(400, Vector3.One), Matrix4x4.Identity))).Message);
        // It still works after an error.
        Assert.True(Update(scene, Place(mesh, Matrix4x4.CreateTranslation(3, 0, 0))));
        Assert.Equal(2.5f, Trace(scene, Vector3.Zero, Vector3.UnitX)!.Value.Distance, 3);
    }

    [Fact]
    public void TrianglesCarryTheirAverageColor()
    {
        // Left half red, right half black, then a cutout that keeps only a corner.
        var image = new Atlas(2, 1, [255, 0, 0, 255, 0, 0, 0, 255]);
        Vertex At(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(x, y));
        Vertex[] square = [At(0, 0), At(1, 0), At(1, 1), At(0, 1)];
        Mesh Sheet(SurfaceMaps maps) => new(square, [0, 1, 2, 0, 2, 3])
        {
            Material = new PbrMaterial(Vector4.One, 0, 1), Maps = maps, Uv1 = new Vector2[4]
        };
        var scene = new LightScene();
        Update(scene, Place(Sheet(new() { BaseColor = new(image) }), Matrix4x4.Identity));
        var colors = scene.Triangles.AsSpan(0, 2).ToArray().Select(t => Color(t.Base).X).Order().ToArray();
        Assert.InRange(colors[0], .2f, .3f);
        Assert.InRange(colors[1], .7f, .8f);
        Assert.InRange(colors.Sum(), .97f, 1.03f);

        var hole = new Atlas(2, 1, [255, 255, 255, 255, 0, 0, 0, 0]);
        Update(scene, Place(Sheet(new() { BaseColor = new(hole), Alpha = AlphaMode.Mask, Cutoff = .5f }), Matrix4x4.CreateTranslation(1, 0, 0)));
        Assert.Single(MemoryMarshal.ToEnumerable<LightScene.Triangle>(scene.Triangles.AsMemory(2, scene.TriangleCount - 2)));
        Assert.Equal(1, Color(scene.Triangles[2].Base).X, 2);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, .5f, .001f)]
    [InlineData(.9999f, 300, 4000)]
    [InlineData(65408, 1, 0)]
    [InlineData(1e-6f, 0, 0)]
    public void PackedLightStaysWithinOnePartIn256OfItsBrightestChannel(float r, float g, float b)
    {
        var light = new Vector3(r, g, b);
        var difference = Vector3.Abs(Light(LightScene.PackLight(light)) - light);
        Assert.True(MathF.Max(difference.X, MathF.Max(difference.Y, difference.Z)) <= MathF.Max(r, MathF.Max(g, b)) / 256 + 1e-7f, $"{difference}");
    }
}
