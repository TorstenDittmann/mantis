using CoreAnimation;
using CoreGraphics;
using Foundation;
using Mantis.Native;
using Mantis.Platform;
using ObjCRuntime;
using UIKit;
// Only this name, so that a type of the game does not hide one that the app uses.
using ProjectGame = MantisProject.ProjectGame;
using Key = Mantis.Platform.Key;

namespace MantisApp;

internal static class Program
{
    private static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}

[Register("AppDelegate")]
internal sealed class AppDelegate : UIApplicationDelegate
{
    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions) => true;

    public override UISceneConfiguration GetConfiguration(UIApplication application, UISceneSession session, UISceneConnectionOptions options) =>
        UISceneConfiguration.Create("Default Configuration", session.Role);
}

/// <summary>The app's one screen. The game starts with it, and stands still while the player is elsewhere.</summary>
[Register("SceneDelegate")]
internal sealed class SceneDelegate : UIResponder, IUIWindowSceneDelegate
{
    private static GameController? _screen;

    [Export("window")]
    public UIWindow? Window { get; set; }

    [Export("scene:willConnectToSession:options:")]
    public void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
    {
        if (scene is not UIWindowScene windowScene) return;
        bool first = _screen == null;
        _screen = new GameController();
        Window = new UIWindow(windowScene) { RootViewController = _screen };
        Window.MakeKeyAndVisible();
        if (first) StartGame();
    }

    [Export("sceneDidBecomeActive:")]
    public void DidBecomeActive(UIScene scene) => Phone.Resume();

    // iOS ends an app that still draws in the background, so this returns only once the game stands still.
    [Export("sceneWillResignActive:")]
    public void WillResignActive(UIScene scene) => Phone.Pause();

    private static void StartGame()
    {
        Phone.KeyboardWanted = shown => OnMain(() => _screen?.Type(shown));
        Phone.AwakeWanted = awake => OnMain(() => UIApplication.SharedApplication.IdleTimerDisabled = awake);
        Phone.VibrationWanted = (strength, _) => OnMain(() =>
        {
            using var motor = new UIImpactFeedbackGenerator(strength > .6f ? UIImpactFeedbackStyle.Heavy : UIImpactFeedbackStyle.Medium);
            motor.ImpactOccurred(Math.Clamp(strength, .1f, 1));
        });
        Phone.ReadClipboard = () => UIPasteboard.General.String;
        Phone.WriteClipboard = text => UIPasteboard.General.String = text;
        PhonePlayer.Start(() => new ProjectGame(), Ended, Console.WriteLine);
    }

    // An iOS app has no way to leave. A game that ends through its own menu starts again.
    private static void Ended(Exception? error) => OnMain(() =>
    {
        if (error == null || _screen == null)
        {
            StartGame();
            return;
        }
        var notice = UIAlertController.Create("The game stopped", error.Message, UIAlertControllerStyle.Alert);
        notice.AddAction(UIAlertAction.Create("Start again", UIAlertActionStyle.Default, _ => StartGame()));
        _screen.PresentViewController(notice, true, null);
    });

    private static void OnMain(Action act) => UIApplication.SharedApplication.BeginInvokeOnMainThread(act);
}

internal sealed class GameController : UIViewController
{
    private readonly GameView _view = new();

    public override void LoadView() => View = _view;
    public override bool PrefersStatusBarHidden() => true;
    // The first swipe from an edge belongs to the game, and the second one to the system.
    public override UIRectEdge PreferredScreenEdgesDeferringSystemGestures => UIRectEdge.All;
    public override bool CanBecomeFirstResponder => true;

    public override UIInterfaceOrientationMask GetSupportedInterfaceOrientations() =>
#if MANTIS_PORTRAIT
        UIInterfaceOrientationMask.Portrait;
#elif MANTIS_ANY_ORIENTATION
        UIInterfaceOrientationMask.All;
#else
        UIInterfaceOrientationMask.Landscape;
#endif

    public override void ViewDidAppear(bool animated)
    {
        base.ViewDidAppear(animated);
        BecomeFirstResponder();
    }

    public void Type(bool shown)
    {
        if (shown) _view.BecomeFirstResponder();
        else
        {
            _view.ResignFirstResponder();
            BecomeFirstResponder();
        }
    }

    // UIKit numbers keys as the USB standard does, and so does Mantis.
    private static void Report(NSSet<UIPress> presses, bool down)
    {
        foreach (UIPress press in presses)
            if (press.Key is { } key) Phone.Key((Key)(int)key.KeyCode, down);
    }

    public override void PressesBegan(NSSet<UIPress> presses, UIPressesEvent? evt) => Report(presses, true);
    public override void PressesEnded(NSSet<UIPress> presses, UIPressesEvent? evt) => Report(presses, false);
    public override void PressesCancelled(NSSet<UIPress> presses, UIPressesEvent? evt) => Report(presses, false);
}

/// <summary>The Metal layer that the game draws into, which also takes touches and the on-screen keyboard's text.</summary>
[Register("GameView")]
internal sealed class GameView : UIView, IUIKeyInput
{
    [Export("layerClass")]
    public static Class LayerClass() => new(typeof(CAMetalLayer));

    public GameView()
    {
        MultipleTouchEnabled = true;
        BackgroundColor = UIColor.Black;
    }

    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        Fit();
    }

    public override void SafeAreaInsetsDidChange()
    {
        base.SafeAreaInsetsDidChange();
        Fit();
    }

    private void Fit()
    {
        if (Window is not { } window || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var screen = window.WindowScene?.Screen ?? UIScreen.MainScreen;
        double width = Bounds.Width, height = Bounds.Height, scale = screen.Scale;
        ContentScaleFactor = (System.Runtime.InteropServices.NFloat)scale;
        var picture = Phone.PictureSize((int)Math.Round(width * scale), (int)Math.Round(height * scale));
        var safe = SafeAreaInsets;
        Phone.SetSurface(new(SurfaceKind.MetalLayer, 0, Layer.Handle), picture.Width, picture.Height, (float)(picture.Width / width),
            screen.MaximumFramesPerSecond, new((float)(safe.Left / width), (float)(safe.Top / height), (float)(safe.Right / width), (float)(safe.Bottom / height)));
    }

    private void Report(NSSet touches, EventKind phase)
    {
        foreach (UITouch touch in touches)
        {
            var at = touch.LocationInView(this);
            Phone.Touch(phase, (nint)touch.Handle, at.X / Bounds.Width, at.Y / Bounds.Height);
        }
    }

    public override void TouchesBegan(NSSet touches, UIEvent? evt) => Report(touches, EventKind.TouchDown);
    public override void TouchesMoved(NSSet touches, UIEvent? evt) => Report(touches, EventKind.TouchMotion);
    public override void TouchesEnded(NSSet touches, UIEvent? evt) => Report(touches, EventKind.TouchUp);
    public override void TouchesCancelled(NSSet touches, UIEvent? evt) => Report(touches, EventKind.TouchCancelled);

    // The keyboard shows while this view is the first responder.
    public override bool CanBecomeFirstResponder => true;
    public bool HasText => true;
    public UITextAutocapitalizationType AutocapitalizationType { get; set; } = UITextAutocapitalizationType.None;
    public UITextAutocorrectionType AutocorrectionType { get; set; } = UITextAutocorrectionType.No;
    public UIKeyboardType KeyboardType { get; set; } = UIKeyboardType.Default;
    public UIKeyboardAppearance KeyboardAppearance { get; set; } = UIKeyboardAppearance.Dark;
    public UIReturnKeyType ReturnKeyType { get; set; } = UIReturnKeyType.Done;
    public bool EnablesReturnKeyAutomatically { get; set; }
    public bool SecureTextEntry { get; set; }
    public UITextSpellCheckingType SpellCheckingType { get; set; } = UITextSpellCheckingType.No;

    public void InsertText(string text)
    {
        if (text == "\n") Tap(Key.Return);
        else Phone.Text(text);
    }

    public void DeleteBackward() => Tap(Key.Backspace);

    private static void Tap(Key key)
    {
        Phone.Key(key, true);
        Phone.Key(key, false);
    }
}
