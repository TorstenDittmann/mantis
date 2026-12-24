using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class LockedGate : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(225);
        Check.Equal("30:use-rejected 60:move-blocked 90:moved 90:key-collected 120:moved 150:key-consumed 150:gate-opening 164:move-blocked 165:gate-opened 165:moved "
            + "195:moved 225:moved 225:completed", Timeline(frames));
        Check.That((int)State(frames, 150)["gate"]!["opensAt"]! == 165 && (bool)State(frames, 225)["exit"]!["reached"]!, State(frames, 225));
    }
}
