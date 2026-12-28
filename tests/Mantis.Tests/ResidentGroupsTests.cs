using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ResidentGroupsTests
{
    // One breakable street: walls with their own mesh, bricks that share a mesh, shadows and a hierarchy.
    private sealed class Street
    {
        public readonly ResidentScene Color = new(), Shadow = new();
        public readonly LodHierarchy Levels = new();
        public readonly ResidentGroups Groups = new();
        public readonly Scene Scene = new() { Lighting = new Lighting() };

        // The version is written to every tint, so a frame shows which state each scene draws.
        public ResidentPart Part(int wall, int version, int bricks = 5)
        {
            var part = new ResidentPart { Tag = version };
            var mesh = new Mesh([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]);
            Instance At(float y) => new(Matrix4x4.CreateTranslation(wall * 4, y, 0), new(wall, version, 0, 1));
            part.In(Color).Add(new Batch(mesh, [At(0)]) { Passes = RenderPass.Color });
            part.In(Color).Add(new Batch(Geometry.Cube, [.. Enumerable.Range(0, bricks).Select(i => At(i))])
                { Passes = RenderPass.Color }, until: 100);
            part.In(Shadow).Add(new Batch(mesh, [At(0)]) { Passes = RenderPass.Shadow });
            var tree = part.In(Levels);
            tree.GroupByError([tree.Add(new Batch(Geometry.Cube, [At(1)]) { Passes = RenderPass.Color })], .5f,
                children => children[0] with { Mesh = mesh });
            return part;
        }

        public Batch[] Frame(bool wait)
        {
            Scene.Batches.Clear();
            Groups.Update(Scene, wait);
            Color.AppendTo(Scene);
            Shadow.AppendTo(Scene);
            Levels.AppendTo(Scene);
            return [.. Scene.Batches];
        }

        public static int[] Versions(Batch[] frame, int wall) => [.. frame.SelectMany(b => b.Instances)
            .Where(i => i.Color.X == wall).Select(i => (int)i.Color.Y).Distinct().Order()];
        public static int Placements(Batch[] frame, int wall) => frame.Sum(b => b.Instances.Count(i => i.Color.X == wall));
        public static Instance[] Drawn(Batch[] frame) => [.. frame.SelectMany(b => b.Instances)];

        // Draw as a game would until a condition holds, and check every frame on the way.
        public Batch[] Until(Func<bool> done, Action<Batch[]>? check = null)
        {
            var clock = Stopwatch.StartNew();
            while (true)
            {
                var frame = Frame(wait: false);
                check?.Invoke(frame);
                if (done()) return frame;
                Assert.True(clock.Elapsed.TotalSeconds < 30, "The replacement never showed.");
                Thread.Sleep(1);
            }
        }
    }

    [Fact]
    public void ABackgroundReplacementSwapsEverySceneInTheSameFrame()
    {
        var street = new Street();
        var walls = Enumerable.Range(0, 6).Select(i => street.Groups.Add(street.Part(i, 1))).ToArray();
        var before = street.Frame(wait: false);
        int full = Street.Placements(before, 0);
        using var gate = new ManualResetEventSlim();
        int main = Environment.CurrentManagedThreadId, worker = main;
        street.Groups.Replace(walls[2], () =>
        {
            worker = Environment.CurrentManagedThreadId;
            gate.Wait();
            return street.Part(2, 2, bricks: 3);
        });
        for (int i = 0; i < 5; i++) Assert.Equal(before, street.Frame(wait: false));
        Assert.True(street.Groups.IsPending(walls[2]));
        gate.Set();
        var changed = new List<ResidentChange>();
        street.Until(() => street.Groups.Pending == 0, frame =>
        {
            // Never a gap, a doubled wall or a shadow of the other state.
            int version = Assert.Single(Street.Versions(frame, 2));
            Assert.Equal(version == 1 ? full : full - 2, Street.Placements(frame, 2));
            Assert.Equal(version, street.Groups.Current(walls[2])!.Tag);
            Assert.Equal(full, Street.Placements(frame, 3));
            changed.AddRange(street.Groups.Changes);
        });
        Assert.NotEqual(main, worker);
        var change = Assert.Single(changed);
        Assert.Equal(walls[2], change.Group);
        Assert.InRange(8, change.Area.Min.X, change.Area.Max.X);
        Assert.Empty(street.Scene.Upcoming);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PartsPackedInTheBackgroundShareTheInstancesOfTheirLevels(bool wait)
    {
        var (world, groups, scene) = (new ResidentScene(), new ResidentGroups(), new Scene { Lighting = new Lighting() });
        Mesh fine = new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]), coarse = new([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]);
        ResidentPart Part(float x, int count)
        {
            var part = new ResidentPart();
            Instance[] instances = [.. Enumerable.Repeat(new Instance(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One), count)];
            part.In(world).Add(new Batch(fine, instances), until: 20);
            part.In(world).Add(new Batch(coarse, instances), from: 20);
            return part;
        }
        int first = groups.Add(Part(1, 3));
        groups.Add(Part(2, 2));
        Batch[] Frame()
        {
            scene.Batches.Clear();
            groups.Update(scene, wait);
            world.AppendTo(scene);
            return [.. scene.Batches];
        }
        void Check(params float[] x)
        {
            var frame = Frame();
            for (var clock = Stopwatch.StartNew(); groups.Pending != 0 && clock.Elapsed.TotalSeconds < 30; Thread.Sleep(1)) frame = Frame();
            Assert.Equal([fine, coarse], frame.Select(static b => b.Mesh));
            Assert.Equal(x, frame[0].Instances.Select(static i => i.Model.M41));
            Assert.Same(frame[0].Instances, frame[1].Instances);
        }
        Check(1, 1, 1, 2, 2);
        groups.Replace(first, () => Part(3, 1));
        Check(3, 2, 2);
        groups.Replace(first, () => Part(4, 2));
        Check(4, 4, 2, 2);
    }

    [Fact]
    public void WaitingAndImmediateReplacementsShowInTheSameFrame()
    {
        var (waiting, immediate) = (new Street(), new Street());
        foreach (var street in new[] { waiting, immediate })
            for (int i = 0; i < 8; i++) street.Groups.Add(street.Part(i, 1));
        for (int i = 0; i < 8; i += 3)
        {
            int wall = i;
            waiting.Groups.Replace(wall + 1, () => waiting.Part(wall, 1, 9));
            waiting.Groups.Replace(wall + 1, () => waiting.Part(wall, 2));
            immediate.Groups.Replace(wall + 1, immediate.Part(wall, 2));
        }
        var expected = Street.Drawn(immediate.Frame(wait: false));
        Assert.Equal(expected, Street.Drawn(waiting.Frame(wait: true)));
        Assert.Equal(0, waiting.Groups.Pending);
        Assert.Equal([2], Street.Versions(waiting.Frame(wait: true), 3));
        // A request made while an older one still runs wins too.
        waiting.Groups.Replace(1, () => { Thread.Sleep(20); return waiting.Part(0, 3); });
        waiting.Frame(wait: false);
        waiting.Groups.Replace(1, () => waiting.Part(0, 4));
        Assert.Equal([4], Street.Versions(waiting.Frame(wait: true), 0));
    }

    [Fact]
    public void TheDrawOrderDependsOnTheTownAndNotOnItsHistory()
    {
        Instance[] Play(params int[] order)
        {
            var street = new Street();
            for (int i = 0; i < 6; i++) street.Groups.Add(street.Part(i, 1));
            street.Frame(wait: true);
            foreach (int wall in order)
            {
                street.Groups.Replace(wall + 1, new ResidentPart());
                street.Frame(wait: true);
                street.Groups.Replace(wall + 1, () => street.Part(wall, 2));
                street.Frame(wait: true);
            }
            return Street.Drawn(street.Frame(wait: true));
        }
        var played = Play(0, 1, 4);
        Assert.Equal(played, Play(4, 1, 0));
        Assert.Equal(played, Play(1, 0, 1, 4, 0));
    }

    [Fact]
    public void AnImmediateReplacementOvertakesAPendingOne()
    {
        var street = new Street();
        int a = street.Groups.Add(street.Part(0, 1)), b = street.Groups.Add(street.Part(1, 1));
        street.Frame(wait: false);
        // Wait until the swap is under way and nothing shows yet. One group per swap, since the number of
        // workers decides which groups are ready together.
        street.Groups.Replace(a, () => street.Part(0, 2));
        street.Until(() => street.Scene.Upcoming.Count != 0);
        street.Groups.Replace(a, street.Part(0, 3));
        var frame = street.Frame(wait: false);
        Assert.Equal([3], Street.Versions(frame, 0));
        // An immediate replacement also shows the swap of another group.
        street.Groups.Replace(b, () => street.Part(1, 2));
        street.Until(() => street.Scene.Upcoming.Count != 0);
        street.Groups.Replace(a, street.Part(0, 4));
        frame = street.Frame(wait: false);
        Assert.Equal([4], Street.Versions(frame, 0));
        Assert.Equal([2], Street.Versions(frame, 1));
        street.Groups.Replace(a, () => street.Part(0, 5));
        street.Frame(wait: false);
        Assert.True(street.Groups.Remove(a));
        Assert.False(street.Groups.Remove(a));
        frame = street.Until(() => street.Groups.Pending == 0);
        Assert.Empty(Street.Versions(frame, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => street.Groups.Replace(a, new ResidentPart()));
    }

    [Fact]
    public void OrdinaryEditsOfTheSameScenesStayWholeDuringASwap()
    {
        var street = new Street();
        int wall = street.Groups.Add(street.Part(0, 1));
        var tree = new Batch(Geometry.Cube, [new(Matrix4x4.Identity, new(9, 1, 0, 1))]) { Passes = RenderPass.Color };
        int handle = street.Color.Add(tree, until: 100), leaf = street.Levels.Add(tree);
        street.Frame(wait: false);
        street.Groups.Replace(wall, () => street.Part(0, 2));
        street.Until(() => street.Scene.Upcoming.Count != 0);
        street.Levels.Replace(leaf, tree with { Instances = [new(Matrix4x4.Identity, new(9, 2, 0, 1))] });
        var frame = street.Frame(wait: false);
        Assert.Equal([2], Street.Versions(frame, 0));
        Assert.Equal([1, 2], Street.Versions(frame, 9));
        Assert.True(street.Color.Remove(handle));
        Assert.Equal([2], Street.Versions(street.Frame(wait: false), 9));
    }

    [Fact]
    public void AFailedPreparationKeepsTheOldPart()
    {
        var street = new Street();
        int a = street.Groups.Add(street.Part(0, 1)), b = street.Groups.Add(street.Part(1, 1));
        street.Groups.Replace(a, () => throw new FormatException("torn wall"));
        street.Groups.Replace(b, () => street.Part(1, 2));
        var error = Assert.Throws<InvalidOperationException>(() => street.Frame(wait: true));
        Assert.IsType<FormatException>(error.InnerException);
        var frame = street.Frame(wait: true);
        Assert.Equal([1], Street.Versions(frame, 0));
        Assert.Equal([2], Street.Versions(frame, 1));
        Assert.Equal(0, street.Groups.Pending);
        // A part belongs to one group, and a scene to one owner.
        var part = street.Part(2, 1);
        var scratch = part.In(street.Color);
        street.Groups.Add(part);
        Assert.Throws<InvalidOperationException>(() => street.Groups.Add(part));
        Assert.Throws<InvalidOperationException>(() => part.In(street.Color));
        Assert.Throws<InvalidOperationException>(() => new ResidentGroups().Add(street.Part(3, 1)));
        Assert.Equal(2, scratch.Count);
    }

    [Fact]
    public void NearWallsGoFirstAndUploadsKeepToTheBudget()
    {
        var street = new Street();
        for (int i = 0; i < 12; i++) street.Groups.Add(street.Part(i, 1));
        street.Frame(wait: false);
        street.Scene.Lighting = new Lighting { EyeTime = new(20, 0, 0, 0) };
        street.Groups.Budget = new() { Swaps = 4, Workers = 1, UploadBytes = 3000 };
        var prepared = new List<int>();
        for (int i = 0; i < 12; i++)
        {
            int wall = i;
            street.Groups.Replace(wall + 1, () =>
            {
                lock (prepared) prepared.Add(wall);
                return street.Part(wall, 2);
            });
        }
        int sent = 0;
        street.Until(() => street.Groups.Pending == 0, _ =>
        {
            var uploads = street.Scene.Upcoming.Values.SingleOrDefault() ?? [];
            var fresh = uploads.Skip(sent).ToArray();
            // One large page may go alone. Otherwise the frame keeps to its budget.
            if (fresh.Length > 1) Assert.True(fresh.Sum(b => b.Instances.Length * 80 + b.Mesh.Vertices.Length * 48) <= 3000);
            sent = uploads.Count;
            Assert.True(street.Groups.Changes.Count <= 4);
        });
        Assert.Equal(5, prepared[0]);
        Assert.Equal([4, 6], prepared[1..3].Order());
        Assert.Equal(11, prepared[^1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => street.Groups.Budget = new() { Swaps = 0 });
    }

    [Fact]
    public void ANewGroupCanArriveFromAWorker()
    {
        var street = new Street();
        int wall = street.Groups.Add(new BatchBounds(Vector3.Zero, Vector3.One), () => street.Part(0, 1));
        Assert.Null(street.Groups.Current(wall));
        Assert.Empty(street.Frame(wait: false));
        Assert.Equal([1], Street.Versions(street.Until(() => !street.Groups.IsPending(wall)), 0));
        street.Groups.Replace(wall, () => new ResidentPart());
        Assert.Empty(street.Until(() => street.Groups.Pending == 0));
        Assert.Equal(0, street.Color.Count + street.Shadow.Count);
    }

    [Fact]
    public void TenThousandReplacementsLeakNothing()
    {
        var street = new Street();
        for (int i = 0; i < 20; i++) street.Groups.Add(street.Part(i, 0));
        int pages = street.Frame(wait: true).Length;
        var old = Churn(street);
        Assert.Equal(20, street.Groups.Count);
        Assert.Equal(40, street.Color.Count);
        Assert.Equal(20, street.Shadow.Count);
        Assert.Equal(pages, street.Frame(wait: true).Length);
        street.Scene.Batches.Clear();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.All(old, mesh => Assert.False(mesh.IsAlive));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<WeakReference> Churn(Street street)
    {
        var old = new List<WeakReference>();
        for (int i = 0; i < 10_000; i++)
        {
            int wall = i % 20, version = i / 20 + 1;
            if (i % 7 == 0) street.Groups.Replace(wall + 1, street.Part(wall, version));
            else street.Groups.Replace(wall + 1, () => street.Part(wall, version));
            if (i % 5 != 4) continue;
            var frame = street.Frame(wait: i % 3 == 0);
            if (i % 100 == 4) old.Add(new(frame[0].Mesh));
        }
        street.Frame(wait: true);
        for (int i = 0; i < 20; i++) street.Groups.Replace(i + 1, street.Part(i, 1000));
        street.Frame(wait: true);
        return old;
    }
}
