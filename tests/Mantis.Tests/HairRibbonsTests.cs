using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class HairRibbonsTests
{
    private const int Guides = 3, Points = 5, Ribbons = 4;
    private static readonly PbrMaterial Look = new(Vector4.One, 0, .5f);
    private static readonly ShaderMaterial Shader = new SurfaceShader("hair", [], [], "@fragment fn main() {}", "g").CreateMaterial(Look);

    private static RibbonPoint Shape(int guide, int ribbon, int point)
    {
        var side = Vector3.Normalize(new Vector3(MathF.Sin(guide + ribbon), .2f, MathF.Cos(guide + ribbon)));
        return new(side * .1f, side, .02f, new(ribbon, point))
        {
            First = new(side * .03f, 400 * ribbon + point), Second = new(new(.05f * point, 0, 0), guide)
        };
    }

    private static HairRibbons Make(ShaderMaterial? shading = null) => new(Guides, Points, Ribbons, Look, Shape, shading);

    private static Vector3[] Curve(float bend) => [.. Enumerable.Range(0, Guides * Points)
        .Select(i => new Vector3(i / Points, -.3f * (i % Points), bend * (i % Points) * (i % Points)))];

    private static readonly Matrix4x4 Place = Matrix4x4.CreateScale(2) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(3, 4, 5);

    [Fact]
    public void RibbonsFollowTheirGuidesAndBothWaves()
    {
        var hair = Make(Shader);
        var points = Curve(.1f);
        hair.Pose(points, Place, 1.3f, -2.1f);
        var built = hair.Mesh.Skin!.Deformed();
        Assert.Equal(Guides * Points * Ribbons * 2, built.Length);
        for (int g = 0, i = 0; g < Guides; g++)
            for (int r = 0; r < Ribbons; r++)
                for (int p = 0; p < Points; p++)
                    for (int edge = -1; edge <= 1; edge += 2, i++)
                    {
                        var shape = Shape(g, r, p);
                        int at = g * Points + p;
                        var expected = points[at] + shape.Offset + edge * shape.HalfWidth * shape.Side
                            + shape.First.Reach * (float)Math.Sin((double)shape.First.Phase + 1.3f) + shape.Second.Reach * MathF.Sin(shape.Second.Phase - 2.1f);
                        Assert.True(Vector3.Distance(Vector3.Transform(expected, Place), built[i].Position) < 1e-4f);
                        var along = points[at + (p < Points - 1 ? 1 : 0)] - points[at - (p > 0 ? 1 : 0)];
                        var way = Vector3.Normalize(Vector3.TransformNormal(along, Place));
                        Assert.True(Vector3.Distance(way, new(built[i].Color.X, built[i].Color.Y, built[i].Color.Z)) < 1e-3f);
                        Assert.Equal(1, built[i].Normal.Length(), 4);
                        Assert.Equal(0, Vector3.Dot(built[i].Normal, way), 3);
                        Assert.Equal(shape.UV, built[i].UV);
                    }
    }

    [Fact]
    public void APoseUploadsItsPointsAndOnlyWhenSomethingChanged()
    {
        var hair = Make();
        var skin = hair.Mesh.Skin!;
        ulong revision = skin.Revision;
        hair.Pose(Curve(.1f), Place, 1, 2);
        Assert.Equal(++revision, skin.Revision);
        hair.Pose(Curve(.1f), Place, 1, 2);
        Assert.Equal(revision, skin.Revision);
        hair.Pose(Curve(.1f), Place, 1, 2.5f);
        Assert.Equal(++revision, skin.Revision);
        hair.Pose(Curve(.2f), Place, 1, 2.5f);
        Assert.Equal(++revision, skin.Revision);
        hair.Pose(Curve(.2f), Matrix4x4.Identity, 1, 2.5f);
        Assert.Equal(++revision, skin.Revision);
        Assert.Equal((2 + 4) * 64, hair.PoseBytes);
        Assert.Equal(hair.PoseBytes, skin.Palette.Length * 64);
    }

    [Fact]
    public void BoundsHoldEveryVertex()
    {
        var hair = Make();
        for (int i = 0; i < 20; i++)
        {
            hair.Pose(Curve(.02f * i), Place, i, 1.7f * i);
            var skin = hair.Mesh.Skin!;
            foreach (var v in skin.Deformed())
            {
                Assert.Equal(skin.Min, Vector3.Min(skin.Min, v.Position));
                Assert.Equal(skin.Max, Vector3.Max(skin.Max, v.Position));
            }
        }
    }

    [Fact]
    public void TheCpuReferenceFollowsThePoseAndAMaterialKeepsItsColor()
    {
        var hair = Make();
        hair.Pose(Curve(.1f), Place);
        var mesh = hair.Expand();
        ulong revision = mesh.VertexRevision;
        Assert.Null(mesh.Skin);
        Assert.Equal(Look, mesh.Material);
        Assert.All(mesh.Vertices, v => Assert.Equal(Vector4.One, v.Color));
        Assert.Same(mesh, hair.Expand());
        Assert.Equal(revision, mesh.VertexRevision);
        var before = mesh.Vertices.ToArray();
        hair.Pose(Curve(.3f), Place);
        Assert.Same(mesh, hair.Expand());
        Assert.NotEqual(revision, mesh.VertexRevision);
        Assert.NotEqual(before, mesh.Vertices);
        Assert.Equal(hair.Mesh.Skin!.Deformed(), mesh.Vertices);
    }

    [Fact]
    public void BadHairIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HairRibbons(0, 5, 1, Look, Shape));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HairRibbons(1, 1, 1, Look, Shape));
        Assert.Throws<ArgumentException>(() => new HairRibbons(1, 2, 1, Look, (_, _, _) => new(new(float.NaN), default, 0, default)));
        var hair = Make();
        Assert.Throws<ArgumentException>(() => hair.Pose(new Vector3[3], Place));
        Assert.Throws<ArgumentException>(() => hair.Pose(Curve(float.NaN), Place));
        Assert.Throws<ArgumentException>(() => hair.Pose(Curve(0), Place, float.PositiveInfinity));
    }
}
