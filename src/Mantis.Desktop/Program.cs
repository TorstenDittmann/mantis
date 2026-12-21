using System.Diagnostics;
using System.Text.Json;
using Mantis.Breach;
using Mantis.Core;
using Mantis.Desktop;
using Mantis.LockedGate;
using Mantis.LockedGate.View;
using Mantis.Rendering;
using Mantis.Native;

try
{
    var request = args switch
    {
        [] => new HostRequest(),
        ["--request"] => JsonSerializer.Deserialize<HostRequest>(Console.In.ReadToEnd())
            ?? throw new ArgumentException("Missing host request."),
        _ => throw new ArgumentException("Use the Mantis CLI to select a scene or save a capture.")
    };
    using var app = new Desktop(request);
    app.Run();
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Mantis native host: {ex.Message}");
    return 2;
}

internal sealed class Desktop : IDisposable
{
    private readonly HostRequest _options;
    private readonly NativeHost _host;
    private readonly GateSession _session;
    private readonly GateView? _view;
    private readonly TileView? _tiles;
    private BreachScene? _breach;
    private float _yaw;
    private bool _is3D;

    public Desktop(HostRequest request)
    {
        _options = request;
        _session = request.TraceFile is { } path
            ? GateTrace.Verify(File.ReadAllText(path), request.Delay, out _)
            : new GateSession(request.Delay);
        _yaw = request.Yaw;
        _is3D = request.View == "3d";
        if (request.Inputs != null)
            _session.SetReplay(request.Inputs);
        _session.Seek(request.Tick);
        if (request.Expected is { } expected && (expected != _session.Game.State || request.Tick != _session.Game.Tick))
            throw new InvalidDataException($"Replay disagrees with native simulation at tick {request.Tick}.");

        switch (request.Scene)
        {
            case "breach":
                _breach = new BreachScene(request.Scale);
                if (request.Breached) _breach.Breach();
                break;
            case "tiles":
                _tiles = new TileView(request.Actors);
                break;
            case "locked-gate":
                _view = new GateView();
                break;
            default:
                throw new ArgumentException("Unknown scene.");
        }
        _host = new NativeHost(request.Width, request.Height, request.Mode != "play");
    }

    private Scene DrawList(float blend = 1)
    {
        float aspect = (float)_host.Width / _host.Height;
        if (_tiles != null) return _tiles.Draw(_is3D, aspect, _yaw);
        if (_breach != null) return _breach.Draw(aspect, _yaw);
        var game = _session.Game;
        return _view!.Draw(game, _is3D, aspect, _yaw, blend, _session.Feedback);
    }

    public void Run()
    {
        object? measurements = null;
        switch (_options.Mode)
        {
            case "capture":
                Capture(_options.Png!);
                break;
            case "benchmark":
                measurements = Measure();
                break;
            case "play":
                Play();
                break;
            default:
                throw new ArgumentException("Unknown host operation.");
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scene = _options.Scene,
            view = _is3D ? "3d" : "2d",
            width = _host.Width,
            height = _host.Height,
            driver = _host.Driver,
            rendererBuild = $"{typeof(NativeHost).Module.ModuleVersionId:N}/{typeof(GateView).Module.ModuleVersionId:N}",
            tick = _session.Game.Tick,
            state = _view == null ? (GateState?)null : _session.Game.State,
            breach = _breach == null ? null : new
            {
                scale = _options.Scale,
                canCross = _breach.CanCross,
                rebuiltChunks = _breach.RebuiltChunks,
                totalChunks = _breach.TotalChunks,
                visibleChunks = _breach.VisibleChunks,
                totalInstances = _breach.TotalInstances,
                visibleInstances = _breach.VisibleInstances,
                changedBytes = _breach.LastUploadBytes
            },
            measurements
        }));
    }

    private void Capture(string path)
    {
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.png");
        try
        {
            _host.Draw(DrawList(), temporary);
            File.Move(temporary, path);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private void Play()
    {
        var commands = new Queue<GateInput>();
        bool followReplay = _options.Inputs != null || _options.TraceFile != null;
        var clock = new FixedClock(GateGame.TicksPerSecond);
        var timer = Stopwatch.StartNew();
        var previous = timer.Elapsed;
        while (true)
        {
            foreach (var key in _host.Poll())
            {
                switch (key)
                {
                    case "escape" or "quit": return;
                    case "tab" or "v" when _view != null: _is3D = !_is3D; break;
                    case "q": _yaw -= MathF.PI / 12; break;
                    case "e": _yaw += MathF.PI / 12; break;
                    case "b" or "space" when _breach != null: _breach.Breach(); break;
                    case "r" or "p":
                        commands.Clear();
                        _session.Seek(0);
                        _host.ResetHistory();
                        followReplay = key == "p";
                        if (_breach != null) _breach = new BreachScene(_options.Scale);
                        break;
                    default:
                        var action = key switch
                        {
                            "up" or "w" => GateInput.North,
                            "down" or "s" => GateInput.South,
                            "left" or "a" => GateInput.West,
                            "right" or "d" => GateInput.East,
                            "space" => GateInput.Use,
                            _ => GateInput.None
                        };
                        if (_view != null && action != GateInput.None)
                        {
                            commands.Enqueue(action);
                            followReplay = false;
                        }
                        break;
                }
            }
            var now = timer.Elapsed;
            int ticks = clock.Advance(now - previous);
            previous = now;
            for (int i = 0; i < ticks && !_session.Game.IsComplete; i++)
            {
                if (followReplay) _session.Step();
                else _session.Step(commands.TryDequeue(out var action) ? action : GateInput.None);
            }
            _host.Draw(DrawList(_session.Game.IsComplete ? 1 : clock.Blend));
        }
    }

    private object Measure()
    {
        var ms = new double[_options.Frames];
        var cpu = new double[ms.Length];
        var upload = new int[ms.Length];
        int split = ms.Length / 2;
        var start = Stopwatch.GetTimestamp();
        _host.Draw(DrawList());
        double firstFrameMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        for (int i = 0; i < 5; i++)
            _host.Draw(DrawList());

        var pause = GC.GetTotalPauseDuration();
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long begin = Stopwatch.GetTimestamp();
        for (int i = 0; i < ms.Length; i++)
        {
            long then = Stopwatch.GetTimestamp();
            if (_tiles != null)
            {
                _tiles.Step();
                _yaw = _options.Yaw + i * .002f;
            }
            else if (_breach != null)
            {
                if (i == split) _breach.Breach();
            }
            else if (!_session.Step())
            {
                _session.Seek(0);
                _host.ResetHistory();
            }

            Scene scene = DrawList();
            cpu[i] = Stopwatch.GetElapsedTime(then).TotalMilliseconds;
            _host.Draw(scene);
            ms[i] = Stopwatch.GetElapsedTime(then).TotalMilliseconds;
            upload[i] = _host.UploadedBytes;
        }
        double seconds = Stopwatch.GetElapsedTime(begin).TotalSeconds;
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        pause = GC.GetTotalPauseDuration() - pause;
        double? breachMs = _breach == null ? null : ms[split];
        Array.Sort(ms);
        Array.Sort(cpu);
        return new
        {
            frames = ms.Length,
            actors = _tiles != null ? _options.Actors : (int?)null,
            framesPerSecond = ms.Length / seconds,
            firstFrameMs,
            p95Ms = ms[(int)Math.Ceiling(ms.Length * .95) - 1],
            p99Ms = ms[(int)Math.Ceiling(ms.Length * .99) - 1],
            p95SceneMs = cpu[(int)Math.Ceiling(ms.Length * .95) - 1],
            worstMs = ms[^1],
            drawCalls = _host.DrawCalls,
            totalUploadBytes = upload.Sum(n => (long)n),
            breachMs,
            breachUploadBytes = _breach == null ? (int?)null : upload[split],
            threadAllocatedBytes = allocated,
            gcPauseMs = pause.TotalMilliseconds,
            peakWorkingSetBytes = PeakMemory.Bytes(Process.GetCurrentProcess())
        };
    }

    public void Dispose() => _host.Dispose();
}

internal static class PeakMemory
{
    /// <summary>The process's peak resident memory. .NET reports no peak working set on macOS, where getrusage gives it in bytes.</summary>
    public static long Bytes(Process process)
    {
        long peak = process.PeakWorkingSet64;
        if (peak > 0 || !OperatingSystem.IsMacOS())
            return peak;
        // struct rusage: two 16-byte timevals, then ru_maxrss and thirteen more longs.
        var usage = new long[18];
        return GetResourceUsage(0, usage) == 0 ? usage[4] : 0;
    }

    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "getrusage")]
    private static extern int GetResourceUsage(int who, [System.Runtime.InteropServices.Out] long[] usage);
}
