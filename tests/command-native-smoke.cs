// Exercise the actual SDL window and controller loop under an isolated X server.
// Usage: dotnet run tests/command-native-smoke.cs
// CI input: Exercise relative mouse input, keyboard, focus and virtual controllers
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-command-");
    var work = scratch.Path;
    Directory.CreateDirectory(Path.Combine(work, "Assets"));
    File.WriteAllText(Path.Combine(work, "Assets", "manifest.json"), "{}");
    File.Copy(Path.Combine(Repo.Tests, "command-native-fixture.cs"), Path.Combine(work, "Game.cs"));
    // The probe uses the same SDL assembly as the desktop host to attach a virtual pad.
    File.WriteAllText(Path.Combine(work, "Game.csproj"), $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{Repo.TargetFramework}</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="$(MantisRoot)/src/Mantis.Game/Mantis.Game.csproj" />
            <ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />
            <EmbeddedResource Include="Assets/**/*" LogicalName="%(Identity)" WithCulture="false" />
          </ItemGroup>
        </Project>
        """);
    var icd = Environment.GetEnvironmentVariable("VK_DRIVER_FILES");
    if (string.IsNullOrEmpty(icd))
        icd = Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").First();

    JsonNode Run(object[] args, string? probe = null)
    {
        var environment = new Dictionary<string, string>
        {
            ["MANTIS_ROOT"] = Repo.Root, ["XDG_RUNTIME_DIR"] = work, ["XDG_DATA_HOME"] = Path.Combine(work, "data"), ["VK_DRIVER_FILES"] = icd,
        };
        string file = "dotnet";
        object[] command = args;
        if (probe is not null)
        {
            environment["MANTIS_VIDEO_DRIVER"] = "x11";
            environment["MANTIS_AUDIO_DRIVER"] = "dummy";
            environment["MANTIS_PROBE"] = probe;
            (file, command) = ("xvfb-run", ["-a", "dotnet", .. args]);
        }
        var result = Command.Run(file, command, work, environment, timeout: TimeSpan.FromSeconds(probe is null ? 240 : 60),
            unset: probe is null ? ["MANTIS_PROBE"] : null);
        Check.That(result.Code == 0, (string.Join(' ', args), probe, result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var trace = Run([Repo.Cli, "run", "--project", work, "--trace", "--verify"]);
    Check.That((bool)trace["verified"]! && (int)trace["tick"]! == 12, trace);
    File.WriteAllText(Path.Combine(work, "trace.json"), trace.ToJsonString());
    object[] options = ["--from", "trace.json", "--tick", 12, "--width", 320, "--height", 180];
    var shot = Run([Repo.Cli, "capture", "--project", work, "--out", "probe.png", .. options]);
    Check.That(JsonNode.DeepEquals(shot["state"], trace["state"]));
    var host = Path.Combine(work, "obj", "mantis", "desktop", "bin", "Release", Repo.TargetFramework, "Desktop.dll");
    JsonArray Samples(JsonNode result) => result["state"]!["probe"]!["samples"]!.AsArray();
    foreach (var mode in new[] { "controls", "pad", "replay", "live" })
    {
        var result = Run([host, "play", .. options], mode);
        Check.That((bool)result["followingReplay"]! == (mode == "replay") && (string?)result["view"] == "3d", result);
        var rows = Samples(result);
        switch (mode)
        {
            case "controls": CheckControls(rows); break;
            case "pad": CheckPad(rows); break;
            case "replay": Check.That(JsonNode.DeepEquals(result["state"], trace["state"]), rows); break;
            default: Check.That(rows.Count >= 12 && rows.All(r => r!.AsObject().Count == 0), rows); break;
        }
        Console.WriteLine($"Passed native command input ({mode})");
    }

    // Install keyboard and controller remaps, then launch new processes. The
    // pre-existing recording includes a logical reload at tick 8.
    var changed = Run([host, "play", .. options, "--bind", "KeyW=KeyI,KeyR=KeyJ", "--swap", "PadSouth=PadWest"], "remapped");
    CheckControls(Samples(changed));
    CheckPad(Samples(Run([host, "play", .. options], "rebound-pad")), "reload");
    Check.That(JsonNode.DeepEquals(Run([host, "play", .. options], "replay")["state"], trace["state"]));
    // If one change conflicts, don't persist earlier edits from the same request.
    var data = new Dictionary<string, string> { ["XDG_DATA_HOME"] = Path.Combine(work, "data") };
    var rejected = Command.Run("dotnet", [host, "play", "--bind", "KeyJ=KeyH,Space=KeyF"], work, data, timeout: TimeSpan.FromSeconds(20));
    Check.That(rejected.Code == 2 && rejected.Error.Contains("already controls Interact"), rejected);
    var invalid = Command.Run("dotnet", [host, "play", "--bind", "reset", "--quality", "typo"], work, data, timeout: TimeSpan.FromSeconds(20));
    Check.That(invalid.Code == 2 && invalid.Error.Contains("--quality expects"), invalid);
    CheckControls(Samples(Run([host, "play", .. options], "remapped")));
    CheckControls(Samples(Run([host, "play", .. options, "--bind", "reset"], "controls")));
    CheckPad(Samples(Run([host, "play", .. options], "pad")));
    Console.WriteLine("Passed persistent SDL command bindings, conflict rollback and historical replay.");
    return Task.CompletedTask;
});

// Sticks pass through a float.
static bool Close(JsonNode? value, double expected) => value is not null && Math.Abs((double)value - expected) <= 1e-7 * Math.Max(1, Math.Abs(expected));
static HashSet<string> Set(JsonNode? list) => list is JsonArray a ? [.. a.Select(n => (string)n!)] : [];
static bool Has(JsonNode row, string key) => row.AsObject().ContainsKey(key);

static void CheckControls(JsonArray samples)
{
    var rows = samples.Skip(12).Select(r => r!).ToList();
    var first = rows[0];
    Check.That((int)first["moveX"]! == 1 && (int)first["moveY"]! == 1 && (int)first["lean"]! == -1, first);
    Check.That(Close(first["lookX"], .020) && Close(first["lookY"], .010), first);
    HashSet<string> held = ["sprint", "crouch", "prone", "aim", "fire", "interact", "reload", "vault", "use", "inventory"];
    Check.That(Set(first["held"]).SetEquals(held) && Set(first["pressed"]).SetEquals([.. held, "jump"]), first);
    Check.Json("""["jump"]""", first["released"]);
    Check.That(Set(rows[1]["held"]).SetEquals(held) && (int)rows[1]["moveY"]! == 1, rows[1]);
    Check.That(rows.Skip(1).All(r => !Has(r, "lookX") && !Has(r, "lookY") && !Has(r, "pressed")), string.Join(',', rows));
    Check.That(rows.Any(r => Has(r, "moveX") && (int)r["moveX"]! == 1 && !Has(r, "moveY") && Set(r["held"]).SetEquals(held)));
    var released = rows.Skip(1).Where(r => Has(r, "released")).Select(r => Set(r["released"])).ToList();
    Check.That(released.Count == 1 && released[0].SetEquals(held), string.Join(',', rows));
    Check.Json("{}", rows[^1]);
}

static void CheckPad(JsonArray samples, string action = "jump")
{
    var rows = samples.Skip(12).Select(r => r!).ToList();
    var active = rows.Where(r => Has(r, "moveX")).ToList();
    HashSet<string> expected = [action, "sprint", "aim", "fire", "pause", "inventory"];
    Check.That(active.Count >= 2 && Set(active[0]["pressed"]).SetEquals(expected), string.Join(',', rows));
    foreach (var row in active)
    {
        Check.That(Close(row["moveX"], (16384 / 32767.0 - .18) / .82), row);
        Check.That((int)row["moveY"]! == 1 && (int)row["lean"]! == 1 && Close(row["lookX"], .05), row);
        Check.That(Close(row["lookY"], .05 * (.5 - .18) / .82), row);
    }
    Check.That(rows.Count(r => Has(r, "pressed")) == 1, string.Join(',', rows));
    Check.That(rows.Any(r => JsonNode.DeepEquals(r["held"], new JsonArray(action)) && !Has(r, "moveX")), string.Join(',', rows));
    var released = rows.Where(r => Has(r, "released")).Select(r => Set(r["released"])).ToList();
    Check.That(released.Count == 2 && released[0].SetEquals(expected.Except([action])) && released[1].SetEquals([action]), string.Join(',', rows));
    Check.Json("{}", rows[^1]);
}
