using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Mantis.Core;
using Mantis.Game;
using Mantis.Sdl;
using MantisProject;

try
{
    if (args.Length == 0) args = ["play"];
    if (args[0] is not ("play" or "capture" or "benchmark"))
        throw new ArgumentException("Expected play, capture or benchmark.");
    string mode = args[0];
    var options = new Dictionary<string, string>();
    for (int i = 1; i < args.Length; i += 2)
    {
        if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 == args.Length ||
            args[i + 1].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException($"Expected an option and value at '{args[i]}'.");
        if (!options.TryAdd(args[i], args[i + 1]))
            throw new ArgumentException($"Repeated option '{args[i]}'.");
    }

    string? Take(string name) => options.Remove(name, out var value) ? value : null;
    int Number(string name, int fallback, int min, int max)
    {
        if (Take(name) is not string value) return fallback;
        if (int.TryParse(value, CultureInfo.InvariantCulture, out int n) && n >= min && n <= max) return n;
        throw new ArgumentException($"{name} expects an integer from {min} to {max}.");
    }

    bool is3D = Take("--view") switch
    {
        "2d" => false,
        null or "3d" => true,
        _ => throw new ArgumentException("--view expects 2d or 3d.")
    };
    float yaw = 0;
    if (Take("--yaw") is { } angle &&
        (!float.TryParse(angle, NumberStyles.Float, CultureInfo.InvariantCulture, out yaw) || !float.IsFinite(yaw)))
        throw new ArgumentException("--yaw expects a finite angle in radians.");
    int width = Number("--width", 1280, 320, 4096);
    int height = Number("--height", 720, 180, 4096);
    int frames = mode == "benchmark" ? Number("--frames", 120, 3, 36_000) : 0;
    string? path = null;
    if (mode == "capture")
    {
        path = Path.GetFullPath(Take("--out") ?? throw new ArgumentException("Expected --out FILE.png."));
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || Path.Exists(path) || Path.Exists(path + ".json"))
            throw new ArgumentException("Choose a new PNG path for --out.");
    }

    string? from = Take("--from");
    if (from != null && options.ContainsKey("--seed"))
        throw new ArgumentException("--from already supplies the seed.");
    int seed = Number("--seed", 0, int.MinValue, int.MaxValue);
    int tick = Number("--tick", -1, 0, TraceData.MaxTick);
    if (options.Count != 0)
        throw new ArgumentException($"Unsupported option '{options.First().Key}' for {mode}.");

    var game = new ProjectGame();
    GameSession session;
    string? runId = null;
    if (from != null)
    {
        string trace = File.ReadAllText(from);
        session = GameSession.Verify(game, trace);
        using var document = JsonDocument.Parse(trace);
        runId = document.RootElement.GetProperty("runId").GetString();
        if (tick > session.LastTick)
            throw new ArgumentException($"Trace ends at tick {session.LastTick}.");
    }
    else session = new GameSession(game, seed);

    if (tick < 0) tick = mode == "capture" && from != null ? session.LastTick : 0;
    if (session.Seek(tick) != tick)
        throw new ArgumentException($"Game ended at tick {game.Tick}, before requested tick {tick}.");

    using var host = new SdlHost(width, height, mode != "play", game.Title);
    using var audio = mode == "play" ? new SdlAudio(SoundClip.SampleRate) : null;
    void Draw(string? png = null) => host.Draw(game.Draw(is3D, (float)width / height, yaw), png);
    bool follow = from != null || mode != "play";
    if (audio != null) Play(audio);
    object? measurements = mode == "benchmark" ? Measure() : null;
    var result = JsonSerializer.Serialize(new
    {
        scenario = game.Title, path, view = is3D ? "3d" : "2d", yaw, width, height,
        tick = game.Tick, state = game.State, completed = game.IsComplete, succeeded = game.Succeeded, seed = game.Seed,
        build = game.Build, runId, followingReplay = follow, driver = host.Driver,
        rendererBuild = typeof(SdlHost).Module.ModuleVersionId, measurements,
        audio = audio == null ? null : new { driver = audio.Driver, muted = audio.Muted, clipsQueued = audio.ClipsQueued }
    });
    if (path != null) Capture(path, result, Draw);
    Console.WriteLine(result);
    return 0;

    void Play(SdlAudio sound)
    {
        var pending = new Queue<GameInput>();
        var clock = new FixedClock(ProjectGame.TicksPerSecond);
        var timer = Stopwatch.StartNew();
        var previous = timer.Elapsed;
        while (true)
        {
            foreach (string key in host.Poll())
            {
                switch (key)
                {
                    case "escape" or "quit": return;
                    case "tab" or "v": is3D = !is3D; break;
                    case "q": yaw -= MathF.PI / 12; break;
                    case "e": yaw += MathF.PI / 12; break;
                    case "m": sound.ToggleMute(); break;
                    case "r" or "p":
                        sound.Stop();
                        pending.Clear();
                        session.Seek(0);
                        follow = key == "p";
                        break;
                    default:
                        var action = key switch
                        {
                            "up" or "w" => GameInput.North,
                            "down" or "s" => GameInput.South,
                            "left" or "a" => GameInput.West,
                            "right" or "d" => GameInput.East,
                            "space" => GameInput.Use,
                            _ => GameInput.None
                        };
                        if (action != GameInput.None && !game.IsComplete)
                        {
                            pending.Enqueue(action);
                            follow = false; // Idle ticks after takeover must also ignore replay inputs.
                        }
                        break;
                }
            }
            var now = timer.Elapsed;
            int steps = clock.Advance(now - previous);
            previous = now;
            for (int i = 0; i < steps && !game.IsComplete; i++)
            {
                if (follow && from != null && game.Tick >= session.LastTick) break;
                pending.TryDequeue(out var action);
                if (!session.Step(follow ? null : action)) break;
                foreach (var item in game.Events)
                    if (game.SoundFor(item) is { } clip)
                        sound.Play(clip.Samples);
            }
            Draw();
        }
    }

    object Measure()
    {
        var ms = new double[frames];
        long start = Stopwatch.GetTimestamp();
        Draw();
        double firstFrameMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        for (int i = 0; i < 5; i++) Draw();
        long totalUploadBytes = 0;
        start = Stopwatch.GetTimestamp();
        for (int i = 0; i < frames; i++)
        {
            long before = Stopwatch.GetTimestamp();
            if ((from != null && game.Tick >= session.LastTick) || !session.Step())
                session.Seek(tick);
            Draw();
            ms[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            totalUploadBytes += host.UploadedBytes;
        }
        double seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
        Array.Sort(ms);
        return new
        {
            frames, framesPerSecond = frames / seconds, firstFrameMs,
            p95Ms = ms[(int)Math.Ceiling(frames * .95) - 1],
            p99Ms = ms[(int)Math.Ceiling(frames * .99) - 1],
            worstMs = ms[^1], drawCalls = host.DrawCalls, totalUploadBytes
        };
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Mantis native host: {ex.Message}");
    return 2;
}

static void Capture(string path, string receipt, Action<string> draw)
{
    string directory = Path.GetDirectoryName(path)!;
    Directory.CreateDirectory(directory);
    string temp = Path.Combine(directory, $".{Guid.NewGuid():N}.png");
    try
    {
        draw(temp);
        File.WriteAllText(temp + ".json", receipt + Environment.NewLine);
        File.Move(temp, path);
        try { File.Move(temp + ".json", path + ".json"); }
        catch { File.Delete(path); throw; }
    }
    finally
    {
        File.Delete(temp);
        File.Delete(temp + ".json");
    }
}
