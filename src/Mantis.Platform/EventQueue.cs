using System.Collections.Concurrent;

namespace Mantis.Platform;

public enum EventKind
{
    None,
    /// <summary>The process was asked to stop, for example by SIGINT or SIGTERM while a window is open.</summary>
    Quit,
    /// <summary>The user asked to close the window. The window stays open until disposed.</summary>
    CloseRequested,
    /// <summary>The drawable size in pixels changed. Read <see cref="Window.PixelSize"/>.</summary>
    PixelSizeChanged,
    /// <summary>The display scale changed, for example after moving to another monitor.</summary>
    ScaleChanged,
    FocusGained,
    FocusLost,
    KeyDown,
    KeyUp,
    /// <summary>Committed text while <see cref="Window.TextInput"/> is on.</summary>
    TextInput,
    /// <summary>
    /// Text an input method is composing but has not committed, in <see cref="Event.Text"/>, with the caret's
    /// character offset in <see cref="Event.X"/>. Empty text ends the composition. Commits arrive as TextInput.
    /// </summary>
    TextEditing,
    /// <summary>Relative mouse movement in pixels, in <see cref="Event.X"/> and <see cref="Event.Y"/>.</summary>
    MouseMotion,
    MouseButtonDown,
    MouseButtonUp,
    /// <summary>Wheel steps in <see cref="Event.X"/> (right positive) and <see cref="Event.Y"/> (away from the user positive).</summary>
    MouseWheel,
    /// <summary>A gamepad appeared. Open it with <see cref="Gamepads.Open"/> to receive its input.</summary>
    PadAdded,
    PadRemoved,
    PadButtonDown,
    PadButtonUp,
    PadAxisMotion,
    /// <summary>
    /// A finger touched the screen, at <see cref="Event.X"/> and <see cref="Event.Y"/> as fractions of the window from
    /// the top left. <see cref="Event.Finger"/> tells fingers apart until they lift.
    /// </summary>
    TouchDown,
    TouchMotion,
    TouchUp,
    /// <summary>The system took the touch over, for example for a gesture of its own.</summary>
    TouchCancelled
}

/// <summary>One platform event. Fields that do not apply to <see cref="Kind"/> are default.</summary>
public readonly record struct Event
{
    public EventKind Kind { get; init; }
    /// <summary>The physical key for key events.</summary>
    public Key Key { get; init; }
    /// <summary>
    /// The key the current layout prints on that position, for letters and digits. Equal to <see cref="Key"/>
    /// for every other key. On AZERTY the physical <see cref="Key.Q"/> has layout key <see cref="Key.A"/>.
    /// </summary>
    public Key LayoutKey { get; init; }
    /// <summary>True for an automatic key repeat.</summary>
    public bool Repeat { get; init; }
    public string? Text { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
    public MouseButton Button { get; init; }
    /// <summary>The gamepad instance ID for pad events.</summary>
    public uint Pad { get; init; }
    public PadButton PadButton { get; init; }
    public PadAxis PadAxis { get; init; }
    /// <summary>The raw axis value, -32768 to 32767 for sticks and 0 to 32767 for triggers.</summary>
    public short AxisValue { get; init; }

    /// <summary>The finger of touch events.</summary>
    public long Finger { get; init; }

    public static Event Of(EventKind kind) => new() { Kind = kind };
    public static Event KeyDown(Key key, bool repeat = false) =>
        new() { Kind = EventKind.KeyDown, Key = key, LayoutKey = key, Repeat = repeat };
    public static Event KeyUp(Key key) => new() { Kind = EventKind.KeyUp, Key = key, LayoutKey = key };
    public static Event TextOf(string text) => new() { Kind = EventKind.TextInput, Text = text };
    public static Event Motion(double dx, double dy) => new() { Kind = EventKind.MouseMotion, X = dx, Y = dy };
    public static Event MouseDown(MouseButton button) => new() { Kind = EventKind.MouseButtonDown, Button = button };
    public static Event MouseUp(MouseButton button) => new() { Kind = EventKind.MouseButtonUp, Button = button };
}

/// <summary>
/// The process-wide event queue. Poll on the thread that opened the window. Polling pumps the window system
/// and any open gamepads first, so pushed events and native events arrive in one ordered stream.
/// </summary>
public static class EventQueue
{
    private static readonly ConcurrentQueue<Event> Queue = new();

    /// <summary>Take the next event, pumping the platform when the queue is empty.</summary>
    public static bool Poll(out Event e)
    {
        if (Queue.TryDequeue(out e)) return true;
        Pump();
        return Queue.TryDequeue(out e);
    }

    /// <summary>Queue a synthetic event, for example from a test that drives a real window.</summary>
    public static void Push(in Event e) => Queue.Enqueue(e);

    /// <summary>Read pending window-system and gamepad input into the queue without taking any.</summary>
    public static void Pump()
    {
        Window.PumpAll();
        Gamepads.Update();
    }

    /// <summary>Drop every queued event.</summary>
    public static void Clear() => Queue.Clear();
}
