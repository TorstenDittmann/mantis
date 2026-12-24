using Mantis.Platform;
using Code = Mantis.Platform.Key;

namespace MantisProject;

// Sends the events of several devices into the desktop player's own window. Every frame takes several ticks.
public sealed partial class ProjectGame
{
    private readonly List<VirtualGamepad> _sticks = [];
    private int _phase;

    partial void Drawn()
    {
        // The loading screen draws the game too, before anyone plays, and drops what arrives until then.
        if (Environment.GetEnvironmentVariable("MANTIS_PROBE") != "party" || !Gamepads.Initialized) return;
        switch (_phase++)
        {
            case 0:
                for (int i = 0; i < 3; i++) _sticks.Add(Gamepads.AttachVirtual());
                // Play from the start instead of following the recording.
                EventQueue.Push(Event.KeyDown(Code.Backspace));
                EventQueue.Push(Event.KeyDown(Code.D));
                break;
            // Two controllers join. The third only moves its stick.
            case 1:
                _sticks[0].SetButton(PadButton.South, true);
                _sticks[1].SetButton(PadButton.Start, true);
                _sticks[2].SetAxis(PadAxis.LeftX, 32767);
                break;
            case 2:
                _sticks[0].SetButton(PadButton.South, false);
                _sticks[1].SetButton(PadButton.Start, false);
                _sticks[0].SetAxis(PadAxis.LeftX, -32768);
                _sticks[1].SetAxis(PadAxis.LeftY, -32768);
                _sticks[2].SetButton(PadButton.South, true);
                break;
            case 4: _sticks[1].Detach(); break;
            case 6: _sticks.Add(Gamepads.AttachVirtual()); break;
            case 7: _sticks[3].SetButton(PadButton.East, true); break;
            case 9: EventQueue.Push(Event.Of(EventKind.FocusLost)); break;
            case 11: EventQueue.Push(Event.Of(EventKind.FocusGained)); break;
            case 12: EventQueue.Push(Event.KeyDown(Code.Escape)); break;
        }
        Thread.Sleep(65);
    }
}
