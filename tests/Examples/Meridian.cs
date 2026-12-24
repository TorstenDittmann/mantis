using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Meridian : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(960);
        // The second walk repeats the camera path under the sunset light.
        Check.That(Same(State(frames, 0), State(frames, 960)) && (string?)State(frames, 240)["sun"] == "noon", "Meridian loop");
        var sunset = State(frames, 240).DeepClone();
        sunset["sun"] = "sunset";
        Check.That(Same(State(frames, 720), sunset), State(frames, 720));
        Check.Equal("480:sunset 960:noon", Timeline(frames, "objectId"));
    }
}
