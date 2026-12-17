using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class GeometryCleanupTests
{
    private static Vertex Point(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, default);

    [Fact]
    public void RemovesOnlyCollapsedFacesAndKeepsTheSharedBindings()
    {
        Vertex[] vertices = [Point(0, 0), Point(1, 0), Point(2, 0), Point(1, 1)];
        var mesh = new Mesh(vertices, [0, 1, 3, 0, 1, 2, 2, 3, 1, 3, 1, 3])
        {
            Material = new(Vector4.One, 0, .4f), Maps = new(BaseColor: new(Atlas.White)), Uv1 = new Vector2[4]
        };
        var cleaned = Geometry.RemoveDegenerateTriangles(mesh);
        Assert.Equal([0u, 1, 3, 2, 3, 1], cleaned.Indices);
        Assert.Equal(12, mesh.Indices.Length);
        Assert.Same(mesh.Vertices, cleaned.Vertices);
        Assert.Same(mesh.Uv1, cleaned.Uv1);
        Assert.Equal(mesh.Material, cleaned.Material);
        Assert.Equal(mesh.Maps, cleaned.Maps);
        Assert.Same(cleaned, Geometry.RemoveDegenerateTriangles(cleaned));
        Assert.Empty(Geometry.RemoveDegenerateTriangles(new(vertices, [3, 3, 3])).Indices);
    }

    [Fact]
    public void TinyOrMixedScaleTrianglesStillHaveArea()
    {
        var mesh = new Mesh([Point(0, 0), Point(0, 1e-30f), Point(1e-30f, 0), Point(1e30f, 1e30f)],
            [0, 1, 2, 3, 1, 2]);
        Assert.Same(mesh, Geometry.RemoveDegenerateTriangles(mesh));
    }

    [Fact]
    public void CorruptTopologyIsNeverSilentlyRepaired()
    {
        Vertex[] vertices = [Point(0, 0)];
        Assert.Throws<ArgumentException>(() => Geometry.RemoveDegenerateTriangles(new(vertices, [0, 0])));
        Assert.Throws<ArgumentException>(() => Geometry.RemoveDegenerateTriangles(new(vertices, [0, 0, 2])));
    }
}
