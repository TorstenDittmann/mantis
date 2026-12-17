using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[CollectionDefinition(nameof(ModelPoseTests), DisableParallelization = true)]
public sealed class ModelPoseAllocationCollection { }

[Collection(nameof(ModelPoseTests))]
public sealed class ModelPoseTests
{
    private static ModelScene Read([CallerFilePath] string source = "")
    {
        using var file = File.OpenRead(Path.Combine(Path.GetDirectoryName(source)!, "..", "..",
            "samples", "Threshold", "Assets", "courtyard.glb"));
        return Assets.ReadScene(file);
    }

    [Fact]
    public void OnlyFiveDoorPartsChangeAcrossTenMaterialSlots()
    {
        var model = Read();
        var pose = model.CreatePose();
        var another = model.CreatePose();
        var rest = model.Instantiate();
        var scene = new Scene { Lighting = new Lighting() };
        pose.AppendTo(scene);
        Assert.Equal(rest, scene.Batches);

        int pivot = model.FindNode("LeafPivot");
        var local = pose.GetLocal(pivot);
        var rotated = Matrix4x4.CreateRotationY(-MathF.PI / 2) * local;
        pose.SetLocal(pivot, rotated);
        scene.Batches.Clear();
        pose.AppendTo(scene);
        var snapshot = model.Instantiate(localOverrides: new Dictionary<int, Matrix4x4> { [pivot] = rotated });
        Compare(snapshot, scene);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));

        var moving = new Dictionary<int, Instance[]>();
        foreach (var (i, part) in model.Primitives.Index())
        {
            var batch = scene.Batches[i];
            if (model.Nodes[part.NodeIndex].Parent != pivot)
            {
                Assert.Equal(rest[i], batch);
                Assert.Equal(0ul, batch.InstanceRevision);
                continue;
            }
            Assert.NotSame(rest[i].Instances, batch.Instances);
            Assert.NotSame(snapshot[i].Instances, batch.Instances);
            moving.TryAdd(part.NodeIndex, batch.Instances);
            Assert.Same(moving[part.NodeIndex], batch.Instances);
        }
        Assert.Equal(5, moving.Count);
        Assert.Equal(10, scene.Batches.Count(b => b.InstanceRevision > 0));

        // Several edits and a repeated append coalesce into one revision per moving node.
        var opened = scene.Batches.ToArray();
        var revisions = opened.Select(b => b.InstanceRevision).ToArray();
        pose.SetLocal(pivot, local);
        pose.SetLocal(pivot, Matrix4x4.CreateRotationY(-.9f) * local);
        for (int i = 0; i < 2; i++)
        {
            scene.Batches.Clear();
            pose.AppendTo(scene);
            for (int j = 0; j < opened.Length; j++)
            {
                Assert.Equal(opened[j], scene.Batches[j]);
                Assert.Equal(revisions[j] == 0 ? 0 : revisions[j] + 1, opened[j].InstanceRevision);
            }
        }
        var isolated = new Scene();
        another.AppendTo(isolated);
        Assert.Equal(rest, isolated.Batches);
        Assert.All(rest, batch => Assert.Equal(0ul, batch.InstanceRevision));
        Assert.All(snapshot, batch => Assert.Equal(0ul, batch.InstanceRevision));
        for (int i = 0; i < rest.Length; i++)
            Assert.Equal(model.Nodes[model.Primitives[i].NodeIndex].World, rest[i].Instances[0].Model);
    }

    [Fact]
    public void OverlappingEditsInAnyOrderComposeWithPlacementAndReset()
    {
        var model = Read();
        var pose = model.CreatePose();
        int pivot = model.FindNode("LeafPivot"), door = model.FindNode("Door");
        var placement = Matrix4x4.CreateTranslation(4, 5, 6);
        var changes = new Dictionary<int, Matrix4x4>
        {
            [door] = Matrix4x4.CreateScale(-1, 2, 1) * pose.GetLocal(door),
            [pivot] = Matrix4x4.CreateRotationY(.36f) * pose.GetLocal(pivot)
        };
        foreach (var (index, local) in changes) pose.SetLocal(index, local);
        pose.SetPlacement(placement);
        Assert.Equal(changes[door] * (changes[pivot] * placement), pose.GetWorld(door));
        Assert.Equal(placement, pose.Placement);
        var scene = new Scene();
        pose.AppendTo(scene);
        Compare(model.Instantiate(placement, changes), scene);
        var revisions = scene.Batches.Select(b => b.InstanceRevision).ToArray();
        pose.Reset();
        foreach (var (index, local) in changes) pose.SetLocal(index, local);
        pose.SetPlacement(placement);
        scene.Batches.Clear();
        pose.AppendTo(scene);
        Assert.Equal(revisions, scene.Batches.Select(b => b.InstanceRevision));

        pose.Reset();
        Assert.Equal(Matrix4x4.Identity, pose.Placement);
        scene.Batches.Clear();
        pose.AppendTo(scene);
        Compare(model.Instantiate(), scene);
    }

    [Fact]
    public void InvalidCompositionPublishesNothingAndCanRecover()
    {
        var model = Read();
        var pose = model.CreatePose();
        int door = model.FindNode("Door"), pivot = model.FindNode("LeafPivot"), frame = model.FindNode("Surround");
        Assert.Throws<ArgumentOutOfRangeException>(() => pose.SetLocal(-1, Matrix4x4.Identity));
        Assert.Throws<ArgumentOutOfRangeException>(() => pose.GetWorld(model.Nodes.Count));
        Assert.Throws<ArgumentException>(() => pose.SetLocal(door, Matrix4x4.CreateScale(0)));
        Assert.Throws<ArgumentException>(() => pose.SetPlacement(Matrix4x4.CreateTranslation(float.NaN, 0, 0)));
        Assert.Throws<ArgumentNullException>(() => pose.AppendTo(null!));

        pose.SetLocal(frame, Matrix4x4.CreateTranslation(1, 2, 3));
        var scene = new Scene();
        pose.AppendTo(scene);
        var before = scene.Batches.Select(b => (b.InstanceRevision, b.Instances[0])).ToArray();
        pose.SetLocal(frame, Matrix4x4.Identity);
        var huge = Matrix4x4.CreateScale(1e12f, 1e12f, 1);
        pose.SetLocal(door, huge);
        pose.SetLocal(pivot, huge);
        Assert.Throws<ArgumentException>(() => pose.AppendTo(scene));
        Assert.Equal(before, scene.Batches.Select(b => (b.InstanceRevision, b.Instances[0])));
        pose.Reset();
        scene.Batches.Clear();
        pose.AppendTo(scene);
        Compare(model.Instantiate(), scene);
    }

    [Fact]
    public async Task AnimationAndRevisionLookupsAllocateNothingAfterWarmup()
    {
        var result = await Task.Factory.StartNew(MeasureUpdates, CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Assert.True(result.Measured > result.Warm);
        Assert.Equal(0, result.Allocated);
    }

    private static (ulong Warm, ulong Measured, long Allocated) MeasureUpdates()
    {
        var model = Read();
        var pose = model.CreatePose();
        int pivot = model.FindNode("LeafPivot"), door = model.FindNode("Door");
        var local = pose.GetLocal(pivot);
        var scene = new Scene();
        ulong Run()
        {
            ulong total = 0;
            for (int i = 0; i < 1000; i++)
            {
                scene.Batches.Clear();
                pose.SetLocal(pivot, Matrix4x4.CreateRotationY(-.001f * i) * local);
                pose.AppendTo(scene);
                foreach (var batch in scene.Batches) total += batch.InstanceRevision;
                _ = pose.GetWorld(door);
            }
            return total;
        }
        ulong warm = Run();
        long start = GC.GetAllocatedBytesForCurrentThread();
        ulong measured = Run();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        return (warm, measured, allocated);
    }

    private static void Compare(Batch[] expected, Scene scene)
    {
        Assert.Equal(expected.Length, scene.Batches.Count);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Same(expected[i].Mesh, scene.Batches[i].Mesh);
            Assert.Equal(expected[i].Passes, scene.Batches[i].Passes);
            Assert.Equal(expected[i].Instances, scene.Batches[i].Instances);
        }
    }
}
