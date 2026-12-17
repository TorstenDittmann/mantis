using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class AnimationTests
{
    [Fact]
    public void CurvePreservesVelocityAcrossUnequalIntervalsAndClampsEndpoints()
    {
        var walk = new AnimationCurve(new(-1, 2, 2), new(.25f, 4.5f, 2), new(3, 10, 2));
        Assert.Equal(2, walk.Sample(-2));
        Assert.Equal(4, walk.Sample(0), 5);
        Assert.Equal(4.5f, walk.Sample(.25f));
        Assert.Equal(6, walk.Sample(1), 5);
        Assert.Equal(10, walk.Sample(4));
        var eased = new AnimationCurve(new(0, 0), new(1, 1));
        Assert.Equal(.15625f, eased.Sample(.25f));
        Assert.Throws<ArgumentException>(() => new AnimationCurve(new(1, 0), new(1, 2)));
        Assert.Throws<ArgumentException>(() => new AnimationCurve(new(1, 0), new(2, float.NaN)));
    }

    [Fact]
    public void WristInheritsBothShoulderAndElbowRotations()
    {
        var shoulder = new JointPose(Vector3.One, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2));
        var elbow = shoulder.Child(Vector3.UnitX, pitch: MathF.PI / 2);
        var wrist = elbow.Child(-Vector3.UnitY);
        Near(new(1, 1, 0), elbow.Position);
        Near(new(0, 1, 0), wrist.Position);
        Near(new(-1, 1, 0), Vector3.Transform(-Vector3.UnitY, wrist.Matrix));
    }

    [Fact]
    public void PoleControlsBendWithoutMovingTheFoot()
    {
        var hip = new Vector3(1, 4, 3);
        var target = hip - Vector3.UnitY * 6;
        foreach (int side in new[] { -1, 1 })
        {
            var pose = TwoBonePose.Solve(hip, target, side * Vector3.UnitZ, 5, 5);
            Near(target, pose.End);
            Near(hip + new Vector3(0, -3, side * 4), pose.Joint);
        }
    }

    [Theory]
    [InlineData(0, 1, 1, 0)]
    [InlineData(0, 1, 2, 1)]
    [InlineData(.1f, 2, 1, 1)]
    [InlineData(2, 2, 1, 2)]
    [InlineData(12, 2, 1, 3)]
    public void CollinearAndUnreachableTargetsPreserveBothBones(float distance, float a, float b, float reach)
    {
        var pose = TwoBonePose.Solve(Vector3.Zero, Vector3.UnitX * distance, Vector3.UnitX, a, b);
        Assert.Equal(reach, pose.End.Length(), 5);
        Assert.Equal(a, pose.Joint.Length(), 5);
        Assert.Equal(b, Vector3.Distance(pose.Joint, pose.End), 5);
    }

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.InRange(Vector3.Distance(expected, actual), 0, 1e-5f);
}
