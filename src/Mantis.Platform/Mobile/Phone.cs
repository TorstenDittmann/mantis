namespace Mantis.Platform;

/// <summary>Space at the window's edges that a notch, a rounded corner or a system bar covers, as fractions of its size.</summary>
public readonly record struct SafeArea(float Left, float Top, float Right, float Bottom);

/// <summary>
/// The bridge between the app of a phone or tablet and the game inside it. The system owns the main thread and the
/// screen there, so the app calls this class from its own thread as things happen, and the game runs on another thread
/// behind the usual <see cref="Window"/> and <see cref="EventQueue"/>. The app hands over its surface and takes it back
/// when the player leaves. Android and iOS use it, and a test can use it anywhere after <see cref="Enable"/>.
/// </summary>
public static class Phone
{
    // The app's thread and the game's thread share everything below under this lock.
    private static readonly object Sync = new();
    private static NativeSurface? _surface;
    private static int _width, _height;
    private static float _scale = 1;
    private static double _refresh = 60;
    private static SafeArea _safe;
    // Whether the app is in front, whether the surface changed since the game took it, and whether the game holds it.
    private static bool _active, _changed, _held, _enabled, _typing, _awake;
    private static readonly Dictionary<int, VirtualGamepad> Pads = [];

    /// <summary>The short side of the picture in pixels at most. Phone screens have more pixels than their graphics chips can fill.</summary>
    public const int ShortSide = 1080;

    /// <summary>Whether windows are the app's own full-screen surface instead of a window of a desktop.</summary>
    public static bool Enabled => _enabled || OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    /// <summary>Use the phone's window on a desktop, for tests.</summary>
    public static void Enable(bool enabled = true) => _enabled = enabled;

    /// <summary>What the game asks of the app, called on the game's thread: show or hide the on-screen keyboard.</summary>
    public static Action<bool>? KeyboardWanted { get; set; }
    /// <summary>Keep the screen on, or let it sleep again.</summary>
    public static Action<bool>? AwakeWanted { get; set; }
    /// <summary>Shake the phone: strength from 0 to 1, and milliseconds.</summary>
    public static Action<float, int>? VibrationWanted { get; set; }
    public static Func<string?>? ReadClipboard { get; set; }
    public static Action<string>? WriteClipboard { get; set; }

    /// <summary>The picture size for a screen of this size: the same shape, with at most <see cref="ShortSide"/> pixels on its short side.</summary>
    public static (int Width, int Height) PictureSize(int width, int height)
    {
        int side = Math.Min(width, height);
        if (side <= ShortSide) return (width, height);
        double scale = (double)ShortSide / side;
        return ((int)Math.Round(width * scale), (int)Math.Round(height * scale));
    }

    // Called by the app.

    /// <summary>
    /// The screen has a surface whose pictures have this size, see <see cref="PictureSize"/>. Scale is how many of their
    /// pixels each of the system's own units has, dp or points.
    /// </summary>
    public static void SetSurface(NativeSurface surface, int width, int height, float scale, double refreshRate, SafeArea safe)
    {
        lock (Sync)
        {
            bool resized = (width, height) != (_width, _height) || safe != _safe || scale != _scale;
            _changed |= surface != _surface;
            (_surface, _width, _height, _scale, _refresh, _safe) = (surface, width, height, scale, refreshRate, safe);
            if (resized) EventQueue.Push(Event.Of(EventKind.PixelSizeChanged));
            System.Threading.Monitor.PulseAll(Sync);
        }
    }

    /// <summary>The surface goes away. Returns once the game has let go of it, because the system destroys it right after.</summary>
    public static void LoseSurface()
    {
        lock (Sync)
        {
            _surface = null;
            _changed = true;
            WaitForGame();
        }
    }

    /// <summary>The player left the app, or something covers it. Returns once the game stands still and stops drawing.</summary>
    public static void Pause()
    {
        lock (Sync)
        {
            if (!_active) return;
            _active = false;
            EventQueue.Push(Event.Of(EventKind.FocusLost));
            WaitForGame();
        }
    }

    public static void Resume()
    {
        lock (Sync)
        {
            if (_active) return;
            _active = true;
            EventQueue.Push(Event.Of(EventKind.FocusGained));
            System.Threading.Monitor.PulseAll(Sync);
        }
    }

    // A game that hangs must not hang the system's thread too, which would end the app with a message.
    private static void WaitForGame()
    {
        long end = Environment.TickCount64 + 3000;
        while (_held && end - Environment.TickCount64 is > 0 and var left) System.Threading.Monitor.Wait(Sync, (int)left);
    }

    /// <summary>A finger moved: its ID while it is down, and where, as fractions of the window from the top left.</summary>
    public static void Touch(EventKind phase, long finger, double x, double y)
    {
        if (phase is not (EventKind.TouchDown or EventKind.TouchMotion or EventKind.TouchUp or EventKind.TouchCancelled))
            throw new ArgumentOutOfRangeException(nameof(phase));
        EventQueue.Push(new() { Kind = phase, Finger = finger, X = x, Y = y });
    }

    /// <summary>A key of an attached keyboard, or the back gesture as Escape.</summary>
    public static void Key(Key key, bool down, bool repeat = false) =>
        EventQueue.Push(down ? Event.KeyDown(key, repeat) : Event.KeyUp(key));

    /// <summary>Text from the on-screen keyboard or an attached one. It only counts while the game asks for text.</summary>
    public static void Text(string text)
    {
        lock (Sync)
            if (!_typing) return;
        PhoneWindow.Commit(text);
    }

    /// <summary>A controller is connected. Report it as soon as the system does, because its first input only shows where its controls are.</summary>
    public static void PadFound(int device, string name) => Pad(device, name);

    /// <summary>A button of a controller that the system names by number.</summary>
    public static void PadButton(int device, string name, PadButton button, bool down) => Pad(device, name).SetButton(button, down);

    /// <summary>A stick or trigger, from -1 to 1 or 0 to 1.</summary>
    public static void PadAxis(int device, string name, PadAxis axis, float value) =>
        Pad(device, name).SetAxis(axis, (short)Math.Clamp(MathF.Round(value * 32767), -32768, 32767));

    public static void PadGone(int device)
    {
        lock (Pads)
            if (Pads.Remove(device, out var pad)) pad.Detach();
    }

    private static VirtualGamepad Pad(int device, string name)
    {
        lock (Pads)
        {
            if (!Pads.TryGetValue(device, out var pad)) Pads[device] = pad = Gamepads.AttachVirtual(name);
            return pad;
        }
    }

    // Called by the game.

    /// <summary>
    /// Whether the game has a use for the back gesture, such as opening its menu. The app then sends it as Escape, and
    /// otherwise leaves the game as the system usually does.
    /// </summary>
    public static bool TakesBack { get; set; }

    /// <summary>
    /// The app was paused or its surface changed. The game then stops its sound, releases the surface and calls
    /// <see cref="AwaitScreen"/>. Check it before every frame.
    /// </summary>
    public static bool Interrupted
    {
        get { lock (Sync) return !_active || _changed || _surface == null; }
    }

    /// <summary>
    /// Tell the app that the game stands still, and wait until it is in front with a surface again. The caller holds the
    /// surface from then on. Returns false after the timeout, still without one.
    /// </summary>
    public static bool AwaitScreen(TimeSpan? timeout = null)
    {
        long end = timeout is { } limit ? Environment.TickCount64 + (long)limit.TotalMilliseconds : long.MaxValue;
        lock (Sync)
        {
            _held = false;
            System.Threading.Monitor.PulseAll(Sync);
            while (!_active || _surface == null || _width <= 0 || _height <= 0)
            {
                long left = end - Environment.TickCount64;
                if (left <= 0) return false;
                System.Threading.Monitor.Wait(Sync, (int)Math.Min(left, 60_000));
            }
            _changed = false;
            return _held = true;
        }
    }

    /// <summary>The game has let go of the surface for good, for example because it ended.</summary>
    public static void LeaveScreen()
    {
        lock (Sync)
        {
            _held = false;
            _changed = true;
            System.Threading.Monitor.PulseAll(Sync);
        }
    }

    /// <summary>The part of the window without a notch or system bar.</summary>
    public static SafeArea Safe
    {
        get { lock (Sync) return _safe; }
    }

    internal static NativeSurface Surface
    {
        get { lock (Sync) return _surface ?? throw new InvalidOperationException("The app has no surface now."); }
    }

    internal static (int Width, int Height) Size
    {
        get { lock (Sync) return _surface == null ? (0, 0) : (_width, _height); }
    }

    internal static float Scale
    {
        get { lock (Sync) return _scale; }
    }

    internal static double Refresh
    {
        get { lock (Sync) return _refresh; }
    }

    internal static bool Active
    {
        get { lock (Sync) return _active; }
    }

    internal static void AskForKeyboard(bool shown)
    {
        lock (Sync)
        {
            if (_typing == shown) return;
            _typing = shown;
        }
        KeyboardWanted?.Invoke(shown);
    }

    internal static void StayAwake(bool awake)
    {
        lock (Sync)
        {
            if (_awake == awake) return;
            _awake = awake;
        }
        AwakeWanted?.Invoke(awake);
    }
}
