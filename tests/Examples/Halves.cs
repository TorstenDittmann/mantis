using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Halves : Example
{
    protected override void Verify()
    {
        // The run cuts every fruit, statue and pillar. The digest covers all pieces.
        var (end, _) = Replay(3752);
        var result = end["state"]!["result"]!;
        Check.That((int)result["score"]! == 3359 && (int)result["perfect"]! == 13 && (int)result["halved"]! == 30 && (int)result["missed"]! == 0, result);
        Check.Equal("9fc1c8c2628ca46a", (string?)end["state"]!["pieces"]!["digest"]);
    }
}
