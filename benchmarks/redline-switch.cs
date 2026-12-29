#!/usr/bin/env dotnet
// Usage: dotnet run benchmarks/redline-switch.cs -- artifacts/redline-web [--fixed] [--discrete] [--garage] [--impacts]
// Measure main-thread draws and audio starvation during a repeated set of camera, car and stage changes.
// The reported draw times do not include subsequent GPU execution or screen presentation.
#:project ../tests/Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using Microsoft.Playwright;
using System.Text.Json;

if (args.Length < 1 || args.Skip(1).Except(["--discrete", "--fixed", "--garage", "--impacts"]).Any())
    throw new ArgumentException("Expected a player directory and optional --fixed --discrete --garage --impacts.");
bool locked = args.Contains("--fixed"), discrete = args.Contains("--discrete");
var folder = Path.GetFullPath(args[0]);
await using var server = await StaticSite.Start(folder);
using var pw = await Playwright.CreateAsync();
string? exe = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
await using var browser = await pw.Chromium.LaunchAsync(new()
{
    ExecutablePath = exe, Channel = exe == null ? "msedge" : null, Headless = true,
    Args = discrete ? ["--enable-gpu", "--force-high-performance-gpu"] : ["--enable-gpu"]
});
var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1920, Height = 1080 }, DeviceScaleFactor = 1 });
page.SetDefaultTimeout(180000);
var errors = Browser.Errors(page);
const string draw = "game.Draw(is3D, resize(), yaw, moving ? remainder : 1);";
const string scale = "resolution, playback:";
string source = File.ReadAllText(Path.Combine(folder, "main.js"));
if (!source.Contains(draw) || locked && !source.Contains(scale)) throw new InvalidOperationException("Unrecognized web host.");
// No screenshots or WebGPU reads in the timed windows. Keep the first draw and
// the maximum over the settling interval, including any texture promotion.
source = source.Replace(draw, "const startDraw = performance.now(); " + draw +
    " window.recordDraw?.(performance.now() - startDraw, renderer.held);");
// Capture phase boundaries on the same navigation. Early compilation can
// overlap scene creation. Only the remaining wait counts as pipeline time.
source = source.Replace("if (!capturing && !live) await prepareLooks", "performance.mark('opening-start'); if (!capturing && !live) await prepareLooks")
    .Replace("if (total === 0) return;", "performance.mark('opening-prepared'); if (total === 0) return;")
    .Replace("renderer.restored(redraw);", "performance.mark('opening-built'); renderer.restored(redraw);");
if (locked) source = source.Replace(scale, "resolution: 'off|1', playback:");
await page.RouteAsync("**/main.js", r => r.FulfillAsync(new() { Body = source, ContentType = "text/javascript" }));
await page.GotoAsync(server.Url);
await page.WaitForFunctionAsync("() => document.body.dataset.ready === 'true'");
var ready = await page.EvaluateAsync<JsonElement>("""
    async () => {
        const runtime = getDotnetRuntime(0);
        const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
        window.vehicle = () => JSON.parse(Mantis.Web.Program.Snapshot()).state.vehicle;
        const canvas = document.querySelector('canvas');
        window.draws = [];
        document.addEventListener('keydown', () => { draws.length = 0 }, true);
        window.recordDraw = (ms, held) => draws.push({ms, held});
        const mark = name => performance.getEntriesByName(name)[0]?.startTime;
        const {hits, loaded, warmed, compiled, error} = mantisRenderer.pipelines();
        return {ms: performance.getEntriesByName('mantis-ready')[0].startTime,
            adapter: mantisRenderer.adapter, software: mantisRenderer.software,
            setupMs: mark('opening-start'),
            sceneMs: mark('opening-prepared') - mark('opening-start'),
            pipelineWaitMs: mark('opening-built') - mark('opening-prepared'),
            pipelines: {hits, loaded, warmed, compiled, error},
            width: canvas.width, height: canvas.height};
    }
    """);
if (ready.GetProperty("software").GetBoolean() || ready.GetProperty("width").GetInt32() != 1920 ||
    ready.GetProperty("height").GetInt32() != 1080) throw new InvalidOperationException(ready.ToString());
await page.Mouse.ClickAsync(820, 574);
await page.WaitForFunctionAsync("() => window.mantisAudio?.()?.activeVoices > 0");
await page.WaitForTimeoutAsync(2200);
async Task<JsonElement> Health() => await page.EvaluateAsync<JsonElement>("() => mantisAudio()");
var audioBefore = await Health();
var actions = new List<JsonElement>();
// Include a cockpit and chase draw on every stage. Optionally visit the
// three additional cars and wrap around to the Lynx.
string[] cars = ["Lynx RS", "Kestrel GT", "Strada 400", "Vortex RX", "Atlas Raid"];
List<string> steps = ["c5", "c0", "f1", "f2", "f3", "f4", "f5", "f6", "f0", "c5", "c0",
    "a5", "c5", "c0", "a4", "c5", "c0", "a3", "c5", "c0", "a2", "c5", "c0",
    "v1", "c5", "c0", "d3", "d4", "d5", "d0", "d1", "c5", "c0"];
if (args.Contains("--garage"))
    steps.AddRange(["v2", "c5", "c0", "v3", "c5", "c0", "v4", "c5", "c0", "v0", "c5", "c0"]);
foreach (var step in steps)
{
    var target = step[0] switch
    {
        'a' or 'd' => "stage === " + step[1],
        'v' => "car === " + JsonSerializer.Serialize(cars[step[1] - '0']),
        _ => "camera === " + step[1]
    };
    var before = await Health();
    // Stage selection samples an axis. A press and release between ticks
    // can disappear before the game reads it, especially on a fast frame.
    await page.Keyboard.DownAsync(step[..1]);
    try
    {
        await page.WaitForFunctionAsync("() => vehicle()." + target + " && draws.some(d => !d.held)",
            null, new() { Timeout = 10000 });
    }
    catch (TimeoutException e)
    {
        throw new InvalidOperationException($"No complete frame after {step} at change {actions.Count + 1}.", e);
    }
    finally { await page.Keyboard.UpAsync(step[..1]); }
    await page.WaitForTimeoutAsync(600);
    actions.Add(await page.EvaluateAsync<JsonElement>("""
        ({key, status}) => {
            const before = JSON.parse(status);
            const {stage, car, camera} = vehicle();
            const now = mantisAudio();
            return {key, stage, car, camera, firstDrawMs: +draws[0].ms.toFixed(2),
                worstDrawMs: +Math.max(...draws.map(d => d.ms)).toFixed(2),
                held: draws.filter(d => d.held).length,
                underruns: now.underruns - before.underruns,
                missingFrames: now.starvedFrames - before.starvedFrames,
                coveredFrames: now.coveredFrames - before.coveredFrames};
        }
        """, new { key = step[..1], status = before.GetRawText() }));
}
var audioAfter = await Health();
var impacts = new List<JsonElement>();
if (args.Contains("--impacts"))
{
    // Keep impact results separate from the switch windows. Include the
    // delayed panel upload and let the worklet report any missing frames.
    for (int i = 0; i < 3; i++)
    {
        await page.Keyboard.PressAsync("x");
        await page.WaitForFunctionAsync("() => vehicle().countdown < 0 && vehicle().impacts === 0");
        // Include the deferred exterior deformation in one trial alongside the two default cockpit hits.
        if (i == 1) await page.Keyboard.PressAsync("r");
        await page.WaitForTimeoutAsync(800);
        await page.Keyboard.DownAsync("w");
        await page.WaitForFunctionAsync("() => vehicle().speed > 18", null, new() { Timeout = 15000 });
        var before = await Health();
        await page.Keyboard.DownAsync("d");
        await page.Keyboard.DownAsync("Space");
        await page.WaitForFunctionAsync("() => vehicle().impacts > 0", null, new() { Timeout = 9000 });
        var hit = await Health();
        await page.Keyboard.UpAsync("Space");
        await page.Keyboard.UpAsync("d");
        await page.Keyboard.UpAsync("w");
        await page.WaitForTimeoutAsync(1950);
        impacts.Add(await page.EvaluateAsync<JsonElement>("""
            ({status, hit}) => {
                const before = JSON.parse(status), now = mantisAudio(), during = JSON.parse(hit);
                const {stage, car, camera, impacts, peakFlex} = vehicle();
                return {stage, car, camera, impacts, peakFlex,
                    reserves: now.reserves - before.reserves, hitLead: during.lead, settledLead: now.lead,
                    worstDrawMs: +Math.max(...draws.map(d => d.ms)).toFixed(2),
                    held: draws.filter(d => d.held).length,
                    underruns: now.underruns - before.underruns,
                    missingFrames: now.starvedFrames - before.starvedFrames,
                    coveredFrames: now.coveredFrames - before.coveredFrames};
            }
            """, new { status = before.GetRawText(), hit = hit.GetRawText() }));
    }
}
if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));
Console.WriteLine(JsonSerializer.Serialize(new
{
    browser = browser.Version, ready, fixedScale = locked, audioBefore, audioAfter, actions, impacts
}));
