using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Graphics;
using Mantis.Platform;
using Mantis.Rendering;

namespace Mantis.Native;

/// <summary>
/// Plays a game on a phone or tablet. The app around it owns the screen and reports to <see cref="Phone"/>, and the
/// game runs here on a thread of its own. When the player leaves the app, the game stands still, gives the screen and
/// the sound back and goes on where it was. See docs/phones.md.
/// </summary>
public sealed class PhonePlayer
{
    private readonly Func<Game.Game> _create;
    private readonly Action<string> _report;
    private readonly int _reportFrames;
    private Game.Game _game = null!;
    private GameSession _session = null!;
    private NativeHost _host = null!;
    private NativeAudio _audio = null!;
    private TouchControls _touch = null!;
    private Stopwatch _clock = null!;
    private int _pauses;
    private JsonObject? _recorded;
    private bool _keepOpening;

    private PhonePlayer(Func<Game.Game> create, Action<string> report)
    {
        (_create, _report) = (create, report);
        _reportFrames = int.TryParse(Environment.GetEnvironmentVariable("MANTIS_REPORT_FRAMES"), CultureInfo.InvariantCulture, out int n) ? n : 0;
    }

    /// <summary>
    /// Start the game on its own thread and return. <paramref name="ended"/> runs there when the game is over: null
    /// after its own menu ended it, or the error that did. <paramref name="log"/> takes lines for the system's log.
    /// </summary>
    public static void Start(Func<Game.Game> create, Action<Exception?> ended, Action<string>? log = null)
    {
        Action<string> write = log ?? Console.Error.WriteLine;
        // The main thread of a desktop has 8 MB, and games are tested there.
        new Thread(() =>
        {
            Exception? error = null;
            CrashReporter? crashes = null;
            try
            {
                var assembly = create.Method.Module.Assembly;
                crashes = new CrashReporter(assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "Game", assembly);
                new PhonePlayer(create, write).Play(crashes);
            }
            catch (Exception e)
            {
                error = e;
                write($"Mantis: {e}");
                if (crashes?.Report(e) is { } path) write($"Crash report: {path}");
            }
            finally
            {
                Phone.LeaveScreen();
                crashes?.Dispose();
            }
            ended(error);
        }, 8 << 20) { IsBackground = true, Name = "Mantis game" }.Start();
    }

    private void Play(CrashReporter crashes)
    {
        _game = _create();
        crashes.Title = _game.Title;
        if (!_game.Cinematic && _game is IProfileGame player)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
            if (string.IsNullOrEmpty(local)) throw new IOException("No local profile directory is available.");
            player.Profile.OpenFiles(Path.Combine(local, "Mantis", "Profiles"));
        }
        if (_game is ICrashReportGame crashed && crashes.TakePrevious() is { } previous) crashed.PreviousCrash(previous);
        _session = new GameSession(_game, 0);
        _session.KeepRecentInputs();
        _session.ReportRuns();
        crashes.Session = _session;
        _session.Seek(0);
        ILiveControls? controls = _game.Cinematic ? null : _game switch
        {
            PartyGame party => new PartyLive(_session, new(party)),
            CommandGame project => new LiveControls(project.Bindings, project.EscapePauses),
            _ => null
        };
        _touch = new(_game);
        Phone.AwaitScreen();
        // The window has the size of the screen, whatever this asks for.
        using var host = _host = new NativeHost(1280, 720, offscreen: false, _game.Title) { EveryPad = _game is PartyGame };
        using var audio = _audio = new NativeAudio();
        crashes.Attach(host);
        _clock = Stopwatch.StartNew();
        Prepare();
        Loop(crashes, controls);
        host.DropSurface();
    }

    // Wait while the player is somewhere else. Returns whether time passed that the game must not catch up with.
    private bool StandStill()
    {
        if (!Phone.Interrupted) return false;
        _pauses++;
        _audio.Suspend();
        _host.DropSurface();
        Phone.AwaitScreen();
        _host.RestoreSurface();
        _host.ResetHistory();
        _audio.Resume();
        return true;
    }

    // The game's own loading and the first pictures' shaders, behind a bar.
    private void Prepare()
    {
        var hud = new Hud();
        void Bar(float done)
        {
            StandStill();
            // Touches before there is something to touch mean nothing.
            foreach (var _ in _host.PollInputs(false)) { }
            var scene = new Scene { ClearColor = new(.02f, .027f, .06f, 1) };
            hud.Begin((float)_host.Width / _host.Height);
            hud.Meter(new(hud.Width / 2 - 80, hud.Height / 2 - 1, 160, 2), done, new(1, 1, 1, .12f), new(1, .94f, .8f, 1));
            hud.AppendTo(scene);
            _host.Draw(scene);
        }
        _game.Output = new(_host.Width, _host.Height);
        foreach (float done in _game.Loading()) Bar(Math.Clamp(done, 0, 1));
        int looks = 0;
        foreach (var look in _session.Opening(true, (float)_host.Width / _host.Height))
        {
            _host.UploadCacheLimit = _game.KeptUploads / 2;
            _host.Prepare(look);
            looks++;
            Bar(0);
        }
        int total = _host.PendingPipelines;
        for (int left = total; left > 0; left = _host.BuildPrepared()) Bar(1 - (float)left / total);
        // A game without looks keeps its opening only until the next frame shows it.
        _keepOpening = looks == 1;
    }

    private void Loop(CrashReporter crashes, ILiveControls? controls)
    {
        bool is3D = true, party = _game is PartyGame;
        int cuts = 0;
        var pending = new Queue<GameInput>();
        var effects = new AudioPlayer(_audio);
        var clock = new FixedClock(Game.Game.TicksPerSecond);
        var previous = _clock.Elapsed;
        bool Editing() => _game is CommandGame { WantsTextInput: true, IsComplete: false };
        bool Pauses() => _game is CommandGame { EscapePauses: true, IsComplete: false };
        bool editing = Editing();
        void Restart()
        {
            _audio.Stop();
            pending.Clear();
            controls?.Reset();
            _session.Seek(0);
            _host.ResetHistory();
        }
        while (true)
        {
            // Such a game ends through its own menu.
            if (_game is CommandGame { EscapePauses: true, IsComplete: true }) return;
            crashes.Frame(_game.Tick);
            crashes.Check(_audio);
            if (StandStill()) previous = _clock.Elapsed;
            _host.Trace.Enter(FramePhase.Events);
            Arrange();
            Phone.TakesBack = editing || Pauses();
            foreach (var input in _host.PollInputs(controls != null, editing))
            {
                switch (input.Name)
                {
                    case "touchdown" when editing:
                        // The player put the keyboard away and wants it back.
                        _host.Window!.TextInput = false;
                        _host.Window.TextInput = true;
                        break;
                    case "touchdown": _touch.Down(input.Finger, input.Value, input.Y, _clock.Elapsed.TotalSeconds); break;
                    case "touchmove": _touch.Move(input.Finger, input.Value, input.Y); break;
                    case "touchup" or "touchcancel": _touch.Up(input.Finger); break;
                    case "blur":
                        _touch.Cancel();
                        Take(input);
                        // The player comes back to the game's menu instead of into the middle of play.
                        if (_game is CommandGame { CanPause: true, IsComplete: false } && !party) Tap("touch.Pause");
                        break;
                    case "quit": return;
                    default:
                        // Someone plays with a controller or keys, and the screen is free of buttons for them.
                        if (input.Code != null && Math.Abs(input.Value) > .5) _touch.Visible = false;
                        Take(input);
                        break;
                }
            }
            while (_touch.TryTake(out var touched)) Take(new(touched.Name, touched.X, touched.Y));

            var now = _clock.Elapsed;
            int steps = clock.Advance(now - previous);
            previous = now;
            _host.Trace.Enter(FramePhase.Simulation);
            int stepped = 0;
            bool held = false;
            for (int i = 0; i < steps; i++)
            {
                if (_game.Cinematic && _game.IsComplete)
                {
                    _session.Seek(0);
                    _host.ResetHistory();
                    continue;
                }
                if (_session.Finished) break;
                if (!(controls != null ? controls.Step(_session, editing)
                    : _session.Step(pending.TryDequeue(out var action) ? action : GameInput.None)))
                {
                    held = true;
                    break;
                }
                if (controls != null && editing != Editing())
                {
                    controls.Reset();
                    editing = !editing;
                }
                stepped++;
                effects.Advance(_session);
                if (!_session.Played) continue;
                foreach (var item in _game.Events)
                    if (_game.RumbleFor(item) is { } rumble) Shake(item, rumble, controls);
            }
            held |= _session.Finished && !_game.Cinematic;
            _touch.Finished = held && _session.Finished;
            if (held) _audio.HoldLoops();
            _host.Trace.Stepped(_game.Tick, stepped);
            _host.Trace.Enter(FramePhase.Host);
            float blend = _session.Blend(held ? 1 : clock.Blend);
            if (cuts != _game.TimeControl.Cuts)
            {
                cuts = _game.TimeControl.Cuts;
                _host.ResetHistory();
            }
            Draw(blend);
            if (_reportFrames > 0 && _host.Presentation.Presented % _reportFrames == 0) Report();

            void Tap(string name)
            {
                Take(new(name));
                Take(new(name, 0));
            }

            void Take(NativeInput input)
            {
                string key = input.Name;
                if (_game.Cinematic)
                {
                    if (!_game.Orbits) return;
                    if (key == "drag") _game.ViewerOrbit = _game.ViewerOrbit.Drag((float)input.Value, (float)input.Y);
                    else if (key == "wheel") _game.ViewerOrbit = _game.ViewerOrbit.Scroll((float)input.Value);
                    else if (key == "doubleclick") _game.ViewerOrbit = default;
                    return;
                }
                if (input.Value != 0 && _session.Finished && !Pauses() && (key is "backspace" or "r" or "return" || input.Code == "PadSouth"))
                {
                    Restart();
                    return;
                }
                if (controls != null)
                {
                    controls.Handle(input);
                    return;
                }
                if (input.Value == 0) return;
                if (key == "tab" && _game.SupportsViewSwitch) is3D = !is3D;
                var action = key switch
                {
                    "up" or "w" => GameInput.North, "down" or "s" => GameInput.South,
                    "left" or "a" => GameInput.West, "right" or "d" => GameInput.East,
                    "space" or "return" => GameInput.Use, _ => GameInput.None
                };
                if (action != GameInput.None && !_session.Finished) pending.Enqueue(action);
            }
        }

        void Draw(float blend)
        {
            _game.Output = new(_host.Width, _host.Height);
            _host.Trace.Blended(blend);
            _host.Trace.Enter(FramePhase.Scene);
            var scene = _game.DrawFrame(is3D, (float)_host.Width / _host.Height, 0, blend);
            int over = editing ? 0 : _touch.AppendTo(scene);
            try { _host.Draw(scene); }
            finally { scene.Batches.RemoveRange(scene.Batches.Count - over, over); }
            if (_keepOpening) _host.UploadCacheLimit = 0;
            _keepOpening = false;
            // What the game shows next while a page of its own covers the picture.
            bool more = _game.Ahead(is3D, (float)_host.Width / _host.Height, out var look);
            if (look != null)
            {
                _host.UploadCacheLimit = Math.Max(_host.UploadCacheLimit, _game.KeptUploads / 2);
                _host.Prepare(look);
            }
            int left = _host.PendingPipelines;
            _game.Building = left > 0 && !more ? _host.BuildPrepared() : left;
        }
    }

    // The controls follow the window, which turns with the phone, and stay clear of its notch.
    private void Arrange()
    {
        var (width, height) = (_host.Width / _host.Window!.DisplayScale, _host.Height / _host.Window.DisplayScale);
        var safe = Phone.Safe;
        _touch.Arrange(width, height, safe.Left * width, safe.Top * height, safe.Right * width, safe.Bottom * height);
    }

    private void Shake(GameEvent item, Rumble rumble, ILiveControls? controls)
    {
        var time = TimeSpan.FromMilliseconds(rumble.Milliseconds);
        bool shaken = _game is PartyGame party && party.PlayerFor(item) is { } player && controls is PartyLive seats
            ? seats.PadOf(player) is { } pad && _host.Rumble(pad, rumble.Strong, rumble.Weak, time)
            : _host.Rumble(rumble.Strong, rumble.Weak, time);
        // Without a controller in someone's hands, the phone is what they hold.
        if (!shaken && _touch.Visible) Phone.VibrationWanted?.Invoke(Math.Clamp(Math.Max(rumble.Strong, rumble.Weak), 0, 1), rumble.Milliseconds);
    }

    // For tests on a device or emulator, which can only read the log: what the game shows and hears, and once where the
    // recorded run ends on this processor.
    private void Report()
    {
        if (_recorded == null)
        {
            var recorded = new GameSession(_create(), 0);
            while (recorded.Game.Tick < recorded.LastTick && recorded.Step()) { }
            _recorded = new JsonObject { ["tick"] = recorded.Game.Tick, ["state"] = recorded.Game.State.DeepClone() };
        }
        var report = new JsonObject
        {
            ["title"] = _game.Title, ["driver"] = _host.Driver, ["window"] = _host.Window!.Driver,
            ["width"] = _host.Width, ["height"] = _host.Height, ["scale"] = _host.Window.DisplayScale,
            ["safe"] = new JsonArray(Phone.Safe.Left, Phone.Safe.Top, Phone.Safe.Right, Phone.Safe.Bottom),
            ["tick"] = _game.Tick, ["presented"] = _host.Presentation.Presented, ["pauses"] = _pauses,
            ["audio"] = _audio.Driver, ["state"] = _game.State.DeepClone(),
            ["recorded"] = _recorded.DeepClone()
        };
        // Android cuts long lines of its log.
        string text = report.ToJsonString();
        for (int i = 0, part = 0; i < text.Length; i += 3000, part++)
            _report($"MANTIS-REPORT {part} {(i + 3000 >= text.Length ? "end" : "more")} {text[i..Math.Min(text.Length, i + 3000)]}");
    }
}
