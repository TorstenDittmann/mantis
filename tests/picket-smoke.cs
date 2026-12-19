// Drive the Picket sample, a game-owned loop with 35 remappable actions, headless and in a real window.
// The same platform events must give the same commands and state on both paths, remapped controls must
// replace the old ones, and the loop host's capture and profiler must report.
// Usage: dotnet run tests/picket-smoke.cs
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
    JsonNode Run(bool window, params object[] args)
    {
        var environment = new Dictionary<string, string>
        {
            ["VK_DRIVER_FILES"] = icd, ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "none", ["XDG_RUNTIME_DIR"] = work
        };
        var (file, command) = window ? ("xvfb-run", (object[])["-a", "dotnet", dll, .. args]) : ("dotnet", (object[])[dll, .. args]);
        var result = Command.Run(file, command, work, environment, timeout: TimeSpan.FromSeconds(180));
        Check.That(result.Code == 0, (args, result.Output, result.Error));
        return JsonNode.Parse(result.Output.Trim().Split('\n')[^1])!;
    }

    var headless = Run(false, "headless", "--frames", frames, "--script", plain);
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

    var capture = Path.Combine(work, "frame.png");
    var desktop = Run(true, "play", "--lockstep", "--frames", frames, "--script", plain, "--width", 320, "--height", 180,
        "--capture", capture, "--capture-frame", 70, "--profile");
    Check.Json(headless["state"]!.ToJsonString(), desktop["state"]);
    Check.Equal((string)headless["commandHash"]!, (string)desktop["commandHash"]!);
    var host = desktop["host"]!;
    Check.Equal(frames, (int)host["frames"]!);
    Check.Equal(frames, (int)host["ticks"]!);
    Check.That((int)host["profile"]!["frameMs"]!["count"]! == frames - 1, host);
    Check.That(File.Exists(capture + ".json") && (int)JsonNode.Parse(File.ReadAllText(capture + ".json"))!["frame"]! == 70, host);
    var image = Rgb.Load(capture);
    Check.That(image.Width == 320 && image.Height == 180 && image.HasMoreColorsThan(16), (image.Width, image.Height));
    Console.WriteLine("Passed desktop events, capture and profile");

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
    return Task.CompletedTask;
});
