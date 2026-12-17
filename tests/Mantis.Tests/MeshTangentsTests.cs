using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class MeshTangentsTests
{
    private static Vertex V(float x, float y, float u, float v) =>
        new(new(x, y, 0), Vector3.UnitZ, new(x, y, .5f, 1), new(u, v));

    // Left and right halves share the vertical edge. U increases away from the edge on both halves.
    private static Mesh Mirror() => new(
        [V(0, 0, 0, 0), V(1, 0, 1, 0), V(0, 1, 0, 1), V(-1, 0, 1, 0), V(-1, 1, 1, 1)],
        [0, 1, 2, 0, 2, 3, 2, 4, 3])
    {
        Uv1 = [new(.5f, 0), new(1, 0), new(.5f, 1), new(0, 0), new(0, 1)],
        Material = new(Vector4.One, .25f, .6f),
        Maps = new(Normal: new(Atlas.White))
    };

    private static void CheckFrames(Mesh mesh, Vector4[] frames)
    {
        Assert.Equal(mesh.Vertices.Length, frames.Length);
        for (int i = 0; i < frames.Length; i++)
        {
            var n = mesh.Vertices[i].Normal;
            var t = frames[i].AsVector3();
            Assert.NotEqual(default, n);
            Assert.Equal(1f, t.Length(), 5);
            Assert.Equal(0f, Vector3.Dot(n, t), 5);
            Assert.Equal(1f, MathF.Abs(frames[i].W));
        }
    }

    [Fact]
    public void SplitsOnlyConflictingCornersAndReusesTheirCopies()
    {
        var source = Mirror();
        var (mesh, frames) = MeshTangents.Generate(source);
        CheckFrames(mesh, frames);
        Assert.Equal(new uint[] { 0, 1, 2, 5, 6, 3, 6, 4, 3 }, mesh.Indices);
        Assert.Equal(new uint[] { 0, 1, 2, 0, 2, 3, 2, 4, 3 }, source.Indices);
        Assert.Equal(5, source.Vertices.Length);
        Assert.Equal(5, source.Uv1!.Length);
        Assert.Equal(7, mesh.Vertices.Length);
        Assert.Equal(7, mesh.Uv1!.Length);
        Assert.Same(source.Maps, mesh.Maps);
        Assert.Equal(source.Material, mesh.Material);
        Assert.Equal(source.Surface, mesh.Surface);
        for (int i = 0; i < source.Indices.Length; i++)
        {
            uint oldIndex = source.Indices[i], newIndex = mesh.Indices[i];
            Assert.Equal(source.Vertices[oldIndex], mesh.Vertices[newIndex]);
            Assert.Equal(source.Uv1[oldIndex], mesh.Uv1[newIndex]);
            var frame = frames[newIndex];
            int sign = i < 3 ? 1 : -1;
            Assert.Equal(new Vector4(sign, 0, 0, sign), frame);
            Assert.Equal(sign * Vector3.UnitX, MeshTangents.Apply(Vector3.UnitZ, frame, Vector3.UnitX));
            Assert.Equal(Vector3.UnitY, MeshTangents.Apply(Vector3.UnitZ, frame, Vector3.UnitY));
        }
        var second = MeshTangents.Generate(mesh);
        Assert.Same(mesh, second.Mesh);
        Assert.Equal(frames, second.Tangents);
    }

    [Fact]
    public void SecondaryUvSetAndReversedWindingDoNotCreateSpuriousSeams()
    {
        var source = Mirror();
        Array.Reverse(source.Indices, 3, 3);
        var (mesh, frames) = MeshTangents.Generate(source, 1);
        Assert.Same(source, mesh);
        Assert.All(frames, t => Assert.Equal(new Vector4(1, 0, 0, 1), t));
    }

    [Fact]
    public void ContributionsAreWeightedByCornerAngle()
    {
        // At the shared origin, +X covers 90 degrees and +Y covers 45 degrees.
        var source = new Mesh([V(0, 0, 0, 0), V(1, 0, 1, 0), V(0, 1, 0, 1),
            V(0, 1, 1, 0), V(-1, 1, 1, 1)], [0, 1, 2, 0, 3, 4]);
        var (mesh, frames) = MeshTangents.Generate(source);
        CheckFrames(mesh, frames);
        Assert.Same(source, mesh);
        Assert.True(Vector3.Distance(Vector3.Normalize(new(2, 1, 0)), frames[0].AsVector3()) < 1e-6f);
    }

    [Fact]
    public void RepairsOnlyMissingNormalsWithoutMutatingTheSource()
    {
        var a = new Vertex(Vector3.Zero, default, Vector4.One, default);
        var b = a with { Position = Vector3.UnitZ, UV = Vector2.UnitX };
        var c = a with { Position = Vector3.UnitX, UV = Vector2.UnitY, Normal = 2 * Vector3.UnitY };
        var source = new Mesh([a, b, c, a], [0, 1, 2]) { Surface = Surface.Wood };
        var (mesh, frames) = MeshTangents.Generate(source);
        CheckFrames(mesh, frames);
        Assert.Equal(Surface.Wood, mesh.Surface);
        Assert.Equal(default, source.Vertices[0].Normal);
        Assert.Equal(Vector3.UnitY, mesh.Vertices[0].Normal);
        Assert.Equal(Vector3.UnitY, mesh.Vertices[1].Normal);
        Assert.Equal(c, mesh.Vertices[2]);
        Assert.Equal(Vector3.UnitZ, mesh.Vertices[3].Normal);
        Assert.Equal(new Vector4(0, 0, 1, 1), frames[0]);
        Assert.Equal(Vector3.UnitY, MeshTangents.Apply(c.Normal, frames[2], Vector3.UnitZ));
        Assert.Equal(Vector3.UnitX, MeshTangents.Apply(c.Normal, frames[2], Vector3.UnitY));
    }

    [Fact]
    public void OpposingFacesUseFirstValidNormalWhenTheirSumCancels()
    {
        var a = new Vertex(Vector3.Zero, default, Vector4.One, default);
        var b = a with { Position = Vector3.UnitZ, UV = Vector2.UnitX };
        var c = a with { Position = Vector3.UnitX, UV = Vector2.UnitY };
        var source = new Mesh([a, b, c], [0, 1, 2, 2, 1, 0]);
        var (mesh, frames) = MeshTangents.Generate(source);
        Assert.Equal(3, mesh.Vertices.Length);
        Assert.All(mesh.Vertices, v => Assert.Equal(Vector3.UnitY, v.Normal));
        Assert.All(frames, t => Assert.Equal(new Vector4(0, 0, 1, 1), t));
    }

    [Fact]
    public void DegenerateFacesDoNotInfluenceValidNeighbours()
    {
        var tilted = Vector3.Normalize(new Vector3(.7f, .6f, .5f));
        var source = new Mesh([V(0, 0, 0, 0), V(1, 0, -1, 0), V(0, 1, 0, 1),
            V(-1, 0, 0, 0) with { Normal = tilted }, V(-2, 0, 0, -1) with { Normal = Vector3.UnitX }],
            [0, 2, 3, 0, 3, 4, 0, 1, 2]);
        var (mesh, frames) = MeshTangents.Generate(source);
        CheckFrames(mesh, frames);
        Assert.Same(source, mesh);
        Assert.Equal(new Vector4(-1, 0, 0, -1), frames[0]);
        Assert.Equal(1f, frames[3].W);
        Assert.Equal(frames, MeshTangents.Generate(source).Tangents);
    }

    [Fact]
    public void CancellingContributionsProduceAnOrthonormalFrame()
    {
        var mesh = new Mesh([V(0, 0, 0, 0), V(1, 0, 0, 1), V(0, 1, 1, 0),
            V(-1, 0, 0, 1), V(0, -1, 1, 0)], [0, 1, 2, 0, 3, 4]);
        var result = MeshTangents.Generate(mesh);
        Assert.Same(mesh, result.Mesh);
        CheckFrames(mesh, result.Tangents);
        Assert.Equal(new Vector4(1, 0, 0, -1), result.Tangents[0]);
    }

    [Theory]
    [InlineData(float.Epsilon)]
    [InlineData(float.MaxValue)]
    public void ScaleDoesNotChangeOrientation(float scale)
    {
        var mesh = new Mesh([V(-scale, 0, 0, -scale), V(scale, 0, 0, scale), V(0, scale, scale, 0)], [0, 1, 2]);
        var result = MeshTangents.Generate(mesh);
        Assert.All(result.Tangents, frame => Assert.Equal(new Vector4(0, 1, 0, -1), frame));
    }

    [Fact]
    public void RejectsInvalidInputBeforeGeneratingFrames()
    {
        var v = V(0, 0, 0, 0);
        Assert.Throws<ArgumentNullException>(() => MeshTangents.Generate(null!));
        Assert.Throws<ArgumentException>(() => MeshTangents.Generate(new([v], [0, 0, uint.MaxValue])));
        Assert.Throws<ArgumentException>(() => MeshTangents.Generate(new([v], [0, 0])));
        Assert.Throws<ArgumentException>(() => MeshTangents.Generate(new([v], [0, 0, 0]) { Uv1 = [] }));
        Assert.Throws<ArgumentException>(() => MeshTangents.Generate(new([v], [0, 0, 0]), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeshTangents.Generate(Mirror(), -1));
        Assert.Throws<ArgumentException>(() => MeshTangents.Generate(new([V(float.NaN, 0, 0, 0)], [0, 0, 0])));
        Assert.Throws<ArgumentException>(() => MeshTangents.Generate(new([V(0, 0, 0, float.PositiveInfinity)], [0, 0, 0])));
    }

    [Fact]
    public void CancellationPreservesSource()
    {
        var source = Mirror();
        var token = new CancellationToken(canceled: true);
        var ex = Assert.Throws<OperationCanceledException>(() => MeshTangents.Generate(source, 0, token));
        Assert.Equal(token, ex.CancellationToken);
        Assert.Equal(Mirror().Indices, source.Indices);
    }
}
