using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Native;
using Mantis.Platform;
using Picket;

// Picket owns its loop: it reads raw platform events, maps them to its own actions, builds its own
// command each tick and steps its own simulation. Mantis opens the window, draws the scene and
// provides captures, frame profiling and asset reloads on request. Sound goes through LoopAudio: the host's
// in a window, a headless one that never opens a device or decodes a clip otherwise. F9 mutes.
//
//   picket play [--script FILE] [--bindings FILE] [--bind A=B,...] [--swap A=B,...] [loop options]
//   picket headless --frames N [--script FILE] [--bindings FILE] [--bind A=B,...] [--swap A=B,...]
//
// Loop options are those of LoopOptions.Parse, such as --lockstep, --frames, --capture, --profile, --mute,
// --record-audio and --audio-trace.
try
{
    string mode = args.FirstOrDefault() ?? "play";
    if (mode is not ("play" or "headless")) throw new ArgumentException("Expected play or headless.");
    var loop = LoopOptions.Parse(args.Skip(1).ToArray(), out var rest, new LoopOptions
    {
        Title = "Picket", TicksPerSecond = Sim.TicksPerSecond, AssetAssembly = typeof(View).Assembly
    });
    var options = new Dictionary<string, string>();
    for (int i = 0; i < rest.Length; i += 2)
        if (i + 1 == rest.Length || !rest[i].StartsWith("--", StringComparison.Ordinal) || !options.TryAdd(rest[i], rest[i + 1]))
            throw new ArgumentException($"Unexpected argument '{rest[i]}'.");
    string? Take(string key) => options.Remove(key, out var value) ? value : null;
    var script = Take("--script") is { } scriptPath ? Script.Load(scriptPath) : null;
    var map = Bindings(Take("--bindings"), Take("--bind"), Take("--swap"));
    if (options.Count > 0) throw new ArgumentException($"Unknown option '{options.Keys.First()}'.");

    var sim = new Sim();
    var input = new ActionInput(map);
    var frame = new ActionFrame(map.Actions.Count);
    var sound = new Sound();
    void Step(LoopAudio audio)
    {
        input.Sample(frame);
        sim.Step(Controls.Command(frame, map));
        sound.Tick(sim, audio);
    }
    // Muting belongs to the player, not the simulation, so it is not an action and never reaches a command.
    void Apply(Event e, LoopAudio audio)
    {
        if (e is { Kind: EventKind.KeyDown, Key: Key.F9, Repeat: false }) audio.ToggleMute();
        else input.Apply(e);
    }

    JsonObject? report = null;
    if (mode == "headless")
    {
        int frames = loop.Frames ?? throw new ArgumentException("headless needs --frames.");
        using var audio = new LoopAudio(loop, headless: true);
        Sound.Configure(audio.Mixer);
        for (int f = 0; f < frames; f++)
        {
            foreach (var e in script?.At(f) ?? []) Apply(e, audio);
            Step(audio);
        }
        report = new JsonObject { ["audio"] = audio.Report() };
    }
    else
    {
        using var host = new LoopHost(loop);
        var view = new View();
        view.Reset(sim);
        Sound.Configure(host.Audio.Mixer);
        host.AssetsReloaded += _ =>
        {
            view.Rebuild();
            sound.Rebuild();
        };
        // Scripted runs inject events, so the pointer stays free for the test's X server.
        if (host.Window != null && script == null) host.Window.RelativeMouse = true;
        while (host.Running)
        {
            foreach (var e in script?.At(host.Frame) ?? []) EventQueue.Push(e);
            int steps = host.BeginFrame();
            foreach (var e in host.Events)
            {
                Apply(e, host.Audio);
                if (e.Kind == EventKind.FocusGained && host.Window != null && script == null) host.Window.RelativeMouse = true;
            }
            for (int i = 0; i < steps; i++)
            {
                Step(host.Audio);
                view.Advance(sim);
            }
            host.Present(view.Draw(sim, (float)host.Renderer.Width / host.Renderer.Height, host.Blend));
        }
        report = host.Report();
    }

    var presses = new JsonObject();
    foreach (var action in Enum.GetValues<Act>()) presses[Controls.Name(action)] = sim.Presses[(int)action];
    Console.WriteLine(new JsonObject
    {
        ["mode"] = mode, ["actions"] = map.Actions.Count, ["tick"] = sim.Tick,
        ["commandHash"] = sim.CommandHash.ToString("x16"),
        ["state"] = new JsonObject
        {
            ["x"] = Math.Round(sim.X, 4), ["z"] = Math.Round(sim.Z, 4), ["yaw"] = Math.Round(sim.Yaw, 4),
            ["pitch"] = Math.Round(sim.Pitch, 4), ["weapon"] = sim.Weapon, ["zeroing"] = sim.Zeroing, ["emote"] = sim.Emote,
            ["ammo"] = sim.Ammo, ["shots"] = sim.Shots, ["paused"] = sim.Paused, ["crouched"] = sim.Crouched,
            ["prone"] = sim.Prone, ["flashlight"] = sim.Flashlight, ["fireMode"] = sim.FireMode,
            ["hits"] = sim.Hit.Count(h => h), ["presses"] = presses
        },
        ["host"] = report
    }.ToJsonString());
    return 0;
}
catch (Exception e) when (e is ArgumentException or IOException or InvalidDataException)
{
    Console.Error.WriteLine($"Picket: {e.Message}");
    return 1;
}

// Saved bindings, then one-off changes such as --bind KeyW=KeyI, saved back when a file is given.
static ActionMap Bindings(string? file, string? bind, string? swap)
{
    var map = Controls.Default;
    if (file != null && File.Exists(file)) map = ActionMap.Parse(File.ReadAllText(file), map);
    foreach (var (changes, exchange) in new[] { (bind, false), (swap, true) })
        foreach (var change in changes?.Split(',') ?? [])
            map = change.Split('=') is [var from, var to] ? map.Remap(from, to, exchange)
                : throw new ArgumentException("Expected pairs of controls, such as KeyW=KeyI.");
    if (file != null && (bind != null || swap != null)) File.WriteAllText(file, map.ToJson());
    return map;
}
