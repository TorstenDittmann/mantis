using System.Numerics;
using Mantis.Rendering;
using Xunit;
using Xunit.Abstractions;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public class MeshOcclusionTests(ITestOutputHelper output)
{
    private const float Aspect = 16f / 9;
    private static readonly Lighting Sun = new(
        Matrix4x4.CreateScale(.005f) * Matrix4x4.CreateTranslation(0, 0, .5f), default, default, default, default);

    private static Matrix4x4 Camera(Vector3 eye, Vector3 direction, float near = .05f) =>
        new CameraPose(eye, eye + direction, MathF.PI / 3).ViewProjection(Aspect, near);

    private static Scene View(Vector3 eye, Vector3 direction) =>
        new() { ViewProjection = Camera(eye, direction), Lighting = Sun };

    // A street prop with 256 triangles: a capped 64-sided cylinder.
    private static readonly Mesh Prop = Cylinder(64);

    private static Mesh Cylinder(int sides)
    {
        List<Vertex> vertices = [new(new(0, -.5f, 0), -Vector3.UnitY, Vector4.One, default),
            new(new(0, .5f, 0), Vector3.UnitY, Vector4.One, default)];
        List<uint> indices = [];
        for (int i = 0; i < sides; i++)
        {
            float angle = MathF.Tau * i / sides;
            var rim = new Vector3(MathF.Cos(angle) * .5f, 0, MathF.Sin(angle) * .5f);
            vertices.Add(new(rim - new Vector3(0, .5f, 0), Vector3.Normalize(rim), Vector4.One, default));
            vertices.Add(new(rim + new Vector3(0, .5f, 0), Vector3.Normalize(rim), Vector4.One, default));
        }
        for (int i = 0; i < sides; i++)
        {
            uint a = (uint)(2 + 2 * i), b = (uint)(2 + 2 * ((i + 1) % sides));
            indices.AddRange([a, b, a + 1, b, b + 1, a + 1, 0, b, a, 1, a + 1, b + 1]);
        }
        return new([.. vertices], [.. indices]);
    }

    private static Instance Place(Vector3 center, Vector3 size) =>
        new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), Vector4.One);

    private static bool Blocked(Vector3 from, Vector3 to, IEnumerable<(Vector3 Min, Vector3 Max)> boxes)
    {
        var direction = to - from;
        foreach (var (min, max) in boxes)
        {
            float near = 0, far = 1;
            bool miss = false;
            for (int axis = 0; axis < 3 && !miss; axis++)
            {
                if (MathF.Abs(direction[axis]) < 1e-12f)
                {
                    miss = from[axis] <= min[axis] || from[axis] >= max[axis];
                    continue;
                }
                float t0 = (min[axis] - from[axis]) / direction[axis], t1 = (max[axis] - from[axis]) / direction[axis];
                if (t0 > t1) (t0, t1) = (t1, t0);
                near = MathF.Max(near, t0);
                far = MathF.Min(far, t1);
                miss = near >= far;
            }
            if (!miss && far < 1) return true;
        }
        return false;
    }

    [Fact]
    public void DenseDistrictSavesDrawsAndTrianglesWithoutHidingAnySampledSightline()
    {
        // An 8 × 8 district of 8 m buildings on a 12 m grid. Four props stand in each street beside every building.
        var buildings = new List<(Vector3 Min, Vector3 Max)>();
        var occluders = new MeshOccluders();
        var groups = new List<LodGroup>();
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 8; j++)
            {
                Vector3 center = new(i * 12, 0, j * 12), half = new(4, 0, 4);
                var size = new Vector3(8, 6 + (i * 7 + j * 3) % 5 * 2, 8);
                var min = center - half;
                var max = center + half + new Vector3(0, size.Y, 0);
                buildings.Add((min, max));
                occluders.AddMesh(Geometry.Cube, Place((min + max) * .5f, size).Model);
                groups.Add(new LodGroup(new Batch(Geometry.Cube, [Place((min + max) * .5f, size)])));
                foreach (var offset in new Vector3[] { new(0, 0, -5), new(0, 0, 5), new(-5, 0, 0), new(5, 0, 0) })
                    groups.Add(new LodGroup(new Batch(Prop, [Place(center + offset + new Vector3(0, .6f, 0), new(.6f, 1.2f, .6f))])));
            }
        Assert.Equal(64 * 6, occluders.PolygonCount);

        (Vector3 Eye, Vector3 Direction)[] views = [
            (new(6, 1.7f, -8), Vector3.Normalize(new Vector3(.4f, 0, 1))),
            (new(42, 1.7f, 42), Vector3.UnitX),
            (new(42, 1.7f, 42), Vector3.Normalize(new Vector3(1, 0, 1))),
            (new(-8, 1.7f, 90), Vector3.Normalize(new Vector3(1, -.05f, -1))),
            (new(78, 1.7f, 30), -Vector3.UnitZ),
            (new(42, 30, -20), Vector3.Normalize(new Vector3(0, -.6f, 1)))];
        int drawsBefore = 0, drawsAfter = 0;
        long trianglesBefore = 0, trianglesAfter = 0;
        foreach (var (eye, direction) in views)
        {
            var reference = View(eye, direction);
            var scene = View(eye, direction);
            int before = 0, after = 0, hidden = 0;
            foreach (var group in groups)
            {
                group.AppendVisible(reference, eye);
                var decision = group.AppendVisible(scene, eye, occluders);
                if (!decision.Occluded) continue;
                hidden++;
                // Every sampled point in view on every face of the rejected bounds must be blocked by a building.
                for (int s = 0; s < 9; s++)
                    for (int t = 0; t < 9; t++)
                        for (int axis = 0; axis < 3; axis++)
                            foreach (float side in new[] { 0f, 1 })
                            {
                                Vector3 f = default;
                                f[axis] = side;
                                f[(axis + 1) % 3] = s / 8f;
                                f[(axis + 2) % 3] = t / 8f;
                                var point = group.Min + (group.Max - group.Min) * f;
                                var clip = Vector4.Transform(point, scene.ViewProjection);
                                if (MathF.Abs(clip.X) > clip.W || MathF.Abs(clip.Y) > clip.W || clip.Z < 0 || clip.Z > clip.W)
                                    continue; // Outside the view.
                                Assert.True(Blocked(eye, point, buildings), $"Rejected a visible point {point} from {eye}.");
                            }
            }
            static bool Casts(Batch b) => (b.Passes & RenderPass.Shadow) != 0;
            static bool Draws(Batch b) => (b.Passes & RenderPass.Color) != 0;
            Assert.Equal(reference.Batches.Where(Casts).Select(b => (b.Mesh, b.Instances)),
                scene.Batches.Where(Casts).Select(b => (b.Mesh, b.Instances)));
            before = reference.Batches.Count(Draws);
            after = scene.Batches.Count(Draws);
            Assert.Equal(before, after + hidden);
            drawsBefore += before;
            drawsAfter += after;
            trianglesBefore += reference.Batches.Where(Draws).Sum(b => b.Mesh.Indices.Length / 3L * b.Instances.Length);
            trianglesAfter += scene.Batches.Where(Draws).Sum(b => b.Mesh.Indices.Length / 3L * b.Instances.Length);
            output.WriteLine($"{eye} {direction}: draws {before} -> {after}, filled {occluders.Stats.Pixels} px");
        }
        output.WriteLine($"Total draws {drawsBefore} -> {drawsAfter}, triangles {trianglesBefore} -> {trianglesAfter}");
        Assert.Equal((1096, 234, 224_700L, 29_160L), (drawsBefore, drawsAfter, trianglesBefore, trianglesAfter));

        // CPU cost of rasterizing the district and testing every group, alternating two cameras.
        var timer = System.Diagnostics.Stopwatch.StartNew();
        for (int frame = 0; frame < 40; frame++)
        {
            var (eye, direction) = views[frame % 2];
            var scene = View(eye, direction);
            foreach (var group in groups) group.AppendVisible(scene, eye, occluders);
        }
        output.WriteLine($"{timer.Elapsed.TotalMilliseconds / 40:F2} ms per frame for {groups.Count} groups");
    }

    private static (MeshOccluders Occluders, Vector3 Min, Vector3 Max) Doorway(float gap)
    {
        // A wall along z = 0 from x = -6 to 6, in one piece or with an opening of the given width at x = 0.
        var occluders = new MeshOccluders();
        if (gap == 0) occluders.AddBox(new Vector3(-6, 0, -.1f), new Vector3(6, 3, .1f));
        else
        {
            occluders.AddBox(new Vector3(-6, 0, -.1f), new Vector3(-gap / 2, 3, .1f));
            occluders.AddBox(new Vector3(gap / 2, 0, -.1f), new Vector3(6, 3, .1f));
        }
        return (occluders, new(-.2f, .5f, 3), new(.2f, 1.5f, 3.4f));
    }

    [Fact]
    public void DoorwaysAndSubpixelSlitsKeepTheObjectBehindVisible()
    {
        Vector3 eye = new(0, 1, -6);
        var scene = View(eye, Vector3.UnitZ);
        var (open, min, max) = Doorway(1);
        Assert.False(open.Occludes(scene, eye, min, max));
        // From the side the same object is behind solid wall.
        Vector3 side = new(-3.5f, 1, -6);
        var turned = View(side, Vector3.Normalize((min + max) * .5f - side));
        Assert.True(open.Occludes(turned, side, min, max));

        // A gap much narrower than one depth pixel still keeps the draw, at any lateral offset.
        for (float shift = -.05f; shift <= .05f; shift += .01f)
        {
            var slit = new MeshOccluders();
            slit.AddBox(new Vector3(-6, 0, -.1f), new Vector3(shift - .001f, 3, .1f));
            slit.AddBox(new Vector3(shift + .001f, 0, -.1f), new Vector3(6, 3, .1f));
            Assert.False(slit.Occludes(scene, eye, min, max));
        }
        var (closed, _, _) = Doorway(0);
        Assert.True(closed.Occludes(scene, eye, min, max));
        // The object in front of the wall, or straddling it, is never hidden by it.
        Assert.False(closed.Occludes(scene, eye, new(-.2f, .5f, -1), new(.2f, 1.5f, -.5f)));
        Assert.False(closed.Occludes(scene, eye, new(-.2f, .5f, -.5f), new(.2f, 1.5f, .5f)));
    }

    [Fact]
    public void FastTurnsAndTeleportsNeverReuseDepthFromAnotherCamera()
    {
        var (occluders, min, max) = Doorway(0);
        Vector3 behind = new(0, 1, -6), front = new(0, 1, 8);
        var scene = View(behind, Vector3.UnitZ);
        Assert.True(occluders.Occludes(scene, behind, min, max));
        // Teleport through the wall in the same scene object. The next query sees the new camera.
        scene.ViewProjection = Camera(front, -Vector3.UnitZ);
        Assert.False(occluders.Occludes(scene, front, min, max));
        // A 180-degree turn on one frame and back again.
        scene.ViewProjection = Camera(behind, -Vector3.UnitZ);
        Assert.False(occluders.Occludes(scene, behind, new(-.2f, .5f, -9), new(.2f, 1.5f, -8)));
        scene.ViewProjection = Camera(behind, Vector3.UnitZ);
        Assert.True(occluders.Occludes(scene, behind, min, max));
        // Adding an occluder after a query invalidates the depth for the same camera.
        scene.ViewProjection = Camera(behind, -Vector3.UnitZ);
        Assert.False(occluders.Occludes(scene, behind, new(-.2f, .5f, -12), new(.2f, 1.5f, -11)));
        occluders.AddBox(new Vector3(-3, 0, -9.1f), new Vector3(3, 3, -8.9f));
        Assert.True(occluders.Occludes(scene, behind, new(-.2f, .5f, -12), new(.2f, 1.5f, -11)));
        occluders.Clear();
        Assert.False(occluders.Occludes(scene, behind, min, max));
    }

    [Fact]
    public void NearPlaneCrossingsAndCameraInsideOccludersFailOpenOrClipCorrectly()
    {
        var (occluders, min, max) = Doorway(0);
        // The wall crosses the near plane at a grazing angle. The renderer clips a hole into it
        // straight ahead, where an object stays visible, while the rest of the wall still hides.
        Vector3 eye = new(-5.9f, 1, -.12f);
        var scene = View(eye, Vector3.Normalize(new Vector3(1, 0, .5f)));
        Vector3 ahead = new(-3, 1, 1.5f), aside = new(5, 1, 1), r = new(.2f);
        Assert.True(Geometry.Visible(ahead - r, ahead + r, scene.ViewProjection));
        Assert.True(Geometry.Visible(aside - r, aside + r, scene.ViewProjection));
        Assert.False(occluders.Occludes(scene, eye, ahead - r, ahead + r));
        Assert.True(occluders.Occludes(scene, eye, aside - r, aside + r));
        // An object that crosses the near plane is always drawn.
        Assert.False(occluders.Occludes(scene, eye, eye - new Vector3(.5f), eye + new Vector3(.5f)));
        // Inside an occluder every face is behind the eye or seen from within: nothing is proven.
        Vector3 inside = new(3, 1, 0);
        var trapped = View(inside, Vector3.UnitZ);
        Assert.False(occluders.Occludes(trapped, inside, new(2.8f, .5f, 3), new(3.2f, 1.5f, 3.4f)));
        // Parallel projections use the same depth test.
        var ortho = new Scene { ViewProjection = Matrix4x4.CreateLookAt(new(0, 1, -6), new(0, 1, 0), Vector3.UnitY) *
            Matrix4x4.CreateOrthographic(8, 4.5f, .05f, 100) };
        Assert.True(occluders.Occludes(ortho, default, min, max));
        Assert.False(occluders.Occludes(ortho, default, new(6.5f, .5f, 3), new(7, 1.5f, 3.4f)));
    }

    [Fact]
    public void MeshTrianglePairsMergeIntoQuadsSoDiagonalsLeaveNoHoles()
    {
        // A single wall quad split along its diagonal, with split vertices like a flat-shaded export.
        Vertex V(float x, float y) => new(new(x, y, 0), -Vector3.UnitZ, Vector4.One, default);
        var wall = new Mesh([V(-1, -1), V(1, -1), V(1, 1), V(1, 1), V(-1, 1), V(-1, -1)], [0, 2, 1, 3, 5, 4]);
        var occluders = new MeshOccluders();
        occluders.AddMesh(wall, Matrix4x4.CreateScale(6, 3, 1) * Matrix4x4.CreateTranslation(0, 1.5f, 0));
        Assert.Equal(1, occluders.PolygonCount);
        Vector3 eye = new(0, 1, -6);
        // The object sits directly behind the diagonal.
        var scene = View(eye, Vector3.UnitZ);
        Assert.True(occluders.Occludes(scene, eye, new(-.2f, .8f, 3), new(.2f, 1.2f, 3.4f)));
        // Its back face hides nothing, like a single-sided wall the renderer culls.
        Vector3 back = new(0, 1, 6);
        Assert.False(occluders.Occludes(View(back, -Vector3.UnitZ), back, new(-.2f, .8f, -3.4f), new(.2f, 1.2f, -3)));
        var mirrored = new MeshOccluders();
        mirrored.AddMesh(wall, Matrix4x4.CreateScale(-6, 3, 1) * Matrix4x4.CreateTranslation(0, 1.5f, 0));
        Assert.True(mirrored.Occludes(scene, eye, new(-.2f, .8f, 3), new(.2f, 1.2f, 3.4f)));

        var cube = new MeshOccluders();
        cube.AddMesh(Geometry.Cube, Matrix4x4.CreateScale(4) * Matrix4x4.CreateTranslation(0, 2, 0));
        Assert.Equal(6, cube.PolygonCount);
        // Side triangles pair into 64 quads. Each cap fan pairs neighbouring triangles into 32 more.
        var fan = new MeshOccluders();
        fan.AddMesh(Prop, Matrix4x4.Identity);
        Assert.Equal(128, fan.PolygonCount);
        Assert.Throws<ArgumentException>(() => cube.AddBox(Vector3.One, Vector3.Zero));
        Assert.Throws<ArgumentException>(() => cube.AddMesh(Geometry.Cube, Matrix4x4.CreatePerspective(1, 1, 1, 2)));
    }

    [Fact]
    public void OccludedGroupsKeepTheirShadowAndStaticClustersReportRejections()
    {
        var (occluders, min, max) = Doorway(0);
        var center = (min + max) * .5f;
        Instance[] instances = [Place(center, max - min)];
        var group = new LodGroup(new Batch(Prop, instances));
        Vector3 eye = new(0, 1, -6);
        var scene = View(eye, Vector3.UnitZ);
        Assert.True(scene.VisibleToLight(min, max));
        var decision = group.AppendVisible(scene, eye, occluders);
        Assert.Equal(new VisibilityDecision(RenderPass.Shadow, false, true), decision);
        Assert.Equal(new Batch(Prop, instances) { Passes = RenderPass.Shadow }, Assert.Single(scene.Batches));

        var statics = new StaticGeometry([new Batch(Prop, instances), new Batch(Prop, [Place(new(0, 1, -3), Vector3.One)])]);
        scene.Batches.Clear();
        Assert.Equal(1, statics.AppendVisible(scene, eye, occluders));
        Assert.Equal([RenderPass.Shadow, RenderPass.Both], scene.Batches.Select(b => b.Passes));
        Assert.Equal((3, 2), (occluders.Stats.Tests, occluders.Stats.Occluded));

        // Walls and meshes combine: either one may prove the camera draw hidden.
        var world = new Mantis.Core.VoxelWorld();
        using var walls = new VoxelGeometry(world, _ => Vector4.One);
        var both = new Occluders(walls, occluders);
        scene.Batches.Clear();
        Assert.True(group.AppendVisible(scene, eye, both).Occluded);
    }

    [Fact]
    public void SteadyQueriesAllocateNothingAndRasterizeOncePerCamera()
    {
        var (occluders, min, max) = Doorway(1);
        Vector3 eye = new(-3.5f, 1, -6);
        var scene = View(eye, Vector3.Normalize((min + max) * .5f - eye));
        var other = Camera(eye, Vector3.UnitZ);
        var first = scene.ViewProjection;
        Assert.True(occluders.Occludes(scene, eye, min, max));
        void Frames()
        {
            for (int i = 0; i < 50; i++)
            {
                scene.ViewProjection = (i & 1) == 0 ? first : other;
                occluders.Occludes(scene, eye, min, max);
                occluders.Occludes(scene, eye, min, max);
            }
        }
        // Warm both camera paths first, so tiered compilation is not counted.
        Frames();
        long start = GC.GetAllocatedBytesForCurrentThread();
        Frames();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
        Assert.Equal(2, occluders.Stats.Tests);
    }
}
