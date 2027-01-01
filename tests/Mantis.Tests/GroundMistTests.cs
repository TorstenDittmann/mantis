using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class GroundMistTests
{
    private static float Dell(float x, float z) => 6 * (1 - MathF.Exp(-(x * x + z * z) / 200));

    [Fact]
    public void MistFillsAHollowAndLeavesTheHighLandFree()
    {
        var mist = GroundMist.Over(Dell, new(-64, -64), 2, 64, 30, .5f);
        float middle = mist.At(0, 0).Surface - Dell(0, 0), slope = mist.At(16, 0).Surface - Dell(16, 0), far = mist.At(50, 50).Surface - Dell(50, 50);
        Assert.True(middle > 1.5f, $"the hollow holds {middle} units");
        Assert.True(slope < middle && MathF.Abs(far - .5f) < .1f, $"{slope} on the slope, {far} on the plain");
        var layer = new MistLayer(mist) { Density = .2f, Softness = 1 };
        Assert.Equal(.2f, layer.DensityAt(new(0, 0, 0)), 3);
        Assert.Equal(0, layer.DensityAt(new(0, 8, 0)));
        Assert.True((layer with { Rise = 10 }).DensityAt(new(0, 8, 0)) > 0);
    }

    [Fact]
    public void AReachBeyondTheIntegerRangeStillAveragesTheWholeGrid()
    {
        static float Land(float x, float z) => x > 0 ? 10 : 0;
        var tiny = GroundMist.Over(Land, Vector2.Zero, 1e-20f, 8, 1000, 0);
        var reference = GroundMist.Over(Land, Vector2.Zero, 1, 8, 14, 0);
        Assert.True(tiny.Points[0].X > 0);
        Assert.True(tiny.Points.SequenceEqual(reference.Points));
        var direct = GroundMist.Over(Land, Vector2.Zero, 1, 8, 0, 3);
        Assert.Equal(new Vector2(3, 1), direct.Points[0]);
        Assert.Equal(new Vector2(13, 1), direct.Points[1]);
    }

    [Fact]
    public void APointBetweenFourIsTheirMeanAndNothingLiesOutside()
    {
        var mist = new GroundMist(new(10, 20), 2, 4, p => (p.X + 2 * p.Y, (p.X - 10) / 6));
        Assert.Equal((11f + 42, 1 / 6f), mist.At(11, 21));
        Assert.Equal((0f, 0f), mist.At(9.9f, 21));
        Assert.Equal((0f, 0f), mist.At(16, 21));
        Assert.Equal(16, mist.Points.Length);
    }

    [Fact]
    public void WrongMapsAndLayersAreRefused()
    {
        static (float, float) Flat(Vector2 p) => (0, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => new GroundMist(default, 0, 4, Flat));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GroundMist(default, 1, 5, Flat));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GroundMist(default, 1, GroundMist.MaxSide + 2, Flat));
        Assert.Throws<ArgumentException>(() => new GroundMist(default, 1, 4, _ => (float.NaN, 1)));
        var map = new GroundMist(default, 1, 4, Flat);
        void Refused<T>(MistLayer layer) where T : Exception => Assert.ThrowsAny<T>(() => Update(layer));
        Refused<ArgumentException>(new(map) { Density = -1 });
        Refused<ArgumentException>(new(map) { Billows = 2 });
        Refused<ArgumentException>(new(map) { FeatureSize = 0 });
        Refused<ArgumentException>(new(map) { Rise = float.NaN });
        Refused<ArgumentException>(new(map) { Wakes = [new(default, default, 0)] });
        Refused<ArgumentException>(new(map) { Wakes = new MistWake[MistLayer.MaxWakes + 1] });
    }

    [Fact]
    public void TheBufferCarriesTheMistAndForgetsIt()
    {
        var map = new GroundMist(new(-4, -6), 2, 8, _ => (1, 1));
        var d = Update(new(map) { Density = .3f, Rise = .5f, Softness = 2, Billows = .25f, FeatureSize = 10, Wakes = [new(new(1, 2), new(3, 4), 5)] }).Data;
        int at = AtmosphereBuffer.MistOffset;
        Assert.Equal(new[] { -4f, -6, .5f }, d[at..(at + 3)]);
        Assert.Equal(new[] { .5f, 2, .3f, .25f }, d[(at + 4)..(at + 8)]);
        Assert.Equal(new[] { 1f, 2, 3, 4, 5, .85f, 8, 1 }, d[(at + 12)..(at + 20)]);
        Assert.All(Update(null).Data[at..], v => Assert.Equal(0, v));
    }

    private static AtmosphereBuffer Update(MistLayer? mist)
    {
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(1, 2, 3, 0), new(0, 1, 0, .8f), default, default),
            ViewProjection = Matrix4x4.CreateLookAt(new(1, 2, 3), Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100),
            Atmosphere = new Atmosphere { Mist = mist }
        };
        RenderGraph.ForScene(scene);
        var buffer = new AtmosphereBuffer();
        buffer.Update(scene);
        return buffer;
    }
}
