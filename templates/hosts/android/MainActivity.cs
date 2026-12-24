using System.Runtime.InteropServices;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Hardware.Input;
using Android.OS;
using Android.Runtime;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Mantis.Native;
using Mantis.Platform;
// Only this name, so that a type of the game does not hide one that the app uses.
using ProjectGame = MantisProject.ProjectGame;
using Key = Mantis.Platform.Key;

[assembly: UsesPermission(Android.Manifest.Permission.Vibrate)]
[assembly: UsesFeature("android.hardware.vulkan.version", Version = 0x400003, Required = true)]
[assembly: UsesFeature("android.hardware.touchscreen", Required = false)]
[assembly: UsesFeature("android.hardware.gamepad", Required = false)]
[assembly: Application(AppCategory = ApplicationCategories.Game, HasFragileUserData = true, AllowBackup = true
#if MANTIS_ICON
    , Icon = "@mipmap/icon"
#endif
)]

namespace MantisApp;

/// <summary>The app's one screen. It hands its surface, fingers, keys and controllers to the game's thread through <see cref="Phone"/>.</summary>
[Activity(Name = "mantis.app.MainActivity", MainLauncher = true, Exported = true, LaunchMode = LaunchMode.SingleTask,
    Theme = "@android:style/Theme.Material.NoActionBar.Fullscreen", ResizeableActivity = true,
#if MANTIS_PORTRAIT
    ScreenOrientation = ScreenOrientation.SensorPortrait,
#elif MANTIS_ANY_ORIENTATION
    ScreenOrientation = ScreenOrientation.FullUser,
#else
    ScreenOrientation = ScreenOrientation.SensorLandscape,
#endif
    // The game goes on when the phone turns or a keyboard arrives. Without this, Android starts the screen again.
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout
        | ConfigChanges.Density | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.UiMode
        | ConfigChanges.LayoutDirection | ConfigChanges.Locale | ConfigChanges.FontScale)]
public sealed class MainActivity : Activity, InputManager.IInputDeviceListener
{
    // The game outlives a screen that Android takes down in the background.
    private static bool _running;
    private static MainActivity? _current;
    private GameView _view = null!;

    protected override void OnCreate(Bundle? state)
    {
        base.OnCreate(state);
        _current = this;
        _view = new GameView(this);
        SetContentView(_view);
        FillScreen();
        // From Android 13 on, the back gesture arrives here and no longer as a key.
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new BackCallback(Back));
        ((InputManager)GetSystemService(InputService)!).RegisterInputDeviceListener(this, null);
        foreach (int device in InputDevice.GetDeviceIds()!) OnInputDeviceAdded(device);
        if (_running) return;
        _running = true;
#if MANTIS_PHONE_TEST
        if (Intent?.Extras is { } extras)
            foreach (string name in extras.KeySet()!)
                if (name.StartsWith("MANTIS_", StringComparison.Ordinal)) System.Environment.SetEnvironmentVariable(name, extras.GetString(name));
#endif
        Phone.KeyboardWanted = shown => OnScreen(screen => screen._view.Type(shown));
        Phone.AwakeWanted = awake => OnScreen(screen =>
        {
            if (awake) screen.Window!.AddFlags(WindowManagerFlags.KeepScreenOn);
            else screen.Window!.ClearFlags(WindowManagerFlags.KeepScreenOn);
        });
        Phone.VibrationWanted = Vibrate;
        var clipboard = (Android.Content.ClipboardManager)GetSystemService(ClipboardService)!;
        Phone.ReadClipboard = () => clipboard.PrimaryClip is { ItemCount: > 0 } clip ? clip.GetItemAt(0)?.CoerceToText(Application.Context) : null;
        Phone.WriteClipboard = text => clipboard.PrimaryClip = ClipData.NewPlainText(null, text);
        PhonePlayer.Start(() => new ProjectGame(), Ended, line => Android.Util.Log.Info("Mantis", line));
    }

    private static void OnScreen(Action<MainActivity> act) => _current?.RunOnUiThread(() =>
    {
        if (_current is { IsDestroyed: false } screen) act(screen);
    });

    private static void Ended(Exception? error)
    {
        _running = false;
        OnScreen(screen =>
        {
            if (error == null) screen.FinishAndRemoveTask();
            else new AlertDialog.Builder(screen).SetTitle("The game stopped")!.SetMessage(error.Message)!
                .SetPositiveButton("Close", (_, _) => screen.FinishAndRemoveTask())!.SetCancelable(false)!.Show();
        });
    }

    private static void Vibrate(float strength, int milliseconds)
    {
        if (milliseconds <= 0 || strength <= 0 || _current?.GetSystemService(VibratorService) is not Vibrator { HasVibrator: true } motor) return;
        motor.Vibrate(VibrationEffect.CreateOneShot(milliseconds, Math.Clamp((int)(strength * 255), 1, 255)));
    }

    // Draw below a notch and hide the system's bars until the player swipes them in.
    private void FillScreen()
    {
        var window = Window!;
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
            window.Attributes!.LayoutInDisplayCutoutMode = OperatingSystem.IsAndroidVersionAtLeast(30)
                ? LayoutInDisplayCutoutMode.Always : LayoutInDisplayCutoutMode.ShortEdges;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            window.SetDecorFitsSystemWindows(false);
            if (window.InsetsController is not { } bars) return;
            bars.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
            bars.Hide(WindowInsets.Type.SystemBars());
        }
        // Before Android 11 this is the only way.
        else window.DecorView.SystemUiFlags = SystemUiFlags.ImmersiveSticky | SystemUiFlags.HideNavigation | SystemUiFlags.Fullscreen
            | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutStable;
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) FillScreen();
    }

    protected override void OnResume()
    {
        base.OnResume();
        Phone.Resume();
    }

    protected override void OnPause()
    {
        Phone.Pause();
        base.OnPause();
    }

    protected override void OnDestroy()
    {
        ((InputManager)GetSystemService(InputService)!).UnregisterInputDeviceListener(this);
        if (_current == this) _current = null;
        base.OnDestroy();
    }

    private void Back()
    {
        if (!Phone.TakesBack)
        {
            MoveTaskToBack(true);
            return;
        }
        Phone.Key(Key.Escape, true);
        Phone.Key(Key.Escape, false);
    }

    public override bool DispatchKeyEvent(KeyEvent? e)
    {
        if (e == null) return false;
        bool down = e.Action == KeyEventActions.Down;
        if (e.Action is not (KeyEventActions.Down or KeyEventActions.Up)) return base.DispatchKeyEvent(e);
        if (PadKeys.Button(e.KeyCode) is { } button)
        {
            Phone.PadButton(e.DeviceId, PadName(e.Device), button, down);
            return true;
        }
        if (e.KeyCode == Keycode.Back)
        {
            if (!down) Back();
            return true;
        }
        if (PadKeys.Key(e.KeyCode) is not { } key) return base.DispatchKeyEvent(e);
        Phone.Key(key, down, e.RepeatCount > 0);
        if (down && e.UnicodeChar is >= 32 and var letter) Phone.Text(char.ConvertFromUtf32(letter));
        return true;
    }

    public override bool DispatchGenericMotionEvent(MotionEvent? e)
    {
        if (e == null || (e.Source & InputSourceType.Joystick) != InputSourceType.Joystick || e.Action != MotionEventActions.Move)
            return base.DispatchGenericMotionEvent(e);
        string name = PadName(e.Device);
        void Axis(PadAxis axis, float value) => Phone.PadAxis(e.DeviceId, name, axis, value);
        Axis(PadAxis.LeftX, e.GetAxisValue(Android.Views.Axis.X));
        Axis(PadAxis.LeftY, e.GetAxisValue(Android.Views.Axis.Y));
        Axis(PadAxis.RightX, e.GetAxisValue(Android.Views.Axis.Z));
        Axis(PadAxis.RightY, e.GetAxisValue(Android.Views.Axis.Rz));
        Axis(PadAxis.LeftTrigger, Math.Max(e.GetAxisValue(Android.Views.Axis.Ltrigger), e.GetAxisValue(Android.Views.Axis.Brake)));
        Axis(PadAxis.RightTrigger, Math.Max(e.GetAxisValue(Android.Views.Axis.Rtrigger), e.GetAxisValue(Android.Views.Axis.Gas)));
        // Most controllers report the cross as two axes, and some as keys.
        float x = e.GetAxisValue(Android.Views.Axis.HatX), y = e.GetAxisValue(Android.Views.Axis.HatY);
        Phone.PadButton(e.DeviceId, name, PadButton.DPadLeft, x < -.5f);
        Phone.PadButton(e.DeviceId, name, PadButton.DPadRight, x > .5f);
        Phone.PadButton(e.DeviceId, name, PadButton.DPadUp, y < -.5f);
        Phone.PadButton(e.DeviceId, name, PadButton.DPadDown, y > .5f);
        return true;
    }

    private static string PadName(InputDevice? device) => device?.Name ?? "Gamepad";

    public void OnInputDeviceAdded(int deviceId)
    {
        if (InputDevice.GetDevice(deviceId) is { } device && (device.Sources & InputSourceType.Gamepad) == InputSourceType.Gamepad)
            Phone.PadFound(deviceId, PadName(device));
    }

    public void OnInputDeviceChanged(int deviceId) { }
    public void OnInputDeviceRemoved(int deviceId) => Phone.PadGone(deviceId);

    [System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
    private sealed class BackCallback(Action back) : Java.Lang.Object, Android.Window.IOnBackInvokedCallback
    {
        public void OnBackInvoked() => back();
    }
}

/// <summary>The surface that the game draws into, which also takes touches and the on-screen keyboard's text.</summary>
internal sealed partial class GameView : SurfaceView, ISurfaceHolderCallback
{
    [LibraryImport("android")] private static partial nint ANativeWindow_fromSurface(nint env, nint surface);
    [LibraryImport("android")] private static partial void ANativeWindow_release(nint window);

    private nint _window;
    private bool _typing;
    private (int Width, int Height) _wanted, _got;

    public GameView(Context context) : base(context)
    {
        Holder!.AddCallback(this);
        Focusable = FocusableInTouchMode = true;
        LayoutChange += (_, _) => Fit();
        RequestFocus();
    }

    public void SurfaceCreated(ISurfaceHolder holder)
    {
        _wanted = _got = default;
        _window = ANativeWindow_fromSurface(JNIEnv.Handle, holder.Surface!.Handle);
    }

    public void SurfaceChanged(ISurfaceHolder holder, Android.Graphics.Format format, int width, int height)
    {
        _got = (width, height);
        Fit();
    }

    // Android scales a smaller surface up to the screen on its way out, which costs nothing.
    private void Fit()
    {
        if (_window == 0 || _got.Width == 0 || Width <= 0 || Height <= 0) return;
        var picture = Phone.PictureSize(Width, Height);
        if (picture != _got && picture != _wanted)
        {
            _wanted = picture;
            Holder!.SetFixedSize(picture.Width, picture.Height);
            return;
        }
        float density = Resources!.DisplayMetrics!.Density;
        var safe = default(SafeArea);
        if (OperatingSystem.IsAndroidVersionAtLeast(28) && RootWindowInsets?.DisplayCutout is { } cutout)
            safe = new((float)cutout.SafeInsetLeft / Width, (float)cutout.SafeInsetTop / Height,
                (float)cutout.SafeInsetRight / Width, (float)cutout.SafeInsetBottom / Height);
        Phone.SetSurface(new(SurfaceKind.AndroidWindow, 0, _window), _got.Width, _got.Height, density * _got.Width / Width,
            Display?.RefreshRate ?? 60, safe);
    }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        Phone.LoseSurface();
        if (_window != 0) ANativeWindow_release(_window);
        _window = 0;
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e == null || Width <= 0 || Height <= 0) return false;
        void Report(EventKind phase, int i) => Phone.Touch(phase, e.GetPointerId(i), e.GetX(i) / Width, e.GetY(i) / Height);
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down or MotionEventActions.PointerDown: Report(EventKind.TouchDown, e.ActionIndex); break;
            case MotionEventActions.Up or MotionEventActions.PointerUp: Report(EventKind.TouchUp, e.ActionIndex); break;
            case MotionEventActions.Move: for (int i = 0; i < e.PointerCount; i++) Report(EventKind.TouchMotion, i); break;
            case MotionEventActions.Cancel: for (int i = 0; i < e.PointerCount; i++) Report(EventKind.TouchCancelled, i); break;
            default: return base.OnTouchEvent(e);
        }
        return true;
    }

    /// <summary>Show or hide the on-screen keyboard.</summary>
    public void Type(bool shown)
    {
        _typing = shown;
        if (Context!.GetSystemService(Context.InputMethodService) is not InputMethodManager keyboard) return;
        if (shown)
        {
            RequestFocus();
            keyboard.RestartInput(this);
            keyboard.ShowSoftInput(this, ShowFlags.Implicit);
        }
        else keyboard.HideSoftInputFromWindow(WindowToken, 0);
    }

    public override bool OnCheckIsTextEditor() => _typing;

    public override IInputConnection? OnCreateInputConnection(EditorInfo? info)
    {
        if (!_typing || info == null) return null;
        // Games take whole characters, one after the other, so ask for a keyboard that does not compose words.
        info.InputType = InputTypes.ClassText | InputTypes.TextVariationVisiblePassword | InputTypes.TextFlagNoSuggestions;
        info.ImeOptions = ImeFlags.NoFullscreen | ImeFlags.NoExtractUi | (ImeFlags)ImeAction.Done;
        return new Typed(this);
    }

    private sealed class Typed(View view) : BaseInputConnection(view, false)
    {
        private static void Tap(Key key)
        {
            Phone.Key(key, true);
            Phone.Key(key, false);
        }

        public override bool CommitText(Java.Lang.ICharSequence? text, int newCursorPosition)
        {
            if (text?.ToString() is { } typed)
                if (typed == "\n") Tap(Key.Return);
                else Phone.Text(typed);
            return true;
        }

        public override bool SetComposingText(Java.Lang.ICharSequence? text, int newCursorPosition) => true;

        public override bool DeleteSurroundingText(int beforeLength, int afterLength)
        {
            for (int i = 0; i < beforeLength; i++) Tap(Key.Backspace);
            return true;
        }

        public override bool PerformEditorAction(ImeAction actionCode)
        {
            Tap(Key.Return);
            return true;
        }
    }
}
