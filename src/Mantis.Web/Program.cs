using System.Runtime.InteropServices.JavaScript;
using Mantis.LockedGate;
using Mantis.LockedGate.View;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

namespace Mantis.Web;

internal static partial class Program
{
    private static readonly WebRenderer Renderer = new();
    private static readonly GateView View = new();
    private static GateSession _session = null!;

    public static void Main() { }

    [JSExport]
    public static int Configure(int delay, string trace)
    {
        if (trace.Length == 0)
        {
            _session = new GateSession(delay == 0 ? GateGame.DefaultDelay : delay);
            return _session.LastTick;
        }
        _session = GateTrace.Verify(trace, delay, out int last);
        return last;
    }

    [JSExport]
    public static string Title() => "The Locked Gate";

    [JSExport]
    public static string ActionLabel() => "Use gate";

    [JSExport]
    public static int Seek(int tick)
    {
        _session.Seek(tick);
        Renderer.ResetHistory();
        return _session.Game.Tick;
    }

    [JSExport]
    public static int Advance(int ticks, int action)
    {
        for (int i = 0; i < ticks; i++)
        {
            if (!_session.Step(action < 0 ? null : (GateInput)action))
                break;
            if (action > 0)
                action = (int)GateInput.None;
        }
        return _session.Game.Tick;
    }

    [JSExport]
    public static bool Completed() => _session.Game.IsComplete;

    [JSExport]
    public static void Draw(bool is3D, double aspect, double yaw, double blend)
    {
        var game = _session.Game;
        var scene = View.Draw(game, is3D, (float)aspect, (float)yaw,
            (float)game.Tick / GateGame.TicksPerSecond, _session.Feedback);
        Renderer.Render(scene);
    }
}
