// Pick objects in Threshold through the CLI, MCP and a browser review, then compare a material edit.
// Usage: dotnet run tests/pick-smoke.cs -- [--out DIR]
//
// The CPU-only part needs .NET. The browser part needs a Chromium build. Set CHROMIUM_PATH to use a specific
// executable. Pass --out DIR to keep the review and screenshots.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

const int Width = 640, Height = 360;
// The archivolt is a Sculta prop glazed in Game.cs. The edit only roughens it.
const string BeforeGlaze = "Prop(assets.Mesh(\"archivolt\"), .24f, .392f,";
const string AfterGlaze = "Prop(assets.Mesh(\"archivolt\"), .24f, .82f,";
string[] unset = ["DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT", "MANTISROOT", "VK_DRIVER_FILES", "VK_ICD_FILENAMES"];
var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1" };

string? output = null;
if (args.Length == 2 && args[0] == "--out")
{
    output = Path.GetFullPath(args[1]);
    Directory.CreateDirectory(output);
}
else if (args.Length != 0)
{
    Console.Error.WriteLine("Usage: dotnet run tests/pick-smoke.cs -- [--out DIR]");
    return 2;
}

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis pick ");
    await Exercise(Paths.Real(scratch.Path));
});

string ProjectCopy(string work)
{
    var game = Path.Combine(work, "Threshold");
    CopyTree(Path.Combine(Repo.Root, "samples", "Threshold"), game);
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));
    Check.That(File.ReadAllText(Path.Combine(game, "Game.cs")).Contains(BeforeGlaze));
    return game;
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var entry in Directory.EnumerateFileSystemEntries(source))
    {
        var name = Path.GetFileName(entry);
        if (name is "bin" or "obj" or "artifacts")
            continue;
        if (Directory.Exists(entry))
            CopyTree(entry, Path.Combine(target, name));
        else
            File.Copy(entry, Path.Combine(target, name));
    }
}

string Cli(string game, string work, string command, object[] options, int code = 0, string? input = null)
{
    var result = Command.Run("dotnet", [Repo.Cli, command, "--project", game, .. options], work, environment, input,
        TimeSpan.FromSeconds(900), unset);
    Check.That(result.Code == code, (command, string.Join(' ', options), result.Code, result.Output, result.Error));
    return code == 2 ? result.Error : result.Output;
}

List<JsonNode> Mcp(string game, string work, params (string Name, JsonObject Arguments)[] calls)
{
    var requests = new List<JsonObject>
    {
        new() { ["id"] = 1, ["method"] = "initialize", ["params"] = new JsonObject
        {
            ["protocolVersion"] = "2025-06-18", ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = "pick-smoke", ["version"] = "1" },
        } },
        new() { ["method"] = "notifications/initialized", ["params"] = new JsonObject() },
        new() { ["id"] = 2, ["method"] = "tools/list" },
    };
    requests.AddRange(calls.Select((c, i) => new JsonObject
    {
        ["id"] = 3 + i, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = c.Name, ["arguments"] = c.Arguments },
    }));
    var text = string.Concat(requests.Select(r =>
    {
        var packet = new JsonObject { ["jsonrpc"] = "2.0" };
        foreach (var (key, value) in r.ToList())
        {
            r.Remove(key);
            packet[key] = value;
        }
        return packet.ToJsonString() + "\n";
    }));
    var replies = Cli(game, work, "mcp", [], input: text).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToList();
    Check.That(replies.Select(r => (int)r["id"]!).SequenceEqual(Enumerable.Range(1, 2 + calls.Length)), string.Join('\n', replies));
    var tools = replies[1]["result"]!["tools"]!.AsArray().ToDictionary(t => (string)t!["name"]!, t => t!["inputSchema"]!["properties"]!.AsObject());
    Check.That(new[] { "x", "y", "map", "bookmark", "runId", "tick", "width", "height", "yaw" }.All(tools["pick"].ContainsKey));
    Check.That(new[] { "beforePickId", "afterPickId" }.All(tools["review"].ContainsKey));
    Check.That(new[] { "name", "tick", "view", "delete" }.All(tools["bookmark"].ContainsKey));
    var results = new List<JsonNode>();
    foreach (var reply in replies.Skip(2))
    {
        var result = reply["result"]!;
        var content = (string)result["content"]![0]!["text"]!;
        if ((bool)result["isError"]!)
            results.Add(JsonValue.Create(content));
        else
        {
            Check.That(JsonNode.DeepEquals(result["structuredContent"], JsonNode.Parse(content)), result);
            results.Add(result["structuredContent"]!);
        }
    }
    return results;
}

// Expand one pixel of a pick map exactly as review.js does.
static JsonObject Lookup(string path, int x, int y)
{
    var data = JsonNode.Parse(File.ReadAllText(path))!;
    var index = y * (int)data["width"]! + x;
    var runs = data["pixels"]!.AsArray().Select(n => (int)n!).ToArray();
    var signature = -1;
    for (var i = 0; i < runs.Length; i += 2)
    {
        if (index < runs[i + 1])
        {
            signature = runs[i];
            break;
        }
        index -= runs[i + 1];
    }
    if (signature < 0)
        return new JsonObject { ["hit"] = null, ["layers"] = new JsonArray(), ["truncated"] = false };
    var entry = data["signatures"]![signature]!;
    var layers = new JsonArray();
    foreach (var layer in entry["layers"]!.AsArray())
    {
        var item = data["objects"]![(int)layer![0]!]!.DeepClone().AsObject();
        item["decision"] = layer[1]!.DeepClone();
        layers.Add(item);
    }
    var hit = layers.FirstOrDefault(l => (string?)l!["decision"] is "visible" or "blended");
    return new JsonObject { ["hit"] = hit?.DeepClone(), ["layers"] = layers, ["truncated"] = entry["truncated"]!.DeepClone() };
}

// The matching pixel closest to the centroid of all matching pixels.
static (int X, int Y) Find(string path, Func<JsonNode, bool> match)
{
    var data = JsonNode.Parse(File.ReadAllText(path))!;
    var width = (int)data["width"]!;
    var good = new HashSet<int>();
    var signatures = data["signatures"]!.AsArray();
    for (var i = 0; i < signatures.Count; i++)
    {
        var front = signatures[i]!["layers"]!.AsArray().FirstOrDefault(l => (string?)l![1] is "visible" or "blended");
        if (front is not null && match(data["objects"]![(int)front[0]!]!))
            good.Add(i);
    }
    var hits = new List<int>();
    var runs = data["pixels"]!.AsArray().Select(n => (int)n!).ToArray();
    var index = 0;
    for (var i = 0; i < runs.Length; i += 2)
    {
        if (good.Contains(runs[i]))
            hits.AddRange(Enumerable.Range(index, runs[i + 1]));
        index += runs[i + 1];
    }
    Check.That(hits.Count > 0, "No pixel matched.");
    double cx = hits.Average(p => (double)(p % width)), cy = hits.Average(p => (double)(p / width));
    var best = hits.MinBy(p => Math.Pow(p % width - cx, 2) + Math.Pow(p / width - cy, 2));
    return (best % width, best / width);
}

static JsonObject Picked(JsonNode result) => new()
{
    ["hit"] = result["hit"]?.DeepClone(), ["layers"] = result["layers"]!.DeepClone(), ["truncated"] = result["truncated"]!.DeepClone(),
};

static void Same(JsonNode? expected, JsonNode? actual, object? detail = null) =>
    Check.That(JsonNode.DeepEquals(expected, actual), detail ?? $"{actual?.ToJsonString()} != {expected?.ToJsonString()}");

async Task Exercise(string work)
{
    var game = ProjectCopy(work);
    JsonNode Json(params object[] options) => JsonNode.Parse(Cli(game, work, (string)options[0], options[1..]))!;
    string Refused(params object[] options) => Cli(game, work, (string)options[0], options[1..], code: 2);
    List<JsonNode> Agent(params (string, JsonObject)[] calls) => Mcp(game, work, calls);

    // Camera bookmarks live in the project and replace tick, view and size.
    var saved = Json("bookmark", "entrance", "--tick", 0, "--width", Width, "--height", Height);
    Same(JsonNode.Parse($$"""{"name": "entrance", "tick": 0, "view": "3d", "yaw": 0, "width": {{Width}}, "height": {{Height}}}"""), saved["saved"]);
    Cli(game, work, "bookmark", ["open-door", "--tick", 219]);
    var stored = JsonNode.Parse(File.ReadAllText(Path.Combine(game, "cameras.json")))!;
    Check.That((string?)stored["format"] == "mantis.cameras/1"
        && stored["bookmarks"]!.AsArray().Select(b => (string)b!["name"]!).SequenceEqual(["entrance", "open-door"]), stored);
    Check.That(Refused("pick", "--bookmark", "missing", "--x", 1, "--y", 1).Contains("Unknown camera bookmark"));
    Check.That(Refused("pick", "--bookmark", "entrance", "--tick", 3).Contains("--bookmark already supplies --tick"));

    // Before: record, map and pick through MCP, then repeat the picks through the CLI.
    var run = Agent(("run", new() { ["verify"] = true, ["expectComplete"] = true }))[0];
    var before = (string)run["runId"]!;
    var trace = Path.Combine(game, "artifacts", "agent", "runs", before + ".json");
    var mapped = Agent(("pick", new() { ["runId"] = before, ["bookmark"] = "entrance", ["map"] = true, ["noBuild"] = true }))[0];
    Check.That((int)mapped["tick"]! == 0 && (int)mapped["width"]! == Width && (int)mapped["height"]! == Height && (string?)mapped["runId"] == before, mapped);
    var beforeMap = Path.Combine(game, "artifacts", "agent", "picks", (string)mapped["pickId"]! + ".json");
    var door = Find(beforeMap, o => (string?)o["objectId"] == "door" && (string?)o["source"]?["part"] == "Timber");
    // Props carry no glTF source, so the glazed archivolt is the draw with its exact finish.
    var arch = Find(beforeMap, o => (double?)o["material"]?["metallic"] == 0.24 && (double?)o["material"]?["roughness"] == 0.392);
    JsonObject PickAt((int X, int Y) p) => new() { ["runId"] = before, ["bookmark"] = "entrance", ["x"] = p.X, ["y"] = p.Y, ["noBuild"] = true };
    var picks = Agent(("pick", PickAt(door)), ("pick", PickAt(arch)));
    JsonNode doorMcp = picks[0], archMcp = picks[1];
    foreach (var ((x, y), viaMcp) in new[] { (door, doorMcp), (arch, archMcp) })
    {
        var viaCli = Json("pick", "--from", trace, "--bookmark", "entrance", "--x", x, "--y", y, "--no-build");
        Same(viaMcp, viaCli);
        Same(Lookup(beforeMap, x, y), Picked(viaCli));
    }
    var hit = doorMcp["hit"]!;
    Check.That((string?)hit["objectId"] == "door" && (string?)hit["decision"] == "visible" && (string?)hit["stage"] == "world", hit);
    Same(JsonNode.Parse("""{"asset": "courtyard", "file": "Assets/courtyard.glb", "part": "Timber", "material": "Peacock blue oak"}"""), hit["source"]);
    Check.That((string?)hit["material"]!["kind"] == "mapped" && (string?)hit["material"]!["name"] == "Peacock blue oak", hit);
    Check.That((double)doorMcp["point"]!["depth"]! > 0 && doorMcp["point"]!["position"]!.AsArray().Count == 3, doorMcp);
    var archId = (string)archMcp["hit"]!["objectId"]!;
    Check.Equal(0.392, (double)archMcp["hit"]!["material"]!["roughness"]!);

    // After: roughen the archivolt only. Gameplay is unchanged, so the same tick and camera apply.
    var source = Path.Combine(game, "Game.cs");
    File.WriteAllText(source, File.ReadAllText(source).Replace(BeforeGlaze, AfterGlaze));
    var afterCalls = Agent(("run", new() { ["verify"] = true, ["expectComplete"] = true }), ("pick", new() { ["bookmark"] = "entrance", ["map"] = true, ["noBuild"] = true }));
    run = afterCalls[0];
    mapped = afterCalls[1];
    var after = (string)run["runId"]!;
    // Without runId the map follows the default replay with seed 0, which matches the recorded run.
    Check.That(mapped["runId"] is null && (string?)mapped["build"] != (string?)doorMcp["build"] && (string?)mapped["build"] == (string?)run["build"], mapped);
    var afterMap = Path.Combine(game, "artifacts", "agent", "picks", (string)mapped["pickId"]! + ".json");
    var afterTrace = Path.Combine(game, "artifacts", "agent", "runs", after + ".json");
    var afterArch = Json("pick", "--from", afterTrace, "--bookmark", "entrance", "--x", arch.X, "--y", arch.Y, "--no-build");
    Same(Lookup(afterMap, arch.X, arch.Y), Picked(afterArch));
    Check.That((string?)afterArch["hit"]!["objectId"] == archId && (double)afterArch["hit"]!["material"]!["roughness"]! == 0.82, afterArch);
    var afterDoor = Json("pick", "--from", afterTrace, "--bookmark", "entrance", "--x", door.X, "--y", door.Y, "--no-build");
    Same(Picked(doorMcp), Picked(afterDoor), "The door should not change.");
    var compare = Agent(("compare", new() { ["before"] = before, ["after"] = after }))[0];
    Check.That((bool)compare["equal"]!, compare);

    string beforeStem = Path.GetFileNameWithoutExtension(beforeMap), afterStem = Path.GetFileNameWithoutExtension(afterMap);
    var reviews = Agent(
        ("review", new() { ["before"] = before, ["after"] = after, ["beforePickId"] = beforeStem, ["afterPickId"] = afterStem }),
        ("review", new() { ["before"] = before, ["after"] = after, ["tick"] = 5, ["beforePickId"] = beforeStem }));
    JsonNode review = reviews[0], wrong = reviews[1];
    Check.That(wrong is JsonValue w && ((string)w!).Contains("Pick maps must match"), wrong);
    Check.That((int)review["tick"]! == 0, review);
    var folder = (string)review["directory"]!;
    var pickFiles = Directory.GetFiles(folder, "*.pick.js").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList();
    Check.That(pickFiles.Count == 2, string.Join(',', pickFiles));
    var pinned = (string)review["pinned"]!;
    var page = File.ReadAllText(Path.Combine(folder, pinned.Split('?')[0]));
    Check.That(page.Contains("entrance") && page.Contains("open-door"));
    // The CLI writes the same review and rejects a map from the other build.
    var cliFolder = Path.Combine(work, "cli-review");
    var cliReview = JsonNode.Parse(Cli(game, work, "review", [trace, afterTrace, "--out", cliFolder, "--before-pick", beforeMap, "--after-pick", afterMap]))!;
    Check.That(Directory.GetFiles(cliFolder, "*.pick.js").Select(Path.GetFileName).Order(StringComparer.Ordinal).SequenceEqual(pickFiles));
    Check.That(File.ReadAllText(Path.Combine(cliFolder, ((string)cliReview["pinned"]!).Split('?')[0])).Contains("open-door"));
    Check.That(Cli(game, work, "review", [trace, afterTrace, "--out", Path.Combine(work, "bad-review"), "--before-pick", afterMap], code: 2)
        .Contains("does not match the trace"));
    await Browse(folder, pinned, door, arch, archId, doorMcp, archMcp, afterArch);
    if (output is not null)
        CopyTree(folder, Path.Combine(output, "review"));
    Console.WriteLine($"Picked the door at ({door.X}, {door.Y}) and the archivolt at ({arch.X}, {arch.Y}). CLI, MCP and browser layers matched. "
        + "The review marked the archivolt roughness change.");
}

async Task Browse(string folder, string pinned, (int X, int Y) door, (int X, int Y) arch, string archId, JsonNode doorBefore, JsonNode archBefore, JsonNode archAfter)
{
    var parts = pinned.Split('?');
    var url = new Uri(Path.Combine(folder, parts[0])).AbsoluteUri + "?" + parts[1];
    using var playwright = await Playwright.CreateAsync();
    var path = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
    await using var browser = await playwright.Chromium.LaunchAsync(new() { ExecutablePath = string.IsNullOrEmpty(path) ? null : path });
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1180, Height = 1400 } });
    page.SetDefaultTimeout(60000);
    var errors = new List<string>();
    page.PageError += (_, e) => errors.Add(e);
    await page.GotoAsync(url);
    await Expect(page.Locator("#pick-hint")).ToContainTextAsync("Click a view");
    async Task<JsonNode> Inspect(int run, int x, int y) =>
        JsonNode.Parse(await page.EvaluateAsync<string>("([r, x, y]) => JSON.stringify(mantisInspect(r, x, y))", new[] { run, x, y }))!;
    foreach (var (run, (x, y), expected) in new[] { (0, door, doorBefore), (0, arch, archBefore), (1, arch, archAfter) })
        Same(Picked(expected), await Inspect(run, x, y));

    // Click the archivolt in the before view. A map pixel can be smaller than a CSS pixel, so
    // read the chosen pixel back, then select the exact one through the page.
    var canvas = page.Locator(".pick[data-run=\"0\"] canvas");
    await canvas.ScrollIntoViewIfNeededAsync();
    var box = (await canvas.BoundingBoxAsync())!;
    await canvas.ClickAsync(new() { Position = new() { X = (float)((arch.X + .5) / Width * box.Width), Y = (float)((arch.Y + .5) / Height * box.Height) } });
    var label = (await page.Locator(".pick[data-run=\"1\"] .result h3 small").TextContentAsync())!;
    var pixel = label.Split("pixel ")[1].Split(", ").Select(int.Parse).ToArray();
    Check.That(Math.Abs(pixel[0] - arch.X) <= 1 && Math.Abs(pixel[1] - arch.Y) <= 1, (label, arch));
    foreach (var run in new[] { 0, 1 })
    {
        var shown = (string)(await Inspect(run, pixel[0], pixel[1]))["hit"]!["objectId"]!;
        await Expect(page.Locator($".pick[data-run=\"{run}\"] .result h3")).ToContainTextAsync(shown);
    }
    await page.EvaluateAsync("([x, y]) => mantisSelect(x, y)", new[] { arch.X, arch.Y });
    foreach (var run in new[] { 0, 1 })
    {
        var result = page.Locator($".pick[data-run=\"{run}\"] .result");
        await Expect(result.Locator("h3")).ToContainTextAsync(archId);
        await Expect(result.Locator("h3 small")).ToContainTextAsync($"pixel {arch.X}, {arch.Y}");
        await Expect(result.Locator("dd.changed")).ToHaveTextAsync([run == 0 ? "0.24 / 0.392" : "0.24 / 0.82"]);
    }
    Check.That((await page.Locator("#pin").GetAttributeAsync("href"))!.Contains($"pick={arch.X}%2C{arch.Y}"));
    if (output is not null)
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "archivolt.png"), FullPage = true });

    await page.EvaluateAsync("([x, y]) => mantisSelect(x, y)", new[] { door.X, door.Y });
    foreach (var run in new[] { 0, 1 })
    {
        var result = page.Locator($".pick[data-run=\"{run}\"] .result");
        await Expect(result.Locator("h3")).ToContainTextAsync("door");
        await Expect(result.Locator(".decision")).ToHaveTextAsync("visible");
        await Expect(result).ToContainTextAsync("Assets/courtyard.glb · Timber");
        await Expect(result.Locator("dd.changed")).ToHaveCountAsync(0);
    }
    if (output is not null)
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "door.png"), FullPage = true });

    // A bookmark moves the timeline. Pick maps only cover their own tick.
    await page.Locator("#cameras button", new() { HasText = "open-door" }).ClickAsync();
    await Expect(page.Locator("#tick")).ToHaveValueAsync("219");
    await Expect(page.Locator("#pick-hint")).ToContainTextAsync("Pick maps cover tick 0");
    await Expect(page.Locator("#camera-command")).ToContainTextAsync("--tick 219 --view 3d");
    Check.That(errors.Count == 0, string.Join('\n', errors));
}
