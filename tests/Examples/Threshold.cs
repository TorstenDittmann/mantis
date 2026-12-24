using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Threshold : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(960);
        Check.That(Same(State(frames, 0), State(frames, 960)), "Threshold loop");
        Check.That((double)State(frames, 0)["camera"]!["z"]! > 0 && 0 > (double)State(frames, 480)["camera"]!["z"]!, "camera path");
        Check.Equal("219:opened 888:closed 960:returned", Timeline(frames));
    }
}
