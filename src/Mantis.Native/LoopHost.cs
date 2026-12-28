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
/// Settings for a <see cref="LoopHost"/>. <see cref="Parse"/> reads the standard command line options so every
/// game-owned host accepts the same flags for captures, profiling and asset reloads.
/// </summary>
public sealed record LoopOptions
{
    public string Title { get; init; } = "Mantis";
    public int Width { get; init; } = 1280;
    public int Height { get; init; } = 720;
    /// <summary>auto, review, standard or cinematic, as for <c>mantis play --quality</c>.</summary>
    public string Quality { get; init; } = "auto";
    /// <summary>
    /// Multisample lit scenes (true) or not (false) for the whole run, over the preset and MANTIS_MSAA. Null lets the
    /// preset decide: auto multisamples on hardware, except scenes with <see cref="Scene.Temporal"/>, and stops when
    /// frames stay over budget.
    /// </summary>
    public bool? AntialiasLitScenes { get; init; }
    public int TicksPerSecond { get; init; } = 60;
    /// <summary>Draw into offscreen targets without opening a window, for captures and tests.</summary>
    public bool Offscreen { get; init; }
    /// <summary>
    /// Step exactly one tick per frame with a blend of 1, ignoring the wall clock. Captures and tests use it
    /// so the same input gives the same frame on every machine.
    /// </summary>
    public bool Lockstep { get; init; }
    /// <summary>The most ticks one frame may run after a stall. Later ticks are dropped, not queued.</summary>
    public int MaxCatchUpTicks { get; init; } = 8;
    /// <summary>Stop after this many presented frames.</summary>
    public int? Frames { get; init; }
    /// <summary>Write the frame given by <see cref="CaptureFrame"/> to this new PNG, with a JSON receipt beside it.</summary>
    public string? CapturePath { get; init; }
    /// <summary>The frame to capture, counted from 0. Defaults to the last of <see cref="Frames"/>.</summary>
    public int? CaptureFrame { get; init; }
    /// <summary>Time each frame on the CPU and GPU and add the statistics to <see cref="LoopHost.Report"/>.</summary>
    public bool Profile { get; init; }
    /// <summary>
    /// Write a frame trace to this new JSON file on disposal: where each frame's time went around the slowest frames,
    /// with GPU times and pose changes. See docs/frame-traces.md. <see cref="LoopHost.Report"/> has the summary either way.
    /// </summary>
    public string? Trace { get; init; }
    /// <summary>The signal file that <c>mantis play --watch</c> writes after each asset preparation.</summary>
    public string? ReloadSignal { get; init; }
    /// <summary>
    /// Capture the frame presented after each reload outcome to reload-NNNNNN.png in this directory, named by the
    /// revision, and record its path in the outcome. Needs <see cref="ReloadSignal"/> or <see cref="WatchAssets"/>.
    /// </summary>
    public string? ReloadCaptures { get; init; }
    /// <summary>An Assets directory with a manifest.json to reload whenever a file in it changes.</summary>
    public string? WatchAssets { get; init; }
    /// <summary>The assembly whose <see cref="Assets.Load(Assembly)"/> a reload replaces. Defaults to the entry assembly.</summary>
    public Assembly? AssetAssembly { get; init; }
    /// <summary>Start with <see cref="LoopAudio.Muted"/> set.</summary>
    public bool Mute { get; init; }
    /// <summary>Write what the audio device plays to this new WAV file, as <c>mantis play --record-audio</c> does.</summary>
    public string? RecordAudio { get; init; }
    /// <summary>
    /// Write every voice command <see cref="LoopAudio"/> issues to this JSON file on disposal and add their hash to
    /// its report. Traced audio follows voices by the tick clock, so a headless and a windowed run of the same
    /// input issue the same commands.
    /// </summary>
    public string? AudioTrace { get; init; }
    /// <summary>Write a <see cref="CrashReporter"/> file when a windowed game crashes. On by default.</summary>
    public bool CrashReports { get; init; } = true;
    /// <summary>The folder for crash reports. Defaults to <see cref="CrashReporter.DefaultFolder"/> for <see cref="Title"/>.</summary>
    public string? CrashFolder { get; init; }

    /// <summary>
    /// Read the loop host's options from a command line and return the arguments it did not recognise, for the
    /// game to read. Options: <c>--width N</c>, <c>--height N</c>, <c>--quality NAME</c>, <c>--offscreen</c>,
    /// <c>--lockstep</c>, <c>--frames N</c>, <c>--capture FILE.png</c>, <c>--capture-frame N</c>,
    /// <c>--profile</c>, <c>--trace FILE.json</c>, <c>--reload SIGNAL</c>, <c>--watch-assets DIR</c>, <c>--reload-captures DIR</c>, <c>--mute</c>,
    /// <c>--record-audio FILE.wav</c> and <c>--audio-trace FILE.json</c>.
    /// </summary>
    public static LoopOptions Parse(string[] args, out string[] rest, LoopOptions? defaults = null)
    {
        var options = defaults ?? new LoopOptions();
        var others = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            bool flag = arg is "--offscreen" or "--lockstep" or "--profile" or "--mute";
            bool known = flag || arg is "--width" or "--height" or "--quality" or "--frames" or "--capture"
                or "--capture-frame" or "--reload" or "--watch-assets" or "--reload-captures" or "--record-audio" or "--audio-trace"
                or "--trace";
            if (!known)
            {
                others.Add(arg);
                continue;
            }
            if (!seen.Add(arg)) throw new ArgumentException($"Repeated option '{arg}'.");
            string Value() => i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal)
                ? args[++i] : throw new ArgumentException($"Expected a value for {arg}.");
            int Number(int min, int max)
            {
                string value = Value();
                return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= min && n <= max
                    ? n : throw new ArgumentException($"{arg} expects an integer from {min} to {max}.");
            }
            options = arg switch
            {
                "--offscreen" => options with { Offscreen = true },
                "--lockstep" => options with { Lockstep = true },
                "--profile" => options with { Profile = true },
                "--mute" => options with { Mute = true },
                "--record-audio" => options with { RecordAudio = Value() },
                "--audio-trace" => options with { AudioTrace = Value() },
                "--trace" => options with { Trace = Value() },
                "--width" => options with { Width = Number(64, 8192) },
                "--height" => options with { Height = Number(64, 8192) },
                "--quality" => options with { Quality = GpuQuality(Value()) },
                "--frames" => options with { Frames = Number(1, 10_000_000) },
                "--capture" => options with { CapturePath = Value() },
                "--capture-frame" => options with { CaptureFrame = Number(0, 10_000_000) },
                "--reload" => options with { ReloadSignal = Value() },
                "--reload-captures" => options with { ReloadCaptures = Value() },
                _ => options with { WatchAssets = Value() }
            };
        }
        rest = [.. others];
        options.Validate();
        return options;
    }

    private static string GpuQuality(string value) => NativeHost.ValidateQuality(value);

    internal void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Title);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(TicksPerSecond);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxCatchUpTicks);
        NativeHost.ValidateQuality(Quality);
        if (CaptureFrame != null && CapturePath == null) throw new ArgumentException("--capture-frame needs --capture.");
        if (CapturePath != null && CaptureFrame == null && Frames == null)
            throw new ArgumentException("Choose the frame to capture with --capture-frame or --frames.");
        if (CaptureFrame >= Frames) throw new ArgumentException("--capture-frame must come before the last of --frames.");
        if (CapturePath != null && !CapturePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--capture expects a .png path.");
        if (ReloadSignal != null && WatchAssets != null) throw new ArgumentException("Use --reload or --watch-assets, not both.");
        if (ReloadCaptures != null && ReloadSignal == null && WatchAssets == null)
            throw new ArgumentException("--reload-captures needs --reload or --watch-assets.");
        if (RecordAudio != null && !RecordAudio.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--record-audio expects a .wav path.");
        if (AudioTrace != null && !AudioTrace.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--audio-trace expects a .json path.");
        if (Trace != null && !Trace.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--trace expects a .json path.");
    }
}

/// <summary>
/// A host for games that own their main loop, input model and netcode. The game calls
/// <see cref="BeginFrame"/>, reads the raw platform <see cref="Events"/>, steps its own simulation the
/// returned number of fixed ticks, and calls <see cref="Present"/> with a scene drawn at <see cref="Blend"/>
/// between its previous and current tick. Captures, frame profiling and asset hot reload are opt-in
/// through <see cref="LoopOptions"/>. Use it on the thread that created it, which must be the main
/// thread on macOS.
/// </summary>
public sealed class LoopHost : IDisposable
{
    private readonly List<Event> _events = [];
    private readonly FixedClock _clock;
    private readonly Stopwatch _timer = new();
    private TimeSpan _previous;
    private readonly List<double> _frameMs = [], _submitMs = [], _waitMs = [];
    private long _frameStart;
    private string? _capture;
    private JsonObject? _reloadCapture;
    private readonly List<string> _captures = [];
    private readonly AssetReloader? _reloader;
    private readonly bool _pads;
    private uint? _lastPad;
    private bool _disposed;

    public LoopOptions Options { get; }
    /// <summary>The renderer and window. Its properties, such as <see cref="GpuHost.Width"/>, are available as usual.</summary>
    public NativeHost Renderer { get; }
    /// <summary>The window, or null offscreen. Set <see cref="Window.RelativeMouse"/> and <see cref="Window.TextInput"/> here.</summary>
    public Window? Window => Renderer.Window;
    /// <summary>False once the window was closed, the process was asked to quit, <see cref="Stop"/> was called or <see cref="LoopOptions.Frames"/> ran out.</summary>
    public bool Running { get; private set; } = true;
    /// <summary>Presented frames so far.</summary>
    public int Frame { get; private set; }
    /// <summary>Ticks handed to the game so far.</summary>
    public long Ticks { get; private set; }
    /// <summary>Ticks the clock owed but the frame dropped, because a stall exceeded <see cref="LoopOptions.MaxCatchUpTicks"/>.</summary>
    public long DroppedTicks { get; private set; }
    /// <summary>How far the wall clock is past the last tick, from 0 to 1. Draw the scene this far from the previous tick.</summary>
    public float Blend => Options.Lockstep ? 1 : _clock.Blend;
    /// <summary>Every platform event since the previous <see cref="BeginFrame"/>, in order, including quit and resize events.</summary>
    public IReadOnlyList<Event> Events => _events;
    /// <summary>
    /// The asset packs of an export (<c>mantis export desktop --project DIR</c>), mounted when the host starts from
    /// the assets folder beside the executable or Contents/Resources/assets of a macOS app. Null when the game runs
    /// from its embedded assets. <see cref="Assets.Load(Assembly)"/> reads from the packs either way.
    /// </summary>
    public string? AssetPacksFolder { get; }
    /// <summary>
    /// Sound and rumble for the game. Set its listener, play one-shots, fill its loops and call
    /// <see cref="LoopAudio.EndTick"/> after each tick. Offscreen hosts get headless audio, which opens no device.
    /// </summary>
    public LoopAudio Audio { get; }
    /// <summary>
    /// Writes a report when the game crashes and knows about the crash before this start. Set its
    /// <see cref="CrashReporter.Details"/> to add the game's own facts. Null offscreen or without
    /// <see cref="LoopOptions.CrashReports"/>.
    /// </summary>
    public CrashReporter? Crashes { get; }
    /// <summary>Outcomes of asset reloads, newest last.</summary>
    public IReadOnlyList<JsonObject> Reloads => _reloader?.Outcomes ?? [];

    /// <summary>
    /// Called after a reload installed new assets for <see cref="LoopOptions.AssetAssembly"/>. Rebuild meshes,
    /// materials and other presentation caches here. If it throws, the previous assets are reinstalled, the
    /// handler runs again with them and the window title reports the failure.
    /// </summary>
    public event Action<Assets>? AssetsReloaded;

    public LoopHost(LoopOptions options)
    {
        options.Validate();
        Options = options;
        _clock = new FixedClock(options.TicksPerSecond);
        // The CLI reads what a watched host writes.
        if (options.ReloadSignal != null) HostConsole.UseUtf8();
        // First, because a missing graphics driver is the crash players meet most. It stays on when this constructor
        // throws, so the error still leaves a report.
        if (options.CrashReports && !options.Offscreen)
            Crashes = new CrashReporter(options.Title, options.AssetAssembly, options.CrashFolder);
        Renderer = options.AntialiasLitScenes is { } antialias
            ? new NativeHost(options.Width, options.Height, options.Offscreen, options.Title, options.Quality)
            {
                ProfileFrames = options.Profile, AntialiasLitScenes = antialias, AdaptSamples = false
            }
            : new NativeHost(options.Width, options.Height, options.Offscreen, options.Title, options.Quality)
            {
                ProfileFrames = options.Profile
            };
        Crashes?.Attach(Renderer);
        Renderer.Trace.Detailed = options.Trace != null;
        if (options.CapturePath != null)
        {
            string path = Path.GetFullPath(options.CapturePath);
            RequireNewPicture(path);
        }
        try
        {
            if (options.Trace != null && Path.Exists(options.Trace)) throw new ArgumentException("Choose a new JSON path for --trace.");
            if (options.Offscreen && options.RecordAudio != null)
                throw new ArgumentException("An offscreen host has headless audio. Drop --record-audio or --offscreen.");
            Audio = new LoopAudio(options, headless: options.Offscreen) { RumbleTarget = Rumble };
            if (Window != null && Gamepads.Init())
            {
                _pads = true;
                foreach (uint id in Gamepads.Connected()) Gamepads.Open(id);
            }
            AssetPacksFolder = AssetPacks.Discover();
            var assembly = options.AssetAssembly ?? Assembly.GetEntryAssembly();
            if (options.ReloadSignal != null || options.WatchAssets != null)
                _reloader = new AssetReloader(options, assembly ?? throw new InvalidOperationException("No assembly to reload assets for."));
        }
        catch
        {
            Audio?.Dispose();
            Renderer.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Rumble the gamepad that sent the latest pad event, or the first connected pad. Returns false without a pad
    /// that can rumble. <see cref="LoopAudio.Rumble"/> calls it.
    /// </summary>
    public bool Rumble(Rumble rumble)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_pads) return false;
        uint? pad = _lastPad;
        if (pad == null)
            foreach (uint id in Gamepads.Connected())
            {
                pad = id;
                break;
            }
        return pad is { } id2 && Gamepads.Rumble(id2, rumble.Strong, rumble.Weak, TimeSpan.FromMilliseconds(rumble.Milliseconds));
    }

    /// <summary>End the loop after the current frame.</summary>
    public void Stop() => Running = false;

    /// <summary>Write the next presented frame to a new PNG, with a JSON receipt beside it.</summary>
    public void Capture(string path)
    {
        path = Path.GetFullPath(path);
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Expected a path that ends in .png.");
        RequireNewPicture(path);
        _capture = path;
    }

    // Name the file in the way. After a picture is deleted, its receipt is easily overlooked.
    private static void RequireNewPicture(string path)
    {
        foreach (string file in new[] { path, path + ".json" })
            if (Path.Exists(file)) throw new ArgumentException($"Choose a new PNG path. {Path.GetFileName(file)} already exists.");
    }

    /// <summary>
    /// Start a frame: collect platform events, apply pending asset reloads and return how many fixed ticks the
    /// game should step now. Resizes are handled before the events are returned.
    /// </summary>
    public int BeginFrame()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Crashes?.Frame(Ticks);
        CrashReporter.Drain(Audio.Device, Crashes);
        long now = Stopwatch.GetTimestamp();
        Renderer.Trace.Enter(FramePhase.Events);
        if (Options.Profile && _frameStart != 0) _frameMs.Add(Stopwatch.GetElapsedTime(_frameStart, now).TotalMilliseconds);
        _frameStart = now;
        _events.Clear();
        bool resize = false;
        while (EventQueue.Poll(out var e))
        {
            switch (e.Kind)
            {
                case EventKind.Quit or EventKind.CloseRequested: Running = false; break;
                case EventKind.PixelSizeChanged or EventKind.ScaleChanged: resize = true; break;
                case EventKind.PadAdded when _pads: Gamepads.Open(e.Pad); break;
                case EventKind.PadRemoved when _pads:
                    Gamepads.Close(e.Pad);
                    if (_lastPad == e.Pad) _lastPad = null;
                    break;
                case EventKind.PadButtonDown or EventKind.PadAxisMotion: _lastPad = e.Pad; break;
            }
            _events.Add(e);
        }
        if (resize && Window != null) Renderer.FollowWindow();
        if (!_timer.IsRunning)
        {
            _timer.Start();
            _previous = TimeSpan.Zero;
        }
        int outcomes = Reloads.Count;
        if (_reloader?.Poll(_timer.Elapsed) is { } loaded) Apply(loaded);
        if (Options.ReloadCaptures != null && Reloads.Count > outcomes) _reloadCapture = Reloads[^1];

        int steps, dropped = 0;
        if (Options.Lockstep) steps = 1;
        else
        {
            var elapsed = _timer.Elapsed;
            steps = _clock.Advance(elapsed - _previous);
            _previous = elapsed;
            if (steps > Options.MaxCatchUpTicks)
            {
                DroppedTicks += dropped = steps - Options.MaxCatchUpTicks;
                steps = Options.MaxCatchUpTicks;
            }
        }
        Ticks += steps;
        Renderer.Trace.Stepped(Ticks, steps, dropped);
        Renderer.Trace.Blended(Blend);
        Renderer.Trace.Enter(FramePhase.Game);
        return steps;
    }

    private void Apply(AssetReloader.Loaded loaded)
    {
        try
        {
            AssetsReloaded?.Invoke(loaded.Assets);
            _reloader!.Accept(loaded);
            Renderer.SetTitle(Options.Title);
        }
        catch (Exception e)
        {
            Assets.Replace(loaded.Assembly, loaded.Previous);
            try { AssetsReloaded?.Invoke(loaded.Previous); }
            catch (Exception again) { Console.Error.WriteLine($"Mantis hot reload: restoring failed. {again.GetBaseException().Message}"); }
            _reloader!.Reject(loaded.Revision, e.GetBaseException().Message);
            Renderer.SetTitle($"{Options.Title} · reload failed, showing the last good version");
        }
    }

    /// <summary>Draw and present the frame. Writes a capture when one is due and stops after <see cref="LoopOptions.Frames"/>.</summary>
    public void Present(Scene scene)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        string? png = _capture;
        if (png == null && Options.CapturePath != null && Frame == (Options.CaptureFrame ?? Options.Frames!.Value - 1))
            png = Path.GetFullPath(Options.CapturePath);
        _capture = null;
        // A reload capture waits for a frame without another capture.
        if (png == null && _reloadCapture is { } outcome)
        {
            _reloadCapture = null;
            string folder = Path.GetFullPath(Options.ReloadCaptures!);
            Directory.CreateDirectory(folder);
            png = Path.Combine(folder, $"reload-{(long)outcome["revision"]!:D6}.png");
            if (Path.Exists(png) || Path.Exists(png + ".json")) png = null;
            else
            {
                outcome["capture"] = png;
                outcome["frame"] = Frame;
                outcome["ticks"] = Ticks;
            }
        }
        Renderer.Draw(scene, png);
        if (png != null)
        {
            _captures.Add(png);
            File.WriteAllText(png + ".json", new JsonObject
            {
                ["path"] = png, ["frame"] = Frame, ["ticks"] = Ticks, ["width"] = Renderer.Width, ["height"] = Renderer.Height,
                ["driver"] = Renderer.Driver, ["rendererBuild"] = typeof(NativeHost).Module.ModuleVersionId.ToString(),
                ["rendererModules"] = NativeHost.RendererModules()
            }.ToJsonString() + Environment.NewLine);
        }
        if (Options.Profile)
        {
            _submitMs.Add(Renderer.LastTimings.SubmissionMs);
            _waitMs.Add(Renderer.LastTimings.WaitMs);
        }
        Frame++;
        if (Frame >= Options.Frames) Running = false;
    }

    /// <summary>A JSON summary of the run: frames, ticks, renderer, captures, reloads and, with profiling, frame time statistics.</summary>
    public JsonObject Report()
    {
        var report = new JsonObject
        {
            ["title"] = Options.Title, ["frames"] = Frame, ["ticks"] = Ticks, ["droppedTicks"] = DroppedTicks,
            ["ticksPerSecond"] = Options.TicksPerSecond, ["lockstep"] = Options.Lockstep,
            ["width"] = Renderer.Width, ["height"] = Renderer.Height, ["driver"] = Renderer.Driver,
            ["quality"] = Renderer.Quality, ["drawCalls"] = Renderer.DrawCalls, ["triangles"] = Renderer.Triangles,
            ["assets"] = AssetPacksFolder == null ? "embedded" : "packs",
            ["captures"] = new JsonArray([.. _captures.Select(c => (JsonNode)c)]),
            ["reloads"] = new JsonArray([.. Reloads.Select(r => r.DeepClone())]),
            ["audio"] = Audio.Report()
        };
        // Startup through the first usable frame, and whether frames reached the window.
        foreach (var (name, section) in Sections(json =>
        {
            Renderer.WriteStartup(json);
            Renderer.WritePipelines(json);
            if (Window != null) Renderer.WritePresentation(json);
            if (Window != null || Options.Trace != null) Renderer.WritePacing(json);
        }))
            report[name] = section;
        if (Options.Profile)
            report["profile"] = new JsonObject
            {
                ["frameMs"] = Stats(_frameMs), ["submissionMs"] = Stats(_submitMs), ["waitMs"] = Stats(_waitMs)
            };
        return report;
    }

    private static IEnumerable<(string Name, JsonNode? Value)> Sections(Action<System.Text.Json.Utf8JsonWriter> write)
    {
        var buffer = new MemoryStream();
        using (var json = new System.Text.Json.Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }
        foreach (var (name, value) in JsonNode.Parse(buffer.ToArray())!.AsObject())
            yield return (name, value?.DeepClone());
    }

    private static JsonObject? Stats(List<double> samples)
    {
        if (samples.Count == 0) return null;
        var sorted = samples.Order().ToArray();
        double At(double q) => sorted[Math.Min(sorted.Length - 1, (int)Math.Ceiling(q * sorted.Length) - 1 is var i && i > 0 ? i : 0)];
        return new JsonObject
        {
            ["count"] = sorted.Length, ["mean"] = Math.Round(sorted.Average(), 3), ["p50"] = Math.Round(At(.5), 3),
            ["p95"] = Math.Round(At(.95), 3), ["max"] = Math.Round(sorted[^1], 3)
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (Options.Trace != null)
        {
            // A trace that cannot be written must not keep the window and sound open.
            try { File.WriteAllText(Options.Trace, Renderer.TraceJson() + Environment.NewLine); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Mantis could not write the frame trace: {e.Message}");
            }
        }
        Audio.Dispose();
        if (_pads) Gamepads.Quit();
        Renderer.Dispose();
        Crashes?.Dispose();
    }
}
