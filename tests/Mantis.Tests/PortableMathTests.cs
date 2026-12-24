using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// Results that a replay keeps must round alike on every processor and in WebAssembly. The hashes were recorded on Linux x64, and
// CI repeats them on Windows and on macOS with ARM, where the functions of System.Numerics give other last bits.
public class PortableMathTests
{
    private static ulong Mix(ulong hash, params ReadOnlySpan<float> values)
    {
        foreach (float value in values) hash = (hash ^ BitConverter.SingleToUInt32Bits(value)) * 1099511628211;
        return hash;
    }

    [Fact]
    public void BlendsAndTransformsKeepTheirBits()
    {
        var random = new SeededRandom(1);
        ulong hash = 14695981039346656037;
        for (int i = 0; i < 2000; i++)
        {
            Vector3 a = random.InSphere() * 50, b = random.InSphere() * 50;
            float t = random.Value();
            var matrix = new Matrix4x4(random.Value(), random.Value(), random.Value(), 0, random.Value(), random.Value(), random.Value(), 0,
                random.Value(), random.Value(), random.Value(), 0, random.Value() * 9, random.Value() * 9, random.Value() * 9, 1);
            var blended = PortableMath.Lerp(a, b, t);
            Assert.Equal(blended.X, PortableMath.Lerp(a.X, b.X, t));
            Assert.Equal(new(blended.X, blended.Y), PortableMath.Lerp(new Vector2(a.X, a.Y), new(b.X, b.Y), t));
            Assert.InRange(Vector3.Distance(blended, Vector3.Lerp(a, b, t)), 0, 1e-4f);
            Vector3 moved = PortableMath.Transform(a, matrix), turned = PortableMath.TransformNormal(a, matrix);
            Assert.InRange(Vector3.Distance(moved, Vector3.Transform(a, matrix)), 0, 1e-4f);
            Assert.InRange(Vector3.Distance(turned, Vector3.TransformNormal(a, matrix)), 0, 1e-4f);
            hash = Mix(hash, blended.X, blended.Y, blended.Z, moved.X, moved.Y, moved.Z, turned.X, turned.Y, turned.Z);
        }
        Assert.Equal(15054633011430560436UL, hash);
        Assert.Equal(new Vector3(1, 2, 3), PortableMath.Lerp(new Vector3(1, 2, 3), Vector3.One, 0));
    }

    [Fact]
    public void SightAnglesKeepTheirBits()
    {
        var random = new SeededRandom(2);
        ulong hash = 14695981039346656037;
        for (int i = 0; i < 2000; i++)
        {
            Vector3 eye = random.InSphere() * 5, forward = random.Direction() * random.Range(.5f, 3), target = random.InSphere() * 20;
            float angle = Perception.Look(eye, forward, new SightCone(100, MathF.PI), target, []).Angle;
            Assert.InRange(angle - MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(target - eye), Vector3.Normalize(forward)), -1, 1)), -2e-3f, 2e-3f);
            hash = Mix(hash, angle);
        }
        Assert.Equal(8041108648914181675UL, hash);
    }

    [Fact]
    public void SpinningBodiesKeepTheirBits()
    {
        ulong hash = 14695981039346656037;
        var random = new SeededRandom(3);
        for (int i = 0; i < 40; i++)
        {
            var body = new PhysicsBody(new(0, 40, 0), new(.2f), 1);
            body.ApplyImpulse(random.InSphere(), body.Center + random.InSphere() * .2f);
            for (int tick = 0; tick < 120; tick++) body.Step([], new(0, -9.81f, 0));
            Assert.InRange(body.Orientation.LengthSquared(), .9999f, 1.0001f);
            hash = Mix(hash, body.Orientation.X, body.Orientation.Y, body.Orientation.Z, body.Orientation.W);
        }
        Assert.Equal(12584265361625918989UL, hash);
    }
}
