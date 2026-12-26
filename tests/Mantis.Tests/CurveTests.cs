using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class CurveTests
{
    [Fact]
    public void DistancesMeasureTheCurve()
    {
        var line = Curve.Line(new(1, 2, 3), new(1, 2, -7));
        Assert.Equal(10, line.Length, 5);
        Assert.Equal(new Vector3(1, 2, 0), line.At(3).Position, Near);
        var circle = Curve.Circle(2, new(1, 0, 0));
        Assert.Equal(4 * MathF.PI, circle.Length, 3);
        Assert.Equal(new Vector3(3, 0, 0), circle.At(circle.Length / 4).Position, Near);
        Assert.Equal(circle.At(1).Position, circle.At(1 + circle.Length).Position, Near);
        var coil = Curve.Helix(1, 3, 2);
        Assert.Equal(MathF.Sqrt(16 * MathF.PI * MathF.PI + 9), coil.Length, 3);
        Assert.Equal(1.5f, coil.At(coil.Length / 2).Position.Y, 4);
    }

    private static readonly EqualityComparer<Vector3> Near = EqualityComparer<Vector3>.Create((a, b) => (a - b).Length() < 1e-3f);

    [Fact]
    public void EqualDistancesAreEquallyFarApart()
    {
        var curve = Curve.Through([new(0, 0, 0), new(.2f, 0, 0), new(5, 1, 0), new(5, 3, 4)]);
        float step = curve.Length / 500;
        for (int i = 0; i < 500; i++)
            Assert.InRange((curve.At((i + 1) * step).Position - curve.At(i * step).Position).Length(), step * .95f, step * 1.001f);
    }

    [Theory, InlineData(false, false), InlineData(true, false), InlineData(false, true), InlineData(true, true)]
    public void ThroughMeetsEveryPointWithSteadyFrames(bool closed, bool upright)
    {
        Vector3[] points = [new(0, 0, 0), new(2, 1, -1), new(3, 0, -4), new(-1, 2, -5), new(-3, 1, -2)];
        var curve = Curve.Through(points, closed);
        if (upright) curve = curve.WithUp(Vector3.UnitY);
        foreach (var p in points) Assert.True((curve.At(curve.Nearest(p)).Position - p).Length() < 1e-3f);
        var before = curve.At(closed ? curve.Length - .01f : 0);
        for (float d = 0; d <= curve.Length; d += .01f)
        {
            var at = curve.At(d);
            Assert.InRange(at.Tangent.Length(), .9999f, 1.0001f);
            Assert.InRange(at.Up.Length(), .9999f, 1.0001f);
            Assert.InRange(Vector3.Dot(at.Up, at.Tangent), -1e-4f, 1e-4f);
            Assert.True((Vector3.Cross(at.Tangent, at.Up) - at.Side).Length() < 1e-4f);
            Assert.True(Vector3.Dot(at.Up, before.Up) > .99f && Vector3.Dot(at.Tangent, before.Tangent) > .99f, $"Jump at {d}");
            if (upright) Assert.True(at.Up.Y > 0 && MathF.Abs(at.Side.Y) < 1e-4f);
            before = at;
        }
    }

    [Fact]
    public void NearestFindsTheClosestPlace()
    {
        var curve = Curve.Helix(2, 5, 2);
        for (int i = 0; i < 50; i++)
        {
            var p = new Vector3(i * .11f - 2.5f, i * .1f, i * .07f - 2);
            float found = (curve.At(curve.Nearest(p)).Position - p).Length(), best = float.PositiveInfinity;
            for (int k = 0; k <= 4000; k++) best = MathF.Min(best, (curve.At(k * curve.Length / 4000).Position - p).Length());
            Assert.True(found <= best + 1e-3f, $"{found} against {best}");
        }
    }

    [Fact]
    public void NearestKeepsTheFirstVisitAndChecksPiecesWhoseKnotsAreFarAway()
    {
        // The middle of a long piece is much nearer than either endpoint.
        var path = Curve.Through([new(-80, 0, 0), new(80, 0, 0), new(80, 0, 1)]);
        var here = path.At(path.Length * .5f).Position;
        Assert.Equal(here, path.At(path.Nearest(here)).Position, Near);
        var crossing = Curve.Through([new(-4, 0, 0), new(0, 0, 0), new(3, 0, 0), new(3, 0, 3),
            new(0, 0, 3), new(0, 0, 0), new(0, 0, -4)]);
        float first = crossing.Nearest(Vector3.Zero);
        Assert.InRange(first, 3.99f, 4.01f);
        Assert.Equal(Vector3.Zero, crossing.At(first).Position, Near);
        var longPath = Curve.Through([.. Enumerable.Range(0, 257).Select(i => new Vector3(i, 0, i % 7))]);
        foreach (int i in new[] { 0, 2, 91, 243, 256 })
        {
            var p = new Vector3(i, 0, i % 7);
            Assert.Equal(p, longPath.At(longPath.Nearest(p)).Position, Near);
        }
    }

    [Fact]
    public void ThenJoinsSmoothCurvesOnly()
    {
        var line = Curve.Line(new(-3, 0, 2), new(0, 0, 2));
        var both = line.Then(Curve.Helix(2, -.2f, 1));
        Assert.Equal(3 + Curve.Helix(2, -.2f, 1).Length, both.Length, 3);
        Assert.Throws<ArgumentException>(() => line.Then(Curve.Line(new(0, 0, 2), new(0, 0, 5))));
        Assert.Throws<ArgumentException>(() => line.Then(Curve.Line(new(1, 0, 2), new(5, 0, 2))));
        Assert.Throws<ArgumentException>(() => line.Then(Curve.Circle(2)));
    }

    [Fact]
    public void BadCurvesAreRejected()
    {
        Assert.Throws<ArgumentException>(() => Curve.Line(Vector3.One, Vector3.One));
        Assert.Throws<ArgumentException>(() => Curve.Through([Vector3.One, Vector3.One, Vector3.Zero]));
        Assert.Throws<ArgumentException>(() => Curve.Through([Vector3.One, new(float.NaN)]));
        Assert.Throws<ArgumentException>(() => Curve.Bezier(default, Vector3.UnitX, Vector3.UnitY));
        Assert.Throws<ArgumentException>(() => Curve.Line(default, Vector3.UnitY).WithUp(Vector3.UnitY));
    }
}
