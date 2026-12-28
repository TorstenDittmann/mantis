// Drive the Picket sample, a game-owned loop with 35 remappable actions, headless and in a real window.
// The same platform events must give the same commands and state on both paths, remapped controls must
// replace the old ones, and the loop host's capture and profiler must report. Sound goes through LoopAudio
// without a Game: the same events must issue the same voice commands headless, where no clip is decoded,
// and in a window, where a device plays and records them, and mute and pause must silence the loops.
// Picket draws its ground with an unlit surface function that reads a project global, prepared by `mantis prepare`
// like a Game project's: its prepared assets must be current and pass `mantis check`, a window and the Linux
// export must draw the mown lanes, and `mantis play --watch` must recompile an edited function, show it in the
// running host and keep the last good frame after a compile error. Needs glslangValidator and naga for the edit.
// Usage: dotnet run tests/picket-smoke.cs
// CI materials: Drive a game-owned loop with 35 remappable actions headless and in a window
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-picket-");
    var work = scratch.Path;
    string project = Path.Combine(Repo.Root, "samples", "Picket");
    var build = Command.Run("dotnet", ["build", project, "-c", "Release", "--nologo", "-v:q"], timeout: TimeSpan.FromMinutes(4));
    Check.That(build.Code == 0, build.Output + build.Error);
    string dll = Path.Combine(project, "bin", "Release", Repo.TargetFramework, "Picket.dll");
    string[] unset = ["MANTIS_ROOT"];
    JsonNode Mantis(string? directory, params object[] arguments)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. arguments], directory ?? work, timeout: TimeSpan.FromMinutes(20), unset: unset);
        Check.That(result.Code == 0, (string.Join(' ', arguments), result.Output, result.Error));
        return JsonNode.Parse(result.Output.Trim().Split('\n')[^1])!;
    }

    // The committed prepared assets are current, so checking them starts no compiler.
    var prepared = Mantis(null, "prepare", "--project", project, "--check");
    Check.That((string?)prepared["status"] == "current" && prepared["surfacesCompiled"]!.AsArray().Count == 0, prepared);
    Check.That((int)prepared["surfaces"]! == 1 && (int)prepared["sounds"]! == 5, prepared);
    var checkedAssets = Mantis(null, "check", "--project", project);
    var kinds = checkedAssets["assets"]!.AsArray().Select(a => $"{a!["kind"]}:{a["id"]}").ToHashSet();
    Check.That((string?)checkedAssets["host"] == "Picket" && kinds.Contains("surface:turf") && kinds.Contains("sound:wind"), checkedAssets);
    Console.WriteLine("Passed prepare --check and check for a game-owned host");

    // One press and release per frame pair, covering every button action, then movement, look, a shot and payloads.
    var events = new JsonArray();
    int frame = 0;
    void Add(int at, JsonObject entry)
    {
        entry["frame"] = at;
        events.Add(entry);
    }
    void Tap(string kind, string name)
    {
        Add(frame, new JsonObject { [kind] = name, ["down"] = true });
        Add(frame + 1, new JsonObject { [kind] = name, ["down"] = false });
        frame += 2;
    }
    string forward = "W";
    JsonArray Script(string forwardKey)
    {
        events.Clear();
        frame = 0;
        Add(0, new JsonObject { ["key"] = forwardKey, ["down"] = true });
        Add(40, new JsonObject { ["key"] = forwardKey, ["down"] = false });
        Add(41, new JsonObject { ["motion"] = new JsonArray(40, 0) });
        Add(42, new JsonObject { ["motion"] = new JsonArray(-40, 0) });
        Add(43, new JsonObject { ["axis"] = "LeftY", ["value"] = -32768 });
        Add(63, new JsonObject { ["axis"] = "LeftY", ["value"] = 0 });
        frame = 64;
        Tap("key", "R");
        Tap("mouse", "Left");
        foreach (var key in new[] { "Space", "C", "Z", "Z", "LShift", "LAlt", "Q", "E", "V", "G", "F", "X", "Tab", "M",
                     "Grave", "T", "B", "L", "RShift", "K", "U", "N", "Alpha3", "Pageup", "Pageup", "F2" })
            Tap("key", key);
        Tap("mouse", "Right");
        Tap("mouse", "Middle");
        Add(frame++, new JsonObject { ["wheel"] = -1 });
        Tap("pad", "DPadLeft");
        Tap("pad", "South");
        Tap("key", "Escape");
        Tap("key", "Escape");
        // F9 mutes and unmutes the sound without reaching the command.
        Tap("key", "F9");
        frame += 4;
        Tap("key", "F9");
        return events;
    }
    string Write(string name, JsonArray script)
    {
        string path = Path.Combine(work, name);
        File.WriteAllText(path, script.ToJsonString());
        return path;
    }
    string plain = Write("plain.json", Script(forward));
    int frames = frame + 10;
    string remapped = Write("remapped.json", Script("I"));

    var icd = Environment.GetEnvironmentVariable("VK_DRIVER_FILES");
    if (string.IsNullOrEmpty(icd)) icd = Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").First();
    JsonNode Run(bool window, params object[] args) => RunFile(window, dll, args);
    JsonNode RunFile(bool window, string program, params object[] args)
    {
        var environment = new Dictionary<string, string>
        {
            ["VK_DRIVER_FILES"] = icd, ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "dummy", ["XDG_RUNTIME_DIR"] = work
        };
        object[] start = program.EndsWith(".dll", StringComparison.Ordinal) ? ["dotnet", program] : [program];
        var (file, command) = window ? ("xvfb-run", (object[])["-a", .. start, .. args]) : (start[0].ToString()!, (object[])[.. start[1..], .. args]);
        var result = Command.Run(file, command, work, environment, timeout: TimeSpan.FromSeconds(180));
        Check.That(result.Code == 0, (args, result.Output, result.Error));
        return JsonNode.Parse(result.Output.Trim().Split('\n')[^1])!;
    }

    var headlessTrace = Path.Combine(work, "headless-audio.json");
    var headless = Run(false, "headless", "--frames", frames, "--script", plain, "--audio-trace", headlessTrace);
    var state = headless["state"]!;
    Check.That((int)headless["actions"]! >= 30, headless);
    Check.That(state["presses"]!.AsObject().All(p => (int)p.Value! >= 1), state);
    Check.Equal(3, (int)state["weapon"]!);    // slot 3, next by the wheel, previous on the pad
    Check.Equal(300, (int)state["zeroing"]!); // two payload steps of 100
    Check.Equal(2, (int)state["emote"]!);
    Check.Equal(29, (int)state["ammo"]!);
    Check.Equal(1, (int)state["hits"]!);
    Check.That(!(bool)state["paused"]! && (double)state["z"]! > 3, state);
    Console.WriteLine("Passed headless actions and payloads");

    // Headless sound: shots, the hit, reloads, the landing, the wind bed and footsteps, all without decoding.
    var quiet = headless["host"]!["audio"]!;
    Check.That((bool)quiet["headless"]! && quiet["driver"] is null && (int)quiet["decoded"]! == 0, quiet);
    Check.That((int)quiet["starts"]! >= 5 && (int)quiet["loopStarts"]! >= 2 && (int)quiet["rumbles"]! >= 2, quiet);
    var log = JsonNode.Parse(File.ReadAllText(headlessTrace))!["log"]!.AsArray().Select(c => (string)c![0]!).ToList();
    int Index(string what, int from = 0) => log.IndexOf(what, from);
    Check.That(Index("hold") > 0 && Index("mute") > Index("hold") && Index("unmute") > Index("mute"), log);
    // Pausing fades the loops and unpausing starts them again, as does unmuting.
    Check.That(log.Skip(Index("hold")).Take(Index("mute") - Index("hold")).Contains("start"), log);
    Check.That(log.Skip(Index("unmute")).Contains("start"), log);
    Console.WriteLine("Passed headless sound without decoding");

    var capture = Path.Combine(work, "frame.png");
    var recording = Path.Combine(work, "picket.wav");
    var desktop = Run(true, "play", "--lockstep", "--frames", frames, "--script", plain, "--width", 320, "--height", 180,
        "--capture", capture, "--capture-frame", 70, "--profile", "--audio-trace", Path.Combine(work, "desktop-audio.json"),
        "--record-audio", recording);
    Check.Json(headless["state"]!.ToJsonString(), desktop["state"]);
    Check.Equal((string)headless["commandHash"]!, (string)desktop["commandHash"]!);
    var host = desktop["host"]!;
    Check.Equal(frames, (int)host["frames"]!);
    Check.Equal(frames, (int)host["ticks"]!);
    Check.That((int)host["profile"]!["frameMs"]!["count"]! == frames - 1, host);
    Check.That(File.Exists(capture + ".json") && (int)JsonNode.Parse(File.ReadAllText(capture + ".json"))!["frame"]! == 70, host);
    var image = Rgb.Load(capture);
    Check.That(image.Width == 320 && image.Height == 180 && image.HasMoreColorsThan(16), (image.Width, image.Height));
    Check.That(Lanes(image) >= MownLanes, ("lanes", Lanes(image)));
    Console.WriteLine($"Passed desktop events, capture and profile, with {Lanes(image)} lane edges from the turf function");

    // The window plays through a device, here the dummy driver, and issues exactly the headless commands.
    var loud = host["audio"]!;
    Check.Equal((string)quiet["commandHash"]!, (string)loud["commandHash"]!);
    Check.Equal((int)quiet["starts"]!, (int)loud["starts"]!);
    Check.That(!(bool)loud["headless"]! && (string?)loud["driver"] == "dummy" && (int)loud["clipsQueued"]! > 0, loud);
    Check.That((int)loud["decoded"]! > 0 && !(bool)loud["muted"]!, loud);
    var wav = File.ReadAllBytes(recording);
    Check.That(wav.Length > 44 + 4800 * 8, wav.Length);
    float peak = 0;
    for (int at = 44; at + 4 <= wav.Length; at += 4) peak = MathF.Max(peak, MathF.Abs(BitConverter.ToSingle(wav, at)));
    Check.That(peak is > .001f and <= 1, peak);
    Console.WriteLine("Passed desktop sound, device and recording");

    // Remapping moves the binding: I now walks forward and W does nothing.
    var bindings = Path.Combine(work, "bindings.json");
    var moved = Run(true, "play", "--lockstep", "--frames", frames, "--script", remapped, "--width", 320, "--height", 180,
        "--bindings", bindings, "--bind", "KeyW=KeyI");
    Check.Equal((string)headless["commandHash"]!, (string)moved["commandHash"]!);
    var saved = Run(false, "headless", "--frames", frames, "--script", plain, "--bindings", bindings);
    Check.That((double)saved["state"]!["z"]! < (double)state["z"]!, saved);
    var again = Run(false, "headless", "--frames", frames, "--script", remapped, "--bindings", bindings);
    Check.Equal((string)headless["commandHash"]!, (string)again["commandHash"]!);
    Console.WriteLine("Passed remapped and saved bindings");

    // The export ships the prepared function in asset packs, and the exported host draws it from them.
    string export = Path.Combine(work, "export");
    var exported = Mantis(null, "export", "desktop", "--project", project, "--out", export, "--target", "linux-x64", "--assets", "packs");
    Check.Equal("packs", (string?)exported["assets"]);
    string still = Path.Combine(work, "exported.png");
    Run(true, "play", "--lockstep", "--frames", 30, "--width", 320, "--height", 180, "--mute", "--capture", still);
    var shipped = RunFile(true, Path.Combine(export, "linux-x64", "Picket"), "play", "--lockstep", "--frames", 30, "--width", 320,
        "--height", 180, "--mute", "--capture", Path.Combine(work, "exported-packs.png"));
    Check.Equal("packs", (string?)shipped["host"]!["assets"]);
    var packed = Rgb.Load(Path.Combine(work, "exported-packs.png"));
    Check.That(packed.SameAs(Rgb.Load(still)), "The exported host drew a different frame from the checkout build.");
    Check.That(Lanes(packed) >= MownLanes, ("lanes", Lanes(packed)));
    Console.WriteLine("Passed the export's turf function from asset packs");

    Watch(work, icd);
    return Task.CompletedTask;
});

// The most lane edges a ground row crosses in the bottom third of a frame, counted as green steps between neighbours.
// The flat ground of a plain yard gives a handful at the weapon and crates. The mown lanes give many more.
static int Lanes(Rgb image)
{
    int best = 0;
    for (int y = image.Height * 2 / 3; y < image.Height; y++)
    {
        int edges = 0;
        for (int x = 0; x + 1 < image.Width; x++)
            if (Math.Abs(image.Pixel(x + 1, y).G - image.Pixel(x, y).G) >= 6) edges++;
        best = Math.Max(best, edges);
    }
    return best;
}

// Run a copy of Picket under `mantis play --watch`, edit its surface function, break it and repair it.
static void Watch(string work, string icd)
{
    string root = Path.Combine(work, "watched");
    string copy = Path.Combine(root, "Picket");
    Copy(Path.Combine(Repo.Root, "samples", "Picket"), copy);
    // Outside the checkout, the sample needs the engine's build settings and absolute references.
    File.Copy(Path.Combine(Repo.Root, "Directory.Build.props"), Path.Combine(root, "Directory.Build.props"));
    string csproj = Path.Combine(copy, "Picket.csproj");
    File.WriteAllText(csproj, File.ReadAllText(csproj).Replace("../../src/", Repo.Root.Replace('\\', '/') + "/src/", StringComparison.Ordinal));
    string turf = Path.Combine(copy, "Art", "turf.glsl"), source = File.ReadAllText(turf);
    string captures = Path.Combine(work, "reloads"), folder = Path.Combine(copy, "obj", "mantis", "reload");

    var start = new System.Diagnostics.ProcessStartInfo("xvfb-run",
        ["-a", "dotnet", Repo.Cli, "play", "--watch", "--project", copy, "--lockstep", "--width", "320", "--height", "180", "--mute",
         "--reload-captures", captures])
    { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, WorkingDirectory = work };
    start.Environment["VK_DRIVER_FILES"] = icd;
    start.Environment["MANTIS_VIDEO_DRIVER"] = "x11";
    start.Environment["MANTIS_AUDIO_DRIVER"] = "dummy";
    start.Environment["XDG_RUNTIME_DIR"] = work;
    start.Environment.Remove("MANTIS_ROOT");
    var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
    using var player = System.Diagnostics.Process.Start(start)!;
    // xvfb-run folds the host's stderr into its stdout, so read both.
    player.OutputDataReceived += (_, line) => { if (line.Data != null) errors.Enqueue(line.Data); };
    player.ErrorDataReceived += (_, line) => { if (line.Data != null) errors.Enqueue(line.Data); };
    player.BeginOutputReadLine();
    player.BeginErrorReadLine();
    try
    {
        // The watcher starts after the host builds. Edit once it watches.
        Wait(() => Directory.Exists(folder), TimeSpan.FromMinutes(5), "The watcher never started.");
        Thread.Sleep(1500);
        JsonNode Reload(int revision)
        {
            string receipt = Path.Combine(captures, $"reload-{revision:D6}.png.json");
            Wait(() => File.Exists(receipt), TimeSpan.FromMinutes(3), $"No capture for reload {revision}.");
            Thread.Sleep(200);
            return JsonNode.Parse(File.ReadAllText(receipt))!;
        }

        // Paint the ground: the running host must draw the new function without a restart.
        File.WriteAllText(turf, source.Replace("u.alpha = 1.;", "u.color = vec3(.9, 0., .8);\n    u.alpha = 1.;", StringComparison.Ordinal));
        var painted = Rgb.Load((string)Reload(1)["path"]!);
        int magenta = Magenta(painted);
        Check.That(magenta > painted.Width * painted.Height / 5, ("magenta pixels", magenta));
        Console.WriteLine($"Passed a watched edit of the surface function ({magenta} painted pixels)");

        // A compile error names the source line and keeps the last good frame on screen.
        File.WriteAllText(turf, source.Replace("u.alpha = 1.;", "u.alpha = 1.", StringComparison.Ordinal));
        var broken = Rgb.Load((string)Reload(2)["path"]!);
        Check.That(broken.SameAs(painted), "A failed preparation changed the frame.");
        Wait(() => errors.Any(e => e.Contains("Art/turf.glsl:", StringComparison.Ordinal)), TimeSpan.FromSeconds(30),
            string.Join('\n', errors));

        // The repaired source draws the lanes again.
        File.WriteAllText(turf, source);
        var repaired = Rgb.Load((string)Reload(3)["path"]!);
        Check.That(Magenta(repaired) == 0 && Lanes(repaired) >= MownLanes, ("lanes", Lanes(repaired)));
        Console.WriteLine("Passed a compile error that kept the last good frame and its repair");
    }
    finally
    {
        if (!player.HasExited) player.Kill(entireProcessTree: true);
        player.WaitForExit();
    }
}

static int Magenta(Rgb image)
{
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
            if (image.Pixel(x, y) is { R: > 150, G: < 60, B: > 130 }) count++;
    return count;
}

static void Wait(Func<bool> done, TimeSpan timeout, string failure)
{
    var clock = System.Diagnostics.Stopwatch.StartNew();
    while (!done())
    {
        if (clock.Elapsed > timeout) throw new CheckFailed(failure);
        Thread.Sleep(250);
    }
}

static void Copy(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (string file in Directory.GetFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    foreach (string directory in Directory.GetDirectories(source))
        if (Path.GetFileName(directory) is not ("bin" or "obj"))
            Copy(directory, Path.Combine(target, Path.GetFileName(directory)));
}

partial class Program
{
    // Fewest lane edges a frame of the mown yard shows. See Lanes.
    const int MownLanes = 10;
}
