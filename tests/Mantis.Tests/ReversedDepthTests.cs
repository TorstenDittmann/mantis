using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ReversedDepthTests
{
    [Theory]
    [InlineData(.05f, 500)]
    [InlineData(.005f, 900)]
    [InlineData(1, 20)]
    public void DepthRunsFromOneAtTheNearPlaneToZeroAtTheFarOne(float near, float far)
    {
        var camera = new CameraPose(Vector3.Zero, new(0, 0, -1), 1).ViewProjection(1.6f, near, far);
        Assert.Equal(1, Stored(camera, new(0, 0, -near)), 1e-4f);
        Assert.Equal(0, Stored(camera, new(0, 0, -far)), 1e-4f);
        var reversed = ReversedDepth.Of(camera);
        Assert.Equal((camera.M11, camera.M22, camera.M34, camera.M44), (reversed.M11, reversed.M22, reversed.M34, reversed.M44));
    }

    [Fact]
    public void SurfacesMillimetersApartKeepTheirOrderFarAway()
    {
        // A first-person camera whose near plane leaves room for a weapon held a centimeter from the eye.
        var eye = new Vector3(120, 30, -80);
        var camera = new CameraPose(eye, eye + new Vector3(1, 0, 0), 1).ViewProjection(1.6f, .005f, 900);
        foreach (float distance in new[] { 1f, 10, 100, 400 })
        {
            float gap = distance * 1e-5f + 1e-4f;
            var wall = eye + new Vector3(distance, .1f * distance, .2f * distance);
            Assert.True(Stored(camera, wall - new Vector3(gap, 0, 0)) > Stored(camera, wall), $"{gap} at {distance}");
        }
        // The camera's own depth cannot tell half a meter there.
        Assert.Equal(Usual(camera, eye + new Vector3(399.5f, 0, 0)), Usual(camera, eye + new Vector3(400, 0, 0)));
    }

    [Fact]
    public void TheInversePlacesStoredDepthsBackInTheWorld()
    {
        var eye = new Vector3(3, 2, 5);
        var camera = new CameraPose(eye, new(-4, 0, -9), .9f, .2f).ViewProjection(1.6f, .01f, 2000);
        Assert.True(ReversedDepth.Inverse(camera, out var inverse));
        foreach (float distance in new[] { .5f, 20, 300, 1500 })
        {
            var point = eye + distance * Vector3.Normalize(new Vector3(-7, -1.5f, -14));
            var clip = Vector4.Transform(new Vector4(point, 1), ReversedDepth.Of(camera));
            var back = Vector4.Transform(clip / clip.W, inverse);
            Assert.True((new Vector3(back.X, back.Y, back.Z) / back.W - point).Length() < distance * 1e-3f, $"{distance}");
        }
        Assert.False(ReversedDepth.Inverse(default, out _));
        Assert.True(ReversedDepth.Inverse(Matrix4x4.Identity, out var flip));
        Assert.Equal(ReversedDepth.Of(Matrix4x4.Identity), flip);
    }

    private static float Stored(Matrix4x4 camera, Vector3 point) => Usual(ReversedDepth.Of(camera), point);

    private static float Usual(Matrix4x4 camera, Vector3 point)
    {
        var clip = Vector4.Transform(new Vector4(point, 1), camera);
        return clip.Z / clip.W;
    }
}
