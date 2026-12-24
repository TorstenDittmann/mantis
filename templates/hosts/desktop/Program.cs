using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Graphics;
using Mantis.Native;
using Mantis.Rendering;
// Only this name, so that a type of the game called Task or Program does not hide one that the host uses.
using ProjectGame = MantisProject.ProjectGame;

CrashReporter? crashes = null;
try
{
    if (args.Length == 0) args = ["play"];
    if (args[0] == "playtest")
    {
        // Keep the game's own messages out of the report.
        var report = Console.Out;
        Console.SetOut(Console.Error);
        return PlaytestPictures.Run(args[1..], () => new ProjectGame(), report);
    }
    if (args[0] is not ("play" or "capture" or "sequence" or "benchmark"))
        throw new ArgumentException("Expected play, capture, sequence or benchmark.");
    string mode = args[0];
    // A windowed benchmark plays the replay in real time instead of drawing one frame per tick offscreen.
    bool windowed = mode == "benchmark" && args.Contains("--windowed");
    if (windowed) args = [.. args.Where(a => a != "--windowed")];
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
    string quality = NativeHost.ValidateQuality(Take("--quality") ?? "auto");
    int width = Number("--width", 1280, 320, 4096);
    int height = Number("--height", 720, 180, 4096);
    int frames = mode == "benchmark" ? Number("--frames", 120, 1, 36_000) : 0;
    string? path = null;
    // Where the time of the frames around the slowest ones went. See docs/frame-traces.md.
    string? tracePath = mode is "play" or "benchmark" ? Take("--trace") : null;
    if (tracePath != null)
    {
        tracePath = Path.GetFullPath(tracePath);
        if (!tracePath.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || Path.Exists(tracePath))
            throw new ArgumentException("Choose a new JSON path for --trace.");
    }
    // A debug pass draws one channel of the lit world, such as normals or object IDs. See docs/render-debug.md.
    // A sequence draws the channel on every frame. Motion needs the tick before each frame, so it stays a capture.
    var debug = mode is "capture" or "sequence" && Take("--pass") is { } pass ? RenderDebug.Parse(pass) : DebugView.None;
    if (mode == "sequence" && debug == DebugView.Motion)
        throw new ArgumentException("Capture motion one tick at a time. A sequence accepts the other debug passes.");
    // Colliders, routes, sight cones and the game's own shapes over the picture. See docs/debug-drawing.md.
    var shapes = mode is "play" or "capture" or "sequence" && Take("--draw") is { } views
        ? new DebugDraw(DebugDraw.ParseLayers(views)) : null;
    if (shapes != null && debug != DebugView.None)
        throw new ArgumentException("Use --draw or --pass. A pass keeps every pixel to its own channel.");
    int pixelX = mode == "capture" ? Number("--x", -1, 0, 4095) : -1;
    int pixelY = mode == "capture" ? Number("--y", -1, 0, 4095) : -1;
    if ((pixelX < 0) != (pixelY < 0)) throw new ArgumentException("Use --x and --y together.");
    if (mode == "capture")
    {
        path = Path.GetFullPath(Take("--out") ?? throw new ArgumentException("Expected --out FILE.png."));
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Expected --out FILE.png.");
        // Name the file in the way. After a picture is deleted, its receipt is easily overlooked.
        foreach (string file in new[] { path, path + ".json" })
            if (Path.Exists(file)) throw new ArgumentException($"Choose a new PNG path for --out. {Path.GetFileName(file)} already exists.");
    }

    int stride = 1, until = -1;
    if (mode == "sequence")
    {
        path = Path.GetFullPath(Take("--out") ?? throw new ArgumentException("Expected --out DIR."));
        if (Path.Exists(path)) throw new ArgumentException("Choose a new directory for --out.");
        stride = Number("--stride", 1, 1, TraceArchive.MaxTick);
        until = Number("--until", -1, 0, TraceArchive.MaxTick);
    }

    string? from = Take("--from");
    if (from != null && options.ContainsKey("--seed"))
        throw new ArgumentException("--from already supplies the seed.");
    int seed = Number("--seed", 0, int.MinValue, int.MaxValue);
    int tick = Number("--tick", -1, 0, TraceArchive.MaxTick);
    // Game code can log during construction, simulation or rendering. Reserve stdout for the receipt.
    var output = Console.Out;
    Console.SetOut(Console.Error);
    // The CLI's watch mode prepares edited assets and names them in this file. See docs/hot-reload.md.
    string? reloadSignal = mode == "play" ? Take("--reload") : null;
    string? reloadCaptures = reloadSignal != null ? Take("--reload-captures") : null;
    // Save the sound to a WAV file: what the device plays in play mode, or an offline mix of the range in sequence mode.
    string? soundPath = mode switch
    {
        "play" => Take("--record-audio"),
        "sequence" => Take("--audio"),
        _ => null
    };
    if (soundPath != null)
    {
        soundPath = Path.GetFullPath(soundPath);
        if (!soundPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) || Path.Exists(soundPath))
            throw new ArgumentException("Choose a new WAV path for the sound.");
    }
    // Reports are for players, so only play writes them. Until the game names itself, they go by its product name.
    var assembly = typeof(ProjectGame).Assembly;
    if (mode == "play")
        crashes = new CrashReporter(assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "Game", assembly);
    Mantis.Game.Game game = new ProjectGame { DebugDraw = shapes };
    if (crashes != null) crashes.Title = game.Title;
    bool commands = mode == "play" && !game.Cinematic && game is CommandGame;
    // An invitation to an online room. The authority then owns the game's state. See docs/online.md.
    string? join = commands && from == null && tick < 0 && reloadSignal == null ? Take("--join") : null;
    string? bind = commands ? Take("--bind") : null, swap = commands ? Take("--swap") : null;
    // Each player at a shared screen has their own bindings.
    int bindPlayer = commands && (bind ?? swap) != null ? Number("--player", 1, 1, (game as PartyGame)?.MaxPlayers ?? 1) - 1 : 0;
    if (options.Count != 0)
        throw new UsageException($"Unsupported option '{options.First().Key}' for {mode}.");

    if (join != null)
    {
        if (game is not IOnlineGame online) throw new UsageException($"{game.Title} does not play online.");
        try { online.Join(join); }
        catch (FormatException e) { throw new UsageException(e.Message, e); }
    }
    if (game.Cinematic) is3D = true;
    string? profiles = null;
    if (mode == "play" && !game.Cinematic && from == null && tick < 0 && game is IProfileGame player)
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);
        if (string.IsNullOrEmpty(local)) throw new IOException("No local profile directory is available.");
        profiles = Path.Combine(local, "Mantis", "Profiles");
        player.Profile.OpenFiles(profiles);
    }
    if (mode == "play" && from == null && tick < 0 && game is ICrashReportGame crashed && crashes?.TakePrevious() is { } previousCrash)
        crashed.PreviousCrash(previousCrash);
    GameSession session;
    string? runId = null;
    if (from != null)
    {
        try { session = GameSession.VerifyRecording(game, from, out runId); }
        catch (Exception e) when (e is InvalidDataException or IOException or JsonException) { throw new UsageException(e.Message, e); }
        if (tick > session.LastTick)
            throw new UsageException($"Trace ends at tick {session.LastTick}.");
    }
    else session = new GameSession(game, seed);
    if (reloadSignal != null) session.KeepInputHistory();
    if (crashes != null)
    {
        session.KeepRecentInputs();
        crashes.Session = session;
    }

    if (tick < 0) tick = mode == "capture" && from != null ? session.LastTick : 0;
    // Motion compares two frames, so draw the previous tick first.
    int first = debug == DebugView.Motion && tick > 0 ? tick - 1 : tick;
    if (session.Seek(first) != first)
        throw new UsageException($"Game ended at tick {game.Tick}, before requested tick {tick}.");

    ILiveControls? controls = !commands ? null : game switch
    {
        PartyGame party => new PartyLive(session, new(party, [.. Enumerable.Range(0, party.MaxPlayers)
            .Select(i => LocalBindings.Load(party, i == bindPlayer ? bind : null, i == bindPlayer ? swap : null, i))])),
        CommandGame project => new LiveControls(LocalBindings.Load(project, bind, swap), project.EscapePauses),
        _ => null
    };
    using var host = new NativeHost(width, height, mode != "play" && !windowed, game.Title, quality)
    {
        ProfileFrames = mode == "benchmark" && !windowed, Debug = debug, KeepPixels = pixelX >= 0,
        EveryPad = game is PartyGame
    };
    crashes?.Attach(host);
    host.Trace.Detailed = tracePath != null;
    if (pixelX >= width || pixelY >= height)
        throw new ArgumentException($"--x and --y must lie inside the {width} by {height} frame.");
    int litFrames = 0, lastLitSamples = 1;
    void RecordLitFrame()
    {
        litFrames++;
        lastLitSamples = host.LitSamples;
    }
    JsonArray Stages() => Json.List(host.LastPlan.Stages.ToArray()
        .Select(stage => JsonNamingPolicy.CamelCase.ConvertName(stage.ToString())));
    JsonObject Settings()
    {
        bool lit = mode is "sequence" or "benchmark" ? litFrames > 0 : host.LastFrameLit;
        var quality = new JsonObject
        {
            ["preset"] = host.Quality,
            ["shadowSize"] = lit ? host.ShadowSize : 0,
            ["samples"] = litFrames > 0 ? lastLitSamples : host.LitSamples
        };
        // Dynamic resolution: the last frame's scale and, in an adapting window, what the controller did.
        // Full-scale hosts that never adapt keep the original shape.
        if (host.RenderScale < 1 || host.Resolution.Adapts) quality["renderScale"] = MathF.Round(host.RenderScale, 3);
        if (host.Resolution.Adapts)
            quality["resolution"] = new JsonObject
            {
                ["frameBudgetMs"] = Math.Round(host.Resolution.FrameBudgetMs!.Value, 2),
                ["minScale"] = host.Resolution.MinScale, ["maxScale"] = host.Resolution.MaxScale,
                ["lowestScale"] = MathF.Round(host.LowestRenderScale, 3),
                ["drops"] = host.ScaleDrops, ["raises"] = host.ScaleRaises, ["missedProbes"] = host.MissedScaleProbes,
                ["paceHolds"] = host.ScalePaceHolds
            };
        if (host.ScalePaceMs is { } pace) ((JsonObject)quality["resolution"]!)["paceMs"] = Math.Round(pace, 2);
        return quality;
    }
    using var audio = mode == "play" ? new NativeAudio() : null;
    if (audio != null && soundPath != null) audio.Record(soundPath);
    Scene? drawn = null;
    void Draw(string? png = null)
    {
        (width, height) = (host.Width, host.Height);
        game.Output = new(width, height);
        if (first < tick && game.Tick == first)
        {
            host.Draw(game.DrawFrame(is3D, (float)width / height, yaw));
            if (session.Seek(tick) != tick)
                throw new ArgumentException($"Game ended at tick {game.Tick}, before requested tick {tick}.");
        }
        drawn = game.DrawFrame(is3D, (float)width / height, yaw);
        host.Draw(drawn, png);
    }
    // What the last frame's debug shapes show. Without --draw, receipts keep their shape.
    void AddShapes(JsonObject receipt)
    {
        if (shapes == null) return;
        var found = new JsonObject();
        foreach (var (name, count) in shapes.Found) found[name] = count;
        receipt["draw"] = new JsonObject { ["found"] = found, ["shapes"] = shapes.Count, ["dropped"] = shapes.Dropped };
    }
    // The draw table of an object ID capture and the draw under the requested pixel.
    JsonObject? Inspection()
    {
        if (debug == DebugView.None && pixelX < 0 || drawn is null) return null;
        var assets = Assets.Load(game.GetType().Assembly);
        var files = assets.Metadata.Where(a => a.Source != null).GroupBy(a => a.Id)
            .ToDictionary(g => g.Key, g => "Assets/" + g.First().Source, StringComparer.Ordinal);
        // Each pane of a split screen numbers its own draws.
        JsonObject Entry(Scene scene, int index)
        {
            var o = ScenePicker.DescribeDraw(scene, index);
            var (r, g, b) = RenderDebug.DrawColor(index);
            var entry = new JsonObject
            {
                ["draw"] = index, ["color"] = $"#{r:x2}{g:x2}{b:x2}", ["objectId"] = o.ObjectId, ["stage"] = o.Stage,
                ["source"] = o.Source is { } source ? new JsonObject
                {
                    ["asset"] = source.Asset, ["file"] = files.GetValueOrDefault(source.Asset), ["part"] = source.Part,
                    ["material"] = source.Material
                } : null,
                ["material"] = o.Material.Name, ["kind"] = o.Material.Kind
            };
            int pane = drawn.Panes.FindIndex(p => p.Scene == scene);
            if (pane >= 0) entry["pane"] = pane + 1;
            return entry;
        }
        bool ids = debug == DebugView.ObjectIds;
        var draws = ids ? Json.List(drawn.Shown.SelectMany(scene => Enumerable.Range(0, scene.Batches.Count)
            .Where(i => scene.Batches[i].Instances.Length > 0 && scene.Batches[i].Mesh.Indices.Length > 0)
            .Select(i => Entry(scene, i)))) : null;
        JsonObject? pixel = null;
        if (pixelX >= 0)
        {
            int at = (pixelY * width + pixelX) * 4;
            var value = host.Pixels![at..(at + 4)];
            // Other passes name the draw from a second, object ID frame of the same tick.
            var names = value;
            if (!ids)
            {
                host.Debug = DebugView.ObjectIds;
                names = host.Read(drawn)[at..(at + 4)];
                host.Debug = debug;
            }
            int index = RenderDebug.DrawOf(names[0], names[1], names[2]);
            var under = drawn;
            foreach (var (scene, area) in drawn.Panes)
            {
                var (left, top, columns, rows) = area.Pixels(width, height);
                if (pixelX >= left && pixelY >= top && pixelX < left + columns && pixelY < top + rows) under = scene;
            }
            pixel = new JsonObject
            {
                ["x"] = pixelX, ["y"] = pixelY, ["rgba"] = Json.List(value.Select(v => (int)v)),
                ["distance"] = debug == DebugView.Depth && value[0] > 0
                    ? MathF.Round(RenderDebug.Distance(value[0]), 3) : (float?)null,
                ["hit"] = index >= 0 && index < under.Batches.Count ? Entry(under, index) : null
            };
        }
        return new JsonObject
        {
            ["pass"] = debug == DebugView.None ? null : RenderDebug.Name(debug), ["draws"] = draws, ["pixel"] = pixel
        };
    }
    // Live play presents every display refresh. Between ticks, a frame shows the world partway
    // from the previous tick, so the frame rate never depends on the tick rate.
    bool keepOpening = false;
    void DrawBlended(float blend)
    {
        (width, height) = (host.Width, host.Height);
        game.Output = new(width, height);
        host.Trace.Blended(blend);
        host.Trace.Enter(FramePhase.Scene);
        var scene = game.DrawFrame(is3D, (float)width / height, yaw, blend);
        host.Draw(scene);
        if (keepOpening) host.UploadCacheLimit = 0;
        keepOpening = false;
    }
    // Build and upload the opening and what else the game says it will show behind a loading bar, so its first appearance does not stall play.
    // Returns false when the player closes the window meanwhile.
    bool PrepareLooks()
    {
        var hud = new Hud();
        bool Bar(float done)
        {
            foreach (var input in host.PollInputs(false))
                if (input.Name == "quit" || input.Name == "escape" && input.Value != 0) return false;
            float aspect = (float)host.Width / host.Height;
            var scene = new Scene { ClearColor = new(.02f, .027f, .06f, 1) };
            hud.Begin(aspect);
            hud.Meter(new(hud.Width / 2 - 80, hud.Height / 2 - 1, 160, 2), done, new(1, 1, 1, .12f), new(1, .94f, .8f, 1));
            hud.AppendTo(scene);
            host.Draw(scene);
            return true;
        }
        game.Output = new(host.Width, host.Height);
        foreach (float done in game.Loading())
            if (!Bar(Math.Clamp(done, 0, 1))) return false;
        int looks = 0;
        foreach (var look in session.Opening(is3D, (float)host.Width / host.Height))
        {
            // Keep what the looks upload until play shows it, and between two visits to the same place.
            host.UploadCacheLimit = 256L << 20;
            host.Prepare(look);
            looks++;
            if (!Bar(0)) return false;
        }
        int total = host.PendingPipelines;
        for (int left = total; left > 0; left = host.BuildPrepared())
            if (!Bar(1 - (float)left / total)) return false;
        // A game without looks keeps its opening only until the next frame shows it.
        keepOpening = looks == 1;
        return true;
    }
    bool follow = game.Cinematic || from != null || mode != "play";
    if (mode == "sequence")
    {
        if (until < 0) until = session.LastTick;
        if (until < tick || from != null && until > session.LastTick)
            throw new ArgumentException("Expected --until at or after --tick and within the supplied trace.");
        // Step every intervening tick in order, but only submit the requested frames.
        // Keep the same host and GPU resource cache alive across the entire sequence.
        Directory.CreateDirectory(path!);
        int count = 0;
        // Mix the range offline at a fixed number of frames per tick, so sound and frames line up in a video.
        using var recorder = soundPath == null ? null : WaveRecorder.Create(soundPath, NativeAudio.DefaultRate);
        var mixer = recorder == null ? null : new SoundMixer(NativeAudio.DefaultRate) { Capture = recorder };
        var sounds = mixer == null ? null : new AudioPlayer(mixer);
        var mixed = new float[2 * (NativeAudio.DefaultRate / ProjectGame.TicksPerSecond + 1)];
        double owed = 0;
        void Listen()
        {
            if (sounds == null) return;
            sounds.Advance(game);
            owed += (double)NativeAudio.DefaultRate / ProjectGame.TicksPerSecond;
            int frames = (int)owed;
            owed -= frames;
            mixer!.Mix(mixed.AsSpan(0, 2 * frames));
        }
        if (game.Tick == tick) Listen();
        for (int target = tick; target <= until; target += stride)
        {
            while (game.Tick < target && session.Step()) Listen();
            if (game.Tick != target) break;
            string file = Path.Combine(path!, $"{count:D6}.png");
            if (File.Exists(file)) throw new IOException($"Frame already exists at {file}.");
            Draw(file);
            if (host.LastFrameLit) RecordLitFrame();
            count++;
        }
        var summary = new JsonObject
        {
            ["scenario"] = game.Title, ["path"] = path, ["width"] = width, ["height"] = height, ["seed"] = game.Seed,
            ["runId"] = runId, ["build"] = game.Build,
            ["start"] = tick, ["last"] = tick + (count - 1) * stride, ["stride"] = stride, ["frames"] = count,
            ["litFrames"] = litFrames,
            ["ticksPerSecond"] = ProjectGame.TicksPerSecond, ["driver"] = host.Driver, ["quality"] = Settings(),
            ["pass"] = debug == DebugView.None ? null : RenderDebug.Name(debug),
            ["audio"] = recorder == null ? null : new JsonObject
            {
                ["path"] = soundPath, ["sampleRate"] = recorder.SampleRate, ["frames"] = recorder.Frames,
                ["clipsStarted"] = mixer!.ClipsStarted, ["loopsStarted"] = mixer.LoopsStarted
            },
            ["worldFormat"] = host.WorldFormat, ["hdrStatus"] = host.HdrStatus, ["hdrReason"] = host.HdrReason,
            ["temporalStatus"] = host.TemporalStatus, ["temporalResets"] = host.TemporalResets,
            ["effects"] = Json.List(host.ActiveEffects),
            ["occlusionStatus"] = host.OcclusionStatus, ["reflectionStatus"] = host.ReflectionStatus,
            ["reflectionResets"] = host.ReflectionResets,
            ["localShadowFaces"] = host.LocalShadowFaces, ["localShadowRedraws"] = host.LocalShadowRedraws,
            ["localShadowsDropped"] = host.LocalShadowsDropped,
            ["shadowCascades"] = host.ShadowCascades,
            ["staticCascadeBypassed"] = host.StaticCascadeBypassed,
            ["staticCascadeCopyBytes"] = host.StaticCascadeCopyBytes,
            ["stages"] = Stages(), ["targetCount"] = host.TargetCount, ["targetReleases"] = host.TargetReleases
        };
        AddShapes(summary);
        string receipt = summary.ToJsonString();
        File.WriteAllText(Path.Combine(path!, "sequence.json"), receipt + Environment.NewLine);
        output.WriteLine(receipt);
        return 0;
    }
    // MANTIS_STARTUP_FRAMES=N ends play after N frames reached the window, for timing launches. See docs/pipeline-cache.md.
    // A windowed benchmark ends after --frames shown frames, or with the replay.
    int startupFrames = windowed ? frames : mode == "play" && int.TryParse(Environment.GetEnvironmentVariable("MANTIS_STARTUP_FRAMES"),
        CultureInfo.InvariantCulture, out int n) && n > 0 ? n : 0;
    var startupIntervals = new List<double>();
    if (audio != null) Play(audio);
    else if (windowed) Play(null);
    JsonObject? measurements = windowed ? null : mode == "benchmark" ? Measure() : startupFrames > 0 ? StartupRun() : null;
    string Receipt()
    {
        var receipt = Facts();
        AddShapes(receipt);
        return receipt.ToJsonString();
    }
    JsonObject Facts() => new()
    {
        ["scenario"] = game.Title, ["path"] = path, ["view"] = is3D ? "3d" : "2d", ["yaw"] = yaw, ["width"] = width,
        ["height"] = height,
        ["tick"] = game.Tick, ["state"] = game.State.DeepClone(), ["completed"] = game.IsComplete,
        ["succeeded"] = game.Succeeded, ["seed"] = game.Seed,
        ["build"] = game.Build, ["runId"] = runId, ["followingReplay"] = follow, ["driver"] = host.Driver,
        ["stages"] = Stages(), ["targetCount"] = host.TargetCount, ["targetReleases"] = host.TargetReleases,
        ["worldFormat"] = host.WorldFormat, ["hdrStatus"] = host.HdrStatus, ["hdrReason"] = host.HdrReason,
        ["hdrOutput"] = host.HdrOutputStatus, ["smoothEdges"] = host.SmoothEdges,
        ["localShadowFaces"] = host.LocalShadowFaces, ["localShadowRedraws"] = host.LocalShadowRedraws,
        ["localShadowsDropped"] = host.LocalShadowsDropped,
        ["shadowCascades"] = host.ShadowCascades,
        ["staticCascadeBypassed"] = host.StaticCascadeBypassed,
        ["staticCascadeCopyBytes"] = host.StaticCascadeCopyBytes,
        ["rendererBuild"] = typeof(NativeHost).Module.ModuleVersionId, ["quality"] = Settings(),
        ["measurements"] = measurements, ["debug"] = Inspection(),
        ["startup"] = Section(host.WriteStartup), ["pipelines"] = Section(host.WritePipelines),
        ["room"] = (game as IOnlineGame)?.Room?.ToJson(),
        ["pacing"] = host.Windowed || tracePath != null ? Section(host.WritePacing) : null, ["trace"] = tracePath,
        ["presentation"] = host.Windowed ? Section(host.WritePresentation) : null,
        ["audio"] = audio == null ? null : new JsonObject { ["driver"] = audio.Driver, ["muted"] = audio.Muted,
        ["sampleRate"] = audio.SampleRate, ["clipsQueued"] = audio.ClipsQueued, ["loopsStarted"] = audio.LoopsStarted,
        ["underruns"] = audio.Underruns, ["faults"] = audio.Faults }
    };
    if (tracePath != null) File.WriteAllText(tracePath, host.TraceJson() + Environment.NewLine);
    output.WriteLine(path == null ? Receipt() : Capture(path, Receipt, Draw));
    return 0;

    void Play(NativeAudio? sound)
    {
        bool filling = false;
        int cuts = 0;
        // Asks once for each change. A window system that refuses keeps the window as it is.
        void FillScreen()
        {
            if (mode != "play" || game is not CommandGame player || player.Fullscreen == filling || host.Window is not { } window) return;
            filling = player.Fullscreen;
            window.SetMode(filling ? Mantis.Platform.WindowMode.BorderlessFullscreen : Mantis.Platform.WindowMode.Windowed);
        }
        // The picture as the player set it in the game. Until the game asks, the choice of the environment stays.
        bool bright = false, smooth = false;
        void SetPicture()
        {
            if (mode != "play" || game is not CommandGame player) return;
            if (player.HdrOutput != bright) host.HdrOutput = (bright = !bright) ? host.HdrOutput ?? new() : null;
            if (player.SmoothEdges != smooth) host.SmoothEdges = smooth = !smooth;
        }
        FillScreen();
        SetPicture();
        if (!PrepareLooks()) return;
        var effects = sound == null ? null : new AudioPlayer(sound);
        var pending = new Queue<GameInput>();
        var clock = new FixedClock(ProjectGame.TicksPerSecond);
        var reloader = reloadSignal == null ? null : new Reloader(reloadSignal, reloadCaptures, profiles, session, host, output,
            () => (is3D, (float)host.Width / host.Height, yaw), fresh => game = fresh, game.Title);
        var timer = Stopwatch.StartNew();
        var previous = timer.Elapsed;
        var shown = TimeSpan.Zero;
        bool Editing() => !follow && game is CommandGame { WantsTextInput: true, IsComplete: false };
        bool editing = Editing();
        // The player leaves such a game through its own menu, which completes it.
        bool Pauses() => game is CommandGame { EscapePauses: true, IsComplete: false };
        while (true)
        {
            if (!follow && from == null && game is CommandGame { EscapePauses: true, IsComplete: true }) return;
            crashes?.Frame(game.Tick);
            if (sound != null) crashes?.Check(sound);
            host.Trace.Enter(FramePhase.Events);
            FillScreen();
            SetPicture();
            foreach (var input in host.PollInputs(controls != null, editing))
            {
                string key = input.Name;
                if (key == "quit" || key == "escape" && input.Value != 0 && (follow || controls == null || !Pauses())) return;
                if (game.Cinematic)
                {
                    // Viewers may turn and zoom a film's camera. Nothing reaches the simulation.
                    if (!game.Orbits) continue;
                    if (key == "drag") game.ViewerOrbit = game.ViewerOrbit.Drag((float)input.Value, (float)input.Y);
                    else if (key == "wheel") game.ViewerOrbit = game.ViewerOrbit.Scroll((float)input.Value);
                    else if (key is "doubleclick" or "c" or "home" && input.Value != 0) game.ViewerOrbit = default;
                    continue;
                }
                if (input.Value != 0 && key == "m")
                {
                    sound?.ToggleMute();
                    continue;
                }
                // A room goes on without this player, so there is no replay to watch or start over.
                if (input.Value != 0 && join == null && (key == "p" || key == (controls == null ? "r" : "backspace")))
                {
                    sound?.Stop();
                    pending.Clear();
                    controls?.Reset();
                    if (key == "p" && game is IProfileGame profiled) profiled.Profile.Close();
                    session.Seek(0);
                    host.ResetHistory();
                    follow = key == "p";
                    continue;
                }
                if (controls != null)
                {
                    if (controls.Handle(input)) follow = false;
                    continue;
                }
                switch (key)
                {
                    case "tab" or "v": is3D = !is3D; break;
                    case "q": yaw -= MathF.PI / 12; break;
                    case "e": yaw += MathF.PI / 12; break;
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
                        if (action != GameInput.None && !session.Finished)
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
            host.Trace.Enter(FramePhase.Simulation);
            int stepped = 0;
            bool held = false;
            for (int i = 0; i < steps; i++)
            {
                if (game.Cinematic && game.IsComplete && from == null)
                {
                    session.Seek(0);
                    host.ResetHistory();
                    continue;
                }
                if (session.Finished) break;
                if (follow && from != null && game.Tick >= session.LastTick) break;
                bool advanced = follow ? session.Step()
                    : controls != null ? controls.Step(session, editing)
                    : session.Step(pending.TryDequeue(out var action) ? action : GameInput.None);
                if (!advanced)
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
                effects?.Advance(session);
                if (!session.Played) continue;
                foreach (var item in game.Events)
                    if (game.RumbleFor(item) is { } rumble)
                        Shake(item, rumble);
            }
            // A finished or exhausted run holds its last tick instead of blending toward it.
            held |= session.Finished && !(game.Cinematic && from == null)
                || follow && from != null && game.Tick >= session.LastTick;
            if (held) sound?.HoldLoops();
            host.Trace.Stepped(game.Tick, stepped);
            host.Trace.Enter(FramePhase.Host);
            float blend = session.Blend(held ? 1 : clock.Blend);
            if (cuts != game.TimeControl.Cuts)
            {
                // An instant replay started or ended.
                cuts = game.TimeControl.Cuts;
                host.ResetHistory();
            }
            if (reloader?.Poll(timer.Elapsed) is { } outcome) reloader.Present(outcome, blend);
            else DrawBlended(blend);
            // A benchmark measures the replay from its first tick, not from wherever it is after the first draw's compiles.
            if (windowed && host.Trace.Frame == 1) previous = timer.Elapsed;
            if (startupFrames > 0)
            {
                long presented = host.Presentation.Presented;
                if (presented > 1) startupIntervals.Add((timer.Elapsed - shown).TotalMilliseconds);
                if (presented > 0) shown = timer.Elapsed;
                if (presented >= startupFrames || windowed && held) return;
            }
        }
    }

    // In a game for several players, only the controller of the one it happened to shakes.
    void Shake(GameEvent item, Rumble rumble)
    {
        var time = TimeSpan.FromMilliseconds(rumble.Milliseconds);
        if (game is not PartyGame party || party.PlayerFor(item) is not { } player) host.Rumble(rumble.Strong, rumble.Weak, time);
        else if ((controls as PartyLive)?.PadOf(player) is { } pad) host.Rumble(pad, rumble.Strong, rumble.Weak, time);
    }

    // The frames after the first one shown in a startup run: where first-use compiles and uploads land in play.
    JsonObject StartupRun()
    {
        var sorted = startupIntervals.Order().ToArray();
        double At(double q) => sorted.Length == 0 ? 0 : sorted[Math.Clamp((int)Math.Ceiling(q * sorted.Length) - 1, 0, sorted.Length - 1)];
        double median = At(.5);
        return new JsonObject
        {
            ["frames"] = startupFrames, ["intervals"] = sorted.Length, ["medianMs"] = median, ["p95Ms"] = At(.95),
            ["p99Ms"] = At(.99), ["worstMs"] = sorted.Length == 0 ? 0 : sorted[^1],
            // Frames more than twice the median and over a 60 Hz frame, such as a pipeline compiled at first use.
            ["stalls"] = sorted.Count(ms => ms > Math.Max(2 * median, 1000.0 / 60))
        };
    }

    static JsonNode? Section(Action<Utf8JsonWriter> write)
    {
        var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }
        return JsonNode.Parse(buffer.ToArray())!.AsObject().Single().Value?.DeepClone();
    }

    JsonObject Measure()
    {
        var ms = new double[frames];
        long start = Stopwatch.GetTimestamp();
        Draw();
        double firstFrameMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        for (int i = 0; i < 5; i++) Draw();
        long totalUploadBytes = 0;
        double simulation = 0, sceneTime = 0, submission = 0, wait = 0, upload = 0;
        double shadow = 0, color = 0, overlay = 0, transparent = 0, post = 0, depth = 0, fog = 0;
        int overlays = 0, alphaFrames = 0, postFrames = 0, depthFrames = 0, fogFrames = 0;
        // Light clusters across the measured frames: build time, the busiest frame and overflow.
        double clusterMs = 0;
        int mostVisible = 0, mostAssignments = 0, longestList = 0, overflowFrames = 0;
        double lastSimulation = 0, lastScene = 0;
        // GPU time per frame stage from timestamp queries. Results trail the frame by a few frames.
        var gpuTotals = new double[(int)Enum.GetValues<FrameStage>().Max() + 1];
        var gpuOverlaps = new double[gpuTotals.Length];
        var gpuFrames = new int[gpuTotals.Length];
        double gpuBetween = 0;
        int gpuBetweenFrames = 0;
        System.Numerics.Matrix4x4 camera = default;
        start = Stopwatch.GetTimestamp();
        for (int i = 0; i < frames; i++)
        {
            long before = Stopwatch.GetTimestamp();
            host.Trace.Enter(FramePhase.Simulation);
            if ((from != null && game.Tick >= session.LastTick) || !session.Step())
            {
                session.Seek(tick);
                host.ResetHistory();
            }
            long stepped = Stopwatch.GetTimestamp();
            host.Trace.Stepped(game.Tick, 1);
            host.Trace.Blended(1);
            host.Trace.Enter(FramePhase.Scene);
            game.Output = new(width, height);
            var scene = game.Draw(is3D, (float)width / height, yaw);
            long drawn = Stopwatch.GetTimestamp();
            host.Draw(scene);
            ms[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            lastSimulation = Stopwatch.GetElapsedTime(before, stepped).TotalMilliseconds;
            lastScene = Stopwatch.GetElapsedTime(stepped, drawn).TotalMilliseconds;
            camera = scene.ViewProjection;
            simulation += lastSimulation;
            sceneTime += lastScene;
            var profile = host.LastTimings;
            submission += profile.SubmissionMs;
            wait += profile.WaitMs;
            upload += profile.UploadMs;
            if (profile.ShadowMs is double s) { shadow += s; RecordLitFrame(); }
            color += profile.ColorMs;
            if (profile.TransparentMs is double a) { transparent += a; alphaFrames++; }
            if (profile.PostProcessMs is double p) { post += p; postFrames++; }
            if (profile.DepthMs is double d) { depth += d; depthFrames++; }
            if (profile.AtmosphereMs is double f) { fog += f; fogFrames++; }
            if (profile.OverlayMs is double o) { overlay += o; overlays++; }
            foreach (var stage in host.TimedStages)
                if (host.GpuStageMs(stage) is double g)
                {
                    gpuTotals[(int)stage] += g; gpuFrames[(int)stage]++;
                    gpuOverlaps[(int)stage] += host.GpuOverlapMs(stage) ?? 0;
                }
            if (host.GpuBetweenPassesMs is double between) { gpuBetween += between; gpuBetweenFrames++; }
            totalUploadBytes += host.UploadedBytes;
            clusterMs += host.LocalLightBuildMs;
            mostVisible = Math.Max(mostVisible, host.VisibleLocalLights);
            mostAssignments = Math.Max(mostAssignments, host.LocalLightAssignments);
            longestList = Math.Max(longestList, host.PeakClusterLights);
            if (host.LocalLightOverflow > 0) overflowFrames++;
        }
        double seconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
        using var process = Process.GetCurrentProcess();
        Array.Sort(ms);
        // Count only frames that submitted each pass. Keep absence distinct from zero cost.
        double? GpuAverage(params FrameStage[] stages)
        {
            if (stages.All(s => gpuFrames[(int)s] == 0)) return null;
            return stages.Sum(s => gpuFrames[(int)s] == 0 ? 0 : gpuTotals[(int)s] / gpuFrames[(int)s]);
        }
        JsonObject? Pass(double total, int count, params FrameStage[] stages) => count == 0 ? null :
            new JsonObject { ["frames"] = count, ["cpuMs"] = total / count, ["gpuMs"] = GpuAverage(stages) };
        JsonObject GpuStages(Func<FrameStage, double?> ms)
        {
            var result = new JsonObject();
            foreach (var stage in host.TimedStages) result[JsonNamingPolicy.CamelCase.ConvertName(stage.ToString())] = ms(stage);
            return result;
        }
        string? gpuReason = host.GpuTimingStatus switch
        {
            "timestamps" => null,
            "calibrating" => "Timestamps had not arrived and calibrated within the measured frames. Measure more frames.",
            _ => "This device has no WebGPU timestamp queries."
        };
        // Keep one exact frame for correlation with a capture. Serialize outside the timed loop.
        JsonObject? Stage(FrameStage stage, double? ms)
        {
            if (!ms.HasValue) return null;
            var counts = host.PassStats(stage);
            // Sun cascades in atlas order. Local light faces are in the shadow totals only.
            var cascades = stage == FrameStage.Shadow && host.ShadowCascades > 0
                ? Json.List(Enumerable.Range(0, host.ShadowCascades).Select(i => new JsonObject
                {
                    ["drawCalls"] = host.CascadeStats(i).DrawCalls, ["triangles"] = host.CascadeStats(i).Triangles,
                    ["redrawn"] = (host.StaticCascadeRedraws & (1 << i)) != 0,
                    ["cachedTriangles"] = host.CachedCascadeStats(i).Triangles
                })) : null;
            return new JsonObject
            {
                ["cpuMs"] = ms, ["gpuMs"] = stage == FrameStage.Accumulate && host.GpuStageMs(FrameStage.Resolve) is double r
                    ? (host.GpuStageMs(stage) ?? 0) + r : host.GpuStageMs(stage),
                ["drawCalls"] = counts.DrawCalls, ["triangles"] = counts.Triangles,
                ["cascades"] = cascades
            };
        }
        var last = host.LastTimings;
        var lastFrame = new JsonObject
        {
            ["tick"] = game.Tick, ["width"] = width, ["height"] = height, ["view"] = is3D ? "3d" : "2d", ["yaw"] = yaw,
            ["viewProjection"] = Json.List(new[]
            {
                camera.M11, camera.M12, camera.M13, camera.M14, camera.M21, camera.M22, camera.M23, camera.M24,
                camera.M31, camera.M32, camera.M33, camera.M34, camera.M41, camera.M42, camera.M43, camera.M44
            }),
            ["simulationMs"] = lastSimulation, ["sceneMs"] = lastScene, ["submissionMs"] = last.SubmissionMs,
            ["waitMs"] = last.WaitMs, ["uploadMs"] = last.UploadMs, ["uploadedBytes"] = host.UploadedBytes,
            ["geometryBytes"] = host.GeometryBytes, ["drawCalls"] = host.DrawCalls, ["triangles"] = host.Triangles,
            ["culledInstances"] = host.CulledInstances,
            ["textures"] = new JsonObject { ["atlasBytes"] = host.AtlasBytes,
            ["environmentBytes"] = host.EnvironmentBytes,
                ["materialBytes"] = host.MaterialBytes, ["targetBytes"] = host.TargetBytes,
                ["targetCount"] = host.TargetCount },
            ["worldFormat"] = host.WorldFormat, ["hdrStatus"] = host.HdrStatus, ["hdrReason"] = host.HdrReason,
            ["temporalStatus"] = host.TemporalStatus, ["temporalResets"] = host.TemporalResets,
            ["effects"] = Json.List(host.ActiveEffects),
            ["occlusionStatus"] = host.OcclusionStatus, ["reflectionStatus"] = host.ReflectionStatus,
            ["reflectionResets"] = host.ReflectionResets,
            ["localShadowFaces"] = host.LocalShadowFaces, ["localShadowRedraws"] = host.LocalShadowRedraws,
            ["localShadowsDropped"] = host.LocalShadowsDropped,
            ["shadowCascades"] = host.ShadowCascades,
            ["staticCascadeBypassed"] = host.StaticCascadeBypassed,
            ["staticCascadeCopyBytes"] = host.StaticCascadeCopyBytes,
            ["localLights"] = new JsonObject
            {
                ["count"] = host.LocalLightCount, ["visible"] = host.VisibleLocalLights,
                ["assignments"] = host.LocalLightAssignments,
                ["peakPerCluster"] = host.PeakClusterLights, ["overflow"] = host.LocalLightOverflow,
                ["bytes"] = host.LocalLightBytes, ["buildMs"] = host.LocalLightBuildMs
            },
            ["stages"] = Stages(), ["gpuStatus"] = host.GpuTimingStatus, ["gpuTickNs"] = host.GpuTickNanoseconds,
            ["gpuStages"] = GpuStages(host.GpuStageMs),
            ["passes"] = new JsonObject
            {
                ["shadow"] = Stage(FrameStage.Shadow, last.ShadowMs),
                ["color"] = Stage(FrameStage.Opaque, last.ColorMs),
                ["transparent"] = Stage(FrameStage.Transparent, last.TransparentMs),
                ["postProcess"] = Stage(FrameStage.PostProcess, last.PostProcessMs),
                ["overlay"] = Stage(FrameStage.Hud, last.OverlayMs),
                ["depth"] = Stage(FrameStage.Depth, last.DepthMs), ["views"] = Stage(FrameStage.Views, last.ViewsMs),
                ["atmosphere"] = Stage(FrameStage.Atmosphere, last.AtmosphereMs)
            }
        };
        return new JsonObject
        {
            ["lastFrame"] = lastFrame, ["frames"] = frames, ["litFrames"] = litFrames,
            ["framesPerSecond"] = frames / seconds, ["firstFrameMs"] = firstFrameMs,
            ["medianMs"] = (ms[(frames - 1) / 2] + ms[frames / 2]) * .5,
            ["peakWorkingSetBytes"] = PeakMemory.Bytes(process),
            ["p95Ms"] = ms[(int)Math.Ceiling(frames * .95) - 1],
            ["p99Ms"] = ms[(int)Math.Ceiling(frames * .99) - 1],
            ["worstMs"] = ms[^1], ["drawCalls"] = host.DrawCalls, ["totalUploadBytes"] = totalUploadBytes,
            ["simulationMs"] = simulation / frames, ["sceneMs"] = sceneTime / frames,
            ["submissionMs"] = submission / frames, ["waitMs"] = wait / frames, ["uploadMs"] = upload / frames,
            ["gpuStatus"] = host.GpuTimingStatus, ["gpuReason"] = gpuReason, ["gpuTickNs"] = host.GpuTickNanoseconds,
            ["gpuStages"] = GpuStages(stage => GpuAverage(stage)),
            ["gpuOverlaps"] = GpuStages(stage => gpuFrames[(int)stage] == 0 ? null : gpuOverlaps[(int)stage] / gpuFrames[(int)stage]),
            ["gpuBetweenMs"] = gpuBetweenFrames == 0 ? null : gpuBetween / gpuBetweenFrames,
            ["gpuLoss"] = GpuStages(stage => host.GpuStageLoss(stage)),
            ["localLights"] = new JsonObject
            {
                ["buildMs"] = clusterMs / frames, ["visible"] = mostVisible, ["assignments"] = mostAssignments,
                ["peakPerCluster"] = longestList, ["overflowFrames"] = overflowFrames
            },
            ["passes"] = new JsonObject
            {
                ["shadow"] = Pass(shadow, litFrames, FrameStage.Shadow), ["color"] = Pass(color, frames, FrameStage.Opaque),
                ["transparent"] = Pass(transparent, alphaFrames, FrameStage.Transparent),
                ["postProcess"] = Pass(post, postFrames, FrameStage.PostProcess),
                ["overlay"] = Pass(overlay, overlays, FrameStage.Hud), ["depth"] = Pass(depth, depthFrames, FrameStage.Depth),
                ["atmosphere"] = Pass(fog, fogFrames, FrameStage.Atmosphere)
            }
        };
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Mantis native host: {ex.Message}");
    if (ex is not UsageException)
    {
        if (crashes?.Report(ex) is { } report) Console.Error.WriteLine($"Crash report: {report}");
        // Captures and renders write no report, so say where it happened.
        else if (ex is not (ArgumentException or InvalidDataException or IOException)) Console.Error.WriteLine(ex);
    }
    return 2;
}

static string Capture(string path, Func<string> describe, Action<string> draw)
{
    string directory = Path.GetDirectoryName(path)!;
    Directory.CreateDirectory(directory);
    string temp = Path.Combine(directory, $".{Guid.NewGuid():N}.png");
    try
    {
        draw(temp);
        string receipt = describe();
        File.WriteAllText(temp + ".json", receipt + Environment.NewLine);
        File.Move(temp, path);
        try { File.Move(temp + ".json", path + ".json"); }
        catch { File.Delete(path); throw; }
        return receipt;
    }
    finally
    {
        File.Delete(temp);
        File.Delete(temp + ".json");
    }
}

// A mistake in the command, not a crash.
internal sealed class UsageException(string message, Exception? inner = null) : ArgumentException(message, inner);

// Receipts are JSON nodes rather than anonymous objects, so trimmed exports serialize them without reflection.
internal static class Json
{
    public static JsonArray List(IEnumerable<string> items) => new([.. items.Select(item => (JsonNode?)item)]);
    public static JsonArray List(IEnumerable<int> items) => new([.. items.Select(item => (JsonNode?)item)]);
    public static JsonArray List(IEnumerable<float> items) => new([.. items.Select(item => (JsonNode?)item)]);
    public static JsonArray List(IEnumerable<JsonNode> items) => new([.. items]);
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

internal interface ILiveControls
{
    void Reset();
    /// <summary>Whether someone meant the input, which takes over a replay.</summary>
    bool Handle(NativeInput input);
    bool Step(GameSession session, bool editing);
}

// Several players at one screen. The engine seats them, so a browser follows the same rules.
internal sealed class PartyLive(GameSession session, PartyControls controls) : ILiveControls
{
    // A reload during play replaces the game.
    private PartyGame Game => (PartyGame)session.Game;

    public void Reset() => controls.Restart();

    public uint? PadOf(int player) => controls.DeviceOf(player) is > 0 and var pad ? (uint)pad : null;

    public bool Handle(NativeInput input)
    {
        switch (input.Name)
        {
            case "text": controls.Text.Append(input.Text!); return true;
            case "text.backspace": controls.Text.Backspace(); return true;
            case "text.submit": controls.Text.Submit(); return true;
            case "text.cancel": controls.Text.Cancel(); return true;
            case "blur": controls.Release(); return false;
            case "disconnected": controls.Disconnect((int)input.Pad); return false;
            case "motion": return controls.Move(Game, input.Value, input.Y);
        }
        return input.Code is { } code &&
            controls.Set(Game, input.Pad == 0 ? PartyControls.Keyboard : (int)input.Pad, code, input.Value);
    }

    public bool Step(GameSession session, bool editing) => session.StepParty(controls.Take(Game, editing));
}

// Events can arrive between simulation ticks. Keep each physical source down
// independently so releasing Ctrl while C is held doesn't release crouch.
internal sealed class LiveControls : ILiveControls
{
    private readonly HashSet<string> _down = [];
    private readonly TextInputQueue _text = new();
    private PlayerButtons _held, _pressed, _released;
    private double _mouseX, _mouseY, _leftX, _leftY, _rightX, _rightY;

    private readonly Dictionary<string, (string Action, PlayerButtons Button)> _controls;
    private readonly HashSet<string> _directions = [];

    public LiveControls(CommandBindings bindings, bool escapePauses = false)
    {
        _controls = bindings.Map.ToDictionary(entry => KeyName(entry.Key), entry =>
            (entry.Value, Enum.TryParse<PlayerButtons>(entry.Value, out var button) ? button : PlayerButtons.None));
        if (escapePauses) _controls["escape"] = ("Pause", PlayerButtons.Pause);
        // Enter confirms a menu, as Space does.
        _controls.TryAdd("return", ("Jump", PlayerButtons.Jump));
        _controls.TryAdd("kpenter", ("Jump", PlayerButtons.Jump));
    }

    // Platform key names and browser physical key names describe the same positions.
    private static string KeyName(string code) => code switch
    {
        "ShiftLeft" => "lshift", "ShiftRight" => "rshift",
        "ControlLeft" => "lctrl", "ControlRight" => "rctrl",
        "Mouse0" => "mouse.left", "Mouse2" => "mouse.right",
        "Enter" => "return", "Quote" => "apostrophe", "BracketLeft" => "leftbracket", "BracketRight" => "rightbracket",
        "Equal" => "equals", _ when code.StartsWith("Numpad", StringComparison.Ordinal) => "kp" + code[6..].ToLowerInvariant(),
        _ when code.StartsWith("Key", StringComparison.Ordinal) => code[3..].ToLowerInvariant(),
        _ when code.StartsWith("Arrow", StringComparison.Ordinal) => code[5..].ToLowerInvariant(),
        _ when CommandBindings.IsPad(code) => "pad." + code[3..],
        _ => code.ToLowerInvariant()
    };

    public void Reset()
    {
        _down.Clear();
        _text.Clear();
        _directions.Clear();
        _held = _pressed = _released = 0;
        _mouseX = _mouseY = _leftX = _leftY = _rightX = _rightY = 0;
    }

    // Only intentional input takes over a replay. Releases, focus changes,
    // device removal and stick drift inside the dead zone don't interrupt it.
    public bool Handle(NativeInput input)
    {
        string key = input.Name;
        double value = input.Value;
        switch (key)
        {
            case "text": _text.Append(input.Text!); return true;
            case "text.backspace": _text.Backspace(); return true;
            case "text.submit": _text.Submit(); return true;
            case "text.cancel": _text.Cancel(); return true;
            case "blur":
                var released = _released | _held;
                Reset();
                _released = released;
                return false;
            case "disconnected":
                _down.RemoveWhere(k => k.StartsWith("pad.", StringComparison.Ordinal));
                _leftX = _leftY = _rightX = _rightY = 0;
                ButtonsChanged();
                return false;
            case "motion":
                _mouseX += value;
                _mouseY += input.Y;
                return value != 0 || input.Y != 0;
            case "pad.LeftX": return (_leftX = Stick(value)) != 0;
            case "pad.LeftY": return (_leftY = Stick(value)) != 0;
            case "pad.RightX": return (_rightX = Stick(value)) != 0;
            case "pad.RightY": return (_rightY = Stick(value)) != 0;
        }
        if (!_controls.ContainsKey(key)) return false;
        bool down = value >= .5;
        if (down ? !_down.Add(key) : !_down.Remove(key)) return false;
        ButtonsChanged();
        return down;
    }

    private static double Stick(double value) => InputControls.WithoutDeadZone(value);

    private void ButtonsChanged()
    {
        PlayerButtons next = 0;
        _directions.Clear();
        foreach (string key in _down)
        {
            var (action, button) = _controls[key];
            if (button == 0) _directions.Add(action);
            else next |= button;
        }
        _pressed |= next & ~_held;
        _released |= _held & ~next;
        _held = next;
    }

    private int Axis(string action) => _directions.Contains(action) ? 1 : 0;

    public bool Step(GameSession session, bool editing) => session.StepCommand(Consume(editing));

    private PlayerCommand Consume(bool editing)
    {
        if (editing) return new() { Text = _text.Take() };
        var command = new PlayerCommand(
            Math.Clamp(Axis("Right") - Axis("Left") + _leftX, -1, 1),
            Math.Clamp(Axis("Forward") - Axis("Backward") - _leftY, -1, 1),
            .002 * _mouseX + .05 * _rightX, -.002 * _mouseY - .05 * _rightY,
            Axis("LeanRight") - Axis("LeanLeft"),
            _held, _pressed, _released);
        // Continuous input survives all catch-up ticks. Motion and edges don't.
        _mouseX = _mouseY = 0;
        _pressed = _released = 0;
        return command;
    }
}
