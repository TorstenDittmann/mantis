// Check the per-device pipeline cache (SCALE-04) on the desktop and in the browser.
//
// The fixture turns on one rendering feature per step, so each step's first frame is the first use of that
// feature's programs. A cold run starts with an empty cache and compiles every pipeline when it is first drawn.
// A warm run on the same device compiles the recorded pipelines when the host opens and must then draw every
// step without compiling, with pixels identical to the cold run. Editing a surface shader must recompile only
// that shader's pipelines and draw the edit, and its stale entries must be pruned. A changed driver stamp must
// discard the whole cache. Prints the first-use time of each feature, cold and warm.
// Usage: dotnet run tests/pipeline-cache-smoke.cs -- [--out NEW_DIRECTORY]
// CI lighting: Time each effect's first frame with a cold and a warm pipeline cache, and invalidate it by shader edits and driver changes, on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

const int Width = 360, Height = 240;
string[] effects =
[
    "lit", "cascades", "localLights", "occlusion", "reflections", "temporal", "bloom", "grading",
    "depthOfField", "motionBlur", "atmosphere", "weather", "surface"
];
// The verdigris color in the prepared Verdigris surface. The edit turns it red.
const string Verdigris = "0.07f, 0.25f, 0.19f", Edited = "0.6f, 0.08f, 0.05f";

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "pipeline-cache-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-pipeline-cache-");
    var root = scratch.Path;
    var surface = File.ReadAllText(Directory.GetFiles(Path.Combine(Repo.Root, "samples", "Verdigris", "Assets", "Prepared"), "*.surface").Single());
    Check.That(surface.Split(Verdigris).Length == 3, "the Verdigris wgsl and mappedWgsl each hold the color once");
    var original = Fixture(surface);
    var edited = Fixture(surface.Replace(Verdigris, Edited));

    await Desktop(root, original, edited, output);
    await Web(root, original, edited, output);
});

JsonObject Fixture(string surface) => new()
{
    ["Surface"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(surface)),
    ["Effects"] = new JsonArray([.. effects.Select(e => JsonValue.Create(e))]),
};

// One run of the native fixture: the opened line, one line per step and the totals.
(JsonNode Opened, JsonNode[] Steps, JsonNode Totals, Rgb[] Frames) Native(string folder, JsonObject fixture, string cache, string label,
    string? output, int keep = 4, params string[] options)
{
    var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(folder, TimeSpan.FromSeconds(600), fixture.ToJsonString(),
        [$"{Width}", $"{Height}", cache, $"{keep}", .. options]));
    Check.Equal(effects.Length + 2, lines.Length);
    var frames = new Rgb[effects.Length];
    for (int i = 0; i < effects.Length; i++)
    {
        frames[i] = Rgb.Load(Path.Combine(folder, $"{i}.png"));
        if (output is not null) File.Copy(Path.Combine(folder, $"{i}.png"), Path.Combine(output, $"desktop-{label}-{effects[i]}.png"));
    }
    Check.That((string?)lines[^1]["Error"] is null, lines[^1].ToJsonString());
    return (lines[0], lines[1..^1], lines[^1], frames);
}

async Task Desktop(string root, JsonObject original, JsonObject edited, string? output)
{
    var folder = Path.Combine(root, "native");
    RenderProbe.Build(folder, "pipeline-cache", web: false);
    var cache = Path.Combine(root, "desktop-cache");

    var cold = Native(folder, original, cache, "cold", output);
    Check.That((bool)cold.Opened["Cache"]! && (int)cold.Opened["Warmed"]! == 0 && cold.Opened["Invalidated"] is null, cold.Opened.ToJsonString());
    int compiled = (int)cold.Totals["Compiled"]!, entries = (int)cold.Totals["Entries"]!;
    Check.That(compiled > 20 && (int)cold.Totals["Hits"]! == 0, cold.Totals.ToJsonString());
    // Auto-exposure and depth of field together use two effects layouts. Compute metering
    // binds 32-bit means in the depth slot, so both layouts can already be built at grading.
    var focus = cold.Steps.Single(s => (string)s["Effect"]! == "depthOfField");
    var grade = cold.Steps.Single(s => (string)s["Effect"]! == "grading");
    Check.That(focus["Active"]!.AsArray().Any(a => (string)a! == "depthOfField"), focus.ToJsonString());
    Check.Equal(2, grade["Built"]!.AsArray().Concat(focus["Built"]!.AsArray())
        .Count(p => ((string)p!).StartsWith("effects (", StringComparison.Ordinal)));
    foreach (var step in cold.Steps.Where(s => (string)s["Effect"]! is not ("motionBlur" or "depthOfField")))
        Check.That((int)step["Compiled"]! > 0, step.ToJsonString());
    var directory = (string)cold.Opened["Directory"]!;
    var index = Path.Combine(directory, "index.json");

    var warm = Native(folder, original, cache, "warm", output);
    Check.That((int)warm.Opened["Warmed"]! == entries && (int)warm.Opened["Loaded"]! == entries
        && (int)warm.Opened["Pruned"]! == 0 && warm.Opened["Invalidated"] is null, warm.Opened.ToJsonString());
    Check.That((int)warm.Totals["Compiled"]! == 0 && (int)warm.Totals["Hits"]! == compiled
        && (int)warm.Totals["ModulesCompiled"]! == 0, warm.Totals.ToJsonString());
    for (int i = 0; i < effects.Length; i++)
        Check.That(warm.Frames[i].SameAs(cold.Frames[i]), (effects[i], warm.Frames[i].MaxChannelDifference(cold.Frames[i])));
    Report("desktop", cold.Opened, cold.Steps, warm.Opened, warm.Steps);
    double coldMs = cold.Steps.Sum(s => (double)s["Ms"]!), warmMs = warm.Steps.Sum(s => (double)s["Ms"]!);
    Check.That(warmMs < coldMs / 2, (coldMs, warmMs));

    // An edited surface shader misses the cache for its own programs only, and draws the edit.
    int stale = ShadersHolding(directory, Verdigris);
    Check.That(stale > 0, "the cache stores the surface's shader text");
    var changed = Native(folder, edited, cache, "edited", output, keep: 1);
    Check.That((int)changed.Opened["Warmed"]! == entries && changed.Opened["Invalidated"] is null, changed.Opened.ToJsonString());
    int surfaceCompiled = (int)cold.Steps[^1]["Compiled"]!;
    for (int i = 0; i < effects.Length; i++)
    {
        int expected = effects[i] == "surface" ? surfaceCompiled : 0;
        Check.Equal(expected, (int)changed.Steps[i]["Compiled"]!);
        bool same = changed.Frames[i].SameAs(warm.Frames[i]);
        Check.That(effects[i] == "surface" ? !same : same, (effects[i], changed.Frames[i].CountPixelsDifferingBy(warm.Frames[i], 8)));
    }
    Console.WriteLine($"desktop: the edited surface recompiled its {surfaceCompiled} pipelines, " +
        $"{changed.Frames[^1].CountPixelsDifferingBy(warm.Frames[^1], 8)} pixels changed; every other pipeline came from the cache");

    // Entries no session asked for are pruned once they outlive the kept sessions, with their shader text.
    var pruned = Native(folder, edited, cache, "pruned", output, keep: 1);
    Check.That((int)pruned.Opened["Pruned"]! == surfaceCompiled && (int)pruned.Totals["Compiled"]! == 0, pruned.Opened.ToJsonString());
    Check.Equal(0, ShadersHolding(directory, Verdigris));
    Check.That(ShadersHolding(directory, Edited) > 0, "the edited text stays");
    Console.WriteLine($"desktop: {surfaceCompiled} stale entries and {stale} shader files pruned after one unused session");

    // A driver update invalidates everything the old driver compiled.
    var json = JsonNode.Parse(File.ReadAllText(index))!;
    string driver = (string)json["driver"]!;
    json["driver"] = driver.Replace("wgpu-native", "wgpu-native 0.0.0 was");
    File.WriteAllText(index, json.ToJsonString());
    var updated = Native(folder, edited, cache, "driver", output);
    Check.That((string?)updated.Opened["Invalidated"] == "driver" && (int)updated.Opened["Warmed"]! == 0
        && (int)updated.Opened["Loaded"]! == 0, updated.Opened.ToJsonString());
    Check.Equal(compiled, (int)updated.Totals["Compiled"]!);
    Check.Equal(driver, (string)JsonNode.Parse(File.ReadAllText(index))!["driver"]!);
    for (int i = 0; i < effects.Length; i++) Check.That(updated.Frames[i].SameAs(changed.Frames[i]), effects[i]);
    Console.WriteLine($"desktop: a changed driver stamp discarded the cache and all {compiled} pipelines compiled again");

    // Prepare builds what every step needs before the first one draws, and records it for the next run too.
    var preparedCache = Path.Combine(root, "prepared-cache");
    var prepared = Native(folder, original, preparedCache, "prepared", output, options: "prepare");
    foreach (var step in prepared.Steps) Check.That((int)step["Compiled"]! == 0, step.ToJsonString());
    for (int i = 0; i < effects.Length; i++)
        Check.That(prepared.Frames[i].MaxChannelDifference(cold.Frames[i]) <= 1, (effects[i], prepared.Frames[i].MaxChannelDifference(cold.Frames[i])));
    var reopened = Native(folder, original, preparedCache, "reopened", output, options: "prepare");
    Check.That((int)reopened.Opened["Warmed"]! > 20 && (int)reopened.Totals["Compiled"]! == 0
        && (int)reopened.Totals["ModulesCompiled"]! == 0, reopened.Totals.ToJsonString());
    Console.WriteLine($"desktop: with every step prepared, none of the {effects.Length} compiled a pipeline when it first drew");

    // Compact geometry compiles a rewritten vertex shader, and a prepared one never compiles the original. The recipe
    // names the original text, so that has to be stored all the same.
    var compactCache = Path.Combine(root, "compact-cache");
    var packed = Native(folder, original, compactCache, "compact", output, options: ["compact", "prepare"]);
    var repacked = Native(folder, original, compactCache, "compact-warm", output, options: ["compact", "prepare"]);
    Check.That((int)repacked.Opened["Pruned"]! == 0 && (int)repacked.Opened["Warmed"]! == (int)packed.Totals["Entries"]!, repacked.Opened.ToJsonString());
    Check.That((int)repacked.Opened["Warmed"]! > 20 && (int)repacked.Totals["Compiled"]! == 0
        && (int)repacked.Totals["ModulesCompiled"]! == 0, repacked.Totals.ToJsonString());
    for (int i = 0; i < effects.Length; i++) Check.That(repacked.Frames[i].SameAs(packed.Frames[i]), effects[i]);
    Console.WriteLine($"desktop: with compact geometry all {(int)repacked.Opened["Warmed"]!} pipelines came from the cache");

    // Offscreen hosts leave caching off unless asked.
    var off = Native(folder, original, "off", "off", null);
    Check.That(!(bool)off.Opened["Cache"]! && (int)off.Totals["Compiled"]! == compiled, off.Totals.ToJsonString());
    await Task.CompletedTask;
}

static int ShadersHolding(string directory, string text) =>
    Directory.GetFiles(Path.Combine(directory, "shaders"), "*.wgsl").Count(f => File.ReadAllText(f).Contains(text));

void Report(string host, JsonNode coldOpened, JsonNode[] coldSteps, JsonNode warmOpened, JsonNode[] warmSteps)
{
    string Ms(JsonNode n, string name) => $"{(double)n[name]!,8:0.0}";
    Console.WriteLine($"{host}: first use of each feature in ms, cold and warm (pipelines compiled at use)");
    for (int i = 0; i < effects.Length; i++)
        Console.WriteLine($"  {effects[i],-13}{Ms(coldSteps[i], "Ms")} ({(int)coldSteps[i]["Compiled"]!,2}) {Ms(warmSteps[i], "Ms")} ({(int)warmSteps[i]["Compiled"]!,2})");
    Console.WriteLine($"  {"total",-13}{coldSteps.Sum(s => (double)s["Ms"]!),8:0.0}      {warmSteps.Sum(s => (double)s["Ms"]!),8:0.0}");
    Console.WriteLine($"  opening the host: cold {Ms(coldOpened, "OpenMs")} ms, warm {Ms(warmOpened, "OpenMs")} ms " +
        $"including {(int)warmOpened["Warmed"]!} pipelines compiled ahead in {Ms(warmOpened, "WarmMs")} ms");
}

// Browser runs share one user data folder, so IndexedDB and the browser's own caches survive a restart.
async Task Web(string root, JsonObject original, JsonObject edited, string? output)
{
    var folder = Path.Combine(root, "browser");
    RenderProbe.Build(folder, "pipeline-cache", web: true);
    var site = Path.Combine(folder, "dist", "wwwroot");
    File.Copy(Path.Combine(Repo.Root, "src", "Mantis.Web", "wwwroot", "webgpu.js"), Path.Combine(site, "webgpu.js"), true);
    foreach (var script in new[] { "gpu.js", "layout.js" })
        File.Copy(Path.Combine(Repo.Root, "src", "Mantis.Gpu", "Browser", script), Path.Combine(site, script), true);
    File.Copy(Path.Combine(Repo.Tests, "pipeline-cache-probe.mjs"), Path.Combine(site, "probe.mjs"), true);
    File.WriteAllText(Path.Combine(site, "index.html"), "<!doctype html><canvas></canvas>");
    // Another game on the same site.
    File.WriteAllText(Path.Combine(site, "other.html"), "<!doctype html><meta name=\"mantis-game\" content=\"Other\"><canvas></canvas>");
    await using var server = await StaticSite.Start(site);
    using var playwright = await Playwright.CreateAsync();
    var profile = Path.Combine(root, "profile");
    var path = Environment.GetEnvironmentVariable("CHROMIUM_PATH");

    async Task<JsonNode> Load(IBrowserContext context, string label, object request, string address = "")
    {
        var page = await context.NewPageAsync();
        var errors = Browser.Errors(page);
        await page.GotoAsync(server.Url.TrimEnd('/') + "/" + address);
        var json = await page.EvaluateAsync<string>(
            "async args => JSON.stringify(await (await import('./probe.mjs')).run(JSON.parse(args)))",
            System.Text.Json.JsonSerializer.Serialize(request));
        await page.CloseAsync();
        Check.That(errors.Count == 0, string.Join("\n", errors));
        var result = JsonNode.Parse(json)!;
        if (output is not null)
            foreach (var step in result["steps"]!.AsArray())
                File.WriteAllBytes(Path.Combine(output, $"browser-{label}-{step!["effect"]}.png"), Convert.FromBase64String((string)step["png"]!));
        return result;
    }
    async Task<IBrowserContext> Launch() => await playwright.Chromium.LaunchPersistentContextAsync(profile, new()
    {
        ExecutablePath = string.IsNullOrEmpty(path) ? null : path,
        Args = RenderProbe.SoftwareWebGpu,
    });
    object Request(JsonObject fixture, bool cache = true, bool clear = false, int keep = 4, bool background = false, bool replay = false, bool prepare = false) =>
        new { width = Width, height = Height, fixture = fixture.DeepClone(), cache, clear, keep, background, replay, prepare };
    static Rgb Frame(JsonNode step) => Rgb.FromPng(Convert.FromBase64String((string)step["png"]!));
    static Rgb Replayed(JsonNode step) => Rgb.FromPng(Convert.FromBase64String((string)step["replayed"]!));
    static JsonNode[] Steps(JsonNode result) => [.. result["steps"]!.AsArray().Select(s => s!)];

    // A cold start: an empty cache in a fresh browser profile.
    JsonNode cold;
    await using (var context = await Launch())
        cold = await Load(context, "cold", Request(original, clear: true));
    Check.That((bool)cold["opened"]!["enabled"]! && (int)cold["opened"]!["warmed"]! == 0, cold["opened"]!.ToJsonString());
    int compiled = (int)cold["totals"]!["compiled"]!, entries = (int)cold["totals"]!["entries"]!;
    Check.That(compiled > 20 && (int)cold["totals"]!["hits"]! == 0, cold["totals"]!.ToJsonString());
    // The C# host reads the same counters from the page.
    Check.Equal(compiled, (int)cold["host"]!["Compiled"]!);

    JsonNode blocking;
    // A page that compiles in the background holds back the first frame of a new effect until its pipelines are
    // ready, and nothing it compiles blocks. A held frame restarts the temporal and reflection histories like a
    // camera cut, so the frames compared start both pages from a fresh history.
    await using (var context = await Launch())
    {
        blocking = await Load(context, "blocking", Request(original, cache: false, replay: true));
        var background = await Load(context, "background", Request(original, cache: false, background: true, replay: true));
        var steps = Steps(background);
        var expected = Steps(blocking);
        for (int i = 0; i < effects.Length; i++)
        {
            Check.That((int)steps[i]["held"]! > 0 == (int)expected[i]["compiled"]! > 0, (effects[i], steps[i]["held"]!.ToJsonString()));
            int difference = Replayed(steps[i]).MaxChannelDifference(Replayed(expected[i]));
            Check.That(difference <= 1, (effects[i], difference));
        }
        foreach (bool behind in new[] { true, false })
        {
            var prepared = await Load(context, behind ? "prepared" : "prepared-blocking",
                Request(original, cache: false, background: behind, replay: true, prepare: true));
            var left = prepared["left"]!.AsArray().Select(n => (int)n!).ToArray();
            Check.That(left[0] > 20 && left[^1] == 0 && left.Zip(left.Skip(1)).All(p => p.First >= p.Second), string.Join(" ", left));
            var ready = Steps(prepared);
            for (int i = 0; i < effects.Length; i++)
            {
                Check.That((int)ready[i]["held"]! == 0 && (int)ready[i]["compiled"]! == 0, (effects[i], ready[i]["held"]!.ToJsonString(), ready[i]["compiled"]!.ToJsonString()));
                int difference = Replayed(ready[i]).MaxChannelDifference(Replayed(expected[i]));
                Check.That(difference <= 1, (effects[i], difference));
            }
            Console.WriteLine($"browser: {left[0]} pipelines prepared {(behind ? "in the background" : "while blocking")}, and no step held a frame or compiled");
        }
        Check.Equal(0, (int)background["blocking"]!);
        int requested = (int)background["totals"]!["compiled"]!;
        Check.Equal((int)blocking["totals"]!["compiled"]!, requested);
        Console.WriteLine($"browser: compiling in the background blocked for none of {requested} pipelines, {(int)blocking["blocking"]!} without, and drew the same frames");
    }

    // Restart the browser on the same profile: every pipeline is compiled before .NET draws.
    await using (var context = await Launch())
    {
        var warm = await Load(context, "warm", Request(original));
        var opened = warm["opened"]!;
        Check.That((int)opened["warmed"]! == entries && (int)opened["loaded"]! == entries && opened["invalidated"] is null, opened.ToJsonString());
        Check.That((int)warm["totals"]!["compiled"]! == 0 && (int)warm["totals"]!["hits"]! == compiled, warm["totals"]!.ToJsonString());
        var (coldSteps, warmSteps) = (Steps(cold), Steps(warm));
        for (int i = 0; i < effects.Length; i++)
            Check.That(Frame(warmSteps[i]).MaxChannelDifference(Frame(coldSteps[i])) <= 1, effects[i]);
        // The blocking pass already measured first use without the page cache. Keep the isolated
        // measurement and its PNGs for explicit reports, without another full pass in CI.
        var browserOnly = output is null ? blocking : await Load(context, "browser-only", Request(original, cache: false));
        Check.That((int)browserOnly["totals"]!["compiled"]! == compiled, browserOnly["totals"]!.ToJsonString());
        WebReport(coldSteps, warmSteps, Steps(browserOnly), cold["opened"]!, opened);

        // A page that compiles in the background goes on at once. What it asks for joins the compile that already runs,
        // so nothing compiles twice or blocks.
        var joined = await Load(context, "joined", Request(original, background: true));
        Check.That((int)joined["opened"]!["loaded"]! == entries && (int)joined["opened"]!["pending"]! > 0, joined["opened"]!.ToJsonString());
        Check.That((int)joined["totals"]!["compiled"]! == 0 && (int)joined["totals"]!["hits"]! == compiled && (int)joined["blocking"]! == 0,
            joined["totals"]!.ToJsonString());
        Check.Equal(0, (int)joined["totals"]!["pending"]!);
        Console.WriteLine($"browser: {(int)joined["opened"]!["pending"]!} of {entries} recorded pipelines still compiled when the page went on, and none compiled twice");

        // Each game of a site keeps a record of its own. Another one compiles nothing of this one, and leaves it alone:
        // the next load finds everything but its edited surface.
        var small = original.DeepClone().AsObject();
        small["Effects"] = new JsonArray(effects[0]);
        var other = await Load(context, "other", Request(small), "other.html");
        Check.That((int)other["opened"]!["loaded"]! == 0 && (int)other["totals"]!["compiled"]! is > 0 and < 10, other["totals"]!.ToJsonString());
        Console.WriteLine("browser: another game on the site started with an empty record");

        // An edited surface misses for its own pipelines only.
        var changed = await Load(context, "edited", Request(edited, keep: 1));
        var changedSteps = Steps(changed);
        int surfaceCompiled = (int)coldSteps[^1]["compiled"]!;
        for (int i = 0; i < effects.Length; i++)
        {
            Check.Equal(effects[i] == "surface" ? surfaceCompiled : 0, (int)changedSteps[i]["compiled"]!);
            int differing = Frame(changedSteps[i]).CountPixelsDifferingBy(Frame(warmSteps[i]), 8);
            Check.That(effects[i] == "surface" ? differing > 0 : differing == 0, (effects[i], differing));
        }
        var pruned = await Load(context, "pruned", Request(edited, keep: 1));
        Check.That((int)pruned["opened"]!["pruned"]! == surfaceCompiled && (int)pruned["totals"]!["compiled"]! == 0, pruned["opened"]!.ToJsonString());
        Console.WriteLine($"browser: the edited surface recompiled its {surfaceCompiled} pipelines; its stale entries were pruned one load later");

        // A different browser build or adapter driver discards the stored pipelines.
        var page = await context.NewPageAsync();
        await page.GotoAsync(server.Url);
        // Every shader of a game lies in the database once, and none that no recipe uses.
        var shaders = await page.EvaluateAsync<int[]>("""
            async () => {
                const done = request => new Promise((resolve, reject) => {
                    request.onsuccess = () => resolve(request.result);
                    request.onerror = () => reject(request.error);
                });
                const store = await done(indexedDB.open('mantis-pipelines'));
                const read = store.transaction(['adapters', 'shaders']);
                const [records, names, keys] = await Promise.all([done(read.objectStore('adapters').getAll()), done(read.objectStore('adapters').getAllKeys()), done(read.objectStore('shaders').getAllKeys())]);
                store.close();
                const used = new Set(records.flatMap((r, i) => r.entries.flatMap(([key]) => [JSON.parse(key).vertex.module, JSON.parse(key).fragment?.module])
                    .filter(h => h).map(h => names[i] + h)));
                return [used.size, keys.length, keys.filter(([game, h]) => !used.has(game + h)).length];
            }
            """);
        Check.That(shaders[0] > 20 && shaders[1] == shaders[0] && shaders[2] == 0, string.Join(" ", shaders));
        await page.EvaluateAsync("""
            () => new Promise((resolve, reject) => {
                const open = indexedDB.open('mantis-pipelines');
                open.onsuccess = () => {
                    // Keep the page alive until the new driver stamp is committed. Exhausting
                    // the cursor alone still lets a closing tab abort the write.
                    const transaction = open.result.transaction('adapters', 'readwrite');
                    transaction.oncomplete = () => { open.result.close(); resolve(); };
                    transaction.onabort = () => reject(transaction.error);
                    const all = transaction.objectStore('adapters').openCursor();
                    all.onsuccess = () => {
                        const cursor = all.result;
                        if (!cursor) return;
                        cursor.update({ ...cursor.value, driver: cursor.value.driver + ' (older driver)' });
                        cursor.continue();
                    };
                    all.onerror = () => reject(all.error);
                };
                open.onerror = () => reject(open.error);
            })
            """);
        await page.CloseAsync();
        var updated = await Load(context, "driver", Request(edited));
        Check.That((string?)updated["opened"]!["invalidated"] == "driver" && (int)updated["opened"]!["warmed"]! == 0, updated["opened"]!.ToJsonString());
        Check.Equal(compiled, (int)updated["totals"]!["compiled"]!);
        Console.WriteLine($"browser: a changed driver stamp discarded the cache and all {compiled} pipelines compiled again");

        // A visit that needs a few of the recorded pipelines draws without waiting for the others.
        var part = await Load(context, "part", Request(small, background: true));
        Check.That((int)part["opened"]!["loaded"]! == entries && (int)part["totals"]!["compiled"]! == 0 && (int)part["totals"]!["pending"]! > 0,
            part["totals"]!.ToJsonString());
        Console.WriteLine($"browser: a page that asked for {(int)part["totals"]!["hits"]!} pipelines drew while {(int)part["totals"]!["pending"]!} others had yet to compile");
    }
}

void WebReport(JsonNode[] cold, JsonNode[] warm, JsonNode[] browserOnly, JsonNode coldOpened, JsonNode warmOpened)
{
    string Ms(JsonNode n) => $"{(double)n["ms"]!,8:0.0}";
    Console.WriteLine("browser: first use of each feature in ms until the device finished: cold, warm, browser cache only (pipelines compiled at use)");
    for (int i = 0; i < effects.Length; i++)
        Console.WriteLine($"  {effects[i],-13}{Ms(cold[i])} ({(int)cold[i]["compiled"]!,2}) {Ms(warm[i])} ({(int)warm[i]["compiled"]!,2}) {Ms(browserOnly[i])} ({(int)browserOnly[i]["compiled"]!,2})");
    double Sum(JsonNode[] steps) => steps.Sum(s => (double)s["ms"]!);
    Console.WriteLine($"  {"total",-13}{Sum(cold),8:0.0}      {Sum(warm),8:0.0}      {Sum(browserOnly),8:0.0}");
    Console.WriteLine($"  opening the renderer: cold {(double)coldOpened["openMs"]!:0} ms, warm {(double)warmOpened["openMs"]!:0} ms " +
        $"including {(int)warmOpened["warmed"]!} pipelines compiled ahead in {(double)warmOpened["warmMs"]!:0} ms");
}
