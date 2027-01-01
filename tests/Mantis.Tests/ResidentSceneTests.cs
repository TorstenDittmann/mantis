using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ResidentSceneTests
{
    private static Batch Cell(float x, int count = 1) => new(Geometry.Cube,
        Enumerable.Repeat(new Instance(Matrix4x4.CreateTranslation(x, 0, .5f), Vector4.One), count).ToArray());

    [Fact]
    public void RegistrationsKeepIdsWindingDataAndPassesSeparate()
    {
        var world = new ResidentScene();
        world.Add(Cell(0) with { Data = [Vector4.One] });
        world.Add(Cell(.5f) with { Data = [Vector4.UnitZ] });
        world.Add(Cell(0) with { Id = "oak" });
        world.Add(Cell(1) with { Id = "ash" });
        world.Add(Cell(2) with { Passes = RenderPass.Color });
        world.Add(Cell(3) with { ShadowCascades = 2 });
        world.Add(new(Geometry.Cube, [new(Matrix4x4.CreateScale(-1), Vector4.One)]));
        world.Add(Cell(4));
        world.Add(Cell(5) with { Layers = 3 });
        var scene = new Scene();
        world.AppendTo(scene);
        Assert.Equal(8, scene.Batches.Count);
        Assert.Single(scene.Batches, b => b.Layers == 3);
        Assert.Equal(new[] { Vector4.One, Vector4.UnitZ }, scene.Batches[0].Data);
        Assert.Equal("oak", scene.Batches[1].Id);
        Assert.Equal("ash", scene.Batches[2].Id);
        Assert.Equal(-1, InstanceBlocks.Of(scene.Batches[5]).Orientation);
        Assert.Equal(64, Marshal.SizeOf<ResidentBlock>());
        Assert.Equal(80, Marshal.SizeOf<Instance>());
    }

    [Fact]
    public void LevelsOfTheSameObjectsShareTheirInstances()
    {
        var world = new ResidentScene();
        Mesh fine = new(Geometry.Cube.Vertices.ToArray(), Geometry.Cube.Indices), coarse = new(Geometry.Cube.Vertices.ToArray(), Geometry.Cube.Indices);
        int[] Put(float x)
        {
            var cell = Cell(x, 3);
            return [world.Add(cell with { Mesh = fine }), world.Add(cell with { Mesh = coarse })];
        }
        Batch[] Draw()
        {
            var scene = new Scene();
            world.AppendTo(scene);
            Assert.Equal([fine, coarse], scene.Batches.Select(static b => b.Mesh));
            return [.. scene.Batches];
        }
        static float[] X(Batch batch) => [.. batch.Instances.Select(static i => i.Model.M41)];
        Put(1);
        var second = Put(2);
        var drawn = Draw();
        Assert.Same(drawn[0].Instances, drawn[1].Instances);
        Assert.Equal([1, 1, 1, 2, 2, 2], X(drawn[0]));
        Put(3);
        Assert.True(world.Remove(second[0]) && world.Remove(second[1]));
        drawn = Draw();
        Assert.Same(drawn[0].Instances, drawn[1].Instances);
        Assert.Equal([1, 1, 1, 3, 3, 3], X(drawn[0]));
        // As many objects as the other level, but not the same.
        var apart = Put(4);
        world.Replace(apart[1], Cell(5, 3) with { Mesh = coarse });
        drawn = Draw();
        Assert.Equal([1, 1, 1, 3, 3, 3, 4, 4, 4], X(drawn[0]));
        Assert.Equal([1, 1, 1, 3, 3, 3, 5, 5, 5], X(drawn[1]));
    }

    [Fact]
    public void APackedPageLetsGoOfTheArraysItWasFilledFrom()
    {
        var world = new ResidentScene();
        var sources = new List<WeakReference>();
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        int Put(float x)
        {
            var cell = Cell(x, 100);
            sources.Add(new(cell.Instances));
            return world.Add(cell);
        }
        Batch[] Draw()
        {
            var scene = new Scene();
            world.AppendTo(scene);
            // The boxes of a measured batch last for two pictures.
            for (int i = 0; i < 3; i++) InstanceBlocks.EndPicture();
            return [.. scene.Batches];
        }
        static float[] X(Batch batch) => [.. batch.Instances.Select(static i => i.Model.M41).Distinct()];
        int[] cells = [Put(0), Put(1), Put(2)];
        var before = Draw();
        GC.Collect();
        Assert.All(sources, static source => Assert.False(source.IsAlive));
        // Later packs read what is left from the page before, with the same boxes.
        Assert.True(world.Remove(cells[1]));
        cells[1] = Put(4);
        var after = Draw();
        Assert.Equal([0, 2, 4], X(after[0]));
        Assert.Equal(300, after[0].Instances.Length);
        Assert.Equal([0, 1, 2], X(before[0]));
        var blocks = after[0].Resident!.Blocks;
        Assert.Equal([-.5f, -.5f, 1.5f, 1.5f, 3.5f, 3.5f], blocks[..6].ToArray().Select(static b => b.Min.X));
    }

    [Fact]
    public void LevelsAreNotSharedWhenTheirArrayWasWrittenBetweenThem()
    {
        var world = new ResidentScene();
        var cell = Cell(1, 3);
        world.Add(cell);
        world.AppendTo(new Scene());
        cell.Instances[1] = Cell(7).Instances[0];
        world.Add(cell with { Id = "far" });
        world.Add(Cell(2));
        var scene = new Scene();
        world.AppendTo(scene);
        Assert.Equal([1, 1, 1, 2], scene.Batches[0].Instances.Select(static i => i.Model.M41));
        Assert.Equal([1, 7, 1], scene.Batches[1].Instances.Select(static i => i.Model.M41));
    }

    [Fact]
    public void EditsKeepUnaffectedPageBuffersAndInvalidEditsAreAtomic()
    {
        var world = new ResidentScene();
        int a = world.Add(Cell(0, ResidentScene.PageCapacity));
        int b = world.Add(Cell(.5f));
        var scene = new Scene();
        world.AppendTo(scene);
        var original = scene.Batches.ToArray();
        Assert.Equal(2, original.Length);
        Assert.Throws<ArgumentException>(() => world.Replace(a, Cell(2) with { Data = [] }));
        Assert.Throws<ArgumentException>(() => world.Replace(a, Cell(2) with { FirstPerson = true }));
        scene.Batches.Clear();
        world.AppendTo(scene);
        Assert.Equal(original, scene.Batches);
        world.Replace(b, Cell(5));
        scene.Batches.Clear();
        world.AppendTo(scene);
        Assert.Same(original[0].Instances, scene.Batches[0].Instances);
        Assert.NotSame(original[1].Instances, scene.Batches[1].Instances);
        Assert.Equal(5f, scene.Batches[1].Instances[0].Model.M41);
        Assert.True(world.Remove(a));
        Assert.False(world.Remove(a));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Replace(a, Cell(2)));
        Assert.Equal(1, world.Count);
    }

    [Fact]
    public void FoliageLevelsSharePackedPlantsButKeepTheirOwnVisibilityAndEdits()
    {
        var world = new ResidentScene();
        var coarse = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices[..18]);
        var origin = new BatchBounds(Vector3.Zero, Vector3.Zero);
        int last = 0;
        foreach (var cell in new[] { Cell(0), Cell(.25f, 2) })
        {
            var fine = cell with { Passes = RenderPass.Color };
            float[] reaches = [.. Enumerable.Repeat(30f, cell.Instances.Length)];
            last = world.Add(fine, [new(origin, 0, 10)], reaches, blend: true);
            world.Add(fine with { Mesh = coarse }, [new(origin, 10)], reaches, blend: true);
        }
        var scene = new Scene { Lighting = new Lighting() };
        world.AppendTo(scene);
        var near = scene.Batches[0].Resident!;
        var far = scene.Batches[1].Resident!;
        Assert.Same(near.Instances, far.Instances);
        Assert.NotNull(near.Reaches);
        Assert.Same(near.Reaches, far.Reaches);
        Assert.NotSame(near.Blocks, far.Blocks);
        Assert.Same(near.Spans, far.Spans);
        Assert.Null(near.Spans!.Values);
        Assert.True(far.MayShow(Matrix4x4.Identity, new(12, 0, 0), default));
        Assert.NotNull(near.Spans.Values);
        var runs = new (int First, int Count)[near.MaxRuns];
        Assert.Equal(1, near.Visible(Matrix4x4.Identity, default, false, runs));
        Assert.Equal((0, 3), runs[0]);
        Assert.Equal(0, far.Visible(Matrix4x4.Identity, default, false, runs));
        Assert.Equal(1, far.Visible(Matrix4x4.Identity, new(12, 0, 0), false, runs));

        Assert.True(world.Remove(last));
        scene.Batches.Clear();
        world.AppendTo(scene);
        Assert.Single(scene.Batches[0].Instances);
        Assert.Same(far, scene.Batches[1].Resident);
        Assert.Equal(3, far.Instances.Length);
        Assert.NotSame(near.Reaches, scene.Batches[0].Resident!.Reaches);
        Assert.NotSame(near.Spans, scene.Batches[0].Resident!.Spans);
    }

    [Fact]
    public void SharedPlantsKeepExplicitBlockBoundsAndDifferentDetailBoxes()
    {
        var world = new ResidentScene();
        var inside = new BatchBounds(Vector3.Zero, Vector3.One);
        var outside = new BatchBounds(new(5), new(6));
        var first = Cell(0, 1089) with { Passes = RenderPass.Color, Bounds = inside };
        var last = Cell(.5f, 67) with { Passes = RenderPass.Color, Bounds = inside };
        float[] start = [.. Enumerable.Repeat(10f, first.Instances.Length)];
        float[] end = [.. Enumerable.Repeat(20f, last.Instances.Length)];
        world.Add(first, [new(inside)], start, blend: false);
        world.Add(last, [new(inside)], end, blend: false);
        world.Add(first with { Id = "other", Bounds = outside }, [new(inside)], start, blend: false);
        world.Add(last with { Id = "other", Bounds = outside }, [new(outside)], end, blend: false);
        var scene = new Scene { Lighting = new Lighting() };
        world.AppendTo(scene);
        var a = scene.Batches[0].Resident!;
        var b = scene.Batches[1].Resident!;
        Assert.Same(a.Instances, b.Instances);
        Assert.Equal(first.Instances.Concat(last.Instances), a.Instances);
        Assert.Same(a.Reaches, b.Reaches);
        Assert.NotSame(a.Spans, b.Spans);
        Assert.All(a.Blocks, block => Assert.Equal(inside, new BatchBounds(block.Min, block.Max)));
        Assert.All(b.Blocks, block => Assert.Equal(outside, new BatchBounds(block.Min, block.Max)));
        Assert.True(a.MayShow(Matrix4x4.Identity, default, default));
        Assert.False(b.MayShow(Matrix4x4.Identity, default, default));
        Assert.Null(b.Spans!.Values);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SharingPlantsRequiresEveryInstanceAndReachArrayToMatch(bool changeInstances)
    {
        var world = new ResidentScene();
        var first = Cell(0) with { Passes = RenderPass.Color };
        var last = Cell(.25f) with { Passes = RenderPass.Color };
        float[] start = [10], end = [20];
        world.Add(first, [], start, blend: false);
        world.Add(last, [], end, blend: false);
        world.Add(first with { Id = "other" }, [], start, blend: false);
        if (changeInstances) last = last with { Instances = [.. last.Instances] };
        else end = [.. end];
        world.Add(last with { Id = "other" }, [], end, blend: false);
        var scene = new Scene { Lighting = new Lighting() };
        world.AppendTo(scene);
        Assert.NotSame(scene.Batches[0].Instances, scene.Batches[1].Instances);
        Assert.NotSame(scene.Batches[0].Resident!.Reaches, scene.Batches[1].Resident!.Reaches);
    }

    [Fact]
    public void SmallCellsSpillToAnotherPageAtTheBlockLimit()
    {
        var world = new ResidentScene();
        var source = Cell(0);
        for (int i = 0; i < 4097; i++) world.Add(source);
        var scene = new Scene();
        world.AppendTo(scene);
        Assert.Equal(2, scene.Batches.Count);
        Assert.Equal(4096, scene.Batches[0].Resident!.Blocks.Length);
        Assert.Single(scene.Batches[1].Instances);
    }

    [Fact]
    public void RangesSplitExactlyOnceAndKeepThePassProjection()
    {
        var world = new ResidentScene();
        var origin = new BatchBounds(Vector3.Zero, Vector3.Zero);
        world.Add(Cell(.1f, 65), until: 10, distanceBox: origin);
        world.Add(Cell(.2f, 2), from: 10, distanceBox: origin);
        world.Add(Cell(9, 5));
        world.Add(Cell(9) with { Bounds = new(Vector3.Zero, Vector3.One) });
        var scene = new Scene();
        Assert.Throws<InvalidOperationException>(() => world.AppendTo(scene));
        scene.Lighting = new Lighting();
        world.AppendTo(scene);
        var batch = scene.Batches[0];
        Assert.False(batch.StaticShadow);
        var page = batch.Resident!;
        var runs = new (int First, int Count)[4];
        Assert.Equal(1, page.Visible(Matrix4x4.Identity, default, true, runs));
        Assert.Equal((0, 65), runs[0]);
        Assert.Equal(1, page.Visible(Matrix4x4.Identity, new(10, 0, 0), true, runs));
        Assert.Equal((65, 2), runs[0]);
        Assert.Equal(1, page.Visible(Matrix4x4.CreateTranslation(-9, 0, 0), default, true, runs));
        Assert.Equal((67, 5), runs[0]);
        Assert.False(scene.Batches[1].Resident!.Refine);
        Assert.Equal(1, scene.Batches[1].Resident!.Visible(Matrix4x4.Identity, default, true, runs));
    }

    // Mirrors and lamps cull on the CPU. A block of trees can be far larger than what they see.
    [Fact]
    public void AVisibleBlockLeavesOutInstancesOutsideTheVolume()
    {
        // One stands inside, then many outside, two inside with one outside between them, and one that stands just outside.
        float[] places = [0, .. Enumerable.Repeat(9f, 70), .2f, -9, .4f, .. Enumerable.Repeat(-9f, 70), 1.6f];
        var world = new ResidentScene();
        world.Add(new(Geometry.Cube, [.. places.Select(x => new Instance(Matrix4x4.CreateTranslation(x, 0, .5f), Vector4.One))]));
        var scene = new Scene();
        world.AppendTo(scene);
        var page = scene.Batches[0].Resident!;
        var runs = new (int First, int Count)[page.MaxRuns];
        int n = page.Visible(Matrix4x4.Identity, default, true, runs);
        Assert.Equal([(0, 1), (71, 1), (73, 1)], runs[..n]);
        // In a mirror one draw goes over the short gap, but not over the long ones.
        n = page.Visible(Matrix4x4.Identity, default, true, runs, bridge: true);
        Assert.Equal([(0, 1), (71, 3)], runs[..n]);
        Assert.Equal(1, page.Visible(Matrix4x4.Identity, default, false, runs));
        Assert.Equal((0, places.Length), runs[0]);

        // Wind moves the last one into view.
        world = new ResidentScene { Slack = .7f };
        world.Add(new(Geometry.Cube, scene.Batches[0].Instances));
        scene.Batches.Clear();
        world.AppendTo(scene);
        Assert.Equal(4, scene.Batches[0].Resident!.Visible(Matrix4x4.Identity, default, true, runs));
        Assert.Equal((144, 1), runs[3]);
    }

    [Fact]
    public void EachInstanceDisappearsAtItsOwnDistance()
    {
        var world = new ResidentScene();
        var cell = Cell(0, 5);
        float x = cell.Instances[0].Model.Translation.X;
        // A cell without distances fills the page up to an odd place.
        world.Add(Cell(0, 3));
        world.Add(cell, [ResidentRange.Detail(new(-Vector3.One, Vector3.One), 0, .5f, perInstance: true) with { Blend = true }],
            [10, 20, 30, 20, 10], blend: true);
        var scene = new Scene { Lighting = new Lighting() };
        world.AppendTo(scene);
        var page = scene.Batches[0].Resident!;
        Assert.True(page.Blends && page.PerInstance && page.UsesDistance);
        Assert.Equal([(3, false), (5, true)], page.Blocks[..page.BlockCount].Select(b => (b.Count, b.Blend)));
        var runs = new (int First, int Count)[page.MaxRuns];
        // The CPU switches at once.
        Assert.Equal(1, page.Visible(Matrix4x4.Identity, new(x + 9, 0, 0), false, runs));
        Assert.Equal((0, 8), runs[0]);
        Assert.Equal(2, page.Visible(Matrix4x4.Identity, new(x + 15, 0, 0), false, runs));
        Assert.Equal([(0, 3), (4, 3)], runs[..2]);
        Assert.Equal(2, page.Visible(Matrix4x4.Identity, new(x + 25, 0, 0), false, runs));
        Assert.Equal([(0, 3), (5, 1)], runs[..2]);
        Assert.Equal(1, page.Visible(Matrix4x4.Identity, new(x + 31, 0, 0), false, runs));
    }

    [Fact]
    public void APageWithNothingToShowIsKnownBeforeItDraws()
    {
        var random = new Random(3);
        var box = new BatchBounds(new(-1, 0, -1), new(1, 4, 1));
        float[] errors = [0, .03f, .12f, float.PositiveInfinity];
        int empty = 0, shown = 0;
        for (int round = 0; round < 300; round++)
        {
            var plants = new Instance[150];
            var reaches = new float[plants.Length];
            var middle = new Vector3(random.NextSingle() * 200 - 100, 0, random.NextSingle() * 200 - 100);
            for (int i = 0; i < plants.Length; i++)
            {
                plants[i] = new(Matrix4x4.CreateScale(.5f + random.NextSingle()) * Matrix4x4.CreateRotationY(random.NextSingle() * 6)
                    * Matrix4x4.CreateTranslation(middle + new Vector3(random.NextSingle() * 30, random.NextSingle() * 3, random.NextSingle() * 30)), Vector4.One);
                reaches[i] = 60 + 60 * random.NextSingle();
            }
            var eye = new Vector3(0, 2, 0);
            float turn = random.NextSingle() * 6;
            var view = Matrix4x4.CreateLookAt(eye, eye + new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 300);
            var lod = LodProjection.Create(view, 1280, 800, 1);
            for (int level = 0; level < 3; level++)
            {
                var world = new ResidentScene { RefineVertexBounds = true };
                world.Add(new Batch(Geometry.Cube, plants), [ResidentRange.Detail(box, errors[level], errors[level + 1], perInstance: true) with { Blend = true }],
                    reaches, blend: true);
                var scene = new Scene { Lighting = new Lighting() };
                world.AppendTo(scene);
                var page = scene.Batches[0].Resident!;
                bool any = false;
                foreach (var block in page.Blocks[..page.BlockCount])
                    for (int i = block.First; i < block.First + block.Count; i++)
                        any |= Geometry.Visible(block.Min, block.Max, view) && page.InRange(block, eye, lod, i, blend: true);
                bool may = page.MayShow(view, eye, lod);
                Assert.True(may || !any, $"round {round}, level {level}");
                if (may) shown++;
                else if (Geometry.Visible(page.Bounds.Min, page.Bounds.Max, view)) empty++;
            }
        }
        Assert.True(empty > 50 && shown > 50, $"{empty} left out, {shown} drawn");
    }

    [Fact]
    public void WorldDetailCanExcludeAWholePageButKeepsDissolvesAndThresholds()
    {
        var box = new BatchBounds(new(-.2f, -.2f, .25f), new(.2f, .2f, .75f));
        var view = Matrix4x4.Identity;
        var lod = LodProjection.Create(view, 200, 200, 1);
        Assert.Equal(.01f, lod.AllowedError(box));
        var fine = ResidentRange.Detail(box, 0, .009f);
        var coarse = ResidentRange.Detail(box, .011f);
        var middle = ResidentRange.Detail(box, .009f, .011f);
        Assert.False(MayShow(fine));
        Assert.False(MayShow(coarse));
        Assert.True(MayShow(middle));
        Assert.False(MayShow(middle, fine));
        Assert.False(MayShow(new ResidentRange(box), middle, coarse));
        Assert.True(MayShow(middle, fine with { Blend = true }));
        Assert.True(MayShow(ResidentRange.Detail(box, 0, .01f)));
        Assert.True(MayShow(ResidentRange.Detail(box, .01f)));

        bool MayShow(params ResidentRange[] ranges)
        {
            var world = new ResidentScene();
            world.Add(Cell(0), ranges);
            var scene = new Scene();
            world.AppendTo(scene);
            return Assert.Single(scene.Batches).Resident!.MayShow(view, default, lod);
        }
    }

    [Fact]
    public void OneCellCrossingTheNearPlaneKeepsTheFinePage()
    {
        var world = new ResidentScene();
        var box = new BatchBounds(new(-.2f, -.2f, .25f), new(.2f, .2f, .75f));
        var crossing = new BatchBounds(-Vector3.One, Vector3.One);
        world.Add(Cell(0), [ResidentRange.Detail(box, 0, .005f)]);
        world.Add(Cell(.2f), [ResidentRange.Detail(crossing, 0, .005f)]);
        var scene = new Scene();
        world.AppendTo(scene);
        var page = Assert.Single(scene.Batches).Resident!;
        var view = Matrix4x4.Identity;
        var lod = LodProjection.Create(view, 200, 200, 1);
        Assert.False(page.InRange(page.Blocks[0], default, lod, 0));
        Assert.True(page.InRange(page.Blocks[1], default, lod, 1));
        Assert.True(page.MayShow(view, default, lod));
    }

    [Fact]
    public void AWorldParentKeepsItsOwnScaleAtLargeCameraOffsets()
    {
        var eye = new Vector3(0, 0, 1_000_000);
        var at = eye - new Vector3(0, 0, 32);
        var model = Matrix4x4.CreateScale(8, 2, 1) * Matrix4x4.CreateTranslation(at);
        var view = Matrix4x4.CreateTranslation(-eye) * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 1, 1, 100);
        var jittered = TemporalAntialiasing.Jittered(view, new(.25f, -.4f), 200, 200);
        var lod = LodProjection.Create(view, 200, 200, 1);
        var world = new ResidentScene();
        // The projected tolerance is about .04 in local space, .31 in world space.
        world.Add(new Batch(Geometry.Cube, [new(model, Vector4.One)]),
            [ResidentRange.Detail(new(-Vector3.One, Vector3.One), 0, .05f, perInstance: true),
             ResidentRange.Detail(new(at - Vector3.One, at + Vector3.One), .3f, .4f)]);
        var scene = new Scene();
        world.AppendTo(scene);
        var page = Assert.Single(scene.Batches).Resident!;
        Assert.True(page.InRange(page.Blocks[0], eye, lod, 0));
        Assert.True(page.MayShow(jittered, eye, lod));
        Assert.False(page.MayShow(jittered, eye, default));
    }

    [Fact]
    public void PickingSkipsInactiveCameraRanges()
    {
        var world = new ResidentScene();
        var box = new BatchBounds(Vector3.Zero, Vector3.Zero);
        world.Add(Cell(0, 65) with { Id = "near" }, until: 4, distanceBox: box);
        world.Add(Cell(0, 2) with { Id = "far" }, from: 4, distanceBox: box);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(new(0, 0, 4), Vector3.Zero, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 20),
            Lighting = new Lighting { EyeTime = new(0, 0, 4, 0) }
        };
        world.AppendTo(scene);
        var result = ScenePicker.Pick(scene, 16, 16, 8, 8);
        Assert.Equal("far", result.Hit!.Object.ObjectId);
        Assert.All(result.Layers, layer => Assert.Equal("far", layer.Object.ObjectId));
        scene.Lighting = new Lighting { EyeTime = new(0, 0, 3, 0) };
        Assert.Equal("near", ScenePicker.Pick(scene, 16, 16, 8, 8).Hit!.Object.ObjectId);
    }

    [Fact]
    public void StaticPagesNeverBorrowOrDonatePreviousTransforms()
    {
        var world = new ResidentScene();
        world.Add(Cell(0));
        var scene = new Scene { ViewProjection = Matrix4x4.Identity };
        var history = new TemporalHistory();
        scene.Batches.Add(Cell(1));
        Submit();
        scene.Batches.Clear();
        world.AppendTo(scene);
        Assert.True(scene.Batches[0].StaticTransforms);
        Submit();
        scene.Batches[0] = Cell(2);
        Submit();
        scene.Batches.Clear();
        var group = new LodGroup(Cell(.2f) with { Passes = RenderPass.Color, StaticTransforms = true }, Geometry.Cube, 1);
        Assert.True(group.AppendVisible(scene, new(10, 0, 0)).Distant);
        Assert.True(scene.Batches[0].StaticTransforms);
        Submit();

        void Submit()
        {
            history.Begin(scene, 128, 128, 0);
            Assert.Null(Assert.Single(history.ReplacedInstances));
            history.End(true);
        }
    }

    [Fact]
    public void ReplacingPackedArraysWouldInvalidateTheVisibilityList()
    {
        var world = new ResidentScene();
        world.Add(Cell(0));
        var scene = new Scene();
        world.AppendTo(scene);
        RenderGraph.ForScene(scene);
        scene.Batches[0] = scene.Batches[0] with { Instances = Cell(1).Instances };
        Assert.Throws<InvalidOperationException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void EveryChangeToAPackedBatchIsNoticed()
    {
        var world = new ResidentScene();
        world.Add(Cell(0));
        var scene = new Scene();
        world.AppendTo(scene);
        var batch = scene.Batches[0];
        RenderGraph.ForScene(scene);
        // A new property of Batch needs a line here and in ResidentPage.Same.
        Batch[] changed =
        [
            batch with { Mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) }, batch with { Instances = [.. batch.Instances] },
            batch with { Passes = RenderPass.Color }, batch with { Data = [Vector4.One] }, batch with { Id = "other" },
            batch with { Layers = 2 }, batch with { ShadowCascades = 1 }, batch with { Lightmap = new(null!, [], []) },
            batch with { StaticTransforms = false }, batch with { ShadowMotion = ShadowVertexMotion.Fixed }, batch with { SoftDistance = 1 },
            batch with { Bounds = new(default, Vector3.One) }, batch with { FirstPerson = true }, batch with { FreeValue = true },
            batch with { HeightError = 1 }, batch with { Shown = new(default, 0, 1, RangeMetric.Distance, null, default) },
            batch with { Clusters = new(null!, null!) }, batch with { ReceiveSunShadow = false }
        ];
        var settable = typeof(Batch).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(p => p.CanWrite);
        // Everything but Resident itself.
        Assert.Equal(settable.Count() - 1, changed.Length);
        foreach (var other in changed)
        {
            scene.Batches[0] = other;
            Assert.Throws<InvalidOperationException>(() => RenderGraph.ForScene(scene));
        }
        scene.Batches[0] = batch;
        RenderGraph.ForScene(scene);
    }

    [Fact]
    public void BatchesWithAndWithoutTheSunsShadowGetPagesOfTheirOwn()
    {
        var world = new ResidentScene();
        world.Add(Cell(0));
        world.Add(Cell(0) with { ReceiveSunShadow = false });
        var scene = new Scene();
        world.AppendTo(scene);
        Assert.Equal([false, true], scene.Batches.Select(b => b.ReceiveSunShadow).Order());
    }

    [Fact]
    public void APageThatPassedIsCheckedAgainWhenTheSceneChanges()
    {
        var world = new ResidentScene();
        world.Add(Cell(0) with { Passes = RenderPass.Color });
        var scene = new Scene { Lighting = default(Lighting) };
        world.AppendTo(scene);
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
        scene.HierarchicalDepth = true;
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Depth));
        // Its mesh has no PBR material, which HDR needs.
        scene.HdrExposure = 0;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.HdrExposure = null;
        RenderGraph.ForScene(scene);
    }

    [Fact]
    public void InvalidWorldInputsFailAtRegistration()
    {
        var world = new ResidentScene();
        Assert.Throws<ArgumentException>(() => world.Add(Cell(0) with { Passes = RenderPass.Transparent }));
        Assert.Throws<ArgumentException>(() => world.Add(Cell(0) with { Passes = RenderPass.Overlay }));
        Assert.Throws<ArgumentException>(() => world.Add(Cell(0, 0)));
        Assert.Throws<ArgumentException>(() => world.Add(Cell(0), 2, 2));
        Assert.Throws<ArgumentException>(() => world.Add(Cell(0), float.NaN));
        Assert.Throws<ArgumentException>(() => world.Add(Cell(0), distanceBox: new(Vector3.One, Vector3.Zero)));
        Assert.Throws<ArgumentException>(() => world.Add(Cell(float.NaN)));
        Assert.Throws<ArgumentException>(() => world.Add(new Batch(Geometry.Cube, [new(default, Vector4.One)])));
        Assert.Equal(0, world.Count);
    }
}
