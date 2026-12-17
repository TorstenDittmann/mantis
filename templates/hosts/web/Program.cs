using System.Runtime.InteropServices.JavaScript;
using Mantis.Game;
using MantisProject;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

namespace Mantis.Web;

internal static partial class Program
{
    private static readonly WebRenderer Renderer = new();
    private static GameSession _session = null!;

    public static void Main() { }

    [JSExport]
    public static int Configure(int seed, string trace)
    {
        var game = new ProjectGame();
        _session = trace.Length == 0 ? new GameSession(game, seed) : GameSession.Verify(game, trace);
        return _session.LastTick;
    }

    [JSExport]
    public static int Seed() => _session.Game.Seed;

    [JSExport]
    public static string Title() => _session.Game.Title;

    [JSExport]
    public static bool Cinematic() => _session.Game.Cinematic;

    // Follow the replay without input or sound, carrying any excess steps into
    // the next loop. Paused frame links use Seek and never wrap.
    [JSExport]
    public static int Animate(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            _session.Step();
            if (_session.Game.IsComplete) _session.Seek(0);
        }
        return _session.Game.Tick;
    }

    [JSExport]
    public static string ActionLabel() => _session.Game.ActionLabel;

    [JSExport]
    public static int Seek(int tick) => _session.Seek(tick);

    [JSExport]
    public static unsafe int Advance(int ticks, int action)
    {
        for (int i = 0; i < ticks; i++)
        {
            if (!_session.Step(action < 0 ? null : (GameInput)action))
                break;
            // Only audible steps reach this path. Seek and trace verification stay silent.
            foreach (var item in _session.Game.Events)
            {
                if (_session.Game.SoundFor(item) is not { } clip) continue;
                fixed (float* samples = clip.Samples)
                    Play((int)samples, clip.Samples.Length, SoundClip.SampleRate);
            }
            if (action > 0)
                action = (int)GameInput.None;
        }
        return _session.Game.Tick;
    }

    [JSImport("play", "audio")]
    private static partial void Play(int data, int length, int rate);

    [JSExport]
    public static bool Completed() => _session.Game.IsComplete;

    [JSExport]
    public static bool Succeeded() => _session.Game.Succeeded;

    [JSExport]
    public static void Draw(bool is3D, double aspect, double yaw) =>
        Renderer.Render(_session.Game.Draw(is3D, (float)aspect, (float)yaw));
}
