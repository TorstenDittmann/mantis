using Mantis.Core;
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
}
