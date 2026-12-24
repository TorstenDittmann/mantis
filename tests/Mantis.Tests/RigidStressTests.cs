using Mantis.Core;
using Mantis.TestSupport;
using Xunit;

namespace Mantis.Tests;

// PHYS-01. Every scene must keep penetration bounded, let nothing pass through a solid and
// reproduce bit for bit. The digests were recorded on Linux x64 and must match every runtime.
public class RigidStressTests
{
    [Theory]
    //          name        penetration  settle by  drift     digest
    [InlineData("stack",    .02f,        120,       .02f,     17575221586025774047UL)]
    [InlineData("pyramid",  .02f,        120,       .02f,     9308122909698376412UL)]
    [InlineData("hulls",    .15f,        900,       -1,       12181670950758023664UL)]
    [InlineData("compound", .1f,         900,       -1,       10015531675926509536UL)]
    [InlineData("bullets",  .35f,        -1,        -1,       636143359679711028UL)]
    [InlineData("impact",   .12f,        1200,      -1,       6998300985567358597UL)]
    [InlineData("load",     .02f,        1800,      -1,       11400121421298855818UL)]
    [InlineData("door",     .05f,        1200,      -1,       17501330399505043212UL)]
    [InlineData("hills",    .1f,         1200,      -1,       7655352784293231928UL)]
    [InlineData("trail",    .3f,         1500,      -1,       1021656810902388164UL)]
    [InlineData("water",    .15f,        -1,        -1,       14892620623903782071UL)]
    [InlineData("traps",    .16f,        1500,      -1,       9740803061442780972UL)]
    public void SceneStaysStableAndReproducible(string name, float penetration, int settleBy, float drift, ulong digest)
    {
        var run = RigidStress.Create(name);
        run.Run();
        var report = run.Report();
        Assert.Equal(0, report.Tunneled);
        Assert.InRange(report.MaxPenetration, 0, penetration);
        if (settleBy > 0)
        {
            Assert.InRange(report.SettledTick, 1, settleBy);
            Assert.Equal(report.Bodies, report.SleepingAtEnd);
        }
        if (drift >= 0) Assert.InRange(report.MaxDrift, 0, drift);
        Assert.Equal(digest, report.Digest);
    }

    // PHYS-02. Each scene breaks one joint under load, repairs it and must end with every joint in place.
    [Theory]
    //                  drift  angle  at end  recovered
    [InlineData("load", .06f,  0f,    .003f,  2)]
    [InlineData("door", .04f,  .01f,  .001f,  1)]
    public void JointsStayTogetherBreakAndRecover(string name, float drift, float angle, float atEnd, int recovered)
    {
        var run = RigidStress.Create(name);
        run.Run();
        var report = run.Report();
        Assert.InRange(report.MaxJointDrift, 0, drift);
        Assert.InRange(report.MaxJointAngle, 0, angle);
        Assert.InRange(report.JointErrorAtEnd, 0, atEnd);
        Assert.Equal((1, recovered), (report.Breaks, report.Recovered));
    }

    // PHYS-06. Every trigger event, ray, cast and overlap of the trap room, from the start and from a save.
    [Fact]
    public void AnswersAreReproducible()
    {
        static ulong Rest(RigidStress run)
        {
            ulong all = 14695981039346656037;
            while (!run.IsComplete)
            {
                run.Step();
                all = (all ^ run.Answers) * 1099511628211;
            }
            return all;
        }
        Assert.Equal(12531854736136843326UL, Rest(RigidStress.Create("traps")));
        var first = RigidStress.Create("traps");
        for (int i = 0; i < 400; i++) first.Step();
        var again = RigidStress.Resume("traps", 400, first.World.Save());
        Assert.Equal(Rest(first), Rest(again));
        Assert.Equal(first.World.Digest(), again.World.Digest());
    }
}
