using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Onsen : Example
{
    public override bool Audited => false;

    protected override void Verify()
    {
        // The light walks behind the bather before the camera draws back to the cheapest level of detail.
        var (_, frames) = Replay(1500);
        Check.Equal("450:light 1110:camera", Timeline(frames, "objectId"));
        Check.That((double)State(frames, 300)["light"]!["behind"]! == 0 && (double)State(frames, 900)["light"]!["behind"]! == 1, "Onsen light");
        Check.That((int)State(frames, 900)["camera"]!["detail"]! == 0 && (int)State(frames, 1500)["camera"]!["detail"]! == 2, "Onsen detail");
    }
}
