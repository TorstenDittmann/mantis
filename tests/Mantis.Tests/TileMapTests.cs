using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public sealed class TileMapTests
{
    [Fact]
    public void AnEmptyCellIsTheDefault()
    {
        var layer = new TileLayer("a", 3, 2, 16, 16, -1, -1);
        Assert.Equal(default, layer[0, 0]);
        Assert.True(layer[50, 50].IsEmpty);
        Assert.Equal(-1, layer[0, 0].Id);
        ulong before = layer.Revision;
        layer[-1, -1] = new(0, TileFlip.X | TileFlip.Diagonal);
        Assert.Equal(new Tile(0, TileFlip.X | TileFlip.Diagonal), layer[-1, -1]);
        Assert.True(layer.Revision > before);
        var saved = layer.Capture();
        layer[-1, -1] = default;
        layer.Restore(saved);
        Assert.Equal(0, layer[-1, -1].Id);
        Assert.Throws<ArgumentOutOfRangeException>(() => layer[2, 0] = new(1));
        Assert.Equal((-1, 0), layer.CellAt(new(-.5f, 3)));
    }

    [Fact]
    public void NeighborsMergeIntoOneOutline()
    {
        var edges = World2DTests.Level("    ", " ## ", " ## ", "    ").Edges.ToArray();
        Assert.Equal(4, edges.Length);
        Assert.Contains(edges, e => e is { Normal: { X: 0, Y: -1 }, A: { X: 16, Y: 16 }, B: { X: 48, Y: 16 } });
        // A ramp joins the floor beside it without the wall between them.
        edges = World2DTests.Level("  /#", "####").Edges.ToArray();
        Assert.Equal(6, edges.Length);
        Assert.DoesNotContain(edges, e => e.A.X == 48 && e.B.X == 48);
        // Every outline closes: ends and starts are the same points.
        Assert.Equal(edges.Select(e => e.A).OrderBy(p => (p.X, p.Y)), edges.Select(e => e.B).OrderBy(p => (p.X, p.Y)));
        edges = World2DTests.Level("---#").Edges.ToArray();
        Assert.Equal(1, edges.Count(e => e.Ledge));
    }

    [Fact]
    public void TheOutlineMatchesTheCellsOnARandomMap()
    {
        var random = new SeededRandom(9);
        var rows = Enumerable.Range(0, 24).Select(_ => string.Concat(Enumerable.Range(0, 24).Select(_ => random.Value() < .45f ? '#' : ' '))).ToArray();
        var tiles = World2DTests.Level(rows);
        // Cast through the middle of each row: solid and open must alternate where the outline is crossed.
        for (int y = 0; y < 24; y++)
        {
            float at = y * 16 + 8;
            bool Inside(int x) => tiles.Edges.ToArray().Count(e => e.Normal.Y == 0 && e.A.X <= x * 16 && MathF.Min(e.A.Y, e.B.Y) < at && MathF.Max(e.A.Y, e.B.Y) > at) % 2 == 1;
            for (int x = 0; x < 24; x++) Assert.Equal(rows[y][x] == '#', Inside(x));
        }
    }

    [Theory]
    [InlineData(TileFlip.X, 1, -1)]
    [InlineData(TileFlip.Y, -1, 1)]
    [InlineData(TileFlip.X | TileFlip.Diagonal, 1, -1)]
    [InlineData(TileFlip.X | TileFlip.Y, 1, 1)]
    public void ShapesTurnWithTheirTiles(TileFlip flip, int x, int y)
    {
        // The slope of a ramp up faces the top left.
        var shape = TileShape.RampUp.Flipped(flip);
        var slope = Assert.Single(new TileCollider(0, 0, 1, 1, 16, 16, (_, _) => shape).Edges.ToArray(), e => e.Normal.X != 0 && e.Normal.Y != 0);
        Assert.Equal((x, y), (MathF.Sign(slope.Normal.X), MathF.Sign(slope.Normal.Y)));
    }

    [Fact]
    public void EdgesFollowTheNeighbors()
    {
        // Tile n of an edge set stands for the sides n: 1 north, 2 east, 4 south, 8 west.
        var auto = AutoTile.FromEdges(0);
        var layer = new TileLayer("a", 5, 5, 8, 8);
        auto.Fill(layer, (x, y) => x is >= 1 and <= 3 && y is >= 1 and <= 3);
        Assert.Equal(15, layer[2, 2].Id);
        Assert.Equal(2 + 4, layer[1, 1].Id);
        Assert.Equal(2 + 4 + 8, layer[2, 1].Id);
        Assert.True(layer[0, 0].IsEmpty);
        auto.Set(layer, 2, 2, false);
        Assert.Equal(2 + 8, layer[2, 1].Id);
        Assert.Equal(1 + 4, layer[1, 2].Id);
        Assert.True(layer[2, 2].IsEmpty);
    }

    [Fact]
    public void ABlobSetHasATileForEveryNeighborhood()
    {
        var auto = AutoTile.FromBlob(100);
        var used = new HashSet<int>();
        for (int sides = 0; sides < 256; sides++) used.Add(auto.Pick((TileSides)sides, 0, 0));
        Assert.Equal(47, used.Count);
        Assert.Equal((100, 146), (used.Min(), used.Max()));
        // A corner counts only where both of its sides are there.
        Assert.Equal(auto.Pick(TileSides.North, 0, 0), auto.Pick(TileSides.North | TileSides.SouthEast, 0, 0));
        Assert.NotEqual(auto.Pick(TileSides.North | TileSides.East, 0, 0), auto.Pick(TileSides.North | TileSides.East | TileSides.NorthEast, 0, 0));
    }
}
