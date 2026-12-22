using System.Numerics;
using Mantis.Cli;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class MeshReducerTests
{
    [Fact]
    public void IndexedGridAndTriangleSoupProduceIdenticalResultsWithAnIntactPerimeter()
    {
        const int side = 16;
        Mesh source = Grid(side);
        Vertex[] original = [.. source.Vertices];
        uint[] topology = [.. source.Indices];
        var reduced = MeshReducer.Simplify(source, 255);
        var repeated = MeshReducer.Simplify(source, 255);
        var soup = MeshReducer.Simplify(Grid(side, soup: true), 255);
        Assert.Equal(256, reduced.Indices.Length / 3);
        Assert.Equal(original, source.Vertices);
        Assert.Equal(topology, source.Indices);
        Assert.Equal(reduced.Vertices, repeated.Vertices);
        Assert.Equal(reduced.Indices, repeated.Indices);
        Assert.Equal(reduced.Vertices, soup.Vertices);
        Assert.Equal(reduced.Indices, soup.Indices);
        Assert.Equal(reduced.Uv1, soup.Uv1);
        Assert.Equal(source.Surface, reduced.Surface);
        Assert.Equal(source.Material, reduced.Material);
        Assert.Equal(source.Maps, reduced.Maps);
        for (int i = 0; i < reduced.Vertices.Length; i++)
        {
            Vertex vertex = reduced.Vertices[i];
            int index = Array.IndexOf(original, vertex);
            Assert.True(index >= 0);
            Assert.Equal(source.Uv1![index], reduced.Uv1![i]);
        }

        var boundary = CheckTopology(reduced, euler: 1);
        Assert.Equal(4 * side, boundary.Count);
        foreach (var (a, b) in boundary)
        {
            var p = reduced.Vertices[a].Position;
            var q = reduced.Vertices[b].Position;
            Assert.Equal(1, Vector3.Distance(p, q));
            Assert.True(p.X == q.X && p.X is 0 or side || p.Y == q.Y && p.Y is 0 or side);
        }
        Assert.All(Faces(reduced), face => Assert.True(face.Cross.Z > 0));
        Assert.Equal(side * side, Faces(reduced).Sum(face => face.Cross.Z) / 2);
    }

    [Theory]
    [InlineData("normal")]
    [InlineData("uv")]
    [InlineData("uv1")]
    [InlineData("color")]
    [InlineData("mirrored")]
    public void EverySplitOrMirroredSeamSampleSurvives(string seam)
    {
        const int side = 12;
        var source = Grid(side, soup: true, seam);
        var reduced = MeshReducer.Simplify(source, 80);
        Assert.True(reduced.Indices.Length < source.Indices.Length);
        Assert.All(Faces(reduced), face => Assert.True(face.Cross.Z > 0));
        for (int y = 0; y <= side; y++)
        {
            Vector3 position = new(side / 2, y, 0);
            var expected = At(source, position).Distinct().ToArray();
            var actual = At(reduced, position).ToArray();
            Assert.Equal(seam == "mirrored" ? 1 : 2, actual.Length);
            Assert.All(expected, value => Assert.Contains(value, actual));
        }

        static IEnumerable<(Vertex, Vector2)> At(Mesh mesh, Vector3 p) =>
            mesh.Vertices.Select((v, i) => (v, mesh.Uv1![i])).Where(pair => pair.v.Position == p);
    }

    [Theory]
    [InlineData(1e-24f)]
    [InlineData(1e25f)]
    public void ExtremeModelUnitsPreserveTheFoldAndTopology(float scale)
    {
        var grid = Grid(12);
        for (int i = 0; i < grid.Vertices.Length; i++)
        {
            var p = grid.Vertices[i].Position;
            if (p.X > 6) p = new(6, p.Y, p.X - 6);
            grid.Vertices[i] = grid.Vertices[i] with { Position = scale * p };
        }
        var reduced = MeshReducer.Simplify(grid, 144);
        Assert.Equal(144, reduced.Indices.Length / 3);
        Assert.Equal(48, CheckTopology(reduced, euler: 1).Count);
        for (int y = 0; y <= 12; y++)
            Assert.Contains(reduced.Vertices, v => v.Position == scale * new Vector3(6, y, 0));
    }

    [Fact]
    public void OctasphereRemainsClosedOutwardAndNearTheOriginalSurface()
    {
        List<Vertex> vertices = [];
        for (int i = 0; i < 4; i++)
        {
            Vector3[] equator = [Vector3.UnitX, Vector3.UnitY, -Vector3.UnitX, -Vector3.UnitY];
            Vector3 a = equator[i], b = equator[(i + 1) % 4];
            Subdivide(Vector3.UnitZ, a, b, 3);
            Subdivide(-Vector3.UnitZ, b, a, 3);
        }
        var source = new Mesh([.. vertices], [.. Enumerable.Range(0, vertices.Count).Select(i => (uint)i)]);
        var reduced = MeshReducer.Simplify(source, 128);
        Assert.Equal(128, reduced.Indices.Length / 3);
        Assert.Empty(CheckTopology(reduced, euler: 2));
        Assert.Null(reduced.Uv1);
        foreach (var (a, cross) in Faces(reduced))
        {
            Assert.InRange(Vector3.Dot(a, Vector3.Normalize(cross)), .88f, 1);
            Assert.True(cross.LengthSquared() > 1e-5f);
        }

        void Subdivide(Vector3 a, Vector3 b, Vector3 c, int depth)
        {
            if (depth == 0)
            {
                vertices.Add(new(a, a, Vector4.One, default));
                vertices.Add(new(b, b, Vector4.One, default));
                vertices.Add(new(c, c, Vector4.One, default));
                return;
            }
            Vector3 ab = Vector3.Normalize(a + b), bc = Vector3.Normalize(b + c), ca = Vector3.Normalize(c + a);
            Subdivide(a, ab, ca, depth - 1);
            Subdivide(ab, b, bc, depth - 1);
            Subdivide(ca, bc, c, depth - 1);
            Subdivide(ab, bc, ca, depth - 1);
        }
    }

    [Fact]
    public void ConstrainedMeshesStopEarlyAndInvalidInputsAreRejected()
    {
        var cube = Geometry.Cube;
        Assert.Same(cube, MeshReducer.Simplify(cube, 12));
        Assert.Equal(cube.Indices.Length, MeshReducer.Simplify(cube, 1).Indices.Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshReducer.Simplify(cube, 0));
        Assert.Throws<OperationCanceledException>(() => MeshReducer.Simplify(cube, 1, new(true)));
        Assert.Throws<InvalidDataException>(() => MeshReducer.Simplify(new(cube.Vertices, [0, 1, 24]), 1));
        Assert.Throws<InvalidDataException>(() => MeshReducer.Simplify(new(cube.Vertices, [0, 1]), 1));
        Assert.Throws<InvalidDataException>(() => MeshReducer.Simplify(new(cube.Vertices, [0, 0, 1]), 1));
        Assert.Throws<InvalidDataException>(() => MeshReducer.Simplify(new(cube.Vertices, cube.Indices) { Uv1 = [] }, 1));
        Assert.Throws<InvalidDataException>(() =>
            MeshReducer.Simplify(new(cube.Vertices, new uint[3 * (MeshReducer.MaxTriangles + 1)]), 1));
        var grid = Grid(2);
        grid.Vertices[0] = grid.Vertices[0] with { Color = new(float.NaN) };
        Assert.Throws<InvalidDataException>(() => MeshReducer.Simplify(grid, 1));
    }

    [Fact]
    public void ShadowProxiesJoinSplitVerticesAndDropTheLook()
    {
        // A soup with every corner split, as hard normals and UV seams leave it, and a material.
        var source = Grid(16, soup: true, seam: "uv");
        source = new Mesh(source.Vertices, source.Indices) { Surface = Surface.Foliage, Material = source.Material, Uv1 = source.Uv1 };
        var proxy = MeshReducer.ShadowProxy(source, .25f);
        Assert.Equal(128, proxy.Indices.Length / 3);
        Assert.Null(proxy.Material);
        Assert.Null(proxy.Maps);
        Assert.Null(proxy.Shading);
        Assert.Equal(default, proxy.Surface);
        // Every proxy vertex is a source position, and the perimeter is intact.
        var positions = source.Vertices.Select(v => v.Position).ToHashSet();
        Assert.All(proxy.Vertices, v => Assert.Contains(v.Position, positions));
        Assert.Equal(4 * 16, CheckTopology(proxy, euler: 1).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshReducer.ShadowProxy(source, 0));
        Assert.Same(proxy.GetType(), MeshReducer.ShadowProxy(source, 1).GetType());
        Assert.Equal(Batch.AllCascades, new Batch(source, []).ShadowCascades);
    }

    [Fact]
    public void ShadowProxiesOfThinTwigsAreAlmostFree()
    {
        // A closed twig of 16 sides and 12 rings, 4 long and tapering from .1. Its faces must grow long and thin.
        const int sides = 16, rings = 12;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int r = 0; r < rings; r++)
        for (int i = 0; i < sides; i++)
        {
            float a = MathF.Tau * i / sides, width = .1f - .008f * r;
            vertices.Add(new(new(width * MathF.Cos(a), 4f * r / (rings - 1), width * MathF.Sin(a)), Vector3.UnitY, Vector4.One, default));
            if (r == rings - 1) continue;
            uint at = (uint)(r * sides + i), next = (uint)(r * sides + (i + 1) % sides);
            indices.AddRange([at, at + sides, next, next, at + sides, next + sides]);
        }
        for (uint i = 1; i < sides - 1; i++)
        {
            uint top = (rings - 1) * sides;
            indices.AddRange([0, i, i + 1, top, top + i + 1, top + i]);
        }
        var twig = new Mesh(vertices.ToArray(), indices.ToArray());
        var proxy = MeshReducer.ShadowProxy(twig, .001f, .03f);
        Assert.InRange(proxy.Indices.Length / 3, 4, 40);
        Assert.Empty(CheckTopology(proxy, euler: 2));
        Assert.InRange(proxy.Vertices.Max(v => v.Position.Y) - proxy.Vertices.Min(v => v.Position.Y), 3.9f, 4.1f);
        // A tight limit keeps the round section.
        Assert.True(MeshReducer.ShadowProxy(twig, .001f, .001f).Indices.Length > 4 * proxy.Indices.Length);
    }

    private static Mesh Grid(int side, bool soup = false, string? seam = null)
    {
        List<Vertex> vertices = [];
        List<Vector2> uv1 = [];
        List<uint> indices = [];
        Dictionary<(int X, int Y), uint> shared = [];
        for (int row = 0; row < side; row++)
        for (int column = 0; column < side; column++)
        {
            Add(column, row);
            Add(column + 1, row);
            Add(column, row + 1);
            Add(column + 1, row);
            Add(column + 1, row + 1);
            Add(column, row + 1);

            void Add(int x, int y)
            {
                if (!soup && shared.TryGetValue((x, y), out uint id))
                {
                    indices.Add(id);
                    return;
                }
                bool right = column >= side / 2;
                Vector2 uv = new(x, y);
                if (right && seam == "uv") uv.X += 1;
                if (seam == "mirrored") uv.X = Math.Abs(x - side / 2);
                indices.Add(shared[(x, y)] = (uint)vertices.Count);
                vertices.Add(new(new(x, y, 0), right && seam == "normal" ? Vector3.UnitY : Vector3.UnitZ,
                    right && seam == "color" ? Vector4.UnitX : Vector4.One, uv));
                uv1.Add(new(2 * x + (right && seam == "uv1" ? 1 : 0), 3 * y));
            }
        }
        return new([.. vertices], [.. indices])
        {
            Material = new(Vector4.One, 0, .4f), Maps = new(BaseColor: new(Atlas.White)), Uv1 = [.. uv1]
        };
    }

    private static IEnumerable<(Vector3 A, Vector3 Cross)> Faces(Mesh mesh)
    {
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            Vector3 a = mesh.Vertices[mesh.Indices[i]].Position, b = mesh.Vertices[mesh.Indices[i + 1]].Position,
                c = mesh.Vertices[mesh.Indices[i + 2]].Position;
            yield return (a, Vector3.Cross(b - a, c - a));
        }
    }

    private static HashSet<(uint A, uint B)> CheckTopology(Mesh mesh, int euler)
    {
        HashSet<(uint, uint)> directed = [];
        for (int i = 0; i < mesh.Indices.Length; i++)
        {
            int next = i % 3 == 2 ? i - 2 : i + 1;
            Assert.True(directed.Add((mesh.Indices[i], mesh.Indices[next])), "Repeated directed edge.");
        }
        var boundary = directed.Where(edge => !directed.Contains((edge.Item2, edge.Item1))).ToHashSet();
        int edges = (directed.Count + boundary.Count) / 2;
        Assert.Equal(euler, mesh.Vertices.Length - edges + mesh.Indices.Length / 3);
        Assert.Same(mesh, Geometry.RemoveDegenerateTriangles(mesh));
        return boundary;
    }
}
