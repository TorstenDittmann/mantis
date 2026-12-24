using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class HairTests
{
    private static readonly PbrMaterial Brown = new(new(.2f, .1f, .05f, 1), 0, .3f);

    // Two squares of side 1 and 3 that face up, at x = 0 and x = 10.
    private static Mesh Squares()
    {
        var vertices = new List<Vertex>();
        foreach (var (x, size) in new[] { (0f, 1f), (10f, 3f) })
            foreach (var (u, v) in new[] { (0, 0), (0, 1), (1, 1), (1, 0) })
                vertices.Add(new(new(x + u * size, 0, v * size), Vector3.UnitY, Vector4.One, new(u, v)));
        return new([.. vertices], [0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7]);
    }

    private static HairStrand[] Straight(int count) =>
        [.. Enumerable.Range(0, count).Select(i => new HairStrand([new(i, 0, 0), new(i, 1, 0), new(i, 2, 0)], .1f))];

    [Fact]
    public void RootsSpreadEvenlyOverTheAreaAndRepeat()
    {
        var mesh = Squares();
        var roots = HairStrands.Scatter(mesh, 1000);
        Assert.Equal(1000, roots.Length);
        Assert.InRange(roots.Count(r => r.Position.X > 5), 899, 901);
        Assert.Equal(roots, HairStrands.Scatter(mesh, 1000));
        Assert.NotEqual(roots, HairStrands.Scatter(mesh, 1000, seed: 2));
        Assert.All(roots, r => Assert.True(Vector3.Distance(r.Normal, Vector3.UnitY) < 1e-5f && r.Random is >= 0 and < 1));

        // A density of zero on one square leaves it bald, and zero everywhere grows nothing.
        Assert.All(HairStrands.Scatter(mesh, 100, density: v => v.Position.X < 5 ? 1 : 0), r => Assert.True(r.Position.X < 5));
        Assert.Empty(HairStrands.Scatter(mesh, 100, density: _ => 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => HairStrands.Scatter(mesh, 100, density: _ => 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => HairStrands.Scatter(mesh, -1));
    }

    [Fact]
    public void StrandsBecomeClosedTubesThatTaper()
    {
        var mesh = HairStrands.Build(Straight(1), Brown);
        Assert.Equal(9, mesh.Vertices.Length);
        Assert.Equal(2 * 3 * 6, mesh.Indices.Length);
        Assert.Equal(new HairShading(.03f, 1, .035f, false), mesh.Material!.Value.Hair);
        foreach (var v in mesh.Vertices)
        {
            var axis = new Vector3(0, v.Position.Y, 0);
            float along = v.Position.Y / 2;
            Assert.Equal(along, v.UV.Y, 5);
            Assert.Equal(.05f * (1 - .75f * along * along), Vector3.Distance(v.Position, axis), 5);
            Assert.True(Vector3.Dot(v.Normal, v.Position - axis) > 0);
        }
        // Every triangle faces away from the strand.
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            Vertex a = mesh.Vertices[mesh.Indices[i]], b = mesh.Vertices[mesh.Indices[i + 1]], c = mesh.Vertices[mesh.Indices[i + 2]];
            Assert.True(Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position), a.Normal + b.Normal + c.Normal) > 0);
        }
    }

    [Fact]
    public void FewerStrandsGrowWiderAndEachShareContainsTheSmallerOnes()
    {
        var strands = Straight(200);
        static HashSet<int> Kept(Mesh mesh) => [.. mesh.Vertices.Select(v => (int)MathF.Round(v.Position.X))];
        Mesh half = HairStrands.Build(strands, Brown, keep: .5f, segments: 1), tenth = HairStrands.Build(strands, Brown, keep: .1f, segments: 1);
        Assert.InRange(Kept(half).Count, 98, 102);
        Assert.InRange(Kept(tenth).Count, 18, 22);
        Assert.Subset(Kept(half), Kept(tenth));
        Assert.Equal(6 * Kept(half).Count, half.Vertices.Length);
        // Ten times fewer hairs, each ten times as wide.
        Assert.Equal(.5f, Vector2.Distance(new(tenth.Vertices[0].Position.X, tenth.Vertices[0].Position.Z), new(MathF.Round(tenth.Vertices[0].Position.X), 0)), 4);

        foreach (float keep in new[] { 0, 1.1f, float.NaN })
            Assert.Throws<ArgumentOutOfRangeException>(() => HairStrands.Build(strands, Brown, keep));
        Assert.Throws<ArgumentOutOfRangeException>(() => HairStrands.Build(strands, Brown, sides: 2));
        Assert.Throws<ArgumentException>(() => HairStrands.Build([new([Vector3.Zero], .1f)], Brown));
        Assert.Throws<ArgumentException>(() => HairStrands.Build([new([Vector3.Zero, Vector3.UnitY], 0)], Brown));
    }

    [Fact]
    public void FurMapsTileAndKeepHeightInAlpha()
    {
        var map = FurShells.Map(64, 8);
        Assert.Equal(map.Pixels, FurShells.Map(64, 8).Pixels);
        var heights = map.Pixels.Where((_, i) => i % 4 == 3).ToArray();
        // 4^-1 between the hairs and close to 4^0 at the tips.
        Assert.Equal(64, heights.Min());
        Assert.True(heights.Max() > 200);
        Assert.Throws<ArgumentOutOfRangeException>(() => FurShells.Map(64, 40));
        Assert.Throws<ArgumentOutOfRangeException>(() => FurShells.Map(64, 8, 1.5f));
    }

    [Fact]
    public void FurRepeatsTheSkinInShellsAndSkipsBaldParts()
    {
        var skin = Squares();
        var map = FurShells.Map(64, 8);
        var fur = FurShells.Build(skin, Brown, map, .2f, tiling: 3, shells: 4);
        Assert.Equal(5 * skin.Vertices.Length, fur.Vertices.Length);
        Assert.Equal(5 * skin.Indices.Length, fur.Indices.Length);
        Assert.True(fur.Material!.Value.Hair!.Value.Upright);
        for (int k = 0; k <= 4; k++)
            for (int j = 0; j < skin.Vertices.Length; j++)
            {
                var v = fur.Vertices[k * skin.Vertices.Length + j];
                Assert.Equal(.05f * k, v.Position.Y, 5);
                Assert.Equal(skin.Vertices[j].UV * 3, v.UV);
                // Alpha times the map's 4^(height - 1) passes the cutoff where the hair is at least this tall.
                Assert.Equal(.25f, v.Color.W * MathF.Pow(4, k / 4f - 1), 5);
            }
        // The outermost shell comes first.
        Assert.True(fur.Indices.Take(skin.Indices.Length).All(i => i >= 4 * skin.Vertices.Length));

        var half = FurShells.Build(skin, Brown, map, .2f, shells: 4, cover: v => v.Position.X < 5 ? 1 : 0);
        Assert.Equal(fur.Indices.Length / 2, half.Indices.Length);
        var combed = FurShells.Build(skin, Brown, map, .2f, shells: 4, comb: _ => Vector3.UnitX);
        Assert.Equal(.2f, combed.Vertices[4 * skin.Vertices.Length].Position.X, 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => FurShells.Build(skin, Brown, map, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FurShells.Build(skin, Brown, map, 1, shells: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FurShells.Build(skin, Brown, map, 1, cover: _ => -1));
    }
}
