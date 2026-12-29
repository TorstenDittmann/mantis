#!/usr/bin/env dotnet
// Usage: dotnet run benchmarks/redline-stage.cs -- artifacts/redline-web [--fixed [--profile]] [--discrete] [--corsa|--rain|--hood] [--chase] [--short] [--simulation] [--audio]
// Steer through a stage in real time. Measure new rendered frames observed by requestAnimationFrame,
// including stalls after the countdown. These timings do not measure display presentation.
#:project ../tests/Support/Mantis.TestSupport.csproj
#:include ../samples/Redline/*.cs
#:property PublishAot=false
using Mantis.TestSupport;
using MantisProject;
using Microsoft.Playwright;
using System.Text.Json;

if (args.Length < 1 || args.Skip(1).Except(["--corsa", "--rain", "--hood", "--chase", "--fixed", "--profile",
    "--discrete", "--short", "--simulation", "--audio"]).Any())
    throw new ArgumentException("Expected a player directory and optional --corsa --rain --hood --chase --fixed --profile --discrete --short --simulation --audio.");
if (args.Count(a => a is "--corsa" or "--rain" or "--hood") > 1)
    throw new ArgumentException("Select only one stage.");
int stage = args.Contains("--corsa") ? 1 : args.Contains("--rain") ? 2 : args.Contains("--hood") ? 3 : 0;
bool locked = args.Contains("--fixed"), discrete = args.Contains("--discrete");
bool profile = args.Contains("--profile");
if (profile && !locked) throw new ArgumentException("Use --fixed to compare CPU profiles at the same resolution.");
string folder = Path.GetFullPath(args[0]);
await using var site = await StaticSite.Start(folder);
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
await page.AddInitScriptAsync("""
    window.pad = {connected: true, mapping: 'standard', index: 0, axes: [0,0,0,0],
        buttons: Array.from({length: 16}, () => ({value: 0}))};
    Object.defineProperty(navigator, 'getGamepads', {value: () => [pad]});
    """);
if (locked)
{
    // Player exports ignore URL options. Override just the resolution input in this browser context.
    // Leave the files on disk and the renderer, quality, clock and input paths untouched.
    const string match = "resolution, playback:";
    string source = File.ReadAllText(Path.Combine(folder, "main.js"));
    if (!source.Contains(match)) throw new InvalidOperationException("Cannot fix the internal scale on this player.");
    string script = source.Replace(match, "resolution: 'off|1', playback:");
    // Collect CPU samples separately from ordinary pacing runs. Profiling itself costs frame time.
    if (profile) script = script.Replace("const profile = params.get('profile') === '1';", "const profile = true;");
    await page.RouteAsync("**/main.js", r => r.FulfillAsync(new() { Body = script, ContentType = "text/javascript" }));
}
await page.GotoAsync(site.Url);
await page.WaitForFunctionAsync("() => document.body.dataset.ready === 'true'");
var ready = await page.EvaluateAsync<JsonElement>("""
    async () => {
        const runtime = getDotnetRuntime(0);
        const {Mantis} = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
        window.vehicle = () => JSON.parse(Mantis.Web.Program.Snapshot()).state.vehicle;
        const canvas = document.querySelector('canvas');
        return {ms: performance.getEntriesByName('mantis-ready')[0].startTime,
            adapter: mantisRenderer.adapter, software: mantisRenderer.software,
            width: canvas.width, height: canvas.height};
    }
    """);
if (ready.GetProperty("software").GetBoolean() || ready.GetProperty("width").GetInt32() != 1920 ||
    ready.GetProperty("height").GetInt32() != 1080) throw new InvalidOperationException(ready.ToString());
bool sound = args.Contains("--audio");
if (sound)
{
    await page.Locator("canvas").First.ClickAsync();
    await page.WaitForFunctionAsync("() => window.mantisAudio?.()?.activeVoices > 0");
}
if (args.Contains("--simulation") && await page.EvaluateAsync<bool>("() => vehicle().handling === 'casual'"))
{
    await page.Keyboard.PressAsync("Shift");
    await page.WaitForFunctionAsync("() => vehicle().handling === 'simulation'");
}
if (stage != 0)
{
    // Directions are sampled axes. Hold until a tick registers the intended
    // stage, then release the key before pressing the throttle.
    string key = stage switch { 1 => "d", 2 => "e", _ => "a" };
    await page.Keyboard.DownAsync(key);
    try { await page.WaitForFunctionAsync("stage => vehicle().stage === stage", stage, new() { Timeout = 10000 }); }
    finally { await page.Keyboard.UpAsync(key); }
}
if (stage == 2)
{
    await page.Keyboard.PressAsync("c");
    await page.WaitForFunctionAsync("() => vehicle().camera === 5");
}
bool chase = args.Contains("--chase");
if (chase)
{
    await page.Keyboard.PressAsync("r");
    await page.WaitForFunctionAsync("() => vehicle().camera === 0");
}
await page.WaitForTimeoutAsync(4500);
async Task<JsonElement?> AudioHealth() =>
    sound ? await page.EvaluateAsync<JsonElement>("() => mantisAudio()") : null;
var audioBefore = await AudioHealth();
var result = await page.EvaluateAsync<JsonElement>("""
    ({limit, line}) => new Promise((resolve, reject) => {
        const timeout = setTimeout(() => reject(Error('No frames arriving')), limit + 30000);
        // Keep the original pilot on the two reference runs. For the mountain
        // stages, interpolate a half-metre survey from the simulation itself.
        const road = line ? s => {
            const u = 2*(s+16), i = Math.floor(u);
            return line[i] + (line[i+1] - line[i])*(u-i);
        } : vehicle().stage === 2
            ? s => 16*Math.sin(s/38) - 7*Math.sin(s/18) + 2.8*Math.sin(s/12)
            : s => 22*Math.sin(s/59) - 10*Math.sin(s/27) + 3*Math.sin(s/14);
        const angle = s => Math.atan(road(s+.5) - road(s-.5));
        const stick = x => Math.sign(x) * (.18 + .82 * Math.min(1, Math.abs(x)));
        const begin = performance.now(), samples = [], slow = [], cpu = [];
        let last = mantisRenderer.frames, firstDraw, heading, ticks, held = false;
        function drive() {
            const now = performance.now() - begin;
            held ||= mantisRenderer.held;
            if (mantisRenderer.frames !== last) {
                last = mantisRenderer.frames;
                const v = vehicle(), s = v.station, u = v.speed;
                // Follow the centreline with yaw damping. Slow before the tightest bend in sight.
                const delta = heading == null || ticks === v.timeTicks ? 0 :
                    (v.heading - heading) * 60 / (v.timeTicks - ticks);
                heading = v.heading;
                ticks = v.timeTicks;
                const casual = v.handling === 'casual';
                const ahead = 6 + u * (casual ? .44 : .46), aim = Math.atan((road(s+ahead) - road(s) - v.offset) / ahead);
                let goal = casual ? 38 : 32;
                for (let i = 0; i < 95; i += 4) {
                    const curve = Math.abs(angle(s+i+10) - angle(s+i-10)) / 20;
                    const cap = (casual ? 15 : 5.1) / Math.max(.002, curve) + Math.max(0, i-9) * (casual ? 16 : 7);
                    goal = Math.min(goal, Math.sqrt(cap));
                }
                pad.axes[0] = stick(casual
                    ? (aim - v.heading - .03*delta) * (1.4 + .0036*u*u)
                    : (aim - v.heading - .067*delta) * (.86 + .004*u*u));
                pad.axes[1] = -stick((goal - u) * .65);
                if (ticks > 0) {
                    firstDraw ??= last;
                    if (samples.length % 10 === 0 && window.mantisProfile) {
                        const {frame, submissionMs, uploadMs, drawCalls, passes} = window.mantisProfile;
                        if (passes && frame !== cpu.at(-1)?.frame)
                            cpu.push({frame, station:s, submissionMs, uploadMs, drawCalls,
                                shadow:passes.shadow?.cpuMs, views:passes.views?.cpuMs,
                                depth:passes.depth?.cpuMs, color:passes.color?.cpuMs,
                                postProcess:passes.postProcess?.cpuMs});
                    }
                    if (samples.length && now - samples.at(-1) > 50)
                        slow.push({ms: +(now - samples.at(-1)).toFixed(2), station: +s.toFixed(2), held});
                    samples.push(+now.toFixed(2));
                }
                held = false;
                if (v.finished || now > limit) {
                    clearTimeout(timeout);
                    // A callback can miss a counter change. Report submissions
                    // over the same interval separately from callback timing.
                    resolve({samples, slow, cpu, vehicle: v, submissions: last - firstDraw});
                    return;
                }
            }
            requestAnimationFrame(drive);
        }
        pad.axes[1] = -1;
        drive();
    })
    """, new { limit = args.Contains("--short") ? 22000 : 155000, line = ProjectGame.DriverSurvey(stage) });
var audioAfter = await AudioHealth();
var cpu = result.GetProperty("cpu");
if (profile && cpu.GetArrayLength() == 0) throw new InvalidOperationException("No CPU samples recorded.");
if (result.GetProperty("vehicle").GetProperty("camera").GetInt32() != (chase ? 0 : 5))
    throw new InvalidOperationException("Unexpected driving camera.");
if (result.GetProperty("vehicle").GetProperty("stage").GetInt32() != stage)
    throw new InvalidOperationException("Unexpected driving stage.");
if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
var samples = result.GetProperty("samples").Deserialize<double[]>()!;
if (samples.Length < 2) throw new InvalidOperationException("No driving intervals recorded.");
double elapsed = samples[^1] - samples[0];
int submissions = result.GetProperty("submissions").GetInt32();
var gaps = samples.Zip(samples.Skip(1), (a, b) => b - a).Order().ToArray();
double Percentile(double fraction) => Math.Round(gaps[(int)Math.Ceiling(fraction * gaps.Length) - 1], 2);
Console.WriteLine(JsonSerializer.Serialize(new
{
    browser = browser.Version, ready, audioBefore, audioAfter, fixedScale = locked, discreteRequested = discrete,
    elapsedMs = elapsed, observations = samples.Length, observedPerSecond = Math.Round(1000 * gaps.Length / elapsed, 2),
    submissions, submissionsPerSecond = Math.Round(1000 * submissions / elapsed, 2),
    medianMs = Percentile(.5), p95Ms = Percentile(.95), p99Ms = Percentile(.99), longestMs = Percentile(1),
    over33ms = gaps.Count(x => x > 1000d/30), over100ms = gaps.Count(x => x > 100),
    vehicle = result.GetProperty("vehicle"), slow = result.GetProperty("slow"), samplesMs = samples, cpu
}));

namespace MantisProject
{
    public sealed partial class ProjectGame
    {
        // The pilot looks 95 m ahead plus 10 m on either side for curvature.
        // Include the reverse allowance behind the start as well.
        internal static float[]? DriverSurvey(int stage)
        {
            if (stage is not (1 or 3)) return null;
            Car car = new() { Stage = stage };
            var line = new float[2 * (Length + 16 + 112) + 1];
            for (int i = 0; i < line.Length; i++) line[i] = car.Road(i * .5f - 16);
            return line;
        }
    }
}
