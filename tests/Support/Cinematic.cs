using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Mantis.TestSupport;

/// <summary>A browser frame read at one replay tick, with the page's render profile.</summary>
public sealed record View(Rgb Image, JsonNode Profile);

/// <summary>Verify a cinematic project and compare a local or hosted export against its CPU replay.</summary>
public static class Cinematic
{
    public const int Width = 640, Height = 360;

    /// <summary>
    /// Parse <c>[folder | --url URL]</c>, replay the project on the CPU, then read the export in Chromium at each tick.
    /// The folder defaults to artifacts/&lt;title&gt;.
    /// </summary>
    public static async Task<(JsonNode Info, JsonArray Frames, View[] Views)> Exercise(
        string[] args, string title, int period, string[] stages, int[]? ticks = null)
    {
        string? folder = null, url = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--url" && i + 1 < args.Length && url is null && folder is null)
                url = args[++i];
            else if (!args[i].StartsWith('-') && url is null && folder is null)
                folder = Path.GetFullPath(args[i]);
            else
                throw new CheckFailed($"usage: [folder | --url URL], compare {title} CPU replay and render graph to a web export");
        }

        StaticSite? site = null;
        string root;
        if (url is not null)
        {
            Check.That(Uri.TryCreate(url, UriKind.Absolute, out var link) && link.Scheme is "http" or "https",
                "Expected an HTTP or HTTPS export URL.");
            root = link!.GetLeftPart(UriPartial.Path);
        }
        else
        {
            folder ??= Path.Combine(Repo.Root, "artifacts", title.ToLowerInvariant());
            Check.That(File.Exists(Path.Combine(folder, "index.html")), $"Expected a web export in {folder}");
            site = await StaticSite.Start(folder);
            root = site.Url;
        }
        try
        {
            var (info, frames) = CpuReference(title, period, stages);
            var views = await BrowserViews(root, title, frames, stages, ticks);
            return (info, frames, views);
        }
        finally
        {
            if (site is not null)
                await site.DisposeAsync();
        }
    }

    public static (JsonNode Info, JsonArray Frames) CpuReference(string title, int period, string[] stages)
    {
        JsonNode Invoke(string command, params string[] options) =>
            Cli.Json([command, "--project", $"samples/{title}", .. options]);

        var info = Invoke("check");
        Check.That((string?)info["scenario"] == title && (int?)info["replayTicks"] == period, info);
        var nodes = info["renderGraph"]!["3d"]!.AsArray();
        Check.That(JsonNode.DeepEquals(nodes, info["renderGraph"]!["2d"]), info["renderGraph"]);
        Check.That(nodes.Select(n => (string)n!["stage"]!).SequenceEqual(stages), nodes);
        var available = new HashSet<string> { "geometry", "atlas" };
        foreach (var node in nodes)
        {
            var writes = node!["writes"]!.AsArray().Select(w => (string)w!).ToArray();
            Check.That(node["reads"]!.AsArray().All(r => available.Contains((string)r!)) && writes.Length > 0, node);
            available.UnionWith(writes);
        }
        var replay = Invoke("run", "--no-build", "--trace", "--verify", "--expect-complete");
        Check.That((bool)replay["verified"]! && (bool)replay["completed"]! && (int)replay["tick"]! == period, replay);
        var frames = replay["frames"]!.AsArray();
        Check.Equal(period + 1, frames.Count);
        Check.That(JsonNode.DeepEquals(frames[0]!["state"], frames[^1]!["state"])
            && !JsonNode.DeepEquals(frames[0]!["state"], frames[period / 2]!["state"]), "the replay does not loop");
        return (info, frames);
    }

    public static async Task<View[]> BrowserViews(string url, string title, JsonArray frames, string[] stages, int[]? ticks)
    {
        var errors = new List<string>();
        var wasm = new List<string>();
        var (playwright, browser) = await Browser.Launch();
        using var _ = playwright;
        await using var __ = browser;
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(90000);
        var pageErrors = Browser.Errors(page);
        page.Response += (_, response) =>
        {
            if (response.Status >= 400)
                errors.Add($"{response.Status} {response.Url}");
            else if (response.Ok && new Uri(response.Url).AbsolutePath.EndsWith(".wasm", StringComparison.Ordinal))
            {
                wasm.Add(response.Url);
                var type = response.Headers.GetValueOrDefault("content-type", "").Split(';')[0].Trim().ToLowerInvariant();
                if (type != "application/wasm")
                    errors.Add($"Unexpected WASM MIME for {response.Url}");
            }
        };
        page.RequestFailed += (_, request) => errors.Add($"{request.Failure} {request.Url}");

        async Task<View?> Visit(int? tick)
        {
            // capture=1 keeps frames readable, as headless browsers cannot read a WebGPU canvas.
            await page.GotoAsync(url + "?quality=review&profile=1&capture=1" + (tick is null ? "" : $"&tick={tick}"));
            await page.WaitForSelectorAsync("body[data-ready], #notice.error");
            if (await page.Locator("#notice.error").CountAsync() > 0)
                throw new CheckFailed(await page.Locator("#notice").InnerTextAsync());
            await Assertions.Expect(page).ToHaveTitleAsync(title);
            Check.Equal(0, await page.Locator("header:visible, footer:visible, button:visible, .notice:visible").CountAsync());
            var box = await page.Locator("canvas").BoundingBoxAsync();
            Check.That(box is { X: 0, Y: 0, Width: Width, Height: Height }, box);
            var all = errors.Concat(pageErrors).ToList();
            Check.That(wasm.Count > 0 && all.Count == 0, string.Join("\n", all));
            if (tick is null)
            {
                var first = await page.EvaluateAsync<double[]>("[window.mantisProfile.frame, window.mantisProfile.tick]");
                await page.WaitForFunctionAsync(
                    "([frame, tick]) => window.mantisProfile.frame > frame && window.mantisProfile.tick !== tick", first);
            }
            var (snapshot, profile, shown) = await ReadState(page);
            Check.That(profile["stages"]!.AsArray().Select(s => (string)s!).SequenceEqual(stages) && (int)profile["tick"]! == shown, profile);
            if (tick is int at)
            {
                Check.That(shown == at && JsonNode.DeepEquals(snapshot, frames[at]), $"tick {shown}: {snapshot} vs {frames[at]}");
                var image = await Browser.Frame(page);
                Check.That(image.Width == Width && image.Height == Height, $"{image.Width}x{image.Height}");
                return new View(image, profile);
            }
            // The page skips draws while the device is behind, so the simulation can be ahead of the shown frame.
            var simulated = (int)snapshot["tick"]!;
            Check.That(simulated >= shown || simulated < shown - frames.Count / 2, (simulated, shown));
            return null;
        }

        var views = new List<View>();
        foreach (var tick in ticks ?? [0, (frames.Count - 1) / 2])
            views.Add((await Visit(tick))!);
        await Visit(null);
        var remaining = errors.Concat(pageErrors).ToList();
        Check.That(remaining.Count == 0, string.Join("\n", remaining));
        return [.. views];
    }

    /// <summary>The game's snapshot, the page's render profile and the tick it shows.</summary>
    public static async Task<(JsonNode Snapshot, JsonNode Profile, int Shown)> ReadState(IPage page)
    {
        // Return JSON text: Playwright's own object serialization adds reference IDs to nested objects.
        var result = JsonNode.Parse(await page.EvaluateAsync<string>("""
            async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                return JSON.stringify([JSON.parse(Mantis.Web.Program.Snapshot()), window.mantisProfile, +document.body.dataset.tick])
            }
            """))!.AsArray();
        return (result[0]!, result[1]!, (int)result[2]!);
    }

    /// <summary>Every replay event as "tick kind objectId", in order.</summary>
    public static string[] Events(JsonArray frames) =>
        [.. frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]} {e!["kind"]} {e["objectId"]}"))];
}
