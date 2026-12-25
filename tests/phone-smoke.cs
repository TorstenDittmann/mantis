// Play a game through the phone layer without a phone: this process is the app, with a desktop window as its surface.
// Fingers steer, the app goes to the background and comes back with another surface, and the game's own menu ends it.
// tests/android-smoke.cs and tests/ios-smoke.cs run the real apps.
// Usage: dotnet run tests/phone-smoke.cs. On Linux it starts xvfb-run by itself.
// CI input: Play with touches, leave the app and come back to another surface
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Native;
using Mantis.Platform;
using Mantis.Rendering;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("MANTIS_PHONE_INNER") == null)
    {
        var result = Command.Run("xvfb-run", ["-a", "-s", "-screen 0 1280x1024x24", Environment.ProcessPath!, .. args], environment: new Dictionary<string, string>
        {
            ["MANTIS_PHONE_INNER"] = "1", ["MANTIS_AUDIO_DRIVER"] = "dummy", ["MANTIS_VIDEO_DRIVER"] = "x11",
            // The graphics card refuses what an iPhone could not draw.
            ["MANTIS_GPU_LIMITS"] = "iphone"
        }, timeout: TimeSpan.FromMinutes(3));
        Console.Write(result.Output);
        Check.That(result.Code == 0, (result.Output, result.Error));
        return Task.CompletedTask;
    }
    var first = Window.Open("phone", 640, 360);
    Phone.Enable();
    var (keyboard, shakes, awake) = (new List<bool>(), new List<int>(), new List<bool>());
    Phone.KeyboardWanted = keyboard.Add;
    Phone.VibrationWanted = (_, milliseconds) => shakes.Add(milliseconds);
    Phone.AwakeWanted = awake.Add;
    using var ended = new ManualResetEventSlim();
    Exception? error = null;
    PhonePlayer.Start(() => new TouchGame(), e => { error = e; ended.Set(); });

    // Nothing plays before the app has a surface and is in front.
    Thread.Sleep(200);
    Check.That(TouchGame.Current?.Tick is null or 0, "the game ran without a screen");
    Phone.SetSurface(first.Surface(), 640, 360, 1, 60, default);
    Phone.Resume();
    var game = Until("the game starts", () => TouchGame.Current is { Tick: > 20 } running ? running : null);

    // The left thumb walks, the right one looks around, and both at once.
    Phone.Touch(EventKind.TouchDown, 1, .15, .75);
    Phone.Touch(EventKind.TouchMotion, 1, .15, .60);
    Phone.Touch(EventKind.TouchDown, 2, .6, .3);
    for (int i = 0; i < 5; i++) Phone.Touch(EventKind.TouchMotion, 2, .6 + .02 * i, .3);
    Until("the stick walks forward", () => game.Last.MoveY > .9 ? game : null);
    Until("the finger turns right", () => game.Turned > .2 ? game : null);
    Phone.Touch(EventKind.TouchUp, 1, .15, .60);
    Phone.Touch(EventKind.TouchUp, 2, .7, .3);
    Until("the thumb is up", () => game.Last.MoveY == 0 ? game : null);

    // The first button is in the corner, 76 by 72 units from it.
    double x = (640 - 76) / 640.0, y = (360 - 72) / 360.0;
    Phone.Touch(EventKind.TouchDown, 3, x, y);
    Until("Jump is down", () => (game.Last.Held & PlayerButtons.Jump) != 0 ? game : null);
    Phone.Touch(EventKind.TouchUp, 3, x, y);
    Until("Jump is up", () => game.Last.Held == 0 ? game : null);
    Check.That(game.Jumps == 1, $"one tap jumped {game.Jumps} times");
    Until("the phone shakes", () => shakes is [40] ? game : null);

    // The app goes to the background: play stands still at once and does not catch up later.
    Phone.Touch(EventKind.TouchDown, 4, .15, .75);
    Phone.Touch(EventKind.TouchMotion, 4, .30, .75);
    Until("the stick walks right", () => game.Last.MoveX > .9 ? game : null);
    var timer = Stopwatch.StartNew();
    Phone.Pause();
    Check.That(timer.ElapsedMilliseconds < 2000, $"leaving took {timer.ElapsedMilliseconds} ms");
    int left = game.Tick;
    Thread.Sleep(500);
    Check.That(game.Tick == left, "the game played on in the background");

    // The system takes the surface and has one of another shape when the player is back.
    Phone.LoseSurface();
    Phone.Enable(false);
    var second = Window.Open("phone", 360, 640);
    first.Dispose();
    Phone.Enable();
    Phone.SetSurface(second.Surface(), 360, 640, 1, 60, new(0, .1f, 0, 0));
    Phone.Resume();
    Until("the game goes on", () => game.Tick > left + 5 ? game : null);
    Check.That(game.Tick < left + 60, $"the game caught up {game.Tick - left} ticks");
    Until("the picture has the new shape", () => game.Output == new OutputSize(360, 640) ? game : null);
    Check.That(game.Pauses == 1 && game.Last.MoveX == 0, $"back after {game.Pauses} pauses, moving {game.Last.MoveX}");

    // The back gesture pauses too, and text comes from the on-screen keyboard.
    Check.That(Phone.TakesBack, "the game has a use for the back gesture");
    Phone.Key(Key.Escape, true);
    Phone.Key(Key.Escape, false);
    Until("back is Pause", () => game.Pauses == 2 ? game : null);
    Phone.Text("nobody asked");
    game.Asks = true;
    Until("the keyboard opens", () => keyboard is [true] ? game : null);
    Phone.Text("héy");
    Until("the text arrives", () => game.Typed == "héy" ? game : null);
    game.Asks = false;
    Until("the keyboard closes", () => keyboard is [true, false] ? game : null);

    // A controller works like on a desktop and clears the screen of buttons.
    Phone.PadFound(7, "Pad");
    Until("the controller connects", () => Gamepads.Connected() is [var pad] && Gamepads.IsOpen(pad) ? game : null);
    Phone.PadButton(7, "Pad", PadButton.South, true);
    Until("the controller jumps", () => game.Jumps == 2 ? game : null);
    Phone.PadGone(7);
    Until("the button is up without the controller", () => game.Last.Held == 0 ? game : null);

    Check.That(awake is [true, ..], "the screen stays on");
    game.Over = true;
    Check.That(ended.Wait(10_000), "the game did not end");
    Check.That(error == null, error?.ToString());
    timer.Restart();
    Phone.LoseSurface();
    Check.That(timer.ElapsedMilliseconds < 500, "a game that ended still holds the surface");
    second.Dispose();
    Console.WriteLine($"{{\"ticks\":{game.Tick},\"pauses\":{game.Pauses}}}");
    return Task.CompletedTask;
});

static T Until<T>(string what, Func<T?> found) where T : class
{
    var timer = Stopwatch.StartNew();
    while (timer.Elapsed.TotalSeconds < 30)
    {
        if (found() is { } result) return result;
        Thread.Sleep(5);
    }
    throw new InvalidOperationException($"Waited in vain: {what}.");
}

sealed class TouchGame : CommandGame
{
    public static volatile TouchGame? Current;
    private readonly Scene _scene = new() { ClearColor = new(.1f, .2f, .3f, 1) };
    private readonly System.Text.StringBuilder _typed = new();
    public volatile bool Asks, Over;
    public PlayerCommand Last { get; private set; }
    public double Turned { get; private set; }
    public int Jumps { get; private set; }
    public int Pauses { get; private set; }
    public string Typed => _typed.ToString();

    public TouchGame() => _scene.Batches.Add(new(Geometry.Cube, [new(Matrix4x4.CreateScale(.5f), Vector4.One)]));

    public override string Title => "Touch";
    public override bool EscapePauses => true;
    public override bool CanPause => Tick > 0;
    public override bool WantsTextInput => Asks;
    public override bool IsComplete => Over;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([]);
    public override JsonObject State => new() { ["jumps"] = Jumps };
    public override Rumble? RumbleFor(GameEvent item) => new(1, 0, 40);
    protected override void OnReset() => Current = this;

    protected override void OnCommand(PlayerCommand command)
    {
        Last = command;
        Turned += command.LookX;
        if (command.Text.Value != 0) _typed.Append(command.Text);
        if ((command.Pressed & PlayerButtons.Pause) != 0) Pauses++;
        if ((command.Pressed & PlayerButtons.Jump) == 0) return;
        Jumps++;
        Emit(new("jump", "player"));
    }

    // The same scene every frame, as many games do. The controls must not pile up in it.
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        _scene.Batches.Count == 1 ? _scene : throw new InvalidOperationException("The host left its controls in the scene.");
}
