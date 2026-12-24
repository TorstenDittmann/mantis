// DEV-07. Break and repair a temporary game over a single headless MCP connection.
// Usage: dotnet run tests/agent-iteration-smoke.cs -- [--package PATH.nupkg [--out NEW_DIRECTORY]]
//   --package  test an isolated SDK installation including the browser review
//   --out      keep the synthetic review in a new directory
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Mantis.TestSupport;
using Microsoft.Playwright;

var indented = new JsonSerializerOptions { WriteIndented = true };

return await Check.Run(async () =>
{
    string? package = null, output = null;
    for (var i = 0; i < args.Length; i++)
        switch (args[i])
        {
            case "--package" when i + 1 < args.Length: package = Path.GetFullPath(args[++i]); break;
            case "--out" when i + 1 < args.Length: output = Path.GetFullPath(args[++i]); break;
            default: throw new CheckFailed("usage: agent-iteration-smoke.cs [--package PATH.nupkg [--out NEW_DIRECTORY]]");
        }
    if (output is not null)
    {
        Check.That(package is not null, "--out requires --package");
        Check.That(!Path.Exists(output), $"{output} already exists");
        Directory.CreateDirectory(output);
    }
    using var scratch = new RenderProbe.Scratch("Mantis agent iteration ");
    var folder = scratch.Path;
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(folder, "global.json"));
    var (cli, version) = package is null ? (["dotnet", Repo.Cli], null) : Install(folder, package);
    var project = Path.Combine(folder, "Tidepool");
    var created = Command.Run(cli[0], [.. cli[1..], "new", project], folder, timeout: TimeSpan.FromSeconds(60), unset: Removed);
    Check.That(created.Code == 0 && (string?)JsonNode.Parse(created.Output)!["title"] == "Tidepool", created);

    var start = new ProcessStartInfo(cli[0], [.. cli[1..], "mcp", "--project", project])
    {
        WorkingDirectory = folder, RedirectStandardInput = true, RedirectStandardOutput = true,
    };
    foreach (var name in Removed)
        start.Environment.Remove(name);
    using var server = Process.Start(start)!;
    server.StandardInput.AutoFlush = true;
    // A stuck build can leave a descendant holding stdout open.
    using var watchdog = new Timer(_ => Stop(server), null, TimeSpan.FromSeconds(version is null ? 300 : 600), Timeout.InfiniteTimeSpan);
    (JsonNode Review, JsonObject Result)? evidence;
    try
    {
        evidence = Exercise(server, project, version);
        server.StandardInput.Close();
        Check.That(server.WaitForExit(TimeSpan.FromSeconds(30)) && server.ExitCode == 0, "the MCP server did not exit cleanly");
    }
    finally
    {
        watchdog.Change(Timeout.Infinite, Timeout.Infinite);
        Stop(server);
    }
    if (package is not null)
    {
        var (review, result) = evidence!.Value;
        result["sha256"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(package)));
        await BrowserReview(review, result, output);
    }
});

static void Stop(Process server)
{
    try
    {
        if (!server.HasExited)
            server.Kill(entireProcessTree: true);
    }
    catch (InvalidOperationException)
    {
    }
}

(JsonNode Review, JsonObject Result)? Exercise(Process server, string project, string? package)
{
    var ids = 0;
    JsonNode? Request(string method, JsonObject parameters, bool notify = false)
    {
        var packet = new JsonObject { ["jsonrpc"] = "2.0", ["method"] = method, ["params"] = parameters };
        if (!notify)
            packet["id"] = ++ids;
        server.StandardInput.WriteLine(packet.ToJsonString());
        if (notify)
            return null;
        var line = server.StandardOutput.ReadLine();
        Check.That(!string.IsNullOrEmpty(line), $"MCP closed during {method}");
        var reply = JsonNode.Parse(line!)!;
        Check.That((string?)reply["jsonrpc"] == "2.0" && (int?)reply["id"] == ids && reply["result"] is not null, reply);
        return reply["result"];
    }
    JsonNode Call(string name, JsonObject? arguments = null) => CallTool(name, false, arguments)!;
    string Broken(string name, JsonObject arguments) => (string)CallTool(name, true, arguments)!;
    JsonNode? CallTool(string name, bool broken, JsonObject? arguments)
    {
        var result = Request("tools/call", new JsonObject { ["name"] = name, ["arguments"] = arguments ?? new JsonObject() })!;
        Check.That((bool)result["isError"]! == broken, result);
        var item = result["content"]![0]!;
        Check.That((string?)item["type"] == "text", result);
        if (broken)
            return item["text"];
        Check.That(JsonNode.DeepEquals(result["structuredContent"], JsonNode.Parse((string)item["text"]!)), result);
        return result["structuredContent"];
    }
    JsonNode Inspect(JsonNode run) => Call("inspect", new() { ["runId"] = run["runId"]!.DeepClone(), ["objectId"] = "duck-1", ["tick"] = 15 });
    JsonObject Options() => new() { ["seed"] = 17, ["verify"] = true, ["expectComplete"] = true };

    var hello = Request("initialize", new JsonObject
    {
        ["protocolVersion"] = "2025-06-18", ["capabilities"] = new JsonObject(),
        ["clientInfo"] = new JsonObject { ["name"] = "mantis-iteration-smoke", ["version"] = "1" },
    })!;
    Request("notifications/initialized", [], notify: true);

    var source = Path.Combine(project, "Game.cs");
    var original = File.ReadAllText(source);
    const string Target = "RescueRange = 1";
    Check.Equal(1, original.Split(Target).Length - 1);
    var started = Stopwatch.StartNew();
    JsonNode? doctor = null;
    if (package is not null)
    {
        Check.That((string?)hello["serverInfo"]!["version"] == package, hello);
        var tools = Request("tools/list", [])!["tools"]!.AsArray();
        Check.That(tools.Any(t => (string?)t!["name"] == "doctor" && t["inputSchema"]!["properties"] is null or JsonObject { Count: 0 }), "doctor tool");
        doctor = Call("doctor");
        Check.That((bool)doctor["ready"]! && (string?)doctor["engine"] == "package" && (string?)doctor["version"] == package, doctor);
        Check.That(JsonNode.DeepEquals(doctor["project"], new JsonObject { ["selection"] = "explicit", ["found"] = true }), doctor);
        Check.That(Call("check")["objects"]!.AsArray().Any(o => (string?)o == "duck-1"), "duck-1");
    }
    var before = Call("run", Options());
    var firstMs = (long)Math.Round(started.Elapsed.TotalMilliseconds);
    Check.That((bool)before["verified"]! && (bool)before["completed"]! && (bool)before["succeeded"]! && (int)before["tick"]! == 210, before);
    Check.Equal(17, (int)before["seed"]!);
    var runs = Path.Combine(project, "artifacts", "agent", "runs");
    var path = Path.Combine(runs, (string)before["runId"]! + ".json");
    var saved = File.ReadAllBytes(path);
    var first = Inspect(before);
    Check.That((bool)first["fields"]!["rescued"]! == false, first);

    // Derive the exact one-based compiler location from the generated source.
    const string Missing = "MissingRescueRange";
    var broken = original.Replace(Target, "RescueRange = " + Missing);
    var offset = broken.IndexOf(Missing, StringComparison.Ordinal);
    var line = broken[..offset].Count(c => c == '\n') + 1;
    var column = offset - broken.LastIndexOf('\n', offset - 1);
    File.WriteAllText(source, broken);
    var message = Broken("run", Options());
    var location = $"Game.cs({line},{column})";
    Check.That(message.Split('\n').Any(row => row.Contains(location) && row.Contains("CS0103") && row.Contains(Missing)), message);

    // A failed build must not publish a trace, leave a partial file or make history unavailable.
    string[] Runs() => [.. Directory.EnumerateFileSystemEntries(runs).Order(StringComparer.Ordinal)];
    Check.That(Runs().SequenceEqual([path]), string.Join(",", Runs()));
    Check.That(File.ReadAllBytes(path).AsSpan().SequenceEqual(saved) && JsonNode.DeepEquals(Inspect(before), first), "the baseline changed");

    File.WriteAllText(source, original.Replace(Target, "RescueRange = 2"));
    var edit = Stopwatch.StartNew();
    var after = Call("run", Options());
    var editMs = (long)Math.Round(edit.Elapsed.TotalMilliseconds);
    Check.That((bool)after["verified"]! && (bool)after["completed"]! && (bool)after["succeeded"]! && (int)after["seed"]! == 17, after);
    Check.That((string?)after["runId"] != (string?)before["runId"] && !JsonNode.DeepEquals(after["build"], before["build"]), after);
    Check.That(Runs().SequenceEqual(new[] { path, Path.Combine(runs, (string)after["runId"]! + ".json") }.Order(StringComparer.Ordinal)),
        string.Join(",", Runs()));
    var change = Call("compare", new() { ["before"] = before["runId"]!.DeepClone(), ["after"] = after["runId"]!.DeepClone() });
    var difference = new JsonObject { ["tick"] = 15, ["objectId"] = "goal", ["field"] = "rescued", ["expected"] = 0, ["actual"] = 1 };
    Check.That((bool)change["equal"]! == false && JsonNode.DeepEquals(change["difference"], difference), change);
    Check.That((bool)Inspect(after)["fields"]!["rescued"]!, "the edit did not rescue the duck");
    Check.That(JsonNode.DeepEquals(Inspect(before), first) && File.ReadAllBytes(path).AsSpan().SequenceEqual(saved), "the baseline changed");
    Console.WriteLine($"DEV-07 passed. Reported CS0103 at {location}, preserved the baseline and verified the rescue at tick 15.");

    if (package is null)
        return null;
    var site = Call("export_web");
    var review = Call("review", new()
    {
        ["before"] = before["runId"]!.DeepClone(), ["after"] = after["runId"]!.DeepClone(), ["tick"] = 15, ["view"] = "2d",
        ["webId"] = site["webId"]!.DeepClone(),
    });
    return (review, new JsonObject
    {
        ["version"] = package, ["doctor"] = doctor!.DeepClone(), ["seed"] = 17, ["ticks"] = 210, ["compilerError"] = $"CS0103 {location}",
        ["firstVerifiedMs"] = firstMs, ["warmEditMs"] = editMs, ["firstDifference"] = change["difference"]!.DeepClone(),
        ["webBytes"] = site["bytes"]!.DeepClone(),
    });
}

static (string[] Cli, string Version) Install(string work, string package)
{
    var version = XDocument.Load(Path.Combine(Repo.Root, "src", "Mantis.Cli", "Mantis.Cli.csproj")).Descendants("Version").First().Value;
    Check.Equal($"Mantis.Cli.Local.{version}.nupkg", Path.GetFileName(package));
    var feed = Directory.CreateDirectory(Path.Combine(work, "packages")).FullName;
    File.Copy(package, Path.Combine(feed, Path.GetFileName(package)));
    var environment = new Dictionary<string, string> { ["NUGET_PACKAGES"] = Path.Combine(work, "cache") };
    var installed = Command.Run("dotnet", ["tool", "install", "Mantis.Cli.Local", "--tool-path", "./tools", "--source", "./packages",
        "--version", version], work, environment, timeout: TimeSpan.FromSeconds(120), unset: Removed);
    Check.That(installed.Code == 0, installed);
    string[] cli = [Path.Combine(work, "tools", OperatingSystem.IsWindows() ? "mantis.exe" : "mantis")];
    var reported = Command.Run(cli[0], ["--version"], work, unset: Removed);
    Check.That(reported.Code == 0 && reported.Output.Trim() == version, reported);
    return (cli, version);
}

static async Task BrowserReview(JsonNode review, JsonObject result, string? output)
{
    var directory = (string)review["directory"]!;
    await using var site = await StaticSite.Start(directory);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 980, Height = 680 } });
    var page = await context.NewPageAsync();
    page.SetDefaultTimeout(60000);
    var errors = Browser.Errors(page);
    var said = new List<string>();
    page.Console += (_, message) => { lock (said) said.Add($"{message.Type}: {message.Text}"); };
    try
    {
        await page.GotoAsync(site.Url + (string)review["pinned"]!);
        await page.Locator("#after .play").ClickAsync();
        await page.WaitForSelectorAsync("body[data-ready]");
        await Assertions.Expect(page.Locator("body")).ToHaveAttributeAsync("data-seed", "17");
        await Assertions.Expect(page.Locator("#check")).ToContainTextAsync("Matches trace");
        await Assertions.Expect(page.Locator("#tick")).ToHaveTextAsync("Tick 15");
        await Assertions.Expect(page.Locator("#flat")).ToHaveAttributeAsync("aria-pressed", "true");
        if (output is not null)
            await page.ScreenshotAsync(new() { Path = Path.Combine(output, "tick-15.png") });
        await context.SetOfflineAsync(true);
        await page.Locator("#switch").ClickAsync();
        await Assertions.Expect(page.Locator("#mode")).ToHaveTextAsync("Live");
        await page.WaitForFunctionAsync("Number(document.querySelector('#tick').textContent.split(' ')[1]) > 15");
        Check.That(errors.Count == 0, string.Join("\n", errors));
    }
    catch
    {
        // A page without a graphics device hides its buttons, and only the console says why.
        lock (said) Console.WriteLine("The browser said:\n" + string.Join('\n', said));
        throw;
    }
    result["chromium"] = browser.Version;
    result["pinnedTick"] = 15;
    result["offlineTakeover"] = true;
    if (output is not null)
    {
        File.WriteAllText(Path.Combine(output, "session.json"), result.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Copy(directory, Path.Combine(output, "review"));
    }
    Console.WriteLine("Installed package passed MCP setup, repair, replay comparison, web review and offline takeover.");
}

static void Copy(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var file in Directory.EnumerateFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    foreach (var folder in Directory.EnumerateDirectories(source))
        Copy(folder, Path.Combine(target, Path.GetFileName(folder)));
}

partial class Program
{
    // The game must not see a display, an engine checkout or a Sculta setup from the calling shell.
    static readonly string[] Removed =
    [
        "DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT", "MANTIS_SCULTA",
        "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly",
    ];
}
