using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class IcosphereTests
{
    [Fact]
    public void SubdivisionsKeepFlatClosedFacesAtEveryLevel()
    {
        var ball = Solid.Icosphere(2, 3);
        Assert.True(ball.Closed);
        Assert.Same(ball.Mesh, ball.Details.Levels[0].Mesh);
        Assert.Equal([1280, 320, 80, 20], ball.Details.Levels.Select(l => l.Mesh.IndexCount / 3));
        Assert.Equal(SolidTests.Digest(ball), SolidTests.Digest(Solid.Icosphere(2, 3)));
        foreach (var level in ball.Details.Levels)
        {
            var mesh = level.Mesh;
            var edges = new HashSet<(Vector3, Vector3)>();
            for (int i = 0; i < mesh.IndexCount; i += 3)
            {
                var a = mesh.Vertices[mesh.Indices[i]];
                var b = mesh.Vertices[mesh.Indices[i + 1]];
                var c = mesh.Vertices[mesh.Indices[i + 2]];
                Assert.True(edges.Add((a.Position, b.Position)));
                Assert.True(edges.Add((b.Position, c.Position)));
                Assert.True(edges.Add((c.Position, a.Position)));
                Assert.InRange(a.Position.Length(), 1.99999f, 2.00001f);
                var face = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
                Assert.True(Vector3.Dot(face, a.Position) > 0);
                Assert.InRange(Vector3.Dot(Vector3.Normalize(face), a.Normal), .99999f, 1.00001f);
                Assert.Equal(a.Normal, b.Normal);
                Assert.Equal(a.Normal, c.Normal);
                var s = b.UV - a.UV;
                var t = c.UV - a.UV;
                Assert.Equal(-face.Length(), s.X * t.Y - t.X * s.Y, .00001f);
                var tangent = level.Tangents.Span[(int)mesh.Indices[i]];
                Assert.Equal(-1, tangent.W);
                Assert.Equal(s.X, Vector3.Dot(tangent.AsVector3(), b.Position - a.Position), .00001f);
            }
            foreach (var (a, b) in edges) Assert.Contains((b, a), edges);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    public void TheColliderFitsTheFinestFaces(int subdivisions)
    {
        var ball = Solid.Icosphere(.75f, subdivisions);
        var part = Assert.Single(ball.Collider());
        Assert.Equal(20 << (2 * subdivisions), ball.Mesh.IndexCount / 3);
        if (subdivisions <= 1)
        {
            Assert.NotNull(part.Hull);
            Assert.Equal(ball.Mesh.IndexCount / 3, part.Hull.FaceCount);
            Assert.True(ball.Mesh.Vertices.Select(v => v.Position).ToHashSet().SetEquals(part.Hull.Points.ToArray()));
        }
        else
        {
            Assert.Equal(.75f, part.Radius);
            float gap = part.Radius - ball.Mesh.Vertices.Min(v => Vector3.Dot(v.Position, v.Normal));
            Assert.InRange(ball.ColliderError, gap, gap + .00031f);
        }
    }

    [Fact]
    public void StartsWithTwentyFacesAndBoundsTheCost()
    {
        Assert.Equal(20, Assert.Single(Solid.Icosphere(1).Details.Levels).Mesh.IndexCount / 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Icosphere(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Icosphere(float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Icosphere(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solid.Icosphere(1, 7));
    }
}
