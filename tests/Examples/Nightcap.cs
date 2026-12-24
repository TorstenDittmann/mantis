using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Nightcap : Example
{
    protected override void Verify()
    {
        // The lantern, the bell and the key follow from what the traveller says. tests/nightcap-smoke.cs compares the languages.
        var (_, frames) = Replay(3499);
        Check.Equal("590:soup 1170:wireless 2420:lamp 2620:bell 2800:key 3170:sleep", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => !e.EndsWith("say"))));
    }
}
