using System.Numerics;
using System.Text;
using Mantis.Cli;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ClusterTests
{
    private static readonly byte[] NoMaterials = Encoding.UTF8.GetBytes("{}");
    private static readonly Mesh Source = ScanTests.Stone(192, 96);
    private static readonly byte[] File = Build(Source);

    private static byte[] Build(params Mesh[] meshes) => ScanBuilder.Build([.. meshes.Select((m, i) => new ScanBuilder.Input(m, Matrix4x4.Identity, i))],
        new(4096, [.25f], false) { Clusters = true }, NoMaterials, default).Bytes;

    private static ScanGeometry Open(byte[] bytes) =>
        ScanGeometry.Read(new MemoryStream(bytes, false), (at, target) => bytes.AsSpan((int)at, target.Length).CopyTo(target), "stone");

    private static ClusterView Camera(float away, float pixels = 1, bool cull = false, Matrix4x4? model = null)
    {
        var view = Matrix4x4.CreateLookAt(new(0, 0, away), Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.6f, .05f, 1000);
        return new(model ?? Matrix4x4.Identity, view, LodProjection.Create(view, 1280, 800, pixels).ErrorPerW, cull);
    }

    private static List<(int Group, int Cluster)> Choose(ClusterGeometry geometry, ClusterView view, bool[]? ready = null)
    {
        var cut = new ClusterCut();
        cut.Open(geometry, view, ready);
        var list = new List<(int, int)>();
        cut.Clusters(geometry, view, list);
        return list;
    }

    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Triangles(ClusterGeometry geometry, List<(int Group, int Cluster)> chosen)
    {
        foreach (var part in chosen.GroupBy(static c => c.Group))
        {
            var (vertices, indices) = geometry.Load(part.Key, default);
            foreach (var (_, c) in part)
                for (int i = geometry.Clusters[c].FirstIndex, end = i + geometry.Clusters[c].Triangles * 3; i < end; i += 3)
                    yield return (vertices[indices[i]].Position, vertices[indices[i + 1]].Position, vertices[indices[i + 2]].Position);
        }
    }

    // Every edge has as many triangles on one side as on the other, so there is no gap and nothing lies twice.
    private static int Closed(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> triangles)
    {
        var edges = new Dictionary<(Vector3, Vector3), int>();
        int count = 0;
        foreach (var (a, b, c) in triangles)
        {
            count++;
            foreach (var edge in new[] { (a, b), (b, c), (c, a) }) edges[edge] = edges.GetValueOrDefault(edge) + 1;
        }
        Assert.All(edges, e => Assert.True(e.Value == 1 && edges.GetValueOrDefault((e.Key.Item2, e.Key.Item1)) == 1));
        return count;
    }

    [Fact]
    public void TheSurfaceStaysClosedAtEveryDistanceAndWithAnyGroupsMissing()
    {
        var geometry = Assert.Single(Open(File).Clusters);
        Assert.Equal(Source.IndexCount / 3, geometry.SourceTriangles);
        Assert.Equal(geometry.SourceTriangles, Closed(Triangles(geometry, Choose(geometry, Camera(2, pixels: 0)))));
        int last = int.MaxValue, mixed = 0;
        foreach (float away in new[] { 1.4f, 3, 8, 30, 120, 900 })
        {
            var chosen = Choose(geometry, Camera(away));
            int count = Closed(Triangles(geometry, chosen));
            Assert.InRange(count, 1, last);
            last = count;
            if (chosen.Select(c => geometry.Groups[c.Group].Error).Distinct().Count() > 3) mixed++;
        }
        Assert.InRange(last, 1, geometry.SourceTriangles / 20);
        Assert.InRange(mixed, 1, 6);
        for (int seed = 0; seed < 12; seed++)
        {
            var random = new Random(seed);
            // Any set, also one whose groups lack the simplified versions they stand for.
            bool[] ready = [.. geometry.Groups.Select((_, g) => g < geometry.Coarsest || random.NextDouble() < .5 + seed * .04)];
            Closed(Triangles(geometry, Choose(geometry, Camera(1.4f, pixels: .2f), ready)));
        }
    }

    [Fact]
    public void ErrorsGrowTowardsTheCoarsestAndHoldForTheSource()
    {
        var geometry = Assert.Single(Open(File).Clusters);
        for (int g = 0; g < geometry.Groups.Length; g++)
        {
            Assert.Equal(g < geometry.Coarsest, geometry.Parents[g].Length == 0);
            foreach (int parent in geometry.Parents[g])
            {
                Assert.True(parent < g && geometry.Groups[parent].Error > geometry.Groups[g].Error);
                Assert.True(Vector3.Distance(geometry.Groups[parent].Center, geometry.Groups[g].Center) + geometry.Groups[g].Radius
                    <= geometry.Groups[parent].Radius * 1.0001f);
            }
        }
        // One error everywhere, as an orthographic camera asks for it.
        foreach (float allowed in new[] { .002f, .01f, .04f })
        {
            var view = Matrix4x4.CreateOrthographic(4, 4, .1f, 10);
            var triangles = Triangles(geometry, Choose(geometry, new(Matrix4x4.Identity, view, allowed, cull: false))).ToArray();
            Assert.InRange(triangles.Length, 1, geometry.SourceTriangles * .9);
            float worst = Source.Vertices.Where((_, i) => i % 37 == 0).Max(v => triangles.Min(t => ScanTests.Away(v.Position, t.A, t.B, t.C)));
            Assert.InRange(worst, 0, allowed * 1.01f + Open(File).Step);
        }
    }

    [Fact]
    public void CullingLeavesOutOnlyWhatTheCameraCannotSee()
    {
        var geometry = Assert.Single(Open(File).Clusters);
        var model = Matrix4x4.CreateScale(2, .5f, 1) * Matrix4x4.CreateRotationZ(.4f) * Matrix4x4.CreateTranslation(1.2f, .1f, 0);
        var all = Choose(geometry, Camera(2, model: model));
        var seen = Choose(geometry, Camera(2, cull: true, model: model));
        Assert.InRange(seen.Count, 1, all.Count - 1);
        var view = Matrix4x4.CreateLookAt(new(0, 0, 2), Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.6f, .05f, 1000);
        var kept = Triangles(geometry, seen).ToHashSet();
        bool Inside(Vector3 p)
        {
            var c = Vector4.Transform(Vector3.Transform(p, model), view);
            return MathF.Abs(c.X) <= c.W && MathF.Abs(c.Y) <= c.W && c.Z >= 0 && c.Z <= c.W;
        }
        foreach (var t in Triangles(geometry, all)) if (Inside(t.A) || Inside(t.B) || Inside(t.C)) Assert.Contains(t, kept);
    }

    [Fact]
    public void TheBestGroupsForABudgetCanAlwaysBeDrawn()
    {
        var geometry = Assert.Single(Open(File).Clusters);
        var view = Matrix4x4.CreateLookAt(new(0, 0, 1.5f), Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1.6f, .05f, 1000);
        var wants = new ClusterWants();
        Instance[] instances = [new(Matrix4x4.Identity, Vector4.One), new(Matrix4x4.CreateRotationY(2) * Matrix4x4.CreateTranslation(3, 0, -2), Vector4.One)];
        wants.Find(geometry, instances, view, LodProjection.Create(view, 1280, 800, .5f).ErrorPerW, .5f);
        int[] order = [.. wants.Found.ToArray().OrderByDescending(wants.Score).ThenBy(static g => g)];
        Assert.InRange(order.Length, 10, geometry.Groups.Length);
        var loaded = new HashSet<int>();
        foreach (int g in order)
        {
            Assert.All(geometry.Parents[g], p => Assert.Contains(p, loaded));
            loaded.Add(g);
        }
        // What every instance opens now is among those that are needed now.
        foreach (var instance in instances)
        {
            var cut = new ClusterCut();
            cut.Open(geometry, new(instance.Model, view, LodProjection.Create(view, 1280, 800, .5f).ErrorPerW, cull: true), []);
            foreach (int g in cut.Groups) Assert.True(ClusterWants.InView(wants.Score(g)));
        }
    }

    [Fact]
    public void ClustersAreAnAdditionToTheSameFile()
    {
        // Threads must not decide what a file holds.
        Assert.Equal(File, Build(Source));
        var without = ScanBuilder.Build([new(Source, Matrix4x4.Identity, 0)], new(4096, [.25f], false), NoMaterials, default).Bytes;
        Assert.Empty(Open(without).Clusters);
        Assert.Equal(without.AsSpan(64), File.AsSpan(64, without.Length - 64));
        Assert.Throws<InvalidDataException>(() => Open(File[..^10]));
        var broken = File.ToArray();
        for (int i = 0; i < 40; i++) broken[without.Length + 32 + i] ^= 0x5a;
        Assert.Throws<InvalidDataException>(() => Open(broken));
    }

    [Fact]
    public void TwoMaterialsMeetWithoutAGap()
    {
        var half = Source.IndexCount / 6 * 3;
        var scan = Open(Build(new Mesh(Source.Vertices, Source.Indices[..half]), new Mesh(Source.Vertices, Source.Indices[half..])));
        Assert.Equal([0, 1], scan.Clusters.Select(static c => c.Material));
        Closed(scan.Clusters.SelectMany((c, i) => Triangles(c, Choose(c, Camera(i == 0 ? 3 : 40)))));
    }
}
