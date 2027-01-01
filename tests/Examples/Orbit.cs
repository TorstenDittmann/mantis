namespace Mantis.Examples;

sealed class Orbit : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(720);
        Loops("Orbit", frames, 360);
    }
}
