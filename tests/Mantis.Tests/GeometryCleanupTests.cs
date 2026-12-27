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
    public void LinearVertexColorsUseTheSrgbBoundaryExactlyAndKeepBindings()
    {
        const float edge = .04045f;
        float high = MathF.BitIncrement(edge);
        var a = Point(0, 0) with { Color = new(.02f, edge, high, .45f) };
        var source = new Mesh([a, Point(1, 0), Point(0, 1)], [0, 1, 2])
        {
            Material = new(Vector4.One, 0, .4f), Maps = new(BaseColor: new(Atlas.White, 1)),
            Uv1 = [Vector2.Zero, Vector2.UnitX, Vector2.UnitY]
        };
        var linear = source.WithLinearVertexColors();
        Assert.Equal(new Vector4(.02f / 12.92f, edge / 12.92f, MathF.Pow((high + .055f) / 1.055f, 2.4f), .45f),
            linear.Vertices[0].Color);
        Assert.Equal(Vector4.One, linear.Vertices[1].Color);
        Assert.Same(source.Uv1, linear.Uv1);
        Assert.Same(source.Maps, linear.Maps);
        Assert.Equal(source.Material, linear.Material);
        var shader = new SurfaceShader("tint", [], [], "@fragment fn main() {}", "g").CreateMaterial(source.Material!.Value);
        var shaded = source.WithShading(shader);
        Assert.Same(shader, shaded.WithLinearVertexColors().Shading);
        Assert.Throws<InvalidOperationException>(() => shaded.WithLinearVertexColors(source.Material));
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
