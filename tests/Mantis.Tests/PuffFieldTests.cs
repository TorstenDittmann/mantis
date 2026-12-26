using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class PuffFieldTests
{
    private static Scene At(Vector3 eye, float time) =>
        new() { Lighting = new Lighting(Matrix4x4.Identity, new(eye, time), new(Vector3.UnitY, 1), default, default) };

    [Fact]
    public void PuffsDrawFromTheFarthestToTheNearestAsOneBatch()
    {
        var field = new PuffField(5);
        foreach (float z in (float[])[-2, -9, -5]) Assert.True(field.Add(new(new(0, 1, z), 2, new(.5f), Cover: -z / 10)));
        var scene = At(Vector3.Zero, 3);
        field.Draw(scene);
        var batch = Assert.Single(scene.Batches);
        Assert.Equal([-9, -5, -2, 0, 0], batch.Instances.Select(i => i.Model.M13));
        Assert.Equal([.9f, .5f, .2f], batch.Instances.Take(3).Select(i => i.Model.M41));
        Assert.Equal(new BatchBounds(new(-1, 0, -10), new(1, 2, -1)), batch.Bounds);

        // From the other side the order turns around, whatever the order of Add.
        scene = At(new(0, 0, -20), 3);
        field.Draw(scene);
        Assert.Equal([-2, -5, -9], scene.Batches[0].Instances.Take(3).Select(i => i.Model.M13));

        // Slots of an earlier frame are emptied.
        field.Clear();
        field.Add(new(Vector3.One, 1, Vector3.One));
        scene = At(Vector3.Zero, 4);
        field.Draw(scene);
        Assert.Equal([1, 0, 0, 0, 0], scene.Batches[0].Instances.Select(i => i.Color.W));

        field.Clear();
        scene = At(Vector3.Zero, 5);
        field.Draw(scene);
        Assert.Empty(scene.Batches);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, .4f)]
    [InlineData(100, 1)]
    [InlineData(5000.3f, .25f)]
    public void ThePuffIsAliveAndAsWornAsAsked(float now, float wear)
    {
        // The program draws a particle while age < life and takes age / life for its wear.
        var field = new PuffField(2);
        field.Add(new(Vector3.Zero, 1, Vector3.One, Wear: wear, Start: now));
        field.Add(new(Vector3.One, 1, Vector3.One, Wear: wear, Start: now - 7));
        var scene = At(new(0, 0, 9), now);
        field.Draw(scene);
        foreach (var data in scene.Batches[0].Data!)
        {
            float age = now - data.X;
            Assert.True(age > 0 && age < data.Y);
            Assert.Equal(wear, age / data.Y, 1e-3f);
        }
    }

    [Fact]
    public void APuffWithAHeightKeepsItsSizeInTheWorldAndIsAsThickAsTheEyeSeesIt()
    {
        var field = new PuffField(1);
        field.Add(new(Vector3.Zero, 4, Vector3.One, Height: 1));
        Instance From(Vector3 eye)
        {
            var scene = At(eye, 1);
            field.Draw(scene);
            Assert.Equal(new BatchBounds(new(-2, -.5f, -2), new(2, .5f, 2)), scene.Batches[0].Bounds);
            return scene.Batches[0].Instances[0];
        }
        var side = From(new(0, 0, 9));
        Assert.Equal((4, 1, 4), (side.Model.M42, side.Model.M43, side.Color.W));
        Assert.Equal(1, From(new(0, 9, 0)).Color.W);
        Assert.InRange(From(new(0, 9, 9)).Color.W, 1.37f, 1.38f);

        field.Clear();
        field.Add(new(Vector3.Zero, 4, Vector3.One));
        var scene = At(new(1, 7, 3), 1);
        field.Draw(scene);
        Assert.Equal((4, 4, 4), (scene.Batches[0].Instances[0].Model.M42, scene.Batches[0].Instances[0].Model.M43, scene.Batches[0].Instances[0].Color.W));
    }

    [Fact]
    public void AFullFieldRefusesMoreAndBadPuffsThrow()
    {
        var field = new PuffField(1, new PuffStyle { Billows = 3 });
        var puff = new Puff(Vector3.Zero, 1, Vector3.One);
        Assert.True(field.Add(puff));
        Assert.False(field.Add(puff));
        Assert.Equal(1, field.Count);
        foreach (var bad in (Puff[])[puff with { Size = 0 }, puff with { Position = new(float.NaN) }, puff with { Color = new(2) },
            puff with { Height = -1 }, puff with { Height = 17 }, puff with { Height = float.NaN }, puff with { Cover = 1.1f }, puff with { Heat = -1 }, puff with { Wear = float.NaN }, puff with { Start = float.PositiveInfinity }])
            Assert.Throws<ArgumentException>(() => field.Add(bad));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PuffField(0));
        Assert.Throws<ArgumentException>(() => new PuffField(1, new PuffStyle { Billows = 20 }));
        Assert.Throws<ArgumentException>(() => new PuffField(1, new PuffStyle { Strokes = 1.1f }));
        Assert.Throws<ArgumentException>(() => new PuffField(1, new PuffStyle { Strokes = float.NaN }));
        Assert.Throws<InvalidOperationException>(() => field.Draw(new Scene()));
    }
}
