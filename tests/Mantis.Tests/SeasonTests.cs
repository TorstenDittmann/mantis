using System.Numerics;
using Mantis.Core;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SeasonTests
{
    private static readonly Vector3 Autumn = new(3, 1, .5f);

    [Fact]
    public void LeavesSproutTurnAndFallOnceAYearWithoutJumps()
    {
        PlantSeason At(double year) => Season.After(year, 0).At(new(3, 0, 4));
        Assert.Equal(new PlantSeason(1, 0, 0, .35f), At(.35));
        Assert.Equal((0f, 1f), (At(.8).Leaves, At(.8).Turned));
        Assert.Equal((0f, 0f), (At(.03).Leaves, At(.03).Turned));
        Assert.InRange(At(.66).Leaves, .4f, .6f);
        // The color shows before the leaves go, and only green ones sprout.
        Assert.Equal((1f, 1f), (At(.6).Leaves, MathF.Round(At(.62).Turned, 3)));
        var last = At(0);
        for (int i = 1; i <= 4000; i++)
        {
            var now = At(i / 2000.0);
            Assert.InRange(MathF.Abs(now.Leaves - last.Leaves), 0, .02f);
            Assert.InRange(MathF.Abs(now.Turned - last.Turned), 0, .02f);
            // The switch to young leaves hides behind the autumn color.
            Assert.InRange(Vector3.Distance(now.Tint(-1, Autumn), last.Tint(-1, Autumn)), 0, .1f);
            Assert.InRange(Vector3.Distance(now.Tint(.2f, Autumn), last.Tint(.2f, Autumn)), 0, .1f);
            last = now;
        }
    }

    [Fact]
    public void PlantsKeepTheirOwnDatesWithinTheSpread()
    {
        var season = Season.After(.65, .03f);
        var dates = Enumerable.Range(0, 400).Select(i => season.At(new(i % 20 * 3 - 30, 0, i / 20 * 3 - 30))).ToArray();
        Assert.All(dates, d => Assert.InRange(d.Year, .62f - 1e-5f, .68f + 1e-5f));
        Assert.True(dates.Max(d => d.Year) - dates.Min(d => d.Year) > .055f);
        Assert.InRange(dates.Average(d => d.Year), .645f, .655f);
        Assert.Equal(season.At(new(3, 0, 4)), season.At(new(3, 9, 4)));
        // An early plant can already be in the next year.
        Assert.Contains(Enumerable.Range(0, 50).Select(i => Season.After(.999, .03f).At(new(i, 0, 0)).Year), y => y < .1f);
    }

    [Fact]
    public void CalendarsAndTheSkyAgree()
    {
        Assert.Equal(0, Season.OnDay(80).Year, 5);
        Assert.Equal(.5f, Season.OnDay(80, south: true).Year, 5);
        Assert.Equal(.25f, Season.OnDay(172).Year, .01f);
        Assert.Equal(Season.OnDay(80).Year, Season.OnDay(80 + 3 * 365.2422).Year, 4);
        Assert.InRange(Season.After(-1e-12).Year, 0, .9999999f);
        Assert.Equal(Season.OnDay(182, spread: .01f), new DaySky(new() { DayOfYear = 172 }).Season(240, .01f));
        Assert.Equal(.5f, new DaySky(new() { DayOfYear = 80, Latitude = -30 }).Season(0).Year, 5);
        Assert.Throws<ArgumentOutOfRangeException>(() => Season.After(double.NaN));
    }

    [Fact]
    public void AShareOfTheLeavesHangsAndThoseThatFallFirstTurnFirst()
    {
        var half = new PlantSeason(.5f, .5f, 0, .6f);
        Assert.Equal(500, Enumerable.Range(0, 1000).Count(i => half.Keeps((i + .5f) / 1000)));
        Assert.True(new PlantSeason(1, 0, 0, 0).Keeps(1) && !new PlantSeason(0, 0, 0, 0).Keeps(0));
        Assert.True(new PlantSeason(0, 1, 0, 0).Keeps(-1));
        Assert.True(half.Tint(1, Autumn).X > half.Tint(0, Autumn).X);
        foreach (float order in (float[])[-1, 0, .5f, 1])
        {
            Assert.Equal(Vector3.One, new PlantSeason(1, 0, 0, 0).Tint(order, Autumn));
            Assert.Equal(Autumn, new PlantSeason(1, 1, 1, 0).Tint(order, Autumn));
        }
    }

    [Fact]
    public void EachLeafOfAMeshGetsOnePlaceInTheOrder()
    {
        // Two hundred quads. Every second one repeats its corners instead of sharing them.
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var leaf = new List<int>();
        for (int i = 0; i < 200; i++)
        {
            uint first = (uint)vertices.Count;
            Vector3 a = new(i, 0, 0), b = new(i + .5f, 0, 0), c = new(i + .5f, 1, 0), d = new(i, 1, 0);
            Vector3[] corners = i % 2 == 0 ? [a, b, c, d] : [a, b, c, a, c, d];
            vertices.AddRange(corners.Select(p => new Vertex(p, Vector3.UnitZ, Vector4.One, default)));
            leaf.AddRange(corners.Select(_ => i));
            indices.AddRange(i % 2 == 0 ? [first, first + 1, first + 2, first, first + 2, first + 3] : [first, first + 1, first + 2, first + 3, first + 4, first + 5]);
        }
        Vertex[] mesh = [.. vertices];
        uint[] triangles = [.. indices];
        var order = LeafOrder.Of(mesh, triangles);
        var perLeaf = order.Zip(leaf).GroupBy(p => p.Second).Select(g => g.Select(p => p.First).Distinct().Single()).ToArray();
        Assert.Equal(200, perLeaf.Distinct().Count());
        Assert.All(perLeaf, o => Assert.InRange(o, 0, 1));
        // Half of the year's leaves come from both ends of the row.
        Assert.InRange(perLeaf.Take(100).Count(o => o < .5f), 35, 65);
        Assert.Equal(order, LeafOrder.Of(mesh, triangles));
        Assert.Empty(LeafOrder.Of([], []));
    }

    [Fact]
    public void ScenesPassTheSeasonAndRejectInvalidOnes()
    {
        var buffer = new WindBuffer();
        buffer.Update(new Scene { Season = Season.After(.4, .05f), PlantContacts = [new(Vector3.One, 1, 1)] });
        Assert.Equal(new Vector4(1, .4f, .05f, 1), buffer.Data[2]);
        buffer.Submitted();
        buffer.Update(new Scene());
        Assert.Equal(Vector4.Zero, buffer.Data[2]);
        Assert.Equal(.4f, buffer.Data[WindBuffer.Frame + 2].Y);
        RenderGraph.ForScene(new() { Season = Season.After(.4) });
        foreach (var bad in new Season[] { new() { Year = 1 }, new() { Year = float.NaN }, new() { Spread = .2f }, new() { Spread = -1 } })
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(new() { Season = bad }));
        // A shadow without a vertex function does not depend on the season.
        Assert.Equal(0, GpuHost.CasterSeason(new() { Season = Season.After(.4) }, null));
    }
}
