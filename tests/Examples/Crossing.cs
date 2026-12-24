using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Crossing : Example
{
    public override bool Audited => false;

    protected override void Verify()
    {
        var (end, frames) = Replay(1920, "--expect", "courier.arrived=true");
        var kinds = Events(frames).Select(e => (string)e["kind"]!).ToList();
        Check.Equal("jumped vaulted fired breached collapsed crossed arrived", string.Join(" ", kinds.Where(k => k != "step")));
        Check.That(kinds.Count(k => k == "step") is > 35 and < 70, kinds.Count(k => k == "step"));
        var runner = State(frames, 450)["courier"]!;
        Check.That(!(bool)runner["grounded"]! && (double)runner["y"]! > 1 && Math.Abs((double)runner["z"]! - 6) < .1, runner);
        Check.That((bool)State(frames, 481)["courier"]!["grounded"]!, "landed");
        Check.That(!(bool)State(frames, 779)["wall"]!["open"]!, "wall open early");
        Check.Equal(144, (int)State(frames, 780)["wall"]!["movingBlocks"]!);
        Check.That((double)State(frames, 820)["wall"]!["fragmentY"]! > 3, State(frames, 820)["wall"]);
        Check.Equal(0, (int)end["state"]!["wall"]!["movingBlocks"]!);
        Check.That((bool)end["state"]!["wall"]!["crossed"]! && (double)end["state"]!["courier"]!["z"]! == -34, end["state"]);
    }
}
