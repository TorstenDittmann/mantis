using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Emberdeep : Example
{
    protected override void Verify()
    {
        // The torch lasts from brazier to brazier, the crate holds the gate open and the sixth fire opens the door.
        var (end, frames) = Replay(3512);
        Check.Equal("104:kindle 533:kindle 1934:kindle 2281:press 2423:kindle 2441:flare 2872:kindle 3214:door 3363:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e.Split(':')[1] is "kindle" or "press" or "release" or "flare" or "door" or "hurt" or "home")));
        JsonNode MineAt(int tick) => State(frames, tick)["mine"]!;
        Check.That(!(bool)MineAt(2280)["gate"]! && (bool)MineAt(2400)["gate"]! && (int)MineAt(2400)["braziers"]! == 3, MineAt(2400));
        Check.That((int)end["state"]!["mine"]!["cinders"]! == 11 && (int)end["state"]!["mine"]!["deaths"]! == 0, end["state"]);
    }
}
