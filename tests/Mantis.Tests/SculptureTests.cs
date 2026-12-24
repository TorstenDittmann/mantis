using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// Distances, limits and simplified copies of sculptures.
public class SculptureTests
{
    [Fact]
    public void ShapesMeasureTheDistanceToTheirSurface()
    {
        void Near(float expected, Sculpture shape, Vector3 at) => Assert.Equal(expected, shape.Distance(at), 1e-5f);
        Near(1, Sculpture.Sphere(2), new(0, 3, 0));
        Near(-.5f, Sculpture.Box(new(2, 4, 6)), new(.5f, 0, 0));
        Near(5, Sculpture.Box(new(2, 2, 2)), new(4, 5, 0));
        Near(1, Sculpture.Cylinder(1, 4), new(0, 3, 0));
        Near(2, Sculpture.Cylinder(1, 4, .5f), new(3, 0, 0));
        Near(0, Sculpture.Torus(3, .5f), new(0, .5f, 3));
        Near(.5f, Sculpture.Capsule(new(0, 0, 0), new(4, 0, 0), 1, .5f), new(4, 1, 0));
        Near(2, Sculpture.Below(3), new(7, 5, 1));
        Near(-1, Sculpture.Sphere(1).Move(new(5, 0, 0)), new(5, 0, 0));
        Near(0, Sculpture.Box(new(2, 4, 2)).Turn(new(0, 0, MathF.Sqrt(.5f), MathF.Sqrt(.5f))), new(2, 0, 0));
        Near(0, Sculpture.Sphere(1).Stretch(new(3, 1, 1)), new(3, 0, 0));
        Near(-1, Sculpture.Sphere(1).Grow(.5f), new(.5f, 0, 0));
    }

    [Fact]
    public void CombinedShapesKeepTheirMaterials()
    {
        var rock = Sculpture.Everything.As(1).Paint(Sculpture.Sphere(1).Move(new(5, 0, 0)), 7);
        var cave = rock.Carve(Sculpture.Sphere(3), .5f);
        Assert.True(cave.Distance(default) > 0 && cave.Distance(new(4, 0, 0)) < 0);
        Assert.Equal(7, cave.At(new(5, 0, 0)).Material);
        Assert.Equal(1, cave.At(new(0, 5, 0)).Material);
        var pair = Sculpture.Sphere(1).As(2).Join(Sculpture.Sphere(1).Move(new(1.8f, 0, 0)).As(3), .8f);
        Assert.Equal(2, pair.At(new(.2f, 0, 0)).Material);
        Assert.Equal(3, pair.At(new(1.6f, 0, 0)).Material);
        // The blend fills the notch between two balls.
        Assert.True(pair.Distance(new(.9f, .5f, 0)) < Sculpture.Sphere(1).Join(Sculpture.Sphere(1).Move(new(1.8f, 0, 0))).Distance(new(.9f, .5f, 0)));
    }

    private static Sculpture Random(SeededRandom random, int depth)
    {
        float Next(float low, float high) => low + (high - low) * random.Value();
        Vector3 Place(float reach) => new(Next(-reach, reach), Next(-reach, reach), Next(-reach, reach));
        if (depth == 0)
            return ((int)Next(0, 5.99f) switch
            {
                0 => Sculpture.Sphere(Next(.5f, 4)),
                1 => Sculpture.Box(new(Next(1, 6), Next(1, 6), Next(1, 6)), Next(0, .5f)),
                2 => Sculpture.Cylinder(Next(.5f, 3), Next(1, 5), Next(0, .5f)),
                3 => Sculpture.Torus(Next(1, 4), Next(.2f, 1)),
                4 => Sculpture.Capsule(Place(4), Place(4), Next(.3f, 1), Next(.3f, 2)),
                _ => Sculpture.Path([Place(8), Place(8), Place(8), Place(8)], [1, 1.5f, .7f, 1.2f], .6f)
            }).Move(Place(8)).As((byte)Next(0, 9));
        Sculpture a = Random(random, depth - 1), b = Random(random, depth - 1);
        return (int)Next(0, 7.99f) switch
        {
            0 => a.Join(b, Next(0, 2)),
            1 => a.Carve(b, Next(0, 2)),
            2 => a.Within(b, Next(0, 2)),
            3 => Sculpture.Union(Next(0, 2), a, b, Random(random, 0), Random(random, 0), Random(random, 0)),
            4 => a.Rough(Next(.1f, 1), Next(1, 6), 3, 5).Join(b),
            5 => a.Turn(Quaternion.CreateFromYawPitchRoll(Next(-3, 3), Next(-1, 1), Next(-1, 1))).Move(Place(3)).Paint(b, 9),
            6 => a.Stretch(new(Next(.5f, 2), Next(.5f, 2), Next(.5f, 2))).Join(b, .3f),
            _ => Sculpture.Everything.Carve(a, .4f).Paint(b, 4)
        };
    }

    // The ground skips chunks by these limits and samples the simpler copies, so an error would leave holes or seams.
    [Fact]
    public void LimitsHoldAndSimplerCopiesGiveTheSameBits()
    {
        var random = new SeededRandom(554);
        int simpler = 0;
        for (int i = 0; i < 400; i++)
        {
            var shape = Random(random, i % 4);
            for (int k = 0; k < 5; k++)
            {
                var center = new Vector3(random.Value() - .5f, random.Value() - .5f, random.Value() - .5f) * 24;
                float radius = .5f + 4 * random.Value();
                var (low, high) = shape.Range(center, radius * 1.01f);
                var near = shape.Focus(center, radius * 1.01f);
                if (!ReferenceEquals(near, shape)) simpler++;
                var (min, max) = shape.Bounds;
                for (int s = 0; s < 40; s++)
                {
                    var toward = new Vector3(random.Value() - .5f, random.Value() - .5f, random.Value() - .5f);
                    var p = center + Vector3.Normalize(toward) * radius * random.Value();
                    var at = shape.At(p);
                    Assert.InRange(at.Distance, low, high);
                    Assert.Equal(at, near.At(p));
                    if (at.Distance < -1e-4f) Assert.True(p.X >= min.X - 1e-3f && p.Y >= min.Y - 1e-3f && p.Z >= min.Z - 1e-3f
                        && p.X <= max.X + 1e-3f && p.Y <= max.Y + 1e-3f && p.Z <= max.Z + 1e-3f, $"{i}: {p} is solid outside {min} to {max}");
                }
            }
        }
        Assert.True(simpler > 500);
    }

    [Fact]
    public void WrongShapesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sculpture.Sphere(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sculpture.Box(new(1, 1, 1), .6f));
        Assert.Throws<ArgumentException>(() => Sculpture.Path([default], [1]));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sculpture.Sphere(1).Join(Sculpture.Sphere(1), -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sculpture.Sphere(1).Rough(.1f, 1, 0));
        Assert.Throws<ArgumentException>(() => Sculpture.Of(p => p.X, Vector3.Zero));
    }
}
