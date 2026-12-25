namespace Mantis.Platform;

/// <summary>The one full-screen window of a phone app. <see cref="Phone"/> has what the app reports about it.</summary>
internal sealed class PhoneWindow : WindowBackend
{
    public override string Driver => OperatingSystem.IsAndroid() ? "android" : OperatingSystem.IsIOS() ? "ios" : "phone";
    public override (int Width, int Height) PixelSize => Phone.Size;
    public override float DisplayScale => Phone.Scale;
    public override bool HasFocus => Phone.Active;
    public override NativeSurface Surface() => Phone.Surface;

    public override void SetTextInput(bool enabled) => Phone.AskForKeyboard(enabled);
    public override void HoldDisplay(bool hold) => Phone.StayAwake(hold);
    public override string? GetClipboard() => Phone.ReadClipboard?.Invoke();

    public override bool SetClipboard(string text)
    {
        if (Phone.WriteClipboard is not { } write) return false;
        write(text);
        return true;
    }

    public static void Commit(string text) => PushText(text);

    public override IReadOnlyList<Monitor> Monitors() => [CurrentMonitor()];

    public override Monitor CurrentMonitor()
    {
        var (width, height) = Phone.Size;
        var mode = new DisplayMode(width, height, Phone.Refresh);
        return new("phone", "Screen", 0, 0, width, height, Phone.Scale, true, mode, [mode]);
    }

    // The app always covers the screen and has no pointer, title or icon that a game could change.
    public override void SetTitle(string title) { }
    public override void SetRelativeMouse(bool enabled) { }
    public override bool Resize(int width, int height) => false;
    public override void MoveToMonitor(Monitor monitor) { }
    public override bool SetMode(WindowMode mode, Monitor? monitor, DisplayMode? displayMode) => mode != WindowMode.ExclusiveFullscreen;
    public override void SetIcon(int width, int height, ReadOnlySpan<byte> rgba) { }
    public override void SetCursor(CursorState state) { }
    public override (double X, double Y)? CursorPosition() => null;
    public override bool WarpCursor(double x, double y) => false;
    public override void Pump() { }
    public override void Dispose()
    {
        Phone.AskForKeyboard(false);
        Phone.StayAwake(false);
    }
}
