using System.Numerics;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class DepthIndexTests
{
    private static Mesh SplitQuad()
    {
        var positions = new[] { Vector3.Zero, Vector3.UnitX, Vector3.One, Vector3.One, Vector3.UnitY, Vector3.Zero };
        var vertices = positions.Select((p, i) => new Vertex(p, i < 3 ? Vector3.UnitZ : Vector3.UnitY,
            new Vector4(i), new Vector2(i))).ToArray();
        return new Mesh(vertices, [0, 1, 2, 3, 4, 5]);
    }

    [Fact]
    public void SharesPositionsWithoutChangingTriangleOrderOrColorIndices()
    {
        var mesh = SplitQuad();
        var result = GpuHost.PositionIndices(mesh);
        Assert.Equal(new uint[] { 0, 1, 2, 2, 4, 0 }, result.Data);
        Assert.Equal(new uint[] { 0, 1, 2, 3, 4, 5 }, mesh.Indices);
        for (int i = 0; i < result.Length; i++)
            Assert.Equal(mesh.Vertices[mesh.Indices[i]].Position, mesh.Vertices[result.Data![i]].Position);
        var variant = new Mesh(mesh.Vertices, mesh.Indices);
        Assert.Same(result, GpuHost.PositionIndices(variant));
        Assert.NotSame(result, GpuHost.PositionIndices(new Mesh(mesh.Vertices, [5, 4, 3])));
        mesh.MarkVerticesChanged();
        Assert.Same(mesh.IndexStore, GpuHost.PositionIndices(variant));
    }

    [Fact]
    public void SkipsMasksDisplacementAndMeshesWithoutEnoughSharedPositions()
    {
        var mesh = SplitQuad();
        var mask = new Mesh(mesh.Vertices, mesh.Indices) { Maps = new SurfaceMaps(Alpha: AlphaMode.Mask) };
        Assert.Same(mesh.IndexStore, GpuHost.PositionIndices(mask));
        const string v = "@vertex fn main() -> @builtin(position) vec4f { return vec4f(0.0); }";
        const string f = "@fragment fn main() -> @location(0) vec4f { return vec4f(1.0); }";
        var vertex = new SurfaceVertex("void vertex() {}", v, v, v, v, v, v, v);
        var shader = new SurfaceShader("moved", [], [], f, "void surface() {}", f, vertex);
        var moved = new Mesh(mesh.Vertices, mesh.Indices) { Shading = shader.CreateMaterial(new(Vector4.One, 0, 1)) };
        Assert.Same(mesh.IndexStore, GpuHost.PositionIndices(moved));
        var unique = mesh.Vertices.Select((v, i) => v with { Position = new Vector3(i) }).ToArray();
        Assert.Same(mesh.IndexStore, GpuHost.PositionIndices(new Mesh(unique, mesh.Indices)));
    }
}
