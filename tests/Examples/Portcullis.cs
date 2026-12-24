using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Portcullis : Example
{
    protected override void Verify()
    {
        // Skips and seeks are measured by tests/portcullis-smoke.cs.
        var (_, frames) = Replay(1327);
        Check.Equal("109:cutscene 259:light 285:light 439:unlatch 669:open 769:watched", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => !e.EndsWith("clank"))));
        Check.That(!(bool)State(frames, 768)["traveller"]!["control"]! && (bool)State(frames, 769)["traveller"]!["control"]!, "control");
    }
}
