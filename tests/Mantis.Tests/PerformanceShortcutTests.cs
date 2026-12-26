using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

/// <summary>Fast paths must give the results of the plain algorithms they replace.</summary>
public sealed class PerformanceShortcutTests
{
    private static Vector3 Point(Random random, float size) =>
        new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f) * size;

    [Fact]
    public void HullMeshesKeepFaceOrderAndTriangleFans()
    {
        var material = new PbrMaterial(Vector4.One, .2f, .6f);
        foreach (var hull in new[] { ConvexHull.Box(Vector3.One), ConvexHull.Cylinder(2, 1), ConvexHull.Ellipsoid(new(1, 2, 3)) })
        {
            var mesh = Geometry.Hull(hull, material);
            Assert.Equal(material, mesh.Material);
            int v = 0, i = 0;
            for (int f = 0; f < hull.FaceCount; f++)
            {
                var face = hull.Face(f, out var normal);
                uint first = (uint)v;
                foreach (int corner in face)
                {
                    var vertex = mesh.Vertices[v++];
                    Assert.Equal(hull.Points[corner], vertex.Position);
                    Assert.Equal(normal, vertex.Normal);
                }
                for (uint j = 1; j + 1 < face.Length; j++)
                {
                    Assert.Equal(first, mesh.Indices[i++]);
                    Assert.Equal(first + j, mesh.Indices[i++]);
                    Assert.Equal(first + j + 1, mesh.Indices[i++]);
                }
            }
            Assert.Equal(v, mesh.VertexCount);
            Assert.Equal(i, mesh.Indices.Length);
        }
    }

    [Fact]
    public void SightLinesMatchTheExactSlabTest()
    {
        var random = new Random(7);
        int hits = 0;
        for (int i = 0; i < 200_000; i++)
        {
            // Whole coordinates in half the cases, so segments often end exactly on a face.
            bool grid = (i & 1) == 0;
            Vector3 Pick(float size) => grid ? Vector3.Round(Point(random, size)) : Point(random, size);
            Vector3 from = Pick(12), to = Pick(12), min = Pick(12);
            var box = PhysicsBox.FromBounds(min, min + Vector3.Abs(Pick(8)));
            bool expected = Enter(from, to - from, box.Min, box.Max, out float at);
            bool hit = Perception.Raycast(from, to, [box], out int index, out float fraction);
            Assert.Equal((expected, expected ? 0 : -1, expected ? at : 1), (hit, index, fraction));
            if (hit) hits++;
        }
        Assert.True(hits > 1_000);

        static bool Enter(Vector3 from, Vector3 delta, Vector3 min, Vector3 max, out float low)
        {
            low = 0;
            if (Inside(from, min, max) || Inside(from + delta, min, max)) return false;
            float high = 1;
            for (int axis = 0; axis < 3; axis++)
            {
                float d = delta[axis], p = from[axis];
                if (d == 0)
                {
                    if (p <= min[axis] || p >= max[axis]) return false;
                    continue;
                }
                float a = (min[axis] - p) / d, b = (max[axis] - p) / d;
                low = MathF.Max(low, MathF.Min(a, b));
                high = MathF.Min(high, MathF.Max(a, b));
                if (low >= high) return false;
            }
            return true;
        }
        static bool Inside(Vector3 p, Vector3 min, Vector3 max) =>
            p.X > min.X && p.Y > min.Y && p.Z > min.Z && p.X < max.X && p.Y < max.Y && p.Z < max.Z;
    }

    [Fact]
    public void MovesIgnoreFarBoxesAndKeepExactContacts()
    {
        // Land exactly on a floor at the end of the tick, among thousands of boxes the sweep cannot reach.
        var solids = Enumerable.Range(0, 3000).Select(i => new PhysicsBox(new(50 + i, 0, 0), Vector3.One))
            .Append(new PhysicsBox(new(0, -1, 0), Vector3.One)).ToArray();
        Vector3 center = new(0, 2, 0), velocity = new(0, -60, 0);
        var contact = Physics3D.Move(ref center, ref velocity, Vector3.One, solids);
        Assert.True(contact.Grounded);
        Assert.Equal((new Vector3(0, 1, 0), Vector3.Zero), (center, velocity));
        // Touching without closing slides freely.
        velocity = new(6, 0, 0);
        contact = Physics3D.Move(ref center, ref velocity, Vector3.One, solids);
        Assert.False(contact.Hit);
        Assert.Equal(.1f, center.X, 5);
    }

    [Fact]
    public void VoxelRaysMatchWithFewAndManyResidentChunks()
    {
        var random = new Random(11);
        VoxelWorld few = new(1, 4096), many = new(1, 4096);
        for (int i = 0; i < 12; i++)
        {
            var cells = new byte[VoxelChunk.Volume];
            for (int k = 0; k < 60; k++) cells[random.Next(cells.Length)] = (byte)random.Next(1, 200);
            var chunk = new VoxelChunk(random.Next(-2, 2), random.Next(-1, 2), random.Next(-2, 2));
            few.Load(chunk, cells);
            many.Load(chunk, cells);
        }
        // Distant chunks make a short lookup cheaper than walking every resident chunk.
        for (int i = 0; i < 1500; i++) many.Load(new(100 + i, 50, 50), new byte[VoxelChunk.Volume]);
        int hits = 0;
        for (int i = 0; i < 4000; i++)
        {
            var origin = i % 3 == 0 ? Vector3.Round(Point(random, 60)) : Point(random, 60);
            var direction = i % 5 == 0 ? Vector3.UnitX * (i % 2 == 0 ? 1 : -1) : Point(random, 2);
            float distance = random.NextSingle() * 80;
            bool a = few.Raycast(origin, direction, distance, out var first), b = many.Raycast(origin, direction, distance, out var second);
            Assert.Equal((a, first), (b, second));
            if (a) hits++;
        }
        Assert.True(hits > 200);
        Assert.False(many.Raycast(new(1e30f, 0, 0), Vector3.UnitX, 5, out _));
    }

    [Fact]
    public void FrustumTestMatchesTheEightCorners()
    {
        var random = new Random(3);
        var view = Matrix4x4.CreateLookAt(new(4, 6, 20), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 80);
        int visible = 0;
        // Within rounding of a plane either answer is right.
        var slack = new Vector3(.05f);
        for (int i = 0; i < 50_000; i++)
        {
            Vector3 min = Point(random, 90), max = min + slack * 3 + Vector3.Abs(Point(random, 8));
            int outside = 63;
            for (int k = 0; k < 8; k++)
            {
                var p = Vector4.Transform(new Vector3((k & 1) == 0 ? min.X : max.X, (k & 2) == 0 ? min.Y : max.Y,
                    (k & 4) == 0 ? min.Z : max.Z), view);
                outside &= (p.X < -p.W ? 1 : 0) | (p.X > p.W ? 2 : 0) | (p.Y < -p.W ? 4 : 0) | (p.Y > p.W ? 8 : 0)
                    | (p.Z < 0 ? 16 : 0) | (p.Z > p.W ? 32 : 0);
            }
            bool seen = Geometry.Visible(min, max, view);
            if (outside == 0) Assert.True(seen || Geometry.Visible(min - slack, max + slack, view), $"{min} {max}");
            else Assert.False(seen && Geometry.Visible(min + slack, max - slack, view), $"{min} {max}");
            if (seen) visible++;
        }
        Assert.InRange(visible, 1000, 49_000);
    }

    [Fact]
    public void PartsSharingInstancesKeepTheirOwnBlocks()
    {
        Mesh Box(float size) => new([new(new(-size), Vector3.UnitY, Vector4.One, default), new(new(size), Vector3.UnitY, Vector4.One, default)], [0, 1, 0]);
        var instances = Enumerable.Range(0, 200).Select(i => new Instance(Matrix4x4.CreateTranslation(i, 0, 0), Vector4.One)).ToArray();
        var parts = new[] { 1f, 2, 5 }.Select(size => (size, Batch: new Batch(Box(size), instances))).ToArray();
        for (int pass = 0; pass < 2; pass++)
            foreach (var (size, batch) in parts)
            {
                var blocks = InstanceBlocks.Of(batch);
                Assert.Equal((4, new Vector3(-size)), (blocks.Count, blocks.Min(0)));
                Assert.Same(blocks, InstanceBlocks.Of(batch));
            }
    }

    [Fact]
    public void AnIdleLabelKeepsItsLayoutsBetweenUpdates()
    {
        var label = new Label("A label that is measured at one width and drawn at another");
        var theme = new UiTheme(new TextStyle(new Typeface(FontTests.Load("NotoSans-Regular.ttf")), 16));
        var screen = new UiScreen(theme, new Row(label, new Button("Go")));
        screen.Update(new UiInput(), 300, 200);
        var layout = label.Layout;
        screen.Update(new UiInput(), 300, 200);
        Assert.Same(layout, label.Layout);
        label.Text = "Changed";
        screen.Update(new UiInput(), 300, 200);
        Assert.Equal("Changed", label.Layout!.Text);
        label.Color = new(1, 0, 0, 1);
        screen.Update(new UiInput(), 300, 200);
        Assert.Equal(new Vector4(1, 0, 0, 1), label.Layout!.Style.Color);
    }

    [Fact]
    public void ManyTransparentBatchesSortStablyFromFarToNear()
    {
        var random = new Random(5);
        var mesh = Geometry.Cube;
        var batches = new List<Batch>();
        for (int i = 0; i < 900; i++)
            batches.Add(new(mesh, [new Instance(Matrix4x4.CreateTranslation(random.Next(40), 0, 0), Vector4.One)])
            {
                Passes = i % 7 == 0 ? RenderPass.Color : RenderPass.Transparent
            });
        var before = batches.ToArray();
        var expected = new Queue<Batch>(before.Where(b => b.Passes == RenderPass.Transparent)
            .OrderByDescending(b => Vector3.DistanceSquared(TransparentOrder.Position(b), Vector3.Zero)));
        Assert.True(TransparentOrder.Sort(batches, Vector3.Zero));
        for (int i = 0; i < before.Length; i++)
            Assert.Same((before[i].Passes == RenderPass.Color ? before[i] : expected.Dequeue()).Instances, batches[i].Instances);
        Assert.False(TransparentOrder.Sort(batches, Vector3.Zero));
    }
}
